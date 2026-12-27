using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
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
        private HwndSource _overlaySource;
        private System.Windows.Threading.DispatcherTimer _magpieWatchTimer;
        private FileSystemWatcher _animWatcher;
        private System.Threading.Timer _animReloadTimer;

        private long _gameHwnd;
        private string _currentSpeaker = "";
        private string _currentText = "";
        private string _lastRawText = "";
        private string _lastHookName = "";
        private string _lastHookCode = "";
        private string _lastSpeakerHint = "";
        private GameRecord _lastGameRecord;
        private double _dragStartLeft;
        private double _dragStartTop;
        private bool _exiting;
        private bool _clickThrough;
        private bool _hookPaused;
        private bool _magpieScalingActive;
        private bool _wasMagpieScalingBeforeLookup;

        private static string AnimScriptPath => Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");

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
  body.passthrough #bar { opacity: 0.18; }
  .btn { width: 22px; height: 22px; display: flex; align-items: center; justify-content: center; font-size: 12px; color: #dfe1e5; border-radius: 4px; cursor: pointer; }
  .btn:hover { background: rgba(53,116,240,0.45); color: #fff; }
  #drag { cursor: move; }
  #close:hover { background: rgba(201,79,79,0.9); color: #fff; }
  #content-col { display: flex; flex-direction: column; align-items: flex-start; gap: 4px; }
  #speaker {
    display: none; padding: 2px 10px; border-radius: 5px;
    background: rgba(53, 116, 240, 0.88); border: 1px solid rgba(255,255,255,0.16);
    color: #fff; font-size: 14px; font-weight: 700; line-height: 1.3;
    text-shadow: 0 1px 3px rgba(0,0,0,0.75); user-select: text;
  }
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
</style></head>
<body>
<div id='root'>
  <div id='bar'>
    <div id='drag' class='btn' title='拖动悬浮窗'>⠿</div>
    <div id='pal' class='btn' title='命令面板'>⌘</div>
    <div id='wb' class='btn' title='工作台 (游戏库/Hook/台词库/设置)'>▤</div>
    <div id='magpie' class='btn' title='Magpie 缩放游戏'>⛶</div>
    <div id='shot' class='btn' title='截图'>📷</div>
    <div id='dict' class='btn' title='查词浏览器'>📖</div>
    <div id='copy' class='btn' title='复制当前台词'>⧉</div>
    <div id='close' class='btn' title='退出 LunaShell'>✕</div>
  </div>
  <div id='content-col'>
    <div id='speaker'></div>
    <div id='text-wrap'>
      <div id='text'>LunaShell 已就绪 · 点 ▤ 启动或附加游戏</div>
      <div id='hist-badge'></div>
      <div id='bubble'>查</div>
      <div id='toast'></div>
    </div>
  </div>
</div>
<script>
  const send = obj => window.chrome.webview.postMessage(obj);
  const speakerEl = document.getElementById('speaker');
  const textEl = document.getElementById('text');
  const rootEl = document.getElementById('root');
  const bubble = document.getElementById('bubble');
  const badge = document.getElementById('hist-badge');
  const toast = document.getElementById('toast');
  let toastTimer = null;
  let styleCfg = { typewriterEnabled: true, typewriterSpeedMs: 22, typewriterFade: true, typewriterIncremental: true };

  function showToast(msg) {
    toast.textContent = msg;
    toast.style.display = 'block';
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toast.style.display = 'none', 1600);
  }

  textEl.addEventListener('mousedown', () => { if (window.LunaAnim && window.LunaAnim.stop) window.LunaAnim.stop(true); });

  let dragging = false, sx = 0, sy = 0;
  document.getElementById('drag').addEventListener('mousedown', e => { dragging = true; sx = e.screenX; sy = e.screenY; send({ action: 'drag_start' }); e.preventDefault(); });
  window.addEventListener('mousemove', e => { if (dragging) send({ action: 'drag_move', dx: e.screenX - sx, dy: e.screenY - sy }); });
  window.addEventListener('mouseup', () => { if (!dragging) return; dragging = false; send({ action: 'drag_end' }); });

  document.getElementById('pal').onclick = () => send({ action: 'open_palette' });
  document.getElementById('wb').onclick = () => send({ action: 'open_wb' });
  document.getElementById('magpie').onclick = () => send({ action: 'toggle_magpie' });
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
    if (e.key === 'PageUp' || (e.key === 'ArrowUp' && !currentSel())) { e.preventDefault(); send({ action: 'wheel', delta: 1 }); }
    if (e.key === 'PageDown' || (e.key === 'ArrowDown' && !currentSel())) { e.preventDefault(); send({ action: 'wheel', delta: -1 }); }
    if (e.key === 'End') { e.preventDefault(); send({ action: 'latest_line' }); }
    if (e.key === ' ') { e.preventDefault(); send({ action: 'skip_anim' }); }
  });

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
      if (window.LunaAnim && typeof window.LunaAnim.renderLine === 'function') {
        window.LunaAnim.renderLine(speakerEl, textEl, { speaker: e.data.speaker || '', text: e.data.text || '' }, cfg);
      } else {
        const sp = (e.data.speaker || '').trim();
        speakerEl.textContent = sp;
        speakerEl.style.display = sp ? 'inline-block' : 'none';
        if (window.LunaAnim && typeof window.LunaAnim.render === 'function') {
          window.LunaAnim.render(textEl, e.data.text || '', cfg);
        } else {
          textEl.textContent = e.data.text || '';
        }
      }
    } else if (e.data.type === 'skip_anim') {
      if (window.LunaAnim && window.LunaAnim.stop) window.LunaAnim.stop(true);
    } else if (e.data.type === 'passthrough') {
      document.body.classList.toggle('passthrough', !!e.data.enabled);
    } else if (e.data.type === 'style') {
      styleCfg = Object.assign(styleCfg, e.data);
      const ff = (e.data.fontFamily || '').trim();
      const safeFf = ff.replace(/['\x22\\]/g, '');
      const stack = safeFf ? `'${safeFf}', 'Yu Gothic UI', 'Meiryo', 'Noto Sans JP', sans-serif` : `'Yu Gothic UI', 'Meiryo', 'Noto Sans JP', sans-serif`;
      document.body.style.fontFamily = stack;
      textEl.style.fontFamily = stack;
      speakerEl.style.fontFamily = stack;
      textEl.style.fontSize = e.data.fontSize + 'px';
      textEl.style.fontWeight = String(e.data.fontWeight || 700);
      textEl.style.lineHeight = String(e.data.lineHeight || 1.38);
      textEl.style.color = e.data.textColor || '#FFFFFF';
      textEl.style.webkitTextStroke = e.data.strokeWidth + 'px ' + (e.data.strokeColor || '#000000');
      textEl.style.textShadow = e.data.textShadow ? '0 2px 6px rgba(0,0,0,0.85)' : 'none';
      textEl.style.maxWidth = e.data.maxWidth + 'px';
      speakerEl.style.fontSize = Math.max(12, Math.round(e.data.fontSize * 0.54)) + 'px';
      speakerEl.style.color = e.data.speakerColor || '#FFFFFF';
      if (e.data.speakerBgColor) speakerEl.style.background = e.data.speakerBgColor;
      textEl.style.background = `rgba(30,31,34,${e.data.bgOpacity})`;
      textEl.style.borderColor = e.data.bgOpacity > 0.05 ? 'rgba(255,255,255,0.08)' : 'transparent';
      document.body.classList.toggle('autohide', !!e.data.autoHideBar);
    } else if (e.data.type === 'toast') {
      showToast(e.data.msg);
    }
  });
</script>
</body></html>";

        public const string DefaultAnimJs = @"// LunaShell 悬浮窗表现层打字机动画脚本（保存后自动热重载）
window.LunaAnim = {
  _timer: null,
  _lastText: '',
  _activeFullText: '',
  _textEl: null,

  stop(finishNow) {
    if (this._timer) {
      clearTimeout(this._timer);
      this._timer = null;
    }
    if (finishNow && this._textEl) {
      this._textEl.querySelectorAll('span.tw-ch.tw-wait').forEach(sp => {
        sp.classList.remove('tw-wait');
        sp.classList.add('tw-show');
      });
    }
  },

  renderLine(speakerEl, textEl, payload, cfg) {
    const sp = (payload && payload.speaker ? String(payload.speaker) : '').trim();
    if (sp) {
      speakerEl.textContent = sp;
      speakerEl.style.display = 'inline-block';
    } else {
      speakerEl.textContent = '';
      speakerEl.style.display = 'none';
    }
    this.render(textEl, payload && payload.text ? String(payload.text) : '', cfg);
  },

  render(textEl, rawText, cfg) {
    this._textEl = textEl;
    const text = typeof rawText === 'string' ? rawText : '';
    const prev = this._lastText;
    this._lastText = text;
    this._activeFullText = text;
    this.stop(false);

    if (!cfg || !cfg.typewriterEnabled || (Number(cfg.typewriterSpeedMs) || 0) <= 0 || !text) {
      textEl.textContent = text;
      return;
    }

    let startIdx = 0;
    if (cfg.typewriterIncremental && prev && text.startsWith(prev) && text.length > prev.length) {
      startIdx = prev.length;
    }
    if (startIdx >= text.length) {
      textEl.textContent = text;
      return;
    }

    const frag = document.createDocumentFragment();
    const waitSpans = [];
    const chars = Array.from(text);
    const startCharIdx = startIdx > 0 ? Array.from(text.slice(0, startIdx)).length : 0;

    for (let i = 0; i < chars.length; i++) {
      const ch = chars[i];
      const sp = document.createElement('span');
      sp.className = 'tw-ch ' + (i < startCharIdx ? 'tw-show' : 'tw-wait') + (cfg.typewriterFade ? ' tw-fade' : '');
      sp.textContent = ch;
      frag.appendChild(sp);
      if (i >= startCharIdx) waitSpans.push({ sp, ch });
    }

    textEl.textContent = '';
    textEl.appendChild(frag);
    if (waitSpans.length === 0) return;

    let idx = 0;
    const baseMs = Math.max(1, Number(cfg.typewriterSpeedMs) || 22);
    const step = () => {
      if (this._activeFullText !== text) return;
      if (idx >= waitSpans.length) {
        this._timer = null;
        return;
      }
      const item = waitSpans[idx++];
      item.sp.classList.remove('tw-wait');
      item.sp.classList.add('tw-show');

      let delay = baseMs;
      if (/\s/.test(item.ch)) delay = 0;
      else if (/[。！？…!?]/.test(item.ch)) delay = Math.round(baseMs * 2.2);
      else if (/[、，,]/.test(item.ch)) delay = Math.round(baseMs * 1.4);

      this._timer = setTimeout(step, delay);
    };
    this._timer = setTimeout(step, 0);
  }
};";

        public OverlayWindow()
        {
            InitializeComponent();
            Topmost = SharedWebViewEnv.Config.Topmost;
            RestorePositionSafe();
            Loaded += async (_, __) => await InitAsync();
        }

        private static void EnsureDefaultAnimScript()
        {
            if (!File.Exists(AnimScriptPath))
                File.WriteAllText(AnimScriptPath, DefaultAnimJs, new UTF8Encoding(false));
        }

        private async Task LoadAnimScriptAsync(bool notify)
        {
            try
            {
                EnsureDefaultAnimScript();
                if (OverlayView.CoreWebView2 == null) return;
                string js = File.ReadAllText(AnimScriptPath, new UTF8Encoding(false));
                var res = await OverlayView.CoreWebView2.ExecuteScriptWithResultAsync(js);
                if (!res.Succeeded)
                {
                    AppLog.Write($"[overlay_anim.js] {res.Exception?.Message ?? "Script error"}");
                    if (notify) ShowToast("overlay_anim.js 语法错误");
                    return;
                }
                if (notify) ShowToast("已热重载 overlay_anim.js");
            }
            catch (Exception ex) { AppLog.Write($"[overlay_anim.js] {ex.Message}"); }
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
            Topmost = c.Topmost || (_magpieScalingActive && c.MagpieKeepOverlayAbove);
            PostJson(new
            {
                type = "style",
                fontFamily = c.FontFamily,
                fontWeight = c.FontWeight,
                textColor = c.TextColor,
                strokeColor = c.StrokeColor,
                speakerColor = c.SpeakerColor,
                speakerBgColor = c.SpeakerBgColor,
                lineHeight = c.LineHeight,
                textShadow = c.TextShadow,
                fontSize = c.FontSize,
                strokeWidth = c.StrokeWidth,
                maxWidth = c.MaxWidth,
                bgOpacity = c.BgOpacity,
                autoHideBar = c.AutoHideToolbar,
                typewriterEnabled = c.TypewriterEnabled,
                typewriterSpeedMs = c.TypewriterSpeedMs,
                typewriterFade = c.TypewriterFade,
                typewriterIncremental = c.TypewriterIncremental
            });
            SyncMagpieZOrderTick();
        }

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
            Reg("screenshot", () => { Win32.SendAltShiftS(); ShowToast("已发送截图热键"); }, "截图");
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

        private void ToggleMagpieScaling()
        {
            _ = TriggerMagpieInternalAsync();
        }

        private async Task TriggerMagpieInternalAsync()
        {
            bool ok = await Win32.TriggerMagpieAsync(_gameHwnd, msg => Dispatcher.BeginInvoke(() => AppLog.Write(msg)));
            if (!ok)
                Dispatcher.BeginInvoke(() => ShowToast("未找到 Magpie，请在设置中心配置路径"));
            else
                Dispatcher.BeginInvoke(() =>
                {
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                        Win32.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
                });
        }

        private IntPtr OverlayWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_NOACTIVATE = 3;

            if (msg == WM_MOUSEACTIVATE && _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }

            if (Win32.WM_MAGPIE_SCALINGCHANGED != 0 && (uint)msg == Win32.WM_MAGPIE_SCALINGCHANGED)
            {
                int state = wParam.ToInt32();
                if (state == 1 || state == 2 || state == 3)
                {
                    _magpieScalingActive = true;
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                    {
                        Topmost = true;
                        Win32.SetNoActivate(hwnd, true);
                        Win32.EnsureTopmostNoActivate(hwnd);
                        _ = Task.Delay(90).ContinueWith(_ => Dispatcher.BeginInvoke(() =>
                        {
                            if (!_exiting && IsVisible && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                                Win32.EnsureTopmostNoActivate(hwnd);
                        }));
                    }
                }
                else if (state == 0)
                {
                    _magpieScalingActive = false;
                    Win32.SetNoActivate(hwnd, false);
                    Topmost = SharedWebViewEnv.Config.Topmost;
                }
            }
            return IntPtr.Zero;
        }

        private void SyncMagpieZOrderTick()
        {
            if (_exiting || !IsVisible) return;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            bool scalingNow = Win32.IsMagpieScaling();
            if (scalingNow && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                if (!_magpieScalingActive)
                {
                    _magpieScalingActive = true;
                    Topmost = true;
                    Win32.SetNoActivate(hwnd, true);
                }
                Win32.EnsureTopmostNoActivate(hwnd);
            }
            else if (_magpieScalingActive)
            {
                _magpieScalingActive = false;
                Win32.SetNoActivate(hwnd, false);
                Topmost = SharedWebViewEnv.Config.Topmost;
            }
        }

        private void ToggleOverlay()
        {
            if (IsVisible) Hide(); else { Show(); Activate(); }
        }

        private void ToggleClickThrough()
        {
            _clickThrough = !_clickThrough;
            var hwnd = new WindowInteropHelper(this).Handle;
            Win32.SetClickThrough(hwnd, _clickThrough);
            PostJson(new { type = "passthrough", enabled = _clickThrough });
            ShowToast(_clickThrough ? "已开启鼠标穿透" : "已关闭鼠标穿透");
        }

        private void TogglePauseHook()
        {
            _hookPaused = !_hookPaused;
            ShowToast(_hookPaused ? "已暂停 Hook 捕获" : "已恢复 Hook 捕获");
        }

        private void SkipAnimation() => PostJson(new { type = "skip_anim" });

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
            try
            {
                Clipboard.SetText(_currentText);
                ShowToast("已复制当前台词");
            }
            catch { }
        }

        private void CopyFullLine()
        {
            if (string.IsNullOrEmpty(_currentText)) return;
            try
            {
                string full = string.IsNullOrEmpty(_currentSpeaker) ? _currentText : $"{_currentSpeaker}: {_currentText}";
                Clipboard.SetText(full);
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

        private void LookupCurrentLine()
        {
            if (!string.IsNullOrWhiteSpace(_currentText))
                _ = DoLookupAsync(_currentText);
            else
                _ = DoLookupAsync("");
        }

        private void ReprocessLastLine()
        {
            if (string.IsNullOrEmpty(_lastRawText)) { ShowToast("尚无已捕获的裸文本"); return; }
            var res = TextScriptEngine.Process(_lastGameRecord, _lastRawText, _lastHookName, _lastHookCode, _lastGameRecord?.ExeName ?? "", _lastSpeakerHint);
            if (res.drop)
            {
                ShowToast("脚本返回 drop: true");
                return;
            }
            string sp = (res.speaker ?? "").Trim();
            string tx = (res.text ?? "").Trim();
            if (!string.IsNullOrEmpty(tx))
            {
                PushTextToOverlay(sp, tx);
                ShowToast("已用最新脚本重处理");
            }
        }

        private void EditCurrentGameScript()
        {
            _wbWin.OpenScriptsPageWithRaw(_lastGameRecord, _lastRawText, _lastHookCode, _lastHookName);
        }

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

        private void ClearOverlayText()
        {
            PushTextToOverlay("", "");
        }

        private void LookupClipboardOrCurrent()
        {
            string w = "";
            try { if (Clipboard.ContainsText()) w = (Clipboard.GetText() ?? "").Trim(); } catch { }
            if (string.IsNullOrEmpty(w)) w = _currentText;
            _ = DoLookupAsync(w);
        }

        private void PushTextToOverlay(string speaker, string text, string badge = "")
        {
            _currentSpeaker = speaker ?? "";
            _currentText = text ?? "";
            PostJson(new { type = "text", speaker = _currentSpeaker, text = _currentText, badge });
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && Win32.IsMagpieScaling())
                Win32.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
        }

        private async Task DoLookupAsync(string word)
        {
            word = (word ?? "").Trim();
            _wasMagpieScalingBeforeLookup = Win32.IsMagpieScaling();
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
            new PaletteCommand { Icon = "🎮", Title = "游戏库（转区启动 / VNDB / 封面）", Subtitle = "管理游戏与专属文本脚本", Shortcut = SharedWebViewEnv.GetHotkey("open_workbench"), Keywords = "game library vndb le launch", Run = () => _wbWin.SwitchPage("games") },
            new PaletteCommand { Icon = "🔌", Title = "Hook 工作台（附加游戏 / 线程）", Subtitle = "管理进程注入与 HookCode", Keywords = "hook attach game", Run = () => _wbWin.SwitchPage("hook") },
            new PaletteCommand { Icon = "📜", Title = "台词数据库 (SQLite Backlog)", Subtitle = "搜索 / 导出 / 回看历史句", Keywords = "history backlog log db sqlite", Run = () => _wbWin.SwitchPage("history") },
            new PaletteCommand { Icon = "⛶", Title = "用 Magpie 缩放 / 切换全屏游戏", Subtitle = "启动 Magpie 并对游戏窗口触发缩放", Shortcut = SharedWebViewEnv.GetHotkey("toggle_magpie"), Keywords = "magpie scale fullscreen", Run = ToggleMagpieScaling },
            new PaletteCommand { Icon = "📖", Title = "打开零AI分屏查词浏览器", Subtitle = "Yomitan + Google纯网页", Shortcut = SharedWebViewEnv.GetHotkey("toggle_dict"), Keywords = "dict browser search yomitan", Run = () => _ = DoLookupAsync("") },
            new PaletteCommand { Icon = "⚙", Title = "打开设置中心（外观/动画/LE/快捷键）", Subtitle = "自定义全局快捷键与转区启动器", Keywords = "settings config font hotkey le", Run = () => _wbWin.SwitchPage("settings") },
            new PaletteCommand { Icon = "◫", Title = "显示 / 隐藏悬浮原文窗", Subtitle = "切换游戏内悬浮显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_overlay"), Keywords = "overlay toggle hide show", Run = ToggleOverlay },
            new PaletteCommand { Icon = "➡", Title = "切换悬浮窗鼠标穿透", Subtitle = "防止误点悬浮窗遮挡游戏操作", Shortcut = SharedWebViewEnv.GetHotkey("toggle_passthrough"), Keywords = "passthrough click through", Run = ToggleClickThrough },
            new PaletteCommand { Icon = "⏯", Title = "暂停 / 恢复 Hook 捕获", Subtitle = "临时冻结当前台词显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_pause_hook"), Keywords = "pause resume hook", Run = TogglePauseHook },
            new PaletteCommand { Icon = "📷", Title = "截图", Subtitle = "发送自定义截图快捷键", Shortcut = SharedWebViewEnv.GetHotkey("screenshot"), Keywords = "screenshot shot", Run = Win32.SendAltShiftS },
            new PaletteCommand { Icon = "⧉", Title = "复制当前台词", Subtitle = "复制最终台词到剪贴板", Shortcut = SharedWebViewEnv.GetHotkey("copy_line"), Keywords = "copy", Run = CopyCurrentLine },
            new PaletteCommand { Icon = "🔁", Title = "重跑当前句文本脚本", Subtitle = "用当前游戏 JS 脚本重新处理最近裸文本", Shortcut = SharedWebViewEnv.GetHotkey("reprocess_line"), Keywords = "reprocess script test", Run = ReprocessLastLine },
            new PaletteCommand { Icon = "🧩", Title = "打开文本脚本编辑器与沙盒", Subtitle = "针对当前游戏编辑并测试裸文本处理脚本", Shortcut = SharedWebViewEnv.GetHotkey("edit_game_script"), Keywords = "script js edit sandbox", Run = EditCurrentGameScript },
            new PaletteCommand { Icon = "⏮", Title = "回到最新台词", Subtitle = "退出历史回看状态", Shortcut = SharedWebViewEnv.GetHotkey("latest_line"), Keywords = "latest reset backlog", Run = JumpToLatestLine },
            new PaletteCommand { Icon = "📌", Title = "切换悬浮窗置顶", Subtitle = "开关 Topmost", Shortcut = SharedWebViewEnv.GetHotkey("toggle_topmost"), Keywords = "topmost pin", Run = ToggleTopmost },
            new PaletteCommand { Icon = "⌖", Title = "重置悬浮窗位置", Subtitle = "将悬浮窗移回主屏底部居中", Keywords = "reset position move", Run = ResetPosition },
            new PaletteCommand { Icon = "⏻", Title = "退出 LunaShell", Subtitle = "断开 Hook 并干净退出", Keywords = "exit quit close", Run = ExitApp },
        };

        private async Task InitAsync()
        {
            AppLog.Write("LunaShell Workbench v2 启动中...");
            GameDb.Init();
            TextScriptEngine.StartWatcher();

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
            _history.LoadFromDb();
            _palette = new CommandPaletteWindow(BuildCommands(), w => _ = DoLookupAsync(w));
            _dictWin = new DictBrowserWindow(() => _palette.Open());
            _dictWin.OnReturnedToGame += () =>
            {
                if (_wasMagpieScalingBeforeLookup && SharedWebViewEnv.Config.MagpieRestoreOnBack && !Win32.IsMagpieScaling())
                {
                    _wasMagpieScalingBeforeLookup = false;
                    _ = Task.Delay(180).ContinueWith(_ => Win32.TriggerMagpieAsync(_gameHwnd));
                }
                else
                {
                    _wasMagpieScalingBeforeLookup = false;
                }
            };
            _hook = new HookManager();

            _wbWin = new WorkbenchWindow(
                _hook, _history,
                (rawText, hookName, hookCode, game, hwnd, speakerHint) =>
                {
                    if (hwnd != 0) _gameHwnd = hwnd;
                    _lastRawText = rawText ?? "";
                    _lastHookName = hookName ?? "";
                    _lastHookCode = hookCode ?? "";
                    _lastSpeakerHint = speakerHint ?? "";
                    _lastGameRecord = game;
                    if (_hookPaused) return null;

                    var res = TextScriptEngine.Process(game, rawText, hookName, hookCode, game?.ExeName ?? "", speakerHint);
                    if (res.drop) return null;

                    string sp = (res.speaker ?? "").Trim();
                    string tx = (res.text ?? "").Trim();
                    if (string.IsNullOrEmpty(tx)) return null;
                    if (_history.IsDuplicateLatest(sp, tx)) return null;

                    _history.AddProcessed(game?.Id ?? 0, game?.Title ?? "", sp, tx, rawText, hookCode, hookName);
                    PushTextToOverlay(sp, tx);
                    return (sp, tx);
                },
                (hwnd, game) =>
                {
                    if (hwnd != 0) _gameHwnd = hwnd;
                },
                (sp, tx) => PushTextToOverlay(sp, tx),
                ApplyStyleToOverlay,
                ToggleOverlay,
                () => _palette.Open(),
                w => _ = DoLookupAsync(w),
                ResetPosition,
                () => _ = _dictWin.PromptLoadYomitanAsync(),
                ApplyGlobalHotkeys,
                () => _dictWin.IsYomitanReady,
                ExitApp,
                () => _ = LoadAnimScriptAsync(true),
                () => (_lastRawText, _lastHookName, _lastHookCode, _lastGameRecord)
            );

            _dictWin.OnYomitanChanged += () => Dispatcher.BeginInvoke(() => _wbWin?.UpdateStatusBar());
            _wbWin.UpdateStatusBar();

            _tray = new TrayIconHelper(
                () => Dispatcher.Invoke(() => { _wbWin.Show(); _wbWin.Activate(); }),
                () => Dispatcher.Invoke(ToggleOverlay),
                () => Dispatcher.Invoke(() => _palette.Open()),
                () => Dispatcher.Invoke(() => _ = DoLookupAsync("")),
                () => Dispatcher.Invoke(() => _wbWin.SwitchPage("settings")),
                () => Dispatcher.Invoke(ResetPosition),
                Win32.SendAltShiftS,
                () => Dispatcher.Invoke(ExitApp)
            );

            _hotkeys = new GlobalHotkeyHelper();
            _hotkeys.Attach(this);
            ApplyGlobalHotkeys();

            var overlayHwnd = new WindowInteropHelper(this).EnsureHandle();
            Win32.AllowMagpieMessages(overlayHwnd);
            _overlaySource = HwndSource.FromHwnd(overlayHwnd);
            _overlaySource?.AddHook(OverlayWndProc);
            _magpieWatchTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _magpieWatchTimer.Tick += (_, __) => SyncMagpieZOrderTick();
            _magpieWatchTimer.Start();

            _hook.InitHost64();
            if (SharedWebViewEnv.Config.ShowWorkbenchOnStart)
            {
                _wbWin.Show();
                _wbWin.Activate();
            }
            AppLog.Write("LunaShell v2 就绪。");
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
            try { _magpieWatchTimer?.Stop(); _overlaySource?.RemoveHook(OverlayWndProc); } catch { }
            try { TextScriptEngine.StopWatcher(); } catch { }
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
                    case "toggle_magpie": ToggleMagpieScaling(); break;
                    case "screenshot": Win32.SendAltShiftS(); ShowToast("已发送截图热键"); break;
                    case "open_dict": _ = DoLookupAsync(""); break;
                    case "copy_line": CopyCurrentLine(); break;
                    case "wheel": StepBacklog(root.GetProperty("delta").GetInt32()); break;
                    case "latest_line": JumpToLatestLine(); break;
                    case "skip_anim": SkipAnimation(); break;
                    case "lookup": _ = DoLookupAsync(root.GetProperty("word").GetString() ?? ""); break;
                    case "exit": ExitApp(); break;
                }
            }
            catch { }
        }
    }
}