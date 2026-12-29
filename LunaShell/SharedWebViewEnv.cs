using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using SharedWebView;

namespace LunaShell
{
    public static class SharedWebViewEnv
    {
        public const string ProfileName = "LunaShell";

        private static readonly object _configLock = new object();
        private static readonly SemaphoreSlim _extLock = new SemaphoreSlim(1, 1);
        private static AppConfig _cfg;
        private static CoreWebView2Profile _lastProfile;
        private static CoreWebView2Profile _extraExtsProfile;

        public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "config.json");
        public static string ExtensionsDir => Path.Combine(AppContext.BaseDirectory, "data", "extensions");

        public static string UserDataFolder
        {
            get
            {
                ApplyFolderOverride();
                return SharedWebViewHost.UserDataFolder;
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

        private static void ApplyFolderOverride()
        {
            string envDir = Environment.GetEnvironmentVariable("LUNASHELL_WEBVIEW_DATA");
            if (!string.IsNullOrWhiteSpace(envDir))
            {
                SharedWebViewHost.Configure(Path.GetFullPath(Environment.ExpandEnvironmentVariables(envDir.Trim()), AppContext.BaseDirectory));
                return;
            }

            string cfgDir = Config.WebViewDataDir;
            if (!string.IsNullOrWhiteSpace(cfgDir))
            {
                SharedWebViewHost.Configure(Path.GetFullPath(Environment.ExpandEnvironmentVariables(cfgDir.Trim()), AppContext.BaseDirectory));
                return;
            }

            SharedWebViewHost.Configure(null);
        }

        public static Task<CoreWebView2Environment> GetAsync()
        {
            ApplyFolderOverride();
            return SharedWebViewHost.GetEnvironmentAsync();
        }

        public static Task<CoreWebView2> EnsureOverlayAsync(WebView2 webView)
        {
            ApplyFolderOverride();
            return SharedWebViewHost.EnsureAsync(webView, ProfileName, inPrivate: true, defaultBackground: Color.Transparent);
        }

        public static async Task<CoreWebView2> EnsureAppViewAsync(
            WebView2 webView,
            Func<bool> shouldShow = null,
            Action onRevealed = null)
        {
            ApplyFolderOverride();
            var core = await SharedWebViewHost.EnsureAsync(
                webView,
                ProfileName,
                inPrivate: false,
                shouldShow: shouldShow,
                onRevealed: onRevealed);
            _lastProfile = core.Profile;
            await EnsureExtraExtensionsAsync(core.Profile);
            return core;
        }

        public static Task ClearDiskCacheAsync() => SharedWebViewHost.ClearCacheAsync(_lastProfile);

        public static async Task EnsureExtraExtensionsAsync(CoreWebView2Profile profile)
        {
            if (profile == null) return;
            await _extLock.WaitAsync();
            try
            {
                if (ReferenceEquals(_extraExtsProfile, profile)) return;
                _extraExtsProfile = profile;
                if (Config.ExtensionDirs.Count == 0) return;

                var installed = await profile.GetBrowserExtensionsAsync();
                var installedIds = new HashSet<string>(installed.Select(e => e.Id), StringComparer.OrdinalIgnoreCase);
                bool changed = false;

                foreach (var kv in Config.ExtensionDirs.ToArray())
                {
                    if (installedIds.Contains(kv.Key)) continue;
                    string dir = kv.Value;
                    string manifest = string.IsNullOrWhiteSpace(dir) ? "" : Path.Combine(dir, "manifest.json");
                    if (!File.Exists(manifest)) continue;
                    try
                    {
                        var added = await profile.AddBrowserExtensionAsync(dir);
                        if (!string.Equals(added.Id, kv.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            Config.ExtensionDirs.Remove(kv.Key);
                            Config.ExtensionDirs[added.Id] = dir;
                            changed = true;
                        }
                        if (!Config.ExtensionPages.ContainsKey(added.Id))
                        {
                            string page = ReadManifestEntryPage(manifest);
                            if (!string.IsNullOrEmpty(page))
                            {
                                Config.ExtensionPages[added.Id] = page;
                                changed = true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        AppLog.Write($"[拓展恢复失败] {dir}: {ex.Message}");
                    }
                }
                if (changed) SaveConfig();
            }
            finally
            {
                _extLock.Release();
            }
        }

        public static async Task<(CoreWebView2BrowserExtension ext, string entryPage)> InstallExtensionAsync(
            CoreWebView2Profile profile,
            string fileOrDirPath)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (string.IsNullOrWhiteSpace(fileOrDirPath)) throw new ArgumentException("路径为空");

            string extDir;
            if (Directory.Exists(fileOrDirPath))
            {
                extDir = Path.GetFullPath(fileOrDirPath);
            }
            else if (File.Exists(fileOrDirPath))
            {
                string ext = Path.GetExtension(fileOrDirPath).ToLowerInvariant();
                if (Path.GetFileName(fileOrDirPath).Equals("manifest.json", StringComparison.OrdinalIgnoreCase))
                    extDir = Path.GetDirectoryName(Path.GetFullPath(fileOrDirPath))!;
                else if (ext == ".zip" || ext == ".crx")
                    extDir = ExtractExtensionPackage(fileOrDirPath);
                else
                    throw new NotSupportedException("仅支持拓展文件夹、manifest.json、.zip 或 .crx 文件");
            }
            else
            {
                throw new FileNotFoundException("找不到指定的拓展文件或目录", fileOrDirPath);
            }

            string manifestPath = Path.Combine(extDir, "manifest.json");
            if (!File.Exists(manifestPath))
                throw new FileNotFoundException("目标目录内未找到 manifest.json", manifestPath);

            string entryPage = ReadManifestEntryPage(manifestPath);

            await _extLock.WaitAsync();
            try
            {
                var added = await profile.AddBrowserExtensionAsync(extDir);
                Config.ExtensionDirs[added.Id] = extDir;
                if (!string.IsNullOrEmpty(entryPage))
                    Config.ExtensionPages[added.Id] = entryPage;
                SaveConfig();
                AppLog.Write($"已安装浏览器拓展: {added.Name} ({added.Id})");
                return (added, GetExtensionEntryUrl(added));
            }
            finally
            {
                _extLock.Release();
            }
        }

        public static async Task RemoveExtensionAsync(CoreWebView2Profile profile, CoreWebView2BrowserExtension ext)
        {
            if (ext == null) return;
            await _extLock.WaitAsync();
            try
            {
                string id = ext.Id;
                string name = ext.Name;
                await ext.RemoveAsync();
                bool changed = Config.ExtensionDirs.Remove(id) | Config.ExtensionPages.Remove(id);
                if (string.Equals(Config.YomitanId, id, StringComparison.OrdinalIgnoreCase))
                {
                    Config.YomitanId = "";
                    changed = true;
                }
                if (changed) SaveConfig();
                AppLog.Write($"已卸载浏览器拓展: {name} ({id})");
            }
            finally
            {
                _extLock.Release();
            }
        }

        public static string GetExtensionEntryUrl(CoreWebView2BrowserExtension ext)
        {
            if (ext == null) return "";
            if (Config.ExtensionPages.TryGetValue(ext.Id, out var page) && !string.IsNullOrWhiteSpace(page))
                return $"chrome-extension://{ext.Id}/{page.TrimStart('/')}";
            if (string.Equals(ext.Id, Config.YomitanId, StringComparison.OrdinalIgnoreCase) ||
                (ext.Name != null && ext.Name.IndexOf("Yomitan", StringComparison.OrdinalIgnoreCase) >= 0))
                return $"chrome-extension://{ext.Id}/settings.html";
            return $"chrome-extension://{ext.Id}/options.html";
        }

        private static string ExtractExtensionPackage(string packagePath)
        {
            Directory.CreateDirectory(ExtensionsDir);
            string baseName = Path.GetFileNameWithoutExtension(packagePath);
            string safeName = string.Concat(baseName.Where(c => !Path.GetInvalidFileNameChars().Contains(c) && c != '.')).Trim();
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "ext";
            string targetDir = Path.Combine(ExtensionsDir, $"{safeName}_{DateTime.Now:yyyyMMddHHmmss}");
            Directory.CreateDirectory(targetDir);

            try
            {
                using var fs = new FileStream(packagePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                long zipOffset = DetectCrxZipOffset(fs);
                using Stream zipStream = zipOffset == 0 ? fs : CopySliceToMemoryStream(fs, zipOffset);
                using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);

                string fullRoot = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                  + Path.DirectorySeparatorChar;
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string destPath = Path.GetFullPath(Path.Combine(targetDir, entry.FullName));
                    if (!destPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    string dir = Path.GetDirectoryName(destPath);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    entry.ExtractToFile(destPath, overwrite: true);
                }

                if (File.Exists(Path.Combine(targetDir, "manifest.json")))
                    return targetDir;

                var manifests = Directory.GetFiles(targetDir, "manifest.json", SearchOption.AllDirectories)
                    .OrderBy(p => p.Length)
                    .ToList();
                if (manifests.Count > 0)
                    return Path.GetDirectoryName(manifests[0])!;

                throw new FileNotFoundException("压缩包内未找到 manifest.json");
            }
            catch
            {
                try { if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true); } catch { }
                throw;
            }
        }

        private static long DetectCrxZipOffset(FileStream fs)
        {
            if (fs.Length < 12) return 0;
            Span<byte> hdr = stackalloc byte[16];
            int read = fs.Read(hdr);
            fs.Position = 0;
            if (read < 12) return 0;

            if (hdr[0] == (byte)'C' && hdr[1] == (byte)'r' && hdr[2] == (byte)'2' && hdr[3] == (byte)'4')
            {
                uint version = BitConverter.ToUInt32(hdr.Slice(4, 4));
                if (version == 2 && read >= 16)
                {
                    uint pubLen = BitConverter.ToUInt32(hdr.Slice(8, 4));
                    uint sigLen = BitConverter.ToUInt32(hdr.Slice(12, 4));
                    return 16L + pubLen + sigLen;
                }
                if (version == 3)
                {
                    uint hdrSize = BitConverter.ToUInt32(hdr.Slice(8, 4));
                    return 12L + hdrSize;
                }
                throw new InvalidDataException($"不支持的 CRX 格式版本: {version}");
            }
            return 0;
        }

        private static MemoryStream CopySliceToMemoryStream(FileStream fs, long offset)
        {
            if (offset < 0 || offset >= fs.Length)
                throw new InvalidDataException("CRX 包头偏移无效");
            var ms = new MemoryStream();
            fs.Position = offset;
            fs.CopyTo(ms);
            ms.Position = 0;
            return ms;
        }

        private static string ReadManifestEntryPage(string manifestPath)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
                var root = doc.RootElement;
                if (root.TryGetProperty("options_page", out var op) && op.ValueKind == JsonValueKind.String)
                    return op.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("options_ui", out var oui) && oui.ValueKind == JsonValueKind.Object &&
                    oui.TryGetProperty("page", out var ouip) && ouip.ValueKind == JsonValueKind.String)
                    return ouip.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("action", out var act) && act.ValueKind == JsonValueKind.Object &&
                    act.TryGetProperty("default_popup", out var ap) && ap.ValueKind == JsonValueKind.String)
                    return ap.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("browser_action", out var ba) && ba.ValueKind == JsonValueKind.Object &&
                    ba.TryGetProperty("default_popup", out var bp) && bp.ValueKind == JsonValueKind.String)
                    return bp.GetString()?.TrimStart('/') ?? "";
            }
            catch { }
            return "";
        }

        public static async Task<string> EnsureYomitanAsync(CoreWebView2Profile profile)
        {
            _lastProfile = profile;
            await EnsureExtraExtensionsAsync(profile);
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