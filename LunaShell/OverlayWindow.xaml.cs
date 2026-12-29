using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace LunaShell
{
    public partial class OverlayWindow : Window
    {
        private HookManager _hook;
        private HistoryStore _history;
        private WorkbenchWindow _wbWin;
        private DictBrowserWindow _dictWin;
        private CommandPaletteWindow _palette;
        private TrayIconHelper _tray;
        private GlobalHotkeyHelper _hotkeys;
        private HwndSource _overlaySource;
        private DispatcherTimer _magpieWatchTimer;
        private DispatcherTimer _twTimer;
        private DispatcherTimer _toastTimer;

        private long _gameHwnd;
        private string _currentSpeaker = "";
        private string _currentText = "";
        private string _lastRawText = "";
        private string _lastHookName = "";
        private string _lastHookCode = "";
        private string _lastSpeakerHint = "";
        private GameRecord _lastGameRecord;
        private bool _exiting;
        private bool _clickThrough;
        private bool _hookPaused;
        private bool _magpieScalingActive;
        private bool _wasMagpieScalingBeforeLookup;
        private bool _sendingShortcut;
        private bool _pointerInOverlay;
        private bool _subtitleHidden;

        public OverlayWindow()
        {
            InitializeComponent();
            Topmost = SharedWebViewEnv.Config.Topmost;
            RestorePositionSafe();

            _twTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(22) };
            _twTimer.Tick += TypewriterTimer_Tick;

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            _toastTimer.Tick += (_, __) =>
            {
                _toastTimer.Stop();
                ToastBorder.Visibility = Visibility.Collapsed;
            };

            Loaded += (_, __) => Init();
        }

        private void Init()
        {
            try
            {
                AppLog.Write("LunaShell Workbench v2 启动中...");
                GameDb.Init();
                TextScriptEngine.StartWatcher();

                _history = new HistoryStore();
                _history.LoadFromDb();
                _palette = new CommandPaletteWindow(BuildCommands(), w => _ = DoLookupAsync(w));
                _dictWin = new DictBrowserWindow(() => _palette.Open());
                _dictWin.OnReturnedToGame += OnDictReturnedToGame;
                _hook = new HookManager();

                _wbWin = CreateWorkbenchWindow();
                _dictWin.OnYomitanChanged += () => Dispatcher.BeginInvoke(() => _wbWin?.UpdateStatusBar());
                _wbWin.UpdateStatusBar();

                _tray = new TrayIconHelper(
                    () => Dispatcher.Invoke(() => { _wbWin.Show(); _wbWin.Activate(); }),
                    () => Dispatcher.Invoke(ToggleOverlay),
                    () => Dispatcher.Invoke(() => _palette.Open()),
                    () => Dispatcher.Invoke(() => _ = DoLookupAsync("")),
                    () => Dispatcher.Invoke(() => _wbWin.SwitchPage("settings")),
                    () => Dispatcher.Invoke(ResetPosition),
                    () => Dispatcher.Invoke(SendScreenshotSafe),
                    () => Dispatcher.Invoke(ExitApp));

                _hotkeys = new GlobalHotkeyHelper();
                _hotkeys.Attach(this);
                ApplyGlobalHotkeys();

                var overlayHwnd = new WindowInteropHelper(this).EnsureHandle();
                MagpieInterop.AllowMagpieMessages(overlayHwnd);
                _overlaySource = HwndSource.FromHwnd(overlayHwnd);
                _overlaySource?.AddHook(OverlayWndProc);
                _magpieWatchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                _magpieWatchTimer.Tick += (_, __) => SyncMagpieZOrderTick();
                _magpieWatchTimer.Start();

                ApplyStyleToOverlay();
                RenderSubtitle("", "LunaShell 已就绪 · 点 ▤ 启动或附加游戏", allowTypewriter: false);

                _hook.InitHost64();
                if (SharedWebViewEnv.Config.SudachiEnabled)
                    JapaneseTokenizerService.WarmupInBackground(() => Dispatcher.BeginInvoke(() => _wbWin?.UpdateSudachiStatusUI()));
                _ = Task.Delay(600).ContinueWith(delayTask =>
                {
                    _ = Dispatcher.BeginInvoke(() =>
                    {
                        if (!_exiting && _dictWin != null)
                            _ = _dictWin.PrewarmAsync();
                    });
                });
                if (SharedWebViewEnv.Config.ShowWorkbenchOnStart)
                {
                    _wbWin.Show();
                    _wbWin.Activate();
                }
                AppLog.Write("LunaShell v2 就绪（原生零拷贝悬浮窗）。");
            }
            catch (Exception ex)
            {
                AppLog.Write($"[启动初始化失败] {ex}");
                MessageBox.Show($"LunaShell 启动初始化失败：\n{ex.Message}\n\n详情已写入 logs/lunashell.log", "LunaShell 启动错误", MessageBoxButton.OK, MessageBoxImage.Error);
                ExitApp();
            }
        }

        private WorkbenchWindow CreateWorkbenchWindow() => new WorkbenchWindow(
            _hook, _history,
            (rawText, hookName, hookCode, game, hwnd, speakerHint) =>
            {
                if (hwnd != 0) _gameHwnd = hwnd;
                _lastRawText = rawText ?? "";
                _lastHookName = hookName ?? "";
                _lastHookCode = hookCode ?? "";
                _lastSpeakerHint = speakerHint ?? "";
                _lastGameRecord = game;
                if (_hookPaused) return null;

                var res = TextScriptEngine.Process(game, rawText, hookName, hookCode, game?.ExeName ?? "", speakerHint);
                if (res.drop) return null;
                string sp = (res.speaker ?? "").Trim();
                string tx = (res.text ?? "").Trim();
                long gid = game?.Id ?? 0;
                if (string.IsNullOrEmpty(tx)) return null;
                if (_history.IsDuplicateInDb(gid, sp, tx, out string dupReason))
                {
                    string preview = tx.Replace("\r", "").Replace("\n", " ");
                    if (preview.Length > 60) preview = preview.Substring(0, 60) + "…";
                    AppLog.Write($"[DB去重] 已拦截 ({dupReason}): {preview}");
                    return null;
                }

                _history.AddProcessed(gid, game?.Title ?? "", sp, tx, rawText, hookCode, hookName, speakerHint);
                PushTextToOverlay(sp, tx);
                return (sp, tx);
            },
            (hwnd, _) => { if (hwnd != 0) _gameHwnd = hwnd; },
            (sp, tx) => PushTextToOverlay(sp, tx),
            ApplyStyleToOverlay, ToggleOverlay, () => _palette.Open(), w => _ = DoLookupAsync(w),
            ResetPosition, () => _ = _dictWin.PromptLoadYomitanAsync(), ApplyGlobalHotkeys,
            () => _dictWin.IsYomitanReady, ExitApp, () => _ = LoadAnimScriptAsync(true),
            () => (_lastRawText, _lastHookName, _lastHookCode, _lastGameRecord), SendScreenshotSafe);

        private void OnDictReturnedToGame()
        {
            if (_wasMagpieScalingBeforeLookup && SharedWebViewEnv.Config.MagpieRestoreOnBack && !MagpieInterop.IsMagpieScaling())
            {
                _wasMagpieScalingBeforeLookup = false;
                _ = Task.Delay(180).ContinueWith(_ => MagpieInterop.TriggerMagpieAsync(_gameHwnd));
            }
            else
            {
                _wasMagpieScalingBeforeLookup = false;
            }
        }

        private void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;
            AppLog.Write("正在退出 LunaShell...");
            try
            {
                SharedWebViewEnv.Config.OverlayLeft = Left;
                SharedWebViewEnv.Config.OverlayTop = Top;
                SharedWebViewEnv.SaveConfig();
            }
            catch { }
            try { _twTimer?.Stop(); _toastTimer?.Stop(); } catch { }
            try { _magpieWatchTimer?.Stop(); _overlaySource?.RemoveHook(OverlayWndProc); } catch { }
            try { TextScriptEngine.StopWatcher(); } catch { }
            try { _hotkeys?.Dispose(); } catch { }
            try { _tray?.Dispose(); } catch { }
            try { _palette?.Close(); } catch { }
            try { _wbWin?.ForceClose(); } catch { }
            try { _dictWin?.ForceClose(); } catch { }
            try { _hook?.Dispose(); } catch { }
            try { AppLog.Flush(); } catch { }
            try { Application.Current.Shutdown(); } catch { }
            Environment.Exit(0);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_exiting) { e.Cancel = true; ExitApp(); return; }
            base.OnClosing(e);
        }
    }
}