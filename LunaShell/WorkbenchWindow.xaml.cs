using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace LunaShell
{
    public class HookThreadItem : INotifyPropertyChanged
    {
        private bool _selected;
        private string _latestText = "";
        private readonly Action<HookThreadItem, bool> _onToggle;

        public HookThreadEventArgs Info { get; }
        public string Key => Info.Key;
        public string HookName => Info.HookName;
        public string HookCode => Info.HookCode;

        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                _onToggle?.Invoke(this, value);
            }
        }

        public string LatestText
        {
            get => _latestText;
            set
            {
                if (_latestText == value) return;
                _latestText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LatestText)));
            }
        }

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem, bool> onToggle)
        {
            Info = info;
            _onToggle = onToggle;
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public partial class WorkbenchWindow : Window
    {
        private readonly HookManager _hook;
        private readonly HistoryStore _history;
        private readonly Action<string, long> _onSelectedText;
        private readonly Action<long> _onGameBound;
        private readonly Action _onStyleUpdated;
        private readonly Action _onToggleOverlay;
        private readonly Action _onOpenPalette;
        private readonly Action<string> _onLookup;
        private readonly Action _onResetPos;
        private readonly Action _onLoadYomitan;
        private readonly Action _onExit;
        private readonly Action _onReloadAnim;
        private readonly Func<bool> _isYomitanReady;
        private readonly Action _onHotkeySettingChanged;

        private List<WindowProcessInfo> _allProcs = new List<WindowProcessInfo>();
        private readonly ObservableCollection<HookThreadItem> _threads = new ObservableCollection<HookThreadItem>();
        private readonly Dictionary<string, HookThreadItem> _threadMap = new Dictionary<string, HookThreadItem>();
        private WindowProcessInfo _currentGame;
        private bool _allowClose;
        private bool _ready;

        public WorkbenchWindow(
            HookManager hook,
            HistoryStore history,
            Action<string, long> onSelectedText,
            Action<long> onGameBound,
            Action onStyleUpdated,
            Action onToggleOverlay,
            Action onOpenPalette,
            Action<string> onLookup,
            Action onResetPos,
            Action onLoadYomitan,
            Action onHotkeySettingChanged,
            Func<bool> isYomitanReady,
            Action onExit,
            Action onReloadAnim = null)
        {
            InitializeComponent();
            _hook = hook;
            _history = history;
            _onSelectedText = onSelectedText;
            _onGameBound = onGameBound;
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

            var cfg = SharedWebViewEnv.Config;
            if (cfg.WorkbenchWidth >= 780) Width = cfg.WorkbenchWidth;
            if (cfg.WorkbenchHeight >= 480) Height = cfg.WorkbenchHeight;

            ThreadList.ItemsSource = _threads;
            HistoryList.ItemsSource = _history.Items;
            _history.Changed += () => Dispatcher.BeginInvoke(() => { SbHistory.Text = $"历史: {_history.Items.Count} 句"; RefreshHistoryFilter(); });

            LoadSettingsIntoUI();
            SwitchPage("hook");
            RefreshProcesses();

            foreach (var l in AppLog.Snapshot()) LogBox.AppendText(l + "\n");
            AppLog.OnLine += line => Dispatcher.BeginInvoke(() =>
            {
                LogBox.AppendText(line + "\n");
                LogBox.ScrollToEnd();
                SbHint.Text = line.Length > 15 ? line.Substring(15) : line;
            });

            _hook.OnLog += msg => AppLog.Write(msg);
            _hook.OnThreadCreated += info => Dispatcher.BeginInvoke(() => AddOrGetThread(info));
            _hook.OnThreadRemoved += info => Dispatcher.BeginInvoke(() => RemoveThread(info));
            _hook.OnOutput += (info, text) => Dispatcher.BeginInvoke(() => HandleOutput(info, text));

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    e.Handled = true;
                    _onOpenPalette?.Invoke();
                }
            };
            _ready = true;
            UpdateStatusBar();
        }

        private void LoadSettingsIntoUI()
        {
            var c = SharedWebViewEnv.Config;
            FontSizeSlider.Value = Math.Clamp(c.FontSize, 16, 52);
            StrokeSlider.Value = Math.Clamp(c.StrokeWidth, 0, 4);
            OpacitySlider.Value = Math.Clamp(Math.Round(c.BgOpacity * 100), 0, 100);
            MaxWidthSlider.Value = Math.Clamp(c.MaxWidth, 360, 1600);
            TopmostBox.IsChecked = c.Topmost;
            AutoHideBarBox.IsChecked = c.AutoHideToolbar;
            AutoMinBox.IsChecked = c.AutoMinimizeOnLookup;
            GlobalHotkeyBox.IsChecked = c.EnableGlobalHotkeys;
            ShowOnStartBox.IsChecked = c.ShowWorkbenchOnStart;
            FlushDelaySlider.Value = Math.Clamp(c.FlushDelay, 50, 1000);
            TypewriterSpeedSlider.Value = Math.Clamp(c.TypewriterSpeedMs, 0, 80);
            TypewriterBox.IsChecked = c.TypewriterEnabled;
            TypewriterFadeBox.IsChecked = c.TypewriterFade;
            TypewriterIncBox.IsChecked = c.TypewriterIncremental;
            CustomUrlBox.Text = c.CustomSearchUrl ?? "";
            foreach (ComboBoxItem item in CodepageBox.Items)
            {
                if (item.Tag?.ToString() == c.Codepage.ToString())
                {
                    CodepageBox.SelectedItem = item;
                    break;
                }
            }
            UpdateSettingLabels();
        }

        private void UpdateSettingLabels()
        {
            FontSizeVal.Text = $"{(int)FontSizeSlider.Value}px";
            StrokeVal.Text = $"{StrokeSlider.Value:0.0}px";
            OpacityVal.Text = $"{(int)OpacitySlider.Value}%";
            MaxWidthVal.Text = $"{(int)MaxWidthSlider.Value}px";
            FlushDelayVal.Text = $"{(int)FlushDelaySlider.Value}ms";
            TypewriterSpeedVal.Text = $"{(int)TypewriterSpeedSlider.Value}ms";
        }

        public void SwitchPage(string page)
        {
            PageHook.Visibility = page == "hook" ? Visibility.Visible : Visibility.Collapsed;
            PageHistory.Visibility = page == "history" ? Visibility.Visible : Visibility.Collapsed;
            PageSettings.Visibility = page == "settings" ? Visibility.Visible : Visibility.Collapsed;
            var sel = (Brush)FindResource("JbBgSelected");
            NavHook.Background = page == "hook" ? sel : Brushes.Transparent;
            NavHistory.Background = page == "history" ? sel : Brushes.Transparent;
            NavSettings.Background = page == "settings" ? sel : Brushes.Transparent;
            Show();
            Activate();
        }

        public void UpdateStatusBar()
        {
            SbCodepage.Text = $"CP: {SharedWebViewEnv.Config.Codepage}";
            SbThreads.Text = $"活跃线程: {_threads.Count(t => t.Selected)}";
            SbHistory.Text = $"历史: {_history.Items.Count} 句";
            bool yr = _isYomitanReady?.Invoke() == true || !string.IsNullOrEmpty(SharedWebViewEnv.Config.YomitanId);
            SbYomitan.Text = yr ? "Yomitan: 已就绪" : "Yomitan: 未加载";
            if (_currentGame != null)
            {
                GameStatusDot.Fill = (Brush)FindResource("JbSuccess");
                GameStatusText.Text = $"{_currentGame.ExeName} [{_currentGame.Arch}]";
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

        private void RefreshProcesses()
        {
            _allProcs = Win32.ListWindowedProcesses().OrderBy(p => p.ExeName, StringComparer.OrdinalIgnoreCase).ToList();
            ApplyProcFilter();
        }

        private void ApplyProcFilter()
        {
            string f = (ProcFilterBox.Text ?? "").Trim();
            ProcList.ItemsSource = string.IsNullOrEmpty(f)
                ? _allProcs
                : _allProcs.Where(p => p.Display.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        private string MakeSig(HookThreadEventArgs info) =>
            $"{info.HookCode}|{info.Tp.ctx & 0xFFFF:X}|{info.Tp.ctx2 & 0xFFFF:X}";

        private HookThreadItem AddOrGetThread(HookThreadEventArgs info)
        {
            if (_threadMap.TryGetValue(info.Key, out var existing)) return existing;
            var item = new HookThreadItem(info, OnThreadToggled);
            _threadMap[info.Key] = item;
            _threads.Add(item);
            if (_currentGame != null &&
                SharedWebViewEnv.Config.SavedHooksByExe.TryGetValue(_currentGame.ExeName.ToLowerInvariant(), out var saved) &&
                saved.Contains(MakeSig(info)))
            {
                item.Selected = true;
            }
            UpdateStatusBar();
            return item;
        }

        private void RemoveThread(HookThreadEventArgs info)
        {
            if (_threadMap.Remove(info.Key, out var item)) _threads.Remove(item);
            UpdateStatusBar();
        }

        private void OnThreadToggled(HookThreadItem item, bool selected)
        {
            _hook.SyncThread(item.Info, selected);
            if (_currentGame != null)
            {
                string k = _currentGame.ExeName.ToLowerInvariant();
                SharedWebViewEnv.Config.SavedHooksByExe[k] = _threads.Where(t => t.Selected).Select(t => MakeSig(t.Info)).Distinct().ToList();
                SharedWebViewEnv.SaveConfig();
            }
            UpdateStatusBar();
        }

        private void HandleOutput(HookThreadEventArgs info, string text)
        {
            var item = AddOrGetThread(info);
            item.LatestText = text.Replace("\r", "").Replace("\n", " ");
            if (item.Selected) _onSelectedText?.Invoke(text, _currentGame?.Hwnd ?? 0);
        }

        private void AttachSelected()
        {
            if (ProcList.SelectedItem is not WindowProcessInfo proc) return;
            _currentGame = proc;
            _onGameBound?.Invoke(proc.Hwnd);
            _threads.Clear();
            _threadMap.Clear();
            AppLog.Write($"正在附加 {proc.Display} ...");
            _hook.Attach(proc.Pid, proc.Is64Bit);
            UpdateStatusBar();
        }

        private void RefreshHistoryFilter()
        {
            string q = (HistFilterBox.Text ?? "").Trim();
            HistoryList.ItemsSource = string.IsNullOrEmpty(q) ? _history.Items : _history.Filter(q);
        }

        private void Nav_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag is string tag) SwitchPage(tag); }
        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void HideToTray_Click(object sender, RoutedEventArgs e) { SaveMetrics(); Hide(); }
        private void Palette_Click(object sender, RoutedEventArgs e) => _onOpenPalette?.Invoke();
        private void Shot_Click(object sender, RoutedEventArgs e) => Win32.SendAltShiftS();
        private void ToggleOverlay_Click(object sender, RoutedEventArgs e) => _onToggleOverlay?.Invoke();
        private void OpenDict_Click(object sender, RoutedEventArgs e) => _onLookup?.Invoke("");
        private void Exit_Click(object sender, RoutedEventArgs e) => _onExit?.Invoke();
        private void RefreshProc_Click(object sender, RoutedEventArgs e) => RefreshProcesses();
        private void AttachProc_Click(object sender, RoutedEventArgs e) => AttachSelected();
        private void ProcList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => AttachSelected();
        private void ProcFilterBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyProcFilter();
        private void DetachAll_Click(object sender, RoutedEventArgs e)
        {
            _hook.DetachAll();
            _threads.Clear();
            _threadMap.Clear();
            _currentGame = null;
            AppLog.Write("已断开所有连接");
            UpdateStatusBar();
        }
        private void InsertHook_Click(object sender, RoutedEventArgs e)
        {
            if (_currentGame == null) { AppLog.Write("请先附加游戏"); return; }
            _hook.InsertHookCode(_currentGame.Pid, _currentGame.Is64Bit, HookCodeBox.Text.Trim());
        }
        private void CodepageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (CodepageBox.SelectedItem is ComboBoxItem cbi && int.TryParse(cbi.Tag?.ToString(), out int cp))
            {
                _hook.ApplySettings(cp, SharedWebViewEnv.Config.FlushDelay);
                UpdateStatusBar();
            }
        }
        private void HistFilterBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshHistoryFilter();
        private void HistCopy_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) { try { Clipboard.SetText(h.Text); } catch { } } }
        private void HistLookup_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onLookup?.Invoke(h.Text); }
        private void HistPush_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onSelectedText?.Invoke(h.Text, _currentGame?.Hwnd ?? 0); }
        private void HistList_DoubleClick(object sender, MouseButtonEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onSelectedText?.Invoke(h.Text, _currentGame?.Hwnd ?? 0); }
        private void HistClear_Click(object sender, RoutedEventArgs e) => _history.Clear();
        private void HistExport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Text File|*.txt", FileName = $"lunashell_history_{DateTime.Now:yyyyMMdd_HHmm}.txt" };
            if (dlg.ShowDialog(this) == true)
            {
                _history.ExportTxt(dlg.FileName);
                AppLog.Write($"已导出历史到: {dlg.FileName}");
            }
        }
        private void SetChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.FontSize = (int)FontSizeSlider.Value;
            c.StrokeWidth = Math.Round(StrokeSlider.Value, 1);
            c.BgOpacity = Math.Round(OpacitySlider.Value / 100.0, 2);
            c.MaxWidth = (int)MaxWidthSlider.Value;
            c.TypewriterSpeedMs = (int)TypewriterSpeedSlider.Value;
            int newDelay = (int)FlushDelaySlider.Value;
            if (c.FlushDelay != newDelay)
                _hook.ApplySettings(c.Codepage, newDelay);
            SharedWebViewEnv.SaveConfig();
            UpdateSettingLabels();
            _onStyleUpdated?.Invoke();
        }
        private void OptChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.Topmost = TopmostBox.IsChecked == true;
            c.AutoHideToolbar = AutoHideBarBox.IsChecked == true;
            c.AutoMinimizeOnLookup = AutoMinBox.IsChecked == true;
            c.EnableGlobalHotkeys = GlobalHotkeyBox.IsChecked == true;
            c.ShowWorkbenchOnStart = ShowOnStartBox.IsChecked == true;
            c.TypewriterEnabled = TypewriterBox.IsChecked == true;
            c.TypewriterFade = TypewriterFadeBox.IsChecked == true;
            c.TypewriterIncremental = TypewriterIncBox.IsChecked == true;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
            _onHotkeySettingChanged?.Invoke();
        }
        private void SaveCustomUrl_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.CustomSearchUrl = (CustomUrlBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存自定义搜索引擎 URL");
        }
        private void ResetPos_Click(object sender, RoutedEventArgs e) => _onResetPos?.Invoke();
        private void LoadYomitan_Click(object sender, RoutedEventArgs e) => _onLoadYomitan?.Invoke();
        private void OpenDir_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("explorer.exe", AppContext.BaseDirectory) { UseShellExecute = true });
        private void EditAnimScript_Click(object sender, RoutedEventArgs e)
        {
            string p = Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");
            if (!File.Exists(p)) _onReloadAnim?.Invoke();
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{p}\"") { UseShellExecute = true });
        }
        private void ReloadAnimScript_Click(object sender, RoutedEventArgs e) => _onReloadAnim?.Invoke();
        private void OpenLogDir_Click(object sender, RoutedEventArgs e)
        {
            string d = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(d);
            Process.Start(new ProcessStartInfo("explorer.exe", d) { UseShellExecute = true });
        }
    }
}