using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Jint;

namespace LunaShell
{
    public class TextScriptInput
    {
        public string raw { get; set; } = "";
        public string hookName { get; set; } = "";
        public string hookCode { get; set; } = "";
        public string exe { get; set; } = "";
        public string gameTitle { get; set; } = "";
        public string prevRaw { get; set; } = "";
        public string prevText { get; set; } = "";
        public string prevSpeaker { get; set; } = "";
        public string speakerHint { get; set; } = "";
    }

    public class TextProcessResult
    {
        public bool drop { get; set; }
        public string speaker { get; set; } = "";
        public string text { get; set; } = "";
    }

    public static class TextScriptEngine
    {
        private class ScriptRuntime
        {
            public Engine Engine;
            public string PrevRaw = "";
            public string PrevText = "";
            public string PrevSpeaker = "";
            public string PendingSpeaker = "";
            public DateTime LastErrorLog = DateTime.MinValue;
        }

        private static readonly object _lock = new object();
        private static readonly Dictionary<string, ScriptRuntime> _cache = new Dictionary<string, ScriptRuntime>(StringComparer.OrdinalIgnoreCase);
        private static FileSystemWatcher _watcher;
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string ScriptsDir => Path.Combine(AppContext.BaseDirectory, "scripts");
        public static string GamesScriptsDir => Path.Combine(ScriptsDir, "games");
        public static string DefaultScriptPath => Path.Combine(ScriptsDir, "default.js");

        public const string DefaultScriptContent = @"// LunaShell 每游戏裸文本编辑管道（保存即热重载，入库前执行）
// ctx = { raw, hookName, hookCode, exe, gameTitle, prevRaw, prevText, prevSpeaker, speakerHint, state }
// 返回：{ drop: false, speaker: '', text: '...' } 或 { drop: true } 丢弃本条
function process(ctx) {
  if (!ctx || typeof ctx.raw !== 'string') return { drop: true };
  let s = ctx.raw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
  if (!s) return { drop: true };

  // 0. 独立括号人名行（如【真帆】），暂存并等待下一句正文
  let solo = s.match(/^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]$/);
  if (solo && !/[。！？!?]/.test(solo[1])) {
    ctx.state.pendingSpeaker = solo[1].trim();
    return { drop: true };
  }

  // 1. 拆分【说话人】/ [说话人] / 〔说话人〕/ ＜说话人＞ 与台词
  let m = s.match(/^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]\s*([\s\S]+)$/);
  if (m) {
    ctx.state.pendingSpeaker = '';
    return { speaker: m[1].trim(), text: m[2].trim() };
  }

  // 2. 拆分 “说话人「台词」” / “说话人\n「台词」” / “说话人：「台词」”
  m = s.match(/^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$/);
  if (m) {
    ctx.state.pendingSpeaker = '';
    return { speaker: m[1].trim(), text: m[2].trim() };
  }

  // 3. 拆分 “说话人：台词”
  m = s.match(/^([^\s\n「『【\[〔＜<：:。！？…、,.!?]{1,18})[：:]\s*([^\n][\s\S]*)$/);
  if (m && !/^https?$/i.test(m[1]) && !/^\d+$/.test(m[1])) {
    ctx.state.pendingSpeaker = '';
    return { speaker: m[1].trim(), text: m[2].trim() };
  }

  // 4. 若来自专用人名线程或上一条独立人名行，自动附着说话人
  let sp = (ctx.speakerHint || ctx.state.pendingSpeaker || '').trim();
  ctx.state.pendingSpeaker = '';
  return { speaker: sp, text: s };
}
";

        public static void EnsureDefaultScript()
        {
            Directory.CreateDirectory(ScriptsDir);
            Directory.CreateDirectory(GamesScriptsDir);
            if (!File.Exists(DefaultScriptPath))
                File.WriteAllText(DefaultScriptPath, DefaultScriptContent, Utf8NoBom);
        }

        public static string GetGameScriptPath(GameRecord game, bool createIfMissing)
        {
            EnsureDefaultScript();
            if (game == null || game.Id <= 0) return DefaultScriptPath;

            string rel = !string.IsNullOrWhiteSpace(game.ScriptFile)
                ? game.ScriptFile
                : Path.Combine("scripts", "games", $"game_{game.Id}.js");
            string full = Path.IsPathRooted(rel) ? rel : Path.Combine(AppContext.BaseDirectory, rel);

            if (createIfMissing && !File.Exists(full))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.Copy(DefaultScriptPath, full, false);
                game.ScriptFile = rel;
                GameDb.UpsertGame(game);
            }
            return File.Exists(full) ? full : DefaultScriptPath;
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
                        if (e != null && !string.IsNullOrEmpty(e.FullPath))
                            _cache.Remove(e.FullPath);
                        else
                            _cache.Clear();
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

        public static string CleanSpeakerName(string raw)
        {
            string s = (raw ?? "").Replace("\r", "").Replace("\n", " ").Trim();
            if (string.IsNullOrEmpty(s)) return "";
            var m = Regex.Match(s, @"^[【\[〔＜<]\s*(.+?)\s*[】\]〕＞>]$");
            if (m.Success) s = m.Groups[1].Value.Trim();
            return s.Trim('：', ':', '　', ' ');
        }

        private static bool TryExtractSpeakerFallback(string text, ScriptRuntime rt, out string speaker, out string cleanText, out bool drop)
        {
            speaker = "";
            cleanText = text;
            drop = false;
            string s = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n").Trim();
            if (string.IsNullOrEmpty(s)) { drop = true; return true; }

            var mSolo = Regex.Match(s, @"^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]$");
            if (mSolo.Success && !Regex.IsMatch(mSolo.Groups[1].Value, @"[。！？!?]"))
            {
                rt.PendingSpeaker = mSolo.Groups[1].Value.Trim();
                drop = true;
                return true;
            }

            var mBracket = Regex.Match(s, @"^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]\s*([\s\S]+)$");
            if (mBracket.Success)
            {
                speaker = mBracket.Groups[1].Value.Trim();
                cleanText = mBracket.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            var mQuote = Regex.Match(s, @"^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$");
            if (mQuote.Success)
            {
                speaker = mQuote.Groups[1].Value.Trim();
                cleanText = mQuote.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            var mColon = Regex.Match(s, @"^([^\s\n「『【\[〔＜<：:。！？…、,.!?]{1,18})[：:]\s*([^\n][\s\S]*)$");
            if (mColon.Success && !mColon.Groups[1].Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(mColon.Groups[1].Value, @"^\d+$"))
            {
                speaker = mColon.Groups[1].Value.Trim();
                cleanText = mColon.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            if (!string.IsNullOrEmpty(rt.PendingSpeaker))
            {
                speaker = rt.PendingSpeaker;
                cleanText = s;
                rt.PendingSpeaker = "";
                return true;
            }
            return false;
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
                    var fallback = new TextProcessResult { drop = false, speaker = speakerHint, text = (rawText ?? "").Trim() };
                    if (string.IsNullOrWhiteSpace(fallback.speaker) && SharedWebViewEnv.Config.AutoExtractSpeaker &&
                        TryExtractSpeakerFallback(fallback.text, rt, out var sp, out var ct, out var dr))
                    {
                        fallback.drop = dr;
                        fallback.speaker = sp;
                        fallback.text = ct;
                    }
                    return fallback;
                }

                try
                {
                    rt.Engine.Constraints.Reset();
                    rt.Engine.SetValue("__in", new TextScriptInput
                    {
                        raw = rawText ?? "",
                        hookName = hookName ?? "",
                        hookCode = hookCode ?? "",
                        exe = exeName ?? (game?.ExeName ?? ""),
                        gameTitle = game?.Title ?? "",
                        prevRaw = rt.PrevRaw,
                        prevText = rt.PrevText,
                        prevSpeaker = rt.PrevSpeaker,
                        speakerHint = speakerHint
                    });

                    string json = rt.Engine.Evaluate(@"
(function(){
  if (typeof process !== 'function') return JSON.stringify({ drop: false, speaker: '', text: __in.raw });
  var r = process({
    raw: __in.raw,
    hookName: __in.hookName,
    hookCode: __in.hookCode,
    exe: __in.exe,
    gameTitle: __in.gameTitle,
    prevRaw: __in.prevRaw,
    prevText: __in.prevText,
    prevSpeaker: __in.prevSpeaker,
    speakerHint: __in.speakerHint,
    state: __state
  });
  if (r == null) return JSON.stringify({ drop: true, speaker: '', text: '' });
  if (typeof r === 'string') return JSON.stringify({ drop: false, speaker: '', text: r });
  return JSON.stringify({
    drop: !!r.drop,
    speaker: r.speaker != null ? String(r.speaker) : '',
    text: r.text != null ? String(r.text) : ''
  });
})()").AsString();

                    var res = JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { text = rawText ?? "" };
                    rt.PrevRaw = rawText ?? "";

                    if (!res.drop && !string.IsNullOrWhiteSpace(res.text) && string.IsNullOrWhiteSpace(res.speaker))
                    {
                        if (SharedWebViewEnv.Config.AutoExtractSpeaker &&
                            TryExtractSpeakerFallback(res.text, rt, out var fbSp, out var fbText, out var fbDrop))
                        {
                            if (fbDrop)
                                res.drop = true;
                            else
                            {
                                res.speaker = fbSp;
                                res.text = fbText;
                            }
                        }
                        if (!res.drop && string.IsNullOrWhiteSpace(res.speaker) && !string.IsNullOrEmpty(speakerHint))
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

        private static ScriptRuntime BuildRuntime(string scriptPath)
        {
            var rt = new ScriptRuntime();
            try
            {
                string code = File.ReadAllText(scriptPath, Utf8NoBom);
                var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
                engine.Execute("var __state = {};");
                engine.Execute(code);
                rt.Engine = engine;
            }
            catch (Exception ex)
            {
                AppLog.Write($"[TextScript Load Error] {Path.GetFileName(scriptPath)}: {ex.Message}");
            }
            return rt;
        }

        public static string EnsureGameScript(GameRecord game) => GetGameScriptPath(game, game != null && game.Id > 0);

        public static void InvalidateCache(string scriptPath)
        {
            if (string.IsNullOrWhiteSpace(scriptPath)) return;
            lock (_lock) _cache.Remove(Path.GetFullPath(scriptPath));
        }

        public static TextProcessResult TestScript(
            string scriptCode,
            string rawText,
            string hookName,
            string hookCode,
            GameRecord game,
            out string error)
        {
            error = "";
            try
            {
                var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
                engine.Execute("var __state = {};");
                engine.Execute(scriptCode ?? "");
                engine.SetValue("__in", new TextScriptInput
                {
                    raw = rawText ?? "",
                    hookName = hookName ?? "",
                    hookCode = hookCode ?? "",
                    exe = game?.ExeName ?? "",
                    gameTitle = game?.Title ?? "",
                    prevRaw = "",
                    prevText = "",
                    prevSpeaker = "",
                    speakerHint = ""
                });
                string json = engine.Evaluate(@"
(function(){
  if (typeof process !== 'function') return JSON.stringify({ drop: false, speaker: '', text: __in.raw });
  var r = process({
    raw: __in.raw,
    hookName: __in.hookName,
    hookCode: __in.hookCode,
    exe: __in.exe,
    gameTitle: __in.gameTitle,
    prevRaw: __in.prevRaw,
    prevText: __in.prevText,
    prevSpeaker: __in.prevSpeaker,
    speakerHint: __in.speakerHint,
    state: __state
  });
  if (r == null) return JSON.stringify({ drop: true, speaker: '', text: '' });
  if (typeof r === 'string') return JSON.stringify({ drop: false, speaker: '', text: r });
  return JSON.stringify({
    drop: !!r.drop,
    speaker: r.speaker != null ? String(r.speaker) : '',
    text: r.text != null ? String(r.text) : ''
  });
})()").AsString();
                return JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { text = rawText ?? "" };
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return new TextProcessResult { drop = false, speaker = "", text = (rawText ?? "").Trim() };
            }
        }

        public static (int updated, int dropped, string error) ReprocessGameLines(GameRecord game, string scriptCode)
        {
            if (game == null || game.Id <= 0) return (0, 0, "未选择有效游戏");
            try
            {
                var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
                engine.Execute("var __state = {};");
                engine.Execute(scriptCode ?? "");

                var rows = GameDb.QueryLinesForGameAsc(game.Id);
                string prevRaw = "", prevText = "", prevSpeaker = "";
                int updated = 0, dropped = 0;

                foreach (var row in rows)
                {
                    string rawInput = !string.IsNullOrEmpty(row.RawText) ? row.RawText : row.Text;
                    engine.Constraints.Reset();
                    engine.SetValue("__in", new TextScriptInput
                    {
                        raw = rawInput ?? "",
                        hookName = row.HookName ?? "",
                        hookCode = row.HookCode ?? "",
                        exe = game.ExeName ?? "",
                        gameTitle = game.Title ?? "",
                        prevRaw = prevRaw,
                        prevText = prevText,
                        prevSpeaker = prevSpeaker
                    });
                    string json = engine.Evaluate(@"
(function(){
  if (typeof process !== 'function') return JSON.stringify({ drop: false, speaker: '', text: __in.raw });
  var r = process({
    raw: __in.raw,
    hookName: __in.hookName,
    hookCode: __in.hookCode,
    exe: __in.exe,
    gameTitle: __in.gameTitle,
    prevRaw: __in.prevRaw,
    prevText: __in.prevText,
    prevSpeaker: __in.prevSpeaker,
    state: __state
  });
  if (r == null) return JSON.stringify({ drop: true, speaker: '', text: '' });
  if (typeof r === 'string') return JSON.stringify({ drop: false, speaker: '', text: r });
  return JSON.stringify({
    drop: !!r.drop,
    speaker: r.speaker != null ? String(r.speaker) : '',
    text: r.text != null ? String(r.text) : ''
  });
})()").AsString();
                    var res = JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { text = rawInput ?? "" };
                    prevRaw = rawInput ?? "";
                    string sp = (res.speaker ?? "").Trim();
                    string tx = (res.text ?? "").Trim();
                    if (res.drop || string.IsNullOrWhiteSpace(tx))
                    {
                        GameDb.DeleteLine(row.Id);
                        dropped++;
                    }
                    else
                    {
                        GameDb.UpdateLine(row.Id, sp, tx);
                        prevText = tx;
                        prevSpeaker = sp;
                        updated++;
                    }
                }
                return (updated, dropped, "");
            }
            catch (Exception ex)
            {
                return (0, 0, ex.Message);
            }
        }
    }
}