using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace LunaShell
{
    public partial class WebBrowserWindow : Window
    {
        private static WebBrowserWindow _shared;
        private static readonly List<WebBrowserWindow> _openWindows = new List<WebBrowserWindow>();

        private readonly ObservableCollection<BrowserTab> _tabs = new ObservableCollection<BrowserTab>();
        private BrowserTab _activeTab;
        private bool _isClosed;
        private bool _tempTopmostForMagpie;
        private readonly bool _uiReady;

        public WebBrowserWindow()
        {
            InitializeComponent();
            TabsStrip.ItemsSource = _tabs;
            ApplyAdaptiveWindowSize();
            LoadToolbarState();
            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += Browser_PreviewKeyDown;
            KeyDown += Browser_PreviewKeyDown;
            _openWindows.Add(this);
            _uiReady = true;
        }

        public static void SyncPurifyAll()
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(async () =>
            {
                foreach (var w in _openWindows.ToArray())
                {
                    w.UpdatePurifyButtonVisual();
                    foreach (var t in w._tabs.ToArray())
                    {
                        if (t.WebView.CoreWebView2 != null)
                            await WebContentFilter.PushSettingsToPageAsync(t.WebView.CoreWebView2);
                    }
                }
            });
        }

        public static void OpenUrl(string url, bool newWindow = false)
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(() =>
            {
                WebBrowserWindow win;
                if (!newWindow && _shared != null && !_shared._isClosed)
                {
                    win = _shared;
                }
                else
                {
                    win = new WebBrowserWindow();
                    if (!newWindow || _shared == null) _shared = win;
                }
                win.ShowAndFocus();
                _ = win.OpenTabAsync(url);
            });
        }

        public static void OpenExtensionsManager()
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(async () =>
            {
                WebBrowserWindow win;
                bool created = false;
                if (_shared != null && !_shared._isClosed)
                {
                    win = _shared;
                }
                else
                {
                    win = new WebBrowserWindow();
                    _shared = win;
                    created = true;
                }
                win.ShowAndFocus();
                if (created || win._tabs.Count == 0)
                    await win.OpenTabAsync("https://vndb.org/");
                else if (win._activeTab?.InitTask != null)
                    await win._activeTab.InitTask;
                if (!win._isClosed)
                    await win.ShowExtensionsMenuAsync(win.ExtensionsBtn);
            });
        }

        private void ApplyAdaptiveWindowSize()
        {
            var wa = SystemParameters.WorkArea;
            var cfg = SharedWebViewEnv.Config;
            double targetW = cfg.BrowserWidth >= 680 ? cfg.BrowserWidth : Math.Round(Math.Clamp(wa.Width * 0.80, 680, 1260));
            double targetH = cfg.BrowserHeight >= 420 ? cfg.BrowserHeight : Math.Round(Math.Clamp(wa.Height * 0.84, 420, 780));
            Width = Math.Min(targetW, Math.Max(MinWidth, wa.Width - 24));
            Height = Math.Min(targetH, Math.Max(MinHeight, wa.Height - 24));
            Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2);
            Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2);
            if (cfg.BrowserMaximized)
                WindowState = WindowState.Maximized;
        }

        private void LoadToolbarState()
        {
            string eng = SharedWebViewEnv.Config.BrowserSearchEngine ?? "google";
            foreach (ComboBoxItem item in EngineBox.Items)
            {
                if (item.Tag?.ToString() == eng) { EngineBox.SelectedItem = item; break; }
            }
            if (EngineBox.SelectedItem == null && EngineBox.Items.Count > 0)
                EngineBox.SelectedIndex = 0;
            UpdatePurifyButtonVisual();
        }

        private void UpdatePurifyButtonVisual()
        {
            bool on = SharedWebViewEnv.Config.WebBlockAdsAndAi;
            PurifyToggleBtn.Content = on ? "🛡 净化:开" : "🛡 净化:关";
            PurifyToggleBtn.Opacity = on ? 1.0 : 0.65;
        }

        private void SaveWindowMetrics()
        {
            var cfg = SharedWebViewEnv.Config;
            cfg.BrowserMaximized = WindowState == WindowState.Maximized;
            if (WindowState == WindowState.Normal)
            {
                cfg.BrowserWidth = Width;
                cfg.BrowserHeight = Height;
            }
            SharedWebViewEnv.SaveConfig();
        }

        public void ShowAndFocus()
        {
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && MagpieInterop.IsMagpieScaling())
            {
                _tempTopmostForMagpie = true;
                Topmost = true;
            }
            else if (_tempTopmostForMagpie)
            {
                _tempTopmostForMagpie = false;
                Topmost = false;
            }
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            if (_tempTopmostForMagpie)
                MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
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

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveWindowMetrics();
            _isClosed = true;
            _openWindows.Remove(this);
            if (ReferenceEquals(_shared, this)) _shared = null;
            foreach (var t in _tabs.ToList())
            {
                BrowserHost.Children.Remove(t.WebView);
                try { t.WebView.Dispose(); } catch { }
            }
            _tabs.Clear();
            base.OnClosing(e);
        }
    }
}