using System;
using System.IO;
using System.Linq;
using NAudio.Dsp;

namespace LunaShell
{
    public static class NasalInpainter
    {
        public static string WordBankDir => Path.Combine(AppContext.BaseDirectory, "data", "voice_bank");

        public static bool TryLoadWordBankSample(string restoredText, out float[] samples, out int sampleRate, out string matchedWord)
        {
            samples = null;
            sampleRate = 0;
            matchedWord = "";
            if (string.IsNullOrWhiteSpace(restoredText) || !Directory.Exists(WordBankDir)) return false;

            string[] exts = { ".wav", ".ogg", ".mp3" };
            var candidates = Directory.GetFiles(WordBankDir)
                .Where(f => exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Select(f => new { Path = f, Word = Path.GetFileNameWithoutExtension(f) })
                .Where(x => !string.IsNullOrWhiteSpace(x.Word) && restoredText.IndexOf(x.Word, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(x => x.Word.Length)
                .ToList();

            if (candidates.Count == 0) return false;
            try
            {
                var pick = candidates[0];
                (samples, sampleRate) = BleepDetector.LoadMonoSamples(pick.Path);
                matchedWord = pick.Word;
                return samples != null && samples.Length > 0;
            }
            catch (Exception ex)
            {
                AppLog.Write($"[VoiceBank] 读取样本失败: {ex.Message}");
                return false;
            }
        }

        public static float[] SynthesizeNasalFill(float[] mono, int sampleRate, double startMs, double endMs)
        {
            int sIdx = Math.Clamp((int)(startMs / 1000.0 * sampleRate), 0, mono.Length);
            int eIdx = Math.Clamp((int)(endMs / 1000.0 * sampleRate), sIdx, mono.Length);
            int spanLen = eIdx - sIdx;
            if (spanLen <= 0) return Array.Empty<float>();

            int winLen = Math.Min((int)(0.055 * sampleRate), Math.Max(128, mono.Length));
            int leftStart = Math.Max(0, sIdx - winLen);
            int rightEnd = Math.Min(mono.Length, eIdx + winLen);

            double leftRms = ComputeRms(mono, leftStart, sIdx);
            double rightRms = ComputeRms(mono, eIdx, rightEnd);
            bool useLeft = (sIdx - leftStart) >= 64 && leftRms >= rightRms * 0.55;
            int donorStart = useLeft ? leftStart : eIdx;
            int donorEnd = useLeft ? sIdx : rightEnd;

            if (donorEnd - donorStart < 64)
                return new float[spanLen];

            int period = EstimatePitchPeriod(mono, sampleRate, donorStart, donorEnd);
            int cycleLen = Math.Min(period, donorEnd - donorStart);
            int cStart = useLeft ? (donorEnd - cycleLen) : donorStart;

            var cycle = new float[cycleLen];
            double mean = 0;
            for (int i = 0; i < cycleLen; i++) { cycle[i] = mono[cStart + i]; mean += cycle[i]; }
            mean /= cycleLen;
            for (int i = 0; i < cycleLen; i++) cycle[i] -= (float)mean;

            // 相位连续重叠相加 (25% OLA)，把原声优基频周期平滑铺满缺口
            var fill = new float[spanLen];
            int hop = Math.Max(16, (int)(cycleLen * 0.75));
            int overlap = Math.Max(1, cycleLen - hop);
            int pos = 0;
            while (pos < spanLen)
            {
                for (int i = 0; i < cycleLen && pos + i < spanLen; i++)
                {
                    float w = 1f;
                    if (i < overlap && pos > 0) w = 0.5f * (1f - MathF.Cos(MathF.PI * i / overlap));
                    else if (i >= hop) w = 0.5f * (1f + MathF.Cos(MathF.PI * (i - hop) / overlap));
                    fill[pos + i] += cycle[i] * w;
                }
                pos += hop;
            }

            // 低通 + 260Hz 鼻腔共振峰塑形，将元音尾音转为自然鼻音「ん」
            var lp1 = BiQuadFilter.LowPassFilter(sampleRate, 440f, 0.707f);
            var lp2 = BiQuadFilter.LowPassFilter(sampleRate, 520f, 0.707f);
            var nasalPeak = BiQuadFilter.PeakingEQ(sampleRate, 260f, 1.8f, 4.5f);

            double outSq = 0;
            for (int i = 0; i < spanLen; i++)
            {
                float v = nasalPeak.Transform(lp2.Transform(lp1.Transform(fill[i])));
                fill[i] = v;
                outSq += v * v;
            }

            double neighborRms = Math.Max(leftRms, rightRms);
            double targetRms = neighborRms * 0.68; // 日语「ん」略低于相邻元音，听感更自然
            double outRms = Math.Sqrt(outSq / spanLen);
            float gain = (outRms > 1e-5 && targetRms > 1e-5) ? Math.Clamp((float)(targetRms / outRms), 0.2f, 3.0f) : 1f;

            // 自然包络：长缺口(>=140ms)尾部模拟塞音前的软腭闭塞收音，接「こ」的 k 爆破更自然
            int taperStart = spanLen >= (int)(sampleRate * 0.14) ? (int)(spanLen * 0.76) : spanLen;
            int taperLen = Math.Max(1, spanLen - taperStart);
            for (int i = 0; i < spanLen; i++)
            {
                float env = 1f;
                if (i >= taperStart)
                {
                    float t = (float)(i - taperStart) / taperLen;
                    env = 0.16f + 0.84f * 0.5f * (1f + MathF.Cos(MathF.PI * t));
                }
                fill[i] = Math.Clamp(fill[i] * gain * env, -0.95f, 0.95f);
            }
            return fill;
        }

        private static int EstimatePitchPeriod(float[] mono, int sr, int start, int end)
        {
            int len = end - start;
            int minLag = Math.Max(16, sr / 520);
            int maxLag = Math.Min(len / 2, sr / 95);
            int fallback = Math.Clamp(sr / 260, minLag, Math.Max(minLag, len / 2));
            if (maxLag <= minLag) return fallback;

            double bestCorr = -1;
            int bestLag = fallback;
            for (int lag = minLag; lag <= maxLag; lag++)
            {
                double corr = 0, e1 = 0, e2 = 0;
                int limit = len - lag;
                for (int i = 0; i < limit; i++)
                {
                    float a = mono[start + i], b = mono[start + i + lag];
                    corr += a * b; e1 += a * a; e2 += b * b;
                }
                double norm = corr / (Math.Sqrt(e1 * e2) + 1e-9);
                if (norm > bestCorr) { bestCorr = norm; bestLag = lag; }
            }
            return bestLag;
        }

        private static double ComputeRms(float[] mono, int start, int end)
        {
            int n = end - start;
            if (n <= 0) return 0;
            double sq = 0;
            for (int i = start; i < end; i++) sq += mono[i] * mono[i];
            return Math.Sqrt(sq / n);
        }
    }
}