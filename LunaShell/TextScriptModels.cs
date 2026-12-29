using System;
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
        public bool autoExtractSpeaker { get; set; } = true;
        public string speaker { get; set; } = "";
        public string text { get; set; } = "";
    }

    public class TextProcessResult
    {
        public bool drop { get; set; }
        public string speaker { get; set; } = "";
        public string text { get; set; } = "";
    }

    internal class ScriptRuntime
    {
        public Engine Engine;
        public Engine DefaultEngine;
        public bool HasPreProcess;
        public bool HasProcess;
        public bool HasPostProcess;
        public string PrevRaw = "";
        public string PrevText = "";
        public string PrevSpeaker = "";
        public string PendingSpeaker = "";
        public DateTime LastErrorLog = DateTime.MinValue;
    }
}