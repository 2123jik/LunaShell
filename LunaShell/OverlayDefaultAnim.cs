namespace LunaShell
{
    public static class OverlayDefaultAnim
    {
        public const string Js = @"// LunaShell 悬浮窗表现层打字机动画脚本（保存后自动热重载）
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
    const tx = payload && payload.text ? String(payload.text) : '';
    if (sp) {
      speakerEl.textContent = sp;
      speakerEl.style.display = 'inline';
      speakerEl.classList.toggle('has-sep', !/^[「『（(【\[]/.test(tx.trimStart()) && tx.length > 0);
    } else {
      speakerEl.textContent = '';
      speakerEl.style.display = 'none';
      speakerEl.classList.remove('has-sep');
    }
    this.render(textEl, tx, cfg);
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
    }
}