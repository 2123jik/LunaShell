using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private long? SelectedHistoryGameId() =>
            (HistGameFilterBox.SelectedItem is GameRecord g && g.Id > 0) ? g.Id : null;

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
            HistoryList.ItemsSource = (!gid.HasValue && string.IsNullOrEmpty(q))
                ? _history.Items
                : _history.Filter(gid, q);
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

        private void HistDelete_Click(object sender, RoutedEventArgs e)
        {
            if (HistoryList.SelectedItem is not HistoryEntry h) return;
            _history.DeleteLineInMemory(h.Id);
            AppLog.Write($"已删除台词 #{h.Id}");
        }

        private void HistClear_Click(object sender, RoutedEventArgs e)
        {
            long? gid = SelectedHistoryGameId();
            string scope = gid.HasValue ? $"「{(HistGameFilterBox.SelectedItem as GameRecord)?.Title}」的" : "全部游戏的";
            if (MessageBox.Show($"确定清空{scope}所有历史台词吗？此操作不可撤销。", "LunaShell",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            _history.Clear(gid);
        }

        private async void HistDedup_Click(object sender, RoutedEventArgs e)
        {
            long? gid = SelectedHistoryGameId();
            string scope = gid.HasValue ? $"「{(HistGameFilterBox.SelectedItem as GameRecord)?.Title}」" : "全部游戏";
            int win = Math.Clamp(SharedWebViewEnv.Config.DbDedupWindow, 20, 2000);
            HistDedupBtn.IsEnabled = false;
            try
            {
                var hits = await System.Threading.Tasks.Task.Run(() =>
                    gid.HasValue
                        ? LineDeduper.ScanGameDuplicates(gid.Value, win)
                        : LineDeduper.ScanAllGamesDuplicates(win));

                if (hits.Count == 0)
                {
                    MessageBox.Show($"{scope} 未检测到重复或历史回放台词。", "LunaShell 去重清洗", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                string samples = string.Join("\n", hits.Take(4).Select(h =>
                {
                    string pv = (h.Line.Text ?? "").Replace("\r", "").Replace("\n", " ");
                    if (pv.Length > 42) pv = pv.Substring(0, 42) + "…";
                    return $"• [{h.Reason}] {pv}";
                }));
                var confirm = MessageBox.Show(
                    $"在 {scope} 中检测到 {hits.Count} 条疑似历史回放/重复台词，是否从数据库删除？\n\n示例：\n{samples}",
                    "LunaShell 去重清洗",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;

                var delIds = hits.Select(h => h.Line.Id).ToList();
                await System.Threading.Tasks.Task.Run(() =>
                    LineDb.ApplyBatchChanges(Array.Empty<(long, string, string)>(), delIds));
                _history.LoadFromDb();
                RefreshGamesList();
                AppLog.Write($"[DB去重] 已清洗 {scope}: 删除 {delIds.Count} 条重复/历史回放台词");
            }
            catch (Exception ex)
            {
                AppLog.Write($"[DB去重失败] {ex.Message}");
                MessageBox.Show(ex.Message, "去重清洗失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                HistDedupBtn.IsEnabled = true;
            }
        }

        private void HistExport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Text File|*.txt", FileName = $"lunashell_history_{DateTime.Now:yyyyMMdd_HHmm}.txt" };
            if (dlg.ShowDialog(this) == true)
            {
                _history.ExportTxt(dlg.FileName, SelectedHistoryGameId());
                AppLog.Write($"已导出台词到: {dlg.FileName}");
            }
        }
    }
}