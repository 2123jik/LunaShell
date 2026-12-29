using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace LunaShell
{
    internal static class ConfigStore
    {
        private static readonly object _sync = new object();
        private static readonly JsonSerializerOptions _jsonOpts = new JsonSerializerOptions { WriteIndented = true };
        private static AppConfig _cfg;

        public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "config.json");

        public static Dictionary<string, string> DefaultHotkeys() => AppConfig.CreateDefaultHotkeys();

        public static AppConfig Config
        {
            get
            {
                lock (_sync)
                {
                    if (_cfg != null) return _cfg;
                    try
                    {
                        if (File.Exists(ConfigPath))
                            _cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath));
                    }
                    catch { }

                    _cfg ??= new AppConfig();
                    _cfg.ExtensionDirs ??= new Dictionary<string, string>();
                    _cfg.ExtensionPages ??= new Dictionary<string, string>();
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
                        SaveConfigLocked();
                    }
                    return _cfg;
                }
            }
        }

        public static string GetHotkey(string action)
        {
            lock (_sync)
            {
                if (Config.Hotkeys.TryGetValue(action, out var v)) return v ?? "";
                return DefaultHotkeys().TryGetValue(action, out var d) ? d : "";
            }
        }

        public static void SaveConfig()
        {
            lock (_sync)
            {
                SaveConfigLocked();
            }
        }

        private static void SaveConfigLocked()
        {
            if (_cfg == null) return;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    string json = JsonSerializer.Serialize(_cfg, _jsonOpts);
                    File.WriteAllText(ConfigPath, json);
                    return;
                }
                catch (InvalidOperationException) when (attempt == 0)
                {
                    System.Threading.Thread.Yield();
                }
                catch
                {
                    return;
                }
            }
        }
    }
}