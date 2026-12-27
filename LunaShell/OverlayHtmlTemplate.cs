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
  body { margin: 0; padding: 0; width: max-content; min-width: 100%; background: transparent; overflow: hidden; font-family: 'Yu Gothic UI', 'Meiryo', 'Noto Sans JP', sans-serif; }
  #root { display: inline-flex; width: max-content; align-items: flex-start; gap: 5px; padding: 3px; position: relative; }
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
      const screenCap = Math.max(320, (window.screen && window.screen.availWidth ? window.screen.availWidth : 1920) - 80);
      textEl.style.maxWidth = Math.min(Number(e.data.maxWidth) || 960, screenCap) + 'px';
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
    }
}