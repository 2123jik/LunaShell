using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private void Workbench_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                switch (e.Key)
                {
                    case Key.K: e.Handled = true; _onOpenPalette?.Invoke(); break;
                    case Key.D1: e.Handled = true; SwitchPage("games"); break;
                    case Key.D2: e.Handled = true; SwitchPage("hook"); break;
                    case Key.D3: e.Handled = true; SwitchPage("history"); break;
                    case Key.D4: e.Handled = true; SwitchPage("scripts"); break;
                    case Key.D5: e.Handled = true; SwitchPage("voice"); break;
                    case Key.D6: e.Handled = true; SwitchPage("settings"); break;
                    case Key.F:
                        e.Handled = true;
                        if (PageGames.Visibility == Visibility.Visible) GamesSearchBox.Focus();
                        else if (PageHook.Visibility == Visibility.Visible) ProcFilterBox.Focus();
                        else if (PageHistory.Visibility == Visibility.Visible) HistFilterBox.Focus();
                        break;
                    case Key.S:
                        if (PageGames.Visibility == Visibility.Visible) { e.Handled = true; GameSave_Click(this, null); }
                        else if (PageScripts.Visibility == Visibility.Visible) { e.Handled = true; ScriptSave_Click(this, null); }
                        break;
                    case Key.E:
                        e.Handled = true;
                        HookEditScript_Click(this, null);
                        break;
                }
            }
            else if (e.Key == Key.F5)
            {
                e.Handled = true;
                if (PageGames.Visibility == Visibility.Visible) RefreshGamesList();
                else if (PageHook.Visibility == Visibility.Visible) RefreshProcesses();
                else if (PageHistory.Visibility == Visibility.Visible) RefreshHistoryFilter();
                else if (PageScripts.Visibility == Visibility.Visible) ScriptTestRun_Click(this, null);
            }
        }

        private void Nav_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag is string tag) SwitchPage(tag); }
        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void HideToTray_Click(object sender, RoutedEventArgs e) { SaveMetrics(); Hide(); }
        private void Palette_Click(object sender, RoutedEventArgs e) => _onOpenPalette?.Invoke();
        private void MagpieScale_Click(object sender, RoutedEventArgs e) =>
            _ = MagpieInterop.TriggerMagpieAsync(_currentGame?.Hwnd ?? 0, m => Dispatcher.BeginInvoke(() => AppLog.Write(m)));
        private void Shot_Click(object sender, RoutedEventArgs e) => (_onScreenshot ?? Win32.SendAltShiftS).Invoke();
        private void ToggleOverlay_Click(object sender, RoutedEventArgs e) => _onToggleOverlay?.Invoke();
        private void OpenDict_Click(object sender, RoutedEventArgs e) => _onLookup?.Invoke("");
        private void Exit_Click(object sender, RoutedEventArgs e) => _onExit?.Invoke();
    }
}