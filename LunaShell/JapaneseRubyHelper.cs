using System;
using System.Collections.Generic;
using System.Text;

namespace LunaShell
{
    public static class JapaneseRubyHelper
    {
        public static bool ShouldInsertSpace(JapaneseToken prev, JapaneseToken next)
        {
            if (prev == null || next == null) return false;
            string a = prev.Surface ?? "";
            string b = next.Surface ?? "";
            if (a.Length == 0 || b.Length == 0) return false;

            char lastA = a[^1];
            char firstB = b[0];
            if (char.IsWhiteSpace(lastA) || char.IsWhiteSpace(firstB)) return false;
            if (lastA is '「' or '『' or '（' or '(' or '【' or '[' or '〔' or '＜' or '<' or '\n' or '\r') return false;
            if (firstB is '」' or '』' or '）' or ')' or '】' or ']' or '〔' or '〕' or '＞' or '>' or '。' or '、' or '，' or ',' or '．' or '.' or '！' or '!' or '？' or '?' or '…' or '‥' or '・' or '：' or ':' or '；' or ';' or '\n' or '\r')
                return false;
            return true;
        }

        public static (string text, List<DisplayTokenSpan> spans) BuildDisplaySpans(
            string rawText,
            IReadOnlyList<JapaneseToken> tokens,
            bool insertWordSpaces)
        {
            var (text, spans, _) = BuildDisplaySpansWithMask(rawText, tokens, insertWordSpaces);
            return (text, spans);
        }

        public static (string text, List<DisplayTokenSpan> spans, HashSet<int> insertedSpaces) BuildDisplaySpansWithMask(
            string rawText,
            IReadOnlyList<JapaneseToken> tokens,
            bool insertWordSpaces)
        {
            rawText ??= "";
            if (tokens == null || tokens.Count == 0)
                return (rawText, new List<DisplayTokenSpan>(), null);

            var spans = new List<DisplayTokenSpan>(tokens.Count);
            if (!insertWordSpaces)
            {
                for (int i = 0; i < tokens.Count; i++)
                    spans.Add(new DisplayTokenSpan(tokens[i].Start, tokens[i].Length, tokens[i]));
                return (rawText, spans, null);
            }

            var sb = new StringBuilder(rawText.Length + tokens.Count);
            var inserted = new HashSet<int>();
            int prevEnd = 0;
            JapaneseToken prevTok = null;
            for (int i = 0; i < tokens.Count; i++)
            {
                var tok = tokens[i];
                if (tok.Start > prevEnd)
                {
                    sb.Append(rawText, prevEnd, tok.Start - prevEnd);
                }
                else if (prevTok != null && ShouldInsertSpace(prevTok, tok))
                {
                    inserted.Add(sb.Length);
                    sb.Append(' ');
                }

                int dStart = sb.Length;
                sb.Append(tok.Surface);
                spans.Add(new DisplayTokenSpan(dStart, tok.Surface.Length, tok));
                prevEnd = tok.Start + tok.Length;
                prevTok = tok;
            }
            if (prevEnd < rawText.Length)
                sb.Append(rawText, prevEnd, rawText.Length - prevEnd);

            return (sb.ToString(), spans, inserted.Count > 0 ? inserted : null);
        }

        public static bool IsKanji(char c) =>
            (c >= '\u4E00' && c <= '\u9FFF') ||
            (c >= '\u3400' && c <= '\u4DBF') ||
            c is '々' or '〆';

        public static bool HasKanji(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
                if (IsKanji(s[i])) return true;
            return false;
        }

        public static char ToHiraganaChar(char c) =>
            (c >= '\u30A1' && c <= '\u30F6') ? (char)(c - 0x60) : c;

        public static string ToHiragana(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var chars = new char[s.Length];
            for (int i = 0; i < s.Length; i++)
                chars[i] = ToHiraganaChar(s[i]);
            return new string(chars);
        }

        public static RubySplit SplitRuby(string surface, string katakanaReading)
        {
            surface ??= "";
            string hira = ToHiragana(katakanaReading);
            if (string.IsNullOrWhiteSpace(surface) || string.IsNullOrWhiteSpace(hira) || !HasKanji(surface))
                return new RubySplit("", "", "", surface);

            if (string.Equals(ToHiragana(surface), hira, StringComparison.Ordinal))
                return new RubySplit("", "", "", surface);

            int p = 0;
            while (p < surface.Length && p < hira.Length &&
                   !IsKanji(surface[p]) && ToHiraganaChar(surface[p]) == hira[p])
            {
                p++;
            }

            int s = 0;
            while (s < surface.Length - p && s < hira.Length - p)
            {
                char sc = surface[^(s + 1)];
                char rc = hira[^(s + 1)];
                if (IsKanji(sc) || ToHiraganaChar(sc) != rc) break;
                s++;
            }

            string prefix = surface[..p];
            string kanjiCore = surface[p..(surface.Length - s)];
            string coreReading = hira[p..(hira.Length - s)];
            string suffix = surface[(surface.Length - s)..];

            if (string.IsNullOrEmpty(kanjiCore) || string.IsNullOrEmpty(coreReading) || !HasKanji(kanjiCore))
                return new RubySplit("", surface, hira, "");

            return new RubySplit(prefix, kanjiCore, coreReading, suffix);
        }
    }
}