using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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

        private static string MakeSig(HookThreadEventArgs info) =>
            $"{info.HookCode}|{info.Tp.ctx & 0xFFFF:X}|{info.Tp.ctx2 & 0xFFFF:X}";

        private HookThreadItem AddOrGetThread(HookThreadEventArgs info)
        {
            if (_currentGame == null || info.Tp.processId != _currentGame.Pid) return null;
            if (_threadMap.TryGetValue(info.Key, out var existing)) return existing;
            var item = new HookThreadItem(info, OnThreadToggled);
            _threadMap[info.Key] = item;
            _threads.Add(item);

            string exeKey = _currentGame.ExeName.ToLowerInvariant();
            string sig = MakeSig(info);
            bool isSavedName = SharedWebViewEnv.Config.SavedNameHooksByExe.TryGetValue(exeKey, out var savedNames) && savedNames.Contains(sig);
            bool isSavedText = SharedWebViewEnv.Config.SavedHooksByExe.TryGetValue(exeKey, out var saved) && saved.Contains(sig);
            if (isSavedName || isSavedText)
            {
                item.RestoreState(isSavedText, isSavedName);
                _hook.SyncThread(item.Info, true);
            }
            UpdateStatusBar();
            return item;
        }

        private void RemoveThread(HookThreadEventArgs info)
        {
            if (_currentGame == null || info.Tp.processId != _currentGame.Pid) return;
            if (_threadMap.Remove(info.Key, out var item)) _threads.Remove(item);
            UpdateStatusBar();
        }

        private void HandleProcessDisconnected(uint pid)
        {
            if (_currentGame == null || _currentGame.Pid != pid) return;
            _threads.Clear();
            _threadMap.Clear();
            _currentGame = null;
            _attachedGameRecord = null;
            _pendingThreadSpeaker = "";
            _pendingSpeakerAt = DateTime.MinValue;
            SyncVoiceCaptureState();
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
            if (item == null) return;
            item.LatestText = text.Replace("\r", "").Replace("\n", " ");

            if (item.IsNameThread)
            {
                string name = TextScriptEngine.CleanSpeakerName(text);
                if (!string.IsNullOrWhiteSpace(name) && name.Length <= 32 &&
                    !name.Contains('「') && !name.Contains('」') &&
                    !name.Contains('『') && !name.Contains('』'))
                {
                    _pendingThreadSpeaker = name;
                    _pendingSpeakerAt = DateTime.UtcNow;
                }
                return;
            }

            if (item.Selected)
            {
                string hint = (!string.IsNullOrEmpty(_pendingThreadSpeaker) && (DateTime.UtcNow - _pendingSpeakerAt).TotalSeconds < 20)
                    ? _pendingThreadSpeaker : "";
                var res = _onHookText?.Invoke(text, info.HookName, info.HookCode, _attachedGameRecord, _currentGame?.Hwnd ?? 0, hint);
                TbLiveRaw.Text = item.LatestText;
                if (res.HasValue)
                {
                    _pendingThreadSpeaker = "";
                    string sp = string.IsNullOrEmpty(res.Value.speaker) ? "" : $"[{res.Value.speaker}] ";
                    TbLiveFinal.Text = $"{sp}{res.Value.text.Replace("\r", "").Replace("\n", " ")}";
                    OnLineMatchedForVoice(text, res.Value.text, _attachedGameRecord?.Title ?? "");
                }
            }
        }

        private void AttachProcess(WindowProcessInfo proc, GameRecord explicitGame = null)
        {
            if (proc == null) return;
            if (_currentGame != null && _currentGame.Pid != proc.Pid)
                _hook.DetachAll();
            _currentGame = proc;
            _attachedGameRecord = explicitGame ?? EnsureGameRecordForExe(proc.ExePath, proc.ExeName, proc.Title);
            GameDb.UpdateLastPlayed(_attachedGameRecord.Id);
            _onGameBound?.Invoke(proc.Hwnd, _attachedGameRecord);
            _threads.Clear();
            _threadMap.Clear();
            _pendingThreadSpeaker = "";
            _pendingSpeakerAt = DateTime.MinValue;
            AppLog.Write($"正在附加 {proc.Display} ...");
            _hook.Attach(proc.Pid, proc.Is64Bit);
            SyncVoiceCaptureState();
            UpdateStatusBar();
        }

        private void AttachSelected() { if (ProcList.SelectedItem is WindowProcessInfo proc) AttachProcess(proc); }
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
            _pendingThreadSpeaker = "";
            _pendingSpeakerAt = DateTime.MinValue;
            SyncVoiceCaptureState();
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
    }
}