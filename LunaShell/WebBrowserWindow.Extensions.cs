using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WebBrowserWindow
    {
        private async void ExtensionsBtn_Click(object sender, RoutedEventArgs e)
            => await ShowExtensionsMenuAsync(ExtensionsBtn);

        private async Task<CoreWebView2Profile> GetProfileAsync()
        {
            if (_activeTab?.InitTask != null)
                await _activeTab.InitTask;
            return _activeTab?.WebView?.CoreWebView2?.Profile;
        }

        private async Task ShowExtensionsMenuAsync(FrameworkElement anchor)
        {
            var profile = await GetProfileAsync();
            if (profile == null)
            {
                MessageBox.Show("浏览器内核仍在初始化，请稍后再试。", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            IReadOnlyList<CoreWebView2BrowserExtension> exts;
            try { exts = await profile.GetBrowserExtensionsAsync(); }
            catch (Exception ex)
            {
                MessageBox.Show($"读取拓展列表失败: {ex.Message}", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var menu = new ContextMenu();

            var miInstallFile = new MenuItem { Header = "➕ 安装拓展 (.crx / .zip / manifest.json)..." };
            miInstallFile.Click += async (_, __) => await InstallExtensionFromFileAsync(profile);
            menu.Items.Add(miInstallFile);

            var miInstallFolder = new MenuItem { Header = "📁 从已解压文件夹安装拓展..." };
            miInstallFolder.Click += async (_, __) => await InstallExtensionFromFolderAsync(profile);
            menu.Items.Add(miInstallFolder);

            menu.Items.Add(new Separator());

            if (exts.Count == 0)
            {
                menu.Items.Add(new MenuItem { Header = "（当前尚未安装任何浏览器拓展）", IsEnabled = false });
            }
            else
            {
                foreach (var ext in exts)
                {
                    string state = ext.IsEnabled ? "已启用" : "已禁用";
                    var miOpen = new MenuItem { Header = $"⚙ 打开「{ext.Name}」设置/管理面板 ({state})" };
                    miOpen.Click += (_, __) =>
                    {
                        string url = SharedWebViewEnv.GetExtensionEntryUrl(ext);
                        if (!string.IsNullOrEmpty(url))
                            _ = OpenTabAsync(url);
                    };
                    menu.Items.Add(miOpen);

                    var miToggle = new MenuItem { Header = ext.IsEnabled ? $"⏸ 禁用「{ext.Name}」" : $"▶ 启用「{ext.Name}」" };
                    miToggle.Click += async (_, __) =>
                    {
                        try { await ext.EnableAsync(!ext.IsEnabled); }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "切换拓展状态失败", MessageBoxButton.OK, MessageBoxImage.Error); }
                    };
                    menu.Items.Add(miToggle);

                    var miRemove = new MenuItem { Header = $"🗑 卸载「{ext.Name}」" };
                    miRemove.Click += async (_, __) =>
                    {
                        if (MessageBox.Show($"确定要卸载拓展「{ext.Name}」吗？", "LunaShell 拓展", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                            return;
                        try { await SharedWebViewEnv.RemoveExtensionAsync(profile, ext); }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "卸载拓展失败", MessageBoxButton.OK, MessageBoxImage.Error); }
                    };
                    menu.Items.Add(miRemove);

                    menu.Items.Add(new Separator());
                }
            }

            var miHelp = new MenuItem { Header = "❓ 如何获取并安装油猴 (Tampermonkey)？" };
            miHelp.Click += (_, __) => MessageBox.Show(
                "安装油猴 (Tampermonkey) 任意一种方式即可：\n\n" +
                "方式 1（最简单，直接从 Edge 复制）：\n" +
                "  1. 在 Edge 浏览器安装好 Tampermonkey。\n" +
                "  2. 点「📁 从已解压文件夹安装拓展...」，选择：\n" +
                "     %LocalAppData%\\Microsoft\\Edge\\User Data\\Default\\Extensions\\iikmkjmpaadaobahmlepeloendndfphd\\<版本号>\n" +
                "     （或 Chrome 版 ID dhdgffkkebhmkfjojejmpbldmpobfkfo）\n\n" +
                "方式 2（安装包导入）：\n" +
                "  下载 Tampermonkey 的 .crx 或 .zip，点「➕ 安装拓展...」直接选中即可，程序会自动解压并打开油猴管理面板。",
                "安装油猴拓展说明",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            menu.Items.Add(miHelp);

            menu.PlacementTarget = anchor;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private async Task InstallExtensionFromFileAsync(CoreWebView2Profile profile)
        {
            var dlg = new OpenFileDialog
            {
                Title = "选择拓展包或 manifest.json（支持 Tampermonkey .crx / .zip）",
                Filter = "拓展文件 (*.crx;*.zip;manifest.json)|*.crx;*.zip;manifest.json|所有文件 (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;
            await RunInstallExtensionAsync(profile, dlg.FileName);
        }

        private async Task InstallExtensionFromFolderAsync(CoreWebView2Profile profile)
        {
            var dlg = new OpenFolderDialog { Title = "选择包含 manifest.json 的拓展文件夹" };
            if (dlg.ShowDialog(this) != true) return;
            await RunInstallExtensionAsync(profile, dlg.FolderName);
        }

        private async Task RunInstallExtensionAsync(CoreWebView2Profile profile, string path)
        {
            try
            {
                var (ext, entryUrl) = await SharedWebViewEnv.InstallExtensionAsync(profile, path);
                if (!string.IsNullOrEmpty(entryUrl))
                    await OpenTabAsync(entryUrl);
                MessageBox.Show($"已安装拓展：{ext.Name}\n（已自动打开管理/设置页面）", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[安装拓展失败] {ex.Message}");
                MessageBox.Show($"安装拓展失败：\n{ex.Message}", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}