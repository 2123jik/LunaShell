using System;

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
                var engine = TextScriptEngine.CreateCompiledEngine(scriptCode);
                return TextScriptEngine.EvaluateProcess(engine, new TextScriptInput
                {
                    raw = rawText ?? "",
                    hookName = hookName ?? "",
                    hookCode = hookCode ?? "",
                    exe = game?.ExeName ?? "",
                    gameTitle = game?.Title ?? "",
                    autoExtractSpeaker = SharedWebViewEnv.Config.AutoExtractSpeaker
                });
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
                var engine = TextScriptEngine.CreateCompiledEngine(scriptCode);
                var rows = LineDb.QueryLinesForGameAsc(game.Id);
                string prevRaw = "", prevText = "", prevSpeaker = "";
                int updated = 0, dropped = 0;

                foreach (var row in rows)
                {
                    string rawInput = !string.IsNullOrEmpty(row.RawText) ? row.RawText : row.Text;
                    var res = TextScriptEngine.EvaluateProcess(engine, new TextScriptInput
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
                    if (res.drop || string.IsNullOrWhiteSpace(tx))
                    {
                        LineDb.DeleteLine(row.Id);
                        dropped++;
                    }
                    else
                    {
                        LineDb.UpdateLine(row.Id, sp, tx);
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