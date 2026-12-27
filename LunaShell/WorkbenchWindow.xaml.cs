using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
        private bool _isNameThread;
        private string _latestText = "";
        private readonly Action<HookThreadItem> _onChanged;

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
                _onChanged?.Invoke(this);
            }
        }

        public bool IsNameThread
        {
            get => _isNameThread;
            set
            {
                if (_isNameThread == value) return;
                _isNameThread = value;
                if (value && !_selected)
                {
                    _selected = true;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                }
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsNameThread)));
                _onChanged?.Invoke(this);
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

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem> onChanged)
        {
            Info = info;
            _onChanged = onChanged;
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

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
            Func<(string raw, string hookName, string hookCode, GameRecord game)> getLastRaw = null)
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
            RefreshGamesList();
            SwitchPage("games");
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
            PreviewKeyDown += Workbench_PreviewKeyDown;
            _ready = true;
            UpdateStatusBar();
        }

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
                    case Key.D5: e.Handled = true; SwitchPage("settings"); break;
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

        public void RefreshSettingsUI()
        {
            bool prev = _ready;
            _ready = false;
            LoadSettingsIntoUI();
            _ready = prev;
        }

        private void LoadSettingsIntoUI()
        {
            var c = SharedWebViewEnv.Config;
            if (FontFamilyBox.Items.Count == 0)
            {
                var fontNames = Fonts.SystemFontFamilies
                    .Select(f => f.FamilyNames.Values.FirstOrDefault() ?? f.Source)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                foreach (var fn in fontNames) FontFamilyBox.Items.Add(fn);
            }
            FontFamilyBox.Text = string.IsNullOrWhiteSpace(c.FontFamily) ? "Yu Gothic UI" : c.FontFamily;
            foreach (ComboBoxItem item in FontWeightBox.Items)
            {
                if (item.Tag?.ToString() == c.FontWeight.ToString())
                {
                    FontWeightBox.SelectedItem = item;
                    break;
                }
            }
            if (FontWeightBox.SelectedItem == null && FontWeightBox.Items.Count > 3)
                FontWeightBox.SelectedIndex = 3;

            FontSizeSlider.Value = Math.Clamp(c.FontSize, 16, 52);
            LineHeightSlider.Value = Math.Clamp(c.LineHeight, 1.0, 2.0);
            StrokeSlider.Value = Math.Clamp(c.StrokeWidth, 0, 4);
            OpacitySlider.Value = Math.Clamp(Math.Round(c.BgOpacity * 100), 0, 100);
            MaxWidthSlider.Value = Math.Clamp(c.MaxWidth, 360, 1600);
            FlushDelaySlider.Value = Math.Clamp(c.FlushDelay, 50, 1000);
            TypewriterSpeedSlider.Value = Math.Clamp(c.TypewriterSpeedMs, 0, 80);

            TextColorBox.Text = string.IsNullOrWhiteSpace(c.TextColor) ? "#FFFFFF" : c.TextColor;
            StrokeColorBox.Text = string.IsNullOrWhiteSpace(c.StrokeColor) ? "#000000" : c.StrokeColor;
            SpeakerBgColorBox.Text = string.IsNullOrWhiteSpace(c.SpeakerBgColor) ? "#3574F0" : c.SpeakerBgColor;

            TextShadowBox.IsChecked = c.TextShadow;
            TopmostBox.IsChecked = c.Topmost;
            AutoHideBarBox.IsChecked = c.AutoHideToolbar;
            AutoMinBox.IsChecked = c.AutoMinimizeOnLookup;
            AutoExtractSpeakerBox.IsChecked = c.AutoExtractSpeaker;
            GlobalHotkeyBox.IsChecked = c.EnableGlobalHotkeys;
            ShowOnStartBox.IsChecked = c.ShowWorkbenchOnStart;
            TypewriterBox.IsChecked = c.TypewriterEnabled;
            TypewriterFadeBox.IsChecked = c.TypewriterFade;
            TypewriterIncBox.IsChecked = c.TypewriterIncremental;
            AutoAttachBox.IsChecked = c.AutoAttachLaunchedGame;

            LeProcBox.Text = string.IsNullOrWhiteSpace(c.LeProcPath) ? GameLauncher.DetectLeProcPath() : c.LeProcPath;
            DefaultLeProfileBox.Text = c.DefaultLeProfile ?? "";
            DefaultLaunchTplBox.Text = c.DefaultLaunchTemplate ?? "";
            MagpiePathBox.Text = string.IsNullOrWhiteSpace(c.MagpiePath) ? Win32.DetectMagpiePath() : c.MagpiePath;
            MagpieHotkeyBox.Text = string.IsNullOrWhiteSpace(c.MagpieHotkey) ? "Win+Shift+A" : c.MagpieHotkey;
            MagpieKeepAboveBox.IsChecked = c.MagpieKeepOverlayAbove;
            AutoScaleMagpieBox.IsChecked = c.AutoScaleWithMagpie;
            MagpieRestoreBackBox.IsChecked = c.MagpieRestoreOnBack;

            CustomUrlBox.Text = c.CustomSearchUrl ?? "";
            ScriptEditorCmdBox.Text = c.ScriptEditorCmd ?? "";
            RefreshLeProfilePresets();

            foreach (ComboBoxItem item in CodepageBox.Items)
            {
                if (item.Tag?.ToString() == c.Codepage.ToString())
                {
                    CodepageBox.SelectedItem = item;
                    break;
                }
            }

            LoadHotkeysIntoUI();
            UpdateSettingLabels();
        }

        private void RefreshLeProfilePresets()
        {
            var profiles = GameLauncher.DetectLeProfiles(LeProcBox?.Text);
            DefaultLePresetBox.ItemsSource = profiles;
            DetailLePresetBox.ItemsSource = profiles;
        }

        private void LoadHotkeysIntoUI()
        {
            TextBox[] boxes =
            {
                HkToggleOverlay, HkOpenPalette, HkToggleDict, HkLookupClip,
                HkPrevLine, HkNextLine, HkSkipAnim, HkCopyLine,
                HkPassthrough, HkPauseHook, HkOpenWb, HkScreenshot,
                HkLatestLine, HkLookupCurrent, HkCopyFull, HkReprocess,
                HkEditScript, HkOpenGames, HkOpenHistory, HkToggleTopmost,
                HkFontUp, HkFontDown, HkToggleTypewriter, HkClearOverlay, HkToggleMagpie
            };
            foreach (var b in boxes)
            {
                if (b.Tag is string act)
                    b.Text = SharedWebViewEnv.GetHotkey(act);
            }
            ScreenshotSendBox.Text = SharedWebViewEnv.Config.ScreenshotSendKey ?? "Alt+Shift+S";
        }

        private void UpdateSettingLabels()
        {
            FontSizeVal.Text = $"{(int)FontSizeSlider.Value}px";
            LineHeightVal.Text = $"{LineHeightSlider.Value:0.00}";
            StrokeVal.Text = $"{StrokeSlider.Value:0.0}px";
            OpacityVal.Text = $"{(int)OpacitySlider.Value}%";
            MaxWidthVal.Text = $"{(int)MaxWidthSlider.Value}px";
            FlushDelayVal.Text = $"{(int)FlushDelaySlider.Value}ms";
            TypewriterSpeedVal.Text = $"{(int)TypewriterSpeedSlider.Value}ms";
        }

        public void SwitchPage(string page)
        {
            PageGames.Visibility = page == "games" ? Visibility.Visible : Visibility.Collapsed;
            PageHook.Visibility = page == "hook" ? Visibility.Visible : Visibility.Collapsed;
            PageHistory.Visibility = page == "history" ? Visibility.Visible : Visibility.Collapsed;
            PageScripts.Visibility = page == "scripts" ? Visibility.Visible : Visibility.Collapsed;
            PageSettings.Visibility = page == "settings" ? Visibility.Visible : Visibility.Collapsed;
            var sel = (Brush)FindResource("JbBgSelected");
            NavGames.Background = page == "games" ? sel : Brushes.Transparent;
            NavHook.Background = page == "hook" ? sel : Brushes.Transparent;
            NavHistory.Background = page == "history" ? sel : Brushes.Transparent;
            NavScripts.Background = page == "scripts" ? sel : Brushes.Transparent;
            NavSettings.Background = page == "settings" ? sel : Brushes.Transparent;
            if (page == "games") RefreshGamesList();
            if (page == "history") RefreshHistoryGameCombo();
            if (page == "scripts") RefreshScriptGamesCombo();
            Show();
            Activate();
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
                string gName = _attachedGameRecord?.Title ?? _currentGame.ExeName;
                GameStatusText.Text = $"{gName} [{_currentGame.Arch}]";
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

        private void RefreshGamesList(long selectId = 0)
        {
            long targetId = selectId > 0 ? selectId : (_selectedGame?.Id ?? 0);
            _games = GameDb.ListGames();
            ApplyGamesFilter(targetId);
            RefreshHistoryGameCombo();
            RefreshScriptGamesCombo();
        }

        private void ApplyGamesFilter(long targetId = 0)
        {
            string q = (GamesSearchBox?.Text ?? "").Trim();
            var list = string.IsNullOrEmpty(q)
                ? _games
                : _games.Where(g =>
                    g.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    g.AltTitle.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    g.ExeName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    g.Developer.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            GamesList.ItemsSource = list;
            if (list.Count > 0)
            {
                var found = targetId > 0 ? list.FirstOrDefault(g => g.Id == targetId) : list[0];
                GamesList.SelectedItem = found ?? list[0];
            }
            else
            {
                ShowGameDetail(null);
            }
        }

        private void ShowGameDetail(GameRecord g)
        {
            _selectedGame = g;
            GameDetailPanel.IsEnabled = g != null;
            if (g == null)
            {
                DetailCoverImg.Source = null;
                DetailHeaderTitle.Text = "请选择或添加一个游戏";
                DetailHeaderMeta.Text = "";
                DetailVndbLinkBtn.Visibility = Visibility.Collapsed;
                DetailDescText.Text = "";
                DetailTitleBox.Text = "";
                DetailAltTitleBox.Text = "";
                DetailExeBox.Text = "";
                DetailVndbBox.Text = "";
                DetailDevBox.Text = "";
                DetailRelBox.Text = "";
                DetailArgsBox.Text = "";
                DetailUseLeBox.IsChecked = true;
                DetailLeProfileBox.Text = "";
                DetailCustomCmdBox.Text = "";
                DetailScriptBox.Text = "";
                return;
            }
            DetailCoverImg.Source = g.CoverImage;
            DetailHeaderTitle.Text = g.Title;
            DetailHeaderMeta.Text = string.Join(" · ", new[] { g.VndbId, g.Developer, g.Released, $"{g.LineCount} 句" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            string vndbUrl = VndbClient.BuildVndbUrl(g.VndbId, g.Title);
            DetailVndbLinkText.Text = !string.IsNullOrWhiteSpace(g.VndbId)
                ? $"🔗 {vndbUrl}"
                : $"🔍 在 VNDB 中搜索「{g.Title}」";
            DetailVndbLinkBtn.Visibility = Visibility.Visible;
            DetailDescText.Text = g.Description ?? "";
            DetailTitleBox.Text = g.Title;
            DetailAltTitleBox.Text = g.AltTitle;
            DetailExeBox.Text = g.ExePath;
            DetailVndbBox.Text = g.VndbId;
            DetailDevBox.Text = g.Developer;
            DetailRelBox.Text = g.Released;
            DetailArgsBox.Text = g.LaunchArgs;
            DetailUseLeBox.IsChecked = g.UseLe;
            DetailLeProfileBox.Text = g.LeProfile;
            DetailCustomCmdBox.Text = g.CustomLaunchCmd;
            DetailScriptBox.Text = TextScriptEngine.GetGameScriptPath(g, false);
        }

        private GameRecord EnsureGameRecordForExe(string exePath, string exeName, string fallbackTitle, string launchArgs = "")
        {
            var existing = GameDb.FindGameByExe(exePath, exeName);
            if (existing != null)
            {
                if (string.IsNullOrEmpty(existing.ExePath) && !string.IsNullOrEmpty(exePath))
                {
                    existing.ExePath = exePath;
                    GameDb.UpsertGame(existing);
                }
                TextScriptEngine.EnsureGameScript(existing);
                return existing;
            }
            var created = new GameRecord
            {
                Title = string.IsNullOrWhiteSpace(fallbackTitle) ? Path.GetFileNameWithoutExtension(exeName) : fallbackTitle,
                ExePath = exePath ?? "",
                ExeName = exeName ?? "",
                LaunchArgs = launchArgs ?? "",
                UseLe = true
            };
            GameDb.UpsertGame(created);
            TextScriptEngine.EnsureGameScript(created);
            RefreshGamesList(created.Id);
            return created;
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
            if (_currentGame != null)
            {
                string exeKey = _currentGame.ExeName.ToLowerInvariant();
                string sig = MakeSig(info);
                if (SharedWebViewEnv.Config.SavedNameHooksByExe.TryGetValue(exeKey, out var savedNames) &&
                    savedNames.Contains(sig))
                {
                    item.IsNameThread = true;
                }
                else if (SharedWebViewEnv.Config.SavedHooksByExe.TryGetValue(exeKey, out var saved) &&
                    saved.Contains(sig))
                {
                    item.Selected = true;
                }
            }
            UpdateStatusBar();
            return item;
        }

        private void RemoveThread(HookThreadEventArgs info)
        {
            if (_threadMap.Remove(info.Key, out var item)) _threads.Remove(item);
            UpdateStatusBar();
        }

        private void OnThreadToggled(HookThreadItem item)
        {
            _hook.SyncThread(item.Info, item.Selected || item.IsNameThread);
            if (_currentGame != null)
            {
                string k = _currentGame.ExeName.ToLowerInvariant();
                SharedWebViewEnv.Config.SavedHooksByExe[k] = _threads.Where(t => t.Selected && !t.IsNameThread).Select(t => MakeSig(t.Info)).Distinct().ToList();
                SharedWebViewEnv.Config.SavedNameHooksByExe[k] = _threads.Where(t => t.IsNameThread).Select(t => MakeSig(t.Info)).Distinct().ToList();
                SharedWebViewEnv.SaveConfig();
            }
            UpdateStatusBar();
        }

        private void HandleOutput(HookThreadEventArgs info, string text)
        {
            var item = AddOrGetThread(info);
            item.LatestText = text.Replace("\r", "").Replace("\n", " ");

            if (item.IsNameThread)
            {
                string name = TextScriptEngine.CleanSpeakerName(text);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    _pendingThreadSpeaker = name;
                    _pendingSpeakerAt = DateTime.UtcNow;
                }
                return;
            }

            if (item.Selected)
            {
                string hint = "";
                if (!string.IsNullOrEmpty(_pendingThreadSpeaker) && (DateTime.UtcNow - _pendingSpeakerAt).TotalSeconds < 20)
                    hint = _pendingThreadSpeaker;

                var res = _onHookText?.Invoke(text, info.HookName, info.HookCode, _attachedGameRecord, _currentGame?.Hwnd ?? 0, hint);
                TbLiveRaw.Text = item.LatestText;
                if (res.HasValue)
                {
                    _pendingThreadSpeaker = "";
                    string sp = string.IsNullOrEmpty(res.Value.speaker) ? "" : $"[{res.Value.speaker}] ";
                    TbLiveFinal.Text = $"{sp}{res.Value.text.Replace("\r", "").Replace("\n", " ")}";
                }
            }
        }

        private void AttachProcess(WindowProcessInfo proc, GameRecord explicitGame = null)
        {
            if (proc == null) return;
            _currentGame = proc;
            _attachedGameRecord = explicitGame ?? EnsureGameRecordForExe(proc.ExePath, proc.ExeName, proc.Title);
            GameDb.UpdateLastPlayed(_attachedGameRecord.Id);
            _onGameBound?.Invoke(proc.Hwnd, _attachedGameRecord);
            _threads.Clear();
            _threadMap.Clear();
            AppLog.Write($"正在附加 {proc.Display} ...");
            _hook.Attach(proc.Pid, proc.Is64Bit);
            UpdateStatusBar();
        }

        private void AttachSelected()
        {
            if (ProcList.SelectedItem is WindowProcessInfo proc)
                AttachProcess(proc);
        }

        private long? SelectedHistoryGameId()
        {
            if (HistGameFilterBox.SelectedItem is GameRecord g && g.Id > 0) return g.Id;
            return null;
        }

        private void RefreshHistoryGameCombo()
        {
            long prevId = (HistGameFilterBox.SelectedItem as GameRecord)?.Id ?? 0;
            var opts = new List<GameRecord> { new GameRecord { Id = 0, Title = "全部游戏" } };
            opts.AddRange(_games);
            HistGameFilterBox.ItemsSource = opts;
            HistGameFilterBox.SelectedItem = opts.FirstOrDefault(x => x.Id == prevId) ?? opts[0];
        }

        private void RefreshHistoryFilter()
        {
            long? gid = SelectedHistoryGameId();
            string q = (HistFilterBox.Text ?? "").Trim();
            if (!gid.HasValue && string.IsNullOrEmpty(q))
                HistoryList.ItemsSource = _history.Items;
            else
                HistoryList.ItemsSource = _history.Filter(gid, q);
        }

        private static void OpenScriptInEditor(string path)
        {
            string tpl = (SharedWebViewEnv.Config.ScriptEditorCmd ?? "").Trim();
            if (!string.IsNullOrEmpty(tpl))
            {
                try
                {
                    if (tpl.Contains("{file}", StringComparison.OrdinalIgnoreCase))
                    {
                        string cmd = tpl.Replace("{file}", path);
                        int sp = cmd.StartsWith("\"") ? cmd.IndexOf('"', 1) + 1 : cmd.IndexOf(' ');
                        string exe = sp > 0 ? cmd.Substring(0, sp).Trim('"') : cmd;
                        string args = sp > 0 ? cmd.Substring(sp).Trim() : $"\"{path}\"";
                        Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true });
                        return;
                    }
                    Process.Start(new ProcessStartInfo(tpl, $"\"{path}\"") { UseShellExecute = true });
                    return;
                }
                catch (Exception ex) { AppLog.Write($"[外部编辑器启动失败] {ex.Message}"); }
            }
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = true });
        }

        // Game Manager handlers
        private void GamesSearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (_ready) ApplyGamesFilter(_selectedGame?.Id ?? 0); }
        private void GamesList_DragOver(object sender, DragEventArgs e) => e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        private void GamesList_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
            long lastId = 0;
            foreach (string f in files)
            {
                string exe = f;
                string args = "";
                if (f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                    (exe, args) = GameLauncher.ResolveShortcut(f);
                if (!string.IsNullOrWhiteSpace(exe) && exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(exe))
                {
                    var g = EnsureGameRecordForExe(exe, Path.GetFileName(exe), Path.GetFileNameWithoutExtension(exe), args);
                    lastId = g.Id;
                    AppLog.Write($"已拖入游戏: {g.Title}");
                }
            }
            if (lastId > 0) RefreshGamesList(lastId);
        }

        private void GamesList_SelectionChanged(object sender, SelectionChangedEventArgs e) => ShowGameDetail(GamesList.SelectedItem as GameRecord);
        private void GamesList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => GameLaunch_Click(sender, e);

        private void GameAddExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择游戏 EXE", Filter = "可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) != true) return;
            var g = EnsureGameRecordForExe(dlg.FileName, Path.GetFileName(dlg.FileName), Path.GetFileNameWithoutExtension(dlg.FileName));
            RefreshGamesList(g.Id);
        }

        private void GameImportProc_Click(object sender, RoutedEventArgs e)
        {
            RefreshProcesses();
            var proc = ProcList.SelectedItem as WindowProcessInfo ?? _currentGame;
            if (proc == null)
            {
                SwitchPage("hook");
                AppLog.Write("请在左侧进程列表中选中游戏进程后再导入或直接附加（附加时会自动入库）");
                return;
            }
            var g = EnsureGameRecordForExe(proc.ExePath, proc.ExeName, proc.Title);
            RefreshGamesList(g.Id);
        }

        private void GameDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            if (MessageBox.Show($"确定从游戏库删除「{_selectedGame.Title}」吗？（已保存的台词数据不会删除）",
                "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            GameDb.DeleteGame(_selectedGame.Id);
            RefreshGamesList();
        }

        private void GameSave_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            _selectedGame.Title = (DetailTitleBox.Text ?? "").Trim();
            _selectedGame.AltTitle = (DetailAltTitleBox.Text ?? "").Trim();
            _selectedGame.ExePath = (DetailExeBox.Text ?? "").Trim();
            _selectedGame.ExeName = string.IsNullOrEmpty(_selectedGame.ExePath) ? _selectedGame.ExeName : Path.GetFileName(_selectedGame.ExePath);
            string rawVndb = (DetailVndbBox.Text ?? "").Trim();
            string normId = VndbClient.NormalizeVndbId(rawVndb);
            _selectedGame.VndbId = !string.IsNullOrEmpty(normId) ? normId : rawVndb;
            _selectedGame.Developer = (DetailDevBox.Text ?? "").Trim();
            _selectedGame.Released = (DetailRelBox.Text ?? "").Trim();
            _selectedGame.LaunchArgs = (DetailArgsBox.Text ?? "").Trim();
            _selectedGame.UseLe = DetailUseLeBox.IsChecked == true;
            _selectedGame.LeProfile = (DetailLeProfileBox.Text ?? "").Trim();
            _selectedGame.CustomLaunchCmd = (DetailCustomCmdBox.Text ?? "").Trim();
            GameDb.UpsertGame(_selectedGame);
            RefreshGamesList(_selectedGame.Id);
            AppLog.Write($"已保存游戏配置: {_selectedGame.Title}");
        }

        private void GamePickCover_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            var dlg = new OpenFileDialog { Title = "选择游戏封面图", Filter = "图片文件 (*.png;*.jpg;*.jpeg;*.webp;*.bmp)|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                GameDb.Init();
                string ext = Path.GetExtension(dlg.FileName);
                string rel = Path.Combine("data", "covers", $"game_{_selectedGame.Id}{ext}");
                string dst = Path.Combine(AppContext.BaseDirectory, rel);
                File.Copy(dlg.FileName, dst, true);
                _selectedGame.CoverPath = rel;
                GameDb.UpsertGame(_selectedGame);
                RefreshGamesList(_selectedGame.Id);
                AppLog.Write($"已更新封面: {_selectedGame.Title}");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "设置封面失败", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void GameOpenVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = !string.IsNullOrWhiteSpace(DetailVndbBox.Text) ? DetailVndbBox.Text : _selectedGame.VndbId;
            string url = VndbClient.BuildVndbUrl(input, _selectedGame.Title);
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private void GameOpenVndbInternal_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = !string.IsNullOrWhiteSpace(DetailVndbBox.Text) ? DetailVndbBox.Text : _selectedGame.VndbId;
            string url = VndbClient.BuildVndbUrl(input, _selectedGame.Title);
            _onLookup?.Invoke(url);
        }

        private async void GameFetchVndbDirect_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = (DetailVndbBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(VndbClient.NormalizeVndbId(input)))
            {
                GameVndb_Click(sender, e);
                return;
            }
            try
            {
                AppLog.Write($"正在按 VNDB 链接拉取元数据: {input}");
                var entry = await VndbClient.FetchDirectAsync(input);
                if (entry == null)
                {
                    MessageBox.Show("未从 VNDB 查到该条目，请检查链接或 ID。", "VNDB", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                await ApplyVndbEntryToSelectedGameAsync(entry);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[VNDB 刮削失败] {ex.Message}");
                MessageBox.Show(ex.Message, "VNDB 刮削失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DetailVndbBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                GameFetchVndbDirect_Click(sender, e);
            }
        }

        private async Task ApplyVndbEntryToSelectedGameAsync(VndbEntry entry)
        {
            if (_selectedGame == null || entry == null) return;
            _selectedGame.VndbId = entry.Id;
            _selectedGame.Title = !string.IsNullOrWhiteSpace(entry.AltTitle) ? entry.AltTitle : entry.Title;
            _selectedGame.AltTitle = !string.IsNullOrWhiteSpace(entry.AltTitle) ? entry.Title : "";
            _selectedGame.Developer = entry.Developer;
            _selectedGame.Released = entry.Released;
            _selectedGame.Description = entry.Description;

            if (!string.IsNullOrWhiteSpace(entry.ImageUrl))
            {
                try
                {
                    _selectedGame.CoverPath = await VndbClient.DownloadCoverAsync(entry.ImageUrl, entry.Id);
                }
                catch (Exception ex) { AppLog.Write($"[VNDB 封面下载失败] {ex.Message}"); }
            }
            GameDb.UpsertGame(_selectedGame);
            RefreshGamesList(_selectedGame.Id);
            AppLog.Write($"已从 VNDB 刮削: {_selectedGame.Title} ({entry.Id})");
        }

        private void DetailLePresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DetailLePresetBox.SelectedItem is LeProfileEntry le)
                DetailLeProfileBox.Text = le.Guid;
        }

        private void DefaultLePresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DefaultLePresetBox.SelectedItem is LeProfileEntry le)
                DefaultLeProfileBox.Text = le.Guid;
        }

        private void GameBrowseExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true) DetailExeBox.Text = dlg.FileName;
        }

        private async void GameVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string initQ = !string.IsNullOrWhiteSpace(_selectedGame.VndbId) ? _selectedGame.VndbId : _selectedGame.Title;
            var dlg = new VndbSearchWindow(initQ) { Owner = this };
            if (dlg.ShowDialog() != true || dlg.SelectedEntry == null) return;
            await ApplyVndbEntryToSelectedGameAsync(dlg.SelectedEntry);
        }

        private void GameLaunch_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            GameSave_Click(sender, e);
            try
            {
                var target = _selectedGame;
                GameLauncher.LaunchAndWatch(
                    target,
                    msg => Dispatcher.BeginInvoke(() => AppLog.Write(msg)),
                    (pid, hwnd, is64) => Dispatcher.BeginInvoke(() =>
                    {
                        var pInfo = new WindowProcessInfo
                        {
                            Pid = pid,
                            Hwnd = hwnd,
                            Is64Bit = is64,
                            ExeName = target.ExeName,
                            ExePath = target.ExePath,
                            Title = target.Title
                        };
                        AttachProcess(pInfo, target);
                        if (SharedWebViewEnv.Config.AutoScaleWithMagpie)
                        {
                            _ = Task.Delay(700).ContinueWith(_ =>
                                Win32.TriggerMagpieAsync(hwnd, m => Dispatcher.BeginInvoke(() => AppLog.Write(m))));
                        }
                    }));
            }
            catch (Exception ex)
            {
                AppLog.Write($"[启动失败] {ex.Message}");
                MessageBox.Show(ex.Message, "启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GameEditScript_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            OpenScriptsPageWithRaw(_selectedGame, _getLastRaw?.Invoke().raw ?? "", _getLastRaw?.Invoke().hookCode ?? "", _getLastRaw?.Invoke().hookName ?? "");
        }

        private void HookEditScript_Click(object sender, RoutedEventArgs e)
        {
            var last = _getLastRaw?.Invoke();
            OpenScriptsPageWithRaw(_attachedGameRecord ?? _selectedGame, last?.raw ?? "", last?.hookCode ?? "", last?.hookName ?? "");
        }

        private void HookTestScript_Click(object sender, RoutedEventArgs e)
        {
            var last = _getLastRaw?.Invoke();
            OpenScriptsPageWithRaw(_attachedGameRecord ?? _selectedGame, last?.raw ?? TbLiveRaw.Text, last?.hookCode ?? "", last?.hookName ?? "");
        }

        public void OpenScriptsPageWithRaw(GameRecord game, string raw, string hookCode, string hookName)
        {
            SwitchPage("scripts");
            if (game != null && game.Id > 0)
            {
                for (int i = 0; i < ScriptGameBox.Items.Count; i++)
                {
                    if (ScriptGameBox.Items[i] is GameRecord g && g.Id == game.Id)
                    {
                        ScriptGameBox.SelectedIndex = i;
                        break;
                    }
                }
            }
            if (!string.IsNullOrEmpty(raw)) TestRawBox.Text = raw;
            if (!string.IsNullOrEmpty(hookCode)) TestHookCodeBox.Text = hookCode;
            if (!string.IsNullOrEmpty(hookName)) TestHookNameBox.Text = hookName;
            ScriptTestRun_Click(this, null);
        }

        private void RefreshScriptGamesCombo()
        {
            if (ScriptGameBox == null) return;
            long prevId = (ScriptGameBox.SelectedItem as GameRecord)?.Id ?? (_attachedGameRecord?.Id ?? (_selectedGame?.Id ?? 0));
            var opts = new List<GameRecord> { new GameRecord { Id = 0, Title = "默认脚本 (default.js)" } };
            opts.AddRange(_games);
            ScriptGameBox.ItemsSource = opts;
            ScriptGameBox.SelectedItem = opts.FirstOrDefault(x => x.Id == prevId) ?? opts[0];
            LoadSelectedScriptIntoEditor();
        }

        private GameRecord SelectedScriptGame() =>
            ScriptGameBox.SelectedItem is GameRecord g && g.Id > 0 ? g : null;

        private void LoadSelectedScriptIntoEditor()
        {
            var g = SelectedScriptGame();
            string path = TextScriptEngine.GetGameScriptPath(g, g != null);
            ScriptPathLabel.Text = path;
            try { ScriptCodeBox.Text = File.Exists(path) ? File.ReadAllText(path, new System.Text.UTF8Encoding(false)) : TextScriptEngine.DefaultScriptContent; }
            catch { ScriptCodeBox.Text = TextScriptEngine.DefaultScriptContent; }
        }

        private void ScriptGameBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_ready) LoadSelectedScriptIntoEditor();
        }

        private void ScriptSave_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            string path = TextScriptEngine.GetGameScriptPath(g, g != null);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, ScriptCodeBox.Text ?? "", new System.Text.UTF8Encoding(false));
                TextScriptEngine.InvalidateCache(path);
                AppLog.Write($"已保存并热重载脚本: {Path.GetFileName(path)}");
                ScriptTestRun_Click(this, null);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "保存脚本失败", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void ScriptOpenExternal_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            OpenScriptInEditor(TextScriptEngine.GetGameScriptPath(g, g != null));
        }

        private void ScriptReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("确定将该脚本重置为默认模板吗？", "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            ScriptCodeBox.Text = TextScriptEngine.DefaultScriptContent;
            ScriptSave_Click(sender, e);
        }

        private void ScriptLoadLastRaw_Click(object sender, RoutedEventArgs e)
        {
            var last = _getLastRaw?.Invoke();
            if (last.HasValue && !string.IsNullOrEmpty(last.Value.raw))
            {
                TestRawBox.Text = last.Value.raw;
                TestHookNameBox.Text = last.Value.hookName ?? "";
                TestHookCodeBox.Text = last.Value.hookCode ?? "";
                ScriptTestRun_Click(sender, e);
            }
        }

        private void ScriptTestRun_Click(object sender, RoutedEventArgs e)
        {
            var res = TextScriptEngine.TestScript(
                ScriptCodeBox.Text ?? "",
                TestRawBox.Text ?? "",
                TestHookNameBox.Text ?? "",
                TestHookCodeBox.Text ?? "",
                SelectedScriptGame() ?? _attachedGameRecord,
                out string err);
            if (!string.IsNullOrEmpty(err))
            {
                TestStatusBadge.Text = $"脚本错误: {err}";
                TestStatusBadge.Foreground = (Brush)FindResource("JbDanger");
                TestSpeakerOut.Text = "";
                TestTextOut.Text = "";
                return;
            }
            if (res.drop || string.IsNullOrWhiteSpace(res.text))
            {
                TestStatusBadge.Text = "结果: 已丢弃 (drop = true 或空文本，不会入库)";
                TestStatusBadge.Foreground = (Brush)FindResource("JbWarning");
                TestSpeakerOut.Text = res.speaker ?? "";
                TestTextOut.Text = "";
            }
            else
            {
                TestStatusBadge.Text = "结果: 通过，将以以下最终文本入库并显示";
                TestStatusBadge.Foreground = (Brush)FindResource("JbSuccess");
                TestSpeakerOut.Text = (res.speaker ?? "").Trim();
                TestTextOut.Text = (res.text ?? "").Trim();
            }
        }

        private void ScriptPushOverlay_Click(object sender, RoutedEventArgs e)
        {
            ScriptSave_Click(sender, e);
            if (!string.IsNullOrWhiteSpace(TestTextOut.Text))
                _onPushHistoryLine?.Invoke(TestSpeakerOut.Text, TestTextOut.Text);
        }

        private void ScriptRewashDb_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            if (g == null) { MessageBox.Show("请先在左上角下拉框选择一个具体游戏。", "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (MessageBox.Show($"确定使用当前脚本重新清洗「{g.Title}」在 SQLite 数据库中的全部历史台词吗？\n(判定 drop=true 的噪声行将被删除，其余行的说话人与最终文本将被更新)",
                "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            ScriptSave_Click(sender, e);
            var (updated, dropped, err) = TextScriptEngine.ReprocessGameLines(g, ScriptCodeBox.Text ?? "");
            if (!string.IsNullOrEmpty(err))
            {
                MessageBox.Show(err, "重洗失败", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            _history.LoadFromDb();
            RefreshGamesList(g.Id);
            AppLog.Write($"已重洗「{g.Title}」台词库: 更新 {updated} 句, 过滤删除 {dropped} 句");
        }

        private void GameViewLines_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            SwitchPage("history");
            for (int i = 0; i < HistGameFilterBox.Items.Count; i++)
            {
                if (HistGameFilterBox.Items[i] is GameRecord g && g.Id == _selectedGame.Id)
                {
                    HistGameFilterBox.SelectedIndex = i;
                    break;
                }
            }
        }

        private void GameOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null || string.IsNullOrWhiteSpace(_selectedGame.ExePath)) return;
            string dir = Path.GetDirectoryName(_selectedGame.ExePath);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
        }

        // Standard nav / hook / history / settings handlers
        private void Nav_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag is string tag) SwitchPage(tag); }
        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void HideToTray_Click(object sender, RoutedEventArgs e) { SaveMetrics(); Hide(); }
        private void Palette_Click(object sender, RoutedEventArgs e) => _onOpenPalette?.Invoke();
        private void MagpieScale_Click(object sender, RoutedEventArgs e) =>
            _ = Win32.TriggerMagpieAsync(_currentGame?.Hwnd ?? 0, m => Dispatcher.BeginInvoke(() => AppLog.Write(m)));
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
            _attachedGameRecord = null;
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

        private void HistGameFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (_ready) RefreshHistoryFilter(); }
        private void HistFilterBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshHistoryFilter();
        private void HistCopy_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) { try { Clipboard.SetText(h.CopyText); } catch { } } }
        private void HistLookup_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onLookup?.Invoke(h.Text); }
        private void HistPush_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onPushHistoryLine?.Invoke(h.Speaker, h.Text); }
        private void HistList_DoubleClick(object sender, MouseButtonEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onPushHistoryLine?.Invoke(h.Speaker, h.Text); }

        private void HistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (HistoryList.SelectedItem is HistoryEntry h)
            {
                HistDetailRaw.Text = string.IsNullOrEmpty(h.RawText) ? h.Text : h.RawText;
                HistEditSpeakerBox.Text = h.Speaker;
                HistEditTextBox.Text = h.Text;
            }
            else
            {
                HistDetailRaw.Text = "";
                HistEditSpeakerBox.Text = "";
                HistEditTextBox.Text = "";
            }
        }

        private void HistSaveEdit_Click(object sender, RoutedEventArgs e)
        {
            if (HistoryList.SelectedItem is not HistoryEntry h) return;
            string sp = (HistEditSpeakerBox.Text ?? "").Trim();
            string tx = (HistEditTextBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(tx)) return;
            _history.UpdateLineInMemory(h.Id, sp, tx);
            AppLog.Write($"已更新数据库台词 #{h.Id}");
        }

        private void HistSendToScript_Click(object sender, RoutedEventArgs e)
        {
            if (HistoryList.SelectedItem is not HistoryEntry h) return;
            var g = _games.FirstOrDefault(x => x.Id == h.GameId);
            OpenScriptsPageWithRaw(g, string.IsNullOrEmpty(h.RawText) ? h.Text : h.RawText, h.HookCode, "");
        }



        private void HistClear_Click(object sender, RoutedEventArgs e) => _history.Clear(SelectedHistoryGameId());
        private void HistExport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Text File|*.txt", FileName = $"lunashell_history_{DateTime.Now:yyyyMMdd_HHmm}.txt" };
            if (dlg.ShowDialog(this) == true)
            {
                _history.ExportTxt(dlg.FileName, SelectedHistoryGameId());
                AppLog.Write($"已导出台词到: {dlg.FileName}");
            }
        }

        private void SetChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.FontSize = (int)FontSizeSlider.Value;
            c.LineHeight = Math.Round(LineHeightSlider.Value, 2);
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

        private void FontFamilyBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || FontFamilyBox.SelectedItem == null) return;
            SharedWebViewEnv.Config.FontFamily = FontFamilyBox.SelectedItem.ToString();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontFamilyBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            SharedWebViewEnv.Config.FontFamily = (FontFamilyBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontFamilyBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || !_ready) return;
            e.Handled = true;
            SharedWebViewEnv.Config.FontFamily = (FontFamilyBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontWeightBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (FontWeightBox.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int w))
            {
                SharedWebViewEnv.Config.FontWeight = w;
                SharedWebViewEnv.SaveConfig();
                _onStyleUpdated?.Invoke();
            }
        }

        private void FontColorBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.TextColor = (TextColorBox.Text ?? "").Trim();
            c.StrokeColor = (StrokeColorBox.Text ?? "").Trim();
            c.SpeakerBgColor = (SpeakerBgColorBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void ApplyFontColorPreset(string text, string stroke, string speakerBg)
        {
            bool prev = _ready;
            _ready = false;
            TextColorBox.Text = text;
            StrokeColorBox.Text = stroke;
            SpeakerBgColorBox.Text = speakerBg;
            _ready = prev;
            var c = SharedWebViewEnv.Config;
            c.TextColor = text;
            c.StrokeColor = stroke;
            c.SpeakerBgColor = speakerBg;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontPresetWhite_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#FFFFFF", "#000000", "#3574F0");
        private void FontPresetWarm_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#F7F3E9", "#1B1B1E", "#6B5CE7");
        private void FontPresetYellow_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#FFF3B0", "#141414", "#D97706");

        private void DetectMagpie_Click(object sender, RoutedEventArgs e)
        {
            string found = Win32.DetectMagpiePath();
            if (!string.IsNullOrEmpty(found))
            {
                MagpiePathBox.Text = found;
                SharedWebViewEnv.Config.MagpiePath = found;
                SharedWebViewEnv.SaveConfig();
                AppLog.Write($"已探测到 Magpie.exe: {found}");
            }
            else
            {
                AppLog.Write("未自动探测到 Magpie.exe，请点浏览手动选择");
            }
        }

        private void BrowseMagpie_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择 Magpie.exe", Filter = "Magpie.exe|Magpie.exe|可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true)
            {
                MagpiePathBox.Text = dlg.FileName;
                SharedWebViewEnv.Config.MagpiePath = dlg.FileName;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private void MagpieHotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                MagpieHotkeyBox.Text = "Win+Shift+A";
                SharedWebViewEnv.Config.MagpieHotkey = "Win+Shift+A";
                SharedWebViewEnv.SaveConfig();
                return;
            }
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            MagpieHotkeyBox.Text = formatted;
            SharedWebViewEnv.Config.MagpieHotkey = formatted;
            SharedWebViewEnv.SaveConfig();
        }

        private void SaveMagpie_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.MagpiePath = (MagpiePathBox.Text ?? "").Trim();
            c.MagpieHotkey = string.IsNullOrWhiteSpace(MagpieHotkeyBox.Text) ? "Win+Shift+A" : MagpieHotkeyBox.Text.Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存 Magpie 缩放配置");
        }

        private void OptChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.TextShadow = TextShadowBox.IsChecked == true;
            c.Topmost = TopmostBox.IsChecked == true;
            c.AutoHideToolbar = AutoHideBarBox.IsChecked == true;
            c.AutoMinimizeOnLookup = AutoMinBox.IsChecked == true;
            c.AutoExtractSpeaker = AutoExtractSpeakerBox.IsChecked == true;
            c.EnableGlobalHotkeys = GlobalHotkeyBox.IsChecked == true;
            c.ShowWorkbenchOnStart = ShowOnStartBox.IsChecked == true;
            c.TypewriterEnabled = TypewriterBox.IsChecked == true;
            c.TypewriterFade = TypewriterFadeBox.IsChecked == true;
            c.TypewriterIncremental = TypewriterIncBox.IsChecked == true;
            c.AutoAttachLaunchedGame = AutoAttachBox.IsChecked == true;
            c.MagpieKeepOverlayAbove = MagpieKeepAboveBox.IsChecked == true;
            c.AutoScaleWithMagpie = AutoScaleMagpieBox.IsChecked == true;
            c.MagpieRestoreOnBack = MagpieRestoreBackBox.IsChecked == true;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
            _onHotkeySettingChanged?.Invoke();
        }

        private void DetectLe_Click(object sender, RoutedEventArgs e)
        {
            string found = GameLauncher.DetectLeProcPath();
            if (!string.IsNullOrEmpty(found))
            {
                LeProcBox.Text = found;
                RefreshLeProfilePresets();
                AppLog.Write($"已探测到 LEProc.exe: {found}");
            }
            else
            {
                AppLog.Write("未自动探测到 LEProc.exe，请点浏览手动选择");
            }
        }

        private void BrowseLe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择 LEProc.exe", Filter = "LEProc.exe|LEProc.exe|可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true)
            {
                LeProcBox.Text = dlg.FileName;
                RefreshLeProfilePresets();
            }
        }

        private void SaveLe_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.LeProcPath = (LeProcBox.Text ?? "").Trim();
            c.DefaultLeProfile = (DefaultLeProfileBox.Text ?? "").Trim();
            c.DefaultLaunchTemplate = (DefaultLaunchTplBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            RefreshLeProfilePresets();
            AppLog.Write("已保存 Locale Emulator / 启动器配置");
        }

        private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox tb || tb.Tag is not string action) return;
            e.Handled = true;
            if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                tb.Text = "";
                SharedWebViewEnv.Config.Hotkeys[action] = "";
                SharedWebViewEnv.SaveConfig();
                _onHotkeySettingChanged?.Invoke();
                return;
            }
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            tb.Text = formatted;
            SharedWebViewEnv.Config.Hotkeys[action] = formatted;
            SharedWebViewEnv.SaveConfig();
            _onHotkeySettingChanged?.Invoke();
        }

        private void SendKeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            ScreenshotSendBox.Text = formatted;
            SharedWebViewEnv.Config.ScreenshotSendKey = formatted;
            SharedWebViewEnv.SaveConfig();
        }

        private void ResetHotkeys_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.Hotkeys = SharedWebViewEnv.DefaultHotkeys();
            SharedWebViewEnv.Config.ScreenshotSendKey = "Alt+Shift+S";
            SharedWebViewEnv.SaveConfig();
            LoadHotkeysIntoUI();
            _onHotkeySettingChanged?.Invoke();
            AppLog.Write("已恢复默认全局快捷键");
        }

        private void SaveCustomUrl_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.CustomSearchUrl = (CustomUrlBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存自定义搜索引擎 URL");
        }

        private void SaveScriptEditor_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.ScriptEditorCmd = (ScriptEditorCmdBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存外部文本脚本编辑器命令");
        }
        private void ResetPos_Click(object sender, RoutedEventArgs e) => _onResetPos?.Invoke();
        private void LoadYomitan_Click(object sender, RoutedEventArgs e) => _onLoadYomitan?.Invoke();
        private void EditAnimScript_Click(object sender, RoutedEventArgs e)
        {
            string p = Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");
            if (!File.Exists(p)) _onReloadAnim?.Invoke();
            OpenScriptInEditor(p);
        }
        private void ReloadAnimScript_Click(object sender, RoutedEventArgs e) => _onReloadAnim?.Invoke();
        private void EditDefaultTextScript_Click(object sender, RoutedEventArgs e)
        {
            TextScriptEngine.EnsureDefaultScript();
            OpenScriptInEditor(TextScriptEngine.DefaultScriptPath);
        }
        private void OpenDir_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("explorer.exe", AppContext.BaseDirectory) { UseShellExecute = true });
        private void OpenLogDir_Click(object sender, RoutedEventArgs e)
        {
            string d = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(d);
            Process.Start(new ProcessStartInfo("explorer.exe", d) { UseShellExecute = true });
        }
    }
}