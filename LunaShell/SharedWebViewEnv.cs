using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using SharedWebView;

namespace LunaShell
{
    public static class SharedWebViewEnv
    {
        public const string ProfileName = "LunaShell";
        private static CoreWebView2Profile _lastProfile;

        public static string ConfigPath => ConfigStore.ConfigPath;
        public static string ExtensionsDir => ExtensionManager.ExtensionsDir;
        public static AppConfig Config => ConfigStore.Config;

        public static string UserDataFolder
        {
            get
            {
                ApplyFolderOverride();
                return SharedWebViewHost.UserDataFolder;
            }
        }

        public static Dictionary<string, string> DefaultHotkeys() => ConfigStore.DefaultHotkeys();
        public static string GetHotkey(string action) => ConfigStore.GetHotkey(action);
        public static void SaveConfig() => ConfigStore.SaveConfig();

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
            await ExtensionManager.EnsureExtraExtensionsAsync(core.Profile);
            return core;
        }

        public static async Task ClearDiskCacheAsync()
        {
            if (_lastProfile != null)
            {
                await _lastProfile.ClearBrowsingDataAsync(
                    CoreWebView2BrowsingDataKinds.DiskCache |
                    CoreWebView2BrowsingDataKinds.BrowsingHistory |
                    CoreWebView2BrowsingDataKinds.DownloadHistory);
                return;
            }
            await SharedWebViewHost.ClearCacheAsync(null);
        }

        public static Task EnsureExtraExtensionsAsync(CoreWebView2Profile profile)
            => ExtensionManager.EnsureExtraExtensionsAsync(profile);

        public static Task<(CoreWebView2BrowserExtension ext, string entryPage)> InstallExtensionAsync(
            CoreWebView2Profile profile,
            string fileOrDirPath)
            => ExtensionManager.InstallExtensionAsync(profile, fileOrDirPath);

        public static Task RemoveExtensionAsync(CoreWebView2Profile profile, CoreWebView2BrowserExtension ext)
            => ExtensionManager.RemoveExtensionAsync(profile, ext);

        public static string GetExtensionEntryUrl(CoreWebView2BrowserExtension ext)
            => ExtensionManager.GetExtensionEntryUrl(ext);

        public static async Task<string> EnsureYomitanAsync(CoreWebView2Profile profile)
        {
            _lastProfile = profile;
            return await ExtensionManager.EnsureYomitanAsync(profile);
        }

        public static Task<string> LoadYomitanFromDirAsync(CoreWebView2Profile profile, string dir)
            => ExtensionManager.LoadYomitanFromDirAsync(profile, dir);
    }
}