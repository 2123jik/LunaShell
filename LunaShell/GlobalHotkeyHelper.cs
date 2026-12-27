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
}