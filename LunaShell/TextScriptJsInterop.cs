using System;
using System.Text.Json;
using Jint;

namespace LunaShell
{
    internal static class TextScriptJsInterop
    {
        public static Engine CreateCompiledEngine(string scriptCode)
        {
            var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
            engine.Execute("var __state = {};");
            engine.Execute(scriptCode ?? "");
            return engine;
        }

        public static bool HasFunction(Engine engine, string name) =>
            engine != null && engine.Evaluate($"typeof {name} === 'function'").AsBoolean();

        public static TextProcessResult EvaluateProcess(Engine engine, TextScriptInput input)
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

        public static TextProcessResult EvaluateHook(Engine engine, string fnName, TextScriptInput input, string fallbackSpeaker, string fallbackText)
        {
            engine.Constraints.Reset();
            engine.SetValue("__in", input);
            string json = engine.Evaluate($$"""
(function(){
  var fn = typeof {{fnName}} === 'function' ? {{fnName}} : null;
  if (!fn) return JSON.stringify({ drop: false, speaker: __in.speaker || '', text: __in.text || '' });
  var r = fn({
    raw: __in.raw, hookName: __in.hookName, hookCode: __in.hookCode, exe: __in.exe,
    gameTitle: __in.gameTitle, prevRaw: __in.prevRaw, prevText: __in.prevText,
    prevSpeaker: __in.prevSpeaker, speakerHint: __in.speakerHint,
    autoExtractSpeaker: __in.autoExtractSpeaker,
    speaker: __in.speaker, text: __in.text, state: __state
  });
  if (r == null) return JSON.stringify({ drop: true, speaker: '', text: '' });
  if (typeof r === 'string') return JSON.stringify({ drop: false, speaker: __in.speaker || '', text: r });
  return JSON.stringify({
    drop: !!r.drop,
    speaker: r.speaker !== undefined && r.speaker !== null ? String(r.speaker) : (__in.speaker || ''),
    text: r.text !== undefined && r.text !== null ? String(r.text) : (__in.text || '')
  });
})()
""").AsString();
            return JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { speaker = fallbackSpeaker, text = fallbackText };
        }

        public static TextProcessResult ExecutePipeline(
            Engine defaultEngine,
            Engine gameEngine,
            bool hasPre,
            bool hasProcess,
            bool hasPost,
            TextScriptInput input)
        {
            string originalRaw = input.raw ?? "";
            string procRaw = originalRaw;
            string procSpeakerHint = input.speakerHint ?? "";

            if (gameEngine != null && hasPre)
            {
                input.speaker = procSpeakerHint;
                input.text = procRaw;
                var pre = EvaluateHook(gameEngine, "preProcess", input, procSpeakerHint, procRaw);
                if (pre.drop) return new TextProcessResult { drop = true };
                procRaw = pre.text ?? procRaw;
                if (!string.IsNullOrWhiteSpace(pre.speaker))
                    procSpeakerHint = pre.speaker;
            }

            Engine procEngine = (gameEngine != null && hasProcess) ? gameEngine : defaultEngine;
            TextProcessResult res = procEngine != null
                ? EvaluateProcess(procEngine, WithProcInput(input, procRaw, procSpeakerHint))
                : new TextProcessResult { drop = false, speaker = procSpeakerHint, text = procRaw.Trim() };

            if (res.drop || string.IsNullOrWhiteSpace(res.text))
                return res;

            if (gameEngine != null && hasPost)
            {
                input.raw = originalRaw;
                input.speakerHint = procSpeakerHint;
                input.speaker = res.speaker ?? "";
                input.text = res.text ?? "";
                res = EvaluateHook(gameEngine, "postProcess", input, res.speaker ?? "", res.text ?? "");
            }
            return res;
        }

        private static TextScriptInput WithProcInput(TextScriptInput input, string procRaw, string procSpeakerHint)
        {
            input.raw = procRaw;
            input.speakerHint = procSpeakerHint;
            return input;
        }
    }
}