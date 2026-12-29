using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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

        private void GameEditScript_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            var last = _getLastRaw?.Invoke();
            OpenScriptsPageWithRaw(_selectedGame, last?.raw ?? "", last?.hookCode ?? "", last?.hookName ?? "");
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
                    if (ScriptGameBox.Items[i] is GameRecord g && g.Id == game.Id) { ScriptGameBox.SelectedIndex = i; break; }
                }
            }
            if (!string.IsNullOrEmpty(raw)) TestRawBox.Text = raw;
            if (!string.IsNullOrEmpty(hookCode)) TestHookCodeBox.Text = hookCode;
            if (!string.IsNullOrEmpty(hookName)) TestHookNameBox.Text = hookName;
            ScriptTestRun_Click(this, null);
        }

        private bool _updatingScriptCombo;

        private static string FormatShortScriptPath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return "";
            string baseDir = AppContext.BaseDirectory;
            return fullPath.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)
                ? fullPath.Substring(baseDir.Length).TrimStart('\\', '/')
                : fullPath;
        }

        private void RefreshScriptGamesCombo()
        {
            if (ScriptGameBox == null) return;
            long prevId = (ScriptGameBox.SelectedItem as GameRecord)?.Id ?? (_attachedGameRecord?.Id ?? (_selectedGame?.Id ?? 0));
            var opts = new List<GameRecord> { new GameRecord { Id = 0, Title = "默认脚本 (default.js)" } };
            opts.AddRange(_games);
            _updatingScriptCombo = true;
            try
            {
                ScriptGameBox.ItemsSource = opts;
                ScriptGameBox.SelectedItem = opts.FirstOrDefault(x => x.Id == prevId) ?? opts[0];
            }
            finally
            {
                _updatingScriptCombo = false;
            }
            LoadSelectedScriptIntoEditor();
        }

        private GameRecord SelectedScriptGame() =>
            ScriptGameBox.SelectedItem is GameRecord g && g.Id > 0 ? g : null;

        private void LoadSelectedScriptIntoEditor()
        {
            var g = SelectedScriptGame();
            string path = TextScriptEngine.GetGameScriptPath(g, false);
            bool hasCustom = TextScriptEngine.HasGameCustomScript(g);
            if (g != null && !hasCustom)
            {
                string cand = TextScriptEngine.GetGameScriptCandidatePath(g);
                ScriptPathLabel.Text = $"{FormatShortScriptPath(cand)}（将与 default.js 串联执行，保存后创建）";
                ScriptPathLabel.ToolTip = cand;
                ScriptCodeBox.Text = TextScriptEngine.GameScriptTemplate;
                return;
            }
            ScriptPathLabel.Text = FormatShortScriptPath(path);
            ScriptPathLabel.ToolTip = path;
            try { ScriptCodeBox.Text = File.Exists(path) ? File.ReadAllText(path, new UTF8Encoding(false)) : TextScriptEngine.DefaultScriptContent; }
            catch { ScriptCodeBox.Text = TextScriptEngine.DefaultScriptContent; }
        }

        private void ScriptGameBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || _updatingScriptCombo) return;
            LoadSelectedScriptIntoEditor();
        }

        private void ScriptSave_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            string path = TextScriptEngine.GetGameScriptPath(g, g != null);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, ScriptCodeBox.Text ?? "", new UTF8Encoding(false));
                TextScriptEngine.InvalidateCache(path);
                ScriptPathLabel.Text = FormatShortScriptPath(path);
                ScriptPathLabel.ToolTip = path;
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
            var g = SelectedScriptGame();
            if (g != null)
            {
                if (MessageBox.Show($"确定清除「{g.Title}」的专属脚本并恢复继承 default.js 吗？", "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                string cand = TextScriptEngine.GetGameScriptCandidatePath(g);
                try { if (File.Exists(cand)) File.Delete(cand); } catch { }
                TextScriptEngine.InvalidateCache(cand);
                if (!string.IsNullOrEmpty(g.ScriptFile))
                {
                    g.ScriptFile = "";
                    GameDb.UpsertGame(g);
                }
                LoadSelectedScriptIntoEditor();
                ScriptTestRun_Click(this, null);
                return;
            }
            if (MessageBox.Show("确定将默认脚本 (default.js) 重置为内置模板吗？", "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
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
                var (updated, dropped, err) = await System.Threading.Tasks.Task.Run(() => TextScriptSandbox.ReprocessGameLines(g, code));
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