using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Dsp;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LunaShell
{
    internal sealed class FloatArraySampleProvider : ISampleProvider
    {
        private readonly float[] _data;
        private int _pos;
        public WaveFormat WaveFormat { get; }

        public FloatArraySampleProvider(float[] data, int sampleRate)
        {
            _data = data;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int avail = Math.Min(count, _data.Length - _pos);
            if (avail <= 0) return 0;
            Array.Copy(_data, _pos, buffer, offset, avail);
            _pos += avail;
            return avail;
        }
    }

    public static class AudioSplicer
    {
        private static readonly object _playLock = new object();
        private static CancellationTokenSource _playCts;

        public static bool TryNotchFilter(float[] mono, int sampleRate, List<CensoredSpan> spans, out float[] filtered, out List<CensoredSpan> remainingSpans)
        {
            filtered = (float[])mono.Clone();
            remainingSpans = new List<CensoredSpan>();
            bool anyAdditiveRecovered = false;

            foreach (var sp in spans)
            {
                if (sp.IsPureMute || sp.DominantFreqHz <= 0)
                {
                    remainingSpans.Add(sp);
                    continue;
                }
                int sIdx = Math.Clamp((int)((sp.StartMs - 10) / 1000.0 * sampleRate), 0, filtered.Length);
                int eIdx = Math.Clamp((int)((sp.EndMs + 10) / 1000.0 * sampleRate), sIdx, filtered.Length);
                if (eIdx - sIdx < 64)
                {
                    remainingSpans.Add(sp);
                    continue;
                }

                var notch1 = BiQuadFilter.NotchFilter(sampleRate, sp.DominantFreqHz, 8f);
                var notch2 = sp.DominantFreqHz * 2f < sampleRate * 0.48f
                    ? BiQuadFilter.NotchFilter(sampleRate, sp.DominantFreqHz * 2f, 10f)
                    : null;

                double spanSq = 0;
                for (int i = sIdx; i < eIdx; i++)
                {
                    float v = notch1.Transform(filtered[i]);
                    if (notch2 != null) v = notch2.Transform(v);
                    filtered[i] = v;
                    spanSq += v * v;
                }
                double spanRms = Math.Sqrt(spanSq / (eIdx - sIdx));
                double neighborRms = ComputeNeighborRms(mono, sampleRate, sIdx, eIdx);
                if (neighborRms > 0.008 && spanRms > neighborRms * 0.25)
                    anyAdditiveRecovered = true;
                else
                    remainingSpans.Add(sp);
            }
            return anyAdditiveRecovered;
        }

        public static float[] ResampleMono(float[] src, int srcRate, int dstRate)
        {
            if (srcRate == dstRate || src.Length == 0) return src;
            var resampler = new WdlResamplingSampleProvider(new FloatArraySampleProvider(src, srcRate), dstRate);
            int est = (int)Math.Ceiling((double)src.Length * dstRate / srcRate) + 64;
            var outList = new List<float>(est);
            float[] buf = new float[4096];
            int n;
            while ((n = resampler.Read(buf, 0, buf.Length)) > 0)
                for (int i = 0; i < n; i++) outList.Add(buf[i]);
            return outList.ToArray();
        }

        public static void SpliceSegmentWithCrossfade(float[] target, float[] patchSegment, int sampleRate, double startMs, double endMs, int fadeMs = 15)
        {
            if (patchSegment == null || patchSegment.Length == 0) return;
            int startIdx = Math.Clamp((int)(startMs / 1000.0 * sampleRate), 0, target.Length);
            int endIdx = Math.Clamp((int)(endMs / 1000.0 * sampleRate), startIdx, target.Length);
            int spanLen = endIdx - startIdx;
            if (spanLen <= 0) return;

            double targetRms = ComputeNeighborRms(target, sampleRate, startIdx, endIdx);
            double patchSq = 0;
            for (int i = 0; i < patchSegment.Length; i++) patchSq += patchSegment[i] * patchSegment[i];
            double patchRms = Math.Sqrt(patchSq / patchSegment.Length);
            float gain = (patchRms > 1e-4 && targetRms > 1e-4) ? Math.Clamp((float)(targetRms / patchRms), 0.25f, 3.0f) : 1.0f;

            int fade = Math.Min((int)(fadeMs / 1000.0 * sampleRate), spanLen / 3);
            for (int k = 0; k < spanLen; k++)
            {
                double srcPos = (double)k * (patchSegment.Length - 1) / Math.Max(1, spanLen - 1);
                int idx0 = Math.Clamp((int)srcPos, 0, patchSegment.Length - 1);
                int idx1 = Math.Min(idx0 + 1, patchSegment.Length - 1);
                float frac = (float)(srcPos - idx0);
                float p = (patchSegment[idx0] * (1f - frac) + patchSegment[idx1] * frac) * gain;

                float alpha = 1f;
                if (fade > 0 && k < fade)
                    alpha = 0.5f * (1f - MathF.Cos(MathF.PI * k / fade));
                else if (fade > 0 && k >= spanLen - fade)
                    alpha = 0.5f * (1f - MathF.Cos(MathF.PI * (spanLen - 1 - k) / fade));

                target[startIdx + k] = target[startIdx + k] * (1f - alpha) + p * alpha;
            }
        }

        private static double ComputeNeighborRms(float[] mono, int sampleRate, int sIdx, int eIdx)
        {
            int win = (int)(0.08 * sampleRate);
            double sum = 0; int cnt = 0;
            for (int i = Math.Max(0, sIdx - win); i < sIdx; i++) { sum += mono[i] * mono[i]; cnt++; }
            for (int i = eIdx; i < Math.Min(mono.Length, eIdx + win); i++) { sum += mono[i] * mono[i]; cnt++; }
            return cnt > 0 ? Math.Sqrt(sum / cnt) : 0;
        }

        public static void WriteWav16(string path, float[] mono, int sampleRate)
        {
            using var writer = new WaveFileWriter(path, new WaveFormat(sampleRate, 16, 1));
            writer.WriteSamples(mono, 0, mono.Length);
        }

        public static void PlayWavAsync(string path)
        {
            CancellationToken ct;
            lock (_playLock)
            {
                try { _playCts?.Cancel(); _playCts?.Dispose(); } catch { }
                _playCts = new CancellationTokenSource();
                ct = _playCts.Token;
            }
            Task.Run(async () =>
            {
                try
                {
                    using var reader = new AudioFileReader(path);
                    using var wo = new WaveOutEvent();
                    wo.Init(reader);
                    wo.Play();
                    while (wo.PlaybackState == PlaybackState.Playing && !ct.IsCancellationRequested)
                        await Task.Delay(40, ct);
                    if (ct.IsCancellationRequested) wo.Stop();
                }
                catch { }
            });
        }
    }
}