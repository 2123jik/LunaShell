using System;
using System.Collections.Generic;

namespace LunaShell
{
    public static class TextScriptSandbox
    {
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
                bool isGameScript = game != null && game.Id > 0;
                var compiled = TextScriptJsInterop.CreateCompiledEngine(scriptCode);
                var input = new TextScriptInput
                {
                    raw = rawText ?? "",
                    hookName = hookName ?? "",
                    hookCode = hookCode ?? "",
                    exe = game?.ExeName ?? "",
                    gameTitle = game?.Title ?? "",
                    autoExtractSpeaker = SharedWebViewEnv.Config.AutoExtractSpeaker
                };

                if (!isGameScript)
                    return TextScriptJsInterop.EvaluateProcess(compiled, input);

                bool hasPre = TextScriptJsInterop.HasFunction(compiled, "preProcess");
                bool hasProcess = TextScriptJsInterop.HasFunction(compiled, "process");
                bool hasPost = TextScriptJsInterop.HasFunction(compiled, "postProcess");
                var defaultEngine = hasProcess ? null : TextScriptJsInterop.CreateCompiledEngine(TextScriptEngine.ReadDefaultScriptCode());
                return TextScriptJsInterop.ExecutePipeline(defaultEngine, compiled, hasPre, hasProcess, hasPost, input);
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
                var compiled = TextScriptJsInterop.CreateCompiledEngine(scriptCode);
                bool hasPre = TextScriptJsInterop.HasFunction(compiled, "preProcess");
                bool hasProcess = TextScriptJsInterop.HasFunction(compiled, "process");
                bool hasPost = TextScriptJsInterop.HasFunction(compiled, "postProcess");
                var defaultEngine = hasProcess ? null : TextScriptJsInterop.CreateCompiledEngine(TextScriptEngine.ReadDefaultScriptCode());

                var rows = LineDb.QueryLinesForGameAsc(game.Id);
                var deduper = SharedWebViewEnv.Config.EnableDbDedup
                    ? new LineDeduper(SharedWebViewEnv.Config.DbDedupWindow)
                    : null;
                string prevRaw = "", prevText = "", prevSpeaker = "";
                var updates = new List<(long id, string speaker, string text)>(rows.Count);
                var deletes = new List<long>();

                foreach (var row in rows)
                {
                    string rawInput = !string.IsNullOrEmpty(row.RawText) ? row.RawText : row.Text;
                    var res = TextScriptJsInterop.ExecutePipeline(
                        defaultEngine,
                        compiled,
                        hasPre,
                        hasProcess,
                        hasPost,
                        new TextScriptInput
                        {
                            raw = rawInput ?? "",
                            hookName = row.HookName ?? "",
                            hookCode = row.HookCode ?? "",
                            exe = game.ExeName ?? "",
                            gameTitle = game.Title ?? "",
                            prevRaw = prevRaw,
                            prevText = prevText,
                            prevSpeaker = prevSpeaker,
                            speakerHint = row.SpeakerHint ?? "",
                            autoExtractSpeaker = SharedWebViewEnv.Config.AutoExtractSpeaker
                        });
                    prevRaw = rawInput ?? "";
                    string sp = (res.speaker ?? "").Trim();
                    if (string.IsNullOrEmpty(sp) && !string.IsNullOrWhiteSpace(row.SpeakerHint))
                        sp = TextScriptEngine.CleanSpeakerName(row.SpeakerHint);
                    string tx = (res.text ?? "").Trim();
                    if (res.drop || string.IsNullOrWhiteSpace(tx) || (deduper != null && deduper.IsDuplicate(sp, tx, out _)))
                    {
                        deletes.Add(row.Id);
                    }
                    else
                    {
                        updates.Add((row.Id, sp, tx));
                        deduper?.Remember(sp, tx);
                        prevText = tx;
                        prevSpeaker = sp;
                    }
                }

                LineDb.ApplyBatchChanges(updates, deletes);
                return (updates.Count, deletes.Count, "");
            }
            catch (Exception ex)
            {
                return (0, 0, ex.Message);
            }
        }
    }
}