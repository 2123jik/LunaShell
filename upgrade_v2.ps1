$ErrorActionPreference = "Stop"

$root = if ($PSScriptRoot) { $PSScriptRoot } else { "C:\Users\lyj\RiderProjects\LunaShell" }
$appDir = Join-Path $root "LunaShell"
$outDir = Join-Path $root "out"
$csproj = Join-Path $appDir "LunaShell.csproj"
$utf8NoBom = New-Object System.Text.UTF8Encoding($false)

function Write-Utf8([string]$path, [string]$rawContent) {
    $dir = Split-Path -Parent $path
    if ($dir) { New-Item -ItemType Directory -Force -Path $dir | Out-Null }
    $decoded = [regex]::Replace($rawContent, '\\u([0-9a-fA-F]{4})', {
        param($m)
        [char][Convert]::ToInt32($m.Groups[1].Value, 16)
    })
    [System.IO.File]::WriteAllText($path, $decoded, $utf8NoBom)
    Write-Host "[WRITE] $path" -ForegroundColor Green
}

Stop-Process -Name "LunaShell","LunaHookBridge32" -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 250

# 0. Ensure NuGet packages (Microsoft.Data.Sqlite + Jint)
$csprojText = [System.IO.File]::ReadAllText($csproj, $utf8NoBom)
if ($csprojText -notmatch 'Microsoft\.Data\.Sqlite') {
    Write-Host "Installing Microsoft.Data.Sqlite..." -ForegroundColor Cyan
    dotnet add $csproj package Microsoft.Data.Sqlite
}
if ($csprojText -notmatch 'Include="Jint"') {
    Write-Host "Installing Jint..." -ForegroundColor Cyan
    dotnet add $csproj package Jint
}

# 1. SharedWebViewEnv.cs
Write-Utf8 (Join-Path $appDir "SharedWebViewEnv.cs") @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public class AppConfig
    {
        public string YomitanDir { get; set; } = "";
        public string YomitanId { get; set; } = "";
        public string DefaultEngine { get; set; } = "google";
        public string CustomSearchUrl { get; set; } = "https://www.google.co.jp/search?q={q}&udm=14";
        public int Codepage { get; set; } = 932;
        public int FlushDelay { get; set; } = 300;
        public double OverlayLeft { get; set; } = 120;
        public double OverlayTop { get; set; } = 600;
        public int FontSize { get; set; } = 28;
        public double StrokeWidth { get; set; } = 1.2;
        public int MaxWidth { get; set; } = 960;
        public double BgOpacity { get; set; } = 0.78;
        public bool Topmost { get; set; } = true;
        public bool AutoHideToolbar { get; set; } = false;
        public bool AutoMinimizeOnLookup { get; set; } = true;
        public bool EnableGlobalHotkeys { get; set; } = true;
        public bool ShowWorkbenchOnStart { get; set; } = true;
        public bool TypewriterEnabled { get; set; } = true;
        public int TypewriterSpeedMs { get; set; } = 22;
        public bool TypewriterFade { get; set; } = true;
        public bool TypewriterIncremental { get; set; } = true;
        public string LeProcPath { get; set; } = "";
        public string DefaultLeProfile { get; set; } = "";
        public string DefaultLaunchTemplate { get; set; } = "";
        public bool AutoAttachLaunchedGame { get; set; } = true;
        public string ScreenshotSendKey { get; set; } = "Alt+Shift+S";
        public double DictWidth { get; set; } = 1280;
        public double DictHeight { get; set; } = 780;
        public double DictSplitWidth { get; set; } = 460;
        public double WorkbenchWidth { get; set; } = 1120;
        public double WorkbenchHeight { get; set; } = 700;
        public Dictionary<string, List<string>> SavedHooksByExe { get; set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, string> Hotkeys { get; set; } = new Dictionary<string, string>();
    }

    public static class SharedWebViewEnv
    {
        private static Task<CoreWebView2Environment> _envTask;
        private static AppConfig _cfg;

        public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "config.json");
        public static string UserDataFolder => Path.Combine(AppContext.BaseDirectory, "webview_data");

        public static Dictionary<string, string> DefaultHotkeys() => new Dictionary<string, string>
        {
            ["toggle_overlay"] = "Alt+Shift+D",
            ["open_palette"] = "Alt+Shift+K",
            ["toggle_dict"] = "Alt+Shift+B",
            ["prev_line"] = "Alt+Shift+Up",
            ["next_line"] = "Alt+Shift+Down",
            ["skip_anim"] = "Alt+Shift+Space",
            ["copy_line"] = "Alt+Shift+C",
            ["lookup_clipboard"] = "Alt+Shift+Q",
            ["toggle_passthrough"] = "Alt+Shift+T",
            ["toggle_pause_hook"] = "Alt+Shift+P",
            ["open_workbench"] = "Alt+Shift+W",
            ["screenshot"] = "Alt+Shift+S"
        };

        public static AppConfig Config
        {
            get
            {
                if (_cfg != null) return _cfg;
                try
                {
                    if (File.Exists(ConfigPath))
                        _cfg = JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(ConfigPath));
                }
                catch { }
                _cfg ??= new AppConfig();
                _cfg.SavedHooksByExe ??= new Dictionary<string, List<string>>();
                _cfg.Hotkeys ??= new Dictionary<string, string>();
                foreach (var kv in DefaultHotkeys())
                {
                    if (!_cfg.Hotkeys.ContainsKey(kv.Key))
                        _cfg.Hotkeys[kv.Key] = kv.Value;
                }
                return _cfg;
            }
        }

        public static string GetHotkey(string action)
        {
            if (Config.Hotkeys.TryGetValue(action, out var v)) return v ?? "";
            return DefaultHotkeys().TryGetValue(action, out var d) ? d : "";
        }

        public static void SaveConfig()
        {
            try
            {
                File.WriteAllText(
                    ConfigPath,
                    JsonSerializer.Serialize(Config, new JsonSerializerOptions { WriteIndented = true })
                );
            }
            catch { }
        }

        public static async Task<CoreWebView2Environment> GetAsync()
        {
            var task = _envTask ??= CreateEnvAsync();
            try
            {
                return await task;
            }
            catch
            {
                if (ReferenceEquals(_envTask, task)) _envTask = null;
                throw;
            }
        }

        private static async Task<CoreWebView2Environment> CreateEnvAsync()
        {
            Directory.CreateDirectory(UserDataFolder);
            var options = new CoreWebView2EnvironmentOptions { AreBrowserExtensionsEnabled = true };
            return await CoreWebView2Environment.CreateAsync(null, UserDataFolder, options);
        }

        public static async Task<string> EnsureYomitanAsync(CoreWebView2Profile profile)
        {
            var exts = await profile.GetBrowserExtensionsAsync();
            var existing = exts.FirstOrDefault(e =>
                (!string.IsNullOrEmpty(Config.YomitanId) && e.Id == Config.YomitanId) ||
                (e.Name != null && e.Name.IndexOf("Yomitan", StringComparison.OrdinalIgnoreCase) >= 0));
            if (existing != null)
            {
                if (Config.YomitanId != existing.Id)
                {
                    Config.YomitanId = existing.Id;
                    SaveConfig();
                }
                return existing.Id;
            }

            string autoDir = Path.Combine(AppContext.BaseDirectory, "yomitan");
            string tryDir = !string.IsNullOrWhiteSpace(Config.YomitanDir) && File.Exists(Path.Combine(Config.YomitanDir, "manifest.json"))
                ? Config.YomitanDir
                : (File.Exists(Path.Combine(autoDir, "manifest.json")) ? autoDir : null);
            if (tryDir != null)
                return await LoadYomitanFromDirAsync(profile, tryDir);
            if (!string.IsNullOrEmpty(Config.YomitanId))
            {
                Config.YomitanId = "";
                SaveConfig();
            }
            return "";
        }

        public static async Task<string> LoadYomitanFromDirAsync(CoreWebView2Profile profile, string dir)
        {
            if (!File.Exists(Path.Combine(dir, "manifest.json")))
                throw new FileNotFoundException("manifest.json not found in folder");
            var added = await profile.AddBrowserExtensionAsync(dir);
            Config.YomitanDir = dir;
            Config.YomitanId = added.Id;
            SaveConfig();
            return added.Id;
        }
    }
}
'@

# 2. GlobalHotkeyHelper.cs
Write-Utf8 (Join-Path $appDir "GlobalHotkeyHelper.cs") @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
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
            if (_hwnd == IntPtr.Zero || string.IsNullOrWhiteSpace(shortcut)) return false;
            if (!TryParseShortcut(shortcut, out uint mods, out uint vk))
            {
                AppLog.Write($"[\u8b66\u544a] \u65e0\u6548\u5feb\u6377\u952e\u683c\u5f0f: {shortcut} ({label})");
                return false;
            }
            int id = _nextId++;
            if (RegisterHotKey(_hwnd, id, mods | MOD_NOREPEAT, vk))
            {
                _handlers[id] = callback;
                AppLog.Write($"\u5df2\u6ce8\u518c\u70ed\u952e {shortcut} -> {label}");
                return true;
            }
            AppLog.Write($"[\u8b66\u544a] \u70ed\u952e {shortcut} \u6ce8\u518c\u5931\u8d25\uff08\u53ef\u80fd\u88ab\u5360\u7528\uff09-> {label}");
            return false;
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
'@

# 3. Win32.cs
Write-Utf8 (Join-Path $appDir "Win32.cs") @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using LunaHookCore;

namespace LunaShell
{
    public class WindowProcessInfo
    {
        public uint Pid { get; set; }
        public long Hwnd { get; set; }
        public bool Is64Bit { get; set; }
        public string Arch => Is64Bit ? "x64" : "x86";
        public string ExeName { get; set; } = "";
        public string ExePath { get; set; } = "";
        public string Title { get; set; } = "";
        public string Display => $"[{Arch}] {ExeName} ({Pid}) - {Title}";
    }

    public static class Win32
    {
        public const int SW_MINIMIZE = 6;
        public const int SW_RESTORE = 9;
        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TRANSPARENT = 0x00000020L;
        private const long WS_EX_LAYERED = 0x00080000L;
        private const uint KEYEVENTF_KEYUP = 0x0002;
        private const byte VK_MENU = 0x12;
        private const byte VK_CONTROL = 0x11;
        private const byte VK_SHIFT = 0x10;
        private const byte VK_LWIN = 0x5B;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool BringWindowToTop(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowTextW(IntPtr hWnd, StringBuilder sb, int max);

        [DllImport("user32.dll")]
        private static extern int GetWindowTextLengthW(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        public static void Minimize(long hwnd)
        {
            var h = new IntPtr(hwnd);
            if (hwnd != 0 && IsWindow(h))
                ShowWindow(h, SW_MINIMIZE);
        }

        public static void Restore(long hwnd)
        {
            var h = new IntPtr(hwnd);
            if (hwnd == 0 || !IsWindow(h)) return;
            if (IsIconic(h)) ShowWindow(h, SW_RESTORE);
            BringWindowToTop(h);
            SetForegroundWindow(h);
        }

        public static void SetClickThrough(IntPtr hwnd, bool enable)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            if (enable)
                style |= WS_EX_TRANSPARENT | WS_EX_LAYERED;
            else
                style &= ~WS_EX_TRANSPARENT;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
        }

        public static long FindWindowByPid(uint targetPid)
        {
            long titled = 0;
            long untitled = 0;
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid != targetPid) return true;
                if (GetWindowTextLengthW(hwnd) > 0)
                {
                    titled = hwnd.ToInt64();
                    return false;
                }
                if (untitled == 0) untitled = hwnd.ToInt64();
                return true;
            }, IntPtr.Zero);
            return titled != 0 ? titled : untitled;
        }

        public static void SendShortcut(string shortcut)
        {
            if (!GlobalHotkeyHelper.TryParseShortcut(shortcut, out uint mods, out uint vk))
                return;
            Task.Run(() =>
            {
                var pressed = new List<byte>();
                if ((mods & 2) != 0) pressed.Add(VK_CONTROL);
                if ((mods & 1) != 0) pressed.Add(VK_MENU);
                if ((mods & 4) != 0) pressed.Add(VK_SHIFT);
                if ((mods & 8) != 0) pressed.Add(VK_LWIN);

                foreach (byte b in pressed) keybd_event(b, 0, 0, UIntPtr.Zero);
                keybd_event((byte)vk, 0, 0, UIntPtr.Zero);
                Thread.Sleep(50);
                keybd_event((byte)vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
                for (int i = pressed.Count - 1; i >= 0; i--)
                    keybd_event(pressed[i], 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            });
        }

        public static void SendAltShiftS() => SendShortcut(SharedWebViewEnv.Config.ScreenshotSendKey);

        public static List<WindowProcessInfo> ListWindowedProcesses()
        {
            uint myPid = (uint)Environment.ProcessId;
            var seen = new HashSet<uint>();
            var list = new List<WindowProcessInfo>();
            EnumWindows((hwnd, _) =>
            {
                if (!IsWindowVisible(hwnd)) return true;
                int len = GetWindowTextLengthW(hwnd);
                if (len <= 0) return true;
                GetWindowThreadProcessId(hwnd, out uint pid);
                if (pid == 0 || pid == myPid || !seen.Add(pid)) return true;
                var sb = new StringBuilder(len + 1);
                GetWindowTextW(hwnd, sb, sb.Capacity);
                string title = sb.ToString();
                if (string.IsNullOrWhiteSpace(title)) return true;
                string exePath = NativeInjector.GetProcessExePath(pid);
                string exeName = string.IsNullOrEmpty(exePath) ? $"pid_{pid}" : Path.GetFileName(exePath);
                list.Add(new WindowProcessInfo
                {
                    Pid = pid,
                    Hwnd = hwnd.ToInt64(),
                    Is64Bit = NativeInjector.IsProcess64Bit(pid),
                    ExeName = exeName,
                    ExePath = exePath,
                    Title = title
                });
                return true;
            }, IntPtr.Zero);
            return list;
        }
    }
}
'@

# 4. GameDb.cs (SQLite Database)
Write-Utf8 (Join-Path $appDir "GameDb.cs") @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Data.Sqlite;

namespace LunaShell
{
    public class GameRecord
    {
        private string _cachedCoverPath;
        private ImageSource _cachedCoverImage;

        public long Id { get; set; }
        public string Title { get; set; } = "";
        public string AltTitle { get; set; } = "";
        public string ExePath { get; set; } = "";
        public string ExeName { get; set; } = "";
        public string LaunchArgs { get; set; } = "";
        public bool UseLe { get; set; } = true;
        public string LeProfile { get; set; } = "";
        public string CustomLaunchCmd { get; set; } = "";
        public string VndbId { get; set; } = "";
        public string Developer { get; set; } = "";
        public string Released { get; set; } = "";
        public string CoverPath { get; set; } = "";
        public string Description { get; set; } = "";
        public string ScriptFile { get; set; } = "";
        public string LastPlayedAt { get; set; } = "";
        public string CreatedAt { get; set; } = "";
        public int LineCount { get; set; }

        public string Subtitle => !string.IsNullOrWhiteSpace(AltTitle) ? AltTitle : ExeName;
        public string LaunchBadge => !string.IsNullOrWhiteSpace(CustomLaunchCmd) ? "\u81ea\u5b9a\u4e49" : (UseLe ? "LE\u8f6c\u533a" : "\u76f4\u542f");
        public string MetaLine => string.Join(" \u00b7 ", new[] { Developer, Released, $"{LineCount} \u53e5" }.Where(x => !string.IsNullOrWhiteSpace(x)));

        public ImageSource CoverImage
        {
            get
            {
                string full = ResolvePath(CoverPath);
                if (string.IsNullOrEmpty(full) || !File.Exists(full)) return null;
                if (_cachedCoverPath == full && _cachedCoverImage != null) return _cachedCoverImage;
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bmp.UriSource = new Uri(full, UriKind.Absolute);
                    bmp.DecodePixelWidth = 220;
                    bmp.EndInit();
                    bmp.Freeze();
                    _cachedCoverPath = full;
                    _cachedCoverImage = bmp;
                    return bmp;
                }
                catch { return null; }
            }
        }

        public static string ResolvePath(string p)
        {
            if (string.IsNullOrWhiteSpace(p)) return "";
            return Path.IsPathRooted(p) ? p : Path.Combine(AppContext.BaseDirectory, p);
        }
    }

    public class DbLine
    {
        public long Id { get; set; }
        public long GameId { get; set; }
        public string GameTitle { get; set; } = "";
        public DateTime TimeUtc { get; set; }
        public string Speaker { get; set; } = "";
        public string Text { get; set; } = "";
        public string RawText { get; set; } = "";
        public string HookCode { get; set; } = "";
        public string HookName { get; set; } = "";
    }

    public static class GameDb
    {
        private static readonly object _lock = new object();
        private static bool _inited;

        public static string DataDir => Path.Combine(AppContext.BaseDirectory, "data");
        public static string CoversDir => Path.Combine(DataDir, "covers");
        public static string DbPath => Path.Combine(DataDir, "lunashell.db");
        private static string ConnStr => $"Data Source={DbPath}";

        public static void Init()
        {
            lock (_lock)
            {
                if (_inited) return;
                Directory.CreateDirectory(DataDir);
                Directory.CreateDirectory(CoversDir);
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
PRAGMA journal_mode=WAL;
CREATE TABLE IF NOT EXISTS games (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    title TEXT NOT NULL,
    alt_title TEXT NOT NULL DEFAULT '',
    exe_path TEXT NOT NULL DEFAULT '',
    exe_name TEXT NOT NULL DEFAULT '',
    launch_args TEXT NOT NULL DEFAULT '',
    use_le INTEGER NOT NULL DEFAULT 1,
    le_profile TEXT NOT NULL DEFAULT '',
    custom_launch_cmd TEXT NOT NULL DEFAULT '',
    vndb_id TEXT NOT NULL DEFAULT '',
    developer TEXT NOT NULL DEFAULT '',
    released TEXT NOT NULL DEFAULT '',
    cover_path TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    script_file TEXT NOT NULL DEFAULT '',
    last_played_at TEXT NOT NULL DEFAULT '',
    created_at TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS idx_games_exe_name ON games(exe_name);
CREATE TABLE IF NOT EXISTS lines (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    game_id INTEGER NOT NULL DEFAULT 0,
    game_title TEXT NOT NULL DEFAULT '',
    time_utc TEXT NOT NULL,
    speaker TEXT NOT NULL DEFAULT '',
    text TEXT NOT NULL,
    raw_text TEXT NOT NULL DEFAULT '',
    hook_code TEXT NOT NULL DEFAULT '',
    hook_name TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS idx_lines_game_id ON lines(game_id, id DESC);
";
                cmd.ExecuteNonQuery();
                _inited = true;
            }
        }

        private static GameRecord ReadGame(SqliteDataReader r) => new GameRecord
        {
            Id = r.GetInt64(0),
            Title = r.GetString(1),
            AltTitle = r.GetString(2),
            ExePath = r.GetString(3),
            ExeName = r.GetString(4),
            LaunchArgs = r.GetString(5),
            UseLe = r.GetInt64(6) != 0,
            LeProfile = r.GetString(7),
            CustomLaunchCmd = r.GetString(8),
            VndbId = r.GetString(9),
            Developer = r.GetString(10),
            Released = r.GetString(11),
            CoverPath = r.GetString(12),
            Description = r.GetString(13),
            ScriptFile = r.GetString(14),
            LastPlayedAt = r.GetString(15),
            CreatedAt = r.GetString(16),
            LineCount = r.FieldCount > 17 ? r.GetInt32(17) : 0
        };

        public static List<GameRecord> ListGames()
        {
            Init();
            var list = new List<GameRecord>();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
SELECT g.id, g.title, g.alt_title, g.exe_path, g.exe_name, g.launch_args,
       g.use_le, g.le_profile, g.custom_launch_cmd, g.vndb_id, g.developer,
       g.released, g.cover_path, g.description, g.script_file, g.last_played_at, g.created_at,
       (SELECT COUNT(*) FROM lines l WHERE l.game_id = g.id) AS line_count
FROM games g
ORDER BY CASE WHEN g.last_played_at = '' THEN 1 ELSE 0 END, g.last_played_at DESC, g.id DESC;";
                using var r = cmd.ExecuteReader();
                while (r.Read()) list.Add(ReadGame(r));
            }
            return list;
        }

        public static GameRecord FindGameByExe(string exePath, string exeName)
        {
            Init();
            var games = ListGames();
            if (!string.IsNullOrWhiteSpace(exePath))
            {
                var byPath = games.FirstOrDefault(g => string.Equals(g.ExePath, exePath, StringComparison.OrdinalIgnoreCase));
                if (byPath != null) return byPath;
            }
            if (!string.IsNullOrWhiteSpace(exeName))
            {
                var byName = games.FirstOrDefault(g => string.Equals(g.ExeName, exeName, StringComparison.OrdinalIgnoreCase));
                if (byName != null) return byName;
            }
            return null;
        }

        public static long UpsertGame(GameRecord g)
        {
            Init();
            if (string.IsNullOrWhiteSpace(g.ExeName) && !string.IsNullOrWhiteSpace(g.ExePath))
                g.ExeName = Path.GetFileName(g.ExePath);
            if (string.IsNullOrWhiteSpace(g.Title))
                g.Title = string.IsNullOrWhiteSpace(g.ExeName) ? "Untitled Game" : Path.GetFileNameWithoutExtension(g.ExeName);
            if (string.IsNullOrWhiteSpace(g.CreatedAt))
                g.CreatedAt = DateTime.UtcNow.ToString("o");

            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                if (g.Id <= 0)
                {
                    cmd.CommandText = @"
INSERT INTO games (title, alt_title, exe_path, exe_name, launch_args, use_le, le_profile, custom_launch_cmd,
                   vndb_id, developer, released, cover_path, description, script_file, last_played_at, created_at)
VALUES ($title, $alt, $ep, $en, $la, $ule, $lep, $clc, $vid, $dev, $rel, $cp, $desc, $sf, $lpa, $ca);
SELECT last_insert_rowid();";
                }
                else
                {
                    cmd.CommandText = @"
UPDATE games SET title=$title, alt_title=$alt, exe_path=$ep, exe_name=$en, launch_args=$la,
    use_le=$ule, le_profile=$lep, custom_launch_cmd=$clc, vndb_id=$vid, developer=$dev,
    released=$rel, cover_path=$cp, description=$desc, script_file=$sf, last_played_at=$lpa
WHERE id=$id;
SELECT $id;";
                    cmd.Parameters.AddWithValue("$id", g.Id);
                }
                cmd.Parameters.AddWithValue("$title", g.Title ?? "");
                cmd.Parameters.AddWithValue("$alt", g.AltTitle ?? "");
                cmd.Parameters.AddWithValue("$ep", g.ExePath ?? "");
                cmd.Parameters.AddWithValue("$en", g.ExeName ?? "");
                cmd.Parameters.AddWithValue("$la", g.LaunchArgs ?? "");
                cmd.Parameters.AddWithValue("$ule", g.UseLe ? 1 : 0);
                cmd.Parameters.AddWithValue("$lep", g.LeProfile ?? "");
                cmd.Parameters.AddWithValue("$clc", g.CustomLaunchCmd ?? "");
                cmd.Parameters.AddWithValue("$vid", g.VndbId ?? "");
                cmd.Parameters.AddWithValue("$dev", g.Developer ?? "");
                cmd.Parameters.AddWithValue("$rel", g.Released ?? "");
                cmd.Parameters.AddWithValue("$cp", g.CoverPath ?? "");
                cmd.Parameters.AddWithValue("$desc", g.Description ?? "");
                cmd.Parameters.AddWithValue("$sf", g.ScriptFile ?? "");
                cmd.Parameters.AddWithValue("$lpa", g.LastPlayedAt ?? "");
                cmd.Parameters.AddWithValue("$ca", g.CreatedAt ?? "");
                g.Id = Convert.ToInt64(cmd.ExecuteScalar());
                return g.Id;
            }
        }

        public static void UpdateLastPlayed(long id)
        {
            if (id <= 0) return;
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE games SET last_played_at = $t WHERE id = $id;";
                cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteGame(long id)
        {
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM games WHERE id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static long InsertLine(long gameId, string gameTitle, string speaker, string text, string rawText, string hookCode, string hookName)
        {
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
INSERT INTO lines (game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name)
VALUES ($gid, $gt, $t, $sp, $tx, $raw, $hc, $hn);
SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$gid", gameId);
                cmd.Parameters.AddWithValue("$gt", gameTitle ?? "");
                cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
                cmd.Parameters.AddWithValue("$sp", speaker ?? "");
                cmd.Parameters.AddWithValue("$tx", text ?? "");
                cmd.Parameters.AddWithValue("$raw", rawText ?? "");
                cmd.Parameters.AddWithValue("$hc", hookCode ?? "");
                cmd.Parameters.AddWithValue("$hn", hookName ?? "");
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        public static List<DbLine> QueryLines(long? gameId, string keyword, int limit = 1000)
        {
            Init();
            var list = new List<DbLine>();
            keyword = (keyword ?? "").Trim();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                var sb = new StringBuilder("SELECT id, game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name FROM lines WHERE 1=1");
                if (gameId.HasValue && gameId.Value > 0)
                {
                    sb.Append(" AND game_id = $gid");
                    cmd.Parameters.AddWithValue("$gid", gameId.Value);
                }
                if (!string.IsNullOrEmpty(keyword))
                {
                    sb.Append(" AND (text LIKE $kw OR speaker LIKE $kw)");
                    cmd.Parameters.AddWithValue("$kw", $"%{keyword}%");
                }
                sb.Append(" ORDER BY id DESC LIMIT $lim;");
                cmd.Parameters.AddWithValue("$lim", limit);
                cmd.CommandText = sb.ToString();
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    DateTime.TryParse(r.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt);
                    list.Add(new DbLine
                    {
                        Id = r.GetInt64(0),
                        GameId = r.GetInt64(1),
                        GameTitle = r.GetString(2),
                        TimeUtc = dt == default ? DateTime.UtcNow : dt,
                        Speaker = r.GetString(4),
                        Text = r.GetString(5),
                        RawText = r.GetString(6),
                        HookCode = r.GetString(7),
                        HookName = r.GetString(8)
                    });
                }
            }
            return list;
        }

        public static void ClearLines(long? gameId)
        {
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                if (gameId.HasValue && gameId.Value > 0)
                {
                    cmd.CommandText = "DELETE FROM lines WHERE game_id = $gid;";
                    cmd.Parameters.AddWithValue("$gid", gameId.Value);
                }
                else
                {
                    cmd.CommandText = "DELETE FROM lines;";
                }
                cmd.ExecuteNonQuery();
            }
        }

        public static void ExportLinesTxt(string path, long? gameId)
        {
            var rows = QueryLines(gameId, "", 100000);
            rows.Reverse();
            var lines = rows.Select(i =>
            {
                string t = i.TimeUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
                string sp = string.IsNullOrEmpty(i.Speaker) ? "" : $"[{i.Speaker}] ";
                return $"[{t}] {sp}{i.Text.Replace("\r", "").Replace("\n", " ")}";
            });
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
        }
    }
}
'@

# 5. HistoryStore.cs
Write-Utf8 (Join-Path $appDir "HistoryStore.cs") @'
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace LunaShell
{
    public class HistoryEntry
    {
        public long Id { get; set; }
        public long GameId { get; set; }
        public string GameTitle { get; set; } = "";
        public DateTime Time { get; set; }
        public string TimeText => Time.ToLocalTime().ToString("HH:mm:ss");
        public string Speaker { get; set; } = "";
        public string Text { get; set; } = "";
        public string RawText { get; set; } = "";
        public string HookCode { get; set; } = "";
        public string Preview => Text.Replace("\r", "").Replace("\n", " ");
        public string CopyText => string.IsNullOrEmpty(Speaker) ? Text : $"{Speaker}: {Text}";
    }

    public class HistoryStore
    {
        private const int MaxMemoryEntries = 1000;
        public ObservableCollection<HistoryEntry> Items { get; } = new ObservableCollection<HistoryEntry>();
        public int Offset { get; private set; } = 0;

        public event Action Changed;

        public void LoadFromDb(long? gameId = null, string keyword = "")
        {
            var rows = GameDb.QueryLines(gameId, keyword, MaxMemoryEntries);
            Items.Clear();
            foreach (var r in rows)
            {
                Items.Add(new HistoryEntry
                {
                    Id = r.Id,
                    GameId = r.GameId,
                    GameTitle = r.GameTitle,
                    Time = r.TimeUtc,
                    Speaker = r.Speaker,
                    Text = r.Text,
                    RawText = r.RawText,
                    HookCode = r.HookCode
                });
            }
            Offset = 0;
            Changed?.Invoke();
        }

        public bool IsDuplicateLatest(string speaker, string text)
        {
            if (Items.Count == 0) return false;
            return Items[0].Text == text && Items[0].Speaker == (speaker ?? "");
        }

        public void AddProcessed(long gameId, string gameTitle, string speaker, string text, string rawText, string hookCode, string hookName)
        {
            speaker = (speaker ?? "").Trim();
            text = (text ?? "").Trim();
            if (string.IsNullOrEmpty(text)) return;
            if (IsDuplicateLatest(speaker, text)) return;

            long id = GameDb.InsertLine(gameId, gameTitle, speaker, text, rawText, hookCode, hookName);
            Items.Insert(0, new HistoryEntry
            {
                Id = id,
                GameId = gameId,
                GameTitle = gameTitle ?? "",
                Time = DateTime.UtcNow,
                Speaker = speaker,
                Text = text,
                RawText = rawText ?? "",
                HookCode = hookCode ?? ""
            });
            if (Items.Count > MaxMemoryEntries) Items.RemoveAt(Items.Count - 1);
            Offset = 0;
            Changed?.Invoke();
        }

        public (string speaker, string text, int offset, int total)? Step(int delta)
        {
            if (Items.Count == 0) return null;
            int next = Math.Clamp(Offset + delta, 0, Items.Count - 1);
            Offset = next;
            return (Items[next].Speaker, Items[next].Text, Offset, Items.Count);
        }

        public void ResetCursor() => Offset = 0;

        public void Clear(long? gameId = null)
        {
            GameDb.ClearLines(gameId);
            LoadFromDb(gameId);
        }

        public void ExportTxt(string path, long? gameId = null) => GameDb.ExportLinesTxt(path, gameId);

        public List<HistoryEntry> Filter(long? gameId, string q)
        {
            var rows = GameDb.QueryLines(gameId, q, MaxMemoryEntries);
            return rows.Select(r => new HistoryEntry
            {
                Id = r.Id,
                GameId = r.GameId,
                GameTitle = r.GameTitle,
                Time = r.TimeUtc,
                Speaker = r.Speaker,
                Text = r.Text,
                RawText = r.RawText,
                HookCode = r.HookCode
            }).ToList();
        }
    }
}
'@

# 6. TextScriptEngine.cs (Jint per-game script pipeline)
Write-Utf8 (Join-Path $appDir "TextScriptEngine.cs") @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Jint;

namespace LunaShell
{
    public class TextScriptInput
    {
        public string raw { get; set; } = "";
        public string hookName { get; set; } = "";
        public string hookCode { get; set; } = "";
        public string exe { get; set; } = "";
        public string gameTitle { get; set; } = "";
        public string prevRaw { get; set; } = "";
        public string prevText { get; set; } = "";
        public string prevSpeaker { get; set; } = "";
    }

    public class TextProcessResult
    {
        public bool drop { get; set; }
        public string speaker { get; set; } = "";
        public string text { get; set; } = "";
    }

    public static class TextScriptEngine
    {
        private class ScriptRuntime
        {
            public Engine Engine;
            public string PrevRaw = "";
            public string PrevText = "";
            public string PrevSpeaker = "";
            public DateTime LastErrorLog = DateTime.MinValue;
        }

        private static readonly object _lock = new object();
        private static readonly Dictionary<string, ScriptRuntime> _cache = new Dictionary<string, ScriptRuntime>(StringComparer.OrdinalIgnoreCase);
        private static FileSystemWatcher _watcher;
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string ScriptsDir => Path.Combine(AppContext.BaseDirectory, "scripts");
        public static string GamesScriptsDir => Path.Combine(ScriptsDir, "games");
        public static string DefaultScriptPath => Path.Combine(ScriptsDir, "default.js");

        private const string DefaultScriptContent = @"// LunaShell \u6bcf\u6e38\u620f\u88f8\u6587\u672c\u7f16\u8f91\u7ba1\u9053\uff08\u4fdd\u5b58\u5373\u70ed\u91cd\u8f7d\uff0c\u5165\u5e93\u524d\u6267\u884c\uff09
// ctx = { raw, hookName, hookCode, exe, gameTitle, prevRaw, prevText, prevSpeaker, state }
// \u8fd4\u56de\uff1a{ drop: false, speaker: '', text: '...' } \u6216 { drop: true } \u4e22\u5f03\u672c\u6761
function process(ctx) {
  if (!ctx || typeof ctx.raw !== 'string') return { drop: true };
  let s = ctx.raw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
  if (!s) return { drop: true };

  // \u793a\u4f8b 1\uff1a\u62c6\u5206\u3010\u8bf4\u8bdd\u4eba\u3011\u4e0e\u53f0\u8bcd\uff08\u65c1\u767d\u4e0d\u5339\u914d\u5219 speaker \u4e3a\u7a7a\uff09
  let m = s.match(/^[\u3010\[]([^\u3011\]]{1,24})[\u3011\]]\s*([\s\S]+)$/);
  if (m) return { speaker: m[1].trim(), text: m[2].trim() };

  // \u793a\u4f8b 2\uff1a\u62c6\u5206 \u201c\u8bf4\u8bdd\u4eba\u300c\u53f0\u8bcd\u300d\u201d
  m = s.match(/^([^\u300c\u300e\uff08(\n]{1,20})\n?([\u300c\u300e][\s\S]+[\u300d\u300f])$/);
  if (m) return { speaker: m[1].trim(), text: m[2].trim() };

  // \u65c1\u767d / \u65e0\u8bf4\u8bdd\u4eba
  return { speaker: '', text: s };
}
";

        public static void EnsureDefaultScript()
        {
            Directory.CreateDirectory(ScriptsDir);
            Directory.CreateDirectory(GamesScriptsDir);
            if (!File.Exists(DefaultScriptPath))
                File.WriteAllText(DefaultScriptPath, DefaultScriptContent, Utf8NoBom);
        }

        public static string GetGameScriptPath(GameRecord game, bool createIfMissing)
        {
            EnsureDefaultScript();
            if (game == null || game.Id <= 0) return DefaultScriptPath;

            string rel = !string.IsNullOrWhiteSpace(game.ScriptFile)
                ? game.ScriptFile
                : Path.Combine("scripts", "games", $"game_{game.Id}.js");
            string full = Path.IsPathRooted(rel) ? rel : Path.Combine(AppContext.BaseDirectory, rel);

            if (createIfMissing && !File.Exists(full))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.Copy(DefaultScriptPath, full, false);
                game.ScriptFile = rel;
                GameDb.UpsertGame(game);
            }
            return File.Exists(full) ? full : DefaultScriptPath;
        }

        public static void StartWatcher()
        {
            EnsureDefaultScript();
            if (_watcher != null) return;
            try
            {
                _watcher = new FileSystemWatcher(ScriptsDir, "*.js")
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                FileSystemEventHandler invalidate = (_, e) =>
                {
                    lock (_lock)
                    {
                        if (e != null && !string.IsNullOrEmpty(e.FullPath))
                            _cache.Remove(e.FullPath);
                        else
                            _cache.Clear();
                    }
                    AppLog.Write($"[TextScript] \u68c0\u6d4b\u5230\u811a\u672c\u53d8\u66f4\uff0c\u5df2\u70ed\u91cd\u8f7d: {e?.Name}");
                };
                _watcher.Changed += invalidate;
                _watcher.Created += invalidate;
                _watcher.Deleted += invalidate;
                _watcher.Renamed += (_, __) => { lock (_lock) _cache.Clear(); };
            }
            catch { }
        }

        public static void StopWatcher()
        {
            try { _watcher?.Dispose(); _watcher = null; } catch { }
        }

        public static TextProcessResult Process(GameRecord game, string rawText, string hookName, string hookCode, string exeName)
        {
            string scriptPath = GetGameScriptPath(game, false);
            lock (_lock)
            {
                if (!_cache.TryGetValue(scriptPath, out var rt))
                {
                    rt = BuildRuntime(scriptPath);
                    _cache[scriptPath] = rt;
                }
                if (rt.Engine == null)
                {
                    return new TextProcessResult { drop = false, speaker = "", text = (rawText ?? "").Trim() };
                }

                try
                {
                    rt.Engine.ResetConstraints();
                    rt.Engine.SetValue("__in", new TextScriptInput
                    {
                        raw = rawText ?? "",
                        hookName = hookName ?? "",
                        hookCode = hookCode ?? "",
                        exe = exeName ?? (game?.ExeName ?? ""),
                        gameTitle = game?.Title ?? "",
                        prevRaw = rt.PrevRaw,
                        prevText = rt.PrevText,
                        prevSpeaker = rt.PrevSpeaker
                    });

                    string json = rt.Engine.Evaluate(@"
(function(){
  if (typeof process !== 'function') return JSON.stringify({ drop: false, speaker: '', text: __in.raw });
  var r = process({
    raw: __in.raw,
    hookName: __in.hookName,
    hookCode: __in.hookCode,
    exe: __in.exe,
    gameTitle: __in.gameTitle,
    prevRaw: __in.prevRaw,
    prevText: __in.prevText,
    prevSpeaker: __in.prevSpeaker,
    state: __state
  });
  if (r == null) return JSON.stringify({ drop: true, speaker: '', text: '' });
  if (typeof r === 'string') return JSON.stringify({ drop: false, speaker: '', text: r });
  return JSON.stringify({
    drop: !!r.drop,
    speaker: r.speaker != null ? String(r.speaker) : '',
    text: r.text != null ? String(r.text) : ''
  });
})()").AsString();

                    var res = JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { text = rawText ?? "" };
                    rt.PrevRaw = rawText ?? "";
                    if (!res.drop && !string.IsNullOrWhiteSpace(res.text))
                    {
                        rt.PrevText = res.text;
                        rt.PrevSpeaker = res.speaker ?? "";
                    }
                    return res;
                }
                catch (Exception ex)
                {
                    if ((DateTime.UtcNow - rt.LastErrorLog).TotalSeconds > 3)
                    {
                        rt.LastErrorLog = DateTime.UtcNow;
                        AppLog.Write($"[TextScript Error] {Path.GetFileName(scriptPath)}: {ex.Message}");
                    }
                    return new TextProcessResult { drop = false, speaker = "", text = (rawText ?? "").Trim() };
                }
            }
        }

        private static ScriptRuntime BuildRuntime(string scriptPath)
        {
            var rt = new ScriptRuntime();
            try
            {
                string code = File.ReadAllText(scriptPath, Utf8NoBom);
                var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
                engine.Execute("var __state = {};");
                engine.Execute(code);
                rt.Engine = engine;
            }
            catch (Exception ex)
            {
                AppLog.Write($"[TextScript Load Error] {Path.GetFileName(scriptPath)}: {ex.Message}");
            }
            return rt;
        }
    }
}
'@

# 7. VndbClient.cs
Write-Utf8 (Join-Path $appDir "VndbClient.cs") @'
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace LunaShell
{
    public class VndbEntry
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string AltTitle { get; set; } = "";
        public string Released { get; set; } = "";
        public string Developer { get; set; } = "";
        public string ImageUrl { get; set; } = "";
        public string Description { get; set; } = "";
        public string DisplayTitle => string.IsNullOrWhiteSpace(AltTitle) ? Title : $"{AltTitle} ({Title})";
        public string Meta => string.Join(" \u00b7 ", new[] { Id, Developer, Released }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    public static class VndbClient
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        static VndbClient()
        {
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("LunaShell/2.0");
        }

        public static async Task<List<VndbEntry>> SearchAsync(string query)
        {
            query = (query ?? "").Trim();
            if (string.IsNullOrEmpty(query)) return new List<VndbEntry>();

            object filters = Regex.IsMatch(query, @"^v\d+$", RegexOptions.IgnoreCase)
                ? new object[] { "id", "=", query.ToLowerInvariant() }
                : new object[] { "search", "=", query };

            var payload = new
            {
                filters,
                fields = "id, title, alttitle, released, image.url, developers{id, name}, description",
                results = 12
            };

            string json = JsonSerializer.Serialize(payload);
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.vndb.org/kana/vn");
            req.Content = new StringContent(json, Encoding.UTF8, "application/json");
            using var resp = await _http.SendAsync(req);
            resp.EnsureSuccessStatusCode();
            string body = await resp.Content.ReadAsStringAsync();

            var list = new List<VndbEntry>();
            using var doc = JsonDocument.Parse(body);
            if (!doc.RootElement.TryGetProperty("results", out var results)) return list;

            foreach (var item in results.EnumerateArray())
            {
                string id = item.TryGetProperty("id", out var pId) ? (pId.GetString() ?? "") : "";
                string title = item.TryGetProperty("title", out var pT) ? (pT.GetString() ?? "") : "";
                string alt = item.TryGetProperty("alttitle", out var pA) && pA.ValueKind == JsonValueKind.String ? (pA.GetString() ?? "") : "";
                string rel = item.TryGetProperty("released", out var pR) && pR.ValueKind == JsonValueKind.String ? (pR.GetString() ?? "") : "";
                string desc = item.TryGetProperty("description", out var pD) && pD.ValueKind == JsonValueKind.String ? (pD.GetString() ?? "") : "";
                string img = "";
                if (item.TryGetProperty("image", out var pImg) && pImg.ValueKind == JsonValueKind.Object &&
                    pImg.TryGetProperty("url", out var pUrl) && pUrl.ValueKind == JsonValueKind.String)
                {
                    img = pUrl.GetString() ?? "";
                }
                string dev = "";
                if (item.TryGetProperty("developers", out var pDevs) && pDevs.ValueKind == JsonValueKind.Array)
                {
                    var names = new List<string>();
                    foreach (var d in pDevs.EnumerateArray())
                    {
                        if (d.TryGetProperty("name", out var dn) && dn.ValueKind == JsonValueKind.String)
                            names.Add(dn.GetString());
                    }
                    dev = string.Join(", ", names);
                }

                list.Add(new VndbEntry
                {
                    Id = id,
                    Title = title,
                    AltTitle = alt,
                    Released = rel,
                    Developer = dev,
                    ImageUrl = img,
                    Description = Regex.Replace(desc, @"\[/?[a-z]+(=[^\]]+)?\]", "", RegexOptions.IgnoreCase)
                });
            }
            return list;
        }

        public static async Task<string> DownloadCoverAsync(string imageUrl, string vndbId)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || string.IsNullOrWhiteSpace(vndbId)) return "";
            GameDb.Init();
            string ext = Path.GetExtension(new Uri(imageUrl).AbsolutePath);
            if (string.IsNullOrWhiteSpace(ext) || ext.Length > 5) ext = ".jpg";
            string relPath = Path.Combine("data", "covers", $"{vndbId}{ext}");
            string fullPath = Path.Combine(AppContext.BaseDirectory, relPath);
            byte[] bytes = await _http.GetByteArrayAsync(imageUrl);
            File.WriteAllBytes(fullPath, bytes);
            return relPath;
        }
    }
}
'@

# 8. VndbSearchWindow.xaml & .cs
Write-Utf8 (Join-Path $appDir "VndbSearchWindow.xaml") @'
<Window x:Class="LunaShell.VndbSearchWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="VNDB \u522e\u524a\u641c\u7d22"
        WindowStyle="None" ResizeMode="CanResize"
        Width="760" Height="540" MinWidth="600" MinHeight="420"
        Background="{StaticResource JbBgBase}"
        Foreground="{StaticResource JbText}"
        WindowStartupLocation="CenterOwner">
    <WindowChrome.WindowChrome>
        <WindowChrome CaptionHeight="34" ResizeBorderThickness="5" GlassFrameThickness="0" CornerRadius="0" />
    </WindowChrome.WindowChrome>
    <Border BorderBrush="{StaticResource JbBorder}" BorderThickness="1">
        <Grid>
            <Grid.RowDefinitions>
                <RowDefinition Height="34" />
                <RowDefinition Height="Auto" />
                <RowDefinition Height="*" />
                <RowDefinition Height="Auto" />
            </Grid.RowDefinitions>

            <DockPanel Grid.Row="0" Background="{StaticResource JbBgHeader}">
                <Button DockPanel.Dock="Right" Content="\u2715" Style="{StaticResource JbWinCloseBtn}" Height="34" WindowChrome.IsHitTestVisibleInChrome="True" Click="Cancel_Click" />
                <TextBlock Text="VNDB \u6e38\u620f\u5143\u6570\u636e\u522e\u524a (api.vndb.org)" VerticalAlignment="Center" Margin="12,0,0,0" FontWeight="SemiBold" FontSize="12.5" />
            </DockPanel>

            <DockPanel Grid.Row="1" Margin="12,10,12,8">
                <Button x:Name="SearchBtn" DockPanel.Dock="Right" Content="\u641c\u7d22" Style="{StaticResource JbPrimaryBtn}" Margin="8,0,0,0" Padding="14,5" Click="Search_Click" />
                <TextBox x:Name="QueryBox" Style="{StaticResource JbTextBox}" KeyDown="QueryBox_KeyDown" ToolTip="\u8f93\u5165\u6e38\u620f\u540d\u6216 VNDB ID\uff08\u5982 v17\uff09" />
            </DockPanel>

            <Grid Grid.Row="2" Margin="12,0,12,8">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="*" />
                    <ColumnDefinition Width="10" />
                    <ColumnDefinition Width="260" />
                </Grid.ColumnDefinitions>
                <Border Grid.Column="0" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                    <ListBox x:Name="ResultsList" Background="Transparent" BorderThickness="0" Padding="3"
                             ItemContainerStyle="{StaticResource JbListBoxItem}"
                             SelectionChanged="ResultsList_SelectionChanged"
                             MouseDoubleClick="ResultsList_DoubleClick">
                        <ListBox.ItemTemplate>
                            <DataTemplate>
                                <StackPanel>
                                    <TextBlock Text="{Binding DisplayTitle}" Foreground="{StaticResource JbText}" FontSize="13" TextTrimming="CharacterEllipsis" />
                                    <TextBlock Text="{Binding Meta}" Foreground="{StaticResource JbTextMuted}" FontSize="11" />
                                </StackPanel>
                            </DataTemplate>
                        </ListBox.ItemTemplate>
                    </ListBox>
                </Border>
                <Border Grid.Column="2" Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6" Padding="10">
                    <ScrollViewer VerticalScrollBarVisibility="Auto">
                        <StackPanel>
                            <TextBlock x:Name="PreviewTitle" Text="\u8bf7\u9009\u62e9\u4e00\u4e2a\u6761\u76ee" FontWeight="SemiBold" FontSize="13" TextWrapping="Wrap" Margin="0,0,0,6" />
                            <TextBlock x:Name="PreviewMeta" Text="" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" TextWrapping="Wrap" Margin="0,0,0,8" />
                            <TextBlock x:Name="PreviewDesc" Text="" Foreground="{StaticResource JbText}" FontSize="12" TextWrapping="Wrap" />
                        </StackPanel>
                    </ScrollViewer>
                </Border>
            </Grid>

            <DockPanel Grid.Row="3" Margin="12,0,12,12">
                <TextBlock x:Name="StatusText" Text="\u652f\u6301\u641c\u7d22\u6e38\u620f\u540d\u6216\u76f4\u63a5\u8f93\u5165 VNDB ID\uff08\u5982 v12345\uff09" Foreground="{StaticResource JbTextMuted}" VerticalAlignment="Center" FontSize="11.5" />
                <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                    <Button Content="\u53d6\u6d88" Style="{StaticResource JbBtn}" Margin="0,0,8,0" Click="Cancel_Click" />
                    <Button Content="\u5e94\u7528\u5e76\u4e0b\u8f7d\u5c01\u9762" Style="{StaticResource JbPrimaryBtn}" Click="Apply_Click" />
                </StackPanel>
            </DockPanel>
        </Grid>
    </Border>
</Window>
'@

Write-Utf8 (Join-Path $appDir "VndbSearchWindow.xaml.cs") @'
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public partial class VndbSearchWindow : Window
    {
        public VndbEntry SelectedEntry { get; private set; }

        public VndbSearchWindow(string initialQuery = "")
        {
            InitializeComponent();
            QueryBox.Text = initialQuery ?? "";
            Loaded += async (_, __) =>
            {
                QueryBox.Focus();
                QueryBox.SelectAll();
                if (!string.IsNullOrWhiteSpace(QueryBox.Text))
                    await DoSearchAsync();
            };
        }

        private async System.Threading.Tasks.Task DoSearchAsync()
        {
            string q = (QueryBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q)) return;
            SearchBtn.IsEnabled = false;
            StatusText.Text = "\u6b63\u5728\u67e5\u8be2 VNDB...";
            try
            {
                var res = await VndbClient.SearchAsync(q);
                ResultsList.ItemsSource = res;
                StatusText.Text = res.Count > 0 ? $"\u627e\u5230 {res.Count} \u6761\u7ed3\u679c" : "\u672a\u627e\u5230\u5339\u914d\u6761\u76ee";
                if (res.Count > 0) ResultsList.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                StatusText.Text = $"\u67e5\u8be2\u5931\u8d25: {ex.Message}";
            }
            finally
            {
                SearchBtn.IsEnabled = true;
            }
        }

        private async void Search_Click(object sender, RoutedEventArgs e) => await DoSearchAsync();
        private async void QueryBox_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; await DoSearchAsync(); } }

        private void ResultsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ResultsList.SelectedItem is VndbEntry entry)
            {
                PreviewTitle.Text = entry.DisplayTitle;
                PreviewMeta.Text = entry.Meta;
                PreviewDesc.Text = entry.Description;
            }
        }

        private void AcceptCurrent()
        {
            if (ResultsList.SelectedItem is not VndbEntry entry) return;
            SelectedEntry = entry;
            DialogResult = true;
            Close();
        }

        private void ResultsList_DoubleClick(object sender, MouseButtonEventArgs e) => AcceptCurrent();
        private void Apply_Click(object sender, RoutedEventArgs e) => AcceptCurrent();
        private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    }
}
'@

# 9. GameLauncher.cs (Configurable Locale Emulator / custom template + Auto-Attach)
Write-Utf8 (Join-Path $appDir "GameLauncher.cs") @'
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LunaHookCore;

namespace LunaShell
{
    public static class GameLauncher
    {
        public static string DetectLeProcPath()
        {
            var cfgPath = SharedWebViewEnv.Config.LeProcPath;
            if (!string.IsNullOrWhiteSpace(cfgPath) && File.Exists(cfgPath))
                return cfgPath;

            string[] candidates =
            {
                Path.Combine(AppContext.BaseDirectory, "LocaleEmulator", "LEProc.exe"),
                Path.Combine(AppContext.BaseDirectory, "LEProc.exe"),
                @"C:\tool\Locale.Emulator\LEProc.exe",
                @"C:\tool\LocaleEmulator\LEProc.exe",
                @"C:\Program Files\Locale Emulator\LEProc.exe",
                @"C:\Program Files (x86)\Locale Emulator\LEProc.exe"
            };
            return candidates.FirstOrDefault(File.Exists) ?? "";
        }

        private static (string file, string args) SplitCommandLine(string cmd)
        {
            cmd = (cmd ?? "").Trim();
            if (string.IsNullOrEmpty(cmd)) return ("", "");
            if (cmd.StartsWith("\""))
            {
                int end = cmd.IndexOf('"', 1);
                if (end > 1)
                    return (cmd.Substring(1, end - 1), cmd.Substring(end + 1).Trim());
            }
            int sp = cmd.IndexOf(' ');
            if (sp > 0)
                return (cmd.Substring(0, sp), cmd.Substring(sp + 1).Trim());
            return (cmd, "");
        }

        public static void LaunchAndWatch(
            GameRecord game,
            Action<string> log,
            Action<uint, long, bool> onReadyToAttach)
        {
            if (game == null || string.IsNullOrWhiteSpace(game.ExePath) || !File.Exists(game.ExePath))
                throw new FileNotFoundException($"\u627e\u4e0d\u5230\u6e38\u620f EXE: {game?.ExePath}");

            string exe = game.ExePath;
            string dir = Path.GetDirectoryName(exe) ?? AppContext.BaseDirectory;
            string exeNameNoExt = Path.GetFileNameWithoutExtension(exe);
            string extraArgs = game.LaunchArgs ?? "";
            string leProc = DetectLeProcPath();
            string profile = !string.IsNullOrWhiteSpace(game.LeProfile) ? game.LeProfile : (SharedWebViewEnv.Config.DefaultLeProfile ?? "");

            string template = !string.IsNullOrWhiteSpace(game.CustomLaunchCmd)
                ? game.CustomLaunchCmd
                : (game.UseLe ? SharedWebViewEnv.Config.DefaultLaunchTemplate : "");

            ProcessStartInfo psi;
            if (!string.IsNullOrWhiteSpace(template))
            {
                string expanded = template
                    .Replace("{exe}", exe)
                    .Replace("{dir}", dir)
                    .Replace("{args}", extraArgs)
                    .Replace("{le}", leProc)
                    .Replace("{profile}", profile)
                    .Trim();
                var (f, a) = SplitCommandLine(expanded);
                if (string.IsNullOrEmpty(f))
                    throw new InvalidOperationException("\u81ea\u5b9a\u4e49\u542f\u52a8\u547d\u4ee4\u65e0\u6548");
                psi = new ProcessStartInfo
                {
                    FileName = f,
                    Arguments = a,
                    WorkingDirectory = dir,
                    UseShellExecute = true
                };
                log?.Invoke($"\u6309\u81ea\u5b9a\u4e49\u6a21\u677f\u542f\u52a8: {f} {a}");
            }
            else if (game.UseLe)
            {
                if (string.IsNullOrEmpty(leProc) || !File.Exists(leProc))
                    throw new FileNotFoundException("\u672a\u627e\u5230 LEProc.exe\uff0c\u8bf7\u5728\u300c\u8bbe\u7f6e\u4e2d\u5fc3\u300d\u4e2d\u914d\u7f6e Locale Emulator \u8def\u5f84");
                string args = string.IsNullOrWhiteSpace(profile)
                    ? $"-run \"{exe}\" {extraArgs}".Trim()
                    : $"-runas \"{profile}\" \"{exe}\" {extraArgs}".Trim();
                psi = new ProcessStartInfo
                {
                    FileName = leProc,
                    Arguments = args,
                    WorkingDirectory = dir,
                    UseShellExecute = true
                };
                log?.Invoke($"\u4f7f\u7528 Locale Emulator \u542f\u52a8: {Path.GetFileName(exe)}");
            }
            else
            {
                psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = extraArgs,
                    WorkingDirectory = dir,
                    UseShellExecute = true
                };
                log?.Invoke($"\u76f4\u63a5\u542f\u52a8\u6e38\u620f: {Path.GetFileName(exe)}");
            }

            var existingPids = new HashSet<uint>(
                Process.GetProcessesByName(exeNameNoExt).Select(p => (uint)p.Id));

            Process.Start(psi);
            GameDb.UpdateLastPlayed(game.Id);

            if (!SharedWebViewEnv.Config.AutoAttachLaunchedGame) return;

            Task.Run(async () =>
            {
                for (int i = 0; i < 60; i++)
                {
                    await Task.Delay(450);
                    try
                    {
                        var procs = Process.GetProcessesByName(exeNameNoExt);
                        foreach (var p in procs)
                        {
                            uint pid = (uint)p.Id;
                            if (existingPids.Contains(pid)) continue;
                            long hwnd = Win32.FindWindowByPid(pid);
                            if (hwnd == 0) continue;
                            bool is64 = NativeInjector.IsProcess64Bit(pid);
                            onReadyToAttach?.Invoke(pid, hwnd, is64);
                            return;
                        }
                    }
                    catch { }
                }
                log?.Invoke("[\u63d0\u793a] \u8d85\u65f6\u672a\u68c0\u6d4b\u5230\u6e38\u620f\u4e3b\u7a97\u53e3\uff0c\u53ef\u5728 Hook \u5de5\u4f5c\u53f0\u624b\u52a8\u9644\u52a0");
            });
        }
    }
}
'@

# 10. OverlayWindow.xaml.cs
Write-Utf8 (Join-Path $appDir "OverlayWindow.xaml.cs") @'
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public partial class OverlayWindow : Window
    {
        private HookManager _hook;
        private HistoryStore _history;
        private WorkbenchWindow _wbWin;
        private DictBrowserWindow _dictWin;
        private CommandPaletteWindow _palette;
        private TrayIconHelper _tray;
        private GlobalHotkeyHelper _hotkeys;
        private FileSystemWatcher _animWatcher;
        private System.Threading.Timer _animReloadTimer;

        private long _gameHwnd;
        private string _currentSpeaker = "";
        private string _currentText = "";
        private double _dragStartLeft;
        private double _dragStartTop;
        private bool _exiting;
        private bool _clickThrough;
        private bool _hookPaused;

        private static string AnimScriptPath => Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");

        private const string OverlayHtml = @"
<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>
  * { box-sizing: border-box; }
  html, body { margin: 0; padding: 0; background: transparent; overflow: hidden; font-family: 'Yu Gothic UI', 'Meiryo', 'Noto Sans JP', sans-serif; }
  #root { display: inline-flex; align-items: flex-start; gap: 5px; padding: 3px; position: relative; }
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
    <div id='drag' class='btn' title='\u62d6\u52a8\u60ac\u6d6e\u7a97'>\u283f</div>
    <div id='pal' class='btn' title='\u547d\u4ee4\u9762\u677f'>\u2318</div>
    <div id='wb' class='btn' title='\u5de5\u4f5c\u53f0 (\u6e38\u620f\u5e93/Hook/\u53f0\u8bcd\u5e93/\u8bbe\u7f6e)'>\u25a4</div>
    <div id='shot' class='btn' title='\u622a\u56fe'>\ud83d\udcf7</div>
    <div id='dict' class='btn' title='\u67e5\u8bcd\u6d4f\u89c8\u5668'>\ud83d\udcd6</div>
    <div id='copy' class='btn' title='\u590d\u5236\u5f53\u524d\u53f0\u8bcd'>\u29c9</div>
    <div id='close' class='btn' title='\u9000\u51fa LunaShell'>\u2715</div>
  </div>
  <div id='content-col'>
    <div id='speaker'></div>
    <div id='text-wrap'>
      <div id='text'>LunaShell \u5df2\u5c31\u7eea \u00b7 \u70b9 \u25a4 \u542f\u52a8\u6216\u9644\u52a0\u6e38\u620f</div>
      <div id='hist-badge'></div>
      <div id='bubble'>\u67e5</div>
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
      textEl.style.fontSize = e.data.fontSize + 'px';
      textEl.style.webkitTextStroke = e.data.strokeWidth + 'px #000';
      textEl.style.maxWidth = e.data.maxWidth + 'px';
      speakerEl.style.fontSize = Math.max(12, Math.round(e.data.fontSize * 0.54)) + 'px';
      textEl.style.background = `rgba(30,31,34,${e.data.bgOpacity})`;
      textEl.style.borderColor = e.data.bgOpacity > 0.05 ? 'rgba(255,255,255,0.08)' : 'transparent';
      document.body.classList.toggle('autohide', !!e.data.autoHideBar);
    } else if (e.data.type === 'toast') {
      showToast(e.data.msg);
    }
  });
</script>
</body></html>";

        public const string DefaultAnimJs = @"// LunaShell \u60ac\u6d6e\u7a97\u8868\u73b0\u5c42\u6253\u5b57\u673a\u52a8\u753b\u811a\u672c\uff08\u4fdd\u5b58\u540e\u81ea\u52a8\u70ed\u91cd\u8f7d\uff09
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
    if (sp) {
      speakerEl.textContent = sp;
      speakerEl.style.display = 'inline-block';
    } else {
      speakerEl.textContent = '';
      speakerEl.style.display = 'none';
    }
    this.render(textEl, payload && payload.text ? String(payload.text) : '', cfg);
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
      else if (/[\u3002\uff01\uff1f\u2026!?]/.test(item.ch)) delay = Math.round(baseMs * 2.2);
      else if (/[\u3001\uff0c,]/.test(item.ch)) delay = Math.round(baseMs * 1.4);

      this._timer = setTimeout(step, delay);
    };
    this._timer = setTimeout(step, 0);
  }
};";

        public OverlayWindow()
        {
            InitializeComponent();
            Topmost = SharedWebViewEnv.Config.Topmost;
            RestorePositionSafe();
            Loaded += async (_, __) => await InitAsync();
        }

        private static void EnsureDefaultAnimScript()
        {
            if (!File.Exists(AnimScriptPath))
                File.WriteAllText(AnimScriptPath, DefaultAnimJs, new UTF8Encoding(false));
        }

        private async Task LoadAnimScriptAsync(bool notify)
        {
            try
            {
                EnsureDefaultAnimScript();
                if (OverlayView.CoreWebView2 == null) return;
                string js = File.ReadAllText(AnimScriptPath, new UTF8Encoding(false));
                var res = await OverlayView.CoreWebView2.ExecuteScriptWithResultAsync(js);
                if (!res.Succeeded)
                {
                    AppLog.Write($"[overlay_anim.js] {res.Exception?.Message ?? "Script error"}");
                    if (notify) ShowToast("overlay_anim.js \u8bed\u6cd5\u9519\u8bef");
                    return;
                }
                if (notify) ShowToast("\u5df2\u70ed\u91cd\u8f7d overlay_anim.js");
            }
            catch (Exception ex) { AppLog.Write($"[overlay_anim.js] {ex.Message}"); }
        }

        private void WatchAnimScript()
        {
            try
            {
                EnsureDefaultAnimScript();
                _animWatcher = new FileSystemWatcher(AppContext.BaseDirectory, "overlay_anim.js")
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                FileSystemEventHandler onChanged = (_, __) =>
                {
                    _animReloadTimer?.Dispose();
                    _animReloadTimer = new System.Threading.Timer(_ =>
                    {
                        Dispatcher.BeginInvoke(async () => await LoadAnimScriptAsync(true));
                    }, null, 180, System.Threading.Timeout.Infinite);
                };
                _animWatcher.Changed += onChanged;
                _animWatcher.Created += onChanged;
                _animWatcher.Renamed += (_, __) => onChanged(null, null);
            }
            catch { }
        }

        private void RestorePositionSafe()
        {
            double l = SharedWebViewEnv.Config.OverlayLeft;
            double t = SharedWebViewEnv.Config.OverlayTop;
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (l < vx - 20 || l > vx + vw - 60 || t < vy - 20 || t > vy + vh - 40) { ResetPosition(); return; }
            Left = l; Top = t;
        }

        private void ResetPosition()
        {
            Left = Math.Max(40, (SystemParameters.PrimaryScreenWidth - Width) / 2);
            Top = Math.Max(40, SystemParameters.PrimaryScreenHeight - 200);
            SharedWebViewEnv.Config.OverlayLeft = Left;
            SharedWebViewEnv.Config.OverlayTop = Top;
            SharedWebViewEnv.SaveConfig();
            Show(); Activate();
            ShowToast("\u5df2\u91cd\u7f6e\u60ac\u6d6e\u7a97\u4f4d\u7f6e");
        }

        private void PostJson(object obj)
        {
            if (OverlayView.CoreWebView2 != null)
                OverlayView.CoreWebView2.PostWebMessageAsJson(JsonSerializer.Serialize(obj));
        }

        private void ShowToast(string msg) => PostJson(new { type = "toast", msg });

        private void ApplyStyleToOverlay()
        {
            var c = SharedWebViewEnv.Config;
            Topmost = c.Topmost;
            PostJson(new
            {
                type = "style",
                fontSize = c.FontSize,
                strokeWidth = c.StrokeWidth,
                maxWidth = c.MaxWidth,
                bgOpacity = c.BgOpacity,
                autoHideBar = c.AutoHideToolbar,
                typewriterEnabled = c.TypewriterEnabled,
                typewriterSpeedMs = c.TypewriterSpeedMs,
                typewriterFade = c.TypewriterFade,
                typewriterIncremental = c.TypewriterIncremental
            });
        }

        private void ApplyGlobalHotkeys()
        {
            _hotkeys?.UnregisterAll();
            if (!SharedWebViewEnv.Config.EnableGlobalHotkeys || _hotkeys == null) return;

            void Reg(string action, Action cb, string label)
            {
                string hk = SharedWebViewEnv.GetHotkey(action);
                if (!string.IsNullOrWhiteSpace(hk))
                    _hotkeys.Register(hk, () => Dispatcher.Invoke(cb), label);
            }

            Reg("toggle_overlay", ToggleOverlay, "\u663e\u793a/\u9690\u85cf\u60ac\u6d6e\u7a97");
            Reg("open_palette", () => _palette?.Open(), "\u547d\u4ee4\u9762\u677f");
            Reg("toggle_dict", () => { if (_dictWin.IsVisible) _dictWin.ReturnToGame(); else _ = DoLookupAsync(""); }, "\u5207\u6362\u67e5\u8bcd\u6d4f\u89c8\u5668");
            Reg("prev_line", () => StepBacklog(1), "\u4e0a\u4e00\u53e5\u53f0\u8bcd");
            Reg("next_line", () => StepBacklog(-1), "\u4e0b\u4e00\u53e5\u53f0\u8bcd");
            Reg("skip_anim", SkipAnimation, "\u8df3\u8fc7\u6253\u5b57\u673a\u52a8\u753b");
            Reg("copy_line", CopyCurrentLine, "\u590d\u5236\u5f53\u524d\u53f0\u8bcd");
            Reg("lookup_clipboard", LookupClipboardOrCurrent, "\u67e5\u526a\u8d34\u677f/\u5f53\u524d\u53e5");
            Reg("toggle_passthrough", ToggleClickThrough, "\u60ac\u6d6e\u7a97\u9f20\u6807\u7a7f\u900f");
            Reg("toggle_pause_hook", TogglePauseHook, "\u6682\u505c/\u6062\u590d Hook");
            Reg("open_workbench", () => { _wbWin.Show(); _wbWin.Activate(); }, "\u6253\u5f00\u5de5\u4f5c\u53f0");
            Reg("screenshot", () => { Win32.SendAltShiftS(); ShowToast("\u5df2\u53d1\u9001\u622a\u56fe\u70ed\u952e"); }, "\u622a\u56fe");
        }

        private void ToggleOverlay()
        {
            if (IsVisible) Hide(); else { Show(); Activate(); }
        }

        private void ToggleClickThrough()
        {
            _clickThrough = !_clickThrough;
            var hwnd = new WindowInteropHelper(this).Handle;
            Win32.SetClickThrough(hwnd, _clickThrough);
            PostJson(new { type = "passthrough", enabled = _clickThrough });
            ShowToast(_clickThrough ? "\u5df2\u5f00\u542f\u9f20\u6807\u7a7f\u900f" : "\u5df2\u5173\u95ed\u9f20\u6807\u7a7f\u900f");
        }

        private void TogglePauseHook()
        {
            _hookPaused = !_hookPaused;
            ShowToast(_hookPaused ? "\u5df2\u6682\u505c Hook \u6355\u83b7" : "\u5df2\u6062\u590d Hook \u6355\u83b7");
        }

        private void SkipAnimation() => PostJson(new { type = "skip_anim" });

        private void StepBacklog(int delta)
        {
            var step = _history.Step(delta);
            if (!step.HasValue) return;
            string b = step.Value.offset == 0 ? "" : $"\u5386\u53f2 -{step.Value.offset}/{step.Value.total}";
            PushTextToOverlay(step.Value.speaker, step.Value.text, b);
        }

        private void CopyCurrentLine()
        {
            if (string.IsNullOrEmpty(_currentText)) return;
            try
            {
                Clipboard.SetText(_currentText);
                ShowToast("\u5df2\u590d\u5236\u5f53\u524d\u53f0\u8bcd");
            }
            catch { }
        }

        private void LookupClipboardOrCurrent()
        {
            string w = "";
            try { if (Clipboard.ContainsText()) w = (Clipboard.GetText() ?? "").Trim(); } catch { }
            if (string.IsNullOrEmpty(w)) w = _currentText;
            _ = DoLookupAsync(w);
        }

        private void PushTextToOverlay(string speaker, string text, string badge = "")
        {
            _currentSpeaker = speaker ?? "";
            _currentText = text ?? "";
            PostJson(new { type = "text", speaker = _currentSpeaker, text = _currentText, badge });
        }

        private async Task DoLookupAsync(string word)
        {
            word = (word ?? "").Trim();
            if (!string.IsNullOrEmpty(word))
            {
                try { Clipboard.SetText(word); } catch { }
                if (SharedWebViewEnv.Config.AutoMinimizeOnLookup)
                    Win32.Minimize(_gameHwnd);
            }
            try
            {
                await _dictWin.LookupAsync(word, _gameHwnd);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[LookupError] {ex}");
                MessageBox.Show(ex.Message, "LunaShell Dict Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private List<PaletteCommand> BuildCommands() => new List<PaletteCommand>
        {
            new PaletteCommand { Icon = "\ud83c\udfae", Title = "\u6e38\u620f\u5e93\uff08\u8f6c\u533a\u542f\u52a8 / VNDB / \u5c01\u9762\uff09", Subtitle = "\u7ba1\u7406\u6e38\u620f\u4e0e\u4e13\u5c5e\u6587\u672c\u811a\u672c", Shortcut = SharedWebViewEnv.GetHotkey("open_workbench"), Keywords = "game library vndb le launch", Run = () => _wbWin.SwitchPage("games") },
            new PaletteCommand { Icon = "\ud83d\udd0c", Title = "Hook \u5de5\u4f5c\u53f0\uff08\u9644\u52a0\u6e38\u620f / \u7ebf\u7a0b\uff09", Subtitle = "\u7ba1\u7406\u8fdb\u7a0b\u6ce8\u5165\u4e0e HookCode", Keywords = "hook attach game", Run = () => _wbWin.SwitchPage("hook") },
            new PaletteCommand { Icon = "\ud83d\udcdc", Title = "\u53f0\u8bcd\u6570\u636e\u5e93 (SQLite Backlog)", Subtitle = "\u641c\u7d22 / \u5bfc\u51fa / \u56de\u770b\u5386\u53f2\u53e5", Keywords = "history backlog log db sqlite", Run = () => _wbWin.SwitchPage("history") },
            new PaletteCommand { Icon = "\ud83d\udcd6", Title = "\u6253\u5f00\u96f6AI\u5206\u5c4f\u67e5\u8bcd\u6d4f\u89c8\u5668", Subtitle = "Yomitan + Google\u7eaf\u7f51\u9875", Shortcut = SharedWebViewEnv.GetHotkey("toggle_dict"), Keywords = "dict browser search yomitan", Run = () => _ = DoLookupAsync("") },
            new PaletteCommand { Icon = "\u2699", Title = "\u6253\u5f00\u8bbe\u7f6e\u4e2d\u5fc3\uff08\u5916\u89c2/\u52a8\u753b/LE/\u5feb\u6377\u952e\uff09", Subtitle = "\u81ea\u5b9a\u4e49\u5168\u5c40\u5feb\u6377\u952e\u4e0e\u8f6c\u533a\u542f\u52a8\u5668", Keywords = "settings config font hotkey le", Run = () => _wbWin.SwitchPage("settings") },
            new PaletteCommand { Icon = "\u25eb", Title = "\u663e\u793a / \u9690\u85cf\u60ac\u6d6e\u539f\u6587\u7a97", Subtitle = "\u5207\u6362\u6e38\u620f\u5185\u60ac\u6d6e\u663e\u793a", Shortcut = SharedWebViewEnv.GetHotkey("toggle_overlay"), Keywords = "overlay toggle hide show", Run = ToggleOverlay },
            new PaletteCommand { Icon = "\u27a1", Title = "\u5207\u6362\u60ac\u6d6e\u7a97\u9f20\u6807\u7a7f\u900f", Subtitle = "\u9632\u6b62\u8bef\u70b9\u60ac\u6d6e\u7a97\u906e\u6321\u6e38\u620f\u64cd\u4f5c", Shortcut = SharedWebViewEnv.GetHotkey("toggle_passthrough"), Keywords = "passthrough click through", Run = ToggleClickThrough },
            new PaletteCommand { Icon = "\u23ef", Title = "\u6682\u505c / \u6062\u590d Hook \u6355\u83b7", Subtitle = "\u4e34\u65f6\u51bb\u7ed3\u5f53\u524d\u53f0\u8bcd\u663e\u793a", Shortcut = SharedWebViewEnv.GetHotkey("toggle_pause_hook"), Keywords = "pause resume hook", Run = TogglePauseHook },
            new PaletteCommand { Icon = "\ud83d\udcf7", Title = "\u622a\u56fe", Subtitle = "\u53d1\u9001\u81ea\u5b9a\u4e49\u622a\u56fe\u5feb\u6377\u952e", Shortcut = SharedWebViewEnv.GetHotkey("screenshot"), Keywords = "screenshot shot", Run = Win32.SendAltShiftS },
            new PaletteCommand { Icon = "\u29c9", Title = "\u590d\u5236\u5f53\u524d\u53f0\u8bcd", Subtitle = "\u590d\u5236\u6700\u7ec8\u53f0\u8bcd\u5230\u526a\u8d34\u677f", Shortcut = SharedWebViewEnv.GetHotkey("copy_line"), Keywords = "copy", Run = CopyCurrentLine },
            new PaletteCommand { Icon = "\u2316", Title = "\u91cd\u7f6e\u60ac\u6d6e\u7a97\u4f4d\u7f6e", Subtitle = "\u5c06\u60ac\u6d6e\u7a97\u79fb\u56de\u4e3b\u5c4f\u5e95\u90e8\u5c45\u4e2d", Keywords = "reset position move", Run = ResetPosition },
            new PaletteCommand { Icon = "\u23fb", Title = "\u9000\u51fa LunaShell", Subtitle = "\u65ad\u5f00 Hook \u5e76\u5e72\u51c0\u9000\u51fa", Keywords = "exit quit close", Run = ExitApp },
        };

        private async Task InitAsync()
        {
            AppLog.Write("LunaShell Workbench v2 \u542f\u52a8\u4e2d...");
            GameDb.Init();
            TextScriptEngine.StartWatcher();

            OverlayView.DefaultBackgroundColor = Color.Transparent;
            var env = await SharedWebViewEnv.GetAsync();
            await OverlayView.EnsureCoreWebView2Async(env);
            await SharedWebViewEnv.EnsureYomitanAsync(OverlayView.CoreWebView2.Profile);
            OverlayView.CoreWebView2.WebMessageReceived += OnWebMessage;

            WatchAnimScript();
            OverlayView.CoreWebView2.NavigationCompleted += async (_, __) =>
            {
                await LoadAnimScriptAsync(false);
                ApplyStyleToOverlay();
            };
            OverlayView.CoreWebView2.NavigateToString(OverlayHtml);

            _history = new HistoryStore();
            _history.LoadFromDb();
            _palette = new CommandPaletteWindow(BuildCommands(), w => _ = DoLookupAsync(w));
            _dictWin = new DictBrowserWindow(() => _palette.Open());
            _hook = new HookManager();

            _wbWin = new WorkbenchWindow(
                _hook, _history,
                (rawText, hookName, hookCode, game, hwnd) =>
                {
                    if (hwnd != 0) _gameHwnd = hwnd;
                    if (_hookPaused) return null;

                    var res = TextScriptEngine.Process(game, rawText, hookName, hookCode, game?.ExeName ?? "");
                    if (res.drop) return null;

                    string sp = (res.speaker ?? "").Trim();
                    string tx = (res.text ?? "").Trim();
                    if (string.IsNullOrEmpty(tx)) return null;
                    if (_history.IsDuplicateLatest(sp, tx)) return null;

                    _history.AddProcessed(game?.Id ?? 0, game?.Title ?? "", sp, tx, rawText, hookCode, hookName);
                    PushTextToOverlay(sp, tx);
                    return (sp, tx);
                },
                (hwnd, game) =>
                {
                    if (hwnd != 0) _gameHwnd = hwnd;
                },
                (sp, tx) => PushTextToOverlay(sp, tx),
                ApplyStyleToOverlay,
                ToggleOverlay,
                () => _palette.Open(),
                w => _ = DoLookupAsync(w),
                ResetPosition,
                () => _ = _dictWin.PromptLoadYomitanAsync(),
                ApplyGlobalHotkeys,
                () => _dictWin.IsYomitanReady,
                ExitApp,
                () => _ = LoadAnimScriptAsync(true)
            );

            _dictWin.OnYomitanChanged += () => Dispatcher.BeginInvoke(() => _wbWin?.UpdateStatusBar());
            _wbWin.UpdateStatusBar();

            _tray = new TrayIconHelper(
                () => Dispatcher.Invoke(() => { _wbWin.Show(); _wbWin.Activate(); }),
                () => Dispatcher.Invoke(ToggleOverlay),
                () => Dispatcher.Invoke(() => _palette.Open()),
                () => Dispatcher.Invoke(() => _ = DoLookupAsync("")),
                () => Dispatcher.Invoke(() => _wbWin.SwitchPage("settings")),
                () => Dispatcher.Invoke(ResetPosition),
                Win32.SendAltShiftS,
                () => Dispatcher.Invoke(ExitApp)
            );

            _hotkeys = new GlobalHotkeyHelper();
            _hotkeys.Attach(this);
            ApplyGlobalHotkeys();

            _hook.InitHost64();
            if (SharedWebViewEnv.Config.ShowWorkbenchOnStart)
            {
                _wbWin.Show();
                _wbWin.Activate();
            }
            AppLog.Write("LunaShell v2 \u5c31\u7eea\u3002");
        }

        private void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;
            AppLog.Write("\u6b63\u5728\u9000\u51fa LunaShell...");
            try
            {
                SharedWebViewEnv.Config.OverlayLeft = Left;
                SharedWebViewEnv.Config.OverlayTop = Top;
                SharedWebViewEnv.SaveConfig();
            }
            catch { }
            try { _animReloadTimer?.Dispose(); _animWatcher?.Dispose(); } catch { }
            try { TextScriptEngine.StopWatcher(); } catch { }
            try { _hotkeys?.Dispose(); } catch { }
            try { _tray?.Dispose(); } catch { }
            try { _palette?.Close(); } catch { }
            try { _wbWin?.ForceClose(); } catch { }
            try { _dictWin?.ForceClose(); } catch { }
            try { _hook?.Dispose(); } catch { }
            try { Application.Current.Shutdown(); } catch { }
            Environment.Exit(0);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_exiting) { e.Cancel = true; ExitApp(); return; }
            base.OnClosing(e);
        }

        private void OnWebMessage(object sender, CoreWebView2WebMessageReceivedEventArgs e)
        {
            try
            {
                using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                var root = doc.RootElement;
                switch (root.GetProperty("action").GetString())
                {
                    case "resize":
                        Width = Math.Max(120, Math.Min(root.GetProperty("w").GetDouble(), SystemParameters.VirtualScreenWidth));
                        Height = Math.Max(48, Math.Min(root.GetProperty("h").GetDouble(), SystemParameters.VirtualScreenHeight));
                        break;
                    case "drag_start": _dragStartLeft = Left; _dragStartTop = Top; break;
                    case "drag_move":
                        Left = _dragStartLeft + root.GetProperty("dx").GetDouble();
                        Top = _dragStartTop + root.GetProperty("dy").GetDouble();
                        break;
                    case "drag_end":
                        SharedWebViewEnv.Config.OverlayLeft = Left;
                        SharedWebViewEnv.Config.OverlayTop = Top;
                        SharedWebViewEnv.SaveConfig();
                        break;
                    case "open_palette": _palette.Open(); break;
                    case "open_wb": _wbWin.Show(); _wbWin.Activate(); break;
                    case "screenshot": Win32.SendAltShiftS(); ShowToast("\u5df2\u53d1\u9001\u622a\u56fe\u70ed\u952e"); break;
                    case "open_dict": _ = DoLookupAsync(""); break;
                    case "copy_line": CopyCurrentLine(); break;
                    case "wheel": StepBacklog(root.GetProperty("delta").GetInt32()); break;
                    case "lookup": _ = DoLookupAsync(root.GetProperty("word").GetString() ?? ""); break;
                    case "exit": ExitApp(); break;
                }
            }
            catch { }
        }
    }
}
'@

# 11. WorkbenchWindow.xaml
Write-Utf8 (Join-Path $appDir "WorkbenchWindow.xaml") @'
<Window x:Class="LunaShell.WorkbenchWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="LunaShell Workbench"
        WindowStyle="None" ResizeMode="CanResize"
        Width="1120" Height="700" MinWidth="840" MinHeight="520"
        Background="{StaticResource JbBgBase}"
        Foreground="{StaticResource JbText}"
        WindowStartupLocation="CenterScreen">
    <WindowChrome.WindowChrome>
        <WindowChrome CaptionHeight="36" ResizeBorderThickness="6" GlassFrameThickness="0" CornerRadius="0" />
    </WindowChrome.WindowChrome>
    <Border x:Name="RootBorder" BorderBrush="{StaticResource JbBorder}" BorderThickness="1">
        <Grid>
            <Grid.RowDefinitions>
                <RowDefinition Height="36" />
                <RowDefinition Height="*" />
                <RowDefinition Height="24" />
            </Grid.RowDefinitions>

            <!-- Top IDE Header -->
            <DockPanel Grid.Row="0" Background="{StaticResource JbBgHeader}">
                <Border DockPanel.Dock="Bottom" Height="1" Background="{StaticResource JbBorder}" />
                <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" WindowChrome.IsHitTestVisibleInChrome="True">
                    <Button Content="\u2318 Search Everywhere  Ctrl+K" Style="{StaticResource JbBtn}" Padding="10,3" Margin="0,5,6,5"
                            FontSize="11.5" Background="#232529" Foreground="{StaticResource JbTextMuted}" Click="Palette_Click" />
                    <Button Content="\ud83d\udcf7" Style="{StaticResource JbIconBtn}" Margin="0,4,2,4" Click="Shot_Click" ToolTip="\u622a\u56fe" />
                    <Button Content="\u25eb" Style="{StaticResource JbIconBtn}" Margin="0,4,4,4" Click="ToggleOverlay_Click" ToolTip="\u663e\u793a/\u9690\u85cf\u60ac\u6d6e\u7a97" />
                    <Button Content="\u2014" Style="{StaticResource JbWinCtrlBtn}" Click="Min_Click" />
                    <Button Content="\u25a1" Style="{StaticResource JbWinCtrlBtn}" Click="Max_Click" />
                    <Button Content="\u2715" Style="{StaticResource JbWinCloseBtn}" Click="HideToTray_Click" ToolTip="\u9690\u85cf\u5230\u7cfb\u7edf\u6258\u76d8" />
                </StackPanel>
                <StackPanel Orientation="Horizontal" VerticalAlignment="Center" Margin="10,0,0,0">
                    <Border Background="{StaticResource JbAccent}" CornerRadius="5" Width="21" Height="21" Margin="0,0,8,0">
                        <TextBlock Text="L" Foreground="#FFF" FontWeight="Bold" FontSize="12.5" HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <TextBlock Text="LunaShell" FontWeight="SemiBold" FontSize="13" VerticalAlignment="Center" Margin="0,0,12,0" />
                    <Border Background="#232529" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="10" Padding="9,2">
                        <StackPanel Orientation="Horizontal">
                            <Ellipse x:Name="GameStatusDot" Width="7" Height="7" Fill="#6F737A" VerticalAlignment="Center" Margin="0,0,6,0" />
                            <TextBlock x:Name="GameStatusText" Text="\u672a\u9644\u52a0\u6e38\u620f" FontSize="11.5" Foreground="{StaticResource JbTextMuted}" VerticalAlignment="Center" />
                        </StackPanel>
                    </Border>
                </StackPanel>
            </DockPanel>

            <!-- Body -->
            <Grid Grid.Row="1">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition Width="46" />
                    <ColumnDefinition Width="*" />
                </Grid.ColumnDefinitions>

                <!-- Tool Window Strip -->
                <DockPanel Grid.Column="0" Background="{StaticResource JbBgHeader}">
                    <Border DockPanel.Dock="Right" Width="1" Background="{StaticResource JbBorder}" />
                    <StackPanel DockPanel.Dock="Bottom" HorizontalAlignment="Center" Margin="0,0,0,6">
                        <Button x:Name="NavSettings" Content="\u2699" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="settings" ToolTip="\u8bbe\u7f6e\u4e2d\u5fc3" />
                        <Button Content="\u23fb" Style="{StaticResource JbStripBtn}" Foreground="#E07A83" Click="Exit_Click" ToolTip="\u5f7b\u5e95\u9000\u51fa LunaShell" />
                    </StackPanel>
                    <StackPanel HorizontalAlignment="Center" Margin="0,6,0,0">
                        <Button x:Name="NavGames" Content="\ud83c\udfae" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="games" ToolTip="\u6e38\u620f\u7ba1\u7406\u5668" />
                        <Button x:Name="NavHook" Content="\ud83d\udd0c" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="hook" ToolTip="Hook \u5de5\u4f5c\u53f0" />
                        <Button x:Name="NavHistory" Content="\ud83d\udcdc" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="history" ToolTip="\u53f0\u8bcd\u6570\u636e\u5e93" />
                        <Button Content="\ud83d\udcd6" Style="{StaticResource JbStripBtn}" Click="OpenDict_Click" ToolTip="\u6253\u5f00\u96f6AI\u5206\u5c4f\u67e5\u8bcd\u6d4f\u89c8\u5668" />
                    </StackPanel>
                </DockPanel>

                <!-- Page 0: Game Manager -->
                <Grid x:Name="PageGames" Grid.Column="1" Margin="10">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="360" MinWidth="260" />
                        <ColumnDefinition Width="10" />
                        <ColumnDefinition Width="*" MinWidth="400" />
                    </Grid.ColumnDefinitions>

                    <DockPanel Grid.Column="0">
                        <TextBlock DockPanel.Dock="Top" Text="\u6e38\u620f\u5e93\uff08\u8f6c\u533a\u542f\u52a8 / VNDB / \u4e13\u5c5e\u6587\u672c\u811a\u672c\uff09" FontSize="12" FontWeight="SemiBold" Foreground="{StaticResource JbTextMuted}" Margin="2,0,0,6" />
                        <WrapPanel DockPanel.Dock="Top" Margin="0,0,0,6">
                            <Button Content="+ \u6dfb\u52a0 EXE" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,6,4" Click="GameAddExe_Click" />
                            <Button Content="\u4ece\u8fdb\u7a0b\u5bfc\u5165" Style="{StaticResource JbBtn}" Margin="0,0,6,4" Click="GameImportProc_Click" />
                            <Button Content="\u5220\u9664" Style="{StaticResource JbDangerBtn}" Margin="0,0,0,4" Click="GameDelete_Click" />
                        </WrapPanel>
                        <Border Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                            <ListBox x:Name="GamesList" Background="Transparent" BorderThickness="0" Padding="3"
                                     ItemContainerStyle="{StaticResource JbListBoxItem}"
                                     SelectionChanged="GamesList_SelectionChanged"
                                     MouseDoubleClick="GamesList_MouseDoubleClick">
                                <ListBox.ItemTemplate>
                                    <DataTemplate>
                                        <DockPanel Margin="2">
                                            <Border DockPanel.Dock="Left" Width="46" Height="64" CornerRadius="4" Background="#232529" Margin="0,0,10,0" ClipToBounds="True">
                                                <Image Source="{Binding CoverImage}" Stretch="UniformToFill" />
                                            </Border>
                                            <Border DockPanel.Dock="Right" Background="#232529" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="4" Padding="6,2" VerticalAlignment="Top" Margin="6,0,0,0">
                                                <TextBlock Text="{Binding LaunchBadge}" FontSize="10.5" Foreground="{StaticResource JbTextMuted}" />
                                            </Border>
                                            <StackPanel VerticalAlignment="Center">
                                                <TextBlock Text="{Binding Title}" Foreground="{StaticResource JbText}" FontWeight="SemiBold" FontSize="13" TextTrimming="CharacterEllipsis" />
                                                <TextBlock Text="{Binding Subtitle}" Foreground="{StaticResource JbTextMuted}" FontSize="11" TextTrimming="CharacterEllipsis" Margin="0,2,0,0" />
                                                <TextBlock Text="{Binding MetaLine}" Foreground="#7B808A" FontSize="10.5" TextTrimming="CharacterEllipsis" Margin="0,2,0,0" />
                                            </StackPanel>
                                        </DockPanel>
                                    </DataTemplate>
                                </ListBox.ItemTemplate>
                            </ListBox>
                        </Border>
                    </DockPanel>

                    <GridSplitter Grid.Column="1" Width="10" HorizontalAlignment="Stretch" Background="Transparent" />

                    <Border Grid.Column="2" Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6" Padding="14">
                        <ScrollViewer VerticalScrollBarVisibility="Auto">
                            <StackPanel x:Name="GameDetailPanel">
                                <DockPanel Margin="0,0,0,14">
                                    <Border DockPanel.Dock="Left" Width="120" Height="168" CornerRadius="6" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" Margin="0,0,16,0" ClipToBounds="True">
                                        <Image x:Name="DetailCoverImg" Stretch="UniformToFill" />
                                    </Border>
                                    <StackPanel>
                                        <TextBlock x:Name="DetailHeaderTitle" Text="\u8bf7\u9009\u62e9\u6216\u6dfb\u52a0\u4e00\u4e2a\u6e38\u620f" FontSize="18" FontWeight="Bold" TextWrapping="Wrap" />
                                        <TextBlock x:Name="DetailHeaderMeta" Text="" Foreground="{StaticResource JbTextMuted}" FontSize="12" Margin="0,4,0,10" TextWrapping="Wrap" />
                                        <WrapPanel Margin="0,0,0,8">
                                            <Button Content="\u25b6 \u542f\u52a8\u5e76 Hook" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,8,6" Click="GameLaunch_Click" />
                                            <Button Content="VNDB \u522e\u524a" Style="{StaticResource JbBtn}" Margin="0,0,8,6" Click="GameVndb_Click" />
                                            <Button Content="\u7f16\u8f91\u88f8\u6587\u672c\u811a\u672c" Style="{StaticResource JbBtn}" Margin="0,0,8,6" Click="GameEditScript_Click" />
                                            <Button Content="\u67e5\u770b\u53f0\u8bcd\u5e93" Style="{StaticResource JbBtn}" Margin="0,0,8,6" Click="GameViewLines_Click" />
                                            <Button Content="\u6253\u5f00\u6e38\u620f\u76ee\u5f55" Style="{StaticResource JbBtn}" Margin="0,0,0,6" Click="GameOpenFolder_Click" />
                                        </WrapPanel>
                                        <TextBlock x:Name="DetailDescText" Text="" Foreground="#B4B8C0" FontSize="11.5" TextWrapping="Wrap" MaxHeight="68" TextTrimming="CharacterEllipsis" />
                                    </StackPanel>
                                </DockPanel>

                                <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,12" />

                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="\u6e38\u620f\u6807\u9898" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailTitleBox" Style="{StaticResource JbTextBox}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="\u539f\u540d / \u522b\u540d" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailAltTitleBox" Style="{StaticResource JbTextBox}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="EXE \u8def\u5f84" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <Button DockPanel.Dock="Right" Content="\u6d4f\u89c8..." Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="GameBrowseExe_Click" />
                                    <TextBox x:Name="DetailExeBox" Style="{StaticResource JbTextBox}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="\u542f\u52a8\u53c2\u6570" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailArgsBox" Style="{StaticResource JbTextBox}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="\u8f6c\u533a\u9009\u9879" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <CheckBox x:Name="DetailUseLeBox" Style="{StaticResource JbCheckBox}" Content="\u4f7f\u7528 Locale Emulator \u8f6c\u533a\u542f\u52a8" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="LE Profile" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailLeProfileBox" Style="{StaticResource JbTextBox}" ToolTip="\u53ef\u9009\uff1aLE \u914d\u7f6e GUID\uff0c\u7559\u7a7a\u5219\u4f7f\u7528\u8bbe\u7f6e\u4e2d\u5fc3\u9ed8\u8ba4\u503c\u6216 -run" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="\u81ea\u5b9a\u4e49\u542f\u52a8\u547d\u4ee4" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailCustomCmdBox" Style="{StaticResource JbTextBox}" ToolTip="\u7559\u7a7a\u6309\u9ed8\u8ba4\u89c4\u5219\uff1b\u652f\u6301\u5360\u4f4d\u7b26 {exe} {dir} {args} {le} {profile}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,12">
                                    <TextBlock Text="\u811a\u672c\u8def\u5f84" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailScriptBox" Style="{StaticResource JbTextBox}" IsReadOnly="True" Opacity="0.8" />
                                </DockPanel>
                                <Button Content="\u4fdd\u5b58\u6e38\u620f\u914d\u7f6e" Style="{StaticResource JbPrimaryBtn}" HorizontalAlignment="Left" Padding="14,6" Click="GameSave_Click" />
                            </StackPanel>
                        </ScrollViewer>
                    </Border>
                </Grid>

                <!-- Page 1: Hook Workbench -->
                <Grid x:Name="PageHook" Grid.Column="1" Margin="10" Visibility="Collapsed">
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="320" MinWidth="220" />
                        <ColumnDefinition Width="8" />
                        <ColumnDefinition Width="*" MinWidth="400" />
                    </Grid.ColumnDefinitions>

                    <DockPanel Grid.Column="0">
                        <TextBlock DockPanel.Dock="Top" Text="\u8fd0\u884c\u4e2d\u7684\u6e38\u620f\u8fdb\u7a0b" FontSize="12" FontWeight="SemiBold" Foreground="{StaticResource JbTextMuted}" Margin="2,0,0,6" />
                        <StackPanel DockPanel.Dock="Top" Orientation="Horizontal" Margin="0,0,0,6">
                            <Button Content="\u5237\u65b0" Style="{StaticResource JbBtn}" Margin="0,0,6,0" Click="RefreshProc_Click" />
                            <Button Content="\u9644\u52a0\u9009\u4e2d\u8fdb\u7a0b" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,6,0" Click="AttachProc_Click" />
                            <Button Content="\u65ad\u5f00" Style="{StaticResource JbDangerBtn}" Click="DetachAll_Click" />
                        </StackPanel>
                        <TextBox x:Name="ProcFilterBox" DockPanel.Dock="Top" Style="{StaticResource JbTextBox}" Margin="0,0,0,6"
                                 TextChanged="ProcFilterBox_TextChanged" ToolTip="\u6309\u8fdb\u7a0b\u540d/\u6807\u9898\u8fc7\u6ee4" />
                        <Border Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                            <ListBox x:Name="ProcList" Background="Transparent" BorderThickness="0" Padding="2"
                                     ItemContainerStyle="{StaticResource JbListBoxItem}"
                                     DisplayMemberPath="Display" MouseDoubleClick="ProcList_MouseDoubleClick" />
                        </Border>
                    </DockPanel>

                    <GridSplitter Grid.Column="1" Width="8" HorizontalAlignment="Stretch" Background="Transparent" />

                    <Grid Grid.Column="2">
                        <Grid.RowDefinitions>
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="*" MinHeight="180" />
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="155" MinHeight="80" />
                        </Grid.RowDefinitions>

                        <DockPanel Grid.Row="0" Margin="2,0,0,6">
                            <Button DockPanel.Dock="Right" Content="\u7f16\u8f91\u5f53\u524d\u6e38\u620f\u88f8\u6587\u672c\u811a\u672c" Style="{StaticResource JbBtn}" Padding="8,2" FontSize="11.5" Click="HookEditScript_Click" />
                            <TextBlock Text="Hook \u7ebf\u7a0b\uff08\u52fe\u9009\u8981\u7ecf\u811a\u672c\u5904\u7406\u5e76\u5165\u5e93\u7684\u6587\u672c\u7ebf\u7a0b\uff09" FontSize="12" FontWeight="SemiBold" Foreground="{StaticResource JbTextMuted}" VerticalAlignment="Center" />
                        </DockPanel>

                        <Border Grid.Row="1" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                            <ListView x:Name="ThreadList" Background="Transparent" BorderThickness="0" ItemContainerStyle="{StaticResource JbListViewItem}">
                                <ListView.View>
                                    <GridView>
                                        <GridViewColumn Header="\u663e\u793a" Width="46">
                                            <GridViewColumn.CellTemplate>
                                                <DataTemplate>
                                                    <CheckBox Style="{StaticResource JbCheckBox}" IsChecked="{Binding Selected, Mode=TwoWay}" HorizontalAlignment="Center" />
                                                </DataTemplate>
                                            </GridViewColumn.CellTemplate>
                                        </GridViewColumn>
                                        <GridViewColumn Header="HOOK" Width="100" DisplayMemberBinding="{Binding HookName}" />
                                        <GridViewColumn Header="\u4ee3\u7801" Width="105" DisplayMemberBinding="{Binding HookCode}" />
                                        <GridViewColumn Header="\u6700\u65b0\u88f8\u6587\u672c" Width="380" DisplayMemberBinding="{Binding LatestText}" />
                                    </GridView>
                                </ListView.View>
                            </ListView>
                        </Border>

                        <DockPanel Grid.Row="2" Margin="0,8,0,8">
                            <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                                <TextBlock Text="\u4ee3\u7801\u9875:" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" Margin="10,0,6,0" FontSize="12" />
                                <ComboBox x:Name="CodepageBox" Style="{StaticResource JbComboBox}" Width="125" SelectedIndex="0" SelectionChanged="CodepageBox_SelectionChanged">
                                    <ComboBoxItem Content="932 Shift-JIS" Tag="932" />
                                    <ComboBoxItem Content="65001 UTF-8" Tag="65001" />
                                    <ComboBoxItem Content="936 GBK" Tag="936" />
                                    <ComboBoxItem Content="950 Big5" Tag="950" />
                                    <ComboBoxItem Content="1252 Latin1" Tag="1252" />
                                </ComboBox>
                            </StackPanel>
                            <Button DockPanel.Dock="Right" Content="\u63d2\u5165" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="InsertHook_Click" />
                            <TextBox x:Name="HookCodeBox" Style="{StaticResource JbTextBox}" ToolTip="\u8f93\u5165\u81ea\u5b9a\u4e49 HookCode" />
                        </DockPanel>

                        <Border Grid.Row="3" Background="#141518" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                            <DockPanel>
                                <Border DockPanel.Dock="Top" Background="{StaticResource JbBgPanel}" Padding="8,3" CornerRadius="6,6,0,0" BorderBrush="{StaticResource JbBorder}" BorderThickness="0,0,0,1">
                                    <TextBlock Text="\u8fd0\u884c\u65e5\u5fd7" FontSize="11.5" Foreground="{StaticResource JbTextMuted}" />
                                </Border>
                                <TextBox x:Name="LogBox" IsReadOnly="True" Background="Transparent" Foreground="#A5ABB6"
                                         BorderThickness="0" FontFamily="Consolas" FontSize="11.5" Padding="8,4"
                                         TextWrapping="Wrap" VerticalScrollBarVisibility="Auto" />
                            </DockPanel>
                        </Border>
                    </Grid>
                </Grid>

                <!-- Page 2: SQLite Lines History -->
                <Grid x:Name="PageHistory" Grid.Column="1" Margin="12" Visibility="Collapsed">
                    <Grid.RowDefinitions>
                        <RowDefinition Height="Auto" />
                        <RowDefinition Height="*" />
                    </Grid.RowDefinitions>
                    <DockPanel Grid.Row="0" Margin="0,0,0,8">
                        <ComboBox x:Name="HistGameFilterBox" DockPanel.Dock="Left" Style="{StaticResource JbComboBox}" Width="210" Margin="0,0,8,0"
                                  DisplayMemberPath="Title" SelectionChanged="HistGameFilterBox_SelectionChanged" />
                        <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                            <Button Content="\u590d\u5236\u9009\u4e2d" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="HistCopy_Click" />
                            <Button Content="\u67e5\u8bcd" Style="{StaticResource JbPrimaryBtn}" Margin="6,0,0,0" Click="HistLookup_Click" />
                            <Button Content="\u63a8\u5230\u60ac\u6d6e\u7a97" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="HistPush_Click" />
                            <Button Content="\u5bfc\u51faTXT" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="HistExport_Click" />
                            <Button Content="\u6e05\u7a7a" Style="{StaticResource JbDangerBtn}" Margin="6,0,0,0" Click="HistClear_Click" />
                        </StackPanel>
                        <TextBox x:Name="HistFilterBox" Style="{StaticResource JbTextBox}" TextChanged="HistFilterBox_TextChanged" ToolTip="\u641c\u7d22 SQLite \u53f0\u8bcd\u6570\u636e\u5e93..." />
                    </DockPanel>
                    <Border Grid.Row="1" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                        <ListView x:Name="HistoryList" Background="Transparent" BorderThickness="0"
                                  ItemContainerStyle="{StaticResource JbListViewItem}" MouseDoubleClick="HistList_DoubleClick">
                            <ListView.View>
                                <GridView>
                                    <GridViewColumn Header="\u65f6\u95f4" Width="72" DisplayMemberBinding="{Binding TimeText}" />
                                    <GridViewColumn Header="\u6e38\u620f" Width="130" DisplayMemberBinding="{Binding GameTitle}" />
                                    <GridViewColumn Header="\u8bf4\u8bdd\u4eba" Width="105" DisplayMemberBinding="{Binding Speaker}" />
                                    <GridViewColumn Header="\u6700\u7ec8\u53f0\u8bcd\uff08\u53cc\u51fb\u76f4\u63a5\u63a8\u56de\u60ac\u6d6e\u7a97\uff09" Width="640" DisplayMemberBinding="{Binding Preview}" />
                                </GridView>
                            </ListView.View>
                        </ListView>
                    </Border>
                </Grid>

                <!-- Page 3: Settings -->
                <ScrollViewer x:Name="PageSettings" Grid.Column="1" Visibility="Collapsed" Padding="24,18">
                    <StackPanel MaxWidth="720" HorizontalAlignment="Left">
                        <TextBlock Text="\u60ac\u6d6e\u539f\u6587\u5916\u89c2" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,12" />
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="\u5b57\u4f53\u5927\u5c0f" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="FontSizeVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="FontSizeSlider" Style="{StaticResource JbSlider}" Minimum="16" Maximum="52" TickFrequency="1" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="\u63cf\u8fb9\u7c97\u7ec6" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="StrokeVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="StrokeSlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="4" TickFrequency="0.2" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="\u5e95\u8272\u900f\u660e\u5ea6" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="OpacityVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="OpacitySlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="100" TickFrequency="1" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,14">
                            <TextBlock Text="\u6700\u5927\u6362\u884c\u5bbd\u5ea6" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="MaxWidthVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="MaxWidthSlider" Style="{StaticResource JbSlider}" Minimum="360" Maximum="1600" TickFrequency="20" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>

                        <CheckBox x:Name="TopmostBox" Style="{StaticResource JbCheckBox}" Content="\u60ac\u6d6e\u7a97\u59cb\u7ec8\u7f6e\u9876" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="AutoHideBarBox" Style="{StaticResource JbCheckBox}" Content="\u9f20\u6807\u79fb\u51fa\u65f6\u6de1\u51fa\u60ac\u6d6e\u7a97\u5de6\u4fa7\u6309\u94ae\u680f" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="AutoMinBox" Style="{StaticResource JbCheckBox}" Content="\u9009\u8bcd\u67e5\u8bcd\u65f6\u81ea\u52a8\u6700\u5c0f\u5316\u6e38\u620f" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="GlobalHotkeyBox" Style="{StaticResource JbCheckBox}" Content="\u542f\u7528\u5168\u5c40\u5feb\u6377\u952e" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="ShowOnStartBox" Style="{StaticResource JbCheckBox}" Content="\u542f\u52a8\u65f6\u81ea\u52a8\u663e\u793a\u4e3b\u5de5\u4f5c\u53f0" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="\u6253\u5b57\u673a\u52a8\u753b\u4e0e Hook \u7f13\u51b2" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="Hook \u7f13\u51b2\u5ef6\u8fdf" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="FlushDelayVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="FlushDelaySlider" Style="{StaticResource JbSlider}" Minimum="50" Maximum="1000" TickFrequency="10" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="\u6253\u5b57\u673a\u901f\u5ea6" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="TypewriterSpeedVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="TypewriterSpeedSlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="80" TickFrequency="1" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <CheckBox x:Name="TypewriterBox" Style="{StaticResource JbCheckBox}" Content="\u542f\u7528\u6253\u5b57\u673a\u52a8\u753b" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TypewriterFadeBox" Style="{StaticResource JbCheckBox}" Content="\u9010\u5b57\u6de1\u5165\u6548\u679c" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TypewriterIncBox" Style="{StaticResource JbCheckBox}" Content="\u589e\u91cf\u7eed\u5199\uff08\u5206\u6bb5\u5410\u5b57\u65f6\u4e0d\u4ece\u5934\u91cd\u6253\uff09" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="Locale Emulator \u8f6c\u533a\u4e0e\u542f\u52a8\u5668" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="LEProc.exe \u8def\u5f84" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <Button DockPanel.Dock="Right" Content="\u81ea\u52a8\u63a2\u6d4b" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="DetectLe_Click" />
                            <Button DockPanel.Dock="Right" Content="\u6d4f\u89c8..." Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="BrowseLe_Click" />
                            <TextBox x:Name="LeProcBox" Style="{StaticResource JbTextBox}" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="\u9ed8\u8ba4 LE Profile" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBox x:Name="DefaultLeProfileBox" Style="{StaticResource JbTextBox}" ToolTip="\u53ef\u9009\uff1aLE \u914d\u7f6e GUID\uff0c\u7559\u7a7a\u5219\u4f7f\u7528 -run" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="\u9ed8\u8ba4\u542f\u52a8\u547d\u4ee4\u6a21\u677f" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBox x:Name="DefaultLaunchTplBox" Style="{StaticResource JbTextBox}" ToolTip="\u7559\u7a7a\u7528\u5185\u7f6e LE \u542f\u52a8\uff1b\u5360\u4f4d\u7b26 {exe} {dir} {args} {le} {profile}" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,16">
                            <CheckBox x:Name="AutoAttachBox" Style="{StaticResource JbCheckBox}" Content="\u4ece\u6e38\u620f\u5e93\u542f\u52a8\u540e\u81ea\u52a8\u9644\u52a0 Hook" Checked="OptChanged" Unchecked="OptChanged" />
                            <Button DockPanel.Dock="Right" Content="\u4fdd\u5b58\u8f6c\u533a\u914d\u7f6e" Style="{StaticResource JbBtn}" HorizontalAlignment="Right" Click="SaveLe_Click" />
                        </DockPanel>

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <DockPanel Margin="0,0,0,10">
                            <Button DockPanel.Dock="Right" Content="\u6062\u590d\u9ed8\u8ba4\u5feb\u6377\u952e" Style="{StaticResource JbBtn}" Click="ResetHotkeys_Click" />
                            <TextBlock Text="\u5168\u5c40\u5feb\u6377\u952e\uff08\u70b9\u51fb\u8f93\u5165\u6846\u76f4\u63a5\u6309\u952e\u5f55\u5236\uff0cBackspace \u6e05\u7a7a\uff09" FontSize="15" FontWeight="SemiBold" VerticalAlignment="Center" />
                        </DockPanel>
                        <UniformGrid Columns="2" Margin="0,0,0,14">
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="\u663e\u9690\u60ac\u6d6e\u7a97" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkToggleOverlay" Tag="toggle_overlay" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="\u547d\u4ee4\u9762\u677f" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkOpenPalette" Tag="open_palette" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="\u5207\u6362\u67e5\u8bcd\u6d4f\u89c8\u5668" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkToggleDict" Tag="toggle_dict" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="\u67e5\u526a\u8d34\u677f/\u5f53\u524d\u53e5" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkLookupClip" Tag="lookup_clipboard" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="\u4e0a\u4e00\u53e5 (Backlog)" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkPrevLine" Tag="prev_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="\u4e0b\u4e00\u53e5 (Backlog)" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkNextLine" Tag="next_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="\u8df3\u8fc7\u6253\u5b57\u673a\u52a8\u753b" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkSkipAnim" Tag="skip_anim" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="\u590d\u5236\u5f53\u524d\u53f0\u8bcd" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkCopyLine" Tag="copy_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="\u60ac\u6d6e\u7a97\u9f20\u6807\u7a7f\u900f" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkPassthrough" Tag="toggle_passthrough" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="\u6682\u505c/\u6062\u590d Hook" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkPauseHook" Tag="toggle_pause_hook" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="\u6253\u5f00\u5de5\u4f5c\u53f0" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkOpenWb" Tag="open_workbench" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="\u622a\u56fe\u70ed\u952e" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkScreenshot" Tag="screenshot" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                        </UniformGrid>
                        <DockPanel Margin="0,0,0,16">
                            <TextBlock Text="\u622a\u56fe\u8f6c\u53d1\u6309\u952e" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBox x:Name="ScreenshotSendBox" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="SendKeyBox_PreviewKeyDown" ToolTip="\u6309\u4e0b\u622a\u56fe\u65f6\u5411\u7cfb\u7edf\u6a21\u62df\u53d1\u9001\u7684\u7ec4\u5408\u952e" />
                        </DockPanel>

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="\u67e5\u8bcd\u6d4f\u89c8\u5668\u4e0e\u5de5\u5177" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <TextBlock Text="\u81ea\u5b9a\u4e49\u641c\u7d22\u5f15\u64ce URL\uff08\u4f7f\u7528 {q} \u4ee3\u8868\u67e5\u8be2\u8bcd\uff09\uff1a" FontSize="12" Foreground="{StaticResource JbTextMuted}" Margin="0,0,0,6" />
                        <DockPanel Margin="0,0,0,14">
                            <Button DockPanel.Dock="Right" Content="\u4fdd\u5b58" Style="{StaticResource JbBtn}" Margin="8,0,0,0" Click="SaveCustomUrl_Click" />
                            <TextBox x:Name="CustomUrlBox" Style="{StaticResource JbTextBox}" />
                        </DockPanel>

                        <WrapPanel>
                            <Button Content="\u91cd\u7f6e\u60ac\u6d6e\u7a97\u4f4d\u7f6e" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="ResetPos_Click" />
                            <Button Content="\u9009\u62e9 Yomitan \u62d3\u5c55..." Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="LoadYomitan_Click" />
                            <Button Content="\u7f16\u8f91\u52a8\u753b\u811a\u672c (overlay_anim.js)" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="EditAnimScript_Click" />
                            <Button Content="\u91cd\u8f7d\u52a8\u753b\u811a\u672c" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="ReloadAnimScript_Click" />
                            <Button Content="\u7f16\u8f91\u9ed8\u8ba4\u6587\u672c\u811a\u672c (default.js)" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="EditDefaultTextScript_Click" />
                            <Button Content="\u6253\u5f00\u7a0b\u5e8f\u76ee\u5f55" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="OpenDir_Click" />
                            <Button Content="\u6253\u5f00\u65e5\u5fd7\u76ee\u5f55" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="OpenLogDir_Click" />
                        </WrapPanel>
                    </StackPanel>
                </ScrollViewer>
            </Grid>

            <!-- Bottom Status Bar -->
            <Border Grid.Row="2" Background="#26282C" BorderBrush="{StaticResource JbBorder}" BorderThickness="0,1,0,0" Padding="10,0">
                <DockPanel>
                    <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" VerticalAlignment="Center">
                        <TextBlock x:Name="SbCodepage" Text="CP: 932" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" />
                        <TextBlock x:Name="SbYomitan" Text="Yomitan: \u68c0\u6d4b\u4e2d" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" />
                        <TextBlock Text="Ctrl+K \u547d\u4ee4\u9762\u677f" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" />
                    </StackPanel>
                    <StackPanel Orientation="Horizontal" VerticalAlignment="Center">
                        <TextBlock x:Name="SbThreads" Text="\u6d3b\u8dc3\u7ebf\u7a0b: 0" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="0,0,14,0" />
                        <TextBlock x:Name="SbHistory" Text="\u53f0\u8bcd\u5e93: 0 \u53e5" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="0,0,14,0" />
                        <TextBlock x:Name="SbHint" Text="\u5c31\u7eea" Foreground="#6FAF73" FontSize="11" />
                    </StackPanel>
                </DockPanel>
            </Border>
        </Grid>
    </Border>
</Window>
'@

# 12. WorkbenchWindow.xaml.cs
Write-Utf8 (Join-Path $appDir "WorkbenchWindow.xaml.cs") @'
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Microsoft.Win32;

namespace LunaShell
{
    public class HookThreadItem : INotifyPropertyChanged
    {
        private bool _selected;
        private string _latestText = "";
        private readonly Action<HookThreadItem, bool> _onToggle;

        public HookThreadEventArgs Info { get; }
        public string Key => Info.Key;
        public string HookName => Info.HookName;
        public string HookCode => Info.HookCode;

        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                _onToggle?.Invoke(this, value);
            }
        }

        public string LatestText
        {
            get => _latestText;
            set
            {
                if (_latestText == value) return;
                _latestText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LatestText)));
            }
        }

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem, bool> onToggle)
        {
            Info = info;
            _onToggle = onToggle;
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public partial class WorkbenchWindow : Window
    {
        private readonly HookManager _hook;
        private readonly HistoryStore _history;
        private readonly Func<string, string, string, GameRecord, long, (string speaker, string text)?> _onHookText;
        private readonly Action<long, GameRecord> _onGameBound;
        private readonly Action<string, string> _onPushHistoryLine;
        private readonly Action _onStyleUpdated;
        private readonly Action _onToggleOverlay;
        private readonly Action _onOpenPalette;
        private readonly Action<string> _onLookup;
        private readonly Action _onResetPos;
        private readonly Action _onLoadYomitan;
        private readonly Action _onHotkeySettingChanged;
        private readonly Func<bool> _isYomitanReady;
        private readonly Action _onExit;
        private readonly Action _onReloadAnim;

        private List<WindowProcessInfo> _allProcs = new List<WindowProcessInfo>();
        private List<GameRecord> _games = new List<GameRecord>();
        private GameRecord _selectedGame;
        private GameRecord _attachedGameRecord;
        private readonly ObservableCollection<HookThreadItem> _threads = new ObservableCollection<HookThreadItem>();
        private readonly Dictionary<string, HookThreadItem> _threadMap = new Dictionary<string, HookThreadItem>();
        private WindowProcessInfo _currentGame;
        private bool _allowClose;
        private bool _ready;

        public WorkbenchWindow(
            HookManager hook,
            HistoryStore history,
            Func<string, string, string, GameRecord, long, (string speaker, string text)?> onHookText,
            Action<long, GameRecord> onGameBound,
            Action<string, string> onPushHistoryLine,
            Action onStyleUpdated,
            Action onToggleOverlay,
            Action onOpenPalette,
            Action<string> onLookup,
            Action onResetPos,
            Action onLoadYomitan,
            Action onHotkeySettingChanged,
            Func<bool> isYomitanReady,
            Action onExit,
            Action onReloadAnim = null)
        {
            InitializeComponent();
            _hook = hook;
            _history = history;
            _onHookText = onHookText;
            _onGameBound = onGameBound;
            _onPushHistoryLine = onPushHistoryLine;
            _onStyleUpdated = onStyleUpdated;
            _onToggleOverlay = onToggleOverlay;
            _onOpenPalette = onOpenPalette;
            _onLookup = onLookup;
            _onResetPos = onResetPos;
            _onLoadYomitan = onLoadYomitan;
            _onHotkeySettingChanged = onHotkeySettingChanged;
            _isYomitanReady = isYomitanReady;
            _onExit = onExit;
            _onReloadAnim = onReloadAnim;

            var cfg = SharedWebViewEnv.Config;
            if (cfg.WorkbenchWidth >= 840) Width = cfg.WorkbenchWidth;
            if (cfg.WorkbenchHeight >= 520) Height = cfg.WorkbenchHeight;

            ThreadList.ItemsSource = _threads;
            HistoryList.ItemsSource = _history.Items;
            _history.Changed += () => Dispatcher.BeginInvoke(() =>
            {
                SbHistory.Text = $"\u53f0\u8bcd\u5e93: {_history.Items.Count} \u53e5";
                RefreshHistoryFilter();
            });

            LoadSettingsIntoUI();
            RefreshGamesList();
            SwitchPage("games");
            RefreshProcesses();

            foreach (var l in AppLog.Snapshot()) LogBox.AppendText(l + "\n");
            AppLog.OnLine += line => Dispatcher.BeginInvoke(() =>
            {
                LogBox.AppendText(line + "\n");
                LogBox.ScrollToEnd();
                SbHint.Text = line.Length > 15 ? line.Substring(15) : line;
            });

            _hook.OnLog += msg => AppLog.Write(msg);
            _hook.OnThreadCreated += info => Dispatcher.BeginInvoke(() => AddOrGetThread(info));
            _hook.OnThreadRemoved += info => Dispatcher.BeginInvoke(() => RemoveThread(info));
            _hook.OnOutput += (info, text) => Dispatcher.BeginInvoke(() => HandleOutput(info, text));

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
                {
                    e.Handled = true;
                    _onOpenPalette?.Invoke();
                }
            };
            _ready = true;
            UpdateStatusBar();
        }

        private void LoadSettingsIntoUI()
        {
            var c = SharedWebViewEnv.Config;
            FontSizeSlider.Value = Math.Clamp(c.FontSize, 16, 52);
            StrokeSlider.Value = Math.Clamp(c.StrokeWidth, 0, 4);
            OpacitySlider.Value = Math.Clamp(Math.Round(c.BgOpacity * 100), 0, 100);
            MaxWidthSlider.Value = Math.Clamp(c.MaxWidth, 360, 1600);
            FlushDelaySlider.Value = Math.Clamp(c.FlushDelay, 50, 1000);
            TypewriterSpeedSlider.Value = Math.Clamp(c.TypewriterSpeedMs, 0, 80);

            TopmostBox.IsChecked = c.Topmost;
            AutoHideBarBox.IsChecked = c.AutoHideToolbar;
            AutoMinBox.IsChecked = c.AutoMinimizeOnLookup;
            GlobalHotkeyBox.IsChecked = c.EnableGlobalHotkeys;
            ShowOnStartBox.IsChecked = c.ShowWorkbenchOnStart;
            TypewriterBox.IsChecked = c.TypewriterEnabled;
            TypewriterFadeBox.IsChecked = c.TypewriterFade;
            TypewriterIncBox.IsChecked = c.TypewriterIncremental;
            AutoAttachBox.IsChecked = c.AutoAttachLaunchedGame;

            LeProcBox.Text = string.IsNullOrWhiteSpace(c.LeProcPath) ? GameLauncher.DetectLeProcPath() : c.LeProcPath;
            DefaultLeProfileBox.Text = c.DefaultLeProfile ?? "";
            DefaultLaunchTplBox.Text = c.DefaultLaunchTemplate ?? "";
            CustomUrlBox.Text = c.CustomSearchUrl ?? "";

            foreach (ComboBoxItem item in CodepageBox.Items)
            {
                if (item.Tag?.ToString() == c.Codepage.ToString())
                {
                    CodepageBox.SelectedItem = item;
                    break;
                }
            }

            LoadHotkeysIntoUI();
            UpdateSettingLabels();
        }

        private void LoadHotkeysIntoUI()
        {
            TextBox[] boxes =
            {
                HkToggleOverlay, HkOpenPalette, HkToggleDict, HkLookupClip,
                HkPrevLine, HkNextLine, HkSkipAnim, HkCopyLine,
                HkPassthrough, HkPauseHook, HkOpenWb, HkScreenshot
            };
            foreach (var b in boxes)
            {
                if (b.Tag is string act)
                    b.Text = SharedWebViewEnv.GetHotkey(act);
            }
            ScreenshotSendBox.Text = SharedWebViewEnv.Config.ScreenshotSendKey ?? "Alt+Shift+S";
        }

        private void UpdateSettingLabels()
        {
            FontSizeVal.Text = $"{(int)FontSizeSlider.Value}px";
            StrokeVal.Text = $"{StrokeSlider.Value:0.0}px";
            OpacityVal.Text = $"{(int)OpacitySlider.Value}%";
            MaxWidthVal.Text = $"{(int)MaxWidthSlider.Value}px";
            FlushDelayVal.Text = $"{(int)FlushDelaySlider.Value}ms";
            TypewriterSpeedVal.Text = $"{(int)TypewriterSpeedSlider.Value}ms";
        }

        public void SwitchPage(string page)
        {
            PageGames.Visibility = page == "games" ? Visibility.Visible : Visibility.Collapsed;
            PageHook.Visibility = page == "hook" ? Visibility.Visible : Visibility.Collapsed;
            PageHistory.Visibility = page == "history" ? Visibility.Visible : Visibility.Collapsed;
            PageSettings.Visibility = page == "settings" ? Visibility.Visible : Visibility.Collapsed;
            var sel = (Brush)FindResource("JbBgSelected");
            NavGames.Background = page == "games" ? sel : Brushes.Transparent;
            NavHook.Background = page == "hook" ? sel : Brushes.Transparent;
            NavHistory.Background = page == "history" ? sel : Brushes.Transparent;
            NavSettings.Background = page == "settings" ? sel : Brushes.Transparent;
            if (page == "games") RefreshGamesList();
            if (page == "history") RefreshHistoryGameCombo();
            Show();
            Activate();
        }

        public void UpdateStatusBar()
        {
            SbCodepage.Text = $"CP: {SharedWebViewEnv.Config.Codepage}";
            SbThreads.Text = $"\u6d3b\u8dc3\u7ebf\u7a0b: {_threads.Count(t => t.Selected)}";
            SbHistory.Text = $"\u53f0\u8bcd\u5e93: {_history.Items.Count} \u53e5";
            bool yr = _isYomitanReady?.Invoke() == true || !string.IsNullOrEmpty(SharedWebViewEnv.Config.YomitanId);
            SbYomitan.Text = yr ? "Yomitan: \u5df2\u5c31\u7eea" : "Yomitan: \u672a\u52a0\u8f7d";
            if (_currentGame != null)
            {
                GameStatusDot.Fill = (Brush)FindResource("JbSuccess");
                string gName = _attachedGameRecord?.Title ?? _currentGame.ExeName;
                GameStatusText.Text = $"{gName} [{_currentGame.Arch}]";
                GameStatusText.Foreground = (Brush)FindResource("JbText");
            }
            else
            {
                GameStatusDot.Fill = new SolidColorBrush(Color.FromRgb(111, 115, 122));
                GameStatusText.Text = "\u672a\u9644\u52a0\u6e38\u620f";
                GameStatusText.Foreground = (Brush)FindResource("JbTextMuted");
            }
        }

        public void ForceClose()
        {
            SaveMetrics();
            _allowClose = true;
            Close();
        }

        private void SaveMetrics()
        {
            if (WindowState == WindowState.Normal)
            {
                SharedWebViewEnv.Config.WorkbenchWidth = Width;
                SharedWebViewEnv.Config.WorkbenchHeight = Height;
                SharedWebViewEnv.SaveConfig();
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveMetrics();
            if (!_allowClose) { e.Cancel = true; Hide(); return; }
            base.OnClosing(e);
        }

        private void RefreshGamesList(long selectId = 0)
        {
            long targetId = selectId > 0 ? selectId : (_selectedGame?.Id ?? 0);
            _games = GameDb.ListGames();
            GamesList.ItemsSource = _games;
            if (_games.Count > 0)
            {
                var found = targetId > 0 ? _games.FirstOrDefault(g => g.Id == targetId) : _games[0];
                GamesList.SelectedItem = found ?? _games[0];
            }
            else
            {
                ShowGameDetail(null);
            }
            RefreshHistoryGameCombo();
        }

        private void ShowGameDetail(GameRecord g)
        {
            _selectedGame = g;
            GameDetailPanel.IsEnabled = g != null;
            if (g == null)
            {
                DetailCoverImg.Source = null;
                DetailHeaderTitle.Text = "\u8bf7\u9009\u62e9\u6216\u6dfb\u52a0\u4e00\u4e2a\u6e38\u620f";
                DetailHeaderMeta.Text = "";
                DetailDescText.Text = "";
                DetailTitleBox.Text = "";
                DetailAltTitleBox.Text = "";
                DetailExeBox.Text = "";
                DetailArgsBox.Text = "";
                DetailUseLeBox.IsChecked = true;
                DetailLeProfileBox.Text = "";
                DetailCustomCmdBox.Text = "";
                DetailScriptBox.Text = "";
                return;
            }
            DetailCoverImg.Source = g.CoverImage;
            DetailHeaderTitle.Text = g.Title;
            DetailHeaderMeta.Text = string.Join(" \u00b7 ", new[] { g.VndbId, g.Developer, g.Released, $"{g.LineCount} \u53e5" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            DetailDescText.Text = g.Description ?? "";
            DetailTitleBox.Text = g.Title;
            DetailAltTitleBox.Text = g.AltTitle;
            DetailExeBox.Text = g.ExePath;
            DetailArgsBox.Text = g.LaunchArgs;
            DetailUseLeBox.IsChecked = g.UseLe;
            DetailLeProfileBox.Text = g.LeProfile;
            DetailCustomCmdBox.Text = g.CustomLaunchCmd;
            DetailScriptBox.Text = TextScriptEngine.GetGameScriptPath(g, false);
        }

        private GameRecord EnsureGameRecordForExe(string exePath, string exeName, string fallbackTitle)
        {
            var existing = GameDb.FindGameByExe(exePath, exeName);
            if (existing != null)
            {
                if (string.IsNullOrEmpty(existing.ExePath) && !string.IsNullOrEmpty(exePath))
                {
                    existing.ExePath = exePath;
                    GameDb.UpsertGame(existing);
                }
                return existing;
            }
            var created = new GameRecord
            {
                Title = string.IsNullOrWhiteSpace(fallbackTitle) ? Path.GetFileNameWithoutExtension(exeName) : fallbackTitle,
                ExePath = exePath ?? "",
                ExeName = exeName ?? "",
                UseLe = true
            };
            GameDb.UpsertGame(created);
            RefreshGamesList(created.Id);
            return created;
        }

        private void RefreshProcesses()
        {
            _allProcs = Win32.ListWindowedProcesses().OrderBy(p => p.ExeName, StringComparer.OrdinalIgnoreCase).ToList();
            ApplyProcFilter();
        }

        private void ApplyProcFilter()
        {
            string f = (ProcFilterBox.Text ?? "").Trim();
            ProcList.ItemsSource = string.IsNullOrEmpty(f)
                ? _allProcs
                : _allProcs.Where(p => p.Display.IndexOf(f, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }

        private string MakeSig(HookThreadEventArgs info) =>
            $"{info.HookCode}|{info.Tp.ctx & 0xFFFF:X}|{info.Tp.ctx2 & 0xFFFF:X}";

        private HookThreadItem AddOrGetThread(HookThreadEventArgs info)
        {
            if (_threadMap.TryGetValue(info.Key, out var existing)) return existing;
            var item = new HookThreadItem(info, OnThreadToggled);
            _threadMap[info.Key] = item;
            _threads.Add(item);
            if (_currentGame != null &&
                SharedWebViewEnv.Config.SavedHooksByExe.TryGetValue(_currentGame.ExeName.ToLowerInvariant(), out var saved) &&
                saved.Contains(MakeSig(info)))
            {
                item.Selected = true;
            }
            UpdateStatusBar();
            return item;
        }

        private void RemoveThread(HookThreadEventArgs info)
        {
            if (_threadMap.Remove(info.Key, out var item)) _threads.Remove(item);
            UpdateStatusBar();
        }

        private void OnThreadToggled(HookThreadItem item, bool selected)
        {
            _hook.SyncThread(item.Info, selected);
            if (_currentGame != null)
            {
                string k = _currentGame.ExeName.ToLowerInvariant();
                SharedWebViewEnv.Config.SavedHooksByExe[k] = _threads.Where(t => t.Selected).Select(t => MakeSig(t.Info)).Distinct().ToList();
                SharedWebViewEnv.SaveConfig();
            }
            UpdateStatusBar();
        }

        private void HandleOutput(HookThreadEventArgs info, string text)
        {
            var item = AddOrGetThread(info);
            item.LatestText = text.Replace("\r", "").Replace("\n", " ");
            if (item.Selected)
                _onHookText?.Invoke(text, info.HookName, info.HookCode, _attachedGameRecord, _currentGame?.Hwnd ?? 0);
        }

        private void AttachProcess(WindowProcessInfo proc, GameRecord explicitGame = null)
        {
            if (proc == null) return;
            _currentGame = proc;
            _attachedGameRecord = explicitGame ?? EnsureGameRecordForExe(proc.ExePath, proc.ExeName, proc.Title);
            GameDb.UpdateLastPlayed(_attachedGameRecord.Id);
            _onGameBound?.Invoke(proc.Hwnd, _attachedGameRecord);
            _threads.Clear();
            _threadMap.Clear();
            AppLog.Write($"\u6b63\u5728\u9644\u52a0 {proc.Display} ...");
            _hook.Attach(proc.Pid, proc.Is64Bit);
            UpdateStatusBar();
        }

        private void AttachSelected()
        {
            if (ProcList.SelectedItem is WindowProcessInfo proc)
                AttachProcess(proc);
        }

        private long? SelectedHistoryGameId()
        {
            if (HistGameFilterBox.SelectedItem is GameRecord g && g.Id > 0) return g.Id;
            return null;
        }

        private void RefreshHistoryGameCombo()
        {
            long prevId = (HistGameFilterBox.SelectedItem as GameRecord)?.Id ?? 0;
            var opts = new List<GameRecord> { new GameRecord { Id = 0, Title = "\u5168\u90e8\u6e38\u620f" } };
            opts.AddRange(_games);
            HistGameFilterBox.ItemsSource = opts;
            HistGameFilterBox.SelectedItem = opts.FirstOrDefault(x => x.Id == prevId) ?? opts[0];
        }

        private void RefreshHistoryFilter()
        {
            long? gid = SelectedHistoryGameId();
            string q = (HistFilterBox.Text ?? "").Trim();
            if (!gid.HasValue && string.IsNullOrEmpty(q))
                HistoryList.ItemsSource = _history.Items;
            else
                HistoryList.ItemsSource = _history.Filter(gid, q);
        }

        private static void OpenScriptInEditor(string path)
        {
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = true });
        }

        // Game Manager handlers
        private void GamesList_SelectionChanged(object sender, SelectionChangedEventArgs e) => ShowGameDetail(GamesList.SelectedItem as GameRecord);
        private void GamesList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => GameLaunch_Click(sender, e);

        private void GameAddExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "\u9009\u62e9\u6e38\u620f EXE", Filter = "\u53ef\u6267\u884c\u6587\u4ef6 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) != true) return;
            var g = EnsureGameRecordForExe(dlg.FileName, Path.GetFileName(dlg.FileName), Path.GetFileNameWithoutExtension(dlg.FileName));
            RefreshGamesList(g.Id);
        }

        private void GameImportProc_Click(object sender, RoutedEventArgs e)
        {
            RefreshProcesses();
            var proc = ProcList.SelectedItem as WindowProcessInfo ?? _currentGame;
            if (proc == null)
            {
                SwitchPage("hook");
                AppLog.Write("\u8bf7\u5728\u5de6\u4fa7\u8fdb\u7a0b\u5217\u8868\u4e2d\u9009\u4e2d\u6e38\u620f\u8fdb\u7a0b\u540e\u518d\u5bfc\u5165\u6216\u76f4\u63a5\u9644\u52a0\uff08\u9644\u52a0\u65f6\u4f1a\u81ea\u52a8\u5165\u5e93\uff09");
                return;
            }
            var g = EnsureGameRecordForExe(proc.ExePath, proc.ExeName, proc.Title);
            RefreshGamesList(g.Id);
        }

        private void GameDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            if (MessageBox.Show($"\u786e\u5b9a\u4ece\u6e38\u620f\u5e93\u5220\u9664\u300c{_selectedGame.Title}\u300d\u5417\uff1f\uff08\u5df2\u4fdd\u5b58\u7684\u53f0\u8bcd\u6570\u636e\u4e0d\u4f1a\u5220\u9664\uff09",
                "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            GameDb.DeleteGame(_selectedGame.Id);
            RefreshGamesList();
        }

        private void GameSave_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            _selectedGame.Title = (DetailTitleBox.Text ?? "").Trim();
            _selectedGame.AltTitle = (DetailAltTitleBox.Text ?? "").Trim();
            _selectedGame.ExePath = (DetailExeBox.Text ?? "").Trim();
            _selectedGame.ExeName = string.IsNullOrEmpty(_selectedGame.ExePath) ? _selectedGame.ExeName : Path.GetFileName(_selectedGame.ExePath);
            _selectedGame.LaunchArgs = (DetailArgsBox.Text ?? "").Trim();
            _selectedGame.UseLe = DetailUseLeBox.IsChecked == true;
            _selectedGame.LeProfile = (DetailLeProfileBox.Text ?? "").Trim();
            _selectedGame.CustomLaunchCmd = (DetailCustomCmdBox.Text ?? "").Trim();
            GameDb.UpsertGame(_selectedGame);
            RefreshGamesList(_selectedGame.Id);
            AppLog.Write($"\u5df2\u4fdd\u5b58\u6e38\u620f\u914d\u7f6e: {_selectedGame.Title}");
        }

        private void GameBrowseExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "\u53ef\u6267\u884c\u6587\u4ef6 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true) DetailExeBox.Text = dlg.FileName;
        }

        private async void GameVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string initQ = !string.IsNullOrWhiteSpace(_selectedGame.VndbId) ? _selectedGame.VndbId : _selectedGame.Title;
            var dlg = new VndbSearchWindow(initQ) { Owner = this };
            if (dlg.ShowDialog() != true || dlg.SelectedEntry == null) return;

            var entry = dlg.SelectedEntry;
            _selectedGame.VndbId = entry.Id;
            _selectedGame.Title = !string.IsNullOrWhiteSpace(entry.AltTitle) ? entry.AltTitle : entry.Title;
            _selectedGame.AltTitle = !string.IsNullOrWhiteSpace(entry.AltTitle) ? entry.Title : "";
            _selectedGame.Developer = entry.Developer;
            _selectedGame.Released = entry.Released;
            _selectedGame.Description = entry.Description;

            if (!string.IsNullOrWhiteSpace(entry.ImageUrl))
            {
                try
                {
                    _selectedGame.CoverPath = await VndbClient.DownloadCoverAsync(entry.ImageUrl, entry.Id);
                }
                catch (Exception ex) { AppLog.Write($"[VNDB \u5c01\u9762\u4e0b\u8f7d\u5931\u8d25] {ex.Message}"); }
            }
            GameDb.UpsertGame(_selectedGame);
            RefreshGamesList(_selectedGame.Id);
            AppLog.Write($"\u5df2\u4ece VNDB \u522e\u524a: {_selectedGame.Title} ({entry.Id})");
        }

        private void GameLaunch_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            GameSave_Click(sender, e);
            try
            {
                var target = _selectedGame;
                GameLauncher.LaunchAndWatch(
                    target,
                    msg => Dispatcher.BeginInvoke(() => AppLog.Write(msg)),
                    (pid, hwnd, is64) => Dispatcher.BeginInvoke(() =>
                    {
                        var pInfo = new WindowProcessInfo
                        {
                            Pid = pid,
                            Hwnd = hwnd,
                            Is64Bit = is64,
                            ExeName = target.ExeName,
                            ExePath = target.ExePath,
                            Title = target.Title
                        };
                        AttachProcess(pInfo, target);
                    }));
            }
            catch (Exception ex)
            {
                AppLog.Write($"[\u542f\u52a8\u5931\u8d25] {ex.Message}");
                MessageBox.Show(ex.Message, "\u542f\u52a8\u5931\u8d25", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GameEditScript_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string p = TextScriptEngine.GetGameScriptPath(_selectedGame, true);
            DetailScriptBox.Text = p;
            OpenScriptInEditor(p);
        }

        private void HookEditScript_Click(object sender, RoutedEventArgs e)
        {
            string p = TextScriptEngine.GetGameScriptPath(_attachedGameRecord, _attachedGameRecord != null);
            OpenScriptInEditor(p);
        }

        private void GameViewLines_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            SwitchPage("history");
            for (int i = 0; i < HistGameFilterBox.Items.Count; i++)
            {
                if (HistGameFilterBox.Items[i] is GameRecord g && g.Id == _selectedGame.Id)
                {
                    HistGameFilterBox.SelectedIndex = i;
                    break;
                }
            }
        }

        private void GameOpenFolder_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null || string.IsNullOrWhiteSpace(_selectedGame.ExePath)) return;
            string dir = Path.GetDirectoryName(_selectedGame.ExePath);
            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
        }

        // Standard nav / hook / history / settings handlers
        private void Nav_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag is string tag) SwitchPage(tag); }
        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void HideToTray_Click(object sender, RoutedEventArgs e) { SaveMetrics(); Hide(); }
        private void Palette_Click(object sender, RoutedEventArgs e) => _onOpenPalette?.Invoke();
        private void Shot_Click(object sender, RoutedEventArgs e) => Win32.SendAltShiftS();
        private void ToggleOverlay_Click(object sender, RoutedEventArgs e) => _onToggleOverlay?.Invoke();
        private void OpenDict_Click(object sender, RoutedEventArgs e) => _onLookup?.Invoke("");
        private void Exit_Click(object sender, RoutedEventArgs e) => _onExit?.Invoke();
        private void RefreshProc_Click(object sender, RoutedEventArgs e) => RefreshProcesses();
        private void AttachProc_Click(object sender, RoutedEventArgs e) => AttachSelected();
        private void ProcList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => AttachSelected();
        private void ProcFilterBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyProcFilter();
        private void DetachAll_Click(object sender, RoutedEventArgs e)
        {
            _hook.DetachAll();
            _threads.Clear();
            _threadMap.Clear();
            _currentGame = null;
            _attachedGameRecord = null;
            AppLog.Write("\u5df2\u65ad\u5f00\u6240\u6709\u8fde\u63a5");
            UpdateStatusBar();
        }
        private void InsertHook_Click(object sender, RoutedEventArgs e)
        {
            if (_currentGame == null) { AppLog.Write("\u8bf7\u5148\u9644\u52a0\u6e38\u620f"); return; }
            _hook.InsertHookCode(_currentGame.Pid, _currentGame.Is64Bit, HookCodeBox.Text.Trim());
        }
        private void CodepageBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (CodepageBox.SelectedItem is ComboBoxItem cbi && int.TryParse(cbi.Tag?.ToString(), out int cp))
            {
                _hook.ApplySettings(cp, SharedWebViewEnv.Config.FlushDelay);
                UpdateStatusBar();
            }
        }

        private void HistGameFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e) { if (_ready) RefreshHistoryFilter(); }
        private void HistFilterBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshHistoryFilter();
        private void HistCopy_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) { try { Clipboard.SetText(h.CopyText); } catch { } } }
        private void HistLookup_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onLookup?.Invoke(h.Text); }
        private void HistPush_Click(object sender, RoutedEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onPushHistoryLine?.Invoke(h.Speaker, h.Text); }
        private void HistList_DoubleClick(object sender, MouseButtonEventArgs e) { if (HistoryList.SelectedItem is HistoryEntry h) _onPushHistoryLine?.Invoke(h.Speaker, h.Text); }
        private void HistClear_Click(object sender, RoutedEventArgs e) => _history.Clear(SelectedHistoryGameId());
        private void HistExport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Text File|*.txt", FileName = $"lunashell_history_{DateTime.Now:yyyyMMdd_HHmm}.txt" };
            if (dlg.ShowDialog(this) == true)
            {
                _history.ExportTxt(dlg.FileName, SelectedHistoryGameId());
                AppLog.Write($"\u5df2\u5bfc\u51fa\u53f0\u8bcd\u5230: {dlg.FileName}");
            }
        }

        private void SetChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.FontSize = (int)FontSizeSlider.Value;
            c.StrokeWidth = Math.Round(StrokeSlider.Value, 1);
            c.BgOpacity = Math.Round(OpacitySlider.Value / 100.0, 2);
            c.MaxWidth = (int)MaxWidthSlider.Value;
            c.TypewriterSpeedMs = (int)TypewriterSpeedSlider.Value;
            int newDelay = (int)FlushDelaySlider.Value;
            if (c.FlushDelay != newDelay)
                _hook.ApplySettings(c.Codepage, newDelay);
            SharedWebViewEnv.SaveConfig();
            UpdateSettingLabels();
            _onStyleUpdated?.Invoke();
        }

        private void OptChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.Topmost = TopmostBox.IsChecked == true;
            c.AutoHideToolbar = AutoHideBarBox.IsChecked == true;
            c.AutoMinimizeOnLookup = AutoMinBox.IsChecked == true;
            c.EnableGlobalHotkeys = GlobalHotkeyBox.IsChecked == true;
            c.ShowWorkbenchOnStart = ShowOnStartBox.IsChecked == true;
            c.TypewriterEnabled = TypewriterBox.IsChecked == true;
            c.TypewriterFade = TypewriterFadeBox.IsChecked == true;
            c.TypewriterIncremental = TypewriterIncBox.IsChecked == true;
            c.AutoAttachLaunchedGame = AutoAttachBox.IsChecked == true;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
            _onHotkeySettingChanged?.Invoke();
        }

        private void DetectLe_Click(object sender, RoutedEventArgs e)
        {
            string found = GameLauncher.DetectLeProcPath();
            if (!string.IsNullOrEmpty(found))
            {
                LeProcBox.Text = found;
                AppLog.Write($"\u5df2\u63a2\u6d4b\u5230 LEProc.exe: {found}");
            }
            else
            {
                AppLog.Write("\u672a\u81ea\u52a8\u63a2\u6d4b\u5230 LEProc.exe\uff0c\u8bf7\u70b9\u6d4f\u89c8\u624b\u52a8\u9009\u62e9");
            }
        }

        private void BrowseLe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "\u9009\u62e9 LEProc.exe", Filter = "LEProc.exe|LEProc.exe|\u53ef\u6267\u884c\u6587\u4ef6 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true) LeProcBox.Text = dlg.FileName;
        }

        private void SaveLe_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.LeProcPath = (LeProcBox.Text ?? "").Trim();
            c.DefaultLeProfile = (DefaultLeProfileBox.Text ?? "").Trim();
            c.DefaultLaunchTemplate = (DefaultLaunchTplBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("\u5df2\u4fdd\u5b58 Locale Emulator / \u542f\u52a8\u5668\u914d\u7f6e");
        }

        private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (sender is not TextBox tb || tb.Tag is not string action) return;
            e.Handled = true;
            if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                tb.Text = "";
                SharedWebViewEnv.Config.Hotkeys[action] = "";
                SharedWebViewEnv.SaveConfig();
                _onHotkeySettingChanged?.Invoke();
                return;
            }
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            tb.Text = formatted;
            SharedWebViewEnv.Config.Hotkeys[action] = formatted;
            SharedWebViewEnv.SaveConfig();
            _onHotkeySettingChanged?.Invoke();
        }

        private void SendKeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            ScreenshotSendBox.Text = formatted;
            SharedWebViewEnv.Config.ScreenshotSendKey = formatted;
            SharedWebViewEnv.SaveConfig();
        }

        private void ResetHotkeys_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.Hotkeys = SharedWebViewEnv.DefaultHotkeys();
            SharedWebViewEnv.Config.ScreenshotSendKey = "Alt+Shift+S";
            SharedWebViewEnv.SaveConfig();
            LoadHotkeysIntoUI();
            _onHotkeySettingChanged?.Invoke();
            AppLog.Write("\u5df2\u6062\u590d\u9ed8\u8ba4\u5168\u5c40\u5feb\u6377\u952e");
        }

        private void SaveCustomUrl_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.CustomSearchUrl = (CustomUrlBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("\u5df2\u4fdd\u5b58\u81ea\u5b9a\u4e49\u641c\u7d22\u5f15\u64ce URL");
        }
        private void ResetPos_Click(object sender, RoutedEventArgs e) => _onResetPos?.Invoke();
        private void LoadYomitan_Click(object sender, RoutedEventArgs e) => _onLoadYomitan?.Invoke();
        private void EditAnimScript_Click(object sender, RoutedEventArgs e)
        {
            string p = Path.Combine(AppContext.BaseDirectory, "overlay_anim.js");
            if (!File.Exists(p)) _onReloadAnim?.Invoke();
            OpenScriptInEditor(p);
        }
        private void ReloadAnimScript_Click(object sender, RoutedEventArgs e) => _onReloadAnim?.Invoke();
        private void EditDefaultTextScript_Click(object sender, RoutedEventArgs e)
        {
            TextScriptEngine.EnsureDefaultScript();
            OpenScriptInEditor(TextScriptEngine.DefaultScriptPath);
        }
        private void OpenDir_Click(object sender, RoutedEventArgs e) => Process.Start(new ProcessStartInfo("explorer.exe", AppContext.BaseDirectory) { UseShellExecute = true });
        private void OpenLogDir_Click(object sender, RoutedEventArgs e)
        {
            string d = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(d);
            Process.Start(new ProcessStartInfo("explorer.exe", d) { UseShellExecute = true });
        }
    }
}
'@

# 13. Ensure out\overlay_anim.js (with renderLine) & out\scripts\default.js
$outAnimPath = Join-Path $outDir "overlay_anim.js"
if (Test-Path $outAnimPath) {
    $oldAnim = [System.IO.File]::ReadAllText($outAnimPath, $utf8NoBom)
    if ($oldAnim -notmatch 'renderLine') {
        Copy-Item $outAnimPath "$outAnimPath.bak" -Force
        Write-Host "[BACKUP] Saved old overlay_anim.js to overlay_anim.js.bak" -ForegroundColor Yellow
        Write-Utf8 $outAnimPath @'
// LunaShell \u60ac\u6d6e\u7a97\u8868\u73b0\u5c42\u6253\u5b57\u673a\u52a8\u753b\u811a\u672c\uff08\u4fdd\u5b58\u540e\u81ea\u52a8\u70ed\u91cd\u8f7d\uff09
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
    if (sp) {
      speakerEl.textContent = sp;
      speakerEl.style.display = 'inline-block';
    } else {
      speakerEl.textContent = '';
      speakerEl.style.display = 'none';
    }
    this.render(textEl, payload && payload.text ? String(payload.text) : '', cfg);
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
      else if (/[\u3002\uff01\uff1f\u2026!?]/.test(item.ch)) delay = Math.round(baseMs * 2.2);
      else if (/[\u3001\uff0c,]/.test(item.ch)) delay = Math.round(baseMs * 1.4);

      this._timer = setTimeout(step, delay);
    };
    this._timer = setTimeout(step, 0);
  }
};
'@
    }
}

# 14. Publish
Write-Host "Publishing..." -ForegroundColor Cyan
& (Join-Path $root "publish.ps1")