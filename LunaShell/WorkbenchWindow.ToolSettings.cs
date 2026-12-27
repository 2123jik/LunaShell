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

        private void MagpieHotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                MagpieHotkeyBox.Text = "Win+Shift+A";
                SharedWebViewEnv.Config.MagpieHotkey = "Win+Shift+A";
                SharedWebViewEnv.SaveConfig();
                return;
            }
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            MagpieHotkeyBox.Text = formatted;
            SharedWebViewEnv.Config.MagpieHotkey = formatted;
            SharedWebViewEnv.SaveConfig();
        }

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

        private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox tb || tb.Tag is not string action) return;
            e.Handled = true;
            if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                tb.Text = "";
                SharedWebViewEnv.Config.Hotkeys[action] = "";
                SharedWebViewEnv.SaveConfig();
                _onHotkeySettingChanged?.Invoke();
                return;
            }
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            tb.Text = formatted;
            SharedWebViewEnv.Config.Hotkeys[action] = formatted;
            SharedWebViewEnv.SaveConfig();
            _onHotkeySettingChanged?.Invoke();
        }

        private void SendKeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            ScreenshotSendBox.Text = formatted;
            SharedWebViewEnv.Config.ScreenshotSendKey = formatted;
            SharedWebViewEnv.SaveConfig();
        }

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

        private void SaveScriptEditor_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.ScriptEditorCmd = (ScriptEditorCmdBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存外部文本脚本编辑器命令");
        }

        private void ResetPos_Click(object sender, RoutedEventArgs e) => _onResetPos?.Invoke();
        private void LoadYomitan_Click(object sender, RoutedEventArgs e) => _onLoadYomitan?.Invoke();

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

        private void OpenLogDir_Click(object sender, RoutedEventArgs e)
        {
            string d = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(d);
            Process.Start(new ProcessStartInfo("explorer.exe", d) { UseShellExecute = true });
        }
    }
}