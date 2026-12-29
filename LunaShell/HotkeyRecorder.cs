using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Input;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LunaShell
{
    public sealed class HotkeyRecorder : IDisposable
    {
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private HHOOK _hook;
        private HOOKPROC _proc;
        private TextBox _target;
        private string _originalText = "";
        private bool _committed;
        private Action<TextBox, string> _onCommit;
        private Action<TextBox> _onClear;

        private bool _lCtrl, _rCtrl, _lAlt, _rAlt, _lShift, _rShift, _lWin, _rWin;

        public void Start(TextBox tb, Action<TextBox, string> onCommit, Action<TextBox> onClear)
        {
            Stop();
            if (tb == null) return;
            _target = tb;
            _originalText = tb.Text ?? "";
            _committed = false;
            _onCommit = onCommit;
            _onClear = onClear;

            _lCtrl = (PInvoke.GetAsyncKeyState(0xA2) & 0x8000) != 0;
            _rCtrl = (PInvoke.GetAsyncKeyState(0xA3) & 0x8000) != 0;
            _lAlt = (PInvoke.GetAsyncKeyState(0xA4) & 0x8000) != 0;
            _rAlt = (PInvoke.GetAsyncKeyState(0xA5) & 0x8000) != 0;
            _lShift = (PInvoke.GetAsyncKeyState(0xA0) & 0x8000) != 0;
            _rShift = (PInvoke.GetAsyncKeyState(0xA1) & 0x8000) != 0;
            _lWin = (PInvoke.GetAsyncKeyState(0x5B) & 0x8000) != 0;
            _rWin = (PInvoke.GetAsyncKeyState(0x5C) & 0x8000) != 0;

            InputMethod.SetIsInputMethodEnabled(tb, false);
            _proc = HookProc;
            _hook = PInvoke.SetWindowsHookEx(WINDOWS_HOOK_ID.WH_KEYBOARD_LL, _proc, HINSTANCE.Null, 0);
        }

        public void Stop()
        {
            if (!_hook.IsNull)
            {
                try { PInvoke.UnhookWindowsHookEx(_hook); } catch { }
                _hook = default;
            }
            if (_target != null && !_committed)
            {
                try { _target.Text = _originalText; } catch { }
            }
            _target = null;
            _lCtrl = _rCtrl = _lAlt = _rAlt = _lShift = _rShift = _lWin = _rWin = false;
        }

        private string FormatModifiers()
        {
            var list = new List<string>(4);
            if (_lCtrl || _rCtrl) list.Add("Ctrl");
            if (_lAlt || _rAlt) list.Add("Alt");
            if (_lShift || _rShift) list.Add("Shift");
            if (_lWin || _rWin) list.Add("Win");
            return string.Join("+", list);
        }

        private bool IsAnyModDown => _lCtrl || _rCtrl || _lAlt || _rAlt || _lShift || _rShift || _lWin || _rWin;

        private LRESULT HookProc(int nCode, WPARAM wParam, LPARAM lParam)
        {
            if (nCode < 0 || _target == null)
                return PInvoke.CallNextHookEx(_hook, nCode, wParam, lParam);

            int msg = (int)wParam.Value;
            bool isDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
            bool isUp = msg == WM_KEYUP || msg == WM_SYSKEYUP;
            if (!isDown && !isUp)
                return PInvoke.CallNextHookEx(_hook, nCode, wParam, lParam);

            uint vk = (uint)Marshal.ReadInt32(lParam.Value);
            bool wasAnyMod = IsAnyModDown;

            bool isMod = true;
            switch (vk)
            {
                case 0xA2: _lCtrl = isDown; break;
                case 0xA3: _rCtrl = isDown; break;
                case 0x11: _lCtrl = isDown; if (!isDown) _rCtrl = false; break;
                case 0xA4: _lAlt = isDown; break;
                case 0xA5: _rAlt = isDown; break;
                case 0x12: _lAlt = isDown; if (!isDown) _rAlt = false; break;
                case 0xA0: _lShift = isDown; break;
                case 0xA1: _rShift = isDown; break;
                case 0x10: _lShift = isDown; if (!isDown) _rShift = false; break;
                case 0x5B: _lWin = isDown; break;
                case 0x5C: _rWin = isDown; break;
                default: isMod = false; break;
            }

            if (isMod)
            {
                if (isDown && !wasAnyMod) _committed = false;
                if (!_committed)
                {
                    string m = FormatModifiers();
                    _target.Text = string.IsNullOrEmpty(m) ? _originalText : $"{m} + ...";
                }
                return new LRESULT(1);
            }

            if (isUp) return new LRESULT(1);

            bool hasMod = IsAnyModDown;
            if (vk == 0x09 && (_lAlt || _rAlt))
            {
                Stop();
                return PInvoke.CallNextHookEx(default, nCode, wParam, lParam);
            }

            if (!hasMod && vk == 0x1B)
            {
                _committed = true;
                _target.Text = _originalText;
                _target.Dispatcher.BeginInvoke(() => Keyboard.ClearFocus());
                return new LRESULT(1);
            }

            if (!hasMod && (vk == 0x08 || vk == 0x2E))
            {
                _committed = true;
                var tb = _target;
                tb.Dispatcher.BeginInvoke(() =>
                {
                    _onClear?.Invoke(tb);
                    _originalText = tb.Text ?? "";
                });
                return new LRESULT(1);
            }

            Key k = KeyInterop.KeyFromVirtualKey((int)vk);
            if (k == Key.None) return new LRESULT(1);

            string keyName = k.ToString();
            if (keyName.Length == 2 && keyName[0] == 'D' && char.IsDigit(keyName[1]))
                keyName = keyName.Substring(1);

            string modStr = FormatModifiers();
            string formatted = string.IsNullOrEmpty(modStr) ? keyName : $"{modStr}+{keyName}";

            if (GlobalHotkeyHelper.TryParseShortcut(formatted, out _, out _))
            {
                _committed = true;
                _originalText = formatted;
                _target.Text = formatted;
                var tb = _target;
                tb.Dispatcher.BeginInvoke(() => _onCommit?.Invoke(tb, formatted));
            }
            return new LRESULT(1);
        }

        public void Dispose() => Stop();
    }
}