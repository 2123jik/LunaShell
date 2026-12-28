using System;
using System.Collections.Generic;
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

        private List<PaletteCommand> BuildCommands() => new List<PaletteCommand>
        {
            new PaletteCommand { Icon = "🎮", Title = "游戏库（转区启动 / VNDB / 封面）", Subtitle = "管理游戏与专属文本脚本", Shortcut = SharedWebViewEnv.GetHotkey("open_workbench"), Keywords = "game library vndb le launch", Run = () => _wbWin.SwitchPage("games") },
            new PaletteCommand { Icon = "🔌", Title = "Hook 工作台（附加游戏 / 线程）", Subtitle = "管理进程注入与 HookCode", Keywords = "hook attach game", Run = () => _wbWin.SwitchPage("hook") },
            new PaletteCommand { Icon = "📜", Title = "台词数据库 (SQLite Backlog)", Subtitle = "搜索 / 导出 / 回看历史句", Keywords = "history backlog log db sqlite", Run = () => _wbWin.SwitchPage("history") },
            new PaletteCommand { Icon = "⛶", Title = "用 Magpie 缩放 / 切换全屏游戏", Subtitle = "启动 Magpie 并对游戏窗口触发缩放", Shortcut = SharedWebViewEnv.GetHotkey("toggle_magpie"), Keywords = "magpie scale fullscreen", Run = ToggleMagpieScaling },
            new PaletteCommand { Icon = "🌐", Title = "打开多标签内置浏览器 (VNDB / Bangumi)", Subtitle = "新窗口浏览 VNDB / Bangumi（记住密码 + 高清原图）", Keywords = "browser web vndb bangumi tab", Run = () => WebBrowserWindow.OpenUrl("https://vndb.org/") },
            new PaletteCommand { Icon = "📖", Title = "打开零AI分屏查词浏览器", Subtitle = "Yomitan + Google纯网页", Shortcut = SharedWebViewEnv.GetHotkey("toggle_dict"), Keywords = "dict browser search yomitan", Run = () => _ = DoLookupAsync("") },
            new PaletteCommand { Icon = "⚙", Title = "打开设置中心（外观/动画/LE/快捷键）", Subtitle = "自定义全局快捷键与转区启动器", Keywords = "settings config font hotkey le", Run = () => _wbWin.SwitchPage("settings") },
            new PaletteCommand { Icon = "◫", Title = "显示 / 隐藏悬浮原文窗", Subtitle = "切换游戏内悬浮显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_overlay"), Keywords = "overlay toggle hide show", Run = ToggleOverlay },
            new PaletteCommand { Icon = "➡", Title = "切换悬浮窗鼠标穿透", Subtitle = "防止误点悬浮窗遮挡游戏操作", Shortcut = SharedWebViewEnv.GetHotkey("toggle_passthrough"), Keywords = "passthrough click through", Run = ToggleClickThrough },
            new PaletteCommand { Icon = "⏯", Title = "暂停 / 恢复 Hook 捕获", Subtitle = "临时冻结当前台词显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_pause_hook"), Keywords = "pause resume hook", Run = TogglePauseHook },
            new PaletteCommand { Icon = "📷", Title = "截图", Subtitle = "发送自定义截图快捷键", Shortcut = SharedWebViewEnv.GetHotkey("screenshot"), Keywords = "screenshot shot", Run = SendScreenshotSafe },
            new PaletteCommand { Icon = "⧉", Title = "复制当前台词", Subtitle = "复制最终台词到剪贴板", Shortcut = SharedWebViewEnv.GetHotkey("copy_line"), Keywords = "copy", Run = CopyCurrentLine },
            new PaletteCommand { Icon = "🔁", Title = "重跑当前句文本脚本", Subtitle = "用当前游戏 JS 脚本重新处理最近裸文本", Shortcut = SharedWebViewEnv.GetHotkey("reprocess_line"), Keywords = "reprocess script test", Run = ReprocessLastLine },
            new PaletteCommand { Icon = "🧩", Title = "打开文本脚本编辑器与沙盒", Subtitle = "针对当前游戏编辑并测试裸文本处理脚本", Shortcut = SharedWebViewEnv.GetHotkey("edit_game_script"), Keywords = "script js edit sandbox", Run = EditCurrentGameScript },
            new PaletteCommand { Icon = "⏮", Title = "回到最新台词", Subtitle = "退出历史回看状态", Shortcut = SharedWebViewEnv.GetHotkey("latest_line"), Keywords = "latest reset backlog", Run = JumpToLatestLine },
            new PaletteCommand { Icon = "📌", Title = "切换悬浮窗置顶", Subtitle = "开关 Topmost", Shortcut = SharedWebViewEnv.GetHotkey("toggle_topmost"), Keywords = "topmost pin", Run = ToggleTopmost },
            new PaletteCommand { Icon = "⌖", Title = "重置悬浮窗位置", Subtitle = "将悬浮窗移回主屏底部居中", Keywords = "reset position move", Run = ResetPosition },
            new PaletteCommand { Icon = "⏻", Title = "退出 LunaShell", Subtitle = "断开 Hook 并干净退出", Keywords = "exit quit close", Run = ExitApp }
        };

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
                    await _hotkeys.SuspendAllDuringAsync(() => System.Threading.Tasks.Task.Run(() => Win32.SendShortcutSync(key)));
                else
                    await System.Threading.Tasks.Task.Run(() => Win32.SendShortcutSync(key));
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