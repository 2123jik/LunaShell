namespace LunaShell
{
    internal static class OverlayHtmlTemplate
    {
        public const string Html = @"
<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>
  * { box-sizing: border-box; }
  html { margin: 0; padding: 0; background: transparent; overflow: hidden; }
  body {
    margin: 0; padding: 0; width: max-content; min-width: 100%;
    background: transparent; overflow: hidden;
    font-family: 'Yu Gothic UI', 'Meiryo', 'Noto Sans JP', sans-serif;
    -webkit-font-smoothing: antialiased;
    text-rendering: optimizeLegibility;
    font-kerning: normal;
  }
  #root { display: inline-flex; width: max-content; align-items: flex-start; gap: 6px; padding: 4px; position: relative; }
  #bar {
    display: flex; flex-direction: column; gap: 1px; width: 24px; padding: 2px;
    background: rgba(24, 25, 29, 0.78);
    backdrop-filter: blur(10px);
    border: 1px solid rgba(255,255,255,0.10);
    border-radius: 7px; flex-shrink: 0; user-select: none; cursor: move;
    transition: opacity 0.16s ease;
  }
  body.autohide #bar { opacity: 0.12; }
  body.autohide #root:hover #bar { opacity: 1; }
  body.passthrough #bar { opacity: 0.18; }
  .btn { width: 18px; height: 18px; display: flex; align-items: center; justify-content: center; font-size: 11px; color: #dfe1e5; border-radius: 4px; cursor: pointer; }
  .btn:hover { background: rgba(255,255,255,0.14); color: #fff; }
  #drag { cursor: move; }
  #close:hover { background: rgba(201,79,79,0.9); color: #fff; }
  #text-wrap { position: relative; }
  #text-box {
    display: inline-block; min-width: 140px; max-width: 960px; padding: 7px 15px 8px;
    border-radius: 8px;
    background: rgba(24, 25, 29, 0.78);
    backdrop-filter: blur(12px) saturate(1.15);
    border: 1px solid rgba(255,255,255,0.08);
    color: #FFFFFF;
    font-size: 28px;
    font-weight: 700;
    line-height: 1.42;
    letter-spacing: 0.015em;
    font-feature-settings: 'palt' 1;
    line-break: strict;
    overflow-wrap: anywhere;
    text-wrap: pretty;
    white-space: pre-wrap;
    -webkit-text-stroke: 1.2px #000;
    paint-order: stroke fill;
    text-shadow: 0 1px 2px rgba(0,0,0,0.92), 0 2px 10px rgba(0,0,0,0.52);
    user-select: text;
  }
  #speaker {
    display: none;
    color: inherit;
    font-size: inherit;
    font-weight: inherit;
    line-height: inherit;
    background: transparent;
    border: none;
    padding: 0;
    margin: 0;
  }
  #speaker.has-sep {
    padding-right: 0.42em;
    margin-right: 0.42em;
    border-right: 1.5px solid rgba(255,255,255,0.34);
  }
  #text {
    color: inherit;
    font-size: inherit;
    font-weight: inherit;
    line-height: inherit;
  }
  #hist-badge {
    display: none; position: absolute; right: 7px; top: 5px;
    padding: 1px 6px; font-size: 10px; border-radius: 4px;
    background: rgba(255,255,255,0.16); color: #fff; pointer-events: none;
    backdrop-filter: blur(6px);
  }
  #toast {
    display: none; position: absolute; left: 10px; bottom: -22px;
    padding: 2px 8px; font-size: 11px; border-radius: 4px;
    background: rgba(28,30,34,0.92); border: 1px solid rgba(255,255,255,0.22); color: #f2f3f5;
    pointer-events: none; white-space: nowrap;
  }
  .tw-ch { transition: none; }
  .tw-ch.tw-fade { transition: opacity 0.13s ease-out; }
  .tw-ch.tw-wait { opacity: 0; }
  .tw-ch.tw-show { opacity: 1; }
</style></head>
<body>
<div id='root'>
  <div id='bar'>
    <div id='drag' class='btn' title='拖动悬浮窗（也可 Alt+左键 拖动字幕）'>⠿</div>
    <div id='pal' class='btn' title='命令面板'>⌘</div>
    <div id='wb' class='btn' title='工作台 (游戏库/Hook/台词库/设置)'>▤</div>
    <div id='magpie' class='btn' title='Magpie 缩放游戏'>⛶</div>
    <div id='shot' class='btn' title='截图'>📷</div>
    <div id='dict' class='btn' title='查词浏览器'>📖</div>
    <div id='copy' class='btn' title='复制当前台词'>⧉</div>
    <div id='close' class='btn' title='隐藏悬浮窗（退出请点托盘或工作台）'>✕</div>
  </div>
  <div id='text-wrap'>
    <div id='text-box'><span id='speaker'></span><span id='text'>LunaShell 已就绪 · 点 ▤ 启动或附加游戏</span></div>
    <div id='hist-badge'></div>
    <div id='toast'></div>
  </div>
</div>
<script>
  const send = obj => window.chrome.webview.postMessage(obj);
  const textBox = document.getElementById('text-box');
  const speakerEl = document.getElementById('speaker');
  const textEl = document.getElementById('text');
  const rootEl = document.getElementById('root');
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

  function applyInlineSpeaker(sp, tx) {
    sp = (sp || '').trim();
    tx = (tx || '').trimStart();
    if (!sp) {
      speakerEl.textContent = '';
      speakerEl.style.display = 'none';
      speakerEl.classList.remove('has-sep');
      return;
    }
    speakerEl.textContent = sp;
    speakerEl.style.display = 'inline';
    const startsWithBracket = /^[「『（(【\[]/.test(tx);
    speakerEl.classList.toggle('has-sep', !startsWithBracket && tx.length > 0);
  }

  function startNativeDrag(e) {
    if (e.button !== 0) return;
    e.preventDefault();
    send({ action: 'drag_start' });
  }
  document.getElementById('drag').addEventListener('mousedown', startNativeDrag);
  document.getElementById('bar').addEventListener('mousedown', e => {
    if (e.target.id === 'bar') startNativeDrag(e);
  });
  textBox.addEventListener('mousedown', e => {
    if (e.altKey && e.button === 0) { startNativeDrag(e); return; }
    if (window.LunaAnim && window.LunaAnim.stop) window.LunaAnim.stop(true);
  });

  document.getElementById('pal').onclick = () => send({ action: 'open_palette' });
  document.getElementById('wb').onclick = () => send({ action: 'open_wb' });
  document.getElementById('magpie').onclick = () => send({ action: 'toggle_magpie' });
  document.getElementById('shot').onclick = () => send({ action: 'screenshot' });
  document.getElementById('dict').onclick = () => send({ action: 'open_dict' });
  document.getElementById('copy').onclick = () => send({ action: 'copy_line' });
  document.getElementById('close').onclick = () => send({ action: 'hide_overlay' });

  const currentSel = () => (window.getSelection()?.toString() || '').trim();
  let lastCopyLookupAt = 0;
  function lookupSelectionOnCopy() {
    const sel = currentSel();
    if (!sel) return;
    const now = Date.now();
    if (now - lastCopyLookupAt < 180) return;
    lastCopyLookupAt = now;
    send({ action: 'lookup', word: sel });
  }
  document.addEventListener('copy', () => setTimeout(lookupSelectionOnCopy, 0));
  document.addEventListener('keydown', e => {
    if (e.ctrlKey && !e.altKey && !e.shiftKey && e.key.toLowerCase() === 'c') {
      if (currentSel()) setTimeout(lookupSelectionOnCopy, 30);
    }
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
      const isHist = !!e.data.badge;
      if (isHist) { badge.textContent = e.data.badge; badge.style.display = 'block'; }
      else { badge.style.display = 'none'; }
      const sp = e.data.speaker || '';
      const tx = e.data.text || '';
      const cfg = isHist ? Object.assign({}, styleCfg, { typewriterEnabled: false }) : styleCfg;
      if (window.LunaAnim && typeof window.LunaAnim.renderLine === 'function') {
        window.LunaAnim.renderLine(speakerEl, textEl, { speaker: sp, text: tx }, cfg);
      } else if (window.LunaAnim && typeof window.LunaAnim.render === 'function') {
        window.LunaAnim.render(textEl, tx, cfg);
      } else {
        textEl.textContent = tx;
      }
      // 统一收口同行白字人名样式（兼容磁盘上旧的 overlay_anim.js）
      applyInlineSpeaker(sp, tx);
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
      textBox.style.fontFamily = stack;
      textBox.style.fontSize = e.data.fontSize + 'px';
      textBox.style.fontWeight = String(e.data.fontWeight || 700);
      textBox.style.lineHeight = String(e.data.lineHeight || 1.42);
      textBox.style.color = e.data.textColor || '#FFFFFF';
      textBox.style.webkitTextStroke = e.data.strokeWidth + 'px ' + (e.data.strokeColor || '#000000');
      textBox.style.textShadow = e.data.textShadow ? '0 1px 2px rgba(0,0,0,0.92), 0 2px 10px rgba(0,0,0,0.52)' : 'none';
      const screenCap = Math.max(320, (window.screen && window.screen.availWidth ? window.screen.availWidth : 1920) - 80);
      textBox.style.maxWidth = Math.min(Number(e.data.maxWidth) || 960, screenCap) + 'px';
      const op = Number(e.data.bgOpacity);
      textBox.style.background = `rgba(24,25,29,${op})`;
      textBox.style.borderColor = op > 0.05 ? 'rgba(255,255,255,0.08)' : 'transparent';
      textBox.style.backdropFilter = op > 0.05 ? 'blur(12px) saturate(1.15)' : 'none';
      document.body.classList.toggle('autohide', !!e.data.autoHideBar);
    } else if (e.data.type === 'toast') {
      showToast(e.data.msg);
    }
  });
</script>
</body></html>";
    }
}