using System;
using System.Collections.Generic;

namespace LunaShell
{
    internal static class LineDeduperMatcher
    {
        public static bool IsRepeatedKnownUnit(List<DeduperEntry> recent, string incoming, out int matchedIdx, out string reason)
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
                if (LineTextNormalizer.CountMeaningful(unit) < 2) continue;
                for (int i = recent.Count - 1; i >= 0; i--)
                {
                    if (recent[i].TextCompact == unit || recent[i].FullCompact == unit)
                    {
                        matchedIdx = i;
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
            out int matchedIdx,
            out string reason)
        {
            matchedIdx = -1;
            reason = "";
            int distinctLines = 0;
            int maxSingleKeyMeaningful = 0;
            int maxSingleMatchCount = 0;

            for (int i = recent.Count - 1; i >= 0; i--)
            {
                var e = recent[i];
                bool lineMatched = false;

                bool fullEligible = e.FullMeaningful >= 3 || e.FullCompact.Length >= 4;
                if (fullEligible && e.FullCompact.Length <= incoming.Length &&
                    LineTextNormalizer.MarkMatches(incoming, e.FullCompact, covered, out int newFull, out int cntFull))
                {
                    if (newFull >= 4 || newFull * 2 >= e.FullCompact.Length) lineMatched = true;
                    UpdateMax(e.FullMeaningful, cntFull, ref maxSingleKeyMeaningful, ref maxSingleMatchCount);
                }

                bool textEligible = e.TextMeaningful >= 3 || e.TextCompact.Length >= 4;
                if (e.TextCompact != e.FullCompact && textEligible && e.TextCompact.Length <= incoming.Length &&
                    LineTextNormalizer.MarkMatches(incoming, e.TextCompact, covered, out int newText, out int cntText))
                {
                    if (newText >= 4 || newText * 2 >= e.TextCompact.Length) lineMatched = true;
                    UpdateMax(e.TextMeaningful, cntText, ref maxSingleKeyMeaningful, ref maxSingleMatchCount);
                }

                if (lineMatched)
                {
                    distinctLines++;
                    if (matchedIdx < 0) matchedIdx = i;
                }
            }

            if (distinctLines == 0) return false;
            LineTextNormalizer.ComputeCoverage(incoming, covered, out int coveredChars, out int coveredMeaningful);
            double coverage = (double)coveredChars / incoming.Length;

            if (distinctLines >= 2 && coveredMeaningful >= 32) { reason = $"backlog-{distinctLines}lines-{coveredMeaningful}ch"; return true; }
            if (distinctLines >= 2 && coverage >= 0.70 && coveredMeaningful >= 12) { reason = $"backlog-{distinctLines}lines-{coverage:P0}"; return true; }
            if (distinctLines >= 3 && coverage >= 0.55 && coveredMeaningful >= 16) { reason = $"backlog-{distinctLines}lines-{coverage:P0}"; return true; }
            if (distinctLines >= 2 && coverage >= 0.85 && coveredChars >= 8) { reason = $"backlog-{distinctLines}lines-{coverage:P0}"; return true; }
            if (maxSingleKeyMeaningful >= 12 && coverage >= 0.80) { reason = $"backlog-1line-{coverage:P0}"; return true; }
            if (maxSingleMatchCount >= 2 && maxSingleKeyMeaningful >= 6 && coverage >= 0.90) { reason = "backlog-repeat"; return true; }
            return false;
        }

        public static bool MatchNgramCoverage(
            Dictionary<string, int> gramCounts,
            string incoming,
            bool[] covered,
            out string reason)
        {
            reason = "";
            if (incoming.Length < 14 || gramCounts.Count == 0) return false;

            bool anyGramHit = false;
            for (int i = 0; i <= incoming.Length - LineTextNormalizer.GramLen; i++)
            {
                bool allCovered = true;
                for (int j = i; j < i + LineTextNormalizer.GramLen; j++)
                    if (!covered[j]) { allCovered = false; break; }
                if (allCovered) continue;

                string gram = incoming.Substring(i, LineTextNormalizer.GramLen);
                if (gramCounts.ContainsKey(gram))
                {
                    anyGramHit = true;
                    for (int j = i; j < i + LineTextNormalizer.GramLen; j++)
                        covered[j] = true;
                }
            }
            if (!anyGramHit) return false;

            LineTextNormalizer.ComputeCoverage(incoming, covered, out int gramChars, out int gramMeaningful);
            double gramCoverage = (double)gramChars / incoming.Length;
            if ((gramCoverage >= 0.72 && gramMeaningful >= 12) ||
                (incoming.Length >= 40 && gramCoverage >= 0.65 && gramMeaningful >= 24))
            {
                reason = $"backlog-ngram-{gramCoverage:P0}";
                return true;
            }
            return false;
        }

        public static bool MatchClippedFragment(
            List<DeduperEntry> recent,
            string textCompact,
            string fullCompact,
            int textMeaningful,
            out int matchedIdx)
        {
            matchedIdx = -1;
            if (textMeaningful < 12) return false;
            for (int i = recent.Count - 1; i >= 0; i--)
            {
                var e = recent[i];
                if ((e.TextCompact.Length > textCompact.Length && e.TextCompact.Contains(textCompact, StringComparison.Ordinal)) ||
                    (e.FullCompact.Length > fullCompact.Length && e.FullCompact.Contains(fullCompact, StringComparison.Ordinal)))
                {
                    matchedIdx = i;
                    return true;
                }
            }
            return false;
        }

        private static void UpdateMax(int meaningful, int cnt, ref int maxMeaningful, ref int maxCount)
        {
            if (meaningful > maxMeaningful) { maxMeaningful = meaningful; maxCount = cnt; }
            else if (meaningful == maxMeaningful && cnt > maxCount) maxCount = cnt;
        }
    }
}