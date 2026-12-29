using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using NHotkey.Wpf;

namespace LunaShell
{
    public class GlobalHotkeyHelper : IDisposable
    {
        private readonly List<string> _activeNames = new List<string>();
        private readonly List<(string shortcut, Action cb, string label)> _registered = new List<(string, Action, string)>();
        private int _regId;

        public void Attach(Window window) { }

        public static bool TryParseWpfShortcut(string shortcut, out ModifierKeys mods, out Key key)
        {
            mods = ModifierKeys.None;
            key = Key.None;
            if (string.IsNullOrWhiteSpace(shortcut)) return false;

            string[] parts = shortcut.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string raw in parts)
            {
                string t = raw.Trim();
                if (t.Equals("Ctrl", StringComparison.OrdinalIgnoreCase) || t.Equals("Control", StringComparison.OrdinalIgnoreCase))
                    mods |= ModifierKeys.Control;
                else if (t.Equals("Alt", StringComparison.OrdinalIgnoreCase))
                    mods |= ModifierKeys.Alt;
                else if (t.Equals("Shift", StringComparison.OrdinalIgnoreCase))
                    mods |= ModifierKeys.Shift;
                else if (t.Equals("Win", StringComparison.OrdinalIgnoreCase))
                    mods |= ModifierKeys.Windows;
                else
                {
                    if (t.Length == 1 && char.IsDigit(t[0])) t = "D" + t;
                    if (Enum.TryParse<Key>(t, true, out var k) && k != Key.None)
                        key = k;
                    else
                        return false;
                }
            }
            return key != Key.None && KeyInterop.VirtualKeyFromKey(key) > 0;
        }

        public static bool TryParseShortcut(string shortcut, out uint mods, out uint vk)
        {
            mods = 0;
            vk = 0;
            if (!TryParseWpfShortcut(shortcut, out var wpfMods, out var key)) return false;
            if ((wpfMods & ModifierKeys.Alt) != 0) mods |= 0x0001;
            if ((wpfMods & ModifierKeys.Control) != 0) mods |= 0x0002;
            if ((wpfMods & ModifierKeys.Shift) != 0) mods |= 0x0004;
            if ((wpfMods & ModifierKeys.Windows) != 0) mods |= 0x0008;
            vk = (uint)KeyInterop.VirtualKeyFromKey(key);
            return vk > 0;
        }

        public bool Register(string shortcut, Action callback, string label)
        {
            if (!RegisterInternal(shortcut, callback, label, logResult: true)) return false;
            _registered.Add((shortcut, callback, label));
            return true;
        }

        private bool RegisterInternal(string shortcut, Action callback, string label, bool logResult)
        {
            if (string.IsNullOrWhiteSpace(shortcut)) return false;
            if (!TryParseWpfShortcut(shortcut, out var mods, out var key))
            {
                if (logResult) AppLog.Write($"[警告] 无效快捷键格式: {shortcut} ({label})");
                return false;
            }
            string name = $"LunaShell_{_regId++}_{label}";
            try
            {
                HotkeyManager.Current.AddOrReplace(name, key, mods, (_, e) => { e.Handled = true; callback?.Invoke(); });
                _activeNames.Add(name);
                if (logResult) AppLog.Write($"已注册热键 {shortcut} -> {label}");
                return true;
            }
            catch (Exception ex)
            {
                if (logResult) AppLog.Write($"[警告] 热键 {shortcut} 注册失败（{ex.Message}）-> {label}");
                return false;
            }
        }

        public void UnregisterAll()
        {
            UnregisterHandlesOnly();
            _registered.Clear();
        }

        private void UnregisterHandlesOnly()
        {
            foreach (var name in _activeNames)
            {
                try { HotkeyManager.Current.Remove(name); } catch { }
            }
            _activeNames.Clear();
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

        public void Dispose()
        {
            try { UnregisterAll(); } catch { }
        }
    }
}