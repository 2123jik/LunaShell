using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public class AppConfig
    {
        public string YomitanDir { get; set; } = "";
        public string YomitanId { get; set; } = "";
        public string DefaultEngine { get; set; } = "google";
        public string CustomSearchUrl { get; set; } = "https://www.google.co.jp/search?q={q}&udm=14";
        public int Codepage { get; set; } = 932;
        public int FlushDelay { get; set; } = 300;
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
        public string MagpiePath { get; set; } = "";
        public string MagpieHotkey { get; set; } = "Win+Shift+A";
        public bool AutoScaleWithMagpie { get; set; } = false;
        public bool MagpieKeepOverlayAbove { get; set; } = true;
        public bool MagpieRestoreOnBack { get; set; } = true;
        public bool Topmost { get; set; } = true;
        public bool AutoHideToolbar { get; set; } = false;
        public bool AutoMinimizeOnLookup { get; set; } = true;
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
        public double DictWidth { get; set; } = 1280;
        public double DictHeight { get; set; } = 780;
        public double DictSplitWidth { get; set; } = 460;
        public double WorkbenchWidth { get; set; } = 1120;
        public double WorkbenchHeight { get; set; } = 700;
        public Dictionary<string, List<string>> SavedHooksByExe { get; set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, List<string>> SavedNameHooksByExe { get; set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, string> Hotkeys { get; set; } = new Dictionary<string, string>();
    }

    public static class SharedWebViewEnv
    {
        private static Task<CoreWebView2Environment> _envTask;
        private static AppConfig _cfg;

        public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "config.json");
        public static string UserDataFolder => Path.Combine(AppContext.BaseDirectory, "webview_data");

        public static Dictionary<string, string> DefaultHotkeys() => new Dictionary<string, string>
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
            ["screenshot"] = "Alt+Shift+S",
            ["latest_line"] = "Alt+Shift+Home",
            ["lookup_current"] = "Alt+Shift+L",
            ["copy_full_line"] = "Alt+Shift+X",
            ["reprocess_line"] = "Alt+Shift+R",
            ["edit_game_script"] = "Alt+Shift+E",
            ["open_games"] = "Alt+Shift+G",
            ["open_history"] = "Alt+Shift+H",
            ["toggle_topmost"] = "Alt+Shift+Y",
            ["font_up"] = "Alt+Shift+OemPlus",
            ["font_down"] = "Alt+Shift+OemMinus",
            ["toggle_typewriter"] = "Alt+Shift+M",
            ["clear_overlay"] = "Alt+Shift+Back",
            ["toggle_magpie"] = "Alt+Shift+A"
        };

        public static AppConfig Config
        {
            get
            {
                if (_cfg != null) return _cfg;
                try
                {
                    if (File.Exists(ConfigPath))
                        _cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath));
                }
                catch { }
                _cfg ??= new AppConfig();
                _cfg.SavedHooksByExe ??= new Dictionary<string, List<string>>();
                _cfg.SavedNameHooksByExe ??= new Dictionary<string, List<string>>();
                _cfg.Hotkeys ??= new Dictionary<string, string>();
                foreach (var kv in DefaultHotkeys())
                {
                    if (!_cfg.Hotkeys.ContainsKey(kv.Key))
                        _cfg.Hotkeys[kv.Key] = kv.Value;
                }
                return _cfg;
            }
        }

        public static string GetHotkey(string action)
        {
            if (Config.Hotkeys.TryGetValue(action, out var v)) return v ?? "";
            return DefaultHotkeys().TryGetValue(action, out var d) ? d : "";
        }

        public static void SaveConfig()
        {
            try
            {
                File.WriteAllText(
                    ConfigPath,
                    JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true })
                );
            }
            catch { }
        }

        public static async Task<CoreWebView2Environment> GetAsync()
        {
            var task = _envTask ??= CreateEnvAsync();
            try
            {
                return await task;
            }
            catch
            {
                if (ReferenceEquals(_envTask, task)) _envTask = null;
                throw;
            }
        }

        private static async Task<CoreWebView2Environment> CreateEnvAsync()
        {
            Directory.CreateDirectory(UserDataFolder);
            var options = new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true };
            return await CoreWebView2Environment.CreateAsync(null, UserDataFolder, options);
        }

        public static async Task<string> EnsureYomitanAsync(CoreWebView2Profile profile)
        {
            var exts = await profile.GetBrowserExtensionsAsync();
            var existing = exts.FirstOrDefault(e =>
                (!string.IsNullOrEmpty(Config.YomitanId) && e.Id == Config.YomitanId) ||
                (e.Name != null && e.Name.IndexOf("Yomitan", StringComparison.OrdinalIgnoreCase) >= 0));
            if (existing != null)
            {
                if (Config.YomitanId != existing.Id)
                {
                    Config.YomitanId = existing.Id;
                    SaveConfig();
                }
                return existing.Id;
            }

            string autoDir = Path.Combine(AppContext.BaseDirectory, "yomitan");
            string tryDir = !string.IsNullOrWhiteSpace(Config.YomitanDir) && File.Exists(Path.Combine(Config.YomitanDir, "manifest.json"))
                ? Config.YomitanDir
                : (File.Exists(Path.Combine(autoDir, "manifest.json")) ? autoDir : null);
            if (tryDir != null)
                return await LoadYomitanFromDirAsync(profile, tryDir);
            if (!string.IsNullOrEmpty(Config.YomitanId))
            {
                Config.YomitanId = "";
                SaveConfig();
            }
            return "";
        }

        public static async Task<string> LoadYomitanFromDirAsync(CoreWebView2Profile profile, string dir)
        {
            if (!File.Exists(Path.Combine(dir, "manifest.json")))
                throw new FileNotFoundException("manifest.json not found in folder");
            var added = await profile.AddBrowserExtensionAsync(dir);
            Config.YomitanDir = dir;
            Config.YomitanId = added.Id;
            SaveConfig();
            return added.Id;
        }
    }
}