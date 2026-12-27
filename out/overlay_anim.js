// LunaShell Overlay Text Preprocessor & Typewriter Animation
// Edit and save this file anytime - LunaShell hot-reloads it automatically.
window.LunaAnim = {
  // 1. Text cleanup / post-processing for imperfect LunaHook output
  transformText(rawText, prevText, cfg) {
    if (typeof rawText !== 'string') return '';
    let s = rawText.replace(/\r\n/g, '\n').replace(/\r/g, '\n');
    // Example: fix duplicated spaces or unwanted control characters
    // s = s.replace(/\u3000+/g, ' ');
    return s;
  },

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
      const waits = this._textEl.querySelectorAll('span.tw-ch.tw-wait');
      waits.forEach(sp => {
        sp.classList.remove('tw-wait');
        sp.classList.add('tw-show');
      });
    }
  },

  // 2. Typewriter animation (pre-laid-out spans + opacity reveal -> zero window resize jitter)
  render(textEl, rawText, cfg) {
    this._textEl = textEl;
    const text = this.transformText(rawText, this._lastText, cfg);
    const prev = this._lastText;
    this._lastText = text;
    this._activeFullText = text;

    this.stop(false);

    if (!cfg || !cfg.typewriterEnabled || (Number(cfg.typewriterSpeedMs) || 0) <= 0 || !text) {
      textEl.textContent = text;
      return;
    }

    // Continue smoothly from common prefix when LunaHook flushes incrementally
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
      else if (/[\u3002\uff01\uff1f\u2026!?]/.test(item.ch)) delay = Math.round(baseMs * 2.2);
      else if (/[\u3001\uff0c,]/.test(item.ch)) delay = Math.round(baseMs * 1.4);

      this._timer = setTimeout(step, delay);
    };

    this._timer = setTimeout(step, 0);
  }
};