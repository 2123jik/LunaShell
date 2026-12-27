using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace SharedWebView
{
    public static class SharedWebViewHost
    {
        private static readonly object _sync = new object();
        private static Task<CoreWebView2Environment> _envTask;
        private static string _overrideFolder;

        public static string DefaultUserDataFolder
        {
            get
            {
                string sharedEnv = Environment.GetEnvironmentVariable("SHARED_WEBVIEW_DATA");
                if (!string.IsNullOrWhiteSpace(sharedEnv))
                    return Path.GetFullPath(Environment.ExpandEnvironmentVariables(sharedEnv.Trim()));

                string wvEnv = Environment.GetEnvironmentVariable("WEBVIEW2_USER_DATA_FOLDER");
                if (!string.IsNullOrWhiteSpace(wvEnv))
                    return Path.GetFullPath(Environment.ExpandEnvironmentVariables(wvEnv.Trim()));

                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "SharedWebView");
            }
        }

        public static string UserDataFolder
        {
            get
            {
                lock (_sync)
                {
                    return string.IsNullOrWhiteSpace(_overrideFolder) ? DefaultUserDataFolder : _overrideFolder;
                }
            }
        }

        public static void Configure(string userDataFolderOverride)
        {
            lock (_sync)
            {
                if (_envTask != null) return;
                _overrideFolder = string.IsNullOrWhiteSpace(userDataFolderOverride)
                    ? null
                    : Path.GetFullPath(Environment.ExpandEnvironmentVariables(userDataFolderOverride.Trim()));
            }
        }

        public static async Task<CoreWebView2Environment> GetEnvironmentAsync()
        {
            Task<CoreWebView2Environment> task;
            lock (_sync)
            {
                task = _envTask ??= CreateEnvironmentAsync(UserDataFolder);
            }
            try
            {
                return await task;
            }
            catch
            {
                lock (_sync)
                {
                    if (ReferenceEquals(_envTask, task)) _envTask = null;
                }
                throw;
            }
        }

        private static async Task<CoreWebView2Environment> CreateEnvironmentAsync(string folder)
        {
            Directory.CreateDirectory(folder);
            var options = new CoreWebView2EnvironmentOptions
            {
                AreBrowserExtensionsEnabled = true,
                ExclusiveUserDataFolderAccess = false
            };
            return await CoreWebView2Environment.CreateAsync(null, folder, options);
        }

        public static async Task<CoreWebView2> EnsureAsync(
            WebView2 webView,
            string profileName = null,
            bool inPrivate = false,
            Color? defaultBackground = null,
            CoreWebView2PreferredColorScheme colorScheme = CoreWebView2PreferredColorScheme.Dark)
        {
            if (webView == null) throw new ArgumentNullException(nameof(webView));
            if (webView.CoreWebView2 != null) return webView.CoreWebView2;

            var env = await GetEnvironmentAsync();
            var opts = BuildControllerOptions(env, profileName, inPrivate, defaultBackground);
            await webView.EnsureCoreWebView2Async(env, opts);
            ApplyProfileDefaults(webView.CoreWebView2, colorScheme);
            return webView.CoreWebView2;
        }

        public static async Task<CoreWebView2> EnsureAsync(
            WebView2CompositionControl webView,
            string profileName = null,
            bool inPrivate = false,
            Color? defaultBackground = null,
            CoreWebView2PreferredColorScheme colorScheme = CoreWebView2PreferredColorScheme.Dark)
        {
            if (webView == null) throw new ArgumentNullException(nameof(webView));
            if (webView.CoreWebView2 != null) return webView.CoreWebView2;

            var env = await GetEnvironmentAsync();
            var opts = BuildControllerOptions(env, profileName, inPrivate, defaultBackground);
            await webView.EnsureCoreWebView2Async(env, opts);
            ApplyProfileDefaults(webView.CoreWebView2, colorScheme);
            return webView.CoreWebView2;
        }

        public static async Task ClearCacheAsync(CoreWebView2Profile profile)
        {
            if (profile == null) return;
            await profile.ClearBrowsingDataAsync(
                CoreWebView2BrowsingDataKinds.DiskCache |
                CoreWebView2BrowsingDataKinds.BrowsingHistory |
                CoreWebView2BrowsingDataKinds.DownloadHistory);
        }

        private static CoreWebView2ControllerOptions BuildControllerOptions(
            CoreWebView2Environment env,
            string profileName,
            bool inPrivate,
            Color? defaultBackground)
        {
            var opts = env.CreateCoreWebView2ControllerOptions();
            string normalized = NormalizeProfileName(profileName);
            if (!string.IsNullOrEmpty(normalized))
                opts.ProfileName = normalized;
            opts.IsInPrivateModeEnabled = inPrivate;
            if (defaultBackground.HasValue && (defaultBackground.Value.A == 0 || defaultBackground.Value.A == 255))
                opts.DefaultBackgroundColor = defaultBackground.Value;
            return opts;
        }

        private static void ApplyProfileDefaults(CoreWebView2 core, CoreWebView2PreferredColorScheme colorScheme)
        {
            try { core.Profile.PreferredColorScheme = colorScheme; }
            catch { }
        }

        private static string NormalizeProfileName(string profileName)
        {
            if (string.IsNullOrWhiteSpace(profileName)) return "";
            string trimmed = profileName.Trim();
            if (trimmed.Equals("Default", StringComparison.OrdinalIgnoreCase)) return "";
            return trimmed.Length <= 64 ? trimmed : trimmed.Substring(0, 64);
        }
    }
}