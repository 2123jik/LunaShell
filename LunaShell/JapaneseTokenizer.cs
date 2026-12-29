using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using SudachiSharp;

namespace LunaShell
{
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
        public static bool IsAvailable { get { lock (_sync) return _dict != null; } }
        public static string StatusMessage { get { lock (_sync) return _statusMessage; } }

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
                    _dict = SudachiDictionary.Load(path);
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
            if (string.IsNullOrEmpty(text) || !SharedWebViewEnv.Config.SudachiEnabled || !EnsureLoaded())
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
                    int idx = text.IndexOf(surf, cursor, StringComparison.Ordinal);
                    if (idx < 0) continue;

                    result.Add(new JapaneseToken(
                        idx, surf.Length, surf,
                        ReadStringMember(m, _propDictForm, _methDictForm),
                        m.NormalizedForm ?? "",
                        m.ReadingForm ?? "",
                        ReadPos(m)));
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
                if (charIndex >= t.Start && charIndex < t.Start + t.Length) return t;
            }
            return null;
        }

        public static DisplayTokenSpan FindDisplayTokenAt(IReadOnlyList<DisplayTokenSpan> spans, int charIndex)
        {
            if (spans == null || spans.Count == 0 || charIndex < 0) return null;
            for (int i = 0; i < spans.Count; i++)
            {
                var s = spans[i];
                if (charIndex >= s.DisplayStart && charIndex < s.DisplayStart + s.DisplayLength) return s;
            }
            return null;
        }

        private static void ProbeMorphemeType(Type t)
        {
            if (_metaProbed) return;
            _metaProbed = true;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
            _propDictForm = t.GetProperty("DictionaryForm", flags);
            _methDictForm ??= _propDictForm == null ? t.GetMethod("DictionaryForm", flags, null, Type.EmptyTypes, null) : null;
            _propPos = t.GetProperty("PartOfSpeech", flags);
            _methPos ??= _propPos == null ? t.GetMethod("PartOfSpeech", flags, null, Type.EmptyTypes, null) : null;
        }

        private static string ReadStringMember(object obj, PropertyInfo prop, MethodInfo meth)
        {
            try { return (prop != null ? prop.GetValue(obj) : meth?.Invoke(obj, null))?.ToString() ?? ""; }
            catch { return ""; }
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