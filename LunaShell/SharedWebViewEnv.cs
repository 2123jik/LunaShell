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
        public bool Topmost { get; set; } = true;
        public bool AutoHideToolbar { get; set; } = false;
        public bool AutoMinimizeOnLookup { get; set; } = true;
        public bool EnableGlobalHotkeys { get; set; } = true;
        public bool ShowWorkbenchOnStart { get; set; } = true;
        public bool TypewriterEnabled { get; set; } = true;
        public int TypewriterSpeedMs { get; set; } = 22;
        public bool TypewriterFade { get; set; } = true;
        public bool TypewriterIncremental { get; set; } = true;
        public double DictWidth { get; set; } = 1280;
        public double DictHeight { get; set; } = 780;
        public double DictSplitWidth { get; set; } = 460;
        public double WorkbenchWidth { get; set; } = 1040;
        public double WorkbenchHeight { get; set; } = 660;
        public Dictionary<string, List<string>> SavedHooksByExe { get; set; } = new Dictionary<string, List<string>>();
    }

    public static class SharedWebViewEnv
    {
        private static Task<CoreWebView2Environment> _envTask;
        private static AppConfig _cfg;

        public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "config.json");
        public static string UserDataFolder => Path.Combine(AppContext.BaseDirectory, "webview_data");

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
                return _cfg;
            }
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
                throw new FileNotFoundException("该目录中未找到 manifest.json");
            var added = await profile.AddBrowserExtensionAsync(dir);
            Config.YomitanDir = dir;
            Config.YomitanId = added.Id;
            SaveConfig();
            return added.Id;
        }
    }
}