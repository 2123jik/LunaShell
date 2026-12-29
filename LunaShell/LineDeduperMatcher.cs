using System;
using System.Collections.Generic;

namespace LunaShell
{
    internal static class LineDeduperMatcher
    {
        public static bool IsRepeatedKnownUnit(List<DeduperEntry> recent, string incoming, out string reason)
        {
            reason = "";
            int len = incoming.Length;
            if (len < 8) return false;

            for (int reps = 2; reps <= 6; reps++)
            {
                if (len % reps != 0) continue;
                int uLen = len / reps;
                if (uLen < 4) break;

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
                if (LineTextNormalizer.CountMeaningful(unit) < 4) continue;
                for (int i = recent.Count - 1; i >= 0; i--)
                {
                    if (recent[i].TextCompact == unit || recent[i].FullCompact == unit)
                    {
                        reason = $"backlog-repeat-x{reps}";
                        return true;
                    }
                }
            }
            return false;
        }

        public static bool MatchBacklogCoverage(
            List<DeduperEntry> recent,
            string incoming,
            bool[] covered,
            out string reason)
        {
            reason = "";
            int distinctLines = 0;

            for (int i = recent.Count - 1; i >= 0; i--)
            {
                var e = recent[i];
                bool lineMatched = false;

                bool fullEligible = e.FullMeaningful >= 3 || e.FullCompact.Length >= 4;
                if (fullEligible && e.FullCompact.Length <= incoming.Length &&
                    LineTextNormalizer.MarkMatches(incoming, e.FullCompact, covered, out int newFull, out _))
                {
                    if (newFull >= 4 || newFull * 2 >= e.FullCompact.Length) lineMatched = true;
                }

                bool textEligible = e.TextMeaningful >= 3 || e.TextCompact.Length >= 4;
                if (e.TextCompact != e.FullCompact && textEligible && e.TextCompact.Length <= incoming.Length &&
                    LineTextNormalizer.MarkMatches(incoming, e.TextCompact, covered, out int newText, out _))
                {
                    if (newText >= 4 || newText * 2 >= e.TextCompact.Length) lineMatched = true;
                }

                if (lineMatched) distinctLines++;
            }

            if (distinctLines < 2) return false;

            LineTextNormalizer.ComputeCoverage(incoming, covered, out int coveredChars, out int coveredMeaningful);
            double coverage = (double)coveredChars / incoming.Length;

            if (coveredMeaningful >= 32) { reason = $"backlog-{distinctLines}lines-{coveredMeaningful}ch"; return true; }
            if (coverage >= 0.70 && coveredMeaningful >= 12) { reason = $"backlog-{distinctLines}lines-{coverage:P0}"; return true; }
            if (distinctLines >= 3 && coverage >= 0.55 && coveredMeaningful >= 16) { reason = $"backlog-{distinctLines}lines-{coverage:P0}"; return true; }
            if (coverage >= 0.85 && coveredChars >= 8) { reason = $"backlog-{distinctLines}lines-{coverage:P0}"; return true; }
            return false;
        }

        public static bool MatchNgramCoverage(
            Dictionary<string, HashSet<long>> gramSources,
            string incoming,
            bool[] covered,
            out string reason)
        {
            reason = "";
            if (incoming.Length < 20 || gramSources.Count == 0) return false;

            var hitSources = new HashSet<long>();
            for (int i = 0; i <= incoming.Length - LineTextNormalizer.GramLen; i++)
            {
                bool allCovered = true;
                for (int j = i; j < i + LineTextNormalizer.GramLen; j++)
                    if (!covered[j]) { allCovered = false; break; }
                if (allCovered) continue;

                string gram = incoming.Substring(i, LineTextNormalizer.GramLen);
                if (gramSources.TryGetValue(gram, out var sources) && sources.Count > 0)
                {
                    foreach (long id in sources) hitSources.Add(id);
                    for (int j = i; j < i + LineTextNormalizer.GramLen; j++)
                        covered[j] = true;
                }
            }
            if (hitSources.Count < 2) return false;

            LineTextNormalizer.ComputeCoverage(incoming, covered, out int gramChars, out int gramMeaningful);
            double gramCoverage = (double)gramChars / incoming.Length;
            if ((gramCoverage >= 0.72 && gramMeaningful >= 20) ||
                (incoming.Length >= 40 && gramCoverage >= 0.65 && gramMeaningful >= 24))
            {
                reason = $"backlog-ngram-{gramCoverage:P0}";
                return true;
            }
            return false;
        }
    }
}