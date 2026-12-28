using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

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
        private System.Windows.Threading.DispatcherTimer _magpieWatchTimer;
        private FileSystemWatcher _animWatcher;
        private System.Threading.Timer _animReloadTimer;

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

        private static string AnimScriptPath => Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");

        [StructLayout(LayoutKind.Sequential)]
        private struct MARGINS
        {
            public int cxLeftWidth;
            public int cxRightWidth;
            public int cyTopHeight;
            public int cyBottomHeight;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr hWnd, ref MARGINS pMarInset);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hWnd, int attr, ref int attrValue, int attrSize);

        public OverlayWindow()
        {
            InitializeComponent();
            OverlayView.DefaultBackgroundColor = Color.Transparent;
            Topmost = SharedWebViewEnv.Config.Topmost;
            RestorePositionSafe();
            Loaded += async (_, __) => await InitAsync();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            var src = HwndSource.FromHwnd(hwnd);
            if (src?.CompositionTarget != null)
                src.CompositionTarget.BackgroundColor = System.Windows.Media.Colors.Transparent;
            var margins = new MARGINS { cxLeftWidth = -1, cxRightWidth = -1, cyTopHeight = -1, cyBottomHeight = -1 };
            DwmExtendFrameIntoClientArea(hwnd, ref margins);
            int noRound = 1; // DWMWCP_DONOTROUND
            DwmSetWindowAttribute(hwnd, 33, ref noRound, sizeof(int));
            int noBorder = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE
            DwmSetWindowAttribute(hwnd, 34, ref noBorder, sizeof(int));
        }

        private async Task InitAsync()
        {
            try
            {
                AppLog.Write("LunaShell Workbench v2 启动中...");
                GameDb.Init();
                TextScriptEngine.StartWatcher();

                OverlayView.DefaultBackgroundColor = Color.Transparent;
                await SharedWebViewEnv.EnsureOverlayAsync(OverlayView);
                OverlayView.CoreWebView2.ProcessFailed += (_, e) =>
                {
                    AppLog.Write($"[WebView2进程异常] {e.ProcessFailedKind}");
                    Dispatcher.BeginInvoke(() =>
                    {
                        if (!_exiting && OverlayView.CoreWebView2 != null)
                            OverlayView.CoreWebView2.NavigateToString(OverlayHtmlTemplate.Html);
                    });
                };
                OverlayView.CoreWebView2.WebMessageReceived += OnWebMessage;
                OverlayView.CoreWebView2.ContextMenuRequested += OnOverlayContextMenuRequested;

                WatchAnimScript();
                OverlayView.CoreWebView2.NavigationCompleted += async (_, __) =>
                {
                    await LoadAnimScriptAsync(false);
                    ApplyStyleToOverlay();
                };
                OverlayView.CoreWebView2.NavigateToString(OverlayHtmlTemplate.Html);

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
            _magpieWatchTimer = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
            _magpieWatchTimer.Tick += (_, __) => SyncMagpieZOrderTick();
            _magpieWatchTimer.Start();

            _hook.InitHost64();
                if (SharedWebViewEnv.Config.ShowWorkbenchOnStart)
                {
                    _wbWin.Show();
                    _wbWin.Activate();
                }
                AppLog.Write("LunaShell v2 就绪。");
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
            try { _animReloadTimer?.Dispose(); _animWatcher?.Dispose(); } catch { }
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