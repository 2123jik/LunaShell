using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;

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
        private readonly Action _historyChangedHandler;
        private readonly Action<string> _hookLogHandler;
        private readonly Action<uint> _hookDiscHandler;
        private readonly Action<HookThreadEventArgs> _hookCreatedHandler;
        private readonly Action<HookThreadEventArgs> _hookRemovedHandler;
        private readonly Action<HookThreadEventArgs, string> _hookOutputHandler;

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
            _hook = hook; _history = history;
            _onHookText = onHookText; _onGameBound = onGameBound;
            _onPushHistoryLine = onPushHistoryLine; _onStyleUpdated = onStyleUpdated;
            _onToggleOverlay = onToggleOverlay; _onOpenPalette = onOpenPalette;
            _onLookup = onLookup; _onResetPos = onResetPos;
            _onLoadYomitan = onLoadYomitan; _onHotkeySettingChanged = onHotkeySettingChanged;
            _isYomitanReady = isYomitanReady; _onExit = onExit;
            _onReloadAnim = onReloadAnim; _getLastRaw = getLastRaw; _onScreenshot = onScreenshot;

            var cfg = SharedWebViewEnv.Config;
            if (cfg.WorkbenchWidth >= 840) Width = cfg.WorkbenchWidth;
            if (cfg.WorkbenchHeight >= 520) Height = cfg.WorkbenchHeight;

            ThreadList.ItemsSource = _threads;
            HistoryList.ItemsSource = _history.Items;

            _historyChangedHandler = () => Dispatcher.BeginInvoke(() =>
            {
                SbHistory.Text = $"台词库: {_history.Items.Count} 句";
                RefreshHistoryFilter();
            });
            _history.Changed += _historyChangedHandler;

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

            _hookLogHandler = msg => AppLog.Write(msg);
            _hookDiscHandler = pid => Dispatcher.BeginInvoke(() => HandleProcessDisconnected(pid));
            _hookCreatedHandler = info => Dispatcher.BeginInvoke(() => AddOrGetThread(info));
            _hookRemovedHandler = info => Dispatcher.BeginInvoke(() => RemoveThread(info));
            _hookOutputHandler = (info, text) => Dispatcher.BeginInvoke(() => HandleOutput(info, text));
            _hook.OnLog += _hookLogHandler;
            _hook.OnDisconnected += _hookDiscHandler;
            _hook.OnThreadCreated += _hookCreatedHandler;
            _hook.OnThreadRemoved += _hookRemovedHandler;
            _hook.OnOutput += _hookOutputHandler;

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            Deactivated += (_, __) => _hotkeyRecorder.Stop();
            IsVisibleChanged += (_, __) => { if (!IsVisible) _hotkeyRecorder.Stop(); };
            Closed += (_, __) => _hotkeyRecorder.Dispose();
            PreviewKeyDown += Workbench_PreviewKeyDown;
            _ready = true;
            UpdateStatusBar();
        }

        public void ForceClose()
        {
            SaveMetrics();
            try
            {
                AppLog.OnLine -= _logHandler;
                _history.Changed -= _historyChangedHandler;
                _hook.OnLog -= _hookLogHandler;
                _hook.OnDisconnected -= _hookDiscHandler;
                _hook.OnThreadCreated -= _hookCreatedHandler;
                _hook.OnThreadRemoved -= _hookRemovedHandler;
                _hook.OnOutput -= _hookOutputHandler;
            }
            catch { }
            try { _voice.Dispose(); _cable.Dispose(); } catch { }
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