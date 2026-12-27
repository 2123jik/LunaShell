using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace LunaShell
{
    public class GlobalHotkeyHelper : IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_WIN = 0x0008;
        private const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private HwndSource _source;
        private IntPtr _hwnd;
        private readonly Dictionary<int, Action> _handlers = new Dictionary<int, Action>();
        private readonly List<(string shortcut, Action cb, string label)> _registered = new List<(string, Action, string)>();
        private int _nextId = 9000;

        public void Attach(Window window)
        {
            _hwnd = new WindowInteropHelper(window).EnsureHandle();
            _source = HwndSource.FromHwnd(_hwnd);
            _source?.AddHook(WndProc);
        }

        public static bool TryParseShortcut(string shortcut, out uint mods, out uint vk)
        {
            mods = 0;
            vk = 0;
            if (string.IsNullOrWhiteSpace(shortcut)) return false;

            string[] parts = shortcut.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            Key? mainKey = null;
            foreach (string raw in parts)
            {
                string t = raw.Trim();
                if (t.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || t.Equals("Control", StringComparison.OrdinalIgnoreCase))
                    mods |= MOD_CONTROL;
                else if (t.Equals("Alt", StringComparison.OrdinalIgnoreCase))
                    mods |= MOD_ALT;
                else if (t.Equals("Shift", StringComparison.OrdinalIgnoreCase))
                    mods |= MOD_SHIFT;
                else if (t.Equals("Win", StringComparison.OrdinalIgnoreCase))
                    mods |= MOD_WIN;
                else
                {
                    if (t.Length == 1 && char.IsDigit(t[0]))
                        t = "D" + t;
                    if (Enum.TryParse<Key>(t, true, out var k) && k != Key.None)
                        mainKey = k;
                    else
                        return false;
                }
            }

            if (mainKey == null) return false;
            int vki = KeyInterop.VirtualKeyFromKey(mainKey.Value);
            if (vki <= 0) return false;
            vk = (uint)vki;
            return true;
        }

        public static string FormatKeyEvent(KeyEventArgs e)
        {
            Key k = e.Key == Key.System ? e.SystemKey : e.Key;
            if (k == Key.LeftCtrl || k == Key.RightCtrl ||
                k == Key.LeftAlt || k == Key.RightAlt ||
                k == Key.LeftShift || k == Key.RightShift ||
                k == Key.LWin || k == Key.RWin || k == Key.None)
                return null;

            var list = new List<string>();
            var m = Keyboard.Modifiers;
            if ((m & ModifierKeys.Control) != 0) list.Add("Ctrl");
            if ((m & ModifierKeys.Alt) != 0) list.Add("Alt");
            if ((m & ModifierKeys.Shift) != 0) list.Add("Shift");
            if ((m & ModifierKeys.Windows) != 0) list.Add("Win");

            string keyName = k.ToString();
            if (keyName.Length == 2 && keyName[0] == 'D' && char.IsDigit(keyName[1]))
                keyName = keyName.Substring(1);
            list.Add(keyName);
            return string.Join("+", list);
        }

        public bool Register(string shortcut, Action callback, string label)
        {
            if (!RegisterInternal(shortcut, callback, label, logResult: true)) return false;
            _registered.Add((shortcut, callback, label));
            return true;
        }

        private bool RegisterInternal(string shortcut, Action callback, string label, bool logResult)
        {
            if (_hwnd == IntPtr.Zero || string.IsNullOrWhiteSpace(shortcut)) return false;
            if (!TryParseShortcut(shortcut, out uint mods, out uint vk))
            {
                if (logResult) AppLog.Write($"[警告] 无效快捷键格式: {shortcut} ({label})");
                return false;
            }
            int id = _nextId++;
            if (RegisterHotKey(_hwnd, id, mods | MOD_NOREPEAT, vk))
            {
                _handlers[id] = callback;
                if (logResult) AppLog.Write($"已注册热键 {shortcut} -> {label}");
                return true;
            }
            if (logResult) AppLog.Write($"[警告] 热键 {shortcut} 注册失败（可能被占用）-> {label}");
            return false;
        }

        public void UnregisterAll()
        {
            UnregisterHandlesOnly();
            _registered.Clear();
        }

        private void UnregisterHandlesOnly()
        {
            if (_hwnd == IntPtr.Zero) return;
            foreach (var id in _handlers.Keys)
                UnregisterHotKey(_hwnd, id);
            _handlers.Clear();
        }

        public async Task SuspendAllDuringAsync(Func<Task> work)
        {
            var snapshot = _registered.ToArray();
            UnregisterHandlesOnly();
            try
            {
                if (work != null) await work();
                await Task.Delay(35);
            }
            finally
            {
                foreach (var item in snapshot)
                    RegisterInternal(item.shortcut, item.cb, item.label, logResult: false);
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && _handlers.TryGetValue(wParam.ToInt32(), out var cb))
            {
                handled = true;
                cb?.Invoke();
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            try { UnregisterAll(); } catch { }
            try { _source?.RemoveHook(WndProc); } catch { }
        }
    }

    public sealed class HotkeyRecorder : IDisposable
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SetWindowsHookExW(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandleW(string lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private IntPtr _hook;
        private LowLevelKeyboardProc _proc;
        private System.Windows.Controls.TextBox _target;
        private string _originalText = "";
        private bool _committed;
        private Action<System.Windows.Controls.TextBox, string> _onCommit;
        private Action<System.Windows.Controls.TextBox> _onClear;

        private bool _lCtrl, _rCtrl, _lAlt, _rAlt, _lShift, _rShift, _lWin, _rWin;

        public void Start(
            System.Windows.Controls.TextBox tb,
            Action<System.Windows.Controls.TextBox, string> onCommit,
            Action<System.Windows.Controls.TextBox> onClear)
        {
            Stop();
            if (tb == null) return;
            _target = tb;
            _originalText = tb.Text ?? "";
            _committed = false;
            _onCommit = onCommit;
            _onClear = onClear;

            _lCtrl = (GetAsyncKeyState(0xA2) & 0x8000) != 0;
            _rCtrl = (GetAsyncKeyState(0xA3) & 0x8000) != 0;
            _lAlt = (GetAsyncKeyState(0xA4) & 0x8000) != 0;
            _rAlt = (GetAsyncKeyState(0xA5) & 0x8000) != 0;
            _lShift = (GetAsyncKeyState(0xA0) & 0x8000) != 0;
            _rShift = (GetAsyncKeyState(0xA1) & 0x8000) != 0;
            _lWin = (GetAsyncKeyState(0x5B) & 0x8000) != 0;
            _rWin = (GetAsyncKeyState(0x5C) & 0x8000) != 0;

            InputMethod.SetIsInputMethodEnabled(tb, false);
            _proc = HookProc;
            _hook = SetWindowsHookExW(WH_KEYBOARD_LL, _proc, GetModuleHandleW(null), 0);
        }

        public void Stop()
        {
            if (_hook != IntPtr.Zero)
            {
                try { UnhookWindowsHookEx(_hook); } catch { }
                _hook = IntPtr.Zero;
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

        private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode < 0 || _target == null)
                return CallNextHookEx(_hook, nCode, wParam, lParam);

            int msg = wParam.ToInt32();
            bool isDown = msg == WM_KEYDOWN || msg == WM_SYSKEYDOWN;
            bool isUp = msg == WM_KEYUP || msg == WM_SYSKEYUP;
            if (!isDown && !isUp)
                return CallNextHookEx(_hook, nCode, wParam, lParam);

            uint vk = (uint)Marshal.ReadInt32(lParam);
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
                return (IntPtr)1;
            }

            if (isUp) return (IntPtr)1;

            bool hasMod = IsAnyModDown;
            if (vk == 0x09 && (_lAlt || _rAlt))
            {
                Stop();
                return CallNextHookEx(IntPtr.Zero, nCode, wParam, lParam);
            }

            if (!hasMod && vk == 0x1B)
            {
                _committed = true;
                _target.Text = _originalText;
                _target.Dispatcher.BeginInvoke(() => Keyboard.ClearFocus());
                return (IntPtr)1;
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
                return (IntPtr)1;
            }

            Key k = KeyInterop.KeyFromVirtualKey((int)vk);
            if (k == Key.None) return (IntPtr)1;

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
            return (IntPtr)1;
        }

        public void Dispose() => Stop();
    }
}