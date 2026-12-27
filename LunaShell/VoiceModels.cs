using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LunaShell
{
    public record CensoredSpan(double StartMs, double EndMs, float DominantFreqHz, bool IsPureMute);

    public class VoiceRepairResult
    {
        public bool Success { get; set; }
        public string Method { get; set; } = "";
        public string RestoredText { get; set; } = "";
        public string OriginalWavPath { get; set; } = "";
        public string OutputWavPath { get; set; } = "";
        public List<CensoredSpan> Spans { get; set; } = new List<CensoredSpan>();
        public string Message { get; set; } = "";
    }

    public static class VoiceTriggerMatcher
    {
        public static bool TryMatchAndRestore(string rawText, string finalText, out string restoredText)
        {
            restoredText = string.IsNullOrWhiteSpace(finalText) ? (rawText ?? "") : finalText;
            string patCfg = SharedWebViewEnv.Config.VoiceTriggerPatterns ?? "";
            string[] lines = patCfg.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            bool matched = false;
            foreach (string rawPat in lines)
            {
                string pat = rawPat.Trim();
                if (string.IsNullOrEmpty(pat) || pat.StartsWith("#")) continue;
                try
                {
                    if (Regex.IsMatch(rawText ?? "", pat, RegexOptions.IgnoreCase) ||
                        Regex.IsMatch(finalText ?? "", pat, RegexOptions.IgnoreCase))
                    {
                        matched = true;
                        break;
                    }
                }
                catch
                {
                    if ((rawText ?? "").IndexOf(pat, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (finalText ?? "").IndexOf(pat, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matched = true;
                        break;
                    }
                }
            }
            if (!matched) return false;

            string mapCfg = SharedWebViewEnv.Config.VoiceRestoreMap ?? "";
            foreach (string line in mapCfg.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int sep = line.IndexOf("=>", StringComparison.Ordinal);
                if (sep <= 0) continue;
                string from = line.Substring(0, sep).Trim();
                string to = line.Substring(sep + 2).Trim();
                if (string.IsNullOrEmpty(from)) continue;
                try { restoredText = Regex.Replace(restoredText, from, to, RegexOptions.IgnoreCase); }
                catch { restoredText = restoredText.Replace(from, to, StringComparison.OrdinalIgnoreCase); }
            }
            return true;
        }
    }
}