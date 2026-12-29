using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private void ApplyGlobalHotkeys()
        {
            _hotkeys?.UnregisterAll();
            if (!SharedWebViewEnv.Config.EnableGlobalHotkeys || _hotkeys == null) return;

            void Reg(string action, Action cb, string label)
            {
                string hk = SharedWebViewEnv.GetHotkey(action);
                if (!string.IsNullOrWhiteSpace(hk))
                    _hotkeys.Register(hk, () => Dispatcher.Invoke(cb), label);
            }

            Reg("toggle_overlay", ToggleOverlay, "显示/隐藏悬浮窗");
            Reg("open_palette", () => _palette?.Open(), "命令面板");
            Reg("toggle_dict", () => { if (_dictWin.IsVisible) _dictWin.ReturnToGame(); else _ = DoLookupAsync(""); }, "切换查词浏览器");
            Reg("prev_line", () => StepBacklog(1), "上一句台词");
            Reg("next_line", () => StepBacklog(-1), "下一句台词");
            Reg("skip_anim", SkipAnimation, "跳过打字机动画");
            Reg("copy_line", CopyCurrentLine, "复制当前台词");
            Reg("lookup_clipboard", LookupClipboardOrCurrent, "查剪贴板/当前句");
            Reg("toggle_passthrough", ToggleClickThrough, "悬浮窗鼠标穿透");
            Reg("toggle_pause_hook", TogglePauseHook, "暂停/恢复 Hook");
            Reg("open_workbench", () => { _wbWin.Show(); _wbWin.Activate(); }, "打开工作台");
            Reg("screenshot", SendScreenshotSafe, "截图");
            Reg("latest_line", JumpToLatestLine, "回到最新台词");
            Reg("lookup_current", LookupCurrentLine, "直接查当前句");
            Reg("copy_full_line", CopyFullLine, "复制说话人与台词");
            Reg("reprocess_line", ReprocessLastLine, "重跑当前句文本脚本");
            Reg("edit_game_script", EditCurrentGameScript, "编辑当前游戏脚本");
            Reg("open_games", () => _wbWin.SwitchPage("games"), "打开游戏管理器");
            Reg("open_history", () => _wbWin.SwitchPage("history"), "打开台词数据库");
            Reg("toggle_topmost", ToggleTopmost, "切换悬浮窗置顶");
            Reg("font_up", () => AdjustFontSize(2), "增大悬浮窗字体");
            Reg("font_down", () => AdjustFontSize(-2), "减小悬浮窗字体");
            Reg("toggle_typewriter", ToggleTypewriter, "开关打字机动画");
            Reg("clear_overlay", ClearOverlayText, "清空悬浮窗显示");
            Reg("toggle_magpie", ToggleMagpieScaling, "Magpie 缩放切换");
        }

        private void SetSubtitleHidden(bool hidden)
        {
            _subtitleHidden = hidden;
            TextWrap.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
            BarToolsPanel.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
            BarBorder.Margin = hidden ? new Thickness(0) : new Thickness(0, 0, 6, 0);
            if (hidden)
            {
                StopTypewriter(true);
                HideBtn.Content = "◫";
                HideBtn.Style = (Style)FindResource("OvBtn");
                HideBtn.ToolTip = "显示字幕";
            }
            else
            {
                HideBtn.Content = "✕";
                HideBtn.Style = (Style)FindResource("OvCloseBtn");
                HideBtn.ToolTip = "隐藏字幕（仅保留此按钮）";
            }
            SyncMagpieZOrderTick();
        }

        private void ToggleOverlay()
        {
            if (!IsVisible)
            {
                bool noAct = _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove;
                ShowActivated = !noAct;
                Show();
                if (!noAct) Activate();
                else MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
                ShowActivated = true;
                SetSubtitleHidden(false);
                return;
            }
            SetSubtitleHidden(!_subtitleHidden);
        }

        private async void SendScreenshotSafe()
        {
            if (_sendingShortcut) return;
            _sendingShortcut = true;
            try
            {
                string key = SharedWebViewEnv.Config.ScreenshotSendKey;
                if (string.IsNullOrWhiteSpace(key)) return;
                if (_hotkeys != null)
                    await _hotkeys.SuspendAllDuringAsync(() => Task.Run(() => Win32.SendShortcutSync(key)));
                else
                    await Task.Run(() => Win32.SendShortcutSync(key));
                ShowToast("已发送截图热键");
            }
            finally
            {
                _sendingShortcut = false;
            }
        }

        private void ToggleClickThrough()
        {
            _clickThrough = !_clickThrough;
            Win32.SetClickThrough(new WindowInteropHelper(this).Handle, _clickThrough);
            UpdateToolbarOpacity();
            ShowToast(_clickThrough ? "已开启鼠标穿透" : "已关闭鼠标穿透");
        }

        private void TogglePauseHook()
        {
            _hookPaused = !_hookPaused;
            ShowToast(_hookPaused ? "已暂停 Hook 捕获" : "已恢复 Hook 捕获");
        }

        private void SkipAnimation() => StopTypewriter(true);

        private void StepBacklog(int delta)
        {
            var step = _history.Step(delta);
            if (!step.HasValue) return;
            string b = step.Value.offset == 0 ? "" : $"历史 -{step.Value.offset}/{step.Value.total}";
            PushTextToOverlay(step.Value.speaker, step.Value.text, b);
        }

        private void CopyCurrentLine()
        {
            if (string.IsNullOrEmpty(_currentText)) return;
            try { Clipboard.SetText(_currentText); ShowToast("已复制当前台词"); } catch { }
        }

        private void CopyFullLine()
        {
            if (string.IsNullOrEmpty(_currentText)) return;
            try
            {
                Clipboard.SetText(string.IsNullOrEmpty(_currentSpeaker) ? _currentText : $"{_currentSpeaker}: {_currentText}");
                ShowToast("已复制完整台词");
            }
            catch { }
        }

        private void JumpToLatestLine()
        {
            if (_history.Items.Count == 0) return;
            _history.ResetCursor();
            var latest = _history.Items[0];
            PushTextToOverlay(latest.Speaker, latest.Text);
            ShowToast("已回到最新台词");
        }

        private void LookupCurrentLine() => _ = DoLookupAsync(string.IsNullOrWhiteSpace(_currentText) ? "" : _currentText);

        private void ReprocessLastLine()
        {
            if (string.IsNullOrEmpty(_lastRawText)) { ShowToast("尚无已捕获的裸文本"); return; }
            var res = TextScriptEngine.Process(_lastGameRecord, _lastRawText, _lastHookName, _lastHookCode, _lastGameRecord?.ExeName ?? "", _lastSpeakerHint);
            if (res.drop) { ShowToast("脚本返回 drop: true"); return; }
            string sp = (res.speaker ?? "").Trim();
            string tx = (res.text ?? "").Trim();
            if (!string.IsNullOrEmpty(tx))
            {
                if (_history.Items.Count > 0 && _history.Items[0].RawText == _lastRawText && _history.Items[0].GameId == (_lastGameRecord?.Id ?? 0))
                    _history.UpdateLineInMemory(_history.Items[0].Id, sp, tx);
                PushTextToOverlay(sp, tx);
                ShowToast("已用最新脚本重处理");
            }
        }

        private void EditCurrentGameScript() => _wbWin.OpenScriptsPageWithRaw(_lastGameRecord, _lastRawText, _lastHookCode, _lastHookName);

        private void ToggleTopmost()
        {
            SharedWebViewEnv.Config.Topmost = !SharedWebViewEnv.Config.Topmost;
            SharedWebViewEnv.SaveConfig();
            ApplyStyleToOverlay();
            _wbWin?.RefreshSettingsUI();
            ShowToast(SharedWebViewEnv.Config.Topmost ? "已开启悬浮窗置顶" : "已取消悬浮窗置顶");
        }

        private void AdjustFontSize(int delta)
        {
            SharedWebViewEnv.Config.FontSize = Math.Clamp(SharedWebViewEnv.Config.FontSize + delta, 16, 52);
            SharedWebViewEnv.SaveConfig();
            ApplyStyleToOverlay();
            _wbWin?.RefreshSettingsUI();
            ShowToast($"字体大小: {SharedWebViewEnv.Config.FontSize}px");
        }

        private void ToggleTypewriter()
        {
            SharedWebViewEnv.Config.TypewriterEnabled = !SharedWebViewEnv.Config.TypewriterEnabled;
            SharedWebViewEnv.SaveConfig();
            ApplyStyleToOverlay();
            _wbWin?.RefreshSettingsUI();
            ShowToast(SharedWebViewEnv.Config.TypewriterEnabled ? "已开启打字机动画" : "已关闭打字机动画");
        }

        private void ClearOverlayText() => PushTextToOverlay("", "");

        private void LookupClipboardOrCurrent()
        {
            string w = "";
            try { if (Clipboard.ContainsText()) w = (Clipboard.GetText() ?? "").Trim(); } catch { }
            if (string.IsNullOrEmpty(w)) w = _currentText;
            _ = DoLookupAsync(w);
        }
    }
}