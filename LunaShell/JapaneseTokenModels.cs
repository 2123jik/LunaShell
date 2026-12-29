using System;
using System.Linq;

namespace LunaShell
{
    public sealed record DisplayTokenSpan(int DisplayStart, int DisplayLength, JapaneseToken Token);

    public sealed record RubySplit(string Prefix, string KanjiCore, string CoreReading, string Suffix);

    public sealed record JapaneseToken(
        int Start,
        int Length,
        string Surface,
        string DictionaryForm,
        string NormalizedForm,
        string ReadingForm,
        string Pos)
    {
        public string BestLookupForm
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(DictionaryForm) && DictionaryForm != "*")
                    return DictionaryForm.Trim();
                if (!string.IsNullOrWhiteSpace(NormalizedForm) && NormalizedForm != "*")
                    return NormalizedForm.Trim();
                return (Surface ?? "").Trim();
            }
        }

        public bool IsSkippable
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Surface)) return true;
                if (!string.IsNullOrEmpty(Pos) && (Pos.StartsWith("補助記号", StringComparison.Ordinal) || Pos.StartsWith("空白", StringComparison.Ordinal)))
                    return true;
                return Surface.All(c => char.IsWhiteSpace(c) || char.IsPunctuation(c) || char.IsSymbol(c));
            }
        }
    }
}