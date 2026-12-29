using System;
using System.Collections.Generic;
using System.IO;

namespace LunaShell
{
    public static class TextScriptEngine
    {
        private static readonly object _lock = new object();
        private static readonly Dictionary<string, ScriptRuntime> _cache = new Dictionary<string, ScriptRuntime>(StringComparer.OrdinalIgnoreCase);
        private static FileSystemWatcher _watcher;

        public const string DefaultScriptContent = TextScriptDefaults.DefaultScriptContent;
        public const string GameScriptTemplate = TextScriptDefaults.GameScriptTemplate;
        public static string ScriptsDir => TextScriptFiles.ScriptsDir;
        public static string GamesScriptsDir => TextScriptFiles.GamesScriptsDir;
        public static string DefaultScriptPath => TextScriptFiles.DefaultScriptPath;

        public static string CleanSpeakerName(string raw) => TextScriptFallback.CleanSpeakerName(raw);
        public static void EnsureDefaultScript() => TextScriptFiles.EnsureDefaultScript();
        public static string GetGameScriptCandidatePath(GameRecord game) => TextScriptFiles.GetGameScriptCandidatePath(game);
        public static bool HasGameCustomScript(GameRecord game) => TextScriptFiles.HasGameCustomScript(game);
        public static string GetGameScriptPath(GameRecord game, bool createIfMissing) => TextScriptFiles.GetGameScriptPath(game, createIfMissing);
        public static string EnsureGameScript(GameRecord game) => TextScriptFiles.GetGameScriptPath(game, game != null && game.Id > 0);
        internal static string ReadDefaultScriptCode() => TextScriptFiles.ReadDefaultScriptCode();

        public static void InvalidateCache(string scriptPath)
        {
            if (string.IsNullOrWhiteSpace(scriptPath)) return;
            string full = Path.GetFullPath(scriptPath);
            lock (_lock)
            {
                if (string.Equals(full, Path.GetFullPath(DefaultScriptPath), StringComparison.OrdinalIgnoreCase))
                    _cache.Clear();
                else
                    _cache.Remove(full);
            }
        }

        public static void StartWatcher()
        {
            EnsureDefaultScript();
            if (_watcher != null) return;
            try
            {
                _watcher = new FileSystemWatcher(ScriptsDir, "*.js")
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                FileSystemEventHandler invalidate = (_, e) =>
                {
                    if (e != null && !string.IsNullOrEmpty(e.FullPath)) InvalidateCache(e.FullPath);
                    else lock (_lock) _cache.Clear();
                    AppLog.Write($"[TextScript] 检测到脚本变更，已热重载: {e?.Name}");
                };
                _watcher.Changed += invalidate;
                _watcher.Created += invalidate;
                _watcher.Deleted += invalidate;
                _watcher.Renamed += (_, __) => { lock (_lock) _cache.Clear(); };
            }
            catch { }
        }

        public static void StopWatcher()
        {
            try { _watcher?.Dispose(); _watcher = null; } catch { }
        }

        private static ScriptRuntime BuildRuntime(string scriptPath)
        {
            var rt = new ScriptRuntime();
            bool isDefault = string.Equals(Path.GetFullPath(scriptPath), Path.GetFullPath(DefaultScriptPath), StringComparison.OrdinalIgnoreCase);
            try
            {
                var compiled = TextScriptJsInterop.CreateCompiledEngine(File.ReadAllText(scriptPath, TextScriptFiles.Utf8NoBom));
                if (isDefault)
                {
                    rt.DefaultEngine = compiled;
                }
                else
                {
                    rt.Engine = compiled;
                    rt.HasPreProcess = TextScriptJsInterop.HasFunction(compiled, "preProcess");
                    rt.HasProcess = TextScriptJsInterop.HasFunction(compiled, "process");
                    rt.HasPostProcess = TextScriptJsInterop.HasFunction(compiled, "postProcess");
                    if (!rt.HasProcess)
                    {
                        try { rt.DefaultEngine = TextScriptJsInterop.CreateCompiledEngine(ReadDefaultScriptCode()); }
                        catch (Exception dex) { AppLog.Write($"[TextScript Default Load Error] {dex.Message}"); }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Write($"[TextScript Load Error] {Path.GetFileName(scriptPath)}: {ex.Message}");
                if (!isDefault)
                {
                    try { rt.DefaultEngine = TextScriptJsInterop.CreateCompiledEngine(ReadDefaultScriptCode()); }
                    catch { }
                }
            }
            return rt;
        }

        public static TextProcessResult Process(GameRecord game, string rawText, string hookName, string hookCode, string exeName, string speakerHint = "")
        {
            string scriptPath = GetGameScriptPath(game, false);
            speakerHint = CleanSpeakerName(speakerHint);
            lock (_lock)
            {
                if (!_cache.TryGetValue(scriptPath, out var rt))
                {
                    rt = BuildRuntime(scriptPath);
                    _cache[scriptPath] = rt;
                }
                if (rt.Engine == null && rt.DefaultEngine == null)
                {
                    var fb = new TextProcessResult { drop = false, speaker = speakerHint, text = (rawText ?? "").Trim() };
                    if (string.IsNullOrWhiteSpace(fb.speaker) && SharedWebViewEnv.Config.AutoExtractSpeaker &&
                        TextScriptFallback.TryExtractSpeakerFallback(fb.text, rt, out var sp, out var ct, out var dr))
                    {
                        fb.drop = dr; fb.speaker = sp; fb.text = ct;
                    }
                    return fb;
                }

                try
                {
                    var res = TextScriptJsInterop.ExecutePipeline(
                        rt.DefaultEngine,
                        rt.Engine,
                        rt.HasPreProcess,
                        rt.HasProcess,
                        rt.HasPostProcess,
                        new TextScriptInput
                        {
                            raw = rawText ?? "",
                            hookName = hookName ?? "",
                            hookCode = hookCode ?? "",
                            exe = exeName ?? (game?.ExeName ?? ""),
                            gameTitle = game?.Title ?? "",
                            prevRaw = rt.PrevRaw,
                            prevText = rt.PrevText,
                            prevSpeaker = rt.PrevSpeaker,
                            speakerHint = speakerHint,
                            autoExtractSpeaker = SharedWebViewEnv.Config.AutoExtractSpeaker
                        });
                    rt.PrevRaw = rawText ?? "";

                    if (!res.drop && !string.IsNullOrWhiteSpace(res.text) && string.IsNullOrWhiteSpace(res.speaker) && !string.IsNullOrEmpty(speakerHint))
                        res.speaker = speakerHint;
                    else if (!res.drop && !string.IsNullOrWhiteSpace(res.speaker))
                        rt.PendingSpeaker = "";

                    if (!res.drop && !string.IsNullOrWhiteSpace(res.text))
                    {
                        rt.PrevText = res.text;
                        rt.PrevSpeaker = res.speaker ?? "";
                    }
                    return res;
                }
                catch (Exception ex)
                {
                    if ((DateTime.UtcNow - rt.LastErrorLog).TotalSeconds > 3)
                    {
                        rt.LastErrorLog = DateTime.UtcNow;
                        AppLog.Write($"[TextScript Error] {Path.GetFileName(scriptPath)}: {ex.Message}");
                    }
                    return new TextProcessResult { drop = false, speaker = speakerHint, text = (rawText ?? "").Trim() };
                }
            }
        }
    }
}