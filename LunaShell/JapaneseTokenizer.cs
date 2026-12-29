using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using SudachiSharp;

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

    public static class JapaneseTokenizerService
    {
        private static readonly object _sync = new object();
        private static SudachiDictionary _dict;
        private static string _loadedDictPath = "";
        private static string _statusMessage = "未加载词典";
        private static bool _loading;

        private static bool _metaProbed;
        private static PropertyInfo _propDictForm;
        private static MethodInfo _methDictForm;
        private static PropertyInfo _propPos;
        private static MethodInfo _methPos;

        public static string DefaultDictDir => Path.Combine(AppContext.BaseDirectory, "data", "sudachi");

        public static bool IsAvailable
        {
            get { lock (_sync) return _dict != null; }
        }

        public static string StatusMessage
        {
            get { lock (_sync) return _statusMessage; }
        }

        public static string ResolveDictPath()
        {
            string cfg = (SharedWebViewEnv.Config.SudachiDictPath ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(cfg))
            {
                string full = Path.IsPathRooted(cfg) ? cfg : Path.GetFullPath(cfg, AppContext.BaseDirectory);
                if (File.Exists(full)) return full;
            }

            string[] candidates =
            {
                Path.Combine(DefaultDictDir, "system_core.dic"),
                Path.Combine(DefaultDictDir, "system_small.dic"),
                Path.Combine(DefaultDictDir, "system_full.dic"),
                Path.Combine(AppContext.BaseDirectory, "sudachi", "system_core.dic"),
                Path.Combine(AppContext.BaseDirectory, "system_core.dic")
            };
            return candidates.FirstOrDefault(File.Exists) ?? "";
        }

        public static void WarmupInBackground(Action onDone = null)
        {
            if (!SharedWebViewEnv.Config.SudachiEnabled) return;
            lock (_sync)
            {
                if (_loading) return;
                _loading = true;
            }

            _ = Task.Run(() =>
            {
                try { EnsureLoaded(); }
                finally
                {
                    lock (_sync) _loading = false;
                    onDone?.Invoke();
                }
            });
        }

        public static void ReloadInBackground(Action onDone = null)
        {
            lock (_sync)
            {
                _dict = null;
                _loadedDictPath = "";
                _statusMessage = "正在加载词典...";
            }
            WarmupInBackground(onDone);
        }

        public static bool EnsureLoaded()
        {
            if (!SharedWebViewEnv.Config.SudachiEnabled)
            {
                lock (_sync) _statusMessage = "已禁用";
                return false;
            }

            string path = ResolveDictPath();
            if (string.IsNullOrEmpty(path))
            {
                lock (_sync)
                {
                    _dict = null;
                    _loadedDictPath = "";
                    _statusMessage = "未找到 Sudachi V1 词典，请将 system_core.dic 放入 data\\sudachi\\";
                }
                return false;
            }

            lock (_sync)
            {
                if (_dict != null && string.Equals(_loadedDictPath, path, StringComparison.OrdinalIgnoreCase))
                    return true;

                try
                {
                    var loaded = SudachiDictionary.Load(path);
                    _dict = loaded;
                    _loadedDictPath = path;
                    _statusMessage = $"已就绪: {Path.GetFileName(path)}";
                    AppLog.Write($"[Sudachi] 已加载词典: {path}");
                    return true;
                }
                catch (Exception ex)
                {
                    _dict = null;
                    _loadedDictPath = "";
                    _statusMessage = $"词典加载失败（需 V1 格式）: {ex.Message}";
                    AppLog.Write($"[Sudachi] 词典加载失败: {ex.Message}");
                    return false;
                }
            }
        }

        public static IReadOnlyList<JapaneseToken> Tokenize(string text)
        {
            if (string.IsNullOrEmpty(text) || !SharedWebViewEnv.Config.SudachiEnabled)
                return Array.Empty<JapaneseToken>();

            if (!EnsureLoaded())
                return Array.Empty<JapaneseToken>();

            var result = new List<JapaneseToken>();
            lock (_sync)
            {
                if (_dict == null) return result;
                int cursor = 0;
                foreach (var m in _dict.Tokenize(text))
                {
                    string surf = m.Surface ?? "";
                    if (surf.Length == 0) continue;

                    ProbeMorphemeType(m.GetType());
                    string dictForm = ReadStringMember(m, _propDictForm, _methDictForm);
                    string pos = ReadPos(m);

                    int idx = text.IndexOf(surf, cursor, StringComparison.Ordinal);
                    if (idx < 0) continue;

                    result.Add(new JapaneseToken(
                        idx,
                        surf.Length,
                        surf,
                        dictForm,
                        m.NormalizedForm ?? "",
                        m.ReadingForm ?? "",
                        pos));
                    cursor = idx + surf.Length;
                }
            }
            return result;
        }

        public static JapaneseToken FindTokenAt(IReadOnlyList<JapaneseToken> tokens, int charIndex)
        {
            if (tokens == null || tokens.Count == 0 || charIndex < 0) return null;
            for (int i = 0; i < tokens.Count; i++)
            {
                var t = tokens[i];
                if (charIndex >= t.Start && charIndex < t.Start + t.Length)
                    return t;
            }
            return null;
        }

        public static DisplayTokenSpan FindDisplayTokenAt(IReadOnlyList<DisplayTokenSpan> spans, int charIndex)
        {
            if (spans == null || spans.Count == 0 || charIndex < 0) return null;
            for (int i = 0; i < spans.Count; i++)
            {
                var s = spans[i];
                if (charIndex >= s.DisplayStart && charIndex < s.DisplayStart + s.DisplayLength)
                    return s;
            }
            return null;
        }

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
            rawText ??= "";
            if (tokens == null || tokens.Count == 0)
                return (rawText, new List<DisplayTokenSpan>());

            var spans = new List<DisplayTokenSpan>(tokens.Count);
            if (!insertWordSpaces)
            {
                for (int i = 0; i < tokens.Count; i++)
                    spans.Add(new DisplayTokenSpan(tokens[i].Start, tokens[i].Length, tokens[i]));
                return (rawText, spans);
            }

            var sb = new StringBuilder(rawText.Length + tokens.Count);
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

            return (sb.ToString(), spans);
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

        private static void ProbeMorphemeType(Type t)
        {
            if (_metaProbed) return;
            _metaProbed = true;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
            _propDictForm = t.GetProperty("DictionaryForm", flags);
            if (_propDictForm == null) _methDictForm = t.GetMethod("DictionaryForm", flags, null, Type.EmptyTypes, null);
            _propPos = t.GetProperty("PartOfSpeech", flags);
            if (_propPos == null) _methPos = t.GetMethod("PartOfSpeech", flags, null, Type.EmptyTypes, null);
        }

        private static string ReadStringMember(object obj, PropertyInfo prop, MethodInfo meth)
        {
            try
            {
                if (prop != null) return prop.GetValue(obj)?.ToString() ?? "";
                if (meth != null) return meth.Invoke(obj, null)?.ToString() ?? "";
            }
            catch { }
            return "";
        }

        private static string ReadPos(object obj)
        {
            try
            {
                object val = _propPos != null ? _propPos.GetValue(obj) : _methPos?.Invoke(obj, null);
                if (val == null) return "";
                if (val is string s) return s;
                if (val is IEnumerable en)
                {
                    var parts = new List<string>();
                    foreach (var item in en)
                    {
                        string str = item?.ToString();
                        if (!string.IsNullOrEmpty(str)) parts.Add(str);
                    }
                    return string.Join(",", parts);
                }
                return val.ToString() ?? "";
            }
            catch { return ""; }
        }
    }
}