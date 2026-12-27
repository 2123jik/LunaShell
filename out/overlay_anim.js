// LunaShell 悬浮窗表现层打字机动画脚本（保存后自动热重载）
if (window.LunaAnim && typeof window.LunaAnim.stop === 'function') {
  window.LunaAnim.stop(true);
}

window.LunaAnim = {
  _timer: null,
  _lastText: '',
  _activeFullText: '',
  _textEl: null,
  _waitQueue: [],
  _queueIdx: 0,
  _cfg: null,
  _segmenter: typeof Intl !== 'undefined' && Intl.Segmenter
    ? new Intl.Segmenter(undefined, { granularity: 'grapheme' })
    : null,

  _splitGraphemes(str) {
    if (!str) return [];
    if (this._segmenter) {
      const out = [];
      for (const s of this._segmenter.segment(str)) out.push(s.segment);
      return out;
    }
    return Array.from(str);
  },

  _clearTimer() {
    if (this._timer) {
      clearTimeout(this._timer);
      this._timer = null;
    }
  },

  stop(finishNow) {
    this._clearTimer();
    if (finishNow) {
      while (this._queueIdx < this._waitQueue.length) {
        const sp = this._waitQueue[this._queueIdx++].sp;
        if (sp) {
          sp.classList.remove('tw-wait');
          sp.classList.add('tw-show');
        }
      }
      if (this._textEl) {
        this._textEl.querySelectorAll('span.tw-ch.tw-wait').forEach(sp => {
          sp.classList.remove('tw-wait');
          sp.classList.add('tw-show');
        });
      }
      this._waitQueue = [];
      this._queueIdx = 0;
    }
  },

  renderLine(speakerEl, textEl, payload, cfg) {
    if (speakerEl) {
      const sp = payload && payload.speaker != null ? String(payload.speaker).trim() : '';
      if (sp) {
        speakerEl.textContent = sp;
        speakerEl.style.display = 'inline-block';
      } else {
        speakerEl.textContent = '';
        speakerEl.style.display = 'none';
      }
    }
    const text = payload && payload.text != null ? String(payload.text) : '';
    this.render(textEl, text, cfg);
  },

  _appendChars(chars, fade) {
    const frag = document.createDocumentFragment();
    for (let i = 0; i < chars.length; i++) {
      const ch = chars[i];
      if (ch === '\r\n' || ch === '\n') {
        frag.appendChild(document.createElement('br'));
        this._waitQueue.push({ sp: null, ch: '\n' });
        continue;
      }
      const sp = document.createElement('span');
      sp.className = 'tw-ch tw-wait' + (fade ? ' tw-fade' : '');
      sp.textContent = ch;
      frag.appendChild(sp);
      this._waitQueue.push({ sp, ch });
    }
    return frag;
  },

  _startLoop(expectedText) {
    if (this._timer || this._queueIdx >= this._waitQueue.length) return;

    const baseMs = Math.max(1, Number(this._cfg && this._cfg.typewriterSpeedMs) || 22);
    let nextDue = performance.now();

    const step = () => {
      if (this._activeFullText !== expectedText) return;
      this._timer = null;

      const now = performance.now();
      let delay = 0;

      // 追赶已到期的字符，并一次性跳过空白/换行
      while (this._queueIdx < this._waitQueue.length) {
        const item = this._waitQueue[this._queueIdx++];
        if (item.sp) {
          item.sp.classList.remove('tw-wait');
          item.sp.classList.add('tw-show');
        }

        if (/^\s+$/.test(item.ch)) {
          continue;
        }

        const nextItem = this._waitQueue[this._queueIdx];
        const nextIsPunct = nextItem && /[。！？…!?、，,”’」』）)]/.test(nextItem.ch);

        let charDelay = baseMs;
        if (!nextIsPunct) {
          if (/[。！？…!?]/.test(item.ch)) charDelay = Math.round(baseMs * 2.2);
          else if (/[、，,]/.test(item.ch)) charDelay = Math.round(baseMs * 1.4);
        }

        nextDue += charDelay;
        if (nextDue > now || this._queueIdx >= this._waitQueue.length) {
          delay = Math.max(0, nextDue - now);
          break;
        }
      }

      if (this._queueIdx < this._waitQueue.length) {
        this._timer = setTimeout(step, delay);
      }
    };

    // 同步执行首帧，避免全空白闪烁
    step();
  },

  render(textEl, rawText, cfg) {
    if (!textEl) return;
    const text = rawText != null ? String(rawText) : '';
    const sameEl = this._textEl === textEl;
    const prev = sameEl ? this._lastText : '';

    this._textEl = textEl;
    this._cfg = cfg;
    this._lastText = text;
    this._activeFullText = text;

    const enabled = cfg && cfg.typewriterEnabled && (Number(cfg.typewriterSpeedMs) || 0) > 0;
    if (!enabled || !text) {
      this.stop(false);
      this._waitQueue = [];
      this._queueIdx = 0;
      textEl.textContent = text;
      return;
    }

    // 文本完全一致时，不重置正在进行或已完成的动画
    if (sameEl && prev === text) {
      return;
    }

    // 真正的增量追加：只把新增部分挂到现有 DOM 与队列尾部，不打断前面正在打的字
    if (sameEl && cfg.typewriterIncremental && prev && text.startsWith(prev)) {
      const prevChars = this._splitGraphemes(prev);
      const nextChars = this._splitGraphemes(text);
      // 确认字素边界未被破坏（防止极少数情况如前段结尾被后续组合字符合并）
      let boundarySafe = nextChars.length >= prevChars.length;
      if (boundarySafe) {
        for (let i = 0; i < prevChars.length; i++) {
          if (prevChars[i] !== nextChars[i]) {
            boundarySafe = false;
            break;
          }
        }
      }
      if (boundarySafe) {
        const added = nextChars.slice(prevChars.length);
        if (added.length > 0) {
          textEl.appendChild(this._appendChars(added, !!cfg.typewriterFade));
          this._startLoop(text);
        }
        return;
      }
    }

    // 全新文本渲染
    this.stop(false);
    this._waitQueue = [];
    this._queueIdx = 0;
    textEl.textContent = '';

    const chars = this._splitGraphemes(text);
    textEl.appendChild(this._appendChars(chars, !!cfg.typewriterFade));
    this._startLoop(text);
  }
};