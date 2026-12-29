using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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
            var res = TextScriptSandbox.TestScript(
                ScriptCodeBox.Text ?? "", TestRawBox.Text ?? "",
                TestHookNameBox.Text ?? "", TestHookCodeBox.Text ?? "",
                SelectedScriptGame() ?? _attachedGameRecord, out string err);
            if (!string.IsNullOrEmpty(err))
            {
                TestStatusBadge.Text = $"脚本错误: {err}";
                TestStatusBadge.Foreground = (Brush)FindResource("JbDanger");
                TestSpeakerOut.Text = ""; TestTextOut.Text = "";
                return;
            }
            if (res.drop || string.IsNullOrWhiteSpace(res.text))
            {
                TestStatusBadge.Text = "结果: 已丢弃 (drop = true 或空文本，不会入库)";
                TestStatusBadge.Foreground = (Brush)FindResource("JbWarning");
                TestSpeakerOut.Text = res.speaker ?? ""; TestTextOut.Text = "";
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
            ScriptTestRun_Click(sender, e);
            if (!string.IsNullOrWhiteSpace(TestTextOut.Text))
                _onPushHistoryLine?.Invoke(TestSpeakerOut.Text, TestTextOut.Text);
        }

        private async void ScriptRewashDb_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            if (g == null) { MessageBox.Show("请先在左上角下拉框选择一个具体游戏。", "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (MessageBox.Show($"确定使用当前脚本重新清洗「{g.Title}」在 SQLite 数据库中的全部历史台词吗？\n(判定 drop=true 的噪声行将被删除，其余行的说话人与最终文本将被更新)",
                "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            ScriptSave_Click(sender, e);
            string code = ScriptCodeBox.Text ?? "";
            ScriptRewashDbBtn.IsEnabled = false;
            try
            {
                var (updated, dropped, err) = await Task.Run(() => TextScriptSandbox.ReprocessGameLines(g, code));
                if (!string.IsNullOrEmpty(err)) { MessageBox.Show(err, "重洗失败", MessageBoxButton.OK, MessageBoxImage.Error); return; }
                _history.LoadFromDb();
                RefreshGamesList(g.Id);
                AppLog.Write($"已重洗「{g.Title}」台词库: 更新 {updated} 句, 过滤删除 {dropped} 句");
            }
            finally
            {
                ScriptRewashDbBtn.IsEnabled = true;
            }
        }
    }
}