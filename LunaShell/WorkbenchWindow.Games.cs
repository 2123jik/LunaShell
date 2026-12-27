using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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

        private void GamesSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (GamesSearchHint != null)
                GamesSearchHint.Visibility = string.IsNullOrEmpty(GamesSearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            if (_ready) ApplyGamesFilter(_selectedGame?.Id ?? 0);
        }

        private void SetDetailDrawerOpen(bool open)
        {
            GameDetailDrawer.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            DetailDrawerCol.Width = open ? new GridLength(410) : new GridLength(0);
            GameToggleDetailBtn.Content = open ? "⚙ 收起属性" : "⚙ 属性/配置";
        }

        private void GameToggleDetail_Click(object sender, RoutedEventArgs e) =>
            SetDetailDrawerOpen(GameDetailDrawer.Visibility != Visibility.Visible);

        private void CloseDetailDrawer_Click(object sender, RoutedEventArgs e) =>
            SetDetailDrawerOpen(false);
        private void GamesList_DragOver(object sender, DragEventArgs e) => e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;

        private void GamesList_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
            long lastId = 0;
            foreach (string f in files)
            {
                string exe = f, args = "";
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
                            Pid = pid, Hwnd = hwnd, Is64Bit = is64,
                            ExeName = target.ExeName, ExePath = target.ExePath, Title = target.Title
                        };
                        AttachProcess(pInfo, target);
                        if (SharedWebViewEnv.Config.AutoScaleWithMagpie)
                        {
                            _ = Task.Delay(700).ContinueWith(_ =>
                                MagpieInterop.TriggerMagpieAsync(hwnd, m => Dispatcher.BeginInvoke(() => AppLog.Write(m))));
                        }
                    }));
            }
            catch (Exception ex)
            {
                AppLog.Write($"[启动失败] {ex.Message}");
                MessageBox.Show(ex.Message, "启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}