using System;
using System.Collections.Generic;
using System.Linq;

namespace LunaShell
{
    internal sealed record DeduperEntry(
        long SeqId,
        string FullCompact,
        string TextCompact,
        int TextMeaningful,
        int FullMeaningful,
        string[] Grams);

    internal static class LineTextNormalizer
    {
        public const int GramLen = 8;

        public static string[] BuildGrams(string textCompact, string fullCompact)
        {
            if (textCompact.Length < GramLen && fullCompact.Length < GramLen)
                return Array.Empty<string>();
            var set = new HashSet<string>(StringComparer.Ordinal);
            AddGrams(set, textCompact);
            if (fullCompact != textCompact) AddGrams(set, fullCompact);
            return set.Count == 0 ? Array.Empty<string>() : set.ToArray();
        }

        private static void AddGrams(HashSet<string> set, string s)
        {
            if (s.Length < GramLen) return;
            for (int i = 0; i <= s.Length - GramLen; i++)
            {
                string gram = s.Substring(i, GramLen);
                if (CountMeaningful(gram) >= 4)
                    set.Add(gram);
            }
        }

        public static void ComputeCoverage(string incoming, bool[] covered, out int coveredChars, out int coveredMeaningful)
        {
            coveredChars = 0;
            coveredMeaningful = 0;
            for (int i = 0; i < covered.Length; i++)
            {
                if (!covered[i]) continue;
                coveredChars++;
                if (!IsPunctOnlyChar(incoming[i])) coveredMeaningful++;
            }
        }

        public static bool MarkMatches(string incoming, string candidate, bool[] covered, out int newlyCovered, out int matchCount)
        {
            newlyCovered = 0;
            matchCount = 0;
            int idx = incoming.IndexOf(candidate, 0, StringComparison.Ordinal);
            while (idx >= 0)
            {
                matchCount++;
                for (int i = idx; i < idx + candidate.Length; i++)
                {
                    if (!covered[i])
                    {
                        covered[i] = true;
                        newlyCovered++;
                    }
                }
                idx = incoming.IndexOf(candidate, idx + candidate.Length, StringComparison.Ordinal);
            }
            return matchCount > 0;
        }

        public static string Compact(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            char[] buf = new char[s.Length];
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!IsNoiseChar(c)) buf[n++] = c;
            }
            return n == 0 ? "" : new string(buf, 0, n);
        }

        public static int CountMeaningful(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int n = 0;
            for (int i = 0; i < s.Length; i++)
                if (!IsPunctOnlyChar(s[i])) n++;
            return n;
        }

        private static bool IsNoiseChar(char c) =>
            char.IsWhiteSpace(c) || c is '\u3000' or '\u200B' or '\uFEFF'
            or '「' or '」' or '『' or '』' or '【' or '】' or '〔' or '〕'
            or '：' or ':' or '｜' or '|' or '─' or '―';

        private static bool IsPunctOnlyChar(char c) =>
            IsNoiseChar(c) || c is '…' or '‥' or '・' or 'ー' or '〜' or '~' or '～'
            or '。' or '、' or '，' or '．' or '.' or ',' or '！' or '!' or '？' or '?'
            or '；' or ';' or '（' or '）' or '(' or ')' or '-' or '－' or '—';
    }
}