using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private GameRecord _resizingGame;
        private Point _resizeStartPos;
        private double _resizeStartW;
        private double _resizeStartH;
        private double _resizeAspect = 0.72;

        private void ShowGameDetail(GameRecord g)
        {
            _selectedGame = g;
            GameDetailPanel.IsEnabled = g != null;
            if (GameQuickBar != null) GameQuickBar.IsEnabled = g != null;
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
                DetailCardWidthBox.Text = "0";
                DetailCardHeightBox.Text = "0";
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
            DetailCardWidthBox.Text = g.CustomWidth.ToString();
            DetailCardHeightBox.Text = g.CustomHeight.ToString();
            DetailScriptBox.Text = TextScriptEngine.HasGameCustomScript(g)
                ? TextScriptEngine.GetGameScriptPath(g, false)
                : "继承 default.js（点「编辑」创建专属脚本）";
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
            if (int.TryParse(DetailCardWidthBox.Text, out int cw)) _selectedGame.CustomWidth = cw > 0 ? Math.Clamp(cw, 100, 640) : 0;
            if (int.TryParse(DetailCardHeightBox.Text, out int ch)) _selectedGame.CustomHeight = ch > 0 ? Math.Clamp(ch, 110, 560) : 0;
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
                File.Copy(dlg.FileName, Path.Combine(AppContext.BaseDirectory, rel), true);
                _selectedGame.CoverPath = rel;
                GameDb.UpsertGame(_selectedGame);
                RefreshGamesList(_selectedGame.Id);
                AppLog.Write($"已更新封面: {_selectedGame.Title}");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "设置封面失败", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void GameBrowseExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true) DetailExeBox.Text = dlg.FileName;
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

        private void CoverHeightSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            SharedWebViewEnv.Config.GameCardHeight = (int)CoverHeightSlider.Value;
            SharedWebViewEnv.SaveConfig();
            foreach (var g in _games) g.NotifyCardSizeChanged();
        }

        private void CardResizeThumb_DragStarted(object sender, DragStartedEventArgs e)
        {
            if (sender is not Thumb t || t.DataContext is not GameRecord g) return;
            _resizingGame = g;
            GamesList.SelectedItem = g;
            _resizeStartPos = Mouse.GetPosition(this);
            _resizeStartW = g.EffectiveCoverWidth;
            _resizeStartH = g.EffectiveCoverHeight;
            _resizeAspect = _resizeStartH > 0 ? _resizeStartW / _resizeStartH : 0.72;
        }

        private void CardResizeThumb_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var g = _resizingGame;
            if (g == null) return;
            var cur = Mouse.GetPosition(this);
            double dx = cur.X - _resizeStartPos.X;
            double dy = cur.Y - _resizeStartPos.Y;

            int nextW, nextH;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                nextW = (int)Math.Clamp(Math.Round(_resizeStartW + dx), 100, 640);
                nextH = (int)Math.Clamp(Math.Round(_resizeStartH + dy), 110, 560);
            }
            else
            {
                double scale = Math.Abs(dy) >= Math.Abs(dx)
                    ? (_resizeStartH + dy) / Math.Max(1.0, _resizeStartH)
                    : (_resizeStartW + dx) / Math.Max(1.0, _resizeStartW);
                nextH = (int)Math.Clamp(Math.Round(_resizeStartH * scale), 110, 560);
                nextW = (int)Math.Clamp(Math.Round(nextH * _resizeAspect), 100, 640);
            }

            if (g.CustomWidth == nextW && g.CustomHeight == nextH) return;
            g.CustomWidth = nextW;
            g.CustomHeight = nextH;
            g.NotifyCardSizeChanged();
            if (ReferenceEquals(_selectedGame, g))
            {
                DetailCardWidthBox.Text = g.CustomWidth.ToString();
                DetailCardHeightBox.Text = g.CustomHeight.ToString();
            }
        }

        private void CardResizeThumb_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            if (_resizingGame != null)
            {
                GameDb.UpsertGame(_resizingGame);
                _resizingGame = null;
            }
        }

        private void GameResetCardSize_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            _selectedGame.CustomWidth = 0;
            _selectedGame.CustomHeight = 0;
            _selectedGame.NotifyCardSizeChanged();
            DetailCardWidthBox.Text = "0";
            DetailCardHeightBox.Text = "0";
            GameDb.UpsertGame(_selectedGame);
        }
    }
}