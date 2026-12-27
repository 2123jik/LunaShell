using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace LunaShell
{
    public partial class WorkbenchWindow : Window
    {
        private readonly HookManager _hook;
        private readonly HistoryStore _history;
        private readonly Func<string, string, string, GameRecord, long, string, (string speaker, string text)?> _onHookText;
        private readonly Action<long, GameRecord> _onGameBound;
        private readonly Action<string, string> _onPushHistoryLine;
        private readonly Action _onStyleUpdated;
        private readonly Action _onToggleOverlay;
        private readonly Action _onOpenPalette;
        private readonly Action<string> _onLookup;
        private readonly Action _onResetPos;
        private readonly Action _onLoadYomitan;
        private readonly Action _onHotkeySettingChanged;
        private readonly Func<bool> _isYomitanReady;
        private readonly Action _onExit;
        private readonly Action _onReloadAnim;
        private readonly Func<(string raw, string hookName, string hookCode, GameRecord game)> _getLastRaw;
        private readonly Action _onScreenshot;
        private readonly Action<string> _logHandler;
        private readonly Action<uint> _hookDiscHandler;

        private List<WindowProcessInfo> _allProcs = new List<WindowProcessInfo>();
        private List<GameRecord> _games = new List<GameRecord>();
        private GameRecord _selectedGame;
        private GameRecord _attachedGameRecord;
        private readonly ObservableCollection<HookThreadItem> _threads = new ObservableCollection<HookThreadItem>();
        private readonly Dictionary<string, HookThreadItem> _threadMap = new Dictionary<string, HookThreadItem>();
        private WindowProcessInfo _currentGame;
        private string _pendingThreadSpeaker = "";
        private DateTime _pendingSpeakerAt = DateTime.MinValue;
        private bool _allowClose;
        private bool _ready;

        public WorkbenchWindow(
            HookManager hook,
            HistoryStore history,
            Func<string, string, string, GameRecord, long, string, (string speaker, string text)?> onHookText,
            Action<long, GameRecord> onGameBound,
            Action<string, string> onPushHistoryLine,
            Action onStyleUpdated,
            Action onToggleOverlay,
            Action onOpenPalette,
            Action<string> onLookup,
            Action onResetPos,
            Action onLoadYomitan,
            Action onHotkeySettingChanged,
            Func<bool> isYomitanReady,
            Action onExit,
            Action onReloadAnim = null,
            Func<(string raw, string hookName, string hookCode, GameRecord game)> getLastRaw = null,
            Action onScreenshot = null)
        {
            InitializeComponent();
            _hook = hook;
            _history = history;
            _onHookText = onHookText;
            _onGameBound = onGameBound;
            _onPushHistoryLine = onPushHistoryLine;
            _onStyleUpdated = onStyleUpdated;
            _onToggleOverlay = onToggleOverlay;
            _onOpenPalette = onOpenPalette;
            _onLookup = onLookup;
            _onResetPos = onResetPos;
            _onLoadYomitan = onLoadYomitan;
            _onHotkeySettingChanged = onHotkeySettingChanged;
            _isYomitanReady = isYomitanReady;
            _onExit = onExit;
            _onReloadAnim = onReloadAnim;
            _getLastRaw = getLastRaw;
            _onScreenshot = onScreenshot;

            var cfg = SharedWebViewEnv.Config;
            if (cfg.WorkbenchWidth >= 840) Width = cfg.WorkbenchWidth;
            if (cfg.WorkbenchHeight >= 520) Height = cfg.WorkbenchHeight;

            ThreadList.ItemsSource = _threads;
            HistoryList.ItemsSource = _history.Items;
            _history.Changed += () => Dispatcher.BeginInvoke(() =>
            {
                SbHistory.Text = $"台词库: {_history.Items.Count} 句";
                RefreshHistoryFilter();
            });

            LoadSettingsIntoUI();
            LoadVoiceSettingsUI();
            LoadCableUI();
            RefreshGamesList();
            SwitchPage("games");
            RefreshProcesses();

            foreach (var l in AppLog.Snapshot()) LogBox.AppendText(l + "\n");
            _logHandler = line => Dispatcher.BeginInvoke(() =>
            {
                if (LogBox.Text.Length > 60000)
                    LogBox.Text = LogBox.Text.Substring(LogBox.Text.Length - 30000);
                LogBox.AppendText(line + "\n");
                LogBox.ScrollToEnd();
                SbHint.Text = line.Length > 15 ? line.Substring(15) : line;
            });
            AppLog.OnLine += _logHandler;

            _hookDiscHandler = pid => Dispatcher.BeginInvoke(() => HandleProcessDisconnected(pid));
            _hook.OnLog += msg => AppLog.Write(msg);
            _hook.OnDisconnected += _hookDiscHandler;
            _hook.OnThreadCreated += info => Dispatcher.BeginInvoke(() => AddOrGetThread(info));
            _hook.OnThreadRemoved += info => Dispatcher.BeginInvoke(() => RemoveThread(info));
            _hook.OnOutput += (info, text) => Dispatcher.BeginInvoke(() => HandleOutput(info, text));

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            Deactivated += (_, __) => _hotkeyRecorder.Stop();
            IsVisibleChanged += (_, __) => { if (!IsVisible) _hotkeyRecorder.Stop(); };
            Closed += (_, __) => _hotkeyRecorder.Dispose();
            PreviewKeyDown += Workbench_PreviewKeyDown;
            _ready = true;
            UpdateStatusBar();
        }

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

        private void SbHook_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => SwitchPage("hook");
        private void SbHistory_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => SwitchPage("history");
        private void SbPalette_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => _onOpenPalette?.Invoke();
        private void SbYomitan_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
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

        public void ForceClose()
        {
            SaveMetrics();
            try { AppLog.OnLine -= _logHandler; _hook.OnDisconnected -= _hookDiscHandler; } catch { }
            try { _voiceCaptureCts?.Cancel(); } catch { }
            try { _voiceDirWatcher?.Dispose(); _voiceCapture.Dispose(); _beepGuard.Dispose(); _cable.Dispose(); } catch { }
            _allowClose = true;
            Close();
        }

        private void SaveMetrics()
        {
            if (WindowState == WindowState.Normal)
            {
                SharedWebViewEnv.Config.WorkbenchWidth = Width;
                SharedWebViewEnv.Config.WorkbenchHeight = Height;
                SharedWebViewEnv.SaveConfig();
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveMetrics();
            if (!_allowClose) { e.Cancel = true; Hide(); return; }
            base.OnClosing(e);
        }
    }
}