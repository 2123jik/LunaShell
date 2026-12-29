using System;
using System.Linq;
using System.Text.RegularExpressions;

namespace LunaShell
{
    internal static class TextScriptFallback
    {
        public static string CleanSpeakerName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var lines = raw.Replace("\r\n", "\n").Replace("\r", "\n")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (lines.Length == 0) return "";
            string s = lines.Length == 1 ? lines[0] : lines[^1];
            var m = Regex.Match(s, @"^[【\[〔＜<]\s*(.+?)\s*[】\]〕＞>]$");
            if (m.Success) s = m.Groups[1].Value.Trim();
            return s.Trim('：', ':', '　', ' ');
        }

        public static bool TryExtractSpeakerFallback(string text, ScriptRuntime rt, out string speaker, out string cleanText, out bool drop)
        {
            speaker = "";
            cleanText = text;
            drop = false;
            string s = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n").Trim();
            if (string.IsNullOrEmpty(s)) { drop = true; return true; }

            var mSolo = Regex.Match(s, @"^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]$");
            if (mSolo.Success && !Regex.IsMatch(mSolo.Groups[1].Value, @"[。！？!?]"))
            {
                rt.PendingSpeaker = mSolo.Groups[1].Value.Trim();
                drop = true;
                return true;
            }

            var mBracket = Regex.Match(s, @"^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]\s*([\s\S]+)$");
            if (mBracket.Success)
            {
                speaker = mBracket.Groups[1].Value.Trim();
                cleanText = mBracket.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            var mQuote = Regex.Match(s, @"^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$");
            if (mQuote.Success)
            {
                speaker = mQuote.Groups[1].Value.Trim();
                cleanText = mQuote.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            var mColon = Regex.Match(s, @"^([^\s\n「『【\[〔＜<：:。！？…、,.!?]{1,18})[：:]\s*([^\n][\s\S]*)$");
            if (mColon.Success && !mColon.Groups[1].Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(mColon.Groups[1].Value, @"^\d+$"))
            {
                speaker = mColon.Groups[1].Value.Trim();
                cleanText = mColon.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            if (!string.IsNullOrEmpty(rt.PendingSpeaker))
            {
                speaker = rt.PendingSpeaker;
                cleanText = s;
                rt.PendingSpeaker = "";
                return true;
            }
            return false;
        }
    }
}