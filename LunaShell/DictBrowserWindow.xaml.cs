using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;

namespace LunaShell
{
    public partial class DictBrowserWindow : Window
    {
        private Task _initTask;
        private Task _webPaneInitTask;
        private string _yomitanId = "";
        private string _currentWord = "";
        private string _currentEngine = "google";
        private long _lastGameHwnd;
        private bool _allowClose;
        private bool _tempTopmostForMagpie;
        private bool _prewarming;
        private bool _lookupActive;
        private double _prewarmSavedLeft;
        private double _prewarmSavedTop;
        private readonly Action _onOpenPalette;

        public bool IsYomitanReady => !string.IsNullOrEmpty(_yomitanId);
        public event Action OnYomitanChanged;
        public event Action OnReturnedToGame;

        public DictBrowserWindow(Action onOpenPalette)
        {
            InitializeComponent();
            _onOpenPalette = onOpenPalette;
            _currentEngine = SharedWebViewEnv.Config.DefaultEngine ?? "google";

            var wa = SystemParameters.WorkArea;
            double cfgW = SharedWebViewEnv.Config.DictWidth;
            double cfgH = SharedWebViewEnv.Config.DictHeight;
            double targetW = cfgW >= 680 ? cfgW : Math.Round(Math.Clamp(wa.Width * 0.80, 680, 1200));
            double targetH = cfgH >= 420 ? cfgH : Math.Round(Math.Clamp(wa.Height * 0.82, 420, 760));
            Width = Math.Min(targetW, Math.Max(MinWidth, wa.Width - 24));
            Height = Math.Min(targetH, Math.Max(MinHeight, wa.Height - 24));

            double cfgL = SharedWebViewEnv.Config.DictLeft;
            double cfgT = SharedWebViewEnv.Config.DictTop;
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (double.IsFinite(cfgL) && double.IsFinite(cfgT) &&
                cfgL >= vx - 40 && cfgL <= vx + vw - 120 &&
                cfgT >= vy - 40 && cfgT <= vy + vh - 80)
            {
                Left = cfgL;
                Top = cfgT;
            }
            else
            {
                Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2);
                Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2);
            }

            if (SharedWebViewEnv.Config.DictSplitWidth >= 240)
                LeftCol.Width = new GridLength(Math.Min(SharedWebViewEnv.Config.DictSplitWidth, Width * 0.55));
            UpdateEngineHighlight();

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += Dict_PreviewKeyDown;
            KeyDown += Dict_PreviewKeyDown;
        }

        public void ForceClose()
        {
            SaveWindowMetrics();
            _allowClose = true;
            Close();
        }

        private void SaveWindowMetrics()
        {
            if (_prewarming) return;
            if (WindowState == WindowState.Normal && Left > -10000 && Top > -10000)
            {
                SharedWebViewEnv.Config.DictWidth = Width;
                SharedWebViewEnv.Config.DictHeight = Height;
                SharedWebViewEnv.Config.DictLeft = Left;
                SharedWebViewEnv.Config.DictTop = Top;
            }
            if (LeftCol.ActualWidth >= 260)
                SharedWebViewEnv.Config.DictSplitWidth = LeftCol.ActualWidth;
            SharedWebViewEnv.SaveConfig();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveWindowMetrics();
            if (!_allowClose) { e.Cancel = true; ReturnToGame(); return; }
            base.OnClosing(e);
        }

        public async Task EnsureInitializedAsync()
        {
            _initTask ??= InitAsync();
            try { await _initTask; }
            catch { _initTask = null; throw; }
        }

        private async Task EnsureWebPaneAsync()
        {
            await EnsureInitializedAsync();
            _webPaneInitTask ??= InitWebPaneAsync();
            try { await _webPaneInitTask; }
            catch { _webPaneInitTask = null; throw; }
        }

        private Task WaitLoadedAsync()
        {
            if (IsLoaded) return Task.CompletedTask;
            var tcs = new TaskCompletionSource<bool>();
            RoutedEventHandler h = null;
            h = (_, __) => { Loaded -= h; tcs.TrySetResult(true); };
            Loaded += h;
            return tcs.Task;
        }

        private async Task InitAsync()
        {
            await WaitLoadedAsync();
            await SharedWebViewEnv.EnsureAppViewAsync(YomitanView);
            YomitanView.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
            YomitanView.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
            _yomitanId = await SharedWebViewEnv.EnsureYomitanAsync(YomitanView.CoreWebView2.Profile);

            if (string.IsNullOrEmpty(_yomitanId))
                ShowYomitanHint();
            else if (string.IsNullOrEmpty(_currentWord))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html");

            OnYomitanChanged?.Invoke();
        }

        private async Task InitWebPaneAsync()
        {
            await WaitLoadedAsync();
            await SharedWebViewEnv.EnsureAppViewAsync(WebPane);
            await WebViewBrowserHelpers.ConfigureCommonWebViewAsync(WebPane.CoreWebView2);
            WebPane.CoreWebView2.NewWindowRequested += (s, e) => { e.Handled = true; WebBrowserWindow.OpenUrl(e.Uri); };
            WebPane.CoreWebView2.NavigationCompleted += (s, e) =>
            {
                if (WebPane.Source == null || SearchBox.IsKeyboardFocused) return;
                string host = WebPane.Source.Host;
                if (!string.IsNullOrEmpty(host))
                {
                    bool isUrl = _currentWord.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                                 _currentWord.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                    DictWordBadge.Text = (string.IsNullOrEmpty(_currentWord) || isUrl)
                        ? host
                        : $"查词: {_currentWord} ({host})";
                }
                if (host.Equals("vndb.org", StringComparison.OrdinalIgnoreCase) ||
                    host.EndsWith(".vndb.org", StringComparison.OrdinalIgnoreCase))
                {
                    SearchBox.Text = WebPane.Source.AbsoluteUri;
                }
            };
        }
    }
}