using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Jint;

namespace LunaShell
{
    public static class TextScriptEngine
    {
        private static readonly object _lock = new object();
        private static readonly Dictionary<string, ScriptRuntime> _cache = new Dictionary<string, ScriptRuntime>(StringComparer.OrdinalIgnoreCase);
        private static FileSystemWatcher _watcher;
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public const string DefaultScriptContent = TextScriptDefaults.DefaultScriptContent;
        public static string ScriptsDir => Path.Combine(AppContext.BaseDirectory, "scripts");
        public static string GamesScriptsDir => Path.Combine(ScriptsDir, "games");
        public static string DefaultScriptPath => Path.Combine(ScriptsDir, "default.js");
        public static string CleanSpeakerName(string raw) => TextScriptDefaults.CleanSpeakerName(raw);

        public static void EnsureDefaultScript()
        {
            Directory.CreateDirectory(ScriptsDir);
            Directory.CreateDirectory(GamesScriptsDir);
            if (!File.Exists(DefaultScriptPath))
                File.WriteAllText(DefaultScriptPath, DefaultScriptContent, Utf8NoBom);
        }

        public static string GetGameScriptCandidatePath(GameRecord game)
        {
            EnsureDefaultScript();
            if (game == null || game.Id <= 0) return Path.GetFullPath(DefaultScriptPath);
            string rel = !string.IsNullOrWhiteSpace(game.ScriptFile)
                ? game.ScriptFile
                : Path.Combine("scripts", "games", $"game_{game.Id}.js");
            string full = Path.IsPathRooted(rel) ? rel : Path.Combine(AppContext.BaseDirectory, rel);
            return Path.GetFullPath(full);
        }

        public static bool HasGameCustomScript(GameRecord game) =>
            game != null && game.Id > 0 && File.Exists(GetGameScriptCandidatePath(game));

        public static string GetGameScriptPath(GameRecord game, bool createIfMissing)
        {
            EnsureDefaultScript();
            if (game == null || game.Id <= 0) return Path.GetFullPath(DefaultScriptPath);
            string rel = !string.IsNullOrWhiteSpace(game.ScriptFile)
                ? game.ScriptFile
                : Path.Combine("scripts", "games", $"game_{game.Id}.js");
            string full = GetGameScriptCandidatePath(game);
            if (createIfMissing && !File.Exists(full))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.Copy(DefaultScriptPath, full, false);
                game.ScriptFile = rel;
                GameDb.UpsertGame(game);
            }
            return File.Exists(full) ? full : Path.GetFullPath(DefaultScriptPath);
        }

        public static string EnsureGameScript(GameRecord game) => GetGameScriptPath(game, game != null && game.Id > 0);

        public static void InvalidateCache(string scriptPath)
        {
            if (string.IsNullOrWhiteSpace(scriptPath)) return;
            lock (_lock) _cache.Remove(Path.GetFullPath(scriptPath));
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
                    lock (_lock)
                    {
                        if (e != null && !string.IsNullOrEmpty(e.FullPath)) _cache.Remove(e.FullPath);
                        else _cache.Clear();
                    }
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

        internal static Engine CreateCompiledEngine(string scriptCode)
        {
            var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
            engine.Execute("var __state = {};");
            engine.Execute(scriptCode ?? "");
            return engine;
        }

        internal static TextProcessResult EvaluateProcess(Engine engine, TextScriptInput input)
        {
            engine.Constraints.Reset();
            engine.SetValue("__in", input);
            string json = engine.Evaluate(@"
(function(){
  if (typeof process !== 'function') return JSON.stringify({ drop: false, speaker: '', text: __in.raw });
  var r = process({
    raw: __in.raw, hookName: __in.hookName, hookCode: __in.hookCode, exe: __in.exe,
    gameTitle: __in.gameTitle, prevRaw: __in.prevRaw, prevText: __in.prevText,
    prevSpeaker: __in.prevSpeaker, speakerHint: __in.speakerHint,
    autoExtractSpeaker: __in.autoExtractSpeaker, state: __state
  });
  if (r == null) return JSON.stringify({ drop: true, speaker: '', text: '' });
  if (typeof r === 'string') return JSON.stringify({ drop: false, speaker: '', text: r });
  return JSON.stringify({ drop: !!r.drop, speaker: r.speaker != null ? String(r.speaker) : '', text: r.text != null ? String(r.text) : '' });
})()").AsString();
            return JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { text = input.raw ?? "" };
        }

        private static ScriptRuntime BuildRuntime(string scriptPath)
        {
            var rt = new ScriptRuntime();
            try { rt.Engine = CreateCompiledEngine(File.ReadAllText(scriptPath, Utf8NoBom)); }
            catch (Exception ex) { AppLog.Write($"[TextScript Load Error] {Path.GetFileName(scriptPath)}: {ex.Message}"); }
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
                if (rt.Engine == null)
                {
                    var fb = new TextProcessResult { drop = false, speaker = speakerHint, text = (rawText ?? "").Trim() };
                    if (string.IsNullOrWhiteSpace(fb.speaker) && SharedWebViewEnv.Config.AutoExtractSpeaker &&
                        TextScriptDefaults.TryExtractSpeakerFallback(fb.text, rt, out var sp, out var ct, out var dr))
                    {
                        fb.drop = dr; fb.speaker = sp; fb.text = ct;
                    }
                    return fb;
                }

                try
                {
                    var res = EvaluateProcess(rt.Engine, new TextScriptInput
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

                    if (!res.drop && !string.IsNullOrWhiteSpace(res.text) && string.IsNullOrWhiteSpace(res.speaker))
                    {
                        if (!string.IsNullOrEmpty(speakerHint))
                            res.speaker = speakerHint;
                    }
                    else if (!res.drop && !string.IsNullOrWhiteSpace(res.speaker))
                    {
                        rt.PendingSpeaker = "";
                    }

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