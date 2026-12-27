using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class DictBrowserWindow : Window
    {
        private Task _initTask;
        private string _yomitanId = "";
        private string _currentWord = "";
        private string _currentEngine = "google";
        private long _lastGameHwnd;
        private bool _allowClose;
        private bool _tempTopmostForMagpie;
        private readonly Action _onOpenPalette;

        public bool IsYomitanReady => !string.IsNullOrEmpty(_yomitanId);
        public event Action OnYomitanChanged;
        public event Action OnReturnedToGame;

        public DictBrowserWindow(Action onOpenPalette)
        {
            InitializeComponent();
            _onOpenPalette = onOpenPalette;
            _currentEngine = SharedWebViewEnv.Config.DefaultEngine ?? "google";
            if (SharedWebViewEnv.Config.DictWidth >= 760) Width = SharedWebViewEnv.Config.DictWidth;
            if (SharedWebViewEnv.Config.DictHeight >= 460) Height = SharedWebViewEnv.Config.DictHeight;
            if (SharedWebViewEnv.Config.DictSplitWidth >= 260) LeftCol.Width = new GridLength(SharedWebViewEnv.Config.DictSplitWidth);
            UpdateEngineHighlight();

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += Dict_PreviewKeyDown;
        }

        private void Dict_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                ReturnToGame();
            }
            else if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                SearchBox.Focus();
                SearchBox.SelectAll();
            }
            else if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                _onOpenPalette?.Invoke();
            }
            else if (e.Key == Key.F5 || (e.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control))
            {
                e.Handled = true;
                WebPane.CoreWebView2?.Reload();
            }
            else if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (WebPane.CoreWebView2?.CanGoBack == true) WebPane.CoreWebView2.GoBack();
            }
            else if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (WebPane.CoreWebView2?.CanGoForward == true) WebPane.CoreWebView2.GoForward();
            }
            else if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                YomitanView.Focus();
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                string eng = e.Key switch
                {
                    Key.D1 => "google",
                    Key.D2 => "kotobank",
                    Key.D3 => "weblio",
                    Key.D4 => "pixiv",
                    Key.D5 => "wiki",
                    Key.D6 => "custom",
                    _ => null
                };
                if (eng != null)
                {
                    e.Handled = true;
                    SelectEngine(eng);
                }
            }
        }

        public void ForceClose()
        {
            SaveWindowMetrics();
            _allowClose = true;
            Close();
        }

        private void SaveWindowMetrics()
        {
            if (WindowState == WindowState.Normal)
            {
                SharedWebViewEnv.Config.DictWidth = Width;
                SharedWebViewEnv.Config.DictHeight = Height;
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

        private void UpdateEngineHighlight()
        {
            var accent = (Brush)FindResource("JbAccent");
            var def = new SolidColorBrush(Color.FromRgb(49, 51, 56));
            Button[] btns = { EngGoogle, EngKotobank, EngWeblio, EngPixiv, EngWiki, EngCustom };
            foreach (var b in btns)
                b.Background = (b.Tag?.ToString() == _currentEngine) ? accent : def;
        }

                public async Task EnsureInitializedAsync()
        {
            _initTask ??= InitAsync();
            try
            {
                await _initTask;
            }
            catch
            {
                _initTask = null;
                throw;
            }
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
            var bg = System.Drawing.Color.FromArgb(255, 30, 31, 34);
            YomitanView.DefaultBackgroundColor = bg;
            WebPane.DefaultBackgroundColor = bg;
            var env = await SharedWebViewEnv.GetAsync();
            await YomitanView.EnsureCoreWebView2Async(env);
            await WebPane.EnsureCoreWebView2Async(env);
            WebPane.CoreWebView2.NewWindowRequested += (s, e) =>
            {
                e.Handled = true;
                WebPane.CoreWebView2.Navigate(e.Uri);
            };
            WebPane.CoreWebView2.NavigationCompleted += (s, e) =>
            {
                if (WebPane.Source != null && !SearchBox.IsKeyboardFocused)
                    DictWordBadge.Text = WebPane.Source.Host;
            };
            _yomitanId = await SharedWebViewEnv.EnsureYomitanAsync(YomitanView.CoreWebView2.Profile);
            if (string.IsNullOrEmpty(_yomitanId))
                ShowYomitanHint();
            else if (string.IsNullOrEmpty(_currentWord))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html");
            OnYomitanChanged?.Invoke();
        }

        private void ShowYomitanHint()
        {
            YomitanView.CoreWebView2.NavigateToString(@"
<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>body{background:#1e1f22;color:#dfe1e5;font-family:'Yu Gothic UI',sans-serif;padding:22px;line-height:1.75}
code{background:#2b2d30;padding:2px 6px;border-radius:4px;color:#548af7}</style></head>
<body><h3>尚未加载 Yomitan</h3>
<p>点上方 <b>「重选拓展」</b> 选择你解压后的 Edge Yomitan 文件夹里的 <code>manifest.json</code>，或运行 <code>patch.ps1</code> 绑定。</p>
<p>加载一次后永久保存在 <code>webview_data</code> 中。</p></body></html>");
        }

        private string BuildEngineUrl(string engine, string word)
        {
            string q = Uri.EscapeDataString(word);
            return engine switch
            {
                "kotobank" => $"https://kotobank.jp/word/{q}",
                "weblio" => $"https://www.weblio.jp/content/{q}",
                "pixiv" => $"https://dic.pixiv.net/a/{q}",
                "wiki" => $"https://ja.wikipedia.org/wiki/{q}",
                "custom" => (SharedWebViewEnv.Config.CustomSearchUrl ?? "https://www.google.co.jp/search?q={q}&udm=14").Replace("{q}", q),
                _ => $"https://www.google.co.jp/search?q={q}&udm=14",
            };
        }

        public async Task LookupAsync(string word, long gameHwnd)
        {
            if (gameHwnd != 0) _lastGameHwnd = gameHwnd;
            word = (word ?? "").Trim();
            _currentWord = word;
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && Win32.IsMagpieScaling())
            {
                _tempTopmostForMagpie = true;
                Topmost = true;
            }
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            if (_tempTopmostForMagpie)
                Win32.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
            await EnsureInitializedAsync();
            if (string.IsNullOrEmpty(word))
            {
                if (!string.IsNullOrEmpty(_yomitanId) &&
                    (YomitanView.Source == null || YomitanView.Source.AbsoluteUri == "about:blank"))
                {
                    YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html");
                }
                return;
            }

            SearchBox.Text = word;
            if (word.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                word.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                WebPane.CoreWebView2.Navigate(word);
                return;
            }

            DictWordBadge.Text = $"查词: {word}";
            if (!string.IsNullOrEmpty(_yomitanId))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(word)}");
            else
                ShowYomitanHint();
            WebPane.CoreWebView2.Navigate(BuildEngineUrl(_currentEngine, word));
        }

        public async Task PromptLoadYomitanAsync()
        {
            Show(); Activate();
            await EnsureInitializedAsync();
            var dlg = new OpenFileDialog { Title = "选择 Yomitan 目录下的 manifest.json", Filter = "manifest.json|manifest.json" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                _yomitanId = await SharedWebViewEnv.LoadYomitanFromDirAsync(YomitanView.CoreWebView2.Profile, Path.GetDirectoryName(dlg.FileName));
                OnYomitanChanged?.Invoke();
                AppLog.Write($"已加载 Yomitan 拓展: {_yomitanId}");
                string url = string.IsNullOrEmpty(_currentWord)
                    ? $"chrome-extension://{_yomitanId}/search.html"
                    : $"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(_currentWord)}";
                YomitanView.CoreWebView2.Navigate(url);
            }
            catch (Exception ex)
            {
                AppLog.Write($"加载 Yomitan 失败: {ex.Message}");
                MessageBox.Show(ex.Message, "加载 Yomitan 失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void ReturnToGame()
        {
            SaveWindowMetrics();
            if (_tempTopmostForMagpie)
            {
                _tempTopmostForMagpie = false;
                Topmost = false;
            }
            Hide();
            if (_lastGameHwnd != 0) Win32.Restore(_lastGameHwnd);
            OnReturnedToGame?.Invoke();
        }

        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void BackGameBtn_Click(object sender, RoutedEventArgs e) => ReturnToGame();
        private void NavBack_Click(object sender, RoutedEventArgs e) { if (WebPane.CoreWebView2?.CanGoBack == true) WebPane.CoreWebView2.GoBack(); }
        private void NavFwd_Click(object sender, RoutedEventArgs e) { if (WebPane.CoreWebView2?.CanGoForward == true) WebPane.CoreWebView2.GoForward(); }
        private void NavReload_Click(object sender, RoutedEventArgs e) => WebPane.CoreWebView2?.Reload();
        private void Palette_Click(object sender, RoutedEventArgs e) => _onOpenPalette?.Invoke();
        private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            try
            {
                await LookupAsync(SearchBox.Text, _lastGameHwnd);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[LookupError] {ex.Message}");
            }
        }

        private void SelectEngine(string eng)
        {
            _currentEngine = eng;
            SharedWebViewEnv.Config.DefaultEngine = eng;
            SharedWebViewEnv.SaveConfig();
            UpdateEngineHighlight();
            if (!string.IsNullOrEmpty(_currentWord) && WebPane.CoreWebView2 != null)
                WebPane.CoreWebView2.Navigate(BuildEngineUrl(eng, _currentWord));
        }

        private void EngineBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string eng)
                SelectEngine(eng);
        }

        private void YomiSearch_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_yomitanId) && YomitanView.CoreWebView2 != null)
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(_currentWord)}");
        }

        private void YomiSettings_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_yomitanId) && YomitanView.CoreWebView2 != null)
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/settings.html");
        }

        private async void LoadYomitanBtn_Click(object sender, RoutedEventArgs e) => await PromptLoadYomitanAsync();
    }
}