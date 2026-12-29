using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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
    }
}