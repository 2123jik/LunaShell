using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        public void SwitchPage(string page)
        {
            PageGames.Visibility = page == "games" ? Visibility.Visible : Visibility.Collapsed;
            PageHook.Visibility = page == "hook" ? Visibility.Visible : Visibility.Collapsed;
            PageHistory.Visibility = page == "history" ? Visibility.Visible : Visibility.Collapsed;
            PageScripts.Visibility = page == "scripts" ? Visibility.Visible : Visibility.Collapsed;
            PageVoice.Visibility = page == "voice" ? Visibility.Visible : Visibility.Collapsed;
            PageSettings.Visibility = page == "settings" ? Visibility.Visible : Visibility.Collapsed;
            var sel = (Brush)FindResource("JbBgSelected");
            NavGames.Background = page == "games" ? sel : Brushes.Transparent;
            NavHook.Background = page == "hook" ? sel : Brushes.Transparent;
            NavHistory.Background = page == "history" ? sel : Brushes.Transparent;
            NavScripts.Background = page == "scripts" ? sel : Brushes.Transparent;
            NavVoice.Background = page == "voice" ? sel : Brushes.Transparent;
            NavSettings.Background = page == "settings" ? sel : Brushes.Transparent;
            if (page == "games") RefreshGamesList();
            if (page == "hook") RefreshProcesses();
            if (page == "history") RefreshHistoryGameCombo();
            if (page == "scripts") RefreshScriptGamesCombo();
            Show();
            Activate();
        }

        private void SbHook_Click(object sender, MouseButtonEventArgs e) => SwitchPage("hook");
        private void SbHistory_Click(object sender, MouseButtonEventArgs e) => SwitchPage("history");
        private void SbPalette_Click(object sender, MouseButtonEventArgs e) => _onOpenPalette?.Invoke();

        private void SbYomitan_Click(object sender, MouseButtonEventArgs e)
        {
            if (_isYomitanReady?.Invoke() == true) _onLookup?.Invoke("");
            else _onLoadYomitan?.Invoke();
        }

        public void UpdateStatusBar()
        {
            SbCodepage.Text = $"CP: {SharedWebViewEnv.Config.Codepage}";
            SbThreads.Text = $"活跃线程: {_threads.Count(t => t.Selected)}";
            SbHistory.Text = $"台词库: {_history.Items.Count} 句";
            bool yr = _isYomitanReady?.Invoke() == true || !string.IsNullOrEmpty(SharedWebViewEnv.Config.YomitanId);
            SbYomitan.Text = yr ? "Yomitan: 已就绪" : "Yomitan: 未加载";
            if (_currentGame != null)
            {
                GameStatusDot.Fill = (Brush)FindResource("JbSuccess");
                GameStatusText.Text = $"{_attachedGameRecord?.Title ?? _currentGame.ExeName} [{_currentGame.Arch}]";
                GameStatusText.Foreground = (Brush)FindResource("JbText");
            }
            else
            {
                GameStatusDot.Fill = new SolidColorBrush(Color.FromRgb(111, 115, 122));
                GameStatusText.Text = "未附加游戏";
                GameStatusText.Foreground = (Brush)FindResource("JbTextMuted");
            }
        }
    }
}