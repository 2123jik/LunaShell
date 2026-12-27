using System;
using NAudio.Dsp;
using NAudio.Wave;

namespace LunaShell
{
    internal sealed class CableDspEngine
    {
        private static readonly Guid IeeeFloatSubFormat = new Guid("00000003-0000-0010-8000-00aa00389b71");
        private readonly int _sr;
        private readonly float[] _history;
        private int _histWrite;
        private int _histCount;

        private float[] _cycle = Array.Empty<float>();
        private float[] _olaBuf = Array.Empty<float>();
        private int _olaPos;
        private double _targetRms;
        private float _smoothGain = 1f;
        private int _beepBlocks;
        private BiQuadFilter _lp1;
        private BiQuadFilter _lp2;
        private BiQuadFilter _nasalPeak;

        public CableDspEngine(int sampleRate)
        {
            _sr = sampleRate;
            _history = new float[Math.Max(512, (int)(sampleRate * 0.08))];
            ResetFilters();
        }

        public static bool IsIeeeFloat(WaveFormat wf)
        {
            if (wf.Encoding == WaveFormatEncoding.IeeeFloat) return true;
            if (wf is WaveFormatExtensible wfe) return wfe.SubFormat == IeeeFloatSubFormat;
            return wf.BitsPerSample == 32;
        }

        public static double GoertzelRatio(float[] x, float freqHz, int sr, out double rms)
        {
            double sumSq = 0;
            double w = 2.0 * Math.PI * freqHz / sr;
            double coeff = 2.0 * Math.Cos(w);
            double s1 = 0, s2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                float v = x[i];
                sumSq += v * v;
                double s0 = v + coeff * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            rms = Math.Sqrt(sumSq / Math.Max(1, x.Length));
            if (sumSq < 1e-10) return 0;
            double power = s1 * s1 + s2 * s2 - coeff * s1 * s2;
            return (2.0 * power) / (x.Length * sumSq + 1e-9);
        }

        public void PushCleanHistory(float[] mono)
        {
            for (int i = 0; i < mono.Length; i++)
            {
                _history[_histWrite] = mono[i];
                _histWrite = (_histWrite + 1) % _history.Length;
                if (_histCount < _history.Length) _histCount++;
            }
        }

        public void BeginBeep()
        {
            ResetFilters();
            _beepBlocks = 0;
            _olaPos = 0;

            int len = Math.Min(_histCount, (int)(_sr * 0.055));
            if (len < 64) { _cycle = Array.Empty<float>(); _olaBuf = Array.Empty<float>(); _targetRms = 0; return; }

            var donor = new float[len];
            int start = (_histWrite - len + _history.Length) % _history.Length;
            double sq = 0;
            for (int i = 0; i < len; i++) { donor[i] = _history[(start + i) % _history.Length]; sq += donor[i] * donor[i]; }
            _targetRms = Math.Sqrt(sq / len) * 0.68;

            int period = EstimatePitchPeriod(donor, _sr);
            int cLen = Math.Clamp(period, 32, len);
            _cycle = new float[cLen];
            double mean = 0;
            for (int i = 0; i < cLen; i++) { _cycle[i] = donor[len - cLen + i]; mean += _cycle[i]; }
            mean /= cLen;
            for (int i = 0; i < cLen; i++) _cycle[i] -= (float)mean;

            // 预构一段 25% 重叠相加的无缝基频周期环，实时逐块取样零相位爆音
            int hop = Math.Max(16, (int)(cLen * 0.75));
            int ov = Math.Max(1, cLen - hop);
            int ringLen = hop * 4;
            _olaBuf = new float[ringLen];
            for (int p = 0; p < 4; p++)
            {
                int baseOff = p * hop;
                for (int i = 0; i < cLen; i++)
                {
                    float w = 1f;
                    if (i < ov) w = 0.5f * (1f - MathF.Cos(MathF.PI * i / ov));
                    else if (i >= hop) w = 0.5f * (1f + MathF.Cos(MathF.PI * (i - hop) / ov));
                    _olaBuf[(baseOff + i) % ringLen] += _cycle[i] * w;
                }
            }
            _smoothGain = 1f;
        }

        public float[] RenderNasalBlock(int count)
        {
            var outBuf = new float[count];
            _beepBlocks++;
            if (_olaBuf.Length == 0 || _targetRms < 1e-5) return outBuf;

            double sq = 0;
            for (int i = 0; i < count; i++)
            {
                float raw = _olaBuf[_olaPos];
                _olaPos = (_olaPos + 1) % _olaBuf.Length;
                float v = _nasalPeak.Transform(_lp2.Transform(_lp1.Transform(raw)));
                outBuf[i] = v;
                sq += v * v;
            }
            double rms = Math.Sqrt(sq / Math.Max(1, count));
            float want = rms > 1e-5 ? Math.Clamp((float)(_targetRms / rms), 0.2f, 3.0f) : 1f;
            _smoothGain = _smoothGain * 0.7f + want * 0.3f;

            // 超过 ~220ms 逐渐收音，模拟「ん -> こ」前软腭闭塞停顿
            float taper = _beepBlocks >= 22 ? Math.Max(0.18f, 1f - (_beepBlocks - 21) * 0.08f) : 1f;
            float g = _smoothGain * taper;
            for (int i = 0; i < count; i++) outBuf[i] = Math.Clamp(outBuf[i] * g, -0.95f, 0.95f);
            return outBuf;
        }

        private void ResetFilters()
        {
            _lp1 = BiQuadFilter.LowPassFilter(_sr, 440f, 0.707f);
            _lp2 = BiQuadFilter.LowPassFilter(_sr, 520f, 0.707f);
            _nasalPeak = BiQuadFilter.PeakingEQ(_sr, 260f, 1.8f, 4.5f);
        }

        private static int EstimatePitchPeriod(float[] donor, int sr)
        {
            int len = donor.Length;
            int minLag = Math.Max(16, sr / 520);
            int maxLag = Math.Min(len / 2, sr / 95);
            int fallback = Math.Clamp(sr / 260, minLag, Math.Max(minLag, len / 2));
            if (maxLag <= minLag) return fallback;
            double best = -1; int bestLag = fallback;
            for (int lag = minLag; lag <= maxLag; lag++)
            {
                double c = 0, e1 = 0, e2 = 0;
                int lim = len - lag;
                for (int i = 0; i < lim; i++) { float a = donor[i], b = donor[i + lag]; c += a * b; e1 += a * a; e2 += b * b; }
                double norm = c / (Math.Sqrt(e1 * e2) + 1e-9);
                if (norm > best) { best = norm; bestLag = lag; }
            }
            return bestLag;
        }
    }
}