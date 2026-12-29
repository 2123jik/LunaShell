using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private static string MakeSig(HookThreadEventArgs info) =>
            $"{info.HookCode}|{info.Tp.ctx & 0xFFFF:X}|{info.Tp.ctx2 & 0xFFFF:X}";

        private static bool LooksLikeSpokenLine(string tx)
        {
            tx = (tx ?? "").TrimStart();
            return tx.Length > 0 && (tx[0] == '「' || tx[0] == '『');
        }

        private void ResetSpeakerSyncState()
        {
            _pendingThreadSpeaker = "";
            _pendingSpeakerAt = DateTime.MinValue;
            _lastDialogueAt = DateTime.MinValue;
            _lastDialogueRaw = "";
            _lastDialogueText = "";
            _lastDialogueSpeaker = "";
        }

        private void AttachSelected() { if (ProcList.SelectedItem is WindowProcessInfo proc) AttachProcess(proc); }
        private void RefreshProc_Click(object sender, RoutedEventArgs e) => RefreshProcesses();
        private void AttachProc_Click(object sender, RoutedEventArgs e) => AttachSelected();
        private void ProcList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => AttachSelected();
        private void ProcFilterBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyProcFilter();

        private static void CopyToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try { Clipboard.SetText(text); } catch { }
        }

        private void ProcList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Handled || Keyboard.Modifiers != ModifierKeys.Control || e.Key != Key.C) return;
            if (ProcList.SelectedItem is WindowProcessInfo proc)
            {
                e.Handled = true;
                CopyToClipboard(proc.Display);
            }
        }

        private void ProcCopyDisplay_Click(object sender, RoutedEventArgs e) { if (ProcList.SelectedItem is WindowProcessInfo p) CopyToClipboard(p.Display); }
        private void ProcCopyExeName_Click(object sender, RoutedEventArgs e) { if (ProcList.SelectedItem is WindowProcessInfo p) CopyToClipboard(p.ExeName); }
        private void ProcCopyExePath_Click(object sender, RoutedEventArgs e) { if (ProcList.SelectedItem is WindowProcessInfo p) CopyToClipboard(p.ExePath); }
        private void ProcCopyPid_Click(object sender, RoutedEventArgs e) { if (ProcList.SelectedItem is WindowProcessInfo p) CopyToClipboard(p.Pid.ToString()); }

        private void ThreadList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Handled || e.OriginalSource is TextBox) return;
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C && ThreadList.SelectedItem is HookThreadItem item)
            {
                e.Handled = true;
                CopyToClipboard($"{item.HookName}\t{item.HookCode}\t{item.LatestText}");
            }
        }

        private void ThreadCopyCode_Click(object sender, RoutedEventArgs e) { if (ThreadList.SelectedItem is HookThreadItem t) CopyToClipboard(t.HookCode); }
        private void ThreadCopyName_Click(object sender, RoutedEventArgs e) { if (ThreadList.SelectedItem is HookThreadItem t) CopyToClipboard(t.HookName); }
        private void ThreadCopyText_Click(object sender, RoutedEventArgs e) { if (ThreadList.SelectedItem is HookThreadItem t) CopyToClipboard(t.LatestText); }
        private void ThreadCopyRow_Click(object sender, RoutedEventArgs e) { if (ThreadList.SelectedItem is HookThreadItem t) CopyToClipboard($"{t.HookName}\t{t.HookCode}\t{t.LatestText}"); }
    }
}