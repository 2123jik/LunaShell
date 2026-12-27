using System;
using System.Collections.Generic;
using System.IO;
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

        public static List<CensoredSpan> Detect(float[] mono, int sampleRate, float minFreq = 350f, float maxFreq = 2500f)
        {
            const int fftSize = 1024;
            const int hopSize = 256;
            if (mono == null || mono.Length < fftSize) return new List<CensoredSpan>();

            int m = (int)Math.Log2(fftSize);
            var fftBuf = new Complex[fftSize];
            double hopMs = (double)hopSize / sampleRate * 1000.0;

            var bleepFrames = new List<(double tMs, float freq)>();
            var frameRms = new List<(double tMs, double rms)>();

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
                double tMs = (double)offset / sampleRate * 1000.0;
                frameRms.Add((tMs, rms));

                FastFourierTransform.FFT(true, m, fftBuf);
                double totalE = 0, maxE = 0;
                int maxBin = 0;
                int half = fftSize / 2;
                var mags = new double[half];
                for (int k = 1; k < half; k++)
                {
                    double mag = fftBuf[k].X * fftBuf[k].X + fftBuf[k].Y * fftBuf[k].Y;
                    mags[k] = mag;
                    totalE += mag;
                    if (mag > maxE) { maxE = mag; maxBin = k; }
                }

                // 统计 peakBin ± 2 邻域能量，避免 44.1k/48kHz 非对齐频点泄漏漏检
                double bandE = 0;
                for (int k = Math.Max(1, maxBin - 2); k <= Math.Min(half - 1, maxBin + 2); k++)
                    bandE += mags[k];

                float peakFreq = (float)maxBin * sampleRate / fftSize;
                if (rms > 0.01 && peakFreq >= minFreq && peakFreq <= maxFreq && bandE / (totalE + 1e-9) > 0.48)
                    bleepFrames.Add((tMs, peakFreq));
            }

            var spans = MergeBleepFrames(bleepFrames, hopMs);
            if (spans.Count == 0)
                spans.AddRange(DetectMidUtteranceMutes(frameRms, hopMs));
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
                if (frames[i].tMs - prev <= hopMs * 3)
                {
                    prev = frames[i].tMs; fSum += frames[i].freq; cnt++;
                }
                else
                {
                    if (prev - start >= 35) res.Add(new CensoredSpan(start, prev + hopMs, fSum / cnt, false));
                    start = prev = frames[i].tMs; fSum = frames[i].freq; cnt = 1;
                }
            }
            if (prev - start >= 35) res.Add(new CensoredSpan(start, prev + hopMs, fSum / cnt, false));
            return res;
        }

        private static List<CensoredSpan> DetectMidUtteranceMutes(List<(double tMs, double rms)> frames, double hopMs)
        {
            var res = new List<CensoredSpan>();
            int firstVoiced = frames.FindIndex(f => f.rms > 0.015);
            int lastVoiced = frames.FindLastIndex(f => f.rms > 0.015);
            if (firstVoiced < 0 || lastVoiced - firstVoiced < 8) return res;

            var active = new List<double>();
            for (int i = firstVoiced; i <= lastVoiced; i++)
                if (frames[i].rms > 0.012) active.Add(frames[i].rms);
            if (active.Count == 0) return res;
            active.Sort();
            double voicedMedian = active[active.Count / 2];
            double dipThreshold = Math.Max(0.0025, voicedMedian * 0.14);

            int muteStart = -1;
            for (int i = firstVoiced; i <= lastVoiced; i++)
            {
                bool isSilent = frames[i].rms < dipThreshold;
                if (isSilent && muteStart < 0) muteStart = i;
                else if (!isSilent && muteStart >= 0)
                {
                    double dur = (i - muteStart) * hopMs;
                    if (dur >= 45 && dur <= 550)
                        res.Add(new CensoredSpan(frames[muteStart].tMs, frames[i].tMs, 0f, true));
                    muteStart = -1;
                }
            }
            return res;
        }
    }
}