using System;
using System.Collections.Generic;
using NAudio.Dsp;
using NAudio.Vorbis;
using NAudio.Wave;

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
                var list = new List<float>(sr * 4);
                float[] buf = new float[sr * ch];
                int read;
                while ((read = sp.Read(buf, 0, buf.Length)) > 0)
                {
                    for (int i = 0; i < read; i += ch)
                    {
                        float sum = 0;
                        for (int c = 0; c < ch; c++) sum += buf[i + c];
                        list.Add(sum / ch);
                    }
                }
                return (list.ToArray(), sr);
            }
        }

        public static List<CensoredSpan> Detect(float[] mono, int sampleRate, out string diagnostics, float minFreq = 350f, float maxFreq = 4200f)
        {
            const int fftSize = 1024;
            const int hopSize = 256;
            diagnostics = "";
            if (mono == null || mono.Length < fftSize) return new List<CensoredSpan>();

            int m = (int)Math.Log2(fftSize);
            var fftBuf = new Complex[fftSize];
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
                    double hann = 0.5 * (1.0 - Math.Cos(2.0 * Math.PI * i / (fftSize - 1)));
                    fftBuf[i].X = (float)(s * hann);
                    fftBuf[i].Y = 0;
                }
                double rms = Math.Sqrt(sqSum / fftSize);
                if (rms > maxRms) maxRms = rms;
                double tMs = (double)offset / sampleRate * 1000.0;
                frameRms.Add((tMs, rms));

                FastFourierTransform.FFT(true, m, fftBuf);
                double totalE = 0, maxE = 0;
                int maxBin = 0, half = fftSize / 2;
                var mags = new double[half];
                for (int k = 1; k < half; k++)
                {
                    double mag = fftBuf[k].X * fftBuf[k].X + fftBuf[k].Y * fftBuf[k].Y;
                    mags[k] = mag; totalE += mag;
                    if (mag > maxE) { maxE = mag; maxBin = k; }
                }

                double bandE = 0;
                for (int k = Math.Max(1, maxBin - 2); k <= Math.Min(half - 1, maxBin + 2); k++)
                    bandE += mags[k];

                float peakFreq = (float)maxBin * sampleRate / fftSize;
                double ratio = bandE / (totalE + 1e-9);
                frameSpec.Add((tMs, rms, peakFreq, ratio));

                if (rms > Math.Max(0.002, maxRms * 0.08) && peakFreq >= minFreq && peakFreq <= maxFreq && ratio > bestRatio)
                {
                    bestRatio = ratio;
                    bestFreq = peakFreq;
                }
            }

            double minBleepRms = Math.Max(0.002, maxRms * 0.08);
            var bleepFrames = new List<(double tMs, float freq)>();
            foreach (var f in frameSpec)
            {
                if (f.rms > minBleepRms && f.freq >= minFreq && f.freq <= maxFreq && f.ratio > 0.45)
                    bleepFrames.Add((f.tMs, f.freq));
            }

            var spans = MergeBleepFrames(bleepFrames, hopMs);
            var mutes = DetectMidUtteranceMutes(frameRms, hopMs, maxRms, out double minMidRms, out double voicedMed);
            if (spans.Count == 0) spans.AddRange(mutes);

            diagnostics = $"时长={totalMs:0}ms, 峰值RMS={maxRms:F4}, 最强纯音={bestFreq:0}Hz(占比{bestRatio:F2}), 句中最低/中位={minMidRms:F4}/{voicedMed:F4}";
            return spans;
        }

        private static List<CensoredSpan> MergeBleepFrames(List<(double tMs, float freq)> frames, double hopMs)
        {
            var res = new List<CensoredSpan>();
            if (frames.Count == 0) return res;
            double start = frames[0].tMs, prev = start;
            float fSum = frames[0].freq;
            int cnt = 1;
            for (int i = 1; i < frames.Count; i++)
            {
                if (frames[i].tMs - prev <= hopMs * 3) { prev = frames[i].tMs; fSum += frames[i].freq; cnt++; }
                else
                {
                    if (prev - start >= 35) res.Add(new CensoredSpan(start, prev + hopMs, fSum / cnt, false));
                    start = prev = frames[i].tMs; fSum = frames[i].freq; cnt = 1;
                }
            }
            if (prev - start >= 35) res.Add(new CensoredSpan(start, prev + hopMs, fSum / cnt, false));
            return res;
        }

        private static List<CensoredSpan> DetectMidUtteranceMutes(List<(double tMs, double rms)> frames, double hopMs, double maxRms, out double minMidRms, out double voicedMedian)
        {
            var res = new List<CensoredSpan>();
            minMidRms = 0; voicedMedian = 0;
            double voiceThr = Math.Max(0.0025, maxRms * 0.16);
            int firstVoiced = frames.FindIndex(f => f.rms > voiceThr);
            int lastVoiced = frames.FindLastIndex(f => f.rms > voiceThr);
            if (firstVoiced < 0 || lastVoiced - firstVoiced < 8) return res;

            var active = new List<double>();
            minMidRms = double.MaxValue;
            for (int i = firstVoiced; i <= lastVoiced; i++)
            {
                if (frames[i].rms > voiceThr * 0.8) active.Add(frames[i].rms);
                if (frames[i].rms < minMidRms) minMidRms = frames[i].rms;
            }
            if (active.Count == 0) { minMidRms = 0; return res; }
            active.Sort();
            voicedMedian = active[active.Count / 2];
            double dipThr = Math.Max(0.0018, voicedMedian * 0.15);

            int muteStart = -1;
            for (int i = firstVoiced; i <= lastVoiced; i++)
            {
                bool isSilent = frames[i].rms < dipThr;
                if (isSilent && muteStart < 0) muteStart = i;
                else if (!isSilent && muteStart >= 0)
                {
                    double dur = (i - muteStart) * hopMs;
                    if (dur >= 35 && dur <= 600)
                        res.Add(new CensoredSpan(frames[muteStart].tMs, frames[i].tMs, 0f, true));
                    muteStart = -1;
                }
            }
            return res;
        }
    }
}