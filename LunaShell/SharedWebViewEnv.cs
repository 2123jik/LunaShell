using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public static class SharedWebViewEnv
    {
        private static Task<CoreWebView2Environment> _envTask;
        private static AppConfig _cfg;
        private static CoreWebView2Profile _lastProfile;

        public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "config.json");

        public static string UserDataFolder
        {
            get
            {
                string envDir = Environment.GetEnvironmentVariable("LUNASHELL_WEBVIEW_DATA");
                if (!string.IsNullOrWhiteSpace(envDir))
                    return Path.GetFullPath(Environment.ExpandEnvironmentVariables(envDir.Trim()), AppContext.BaseDirectory);

                string cfgDir = Config.WebViewDataDir;
                if (!string.IsNullOrWhiteSpace(cfgDir))
                    return Path.GetFullPath(Environment.ExpandEnvironmentVariables(cfgDir.Trim()), AppContext.BaseDirectory);

                return Path.Combine(AppContext.BaseDirectory, "webview_data");
            }
        }

        public static Dictionary<string, string> DefaultHotkeys() => AppConfig.CreateDefaultHotkeys();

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
                if (_cfg.ConfigVersion < 3)
                {
                    _cfg.VoiceRepairEnabled = true;
                    if (string.IsNullOrWhiteSpace(_cfg.ScreenshotSendKey) || _cfg.ScreenshotSendKey == "Win+Shift+S")
                        _cfg.ScreenshotSendKey = "Alt+Shift+S";
                    _cfg.ConfigVersion = 3;
                    SaveConfig();
                }
                return _cfg;
            }
        }

        public static string GetHotkey(string action)
        {
            if (Config.Hotkeys.TryGetValue(action, out var v)) return v ?? "";
            return DefaultHotkeys().TryGetValue(action, out var d) ? d : "";
        }

        private static readonly object _configLock = new object();

        public static void SaveConfig()
        {
            lock (_configLock)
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

        public static async Task ClearDiskCacheAsync()
        {
            if (_lastProfile == null) return;
            await _lastProfile.ClearBrowsingDataAsync(
                CoreWebView2BrowsingDataKinds.DiskCache |
                CoreWebView2BrowsingDataKinds.BrowsingHistory |
                CoreWebView2BrowsingDataKinds.DownloadHistory);
        }

        public static async Task<string> EnsureYomitanAsync(CoreWebView2Profile profile)
        {
            _lastProfile = profile;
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