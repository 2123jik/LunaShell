using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private void GameOpenVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = !string.IsNullOrWhiteSpace(DetailVndbBox.Text) ? DetailVndbBox.Text : _selectedGame.VndbId;
            WebBrowserWindow.OpenUrl(VndbClient.BuildVndbUrl(input, _selectedGame.Title));
        }

        private void GameOpenVndbInternal_Click(object sender, RoutedEventArgs e) => GameOpenVndb_Click(sender, e);

        private void GameOpenVndbExternal_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = !string.IsNullOrWhiteSpace(DetailVndbBox.Text) ? DetailVndbBox.Text : _selectedGame.VndbId;
            string url = VndbClient.BuildVndbUrl(input, _selectedGame.Title);
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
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
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            GameFetchVndbDirect_Click(sender, e);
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
                try { _selectedGame.CoverPath = await VndbClient.DownloadCoverAsync(entry.ImageUrl, entry.Id); }
                catch (Exception ex) { AppLog.Write($"[VNDB 封面下载失败] {ex.Message}"); }
            }
            GameDb.UpsertGame(_selectedGame);
            RefreshGamesList(_selectedGame.Id);
            AppLog.Write($"已从 VNDB 刮削: {_selectedGame.Title} ({entry.Id})");
        }

        private async void GameVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string initQ = !string.IsNullOrWhiteSpace(_selectedGame.VndbId) ? _selectedGame.VndbId : _selectedGame.Title;
            var dlg = new VndbSearchWindow(initQ) { Owner = this };
            if (dlg.ShowDialog() != true || dlg.SelectedEntry == null) return;
            await ApplyVndbEntryToSelectedGameAsync(dlg.SelectedEntry);
        }
    }
}