using System;
using System.Collections.Generic;
using System.Linq;

namespace LunaShell
{
    public sealed class LineDeduper
    {
        private readonly int _windowSize;
        private readonly List<DeduperEntry> _recent = new List<DeduperEntry>();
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
            string textCompact = LineTextNormalizer.Compact(text);
            if (textCompact.Length == 0) return;
            string full = string.Concat(speaker ?? "", text ?? "");
            string fullCompact = LineTextNormalizer.Compact(full);
            string[] grams = LineTextNormalizer.BuildGrams(textCompact, fullCompact);
            foreach (var g in grams)
                _gramCounts[g] = _gramCounts.TryGetValue(g, out int cnt) ? cnt + 1 : 1;

            _recent.Add(new DeduperEntry(
                fullCompact,
                textCompact,
                LineTextNormalizer.CountMeaningful(text),
                LineTextNormalizer.CountMeaningful(full),
                grams));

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

            string textCompact = LineTextNormalizer.Compact(text);
            if (textCompact.Length == 0) return false;

            string full = string.Concat(speaker ?? "", text ?? "");
            string fullCompact = LineTextNormalizer.Compact(full);
            int textMeaningful = LineTextNormalizer.CountMeaningful(text);

            var latest = _recent[^1];
            if (latest.TextCompact == textCompact && (latest.FullCompact == fullCompact || string.IsNullOrEmpty(speaker)))
            {
                MarkMatched(_recent.Count - 1);
                reason = "latest-exact";
                return true;
            }

            if (textMeaningful == 0) return false;

            int recentStart = Math.Max(0, _recent.Count - 30);
            for (int i = _recent.Count - 1; i >= 0; i--)
            {
                var e = _recent[i];
                bool exact = e.TextCompact == textCompact || e.FullCompact == fullCompact || e.FullCompact == textCompact;
                if (!exact) continue;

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

            if (LineDeduperMatcher.IsRepeatedKnownUnit(_recent, textCompact, out int repIdx, out reason) ||
                (fullCompact != textCompact && LineDeduperMatcher.IsRepeatedKnownUnit(_recent, fullCompact, out repIdx, out reason)))
            {
                MarkMatched(repIdx);
                return true;
            }

            string incoming = fullCompact;
            var covered = new bool[incoming.Length];
            if (LineDeduperMatcher.MatchBacklogCoverage(_recent, incoming, covered, out int covIdx, out reason))
            {
                MarkMatched(covIdx);
                return true;
            }

            if (LineDeduperMatcher.MatchNgramCoverage(_gramCounts, incoming, covered, out reason))
            {
                _nonDupStreak = 0;
                return true;
            }

            if (LineDeduperMatcher.MatchClippedFragment(_recent, textCompact, fullCompact, textMeaningful, out int clipIdx))
            {
                MarkMatched(clipIdx);
                reason = "backlog-clipped";
                return true;
            }

            return false;
        }

        private void MarkMatched(int idx)
        {
            _lastMatchedIndex = idx;
            _nonDupStreak = 0;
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
    }
}