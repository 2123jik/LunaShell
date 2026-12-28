using System;
using System.Collections.Generic;
using System.Linq;

namespace LunaShell
{
    public sealed class LineDeduper
    {
        private sealed record Entry(string FullCompact, string TextCompact, int TextMeaningful, int FullMeaningful);

        private readonly int _windowSize;
        private readonly List<Entry> _recent = new List<Entry>();

        public LineDeduper(int windowSize = 500)
        {
            _windowSize = Math.Clamp(windowSize, 20, 2000);
        }

        public void SeedFromDesc(IEnumerable<DbLine> rowsDesc)
        {
            _recent.Clear();
            if (rowsDesc == null) return;
            foreach (var r in rowsDesc.Reverse())
                Remember(r.Speaker, r.Text);
        }

        public void Remember(string speaker, string text)
        {
            string textCompact = Compact(text);
            if (textCompact.Length == 0) return;
            string full = string.Concat(speaker ?? "", text ?? "");
            string fullCompact = Compact(full);
            _recent.Add(new Entry(fullCompact, textCompact, CountMeaningful(text), CountMeaningful(full)));
            if (_recent.Count > _windowSize)
                _recent.RemoveAt(0);
        }

        public bool IsDuplicate(string speaker, string text, out string reason)
        {
            reason = "";
            if (_recent.Count == 0) return false;

            string textCompact = Compact(text);
            if (textCompact.Length == 0) return false;

            string full = string.Concat(speaker ?? "", text ?? "");
            string fullCompact = Compact(full);
            int textMeaningful = CountMeaningful(text);

            // 1. 紧接上一条完全重复（含短句/标点）
            var latest = _recent[^1];
            if (latest.TextCompact == textCompact && (latest.FullCompact == fullCompact || string.IsNullOrEmpty(speaker)))
            {
                reason = "latest-exact";
                return true;
            }

            if (textMeaningful == 0) return false;

            // 2. 最近 15 句 / 整个窗口内的单句完全重放
            int recentStart = Math.Max(0, _recent.Count - 15);
            for (int i = _recent.Count - 1; i >= 0; i--)
            {
                var e = _recent[i];
                bool exact = e.TextCompact == textCompact || e.FullCompact == fullCompact || e.FullCompact == textCompact;
                if (!exact) continue;

                if (i >= recentStart && textMeaningful >= 6)
                {
                    reason = "recent-replay";
                    return true;
                }
                if (textMeaningful >= 12)
                {
                    reason = "db-exact";
                    return true;
                }
            }

            // 3. 多句拼接回文（Backlog 整屏爆发）与单句重复/带噪回放覆盖率检测
            string incoming = fullCompact;
            var covered = new bool[incoming.Length];
            int distinctLines = 0;
            int maxSingleKeyMeaningful = 0;
            int maxSingleMatchCount = 0;

            for (int i = _recent.Count - 1; i >= 0; i--)
            {
                var e = _recent[i];
                bool lineMatched = false;

                if (e.FullMeaningful >= 4 && e.FullCompact.Length <= incoming.Length &&
                    MarkMatches(incoming, e.FullCompact, covered, out int newFull, out int cntFull))
                {
                    if (newFull >= 4 || newFull * 2 >= e.FullCompact.Length) lineMatched = true;
                    if (e.FullMeaningful > maxSingleKeyMeaningful)
                    {
                        maxSingleKeyMeaningful = e.FullMeaningful;
                        maxSingleMatchCount = cntFull;
                    }
                    else if (e.FullMeaningful == maxSingleKeyMeaningful && cntFull > maxSingleMatchCount)
                    {
                        maxSingleMatchCount = cntFull;
                    }
                }

                if (e.TextCompact != e.FullCompact && e.TextMeaningful >= 4 && e.TextCompact.Length <= incoming.Length &&
                    MarkMatches(incoming, e.TextCompact, covered, out int newText, out int cntText))
                {
                    if (newText >= 4 || newText * 2 >= e.TextCompact.Length) lineMatched = true;
                    if (e.TextMeaningful > maxSingleKeyMeaningful)
                    {
                        maxSingleKeyMeaningful = e.TextMeaningful;
                        maxSingleMatchCount = cntText;
                    }
                    else if (e.TextMeaningful == maxSingleKeyMeaningful && cntText > maxSingleMatchCount)
                    {
                        maxSingleMatchCount = cntText;
                    }
                }

                if (lineMatched) distinctLines++;
            }

            if (distinctLines > 0)
            {
                int coveredChars = 0;
                int coveredMeaningful = 0;
                for (int i = 0; i < covered.Length; i++)
                {
                    if (!covered[i]) continue;
                    coveredChars++;
                    if (!IsPunctOnlyChar(incoming[i])) coveredMeaningful++;
                }

                double coverage = (double)coveredChars / incoming.Length;
                if (distinctLines >= 2 && coverage >= 0.70 && coveredMeaningful >= 12)
                {
                    reason = $"backlog-{distinctLines}lines-{coverage:P0}";
                    return true;
                }
                if (distinctLines >= 3 && coverage >= 0.55 && coveredMeaningful >= 16)
                {
                    reason = $"backlog-{distinctLines}lines-{coverage:P0}";
                    return true;
                }
                if (maxSingleKeyMeaningful >= 12 && coverage >= 0.80)
                {
                    reason = $"backlog-1line-{coverage:P0}";
                    return true;
                }
                if (maxSingleMatchCount >= 2 && maxSingleKeyMeaningful >= 6 && coverage >= 0.90)
                {
                    reason = "backlog-repeat";
                    return true;
                }
            }

            // 4. 被屏幕截断的长句片段（完全落入已有历史台词内部）
            if (textMeaningful >= 12)
            {
                for (int i = _recent.Count - 1; i >= 0; i--)
                {
                    var e = _recent[i];
                    if (e.TextCompact.Length > textCompact.Length &&
                        e.TextCompact.Contains(textCompact, StringComparison.Ordinal))
                    {
                        reason = "backlog-clipped";
                        return true;
                    }
                    if (e.FullCompact.Length > fullCompact.Length &&
                        e.FullCompact.Contains(fullCompact, StringComparison.Ordinal))
                    {
                        reason = "backlog-clipped";
                        return true;
                    }
                }
            }

            return false;
        }

        public static List<(DbLine Line, string Reason)> ScanGameDuplicates(long gameId, int windowSize = 500)
        {
            var rows = LineDb.QueryLinesForGameAsc(gameId);
            var deduper = new LineDeduper(windowSize);
            var hits = new List<(DbLine Line, string Reason)>();
            foreach (var row in rows)
            {
                if (deduper.IsDuplicate(row.Speaker, row.Text, out string reason))
                    hits.Add((row, reason));
                else
                    deduper.Remember(row.Speaker, row.Text);
            }
            return hits;
        }

        public static List<(DbLine Line, string Reason)> ScanAllGamesDuplicates(int windowSize = 500)
        {
            var all = new List<(DbLine Line, string Reason)>();
            foreach (var gid in LineDb.ListGameIds())
                all.AddRange(ScanGameDuplicates(gid, windowSize));
            return all;
        }

        private static bool MarkMatches(string incoming, string candidate, bool[] covered, out int newlyCovered, out int matchCount)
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

        private static string Compact(string s)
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

        private static int CountMeaningful(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if (!IsPunctOnlyChar(s[i])) n++;
            }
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