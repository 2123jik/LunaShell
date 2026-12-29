using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    internal static class ExtensionManager
    {
        private static readonly SemaphoreSlim _extLock = new SemaphoreSlim(1, 1);
        private static CoreWebView2Profile _extraExtsProfile;

        public static string ExtensionsDir => Path.Combine(AppContext.BaseDirectory, "data", "extensions");

        public static async Task EnsureExtraExtensionsAsync(CoreWebView2Profile profile)
        {
            if (profile == null) return;
            await _extLock.WaitAsync();
            try
            {
                if (ReferenceEquals(_extraExtsProfile, profile)) return;
                _extraExtsProfile = profile;
                var cfg = ConfigStore.Config;
                if (cfg.ExtensionDirs.Count == 0) return;

                var installed = await profile.GetBrowserExtensionsAsync();
                var installedIds = new HashSet<string>(installed.Select(e => e.Id), StringComparer.OrdinalIgnoreCase);
                bool changed = false;

                foreach (var kv in cfg.ExtensionDirs.ToArray())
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
                            cfg.ExtensionDirs.Remove(kv.Key);
                            cfg.ExtensionDirs[added.Id] = dir;
                            changed = true;
                        }
                        if (!cfg.ExtensionPages.ContainsKey(added.Id))
                        {
                            string page = ExtensionPackageExtractor.ReadManifestEntryPage(manifest);
                            if (!string.IsNullOrEmpty(page))
                            {
                                cfg.ExtensionPages[added.Id] = page;
                                changed = true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        AppLog.Write($"[拓展恢复失败] {dir}: {ex.Message}");
                    }
                }
                if (changed) ConfigStore.SaveConfig();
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

            string extDir = ResolveExtensionDirectory(fileOrDirPath);
            string manifestPath = Path.Combine(extDir, "manifest.json");
            if (!File.Exists(manifestPath))
                throw new FileNotFoundException("目标目录内未找到 manifest.json", manifestPath);

            string entryPage = ExtensionPackageExtractor.ReadManifestEntryPage(manifestPath);
            await _extLock.WaitAsync();
            try
            {
                var added = await profile.AddBrowserExtensionAsync(extDir);
                var cfg = ConfigStore.Config;
                cfg.ExtensionDirs[added.Id] = extDir;
                if (!string.IsNullOrEmpty(entryPage))
                    cfg.ExtensionPages[added.Id] = entryPage;
                ConfigStore.SaveConfig();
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
                var cfg = ConfigStore.Config;
                bool changed = cfg.ExtensionDirs.Remove(id) | cfg.ExtensionPages.Remove(id);
                if (string.Equals(cfg.YomitanId, id, StringComparison.OrdinalIgnoreCase))
                {
                    cfg.YomitanId = "";
                    changed = true;
                }
                if (changed) ConfigStore.SaveConfig();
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
            var cfg = ConfigStore.Config;
            if (cfg.ExtensionPages.TryGetValue(ext.Id, out var page) && !string.IsNullOrWhiteSpace(page))
                return $"chrome-extension://{ext.Id}/{page.TrimStart('/')}";
            if (string.Equals(ext.Id, cfg.YomitanId, StringComparison.OrdinalIgnoreCase) ||
                (ext.Name != null && ext.Name.IndexOf("Yomitan", StringComparison.OrdinalIgnoreCase) >= 0))
                return $"chrome-extension://{ext.Id}/settings.html";
            return $"chrome-extension://{ext.Id}/options.html";
        }

        public static async Task<string> EnsureYomitanAsync(CoreWebView2Profile profile)
        {
            await EnsureExtraExtensionsAsync(profile);
            var cfg = ConfigStore.Config;
            var exts = await profile.GetBrowserExtensionsAsync();
            var existing = exts.FirstOrDefault(e =>
                (!string.IsNullOrEmpty(cfg.YomitanId) && e.Id == cfg.YomitanId) ||
                (e.Name != null && e.Name.IndexOf("Yomitan", StringComparison.OrdinalIgnoreCase) >= 0));
            if (existing != null)
            {
                if (cfg.YomitanId != existing.Id)
                {
                    cfg.YomitanId = existing.Id;
                    ConfigStore.SaveConfig();
                }
                return existing.Id;
            }

            string autoDir = Path.Combine(AppContext.BaseDirectory, "yomitan");
            string tryDir = !string.IsNullOrWhiteSpace(cfg.YomitanDir) && File.Exists(Path.Combine(cfg.YomitanDir, "manifest.json"))
                ? cfg.YomitanDir
                : (File.Exists(Path.Combine(autoDir, "manifest.json")) ? autoDir : null);
            if (tryDir != null)
                return await LoadYomitanFromDirAsync(profile, tryDir);
            if (!string.IsNullOrEmpty(cfg.YomitanId))
            {
                cfg.YomitanId = "";
                ConfigStore.SaveConfig();
            }
            return "";
        }

        public static async Task<string> LoadYomitanFromDirAsync(CoreWebView2Profile profile, string dir)
        {
            if (!File.Exists(Path.Combine(dir, "manifest.json")))
                throw new FileNotFoundException("manifest.json not found in folder");
            var added = await profile.AddBrowserExtensionAsync(dir);
            var cfg = ConfigStore.Config;
            cfg.YomitanDir = dir;
            cfg.YomitanId = added.Id;
            ConfigStore.SaveConfig();
            return added.Id;
        }

        private static string ResolveExtensionDirectory(string fileOrDirPath)
        {
            if (Directory.Exists(fileOrDirPath))
                return Path.GetFullPath(fileOrDirPath);
            if (!File.Exists(fileOrDirPath))
                throw new FileNotFoundException("找不到指定的拓展文件或目录", fileOrDirPath);

            string ext = Path.GetExtension(fileOrDirPath).ToLowerInvariant();
            if (Path.GetFileName(fileOrDirPath).Equals("manifest.json", StringComparison.OrdinalIgnoreCase))
                return Path.GetDirectoryName(Path.GetFullPath(fileOrDirPath))!;
            if (ext == ".zip" || ext == ".crx")
                return ExtensionPackageExtractor.ExtractExtensionPackage(fileOrDirPath, ExtensionsDir);
            throw new NotSupportedException("仅支持拓展文件夹、manifest.json、.zip 或 .crx 文件");
        }
    }
}