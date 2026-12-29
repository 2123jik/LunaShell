using System;
using System.Collections.Generic;
using System.Linq;

namespace LunaShell
{
    public sealed class LineDeduper
    {
        private readonly int _windowSize;
        private readonly List<DeduperEntry> _recent = new List<DeduperEntry>();
        private readonly Dictionary<string, HashSet<long>> _gramSources = new Dictionary<string, HashSet<long>>(StringComparer.Ordinal);
        private long _nextSeqId = 1;
        private long _pendingScrollSeq = -1;
        private long _activeScrollSeq = -1;
        private int _nonDupStreak;

        public LineDeduper(int windowSize = 500)
        {
            _windowSize = Math.Clamp(windowSize, 20, 2000);
        }

        public void SeedFromDesc(IEnumerable<DbLine> rowsDesc)
        {
            _recent.Clear();
            _gramSources.Clear();
            _nextSeqId = 1;
            _pendingScrollSeq = -1;
            _activeScrollSeq = -1;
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
            long seqId = _nextSeqId++;

            foreach (var g in grams)
            {
                if (!_gramSources.TryGetValue(g, out var set))
                {
                    set = new HashSet<long>();
                    _gramSources[g] = set;
                }
                set.Add(seqId);
            }

            _recent.Add(new DeduperEntry(
                seqId,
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
                    if (_gramSources.TryGetValue(g, out var set))
                    {
                        set.Remove(evicted.SeqId);
                        if (set.Count == 0) _gramSources.Remove(g);
                    }
                }
            }

            if (resetScrollState)
            {
                _nonDupStreak++;
                if (_nonDupStreak >= 2)
                    _activeScrollSeq = -1;
            }
        }

        public bool IsDuplicate(string speaker, string text, out string reason, bool mouseWheelArmed = false)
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
                _nonDupStreak = 0;
                reason = "latest-exact";
                return true;
            }

            if (textMeaningful == 0)
            {
                _pendingScrollSeq = -1;
                return false;
            }

            if (TryMatchSequentialScroll(textCompact, fullCompact, textMeaningful, mouseWheelArmed, out reason))
                return true;

            if (LineDeduperMatcher.IsRepeatedKnownUnit(_recent, textCompact, out reason) ||
                (fullCompact != textCompact && LineDeduperMatcher.IsRepeatedKnownUnit(_recent, fullCompact, out reason)))
            {
                _nonDupStreak = 0;
                return true;
            }

            string incoming = fullCompact;
            var covered = new bool[incoming.Length];
            if (LineDeduperMatcher.MatchBacklogCoverage(_recent, incoming, covered, out reason) ||
                LineDeduperMatcher.MatchNgramCoverage(_gramSources, incoming, covered, out reason))
            {
                _nonDupStreak = 0;
                return true;
            }

            return false;
        }

        private bool TryMatchSequentialScroll(string textCompact, string fullCompact, int textMeaningful, bool mouseWheelArmed, out string reason)
        {
            reason = "";
            if (textMeaningful < 2)
            {
                _pendingScrollSeq = -1;
                return false;
            }

            long firstMatchedSeq = -1;
            for (int i = _recent.Count - 1; i >= 0; i--)
            {
                var e = _recent[i];
                bool exact = e.TextCompact == textCompact || e.FullCompact == fullCompact || e.FullCompact == textCompact;
                if (!exact) continue;

                if (firstMatchedSeq < 0) firstMatchedSeq = e.SeqId;

                if (_activeScrollSeq >= 0 && Math.Abs(e.SeqId - _activeScrollSeq) <= 3)
                {
                    _activeScrollSeq = e.SeqId;
                    _pendingScrollSeq = -1;
                    _nonDupStreak = 0;
                    reason = "backlog-scroll";
                    return true;
                }

                if (_pendingScrollSeq >= 0 && e.SeqId != _pendingScrollSeq && Math.Abs(e.SeqId - _pendingScrollSeq) <= 2)
                {
                    _activeScrollSeq = e.SeqId;
                    _pendingScrollSeq = -1;
                    _nonDupStreak = 0;
                    reason = "backlog-scroll";
                    return true;
                }
            }

            if (mouseWheelArmed && firstMatchedSeq >= 0)
            {
                _activeScrollSeq = firstMatchedSeq;
                _pendingScrollSeq = -1;
                _nonDupStreak = 0;
                reason = "backlog-mouse-wheel";
                return true;
            }

            _pendingScrollSeq = firstMatchedSeq;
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
    }
}