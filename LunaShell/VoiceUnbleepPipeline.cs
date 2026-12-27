using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace LunaShell
{
    public static class VoiceUnbleepPipeline
    {
        public static string OutputDir => Path.Combine(AppContext.BaseDirectory, "data", "repaired_voice");

        public static Task<VoiceRepairResult> ProcessAsync(float[] mono, int sampleRate, string restoredText, string gameTitle)
            => Task.Run(() => ProcessCore(mono, sampleRate, restoredText, gameTitle));

        private static VoiceRepairResult ProcessCore(float[] mono, int sampleRate, string restoredText, string gameTitle)
        {
            var res = new VoiceRepairResult { RestoredText = restoredText };
            if (mono == null || mono.Length < sampleRate / 10)
            {
                res.Message = "未检测到有效语音采样";
                return res;
            }

            Directory.CreateDirectory(OutputDir);
            string safeName = string.Concat((gameTitle ?? "voice").Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "voice";
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string origPath = Path.Combine(OutputDir, $"{safeName}_{stamp}_orig.wav");
            string outPath = Path.Combine(OutputDir, $"{safeName}_{stamp}_fixed.wav");
            AudioSplicer.WriteWav16(origPath, mono, sampleRate);
            res.OriginalWavPath = origPath;

            var spans = BleepDetector.Detect(mono, sampleRate, out string diag);
            res.Spans = spans;
            res.Diagnostics = diag;
            if (spans.Count == 0)
            {
                res.Method = "NoBleepDetected";
                res.Message = "未检测到恒频哔声或硬切断消音（已保存原声供试听）";
                return res;
            }
            if (spans.Count > 4)
            {
                res.Method = "SkippedSafety";
                res.Message = $"疑似误检过多 ({spans.Count} 处)，已跳过以保护原声";
                return res;
            }

            bool anyNotchRecovered = AudioSplicer.TryNotchFilter(mono, sampleRate, spans, out var notched, out var remainingSpans);
            if (remainingSpans.Count == 0)
            {
                AudioSplicer.WriteWav16(outPath, notched, sampleRate);
                res.Success = true;
                res.Method = "DSP-Notch";
                res.OutputWavPath = outPath;
                res.Message = $"叠加型哔声已用陷波滤除 ({spans.Count} 处)";
                return res;
            }

            int pad = Math.Clamp(SharedWebViewEnv.Config.VoiceMaskPaddingMs, 0, 60);
            double totalMs = mono.Length * 1000.0 / sampleRate;
            float[] finalOut = (float[])notched.Clone();
            bool usedBank = false;
            string bankWord = "";

            foreach (var sp in remainingSpans)
            {
                // 纯振荡器哔声起止边界利落，少外扩以保留完整「ま」尾音与「こ」起音
                double spanPad = sp.IsPureMute ? pad : Math.Min(pad, 6);
                int fadeMs = sp.IsPureMute ? 16 : 10;
                double ps = Math.Max(0, sp.StartMs - spanPad);
                double pe = Math.Min(totalMs, sp.EndMs + spanPad);
                double durMs = pe - ps;

                if (durMs >= 220 && NasalInpainter.TryLoadWordBankSample(restoredText, out var bankMono, out int bankSr, out bankWord))
                {
                    float[] resampled = AudioSplicer.ResampleMono(bankMono, bankSr, sampleRate);
                    AudioSplicer.SpliceSegmentWithCrossfade(finalOut, resampled, sampleRate, ps, pe, fadeMs);
                    usedBank = true;
                }
                else
                {
                    float[] nasal = NasalInpainter.SynthesizeNasalFill(notched, sampleRate, ps, pe);
                    AudioSplicer.SpliceSegmentWithCrossfade(finalOut, nasal, sampleRate, ps, pe, fadeMs);
                }
            }

            AudioSplicer.WriteWav16(outPath, finalOut, sampleRate);
            res.Success = true;
            res.Method = anyNotchRecovered ? "Hybrid-DSP" : (usedBank ? "VoiceBank" : "Nasal-DSP");
            res.OutputWavPath = outPath;
            res.Message = usedBank
                ? $"已用样本库「{bankWord}」替换整词 ({remainingSpans.Count}/{spans.Count} 处)"
                : $"已用纯 C# 鼻音基频延拓补全「ん」({remainingSpans.Count}/{spans.Count} 处)";
            return res;
        }
    }
}