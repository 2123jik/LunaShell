using System;
using System.Collections.Generic;
using NAudio.Vorbis;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NWaves.Transforms;
using NWaves.Windows;

namespace LunaShell
{
    public static class BleepDetector
    {
        public static (float[] mono, int sampleRate) LoadMonoSamples(string audioPath)
        {
            WaveStream stream = audioPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)
                ? new VorbisWaveReader(audioPath)
                : new AudioFileReader(audioPath);
            using (stream)
            {
                ISampleProvider sp = (ISampleProvider)stream;
                int sr = sp.WaveFormat.SampleRate;
                int ch = sp.WaveFormat.Channels;
                if (ch == 2)
                    sp = new StereoToMonoSampleProvider(sp) { LeftVolume = 0.5f, RightVolume = 0.5f };

                var list = new List<float>(sr * 4);
                int readCh = ch == 2 ? 1 : ch;
                float[] buf = new float[sr * readCh];
                int read;
                while ((read = sp.Read(buf, 0, buf.Length)) > 0)
                {
                    if (readCh == 1)
                    {
                        for (int i = 0; i < read; i++) list.Add(buf[i]);
                    }
                    else
                    {
                        for (int i = 0; i < read; i += readCh)
                        {
                            float sum = 0;
                            for (int c = 0; c < readCh; c++) sum += buf[i + c];
                            list.Add(sum / readCh);
                        }
                    }
                }
                return (list.ToArray(), sr);
            }
        }

        public static List<CensoredSpan> Detect(float[] mono, int sampleRate, out string diagnostics, float minFreq = 350f, float maxFreq = 4200f)
        {
            const int fftSize = 2048;
            const int hopSize = 256;
            diagnostics = "";
            if (mono == null || mono.Length < fftSize) return new List<CensoredSpan>();

            var rfft = new RealFft(fftSize);
            var hann = Window.OfType(WindowType.Hann, fftSize);
            var frame = new float[fftSize];
            var spectrum = new float[fftSize];
            double hopMs = (double)hopSize / sampleRate * 1000.0;
            double totalMs = mono.Length * 1000.0 / sampleRate;

            var frameRms = new List<(double tMs, double rms)>();
            var frameSpec = new List<(double tMs, double rms, float freq, double ratio)>();
            double maxRms = 0, bestRatio = 0;
            float bestFreq = 0;

            for (int offset = 0; offset + fftSize <= mono.Length; offset += hopSize)
            {
                double sqSum = 0;
                for (int i = 0; i < fftSize; i++)
                {
                    float s = mono[offset + i];
                    sqSum += s * s;
                    frame[i] = s * hann[i];
                }
                double rms = Math.Sqrt(sqSum / fftSize);
                if (rms > maxRms) maxRms = rms;
                double tMs = (double)offset / sampleRate * 1000.0;
                frameRms.Add((tMs, rms));

                rfft.PowerSpectrum(frame, spectrum);
                double totalE = 0, maxE = 0;
                int maxBin = 0, half = fftSize / 2;
                for (int k = 1; k < half; k++)
                {
                    double mag = spectrum[k];
                    totalE += mag;
                    if (mag > maxE) { maxE = mag; maxBin = k; }
                }

                // 抛物线插值估计亚 bin 频率精度 (<2Hz)，用于区分恒频哔声与滑音女声
                double refinedBin = maxBin;
                if (maxBin > 1 && maxBin < half - 1)
                {
                    double a = Math.Sqrt(spectrum[maxBin - 1]);
                    double b = Math.Sqrt(spectrum[maxBin]);
                    double c = Math.Sqrt(spectrum[maxBin + 1]);
                    double denom = a - 2.0 * b + c;
                    if (Math.Abs(denom) > 1e-12) refinedBin = maxBin + Math.Clamp(0.5 * (a - c) / denom, -0.5, 0.5);
                }

                double bandE = 0;
                for (int k = Math.Max(1, maxBin - 1); k <= Math.Min(half - 1, maxBin + 1); k++)
                    bandE += spectrum[k];

                float peakFreq = (float)(refinedBin * sampleRate / fftSize);
                double ratio = bandE / (totalE + 1e-9);
                frameSpec.Add((tMs, rms, peakFreq, ratio));

                if (rms > Math.Max(0.002, maxRms * 0.08) && peakFreq >= minFreq && peakFreq <= maxFreq && ratio > bestRatio)
                {
                    bestRatio = ratio;
                    bestFreq = peakFreq;
                }
            }

            double minBleepRms = Math.Max(0.002, maxRms * 0.12);
            var bleepCandidates = new List<(double tMs, double rms, float freq)>();
            foreach (var f in frameSpec)
            {
                if (f.rms > minBleepRms && f.freq >= minFreq && f.freq <= maxFreq && f.ratio > 0.80)
                    bleepCandidates.Add((f.tMs, f.rms, f.freq));
            }

            // 仅保留“频率锁死(std<=10Hz) + 响度平直(cv<=0.18)”的真·振荡器哔声，彻底过滤女声喘息
            var spans = MergeStableBeepSpans(bleepCandidates, hopMs);
            var mutes = DetectAbruptMutes(frameRms, hopMs, maxRms, out double minMidRms, out double voicedMed);
            if (spans.Count == 0) spans.AddRange(mutes);

            diagnostics = $"时长={totalMs:0}ms, 峰值RMS={maxRms:F4}, 最强纯音={bestFreq:0}Hz(占比{bestRatio:F2}), 句中最低/中位={minMidRms:F4}/{voicedMed:F4}";
            return spans;
        }

        private static List<CensoredSpan> MergeStableBeepSpans(List<(double tMs, double rms, float freq)> frames, double hopMs)
        {
            var res = new List<CensoredSpan>();
            if (frames.Count == 0) return res;
            int s = 0;
            for (int i = 1; i <= frames.Count; i++)
            {
                bool breakHere = (i == frames.Count) ||
                    (frames[i].tMs - frames[i - 1].tMs > hopMs * 2.5) ||
                    (Math.Abs(frames[i].freq - frames[i - 1].freq) > 10f);
                if (!breakHere) continue;

                int count = i - s;
                double durMs = (frames[i - 1].tMs - frames[s].tMs) + hopMs;
                if (count >= 12 && durMs >= 100)
                {
                    double fMean = 0, rMean = 0;
                    for (int k = s; k < i; k++) { fMean += frames[k].freq; rMean += frames[k].rms; }
                    fMean /= count; rMean /= count;
                    double fVar = 0, rVar = 0;
                    for (int k = s; k < i; k++)
                    {
                        fVar += (frames[k].freq - fMean) * (frames[k].freq - fMean);
                        rVar += (frames[k].rms - rMean) * (frames[k].rms - rMean);
                    }
                    double fStd = Math.Sqrt(fVar / count);
                    double rCv = Math.Sqrt(rVar / count) / (rMean + 1e-9);
                    if (fStd <= 5.5 && rCv <= 0.12)
                        res.Add(new CensoredSpan(frames[s].tMs, frames[i - 1].tMs + hopMs, (float)fMean, false));
                }
                s = i;
            }
            return res;
        }

        private static List<CensoredSpan> DetectAbruptMutes(List<(double tMs, double rms)> frames, double hopMs, double maxRms, out double minMidRms, out double voicedMedian)
        {
            var res = new List<CensoredSpan>();
            minMidRms = 0; voicedMedian = 0;
            double voiceThr = Math.Max(0.002, maxRms * 0.16);
            int first = frames.FindIndex(f => f.rms > voiceThr);
            int last = frames.FindLastIndex(f => f.rms > voiceThr);
            if (first < 0 || last - first < 12) return res;

            var active = new List<double>();
            minMidRms = double.MaxValue;
            for (int i = first; i <= last; i++)
            {
                if (frames[i].rms > voiceThr * 0.8) active.Add(frames[i].rms);
                if (frames[i].rms < minMidRms) minMidRms = frames[i].rms;
            }
            if (active.Count == 0) { minMidRms = 0; return res; }
            active.Sort();
            voicedMedian = active[active.Count / 2];

            // 硬静音消音：能量骤降至极低 (< max(0.00025, 0.04*median)) 且前后紧贴有声段
            double zeroThr = Math.Max(0.00025, voicedMedian * 0.04);
            int mStart = -1;
            for (int i = first; i <= last; i++)
            {
                bool silent = frames[i].rms < zeroThr;
                if (silent && mStart < 0) mStart = i;
                else if (!silent && mStart >= 0)
                {
                    double dur = (i - mStart) * hopMs;
                    bool abruptLeft = mStart >= 2 && frames[mStart - 2].rms > voicedMedian * 0.45;
                    bool abruptRight = i + 2 < frames.Count && frames[i + 2].rms > voicedMedian * 0.45;
                    if (dur >= 45 && dur <= 320 && abruptLeft && abruptRight)
                        res.Add(new CensoredSpan(frames[mStart].tMs, frames[i].tMs, 0f, true));
                    mStart = -1;
                }
            }
            return res;
        }
    }
}