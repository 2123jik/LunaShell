using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace LunaShell
{
    public class GlobalHotkeyHelper : IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_SHIFT = 0x0004;
        private const uint MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private HwndSource _source;
        private IntPtr _hwnd;
        private readonly Dictionary<int, Action> _handlers = new Dictionary<int, Action>();
        private int _nextId = 9000;

        public void Attach(Window window)
        {
            _hwnd = new WindowInteropHelper(window).EnsureHandle();
            _source = HwndSource.FromHwnd(_hwnd);
            _source?.AddHook(WndProc);
        }

        public void RegisterAltShift(char key, Action callback, string label)
        {
            if (_hwnd == IntPtr.Zero) return;
            int id = _nextId++;
            uint vk = char.ToUpperInvariant(key);
            if (RegisterHotKey(_hwnd, id, MOD_ALT | MOD_SHIFT | MOD_NOREPEAT, vk))
            {
                _handlers[id] = callback;
                AppLog.Write($"已注册全局热键 Alt+Shift+{char.ToUpperInvariant(key)} -> {label}");
            }
            else
            {
                AppLog.Write($"[警告] 全局热键 Alt+Shift+{char.ToUpperInvariant(key)} 注册失败（可能被其他软件占用）");
            }
        }

        public void UnregisterAll()
        {
            if (_hwnd == IntPtr.Zero) return;
            foreach (var id in _handlers.Keys)
                UnregisterHotKey(_hwnd, id);
            _handlers.Clear();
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