using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public partial class OverlayWindow : Window
    {
        private HookManager _hook;
        private HistoryStore _history;
        private WorkbenchWindow _wbWin;
        private DictBrowserWindow _dictWin;
        private CommandPaletteWindow _palette;
        private TrayIconHelper _tray;
        private GlobalHotkeyHelper _hotkeys;
        private long _gameHwnd;
        private string _currentText = "";
        private double _dragStartLeft;
        private double _dragStartTop;
        private bool _exiting;
        private FileSystemWatcher _animWatcher;
        private System.Threading.Timer _animReloadTimer;
        private static string AnimScriptPath => Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");

        private const string FallbackAnimJs = @"
window.LunaAnim = {
  transformText(rawText) { return typeof rawText === 'string' ? rawText.replace(/\r\n/g, '\n').replace(/\r/g, '\n') : ''; },
  _timer: null, _lastText: '', _activeFullText: '', _textEl: null,
  stop(finishNow) {
    if (this._timer) { clearTimeout(this._timer); this._timer = null; }
    if (finishNow && this._textEl) {
      this._textEl.querySelectorAll('span.tw-ch.tw-wait').forEach(sp => { sp.classList.remove('tw-wait'); sp.classList.add('tw-show'); });
    }
  },
  render(textEl, rawText, cfg) {
    this._textEl = textEl;
    const text = this.transformText(rawText, this._lastText, cfg);
    const prev = this._lastText; this._lastText = text; this._activeFullText = text;
    this.stop(false);
    if (!cfg || !cfg.typewriterEnabled || (Number(cfg.typewriterSpeedMs) || 0) <= 0 || !text) { textEl.textContent = text; return; }
    let startIdx = (cfg.typewriterIncremental && prev && text.startsWith(prev) && text.length > prev.length) ? prev.length : 0;
    if (startIdx >= text.length) { textEl.textContent = text; return; }
    const frag = document.createDocumentFragment(), waitSpans = [], chars = Array.from(text);
    const startCharIdx = startIdx > 0 ? Array.from(text.slice(0, startIdx)).length : 0;
    for (let i = 0; i < chars.length; i++) {
      const sp = document.createElement('span');
      sp.className = 'tw-ch ' + (i < startCharIdx ? 'tw-show' : 'tw-wait') + (cfg.typewriterFade ? ' tw-fade' : '');
      sp.textContent = chars[i]; frag.appendChild(sp);
      if (i >= startCharIdx) waitSpans.push({ sp, ch: chars[i] });
    }
    textEl.textContent = ''; textEl.appendChild(frag);
    if (waitSpans.length === 0) return;
    let idx = 0; const baseMs = Math.max(1, Number(cfg.typewriterSpeedMs) || 22);
    const step = () => {
      if (this._activeFullText !== text) return;
      if (idx >= waitSpans.length) { this._timer = null; return; }
      const item = waitSpans[idx++]; item.sp.classList.remove('tw-wait'); item.sp.classList.add('tw-show');
      let delay = baseMs;
      if (/\s/.test(item.ch)) delay = 0;
      else if (/[\u3002\uff01\uff1f\u2026!?]/.test(item.ch)) delay = Math.round(baseMs * 2.2);
      else if (/[\u3001\uff0c,]/.test(item.ch)) delay = Math.round(baseMs * 1.4);
      this._timer = setTimeout(step, delay);
    };
    this._timer = setTimeout(step, 0);
  }
};";

        private static void EnsureDefaultAnimScript()
        {
            if (!File.Exists(AnimScriptPath))
                File.WriteAllText(AnimScriptPath, FallbackAnimJs.TrimStart(), new System.Text.UTF8Encoding(false));
        }

        private async Task LoadAnimScriptAsync(bool notify)
        {
            try
            {
                EnsureDefaultAnimScript();
                if (OverlayView.CoreWebView2 == null) return;
                string js = File.ReadAllText(AnimScriptPath, new System.Text.UTF8Encoding(false));
                var res = await OverlayView.CoreWebView2.ExecuteScriptWithResultAsync(js);
                if (!res.Succeeded)
                {
                    string err = res.Exception?.Message ?? "Script error";
                    AppLog.Write($"[overlay_anim.js] {err}");
                    if (notify) ShowToast("overlay_anim.js error (see log)");
                    return;
                }
                if (notify) ShowToast("Reloaded overlay_anim.js");
            }
            catch (Exception ex)
            {
                AppLog.Write($"[overlay_anim.js] {ex.Message}");
            }
        }

        private void WatchAnimScript()
        {
            try
            {
                EnsureDefaultAnimScript();
                _animWatcher = new FileSystemWatcher(AppContext.BaseDirectory, "overlay_anim.js")
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                FileSystemEventHandler onChanged = (_, __) =>
                {
                    _animReloadTimer?.Dispose();
                    _animReloadTimer = new System.Threading.Timer(_ =>
                    {
                        Dispatcher.BeginInvoke(async () => await LoadAnimScriptAsync(true));
                    }, null, 180, System.Threading.Timeout.Infinite);
                };
                _animWatcher.Changed += onChanged;
                _animWatcher.Created += onChanged;
                _animWatcher.Renamed += (_, __) => onChanged(null, null);
            }
            catch { }
        }

        private const string OverlayHtml = @"
<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>
  * { box-sizing: border-box; }
  html, body { margin: 0; padding: 0; background: transparent; overflow: hidden; font-family: 'Yu Gothic UI', 'Meiryo', 'Noto Sans JP', sans-serif; }
  #root { display: inline-flex; align-items: flex-start; gap: 5px; padding: 3px; position: relative; }
  #bar {
    display: flex; flex-direction: column; gap: 2px; width: 28px; padding: 3px 2px;
    background: rgba(30, 31, 34, 0.86); border: 1px solid rgba(255,255,255,0.12);
    border-radius: 7px; flex-shrink: 0; user-select: none;
    transition: opacity 0.16s ease;
  }
  body.autohide #bar { opacity: 0.12; }
  body.autohide #root:hover #bar { opacity: 1; }
  .btn { width: 22px; height: 22px; display: flex; align-items: center; justify-content: center; font-size: 12px; color: #dfe1e5; border-radius: 4px; cursor: pointer; }
  .btn:hover { background: rgba(53,116,240,0.45); color: #fff; }
  #drag { cursor: move; }
  #close:hover { background: rgba(201,79,79,0.9); color: #fff; }
  #text-wrap { position: relative; }
  #text {
    display: inline-block; min-width: 140px; max-width: 960px; padding: 6px 13px;
    border-radius: 7px; background: rgba(30,31,34,0.78);
    border: 1px solid rgba(255,255,255,0.08);
    color: #fff; font-size: 28px; font-weight: 700; line-height: 1.38;
    white-space: pre-wrap; word-break: break-word;
    -webkit-text-stroke: 1.2px #000; paint-order: stroke fill; user-select: text;
  }
  #hist-badge {
    display: none; position: absolute; right: 6px; top: 4px;
    padding: 1px 6px; font-size: 10px; border-radius: 4px;
    background: rgba(53,116,240,0.85); color: #fff; pointer-events: none;
  }
  #bubble {
    display: none; position: absolute; right: 6px; bottom: 6px;
    padding: 2px 9px; font-size: 12px; border-radius: 99px;
    background: #3574F0; color: #fff; cursor: pointer; user-select: none;
    box-shadow: 0 2px 10px rgba(0,0,0,0.5);
  }
  $1
  #toast {
    display: none; position: absolute; left: 36px; bottom: 4px;
    padding: 2px 8px; font-size: 11px; border-radius: 4px;
    background: rgba(43,45,48,0.95); border: 1px solid #3574F0; color: #dfe1e5;
    pointer-events: none;
  }
  .tw-ch { transition: none; }
  .tw-ch.tw-fade { transition: opacity 0.14s ease-out; }
  .tw-ch.tw-wait { opacity: 0; }
  .tw-ch.tw-show { opacity: 1; }
</style></head>$2
<body>
<div id='root'>
  <div id='bar'>
    <div id='drag' class='btn' title='拖动悬浮窗'>⠿</div>
    <div id='pal' class='btn' title='命令面板 (Alt+Shift+K)'>⌘</div>
    <div id='wb' class='btn' title='工作台 (Hook/历史/设置)'>▤</div>
    <div id='shot' class='btn' title='截图 (Alt+Shift+S)'>📷</div>
    <div id='dict' class='btn' title='查词浏览器 (Alt+Shift+B)'>📖</div>
    <div id='copy' class='btn' title='复制整句'>⧉</div>
    <div id='close' class='btn' title='退出 LunaShell'>✕</div>
  </div>
  <div id='text-wrap'>
    <div id='text'>LunaShell 已就绪 · 点 ▤ 附加游戏</div>
    <div id='hist-badge'></div>
    <div id='bubble'>查</div>
    <div id='toast'></div>
  </div>
</div>
<script>
  const send = obj => window.chrome.webview.postMessage(obj);
  const textEl = document.getElementById('text');
  const rootEl = document.getElementById('root');
  const bubble = document.getElementById('bubble');
  const badge = document.getElementById('hist-badge');
  const toast = document.getElementById('toast');
  let toastTimer = null;
  let styleCfg = { typewriterEnabled: true, typewriterSpeedMs: 22, typewriterFade: true, typewriterIncremental: true };
  textEl.addEventListener('mousedown', () => { if (window.LunaAnim) window.LunaAnim.stop(true); });

  function showToast(msg) {
    toast.textContent = msg;
    toast.style.display = 'block';
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toast.style.display = 'none', 1600);
  }

  let dragging = false, sx = 0, sy = 0;
  document.getElementById('drag').addEventListener('mousedown', e => { dragging = true; sx = e.screenX; sy = e.screenY; send({ action: 'drag_start' }); e.preventDefault(); });
  window.addEventListener('mousemove', e => { if (dragging) send({ action: 'drag_move', dx: e.screenX - sx, dy: e.screenY - sy }); });
  window.addEventListener('mouseup', () => { if (!dragging) return; dragging = false; send({ action: 'drag_end' }); });

  document.getElementById('pal').onclick = () => send({ action: 'open_palette' });
  document.getElementById('wb').onclick = () => send({ action: 'open_wb' });
  document.getElementById('shot').onclick = () => send({ action: 'screenshot' });
  document.getElementById('dict').onclick = () => send({ action: 'open_dict' });
  document.getElementById('copy').onclick = () => send({ action: 'copy_line' });
  document.getElementById('close').onclick = () => send({ action: 'exit' });

  const currentSel = () => (window.getSelection()?.toString() || '').trim();
  document.addEventListener('mouseup', () => { bubble.style.display = currentSel() ? 'block' : 'none'; });
  bubble.addEventListener('click', e => { e.stopPropagation(); const sel = currentSel(); if (!sel) return; bubble.style.display = 'none'; send({ action: 'lookup', word: sel }); });
  document.addEventListener('keydown', e => {
    if (e.ctrlKey && e.key.toLowerCase() === 'c') { const sel = currentSel(); if (sel) send({ action: 'lookup', word: sel }); }
    if (e.ctrlKey && e.key.toLowerCase() === 'k') { e.preventDefault(); send({ action: 'open_palette' }); }
  });

  // 滚轮像 Galgame Backlog 一样翻历史台词
  window.addEventListener('wheel', e => {
    if (e.deltaY === 0) return;
    send({ action: 'wheel', delta: e.deltaY < 0 ? 1 : -1 });
  }, { passive: true });

  let lastW = 0, lastH = 0;
  new ResizeObserver(() => {
    const r = rootEl.getBoundingClientRect();
    const w = Math.ceil(r.width) + 6, h = Math.ceil(r.height) + 6;
    if (w !== lastW || h !== lastH) { lastW = w; lastH = h; send({ action: 'resize', w, h }); }
  }).observe(rootEl);

  window.chrome.webview.addEventListener('message', e => {
    if (!e.data) return;
    if (e.data.type === 'text') {
      bubble.style.display = 'none';
      const isHist = !!e.data.badge;
      if (isHist) { badge.textContent = e.data.badge; badge.style.display = 'block'; }
      else { badge.style.display = 'none'; }
      const cfg = isHist ? Object.assign({}, styleCfg, { typewriterEnabled: false }) : styleCfg;
      if (window.LunaAnim && typeof window.LunaAnim.render === 'function') {
        window.LunaAnim.render(textEl, e.data.text, cfg);
      } else {
        textEl.textContent = e.data.text;
      }
    } else if (e.data.type === 'style') {
      styleCfg = Object.assign(styleCfg, e.data);
      textEl.style.fontSize = e.data.fontSize + 'px';
      textEl.style.webkitTextStroke = e.data.strokeWidth + 'px #000';
      textEl.style.maxWidth = e.data.maxWidth + 'px';
      textEl.style.background = `rgba(30,31,34,${e.data.bgOpacity})`;
      textEl.style.borderColor = e.data.bgOpacity > 0.05 ? 'rgba(255,255,255,0.08)' : 'transparent';
      document.body.classList.toggle('autohide', !!e.data.autoHideBar);
    } else if (e.data.type === 'toast') {
      showToast(e.data.msg);
    }
  });
</script>
</body></html>";

        public OverlayWindow()
        {
            InitializeComponent();
            Topmost = SharedWebViewEnv.Config.Topmost;
            RestorePositionSafe();
            Loaded += async (_, __) => await InitAsync();
        }

        private void RestorePositionSafe()
        {
            double l = SharedWebViewEnv.Config.OverlayLeft;
            double t = SharedWebViewEnv.Config.OverlayTop;
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (l < vx - 20 || l > vx + vw - 60 || t < vy - 20 || t > vy + vh - 40) { ResetPosition(); return; }
            Left = l; Top = t;
        }

        private void ResetPosition()
        {
            Left = Math.Max(40, (SystemParameters.PrimaryScreenWidth - Width) / 2);
            Top = Math.Max(40, SystemParameters.PrimaryScreenHeight - 200);
            SharedWebViewEnv.Config.OverlayLeft = Left;
            SharedWebViewEnv.Config.OverlayTop = Top;
            SharedWebViewEnv.SaveConfig();
            Show(); Activate();
            ShowToast("已重置悬浮窗位置");
        }

        private void PostJson(object obj)
        {
            if (OverlayView.CoreWebView2 != null)
                OverlayView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(obj));
        }

        private void ShowToast(string msg) => PostJson(new { type = "toast", msg });

        private void ApplyStyleToOverlay()
        {
            var c = SharedWebViewEnv.Config;
            Topmost = c.Topmost;
            PostJson(new
            {
                type = "style",
                fontSize = c.FontSize,
                strokeWidth = c.StrokeWidth,
                maxWidth = c.MaxWidth,
                bgOpacity = c.BgOpacity,
                autoHideBar = c.AutoHideToolbar
            });
        }

        private void ApplyGlobalHotkeys()
        {
            _hotkeys?.UnregisterAll();
            if (!SharedWebViewEnv.Config.EnableGlobalHotkeys || _hotkeys == null) return;
            _hotkeys.RegisterAltShift('D', () => Dispatcher.Invoke(ToggleOverlay), "显示/隐藏悬浮窗");
            _hotkeys.RegisterAltShift('K', () => Dispatcher.Invoke(() => _palette?.Open()), "命令面板");
            _hotkeys.RegisterAltShift('B', () => Dispatcher.Invoke(() =>
            {
                if (_dictWin.IsVisible) _dictWin.ReturnToGame();
                else _ = _dictWin.LookupAsync("", _gameHwnd);
            }), "切换查词浏览器");
        }

        private void ToggleOverlay()
        {
            if (IsVisible) Hide(); else { Show(); Activate(); }
        }

        private void PushTextToOverlay(string text, string badge = "")
        {
            _currentText = text;
            PostJson(new { type = "text", text, badge });
        }

        private async void DoLookup(string word)
        {
            word = (word ?? "").Trim();
            if (!string.IsNullOrEmpty(word))
            {
                try { Clipboard.SetText(word); } catch { }
                if (SharedWebViewEnv.Config.AutoMinimizeOnLookup)
                    Win32.Minimize(_gameHwnd);
            }
            try
            {
                await _dictWin.LookupAsync(word, _gameHwnd);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[LookupError] {ex}");
                MessageBox.Show(ex.Message, "LunaShell Dict Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<PaletteCommand> BuildCommands() => new List<PaletteCommand>
        {
            new PaletteCommand { Icon = "🔌", Title = "Hook 工作台（附加游戏 / 线程）", Subtitle = "管理进程注入与 HookCode", Keywords = "hook attach game", Run = () => _wbWin.SwitchPage("hook") },
            new PaletteCommand { Icon = "📜", Title = "台词历史 (Backlog)", Subtitle = "搜索 / 导出 / 回看历史句", Keywords = "history backlog log", Run = () => _wbWin.SwitchPage("history") },
            new PaletteCommand { Icon = "📖", Title = "打开零AI分屏查词浏览器", Subtitle = "Yomitan + Google纯网页", Shortcut = "Alt+Shift+B", Keywords = "dict browser search yomitan", Run = () => DoLookup("") },
            new PaletteCommand { Icon = "⚙", Title = "打开设置中心", Subtitle = "字号 / 描边 / 透明度 / 快捷键", Keywords = "settings config font", Run = () => _wbWin.SwitchPage("settings") },
            new PaletteCommand { Icon = "◫", Title = "显示 / 隐藏悬浮原文窗", Subtitle = "切换游戏内悬浮显示", Shortcut = "Alt+Shift+D", Keywords = "overlay toggle hide show", Run = ToggleOverlay },
            new PaletteCommand { Icon = "📷", Title = "截图", Subtitle = "发送快捷键 Alt+Shift+S", Shortcut = "Alt+Shift+S", Keywords = "screenshot shot", Run = Win32.SendAltShiftS },
            new PaletteCommand { Icon = "⧉", Title = "复制当前台词", Subtitle = "复制整句原文到剪贴板", Keywords = "copy", Run = () => { if (!string.IsNullOrEmpty(_currentText)) { try { Clipboard.SetText(_currentText); ShowToast("已复制整句"); } catch { } } } },
            new PaletteCommand { Icon = "⌖", Title = "重置悬浮窗位置", Subtitle = "将悬浮窗移回主屏底部居中", Keywords = "reset position move", Run = ResetPosition },
            new PaletteCommand { Icon = "⏻", Title = "退出 LunaShell", Subtitle = "断开 Hook 并干净退出", Keywords = "exit quit close", Run = ExitApp },
        };

        private async Task InitAsync()
        {
            AppLog.Write("LunaShell Workbench 启动中...");
            OverlayView.DefaultBackgroundColor = Color.Transparent;
            var env = await SharedWebViewEnv.GetAsync();
            await OverlayView.EnsureCoreWebView2Async(env);
            await SharedWebViewEnv.EnsureYomitanAsync(OverlayView.CoreWebView2.Profile);
            OverlayView.CoreWebView2.WebMessageReceived += OnWebMessage;
            WatchAnimScript();
            OverlayView.CoreWebView2.NavigationCompleted += async (_, __) =>
            {
                await LoadAnimScriptAsync(false);
                ApplyStyleToOverlay();
            };
            OverlayView.CoreWebView2.NavigateToString(OverlayHtml);

            _history = new HistoryStore();
            _palette = new CommandPaletteWindow(BuildCommands(), DoLookup);
            _dictWin = new DictBrowserWindow(() => _palette.Open());
            _hook = new HookManager();

            _wbWin = new WorkbenchWindow(
                _hook, _history,
                (text, hwnd) =>
                {
                    if (hwnd != 0) _gameHwnd = hwnd;
                    _history.Add(text);
                    PushTextToOverlay(text);
                },
                hwnd => { if (hwnd != 0) _gameHwnd = hwnd; },
                ApplyStyleToOverlay,
                ToggleOverlay,
                () => _palette.Open(),
                DoLookup,
                ResetPosition,
                () => _ = _dictWin.PromptLoadYomitanAsync(),
                ApplyGlobalHotkeys,
                () => _dictWin.IsYomitanReady,
                ExitApp
            );

            _tray = new TrayIconHelper(
                () => Dispatcher.Invoke(() => { _wbWin.Show(); _wbWin.Activate(); }),
                () => Dispatcher.Invoke(ToggleOverlay),
                () => Dispatcher.Invoke(() => _palette.Open()),
                () => Dispatcher.Invoke(() => DoLookup("")),
                () => Dispatcher.Invoke(() => _wbWin.SwitchPage("settings")),
                () => Dispatcher.Invoke(ResetPosition),
                Win32.SendAltShiftS,
                () => Dispatcher.Invoke(ExitApp)
            );

            _hotkeys = new GlobalHotkeyHelper();
            _hotkeys.Attach(this);
            ApplyGlobalHotkeys();

            _hook.InitHost64();
            _dictWin.OnYomitanChanged += () => Dispatcher.BeginInvoke(() => _wbWin?.UpdateStatusBar());
            _wbWin.UpdateStatusBar();
            if (SharedWebViewEnv.Config.ShowWorkbenchOnStart)
            {
                _wbWin.Show();
                _wbWin.Activate();
            }
            AppLog.Write("LunaShell 就绪，按 Alt+Shift+K 或 Ctrl+K 唤起全能命令面板。");
        }

        private void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;
            AppLog.Write("正在退出 LunaShell...");
            try
            {
                SharedWebViewEnv.Config.OverlayLeft = Left;
                SharedWebViewEnv.Config.OverlayTop = Top;
                SharedWebViewEnv.SaveConfig();
            }
            catch { }
            try { _animReloadTimer?.Dispose(); _animWatcher?.Dispose(); } catch { }
            try { _hotkeys?.Dispose(); } catch { }
            try { _tray?.Dispose(); } catch { }
            try { _palette?.Close(); } catch { }
            try { _wbWin?.ForceClose(); } catch { }
            try { _dictWin?.ForceClose(); } catch { }
            try { _hook?.Dispose(); } catch { }
            try { Application.Current.Shutdown(); } catch { }
            Environment.Exit(0);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_exiting) { e.Cancel = true; ExitApp(); return; }
            base.OnClosing(e);
        }

        private void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                var root = doc.RootElement;
                switch (root.GetProperty("action").GetString())
                {
                    case "resize":
                        Width = Math.Max(120, Math.Min(root.GetProperty("w").GetDouble(), SystemParameters.VirtualScreenWidth));
                        Height = Math.Max(48, Math.Min(root.GetProperty("h").GetDouble(), SystemParameters.VirtualScreenHeight));
                        break;
                    case "drag_start": _dragStartLeft = Left; _dragStartTop = Top; break;
                    case "drag_move":
                        Left = _dragStartLeft + root.GetProperty("dx").GetDouble();
                        Top = _dragStartTop + root.GetProperty("dy").GetDouble();
                        break;
                    case "drag_end":
                        SharedWebViewEnv.Config.OverlayLeft = Left;
                        SharedWebViewEnv.Config.OverlayTop = Top;
                        SharedWebViewEnv.SaveConfig();
                        break;
                    case "open_palette": _palette.Open(); break;
                    case "open_wb": _wbWin.Show(); _wbWin.Activate(); break;
                    case "screenshot": Win32.SendAltShiftS(); ShowToast("已发送 Alt+Shift+S"); break;
                    case "open_dict": DoLookup(""); break;
                    case "copy_line":
                        if (!string.IsNullOrEmpty(_currentText))
                        {
                            try { Clipboard.SetText(_currentText); ShowToast("已复制整句"); } catch { }
                        }
                        break;
                    case "wheel":
                        var step = _history.Step(root.GetProperty("delta").GetInt32());
                        if (step.HasValue)
                        {
                            string b = step.Value.offset == 0 ? "" : $"历史 -{step.Value.offset}/{step.Value.total}";
                            PushTextToOverlay(step.Value.text, b);
                        }
                        break;
                    case "lookup":
                        DoLookup(root.GetProperty("word").GetString() ?? "");
                        break;
                    case "exit": ExitApp(); break;
                }
            }
            catch { }
        }
    }
}