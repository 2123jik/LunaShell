using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private void SaveCustomUrl_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.CustomSearchUrl = (CustomUrlBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存自定义搜索引擎 URL");
        }

        private void BrowserEngineDefaultBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (BrowserEngineDefaultBox.SelectedItem is ComboBoxItem item && item.Tag is string eng)
            {
                SharedWebViewEnv.Config.BrowserSearchEngine = eng;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private void SearchPreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tpl) return;
            CustomUrlBox.Text = tpl;
            SharedWebViewEnv.Config.CustomSearchUrl = tpl;
            SharedWebViewEnv.Config.BrowserSearchEngine = "custom";
            SharedWebViewEnv.SaveConfig();
            RefreshSettingsUI();
            AppLog.Write($"已套用搜索引擎模板: {btn.Content}");
        }

        private void WebPurifyOptChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            SharedWebViewEnv.Config.WebBlockAdsAndAi = WebBlockAdsAndAiBox.IsChecked == true;
            SharedWebViewEnv.SaveConfig();
            WebBrowserWindow.SyncPurifyAll();
        }

        private void SaveWebBlockedDomains_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.WebBlockedDomains = WebBlockedDomainsBox.Text ?? "";
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存网页黑名单过滤域名");
        }

        private void ResetWebBlockedDomains_Click(object sender, RoutedEventArgs e)
        {
            WebBlockedDomainsBox.Text = WebContentFilter.DefaultBlockedDomains;
            SharedWebViewEnv.Config.WebBlockedDomains = WebContentFilter.DefaultBlockedDomains;
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已恢复默认网页屏蔽域名列表");
        }

        private void SaveScriptEditor_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.ScriptEditorCmd = (ScriptEditorCmdBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存外部文本脚本编辑器命令");
        }

        private void BrowseWebViewDataDir_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog { Title = "选择共享 WebView2 数据目录" };
            if (dlg.ShowDialog(this) == true)
                WebViewDataDirBox.Text = dlg.FolderName;
        }

        private void SaveWebViewDataDir_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.WebViewDataDir = (WebViewDataDirBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write($"已保存 WebView2 数据目录: {SharedWebViewEnv.UserDataFolder}（重启程序后生效）");
            MessageBox.Show($"已保存数据目录：\n{SharedWebViewEnv.UserDataFolder}\n\n请重启 LunaShell 生效（如需保留旧词典/密码，把原 webview_data 里的文件拷过去即可）。",
                "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void ClearWebViewCache_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await SharedWebViewEnv.ClearDiskCacheAsync();
                AppLog.Write("已清理 WebView2 网页磁盘缓存（保留了 Yomitan 词典、Cookie 与已保存密码）");
                MessageBox.Show("已清理网页磁盘缓存（Yomitan 词典、登录状态与已记住密码均已保留）。",
                    "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[清理缓存失败] {ex.Message}");
            }
        }

        private void ResetPos_Click(object sender, RoutedEventArgs e) => _onResetPos?.Invoke();
        private void LoadYomitan_Click(object sender, RoutedEventArgs e) => _onLoadYomitan?.Invoke();
        private void ManageExtensions_Click(object sender, RoutedEventArgs e) => WebBrowserWindow.OpenExtensionsManager();

        private void EditDefaultTextScript_Click(object sender, RoutedEventArgs e)
        {
            TextScriptEngine.EnsureDefaultScript();
            OpenScriptInEditor(TextScriptEngine.DefaultScriptPath);
        }

        private void OpenDir_Click(object sender, RoutedEventArgs e) =>
            Process.Start(new ProcessStartInfo("explorer.exe", AppContext.BaseDirectory) { UseShellExecute = true });

        public void UpdateSudachiStatusUI()
        {
            if (SudachiStatusText == null) return;
            SudachiStatusText.Text = JapaneseTokenizerService.StatusMessage;
        }

        private void BrowseSudachiDict_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "选择 Sudachi V1 词典文件 (system_core.dic)",
                Filter = "Sudachi 词典 (*.dic)|*.dic"
            };
            if (dlg.ShowDialog(this) != true) return;
            SudachiDictPathBox.Text = dlg.FileName;
            SharedWebViewEnv.Config.SudachiDictPath = dlg.FileName;
            SharedWebViewEnv.SaveConfig();
            JapaneseTokenizerService.ReloadInBackground(() => Dispatcher.BeginInvoke(UpdateSudachiStatusUI));
        }

        private void ReloadSudachiDict_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.SudachiDictPath = (SudachiDictPathBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            JapaneseTokenizerService.ReloadInBackground(() => Dispatcher.BeginInvoke(UpdateSudachiStatusUI));
        }

        private void OpenLogDir_Click(object sender, RoutedEventArgs e)
        {
            string d = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(d);
            Process.Start(new ProcessStartInfo("explorer.exe", d) { UseShellExecute = true });
        }
    }
}