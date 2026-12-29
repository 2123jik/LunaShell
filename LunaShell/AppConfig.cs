using System.Collections.Generic;

namespace LunaShell
{
    public class AppConfig
    {
        public string YomitanDir { get; set; } = "";
        public string YomitanId { get; set; } = "";
        public string DefaultEngine { get; set; } = "google";
        public string CustomSearchUrl { get; set; } = "https://www.google.co.jp/search?q={q}&udm=14";
        public string WebViewDataDir { get; set; } = "";
        public int Codepage { get; set; } = 932;
        public int FlushDelay { get; set; } = 80;
        public double OverlayLeft { get; set; } = 120;
        public double OverlayTop { get; set; } = 600;
        public int FontSize { get; set; } = 28;
        public double StrokeWidth { get; set; } = 1.2;
        public int MaxWidth { get; set; } = 960;
        public double BgOpacity { get; set; } = 0.78;
        public string FontFamily { get; set; } = "Yu Gothic UI";
        public int FontWeight { get; set; } = 700;
        public string TextColor { get; set; } = "#FFFFFF";
        public string StrokeColor { get; set; } = "#000000";
        public string SpeakerColor { get; set; } = "#FFFFFF";
        public string SpeakerBgColor { get; set; } = "#3574F0";
        public double LineHeight { get; set; } = 1.38;
        public bool TextShadow { get; set; } = true;
        public bool AutoExtractSpeaker { get; set; } = true;
        public bool SudachiEnabled { get; set; } = true;
        public bool OverlayClickLookup { get; set; } = true;
        public string OverlayClickLookupMode { get; set; } = "left";
        public bool OverlayWordSpacing { get; set; } = false;
        public bool OverlayShowFurigana { get; set; } = false;
        public double RubyFontScale { get; set; } = 0.42;
        public double WordSpacingEm { get; set; } = 0.25;
        public string SudachiDictPath { get; set; } = "";
        public bool EnableDbDedup { get; set; } = true;
        public int DbDedupWindow { get; set; } = 500;
        public string MagpiePath { get; set; } = "";
        public string MagpieHotkey { get; set; } = "Win+Shift+A";
        public bool AutoScaleWithMagpie { get; set; } = false;
        public bool MagpieKeepOverlayAbove { get; set; } = true;
        public bool MagpieRestoreOnBack { get; set; } = true;
        public bool Topmost { get; set; } = true;
        public bool AutoHideToolbar { get; set; } = false;
        public bool AutoMinimizeOnLookup { get; set; } = true;
        public bool AutoWebSearchOnLookup { get; set; } = false;
        public bool EnableGlobalHotkeys { get; set; } = true;
        public bool ShowWorkbenchOnStart { get; set; } = true;
        public bool TypewriterEnabled { get; set; } = true;
        public int TypewriterSpeedMs { get; set; } = 22;
        public bool TypewriterFade { get; set; } = true;
        public bool TypewriterIncremental { get; set; } = true;
        public string LeProcPath { get; set; } = "";
        public string DefaultLeProfile { get; set; } = "";
        public string DefaultLaunchTemplate { get; set; } = "";
        public bool AutoAttachLaunchedGame { get; set; } = true;
        public string ScreenshotSendKey { get; set; } = "Alt+Shift+S";
        public string ScriptEditorCmd { get; set; } = "";
        public double DictWidth { get; set; } = 1040;
        public double DictHeight { get; set; } = 640;
        public double DictSplitWidth { get; set; } = 420;
        public double DictLeft { get; set; } = double.NaN;
        public double DictTop { get; set; } = double.NaN;
        public double BrowserWidth { get; set; } = 0;
        public double BrowserHeight { get; set; } = 0;
        public bool BrowserMaximized { get; set; } = false;
        public string BrowserSearchEngine { get; set; } = "google";
        public bool WebBlockAdsAndAi { get; set; } = true;
        public string WebBlockedDomains { get; set; } = WebContentFilter.DefaultBlockedDomains;
        public double WorkbenchWidth { get; set; } = 1120;
        public double WorkbenchHeight { get; set; } = 700;
        public int ConfigVersion { get; set; } = 0;
        public int GameCardHeight { get; set; } = 220;
        public bool VoiceRepairEnabled { get; set; } = true;
        public bool VoiceAutoCaptureOnTrigger { get; set; } = true;
        public bool VoiceAutoPlayRepaired { get; set; } = true;
        public string VoiceWatchDir { get; set; } = "";
        public int VoiceMaskPaddingMs { get; set; } = 25;
        public bool CableAlwaysGuard { get; set; } = false;
        public string CableInputDeviceId { get; set; } = "";
        public string CableOutputDeviceId { get; set; } = "";
        public string VoiceTriggerPatterns { get; set; } = VoiceTriggerMatcher.DefaultPatterns;
        public string VoiceRestoreMap { get; set; } = VoiceTriggerMatcher.DefaultRestoreMap;
        public Dictionary<string, string> ExtensionDirs { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> ExtensionPages { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, List<string>> SavedHooksByExe { get; set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, List<string>> SavedNameHooksByExe { get; set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, string> Hotkeys { get; set; } = new Dictionary<string, string>();

        public static Dictionary<string, string> CreateDefaultHotkeys() => new Dictionary<string, string>
        {
            ["toggle_overlay"] = "Alt+Shift+D",
            ["open_palette"] = "Alt+Shift+K",
            ["toggle_dict"] = "Alt+Shift+B",
            ["prev_line"] = "Alt+Shift+Up",
            ["next_line"] = "Alt+Shift+Down",
            ["skip_anim"] = "Alt+Shift+Space",
            ["copy_line"] = "Alt+Shift+C",
            ["lookup_clipboard"] = "Alt+Shift+Q",
            ["toggle_passthrough"] = "Alt+Shift+T",
            ["toggle_pause_hook"] = "Alt+Shift+P",
            ["open_workbench"] = "Alt+Shift+W",
            ["screenshot"] = "",
            ["latest_line"] = "Alt+Shift+Home",
            ["lookup_current"] = "Alt+Shift+L",
            ["copy_full_line"] = "",
            ["reprocess_line"] = "",
            ["edit_game_script"] = "",
            ["open_games"] = "",
            ["open_history"] = "",
            ["toggle_topmost"] = "",
            ["font_up"] = "",
            ["font_down"] = "",
            ["toggle_typewriter"] = "",
            ["clear_overlay"] = "",
            ["toggle_magpie"] = "Alt+Shift+A"
        };
    }
}