using System;
using System.Collections.Generic;
using System.Linq;

namespace LunaShell
{
    public sealed class LineDeduper
    {
        private const int GramLen = 8;

        private sealed record Entry(
            string FullCompact,
            string TextCompact,
            int TextMeaningful,
            int FullMeaningful,
            string[] Grams);

        private readonly int _windowSize;
        private readonly List<Entry> _recent = new List<Entry>();
        private readonly Dictionary<string, int> _gramCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private int _lastMatchedIndex = -1;
        private int _nonDupStreak;

        public LineDeduper(int windowSize = 500)
        {
            _windowSize = Math.Clamp(windowSize, 20, 2000);
        }

        public void SeedFromDesc(IEnumerable<DbLine> rowsDesc)
        {
            _recent.Clear();
            _gramCounts.Clear();
            _lastMatchedIndex = -1;
            _nonDupStreak = 0;
            if (rowsDesc == null) return;
            foreach (var r in rowsDesc.Reverse())
                RememberInternal(r.Speaker, r.Text, resetScrollState: false);
        }

        public void Remember(string speaker, string text) => RememberInternal(speaker, text, resetScrollState: true);

        private void RememberInternal(string speaker, string text, bool resetScrollState)
        {
            string textCompact = Compact(text);
            if (textCompact.Length == 0) return;
            string full = string.Concat(speaker ?? "", text ?? "");
            string fullCompact = Compact(full);
            string[] grams = BuildGrams(textCompact, fullCompact);
            foreach (var g in grams)
                _gramCounts[g] = _gramCounts.TryGetValue(g, out int cnt) ? cnt + 1 : 1;

            _recent.Add(new Entry(fullCompact, textCompact, CountMeaningful(text), CountMeaningful(full), grams));
            if (_recent.Count > _windowSize)
            {
                var evicted = _recent[0];
                _recent.RemoveAt(0);
                foreach (var g in evicted.Grams)
                {
                    if (_gramCounts.TryGetValue(g, out int cnt))
                    {
                        if (cnt <= 1) _gramCounts.Remove(g);
                        else _gramCounts[g] = cnt - 1;
                    }
                }
                if (_lastMatchedIndex >= 0) _lastMatchedIndex--;
            }

            if (resetScrollState)
            {
                _nonDupStreak++;
                if (_nonDupStreak >= 2)
                    _lastMatchedIndex = -1;
            }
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
                MarkMatched(_recent.Count - 1);
                reason = "latest-exact";
                return true;
            }

            if (textMeaningful == 0) return false;

            // 2. 单句完全重放（连续上下翻阅 + 近期 30 句 + 全窗口长句）
            int recentStart = Math.Max(0, _recent.Count - 30);
            for (int i = _recent.Count - 1; i >= 0; i--)
            {
                var e = _recent[i];
                bool exact = e.TextCompact == textCompact || e.FullCompact == fullCompact || e.FullCompact == textCompact;
                if (!exact) continue;

                // 连续翻阅历史记录（相邻 ±4 条内），短句（如「ふむ……」「むむ！」）同样拦截
                if (_lastMatchedIndex >= 0 && Math.Abs(i - _lastMatchedIndex) <= 4 && textMeaningful >= 2)
                {
                    MarkMatched(i);
                    reason = "backlog-scroll";
                    return true;
                }
                if (i >= recentStart && (textMeaningful >= 6 || (textMeaningful >= 5 && textCompact.Length >= 7)))
                {
                    MarkMatched(i);
                    reason = "recent-replay";
                    return true;
                }
                if (textMeaningful >= 12)
                {
                    MarkMatched(i);
                    reason = "db-exact";
                    return true;
                }
            }

            // 3. 历史短句自重复拼接（如「ふむ……」　「ふむ……」重复出现）
            if (IsRepeatedKnownUnit(textCompact, out int repIdx, out reason) ||
                (fullCompact != textCompact && IsRepeatedKnownUnit(fullCompact, out repIdx, out reason)))
            {
                MarkMatched(repIdx);
                return true;
            }

            // 4. 多句拼接回文（Backlog 整屏爆发）与单句重复/带噪回放覆盖率检测
            string incoming = fullCompact;
            var covered = new bool[incoming.Length];
            int distinctLines = 0;
            int maxSingleKeyMeaningful = 0;
            int maxSingleMatchCount = 0;
            int firstMatchedIdx = -1;

            for (int i = _recent.Count - 1; i >= 0; i--)
            {
                var e = _recent[i];
                bool lineMatched = false;

                bool fullEligible = e.FullMeaningful >= 3 || e.FullCompact.Length >= 4;
                if (fullEligible && e.FullCompact.Length <= incoming.Length &&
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

                bool textEligible = e.TextMeaningful >= 3 || e.TextCompact.Length >= 4;
                if (e.TextCompact != e.FullCompact && textEligible && e.TextCompact.Length <= incoming.Length &&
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

                if (lineMatched)
                {
                    distinctLines++;
                    if (firstMatchedIdx < 0) firstMatchedIdx = i;
                }
            }

            if (distinctLines > 0)
            {
                ComputeCoverage(incoming, covered, out int coveredChars, out int coveredMeaningful);
                double coverage = (double)coveredChars / incoming.Length;

                // 命中 >=2 条且覆盖有效字 >=32（即使其中夹杂注音差异句或被截断的新句），判定为 Backlog 整屏回文
                if (distinctLines >= 2 && coveredMeaningful >= 32)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-{distinctLines}lines-{coveredMeaningful}ch";
                    return true;
                }
                if (distinctLines >= 2 && coverage >= 0.70 && coveredMeaningful >= 12)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-{distinctLines}lines-{coverage:P0}";
                    return true;
                }
                if (distinctLines >= 3 && coverage >= 0.55 && coveredMeaningful >= 16)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-{distinctLines}lines-{coverage:P0}";
                    return true;
                }
                if (distinctLines >= 2 && coverage >= 0.85 && coveredChars >= 8)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-{distinctLines}lines-{coverage:P0}";
                    return true;
                }
                if (maxSingleKeyMeaningful >= 12 && coverage >= 0.80)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-1line-{coverage:P0}";
                    return true;
                }
                if (maxSingleMatchCount >= 2 && maxSingleKeyMeaningful >= 6 && coverage >= 0.90)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = "backlog-repeat";
                    return true;
                }
            }

            // 5. 8-gram 滑窗容错覆盖率检测（解决中间漏抓注音词如「反物」「駕籠」或被拆行导致整句匹配失效）
            if (incoming.Length >= 14 && _gramCounts.Count > 0)
            {
                bool anyGramHit = false;
                for (int i = 0; i <= incoming.Length - GramLen; i++)
                {
                    bool allCovered = true;
                    for (int j = i; j < i + GramLen; j++)
                    {
                        if (!covered[j]) { allCovered = false; break; }
                    }
                    if (allCovered) continue;

                    string gram = incoming.Substring(i, GramLen);
                    if (_gramCounts.ContainsKey(gram))
                    {
                        anyGramHit = true;
                        for (int j = i; j < i + GramLen; j++)
                            covered[j] = true;
                    }
                }

                if (anyGramHit)
                {
                    ComputeCoverage(incoming, covered, out int gramChars, out int gramMeaningful);
                    double gramCoverage = (double)gramChars / incoming.Length;
                    if ((gramCoverage >= 0.72 && gramMeaningful >= 12) ||
                        (incoming.Length >= 40 && gramCoverage >= 0.65 && gramMeaningful >= 24))
                    {
                        _nonDupStreak = 0;
                        reason = $"backlog-ngram-{gramCoverage:P0}";
                        return true;
                    }
                }
            }

            // 6. 被屏幕截断的长句片段（完全落入已有历史台词内部）
            if (textMeaningful >= 12)
            {
                for (int i = _recent.Count - 1; i >= 0; i--)
                {
                    var e = _recent[i];
                    if (e.TextCompact.Length > textCompact.Length &&
                        e.TextCompact.Contains(textCompact, StringComparison.Ordinal))
                    {
                        MarkMatched(i);
                        reason = "backlog-clipped";
                        return true;
                    }
                    if (e.FullCompact.Length > fullCompact.Length &&
                        e.FullCompact.Contains(fullCompact, StringComparison.Ordinal))
                    {
                        MarkMatched(i);
                        reason = "backlog-clipped";
                        return true;
                    }
                }
            }

            return false;
        }

        private void MarkMatched(int idx)
        {
            _lastMatchedIndex = idx;
            _nonDupStreak = 0;
        }

        private bool IsRepeatedKnownUnit(string incoming, out int matchedIdx, out string reason)
        {
            matchedIdx = -1;
            reason = "";
            int len = incoming.Length;
            if (len < 4) return false;

            for (int reps = 2; reps <= 6; reps++)
            {
                if (len % reps != 0) continue;
                int uLen = len / reps;
                if (uLen < 2) break;

                bool allSame = true;
                for (int r = 1; r < reps; r++)
                {
                    if (!incoming.AsSpan(0, uLen).SequenceEqual(incoming.AsSpan(r * uLen, uLen)))
                    {
                        allSame = false;
                        break;
                    }
                }
                if (!allSame) continue;

                string unit = incoming.Substring(0, uLen);
                if (CountMeaningful(unit) < 2) continue;
                for (int i = _recent.Count - 1; i >= 0; i--)
                {
                    if (_recent[i].TextCompact == unit || _recent[i].FullCompact == unit)
                    {
                        matchedIdx = i;
                        reason = $"backlog-repeat-x{reps}";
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

        private static string[] BuildGrams(string textCompact, string fullCompact)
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

        private static void ComputeCoverage(string incoming, bool[] covered, out int coveredChars, out int coveredMeaningful)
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