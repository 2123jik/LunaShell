using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private void DetectMagpie_Click(object sender, RoutedEventArgs e)
        {
            string found = MagpieInterop.DetectMagpiePath();
            if (!string.IsNullOrEmpty(found))
            {
                MagpiePathBox.Text = found;
                SharedWebViewEnv.Config.MagpiePath = found;
                SharedWebViewEnv.SaveConfig();
                AppLog.Write($"已探测到 Magpie.exe: {found}");
            }
            else
                AppLog.Write("未自动探测到 Magpie.exe，请点浏览手动选择");
        }

        private void BrowseMagpie_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择 Magpie.exe", Filter = "Magpie.exe|Magpie.exe|可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true)
            {
                MagpiePathBox.Text = dlg.FileName;
                SharedWebViewEnv.Config.MagpiePath = dlg.FileName;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private readonly HotkeyRecorder _hotkeyRecorder = new HotkeyRecorder();
        private readonly System.Collections.Generic.HashSet<TextBox> _boundHotkeyBoxes = new System.Collections.Generic.HashSet<TextBox>();

        private void AttachHotkeyRecorder(TextBox tb)
        {
            if (tb == null || !_boundHotkeyBoxes.Add(tb)) return;
            tb.GotKeyboardFocus += (s, _) =>
            {
                if (s is TextBox box)
                    _hotkeyRecorder.Start(box, CommitRecordedHotkey, ClearRecordedHotkey);
            };
            tb.LostKeyboardFocus += (_, __) => _hotkeyRecorder.Stop();
        }

        private void CommitRecordedHotkey(TextBox tb, string formatted)
        {
            if (ReferenceEquals(tb, MagpieHotkeyBox))
            {
                MagpieHotkeyBox.Text = formatted;
                SharedWebViewEnv.Config.MagpieHotkey = formatted;
                SharedWebViewEnv.SaveConfig();
            }
            else if (ReferenceEquals(tb, ScreenshotSendBox))
            {
                ScreenshotSendBox.Text = formatted;
                SharedWebViewEnv.Config.ScreenshotSendKey = formatted;
                SharedWebViewEnv.SaveConfig();
            }
            else if (tb.Tag is string action)
            {
                tb.Text = formatted;
                SharedWebViewEnv.Config.Hotkeys[action] = formatted;
                SharedWebViewEnv.SaveConfig();
                _onHotkeySettingChanged?.Invoke();
            }
        }

        private void ClearRecordedHotkey(TextBox tb)
        {
            if (ReferenceEquals(tb, MagpieHotkeyBox))
            {
                MagpieHotkeyBox.Text = "Win+Shift+A";
                SharedWebViewEnv.Config.MagpieHotkey = "Win+Shift+A";
                SharedWebViewEnv.SaveConfig();
            }
            else if (ReferenceEquals(tb, ScreenshotSendBox))
            {
                ScreenshotSendBox.Text = "Alt+Shift+S";
                SharedWebViewEnv.Config.ScreenshotSendKey = "Alt+Shift+S";
                SharedWebViewEnv.SaveConfig();
            }
            else if (tb.Tag is string action)
            {
                tb.Text = "";
                SharedWebViewEnv.Config.Hotkeys[action] = "";
                SharedWebViewEnv.SaveConfig();
                _onHotkeySettingChanged?.Invoke();
            }
        }

        private void MagpieHotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e) => e.Handled = true;

        private void SaveMagpie_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.MagpiePath = (MagpiePathBox.Text ?? "").Trim();
            c.MagpieHotkey = string.IsNullOrWhiteSpace(MagpieHotkeyBox.Text) ? "Win+Shift+A" : MagpieHotkeyBox.Text.Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存 Magpie 缩放配置");
        }

        private void DetectLe_Click(object sender, RoutedEventArgs e)
        {
            string found = GameLauncher.DetectLeProcPath();
            if (!string.IsNullOrEmpty(found))
            {
                LeProcBox.Text = found;
                RefreshLeProfilePresets();
                AppLog.Write($"已探测到 LEProc.exe: {found}");
            }
            else
                AppLog.Write("未自动探测到 LEProc.exe，请点浏览手动选择");
        }

        private void BrowseLe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择 LEProc.exe", Filter = "LEProc.exe|LEProc.exe|可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true) { LeProcBox.Text = dlg.FileName; RefreshLeProfilePresets(); }
        }

        private void SaveLe_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.LeProcPath = (LeProcBox.Text ?? "").Trim();
            c.DefaultLeProfile = (DefaultLeProfileBox.Text ?? "").Trim();
            c.DefaultLaunchTemplate = (DefaultLaunchTplBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            RefreshLeProfilePresets();
            AppLog.Write("已保存 Locale Emulator / 启动器配置");
        }

        private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e) => e.Handled = true;
        private void SendKeyBox_PreviewKeyDown(object sender, KeyEventArgs e) => e.Handled = true;

        private void ResetHotkeys_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.Hotkeys = SharedWebViewEnv.DefaultHotkeys();
            SharedWebViewEnv.Config.ScreenshotSendKey = "Alt+Shift+S";
            SharedWebViewEnv.SaveConfig();
            LoadHotkeysIntoUI();
            _onHotkeySettingChanged?.Invoke();
            AppLog.Write("已恢复默认全局快捷键");
        }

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

        private void EditAnimScript_Click(object sender, RoutedEventArgs e)
        {
            string p = Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");
            if (!File.Exists(p)) _onReloadAnim?.Invoke();
            OpenScriptInEditor(p);
        }

        private void ReloadAnimScript_Click(object sender, RoutedEventArgs e) => _onReloadAnim?.Invoke();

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