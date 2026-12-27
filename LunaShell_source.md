# Project Source Export: LunaShell
Generated: 2026-12-27 14:19:03
Files: 35

## File Index
- LunaHookBridge32/LunaHookBridge32.csproj (10 lines)
- LunaHookBridge32/LunaHookNative.cs (112 lines)
- LunaHookBridge32/NativeInjector.cs (127 lines)
- LunaHookBridge32/Program.cs (47 lines)
- LunaShell.slnx (4 lines)
- LunaShell/app.manifest (9 lines)
- LunaShell/App.xaml (12 lines)
- LunaShell/App.xaml.cs (39 lines)
- LunaShell/AppLog.cs (39 lines)
- LunaShell/CommandPaletteWindow.xaml (44 lines)
- LunaShell/CommandPaletteWindow.xaml.cs (112 lines)
- LunaShell/DictBrowserWindow.xaml (91 lines)
- LunaShell/DictBrowserWindow.xaml.cs (341 lines)
- LunaShell/GameDb.cs (457 lines)
- LunaShell/GameLauncher.cs (192 lines)
- LunaShell/GlobalHotkeyHelper.cs (140 lines)
- LunaShell/HistoryStore.cs (132 lines)
- LunaShell/HookManager.cs (232 lines)
- LunaShell/JetBrainsTheme.xaml (467 lines)
- LunaShell/LunaHookNative.cs (112 lines)
- LunaShell/LunaShell.csproj (28 lines)
- LunaShell/NativeInjector.cs (127 lines)
- LunaShell/OverlayWindow.xaml (16 lines)
- LunaShell/OverlayWindow.xaml.cs (940 lines)
- LunaShell/SharedWebViewEnv.cs (205 lines)
- LunaShell/TextScriptEngine.cs (487 lines)
- LunaShell/TrayIconHelper.cs (89 lines)
- LunaShell/VndbClient.cs (148 lines)
- LunaShell/VndbSearchWindow.xaml (74 lines)
- LunaShell/VndbSearchWindow.xaml.cs (90 lines)
- LunaShell/Win32.cs (334 lines)
- LunaShell/WorkbenchWindow.xaml (645 lines)
- LunaShell/WorkbenchWindow.xaml.cs (1461 lines)
- tools/PatchShip/PatchShip.csproj (13 lines)
- tools/PatchShip/Program.cs (795 lines)

## LunaHookBridge32/LunaHookBridge32.csproj
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net11.0-windows</TargetFramework>
    <PlatformTarget>x86</PlatformTarget>
    <Nullable>disable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <AssemblyName>LunaHookBridge32</AssemblyName>
  </PropertyGroup>
</Project>
```

## LunaHookBridge32/LunaHookNative.cs
```csharp
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace LunaHookCore
{
    [StructLayout(LayoutKind.Sequential)]
    public struct ThreadParam
    {
        public uint processId;
        public ulong addr;
        public ulong ctx;
        public ulong ctx2;

        public string ToKey(string hookCode) =>
            $"{processId}:{addr:X}:{ctx:X}:{ctx2:X}|{hookCode}";
    }

    public static class LunaHostNative
    {
        private const string DllAlias = "LunaHostNativeDll";
        private static bool _resolverSet;

        public static void EnsureResolver(string lunaHookDir)
        {
            if (_resolverSet) return;
            _resolverSet = true;
            string dllName = Environment.Is64BitProcess ? "LunaHost64.dll" : "LunaHost32.dll";
            string fullPath = Path.Combine(lunaHookDir, dllName);
            NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), (name, asm, path) =>
            {
                if (name == DllAlias && File.Exists(fullPath))
                    return NativeLibrary.Load(fullPath);
                return IntPtr.Zero;
            });
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ProcessEvent(uint pid);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ThreadEventMaybeEmbed(IntPtr hookcode, IntPtr hookname, ThreadParam tp, [MarshalAs(UnmanagedType.I1)] bool isEmbedable);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ThreadEvent(IntPtr hookcode, IntPtr hookname, ThreadParam tp);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void OutputCallback(IntPtr hookcode, IntPtr hookname, ThreadParam tp, IntPtr text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void HostInfoHandler(int type, IntPtr log);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void HookInsertHandler(uint pid, ulong address, IntPtr hookcode);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EmbedCallback(IntPtr text, ThreadParam tp);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr I18NQueryCallback(IntPtr text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EmuGameInfoCallback(IntPtr id, IntPtr title, IntPtr version);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_Start(
            ProcessEvent connect,
            ProcessEvent disconnect,
            ThreadEventMaybeEmbed create,
            ThreadEvent destroy,
            OutputCallback output,
            HostInfoHandler hostInfo,
            HookInsertHandler hookInsert,
            EmbedCallback embed,
            I18NQueryCallback i18nQuery,
            EmuGameInfoCallback emuGameInfo);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool Luna_CheckIfNeedInject(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_ConnectProcess(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_DetachProcess(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_Settings(
            int flushDelay,
            int defaultCodepage,
            int maxBufferSize,
            int maxHistorySize,
            [MarshalAs(UnmanagedType.I1)] bool enablePCHooks);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_InsertPCHooks(uint pid, int which);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern void Luna_InsertHookCode(uint pid, string hookcode);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_RemoveHook(uint pid, ulong addr);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_SyncThread(ThreadParam tp, [MarshalAs(UnmanagedType.I1)] bool sync);

        public static string Uni(IntPtr p) => p == IntPtr.Zero ? "" : (Marshal.PtrToStringUni(p) ?? "");
        public static string Utf8(IntPtr p) => p == IntPtr.Zero ? "" : (Marshal.PtrToStringUTF8(p) ?? "");
    }
}
```

## LunaHookBridge32/NativeInjector.cs
```csharp
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace LunaHookCore
{
    public static class NativeInjector
    {
        private const uint PROCESS_CREATE_THREAD = 0x0002;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint PROCESS_VM_OPERATION = 0x0008;
        private const uint PROCESS_VM_WRITE = 0x0020;
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_READWRITE = 0x04;
        private const uint WAIT_OBJECT_0 = 0;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool IsWow64Process(IntPtr hProc, out bool isWow64);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProc, IntPtr addr, UIntPtr size, uint allocType, uint protect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr hProc, IntPtr addr, UIntPtr size, uint freeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProc, IntPtr addr, byte[] buffer, UIntPtr size, out UIntPtr written);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandleW(string moduleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hMod, string procName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateRemoteThread(IntPtr hProc, IntPtr attr, UIntPtr stack, IntPtr start, IntPtr param, uint flags, IntPtr tid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr h, uint ms);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageNameW(IntPtr hProc, uint flags, StringBuilder exeName, ref uint size);

        public static bool IsProcess64Bit(uint pid)
        {
            if (!Environment.Is64BitOperatingSystem) return false;
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return false;
            try
            {
                return IsWow64Process(h, out bool isWow64) && !isWow64;
            }
            finally { CloseHandle(h); }
        }

        public static string GetProcessExePath(uint pid)
        {
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return "";
            try
            {
                uint cap = 1024;
                var sb = new StringBuilder((int)cap);
                return QueryFullProcessImageNameW(h, 0, sb, ref cap) ? sb.ToString() : "";
            }
            finally { CloseHandle(h); }
        }

        public static (bool ok, string msg) InjectDll(uint pid, string dllPath)
        {
            if (!File.Exists(dllPath))
                return (false, $"找不到 DLL: {dllPath}");

            IntPtr hProc = OpenProcess(
                PROCESS_CREATE_THREAD | PROCESS_QUERY_INFORMATION | PROCESS_VM_OPERATION | PROCESS_VM_WRITE | PROCESS_VM_READ,
                false, pid);
            if (hProc == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                return (false, err == 5 ? "权限不足，请以管理员身份运行 LunaShell.exe" : $"OpenProcess 失败 (err={err})");
            }

            IntPtr mem = IntPtr.Zero;
            bool safeToFree = true;
            try
            {
                byte[] bytes = Encoding.Unicode.GetBytes(dllPath + "\0");
                mem = VirtualAllocEx(hProc, IntPtr.Zero, (UIntPtr)bytes.Length, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (mem == IntPtr.Zero)
                    return (false, $"VirtualAllocEx 失败 (err={Marshal.GetLastWin32Error()})");

                if (!WriteProcessMemory(hProc, mem, bytes, (UIntPtr)bytes.Length, out _))
                    return (false, $"WriteProcessMemory 失败 (err={Marshal.GetLastWin32Error()})");

                IntPtr pLoadLib = GetProcAddress(GetModuleHandleW("kernel32.dll"), "LoadLibraryW");
                if (pLoadLib == IntPtr.Zero)
                    return (false, "获取 LoadLibraryW 地址失败");

                IntPtr hThread = CreateRemoteThread(hProc, IntPtr.Zero, UIntPtr.Zero, pLoadLib, mem, 0, IntPtr.Zero);
                if (hThread == IntPtr.Zero)
                    return (false, $"CreateRemoteThread 失败 (err={Marshal.GetLastWin32Error()})");

                uint wait = WaitForSingleObject(hThread, 5000);
                CloseHandle(hThread);
                safeToFree = wait == WAIT_OBJECT_0;
                return (true, safeToFree ? "DLL 注入完成" : "DLL 注入等待超时（可能被杀软拦截）");
            }
            finally
            {
                if (mem != IntPtr.Zero && safeToFree)
                    VirtualFreeEx(hProc, mem, UIntPtr.Zero, MEM_RELEASE);
                CloseHandle(hProc);
            }
        }
    }
}
```

## LunaHookBridge32/Program.cs
```csharp
using System;
using System.IO;
using System.Text;
using System.Text.Json;
using LunaHookCore;

namespace LunaHookBridge32
{
    class Program
    {
        static void Main()
        {
            var utf8 = new UTF8Encoding(false);
            Console.InputEncoding = utf8;
            Console.OutputEncoding = utf8;

            string hookDll = Path.Combine(AppContext.BaseDirectory, "LunaHook", "LunaHook32.dll");
            string line;
            while ((line = Console.In.ReadLine()) != null)
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    using var doc = JsonDocument.Parse(line);
                    var r = doc.RootElement;
                    string cmd = r.GetProperty("cmd").GetString();
                    if (cmd == "inject")
                    {
                        uint pid = r.GetProperty("pid").GetUInt32();
                        var (ok, msg) = NativeInjector.InjectDll(pid, hookDll);
                        Console.Out.WriteLine(JsonSerializer.Serialize(new { ok, msg }));
                        Console.Out.Flush();
                    }
                    else if (cmd == "quit")
                    {
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Console.Out.WriteLine(JsonSerializer.Serialize(new { ok = false, msg = ex.Message }));
                    Console.Out.Flush();
                }
            }
        }
    }
}
```

## LunaShell.slnx
```
<Solution>
  <Project Path="LunaHookBridge32/LunaHookBridge32.csproj" />
  <Project Path="LunaShell/LunaShell.csproj" />
</Solution>
```

## LunaShell/app.manifest
```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <application xmlns="urn:schemas-microsoft-com:asm.v3">
    <windowsSettings>
      <dpiAware xmlns="http://schemas.microsoft.com/SMI/2005/WindowsSettings">true/pm</dpiAware>
      <dpiAwareness xmlns="http://schemas.microsoft.com/SMI/2016/WindowsSettings">PerMonitorV2</dpiAwareness>
    </windowsSettings>
  </application>
</assembly>
```

## LunaShell/App.xaml
```xml
<Application x:Class="LunaShell.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="OverlayWindow.xaml">
    <Application.Resources>
        <ResourceDictionary>
            <ResourceDictionary.MergedDictionaries>
                <ResourceDictionary Source="JetBrainsTheme.xaml" />
            </ResourceDictionary.MergedDictionaries>
        </ResourceDictionary>
    </Application.Resources>
</Application>
```

## LunaShell/App.xaml.cs
```csharp
using System;
using System.Threading;
using System.Windows;

namespace LunaShell
{
    public partial class App : Application
    {
        private static Mutex _mutex;

        public App()
        {
            DispatcherUnhandledException += (s, e) =>
            {
                AppLog.Write($"[未捕获异常] {e.Exception}");
                MessageBox.Show(e.Exception.ToString(), "LunaShell 错误", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            _mutex = new Mutex(true, "LunaShell_SingleInstance_Mutex", out bool isNew);
            if (!isNew)
            {
                MessageBox.Show("LunaShell 已经在运行了，请在右下角系统托盘查看。", "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { _mutex?.ReleaseMutex(); _mutex?.Dispose(); } catch { }
            base.OnExit(e);
        }
    }
}
```

## LunaShell/AppLog.cs
```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LunaShell
{
    public static class AppLog
    {
        private static readonly object _lock = new object();
        private static readonly List<string> _lines = new List<string>();
        private static readonly string _logDir = Path.Combine(AppContext.BaseDirectory, "logs");
        private static readonly string _logFile = Path.Combine(_logDir, "lunashell.log");

        public static event Action<string> OnLine;

        public static string[] Snapshot()
        {
            lock (_lock) return _lines.ToArray();
        }

        public static void Write(string msg)
        {
            string line = $"[{DateTime.Now:HH:mm:ss.fff}] {msg}";
            lock (_lock)
            {
                _lines.Add(line);
                if (_lines.Count > 600) _lines.RemoveAt(0);
                try
                {
                    Directory.CreateDirectory(_logDir);
                    File.AppendAllText(_logFile, line + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
            OnLine?.Invoke(line);
        }
    }
}
```

## LunaShell/CommandPaletteWindow.xaml
```xml
<Window x:Class="LunaShell.CommandPaletteWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        WindowStyle="None" AllowsTransparency="True" Background="Transparent"
        Topmost="True" ShowInTaskbar="False" ResizeMode="NoResize"
        Width="600" SizeToContent="Height">
    <Border Margin="14" Background="{StaticResource JbBgPanel}" BorderBrush="#4C5058" BorderThickness="1" CornerRadius="10">
        <Border.Effect>
            <DropShadowEffect BlurRadius="22" ShadowDepth="6" Opacity="0.55" Color="#000000" />
        </Border.Effect>
        <StackPanel>
            <DockPanel Margin="12,10,12,8">
                <TextBlock Text="⌘" Foreground="{StaticResource JbAccent}" FontSize="15" Margin="0,0,10,0" VerticalAlignment="Center" />
                <TextBox x:Name="QueryBox" Background="Transparent" Foreground="{StaticResource JbText}"
                         CaretBrush="#FFFFFF" BorderThickness="0" FontSize="14.5" VerticalContentAlignment="Center"
                         TextChanged="QueryBox_TextChanged" PreviewKeyDown="QueryBox_PreviewKeyDown" />
            </DockPanel>
            <Border Height="1" Background="{StaticResource JbBorder}" />
            <ListBox x:Name="ResultsList" MaxHeight="340" Background="Transparent" BorderThickness="0"
                     Padding="4" ItemContainerStyle="{StaticResource JbListBoxItem}"
                     MouseDoubleClick="ResultsList_MouseDoubleClick">
                <ListBox.ItemTemplate>
                    <DataTemplate>
                        <DockPanel>
                            <TextBlock DockPanel.Dock="Right" Text="{Binding Shortcut}" Foreground="{StaticResource JbTextMuted}"
                                       FontSize="11.5" VerticalAlignment="Center" Margin="12,0,2,0" />
                            <StackPanel Orientation="Horizontal">
                                <TextBlock Text="{Binding Icon}" Width="22" FontSize="13.5" VerticalAlignment="Center" />
                                <StackPanel>
                                    <TextBlock Text="{Binding Title}" Foreground="{StaticResource JbText}" FontSize="13" />
                                    <TextBlock Text="{Binding Subtitle}" Foreground="{StaticResource JbTextMuted}" FontSize="11" />
                                </StackPanel>
                            </StackPanel>
                        </DockPanel>
                    </DataTemplate>
                </ListBox.ItemTemplate>
            </ListBox>
            <Border Background="#232529" CornerRadius="0,0,10,10" Padding="12,6" BorderBrush="{StaticResource JbBorder}" BorderThickness="0,1,0,0">
                <TextBlock Text="↑↓ 选择  ·  Enter 执行（输入任意词可直接查词）  ·  Esc 关闭"
                           Foreground="{StaticResource JbTextMuted}" FontSize="11" />
            </Border>
        </StackPanel>
    </Border>
</Window>
```

## LunaShell/CommandPaletteWindow.xaml.cs
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Interop;

namespace LunaShell
{
    public class PaletteCommand
    {
        public string Icon { get; set; } = "▸";
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string Shortcut { get; set; } = "";
        public string Keywords { get; set; } = "";
        public Action Run { get; set; }
    }

    public partial class CommandPaletteWindow : Window
    {
        private readonly List<PaletteCommand> _commands;
        private readonly Action<string> _onQuickLookup;

        public CommandPaletteWindow(List<PaletteCommand> commands, Action<string> onQuickLookup)
        {
            InitializeComponent();
            _commands = commands;
            _onQuickLookup = onQuickLookup;
            Deactivated += (_, __) => Hide();
        }

        public void Open()
        {
            Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
            Top = Math.Max(80, SystemParameters.PrimaryScreenHeight * 0.14);
            QueryBox.Text = "";
            ApplyFilter();
            Show();
            Activate();
            if (Win32.IsMagpieScaling())
                Win32.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
            QueryBox.Focus();
        }

        private void ApplyFilter()
        {
            string q = (QueryBox.Text ?? "").Trim();
            var filtered = string.IsNullOrEmpty(q)
                ? _commands
                : _commands.Where(c =>
                    c.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    c.Subtitle.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    c.Keywords.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            if (!string.IsNullOrEmpty(q))
            {
                filtered.Add(new PaletteCommand
                {
                    Icon = "📖",
                    Title = $"查词：{q}",
                    Subtitle = "在零 AI 分屏查词浏览器中打开",
                    Shortcut = "Enter",
                    Run = () => _onQuickLookup?.Invoke(q)
                });
            }

            ResultsList.ItemsSource = filtered;
            if (filtered.Count > 0) ResultsList.SelectedIndex = 0;
        }

        private void RunSelected()
        {
            if (ResultsList.SelectedItem is PaletteCommand cmd)
            {
                Hide();
                cmd.Run?.Invoke();
            }
        }

        private void QueryBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();
        private void ResultsList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => RunSelected();

        private void QueryBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Hide();
            }
            else if (e.Key == Key.Down && ResultsList.Items.Count > 0)
            {
                e.Handled = true;
                ResultsList.SelectedIndex = Math.Min(ResultsList.SelectedIndex + 1, ResultsList.Items.Count - 1);
                ResultsList.ScrollIntoView(ResultsList.SelectedItem);
            }
            else if (e.Key == Key.Up && ResultsList.Items.Count > 0)
            {
                e.Handled = true;
                ResultsList.SelectedIndex = Math.Max(ResultsList.SelectedIndex - 1, 0);
                ResultsList.ScrollIntoView(ResultsList.SelectedItem);
            }
            else if (e.Key == Key.Enter)
            {
                e.Handled = true;
                RunSelected();
            }
        }
    }
}
```

## LunaShell/DictBrowserWindow.xaml
```xml
<Window x:Class="LunaShell.DictBrowserWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:wv2="clr-namespace:Microsoft.Web.WebView2.Wpf;assembly=Microsoft.Web.WebView2.Wpf"
        Title="LunaShell 零AI查词浏览器"
        WindowStyle="None" ResizeMode="CanResize"
        Width="1280" Height="780" MinWidth="760" MinHeight="460"
        Background="{StaticResource JbBgBase}"
        WindowStartupLocation="CenterScreen">
    <WindowChrome.WindowChrome>
        <WindowChrome CaptionHeight="38" ResizeBorderThickness="6" GlassFrameThickness="0" CornerRadius="0" />
    </WindowChrome.WindowChrome>
    <Border x:Name="RootBorder" BorderBrush="{StaticResource JbBorder}" BorderThickness="1">
        <Grid>
            <Grid.RowDefinitions>
                <RowDefinition Height="38" />
                <RowDefinition Height="40" />
                <RowDefinition Height="*" />
            </Grid.RowDefinitions>

            <!-- 自定义暗色标题栏 -->
            <DockPanel Grid.Row="0" Background="{StaticResource JbBgHeader}">
                <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" WindowChrome.IsHitTestVisibleInChrome="True">
                    <Button Content="—" Style="{StaticResource JbWinCtrlBtn}" Click="Min_Click" />
                    <Button Content="□" Style="{StaticResource JbWinCtrlBtn}" Click="Max_Click" />
                    <Button Content="✕" Style="{StaticResource JbWinCloseBtn}" Click="BackGameBtn_Click" ToolTip="返回游戏 (Esc)" />
                </StackPanel>
                <StackPanel Orientation="Horizontal" VerticalAlignment="Center" Margin="10,0,0,0" WindowChrome.IsHitTestVisibleInChrome="True">
                    <Border Background="{StaticResource JbAccent}" CornerRadius="5" Width="20" Height="20" Margin="0,0,8,0">
                        <TextBlock Text="L" Foreground="#FFF" FontWeight="Bold" FontSize="12" HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <Button Content="◀ 返回游戏 (Esc)" Style="{StaticResource JbPrimaryBtn}" Padding="10,3" FontSize="12" Click="BackGameBtn_Click" />
                    <TextBlock x:Name="DictWordBadge" Text="" Foreground="{StaticResource JbTextMuted}" Margin="12,0,0,0" VerticalAlignment="Center" FontSize="12" />
                </StackPanel>
            </DockPanel>

            <!-- 导航与引擎切换栏 -->
            <DockPanel Grid.Row="1" Background="#232529" Margin="0" LastChildFill="True">
                <Border DockPanel.Dock="Bottom" Height="1" Background="{StaticResource JbBorder}" />
                <StackPanel DockPanel.Dock="Left" Orientation="Horizontal" Margin="8,4,6,4" VerticalAlignment="Center">
                    <Button Content="←" Style="{StaticResource JbIconBtn}" Click="NavBack_Click" ToolTip="后退" />
                    <Button Content="→" Style="{StaticResource JbIconBtn}" Click="NavFwd_Click" ToolTip="前进" />
                    <Button Content="↻" Style="{StaticResource JbIconBtn}" Click="NavReload_Click" ToolTip="刷新" />
                </StackPanel>
                <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" Margin="6,4,8,4" VerticalAlignment="Center">
                    <Button x:Name="EngGoogle" Content="Google纯网页" Tag="google" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,4,0" Click="EngineBtn_Click" />
                    <Button x:Name="EngKotobank" Content="Kotobank" Tag="kotobank" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,4,0" Click="EngineBtn_Click" />
                    <Button x:Name="EngWeblio" Content="Weblio" Tag="weblio" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,4,0" Click="EngineBtn_Click" />
                    <Button x:Name="EngPixiv" Content="Pixiv百科" Tag="pixiv" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,4,0" Click="EngineBtn_Click" />
                    <Button x:Name="EngWiki" Content="Wiki" Tag="wiki" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,4,0" Click="EngineBtn_Click" />
                    <Button x:Name="EngCustom" Content="自定义" Tag="custom" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,8,0" Click="EngineBtn_Click" />
                    <Button Content="⌘" Style="{StaticResource JbIconBtn}" Click="Palette_Click" ToolTip="Search Everywhere (Ctrl+K)" />
                </StackPanel>
                <TextBox x:Name="SearchBox" Style="{StaticResource JbTextBox}" Margin="0,4"
                         KeyDown="SearchBox_KeyDown" ToolTip="输入查词内容或直接粘贴网址 (Ctrl+L)" />
            </DockPanel>

            <!-- 双栏主体 -->
            <Grid Grid.Row="2">
                <Grid.ColumnDefinitions>
                    <ColumnDefinition x:Name="LeftCol" Width="460" MinWidth="260" />
                    <ColumnDefinition Width="4" />
                    <ColumnDefinition Width="*" MinWidth="300" />
                </Grid.ColumnDefinitions>

                <!-- 左栏：Yomitan 原生视图 + 迷你控制条 -->
                <Grid Grid.Column="0">
                    <Grid.RowDefinitions>
                        <RowDefinition Height="28" />
                        <RowDefinition Height="*" />
                    </Grid.RowDefinitions>
                    <DockPanel Grid.Row="0" Background="#25272B">
                        <Border DockPanel.Dock="Bottom" Height="1" Background="{StaticResource JbBorder}" />
                        <TextBlock Text="Yomitan 词典" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" Margin="10,0,0,0" VerticalAlignment="Center" />
                        <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" HorizontalAlignment="Right">
                            <Button Content="搜索页" Style="{StaticResource JbBtn}" Padding="6,1" FontSize="11" Margin="0,2,4,2" Click="YomiSearch_Click" />
                            <Button Content="词典设置" Style="{StaticResource JbBtn}" Padding="6,1" FontSize="11" Margin="0,2,4,2" Click="YomiSettings_Click" />
                            <Button Content="重选拓展" Style="{StaticResource JbBtn}" Padding="6,1" FontSize="11" Margin="0,2,6,2" Click="LoadYomitanBtn_Click" />
                        </StackPanel>
                    </DockPanel>
                    <wv2:WebView2 x:Name="YomitanView" Grid.Row="1" />
                </Grid>

                <GridSplitter Grid.Column="1" Width="4" HorizontalAlignment="Stretch" Background="{StaticResource JbBorder}" />

                <!-- 右栏：零 AI 网页参考 -->
                <wv2:WebView2 x:Name="WebPane" Grid.Column="2" />
            </Grid>
        </Grid>
    </Border>
</Window>
```

## LunaShell/DictBrowserWindow.xaml.cs
```csharp
using System;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class DictBrowserWindow : Window
    {
        private Task _initTask;
        private string _yomitanId = "";
        private string _currentWord = "";
        private string _currentEngine = "google";
        private long _lastGameHwnd;
        private bool _allowClose;
        private bool _tempTopmostForMagpie;
        private readonly Action _onOpenPalette;

        public bool IsYomitanReady => !string.IsNullOrEmpty(_yomitanId);
        public event Action OnYomitanChanged;
        public event Action OnReturnedToGame;

        public DictBrowserWindow(Action onOpenPalette)
        {
            InitializeComponent();
            _onOpenPalette = onOpenPalette;
            _currentEngine = SharedWebViewEnv.Config.DefaultEngine ?? "google";
            if (SharedWebViewEnv.Config.DictWidth >= 760) Width = SharedWebViewEnv.Config.DictWidth;
            if (SharedWebViewEnv.Config.DictHeight >= 460) Height = SharedWebViewEnv.Config.DictHeight;
            if (SharedWebViewEnv.Config.DictSplitWidth >= 260) LeftCol.Width = new GridLength(SharedWebViewEnv.Config.DictSplitWidth);
            UpdateEngineHighlight();

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += Dict_PreviewKeyDown;
        }

        private void Dict_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                ReturnToGame();
            }
            else if (e.Key == Key.L && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                SearchBox.Focus();
                SearchBox.SelectAll();
            }
            else if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                _onOpenPalette?.Invoke();
            }
            else if (e.Key == Key.F5 || (e.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control))
            {
                e.Handled = true;
                WebPane.CoreWebView2?.Reload();
            }
            else if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (WebPane.CoreWebView2?.CanGoBack == true) WebPane.CoreWebView2.GoBack();
            }
            else if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (WebPane.CoreWebView2?.CanGoForward == true) WebPane.CoreWebView2.GoForward();
            }
            else if (e.Key == Key.D && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                YomitanView.Focus();
            }
            else if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                string eng = e.Key switch
                {
                    Key.D1 => "google",
                    Key.D2 => "kotobank",
                    Key.D3 => "weblio",
                    Key.D4 => "pixiv",
                    Key.D5 => "wiki",
                    Key.D6 => "custom",
                    _ => null
                };
                if (eng != null)
                {
                    e.Handled = true;
                    SelectEngine(eng);
                }
            }
        }

        public void ForceClose()
        {
            SaveWindowMetrics();
            _allowClose = true;
            Close();
        }

        private void SaveWindowMetrics()
        {
            if (WindowState == WindowState.Normal)
            {
                SharedWebViewEnv.Config.DictWidth = Width;
                SharedWebViewEnv.Config.DictHeight = Height;
            }
            if (LeftCol.ActualWidth >= 260)
                SharedWebViewEnv.Config.DictSplitWidth = LeftCol.ActualWidth;
            SharedWebViewEnv.SaveConfig();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveWindowMetrics();
            if (!_allowClose) { e.Cancel = true; ReturnToGame(); return; }
            base.OnClosing(e);
        }

        private void UpdateEngineHighlight()
        {
            var accent = (Brush)FindResource("JbAccent");
            var def = new SolidColorBrush(Color.FromRgb(49, 51, 56));
            Button[] btns = { EngGoogle, EngKotobank, EngWeblio, EngPixiv, EngWiki, EngCustom };
            foreach (var b in btns)
                b.Background = (b.Tag?.ToString() == _currentEngine) ? accent : def;
        }

                public async Task EnsureInitializedAsync()
        {
            _initTask ??= InitAsync();
            try
            {
                await _initTask;
            }
            catch
            {
                _initTask = null;
                throw;
            }
        }

        private Task WaitLoadedAsync()
        {
            if (IsLoaded) return Task.CompletedTask;
            var tcs = new TaskCompletionSource<bool>();
            RoutedEventHandler h = null;
            h = (_, __) => { Loaded -= h; tcs.TrySetResult(true); };
            Loaded += h;
            return tcs.Task;
        }

        private async Task InitAsync()
        {
            await WaitLoadedAsync();
            var bg = System.Drawing.Color.FromArgb(255, 30, 31, 34);
            YomitanView.DefaultBackgroundColor = bg;
            WebPane.DefaultBackgroundColor = bg;
            var env = await SharedWebViewEnv.GetAsync();
            await YomitanView.EnsureCoreWebView2Async(env);
            await WebPane.EnsureCoreWebView2Async(env);
            WebPane.CoreWebView2.NewWindowRequested += (s, e) =>
            {
                e.Handled = true;
                WebPane.CoreWebView2.Navigate(e.Uri);
            };
            WebPane.CoreWebView2.NavigationCompleted += (s, e) =>
            {
                if (WebPane.Source != null && !SearchBox.IsKeyboardFocused)
                    DictWordBadge.Text = WebPane.Source.Host;
            };
            _yomitanId = await SharedWebViewEnv.EnsureYomitanAsync(YomitanView.CoreWebView2.Profile);
            if (string.IsNullOrEmpty(_yomitanId))
                ShowYomitanHint();
            else if (string.IsNullOrEmpty(_currentWord))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html");
            OnYomitanChanged?.Invoke();
        }

        private void ShowYomitanHint()
        {
            YomitanView.CoreWebView2.NavigateToString(@"
<!DOCTYPE html><html><head><meta charset='utf-8'>
<style>body{background:#1e1f22;color:#dfe1e5;font-family:'Yu Gothic UI',sans-serif;padding:22px;line-height:1.75}
code{background:#2b2d30;padding:2px 6px;border-radius:4px;color:#548af7}</style></head>
<body><h3>尚未加载 Yomitan</h3>
<p>点上方 <b>「重选拓展」</b> 选择你解压后的 Edge Yomitan 文件夹里的 <code>manifest.json</code>，或运行 <code>patch.ps1</code> 绑定。</p>
<p>加载一次后永久保存在 <code>webview_data</code> 中。</p></body></html>");
        }

        private string BuildEngineUrl(string engine, string word)
        {
            string q = Uri.EscapeDataString(word);
            return engine switch
            {
                "kotobank" => $"https://kotobank.jp/word/{q}",
                "weblio" => $"https://www.weblio.jp/content/{q}",
                "pixiv" => $"https://dic.pixiv.net/a/{q}",
                "wiki" => $"https://ja.wikipedia.org/wiki/{q}",
                "custom" => (SharedWebViewEnv.Config.CustomSearchUrl ?? "https://www.google.co.jp/search?q={q}&udm=14").Replace("{q}", q),
                _ => $"https://www.google.co.jp/search?q={q}&udm=14",
            };
        }

        public async Task LookupAsync(string word, long gameHwnd)
        {
            if (gameHwnd != 0) _lastGameHwnd = gameHwnd;
            word = (word ?? "").Trim();
            _currentWord = word;
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && Win32.IsMagpieScaling())
            {
                _tempTopmostForMagpie = true;
                Topmost = true;
            }
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            if (_tempTopmostForMagpie)
                Win32.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
            await EnsureInitializedAsync();
            if (string.IsNullOrEmpty(word))
            {
                if (!string.IsNullOrEmpty(_yomitanId) &&
                    (YomitanView.Source == null || YomitanView.Source.AbsoluteUri == "about:blank"))
                {
                    YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html");
                }
                return;
            }

            SearchBox.Text = word;
            if (word.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                word.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                WebPane.CoreWebView2.Navigate(word);
                return;
            }

            DictWordBadge.Text = $"查词: {word}";
            if (!string.IsNullOrEmpty(_yomitanId))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(word)}");
            else
                ShowYomitanHint();
            WebPane.CoreWebView2.Navigate(BuildEngineUrl(_currentEngine, word));
        }

        public async Task PromptLoadYomitanAsync()
        {
            Show(); Activate();
            await EnsureInitializedAsync();
            var dlg = new OpenFileDialog { Title = "选择 Yomitan 目录下的 manifest.json", Filter = "manifest.json|manifest.json" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                _yomitanId = await SharedWebViewEnv.LoadYomitanFromDirAsync(YomitanView.CoreWebView2.Profile, Path.GetDirectoryName(dlg.FileName));
                OnYomitanChanged?.Invoke();
                AppLog.Write($"已加载 Yomitan 拓展: {_yomitanId}");
                string url = string.IsNullOrEmpty(_currentWord)
                    ? $"chrome-extension://{_yomitanId}/search.html"
                    : $"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(_currentWord)}";
                YomitanView.CoreWebView2.Navigate(url);
            }
            catch (Exception ex)
            {
                AppLog.Write($"加载 Yomitan 失败: {ex.Message}");
                MessageBox.Show(ex.Message, "加载 Yomitan 失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void ReturnToGame()
        {
            SaveWindowMetrics();
            if (_tempTopmostForMagpie)
            {
                _tempTopmostForMagpie = false;
                Topmost = false;
            }
            Hide();
            if (_lastGameHwnd != 0) Win32.Restore(_lastGameHwnd);
            OnReturnedToGame?.Invoke();
        }

        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void BackGameBtn_Click(object sender, RoutedEventArgs e) => ReturnToGame();
        private void NavBack_Click(object sender, RoutedEventArgs e) { if (WebPane.CoreWebView2?.CanGoBack == true) WebPane.CoreWebView2.GoBack(); }
        private void NavFwd_Click(object sender, RoutedEventArgs e) { if (WebPane.CoreWebView2?.CanGoForward == true) WebPane.CoreWebView2.GoForward(); }
        private void NavReload_Click(object sender, RoutedEventArgs e) => WebPane.CoreWebView2?.Reload();
        private void Palette_Click(object sender, RoutedEventArgs e) => _onOpenPalette?.Invoke();
        private async void SearchBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            try
            {
                await LookupAsync(SearchBox.Text, _lastGameHwnd);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[LookupError] {ex.Message}");
            }
        }

        private void SelectEngine(string eng)
        {
            _currentEngine = eng;
            SharedWebViewEnv.Config.DefaultEngine = eng;
            SharedWebViewEnv.SaveConfig();
            UpdateEngineHighlight();
            if (!string.IsNullOrEmpty(_currentWord) && WebPane.CoreWebView2 != null)
                WebPane.CoreWebView2.Navigate(BuildEngineUrl(eng, _currentWord));
        }

        private void EngineBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string eng)
                SelectEngine(eng);
        }

        private void YomiSearch_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_yomitanId) && YomitanView.CoreWebView2 != null)
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(_currentWord)}");
        }

        private void YomiSettings_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_yomitanId) && YomitanView.CoreWebView2 != null)
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/settings.html");
        }

        private async void LoadYomitanBtn_Click(object sender, RoutedEventArgs e) => await PromptLoadYomitanAsync();
    }
}
```

## LunaShell/GameDb.cs
```csharp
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
        public string LaunchBadge => !string.IsNullOrWhiteSpace(CustomLaunchCmd) ? "自定义" : (UseLe ? "LE转区" : "直启");
        public string MetaLine => string.Join(" · ", new[] { Developer, Released, $"{LineCount} 句" }.Where(x => !string.IsNullOrWhiteSpace(x)));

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

        public static void UpdateLine(long id, string speaker, string text)
        {
            if (id <= 0) return;
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE lines SET speaker = $sp, text = $tx WHERE id = $id;";
                cmd.Parameters.AddWithValue("$sp", speaker ?? "");
                cmd.Parameters.AddWithValue("$tx", text ?? "");
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteLine(long id)
        {
            if (id <= 0) return;
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM lines WHERE id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static List<DbLine> QueryLinesForGameAsc(long gameId)
        {
            Init();
            var list = new List<DbLine>();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT id, game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name FROM lines WHERE game_id = $gid ORDER BY id ASC;";
                cmd.Parameters.AddWithValue("$gid", gameId);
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
```

## LunaShell/GameLauncher.cs
```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using LunaHookCore;

namespace LunaShell
{
    public class LeProfileEntry
    {
        public string Name { get; set; } = "";
        public string Guid { get; set; } = "";
        public string Display => string.IsNullOrEmpty(Name) ? Guid : $"{Name} ({Guid})";
    }

    public static class GameLauncher
    {
        public static List<LeProfileEntry> DetectLeProfiles(string leProcPath = null)
        {
            var list = new List<LeProfileEntry>();
            try
            {
                string proc = !string.IsNullOrWhiteSpace(leProcPath) ? leProcPath : DetectLeProcPath();
                if (string.IsNullOrWhiteSpace(proc) || !File.Exists(proc)) return list;
                string cfg = Path.Combine(Path.GetDirectoryName(proc) ?? "", "LEConfig.xml");
                if (!File.Exists(cfg)) return list;
                var doc = XDocument.Load(cfg);
                foreach (var p in doc.Descendants("Profile"))
                {
                    string name = p.Attribute("Name")?.Value ?? "";
                    string guid = p.Attribute("Guid")?.Value ?? "";
                    if (!string.IsNullOrWhiteSpace(guid))
                        list.Add(new LeProfileEntry { Name = name, Guid = guid });
                }
            }
            catch { }
            return list;
        }

        public static (string target, string args) ResolveShortcut(string lnkPath)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return ("", "");
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic sc = shell.CreateShortcut(lnkPath);
                return (sc.TargetPath as string ?? "", sc.Arguments as string ?? "");
            }
            catch { return ("", ""); }
        }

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
                throw new FileNotFoundException($"找不到游戏 EXE: {game?.ExePath}");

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
                    throw new InvalidOperationException("自定义启动命令无效");
                psi = new ProcessStartInfo
                {
                    FileName = f,
                    Arguments = a,
                    WorkingDirectory = dir,
                    UseShellExecute = true
                };
                log?.Invoke($"按自定义模板启动: {f} {a}");
            }
            else if (game.UseLe)
            {
                if (string.IsNullOrEmpty(leProc) || !File.Exists(leProc))
                    throw new FileNotFoundException("未找到 LEProc.exe，请在「设置中心」中配置 Locale Emulator 路径");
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
                log?.Invoke($"使用 Locale Emulator 启动: {Path.GetFileName(exe)}");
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
                log?.Invoke($"直接启动游戏: {Path.GetFileName(exe)}");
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
                log?.Invoke("[提示] 超时未检测到游戏主窗口，可在 Hook 工作台手动附加");
            });
        }
    }
}
```

## LunaShell/GlobalHotkeyHelper.cs
```csharp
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
                AppLog.Write($"[警告] 无效快捷键格式: {shortcut} ({label})");
                return false;
            }
            int id = _nextId++;
            if (RegisterHotKey(_hwnd, id, mods | MOD_NOREPEAT, vk))
            {
                _handlers[id] = callback;
                AppLog.Write($"已注册热键 {shortcut} -> {label}");
                return true;
            }
            AppLog.Write($"[警告] 热键 {shortcut} 注册失败（可能被占用）-> {label}");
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
```

## LunaShell/HistoryStore.cs
```csharp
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

        public void UpdateLineInMemory(long id, string speaker, string text)
        {
            GameDb.UpdateLine(id, speaker, text);
            var existing = Items.FirstOrDefault(x => x.Id == id);
            if (existing != null)
            {
                existing.Speaker = speaker ?? "";
                existing.Text = text ?? "";
                int idx = Items.IndexOf(existing);
                if (idx >= 0)
                    Items[idx] = existing;
            }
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
```

## LunaShell/HookManager.cs
```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using LunaHookCore;

namespace LunaShell
{
    public class HookThreadEventArgs
    {
        public bool Is64Bit { get; set; }
        public string HookCode { get; set; } = "";
        public string HookName { get; set; } = "";
        public ThreadParam Tp { get; set; }
        public string Key => Tp.ToKey(HookCode);
    }

    public class HookManager : IDisposable
    {
        private readonly string _hookDir = Path.Combine(AppContext.BaseDirectory, "LunaHook");
        private bool _host64Ready;
        private Process _bridge32;
        private readonly object _bridgeLock = new object();
        private readonly HashSet<uint> _pids = new HashSet<uint>();
        private readonly Dictionary<uint, bool> _pidArch = new Dictionary<uint, bool>();

        private LunaHostNative.ProcessEvent _onConn;
        private LunaHostNative.ProcessEvent _onDisc;
        private LunaHostNative.ThreadEventMaybeEmbed _onCreate;
        private LunaHostNative.ThreadEvent _onDestroy;
        private LunaHostNative.OutputCallback _onOutput;
        private LunaHostNative.HostInfoHandler _onInfo;
        private LunaHostNative.HookInsertHandler _onHookInsert;
        private LunaHostNative.EmbedCallback _onEmbed;
        private LunaHostNative.I18NQueryCallback _onI18n;
        private LunaHostNative.EmuGameInfoCallback _onEmu;

        public event Action<string> OnLog;
        public event Action<uint> OnConnected;
        public event Action<uint> OnDisconnected;
        public event Action<HookThreadEventArgs> OnThreadCreated;
        public event Action<HookThreadEventArgs> OnThreadRemoved;
        public event Action<HookThreadEventArgs, string> OnOutput;

        private void Log(string s) => OnLog?.Invoke(s);

        private bool IsPid64(uint pid)
        {
            lock (_pidArch) return _pidArch.TryGetValue(pid, out bool b) && b;
        }

        public void InitHost64()
        {
            if (_host64Ready) return;
            string host64 = Path.Combine(_hookDir, "LunaHost64.dll");
            if (!File.Exists(host64))
            {
                Log($"[错误] 缺少 {host64}");
                return;
            }
            try
            {
                LunaHostNative.EnsureResolver(_hookDir);
                _onConn = pid =>
                {
                    lock (_pids) _pids.Add(pid);
                    Log($"进程 {pid} 已连接");
                    OnConnected?.Invoke(pid);
                };
                _onDisc = pid =>
                {
                    lock (_pids) _pids.Remove(pid);
                    Log($"进程 {pid} 已断开");
                    OnDisconnected?.Invoke(pid);
                };
                _onCreate = (hc, hn, tp, _) => OnThreadCreated?.Invoke(new HookThreadEventArgs
                {
                    Is64Bit = IsPid64(tp.processId),
                    HookCode = LunaHostNative.Uni(hc),
                    HookName = LunaHostNative.Utf8(hn),
                    Tp = tp
                });
                _onDestroy = (hc, hn, tp) => OnThreadRemoved?.Invoke(new HookThreadEventArgs
                {
                    Is64Bit = IsPid64(tp.processId),
                    HookCode = LunaHostNative.Uni(hc),
                    HookName = LunaHostNative.Utf8(hn),
                    Tp = tp
                });
                _onOutput = (hc, hn, tp, text) => OnOutput?.Invoke(new HookThreadEventArgs
                {
                    Is64Bit = IsPid64(tp.processId),
                    HookCode = LunaHostNative.Uni(hc),
                    HookName = LunaHostNative.Utf8(hn),
                    Tp = tp
                }, LunaHostNative.Uni(text));
                _onInfo = (_, log) => Log(LunaHostNative.Uni(log));
                _onHookInsert = (pid, addr, hc) => Log($"[HookInsert] pid={pid} {addr:X} {LunaHostNative.Uni(hc)}");
                _onEmbed = (_, __) => { };
                _onI18n = _ => IntPtr.Zero;
                _onEmu = (_, __, ___) => { };

                LunaHostNative.Luna_Start(_onConn, _onDisc, _onCreate, _onDestroy, _onOutput, _onInfo, _onHookInsert, _onEmbed, _onI18n, _onEmu);
                LunaHostNative.Luna_Settings(SharedWebViewEnv.Config.FlushDelay, SharedWebViewEnv.Config.Codepage, 3000, 1000000, false);
                _host64Ready = true;
                Log("LunaHost64 已就绪（同时支持 32/64 位游戏）");
            }
            catch (Exception ex)
            {
                Log($"LunaHost64 初始化失败: {ex.Message}");
            }
        }

        private (bool ok, string msg) Inject32ViaBridge(uint pid)
        {
            lock (_bridgeLock)
            {
                try
                {
                    if (_bridge32 == null || _bridge32.HasExited)
                    {
                        string bridgeExe = Path.Combine(AppContext.BaseDirectory, "LunaHookBridge32.exe");
                        if (!File.Exists(bridgeExe))
                            return (false, $"找不到 {bridgeExe}");
                        var utf8 = new UTF8Encoding(false);
                        _bridge32 = Process.Start(new ProcessStartInfo
                        {
                            FileName = bridgeExe,
                            UseShellExecute = false,
                            CreateNoWindow = true,
                            RedirectStandardInput = true,
                            RedirectStandardOutput = true,
                            StandardInputEncoding = utf8,
                            StandardOutputEncoding = utf8
                        });
                    }
                    _bridge32.StandardInput.WriteLine(JsonSerializer.Serialize(new { cmd = "inject", pid }));
                    _bridge32.StandardInput.Flush();
                    string resp = _bridge32.StandardOutput.ReadLine();
                    if (string.IsNullOrEmpty(resp))
                        return (false, "x86 注入器未返回结果");
                    using var doc = JsonDocument.Parse(resp);
                    return (doc.RootElement.GetProperty("ok").GetBoolean(), doc.RootElement.GetProperty("msg").GetString() ?? "");
                }
                catch (Exception ex)
                {
                    return (false, ex.Message);
                }
            }
        }

        public void ApplySettings(int codepage, int flushDelay)
        {
            SharedWebViewEnv.Config.Codepage = codepage;
            SharedWebViewEnv.Config.FlushDelay = flushDelay;
            SharedWebViewEnv.SaveConfig();
            if (_host64Ready)
                LunaHostNative.Luna_Settings(flushDelay, codepage, 3000, 1000000, false);
        }

        public void Attach(uint pid, bool is64Bit)
        {
            InitHost64();
            if (!_host64Ready) return;
            lock (_pidArch) _pidArch[pid] = is64Bit;
            Task.Run(() =>
            {
                LunaHostNative.Luna_ConnectProcess(pid);
                if (!LunaHostNative.Luna_CheckIfNeedInject(pid))
                {
                    Log($"进程 {pid} 已注入过，直接连接");
                    return;
                }
                if (is64Bit)
                {
                    string dll = Path.Combine(_hookDir, "LunaHook64.dll");
                    var (ok, msg) = NativeInjector.InjectDll(pid, dll);
                    Log($"[x64注入] {msg}");
                }
                else
                {
                    var (ok, msg) = Inject32ViaBridge(pid);
                    Log($"[x86注入] {msg}");
                }
            });
        }

        public void InsertHookCode(uint pid, bool is64Bit, string code)
        {
            if (!_host64Ready || string.IsNullOrWhiteSpace(code)) return;
            LunaHostNative.Luna_InsertHookCode(pid, code);
            Log($"已发送 HookCode: {code} (pid={pid})");
        }

        public void SyncThread(HookThreadEventArgs t, bool sync)
        {
            if (_host64Ready)
                LunaHostNative.Luna_SyncThread(t.Tp, sync);
        }

        public void DetachAll()
        {
            if (!_host64Ready) return;
            uint[] list;
            lock (_pids) list = _pids.ToArray();
            foreach (var p in list)
                LunaHostNative.Luna_DetachProcess(p);
        }

        public void Dispose()
        {
            try { DetachAll(); } catch { }
            lock (_bridgeLock)
            {
                try
                {
                    if (_bridge32 != null && !_bridge32.HasExited)
                    {
                        _bridge32.StandardInput.WriteLine("{\"cmd\":\"quit\"}");
                        _bridge32.StandardInput.Flush();
                        if (!_bridge32.WaitForExit(500)) _bridge32.Kill();
                    }
                }
                catch { }
            }
        }
    }
}
```

## LunaShell/JetBrainsTheme.xaml
```xml
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <!-- JetBrains New UI Darcula Design Tokens -->
    <Color x:Key="JbBgBaseColor">#1E1F22</Color>
    <Color x:Key="JbBgPanelColor">#2B2D30</Color>
    <Color x:Key="JbBgHeaderColor">#2B2D30</Color>
    <Color x:Key="JbBgInputColor">#18191C</Color>
    <Color x:Key="JbBgHoverColor">#393B40</Color>
    <Color x:Key="JbBgSelectedColor">#2E436E</Color>
    <Color x:Key="JbBorderColor">#393B40</Color>
    <Color x:Key="JbAccentColor">#3574F0</Color>
    <Color x:Key="JbAccentHoverColor">#4A84F5</Color>
    <Color x:Key="JbDangerColor">#C94F4F</Color>
    <Color x:Key="JbDangerHoverColor">#DB5C5C</Color>
    <Color x:Key="JbSuccessColor">#57965C</Color>
    <Color x:Key="JbWarningColor">#D19A66</Color>
    <Color x:Key="JbTextColor">#DFE1E5</Color>
    <Color x:Key="JbTextMutedColor">#8C919B</Color>

    <SolidColorBrush x:Key="JbBgBase" Color="{StaticResource JbBgBaseColor}" />
    <SolidColorBrush x:Key="JbBgPanel" Color="{StaticResource JbBgPanelColor}" />
    <SolidColorBrush x:Key="JbBgHeader" Color="{StaticResource JbBgHeaderColor}" />
    <SolidColorBrush x:Key="JbBgInput" Color="{StaticResource JbBgInputColor}" />
    <SolidColorBrush x:Key="JbBgHover" Color="{StaticResource JbBgHoverColor}" />
    <SolidColorBrush x:Key="JbBgSelected" Color="{StaticResource JbBgSelectedColor}" />
    <SolidColorBrush x:Key="JbBorder" Color="{StaticResource JbBorderColor}" />
    <SolidColorBrush x:Key="JbAccent" Color="{StaticResource JbAccentColor}" />
    <SolidColorBrush x:Key="JbAccentHover" Color="{StaticResource JbAccentHoverColor}" />
    <SolidColorBrush x:Key="JbDanger" Color="{StaticResource JbDangerColor}" />
    <SolidColorBrush x:Key="JbDangerHover" Color="{StaticResource JbDangerHoverColor}" />
    <SolidColorBrush x:Key="JbSuccess" Color="{StaticResource JbSuccessColor}" />
    <SolidColorBrush x:Key="JbWarning" Color="{StaticResource JbWarningColor}" />
    <SolidColorBrush x:Key="JbText" Color="{StaticResource JbTextColor}" />
    <SolidColorBrush x:Key="JbTextMuted" Color="{StaticResource JbTextMutedColor}" />

    <!-- ScrollBar -->
    <Style TargetType="ScrollBar">
        <Setter Property="Background" Value="Transparent" />
        <Setter Property="Width" Value="8" />
        <Setter Property="MinWidth" Value="8" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ScrollBar">
                    <Grid Background="Transparent">
                        <Track x:Name="PART_Track" IsDirectionReversed="True">
                            <Track.Thumb>
                                <Thumb>
                                    <Thumb.Template>
                                        <ControlTemplate TargetType="Thumb">
                                            <Border x:Name="bd" Margin="1" CornerRadius="3" Background="#43454A" />
                                            <ControlTemplate.Triggers>
                                                <Trigger Property="IsMouseOver" Value="True">
                                                    <Setter TargetName="bd" Property="Background" Value="#5E6169" />
                                                </Trigger>
                                            </ControlTemplate.Triggers>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                    <ControlTemplate.Triggers>
                        <Trigger Property="Orientation" Value="Horizontal">
                            <Setter Property="Height" Value="8" />
                            <Setter Property="MinHeight" Value="8" />
                            <Setter Property="Width" Value="Auto" />
                            <Setter TargetName="PART_Track" Property="IsDirectionReversed" Value="False" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Buttons -->
    <Style x:Key="JbBtn" TargetType="Button">
        <Setter Property="Background" Value="#313338" />
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="BorderBrush" Value="{StaticResource JbBorder}" />
        <Setter Property="BorderThickness" Value="1" />
        <Setter Property="Padding" Value="10,5" />
        <Setter Property="FontSize" Value="12.5" />
        <Setter Property="Cursor" Value="Hand" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="5" Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbBgHover}" />
                            <Setter TargetName="bd" Property="BorderBrush" Value="#4E5157" />
                        </Trigger>
                        <Trigger Property="IsPressed" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="#43454A" />
                        </Trigger>
                        <Trigger Property="IsEnabled" Value="False">
                            <Setter Property="Opacity" Value="0.45" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="JbPrimaryBtn" TargetType="Button" BasedOn="{StaticResource JbBtn}">
        <Setter Property="Background" Value="{StaticResource JbAccent}" />
        <Setter Property="BorderBrush" Value="{StaticResource JbAccent}" />
        <Setter Property="Foreground" Value="#FFFFFF" />
        <Setter Property="FontWeight" Value="SemiBold" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="bd" Background="{TemplateBinding Background}" CornerRadius="5" Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbAccentHover}" />
                        </Trigger>
                        <Trigger Property="IsPressed" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="#2D62CC" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="JbDangerBtn" TargetType="Button" BasedOn="{StaticResource JbPrimaryBtn}">
        <Setter Property="Background" Value="#4C2629" />
        <Setter Property="Foreground" Value="#FFB4BA" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="bd" Background="{TemplateBinding Background}" BorderBrush="#6E353A" BorderThickness="1"
                            CornerRadius="5" Padding="{TemplateBinding Padding}">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbDanger}" />
                            <Setter Property="Foreground" Value="#FFFFFF" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="JbIconBtn" TargetType="Button">
        <Setter Property="Background" Value="Transparent" />
        <Setter Property="Foreground" Value="{StaticResource JbTextMuted}" />
        <Setter Property="BorderThickness" Value="0" />
        <Setter Property="Width" Value="30" />
        <Setter Property="Height" Value="28" />
        <Setter Property="FontSize" Value="13" />
        <Setter Property="Cursor" Value="Hand" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="bd" Background="{TemplateBinding Background}" CornerRadius="5">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbBgHover}" />
                            <Setter Property="Foreground" Value="{StaticResource JbText}" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="JbWinCloseBtn" TargetType="Button" BasedOn="{StaticResource JbIconBtn}">
        <Setter Property="Width" Value="40" />
        <Setter Property="Height" Value="36" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="bd" Background="Transparent">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="#C42B1C" />
                            <Setter Property="Foreground" Value="#FFFFFF" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="JbWinCtrlBtn" TargetType="Button" BasedOn="{StaticResource JbIconBtn}">
        <Setter Property="Width" Value="40" />
        <Setter Property="Height" Value="36" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="bd" Background="Transparent">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbBgHover}" />
                            <Setter Property="Foreground" Value="#FFFFFF" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="JbStripBtn" TargetType="Button">
        <Setter Property="Background" Value="Transparent" />
        <Setter Property="Foreground" Value="{StaticResource JbTextMuted}" />
        <Setter Property="Width" Value="36" />
        <Setter Property="Height" Value="36" />
        <Setter Property="Margin" Value="0,3" />
        <Setter Property="FontSize" Value="15" />
        <Setter Property="Cursor" Value="Hand" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Button">
                    <Border x:Name="bd" Background="{TemplateBinding Background}" CornerRadius="6">
                        <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbBgHover}" />
                            <Setter Property="Foreground" Value="{StaticResource JbText}" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- TextBox -->
    <Style x:Key="JbTextBox" TargetType="TextBox">
        <Setter Property="Background" Value="{StaticResource JbBgInput}" />
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="CaretBrush" Value="#FFFFFF" />
        <Setter Property="SelectionBrush" Value="{StaticResource JbAccent}" />
        <Setter Property="BorderBrush" Value="{StaticResource JbBorder}" />
        <Setter Property="BorderThickness" Value="1" />
        <Setter Property="Padding" Value="8,5" />
        <Setter Property="FontSize" Value="12.5" />
        <Setter Property="VerticalContentAlignment" Value="Center" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="TextBox">
                    <Border x:Name="bd" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="5">
                        <ScrollViewer x:Name="PART_ContentHost" Margin="1" VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsKeyboardFocused" Value="True">
                            <Setter TargetName="bd" Property="BorderBrush" Value="{StaticResource JbAccent}" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- CheckBox -->
    <Style x:Key="JbCheckBox" TargetType="CheckBox">
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="FontSize" Value="12.5" />
        <Setter Property="Cursor" Value="Hand" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="CheckBox">
                    <StackPanel Orientation="Horizontal" VerticalAlignment="Center">
                        <Border x:Name="box" Width="16" Height="16" CornerRadius="4"
                                Background="{StaticResource JbBgInput}" BorderBrush="#5A5D63" BorderThickness="1.2">
                            <Path x:Name="mark" Data="M 3,8 L 6.5,11.5 L 13,4.5" Stroke="#FFFFFF"
                                  StrokeThickness="2" Visibility="Collapsed"
                                  StrokeStartLineCap="Round" StrokeEndLineCap="Round" />
                        </Border>
                        <ContentPresenter Margin="7,0,0,0" VerticalAlignment="Center" />
                    </StackPanel>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsChecked" Value="True">
                            <Setter TargetName="box" Property="Background" Value="{StaticResource JbAccent}" />
                            <Setter TargetName="box" Property="BorderBrush" Value="{StaticResource JbAccent}" />
                            <Setter TargetName="mark" Property="Visibility" Value="Visible" />
                        </Trigger>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="box" Property="BorderBrush" Value="{StaticResource JbAccentHover}" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- ComboBox -->
    <Style x:Key="JbComboBoxItem" TargetType="ComboBoxItem">
        <Setter Property="Background" Value="Transparent" />
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="Padding" Value="8,5" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ComboBoxItem">
                    <Border x:Name="bd" Background="{TemplateBinding Background}" Padding="{TemplateBinding Padding}" CornerRadius="4" Margin="2,1">
                        <ContentPresenter />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsHighlighted" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbBgSelected}" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="JbComboBox" TargetType="ComboBox">
        <Setter Property="Background" Value="{StaticResource JbBgInput}" />
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="BorderBrush" Value="{StaticResource JbBorder}" />
        <Setter Property="BorderThickness" Value="1" />
        <Setter Property="Padding" Value="8,4" />
        <Setter Property="FontSize" Value="12.5" />
        <Setter Property="ItemContainerStyle" Value="{StaticResource JbComboBoxItem}" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ComboBox">
                    <Grid>
                        <ToggleButton x:Name="ToggleButton" Focusable="False" ClickMode="Press"
                                      IsChecked="{Binding IsDropDownOpen, Mode=TwoWay, RelativeSource={RelativeSource TemplatedParent}}">
                            <ToggleButton.Template>
                                <ControlTemplate TargetType="ToggleButton">
                                    <Border x:Name="bd" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}"
                                            BorderThickness="1" CornerRadius="5">
                                        <TextBlock Text="▾" Foreground="{StaticResource JbTextMuted}" HorizontalAlignment="Right"
                                                   VerticalAlignment="Center" Margin="0,0,8,0" FontSize="11" />
                                    </Border>
                                    <ControlTemplate.Triggers>
                                        <Trigger Property="IsMouseOver" Value="True">
                                            <Setter TargetName="bd" Property="BorderBrush" Value="#5A5D63" />
                                        </Trigger>
                                        <Trigger Property="IsChecked" Value="True">
                                            <Setter TargetName="bd" Property="BorderBrush" Value="{StaticResource JbAccent}" />
                                        </Trigger>
                                    </ControlTemplate.Triggers>
                                </ControlTemplate>
                            </ToggleButton.Template>
                        </ToggleButton>
                        <ContentPresenter IsHitTestVisible="False" Margin="9,4,22,4" VerticalAlignment="Center"
                                          Content="{TemplateBinding SelectionBoxItem}"
                                          ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}" />
                        <Popup x:Name="PART_Popup" Placement="Bottom" IsOpen="{TemplateBinding IsDropDownOpen}"
                               AllowsTransparency="True" Focusable="False" PopupAnimation="Fade">
                            <Border Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbBorder}"
                                    BorderThickness="1" CornerRadius="6" Margin="0,2,0,0"
                                    MinWidth="{TemplateBinding ActualWidth}">
                                <ScrollViewer MaxHeight="240" Padding="2">
                                    <ItemsPresenter />
                                </ScrollViewer>
                            </Border>
                        </Popup>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- Slider -->
    <Style x:Key="JbSlider" TargetType="Slider">
        <Setter Property="VerticalAlignment" Value="Center" />
        <Setter Property="Cursor" Value="Hand" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Slider">
                    <Grid Height="20">
                        <Border Height="4" CornerRadius="2" Background="#3F4147" VerticalAlignment="Center" />
                        <Track x:Name="PART_Track">
                            <Track.Thumb>
                                <Thumb>
                                    <Thumb.Template>
                                        <ControlTemplate TargetType="Thumb">
                                            <Ellipse x:Name="el" Width="14" Height="14" Fill="{StaticResource JbAccent}"
                                                     Stroke="#FFFFFF" StrokeThickness="1.5" />
                                            <ControlTemplate.Triggers>
                                                <Trigger Property="IsMouseOver" Value="True">
                                                    <Setter TargetName="el" Property="Fill" Value="{StaticResource JbAccentHover}" />
                                                </Trigger>
                                            </ControlTemplate.Triggers>
                                        </ControlTemplate>
                                    </Thumb.Template>
                                </Thumb>
                            </Track.Thumb>
                        </Track>
                    </Grid>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- ListBox -->
    <Style x:Key="JbListBoxItem" TargetType="ListBoxItem">
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="Padding" Value="8,6" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ListBoxItem">
                    <Border x:Name="bd" Background="Transparent" CornerRadius="5" Margin="2,1" Padding="{TemplateBinding Padding}">
                        <ContentPresenter />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="#313338" />
                        </Trigger>
                        <Trigger Property="IsSelected" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbBgSelected}" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <!-- GridViewColumnHeader & ListViewItem -->
    <Style TargetType="GridViewColumnHeader">
        <Setter Property="Background" Value="{StaticResource JbBgPanel}" />
        <Setter Property="Foreground" Value="{StaticResource JbTextMuted}" />
        <Setter Property="FontSize" Value="12" />
        <Setter Property="FontWeight" Value="SemiBold" />
        <Setter Property="Padding" Value="8,6" />
        <Setter Property="BorderBrush" Value="{StaticResource JbBorder}" />
        <Setter Property="BorderThickness" Value="0,0,1,1" />
        <Setter Property="HorizontalContentAlignment" Value="Left" />
    </Style>

    <Style x:Key="JbListViewItem" TargetType="ListViewItem">
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="Padding" Value="2,4" />
        <Setter Property="BorderBrush" Value="#2A2C30" />
        <Setter Property="BorderThickness" Value="0,0,0,1" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ListViewItem">
                    <Border x:Name="bd" Background="Transparent" BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="{TemplateBinding BorderThickness}" Padding="{TemplateBinding Padding}">
                        <GridViewRowPresenter VerticalAlignment="Center" />
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="IsMouseOver" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="#2A2D33" />
                        </Trigger>
                        <Trigger Property="IsSelected" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbBgSelected}" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>
</ResourceDictionary>
```

## LunaShell/LunaHookNative.cs
```csharp
using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace LunaHookCore
{
    [StructLayout(LayoutKind.Sequential)]
    public struct ThreadParam
    {
        public uint processId;
        public ulong addr;
        public ulong ctx;
        public ulong ctx2;

        public string ToKey(string hookCode) =>
            $"{processId}:{addr:X}:{ctx:X}:{ctx2:X}|{hookCode}";
    }

    public static class LunaHostNative
    {
        private const string DllAlias = "LunaHostNativeDll";
        private static bool _resolverSet;

        public static void EnsureResolver(string lunaHookDir)
        {
            if (_resolverSet) return;
            _resolverSet = true;
            string dllName = Environment.Is64BitProcess ? "LunaHost64.dll" : "LunaHost32.dll";
            string fullPath = Path.Combine(lunaHookDir, dllName);
            NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(), (name, asm, path) =>
            {
                if (name == DllAlias && File.Exists(fullPath))
                    return NativeLibrary.Load(fullPath);
                return IntPtr.Zero;
            });
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ProcessEvent(uint pid);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ThreadEventMaybeEmbed(IntPtr hookcode, IntPtr hookname, ThreadParam tp, [MarshalAs(UnmanagedType.I1)] bool isEmbedable);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void ThreadEvent(IntPtr hookcode, IntPtr hookname, ThreadParam tp);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void OutputCallback(IntPtr hookcode, IntPtr hookname, ThreadParam tp, IntPtr text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void HostInfoHandler(int type, IntPtr log);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void HookInsertHandler(uint pid, ulong address, IntPtr hookcode);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EmbedCallback(IntPtr text, ThreadParam tp);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate IntPtr I18NQueryCallback(IntPtr text);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        public delegate void EmuGameInfoCallback(IntPtr id, IntPtr title, IntPtr version);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_Start(
            ProcessEvent connect,
            ProcessEvent disconnect,
            ThreadEventMaybeEmbed create,
            ThreadEvent destroy,
            OutputCallback output,
            HostInfoHandler hostInfo,
            HookInsertHandler hookInsert,
            EmbedCallback embed,
            I18NQueryCallback i18nQuery,
            EmuGameInfoCallback emuGameInfo);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        [return: MarshalAs(UnmanagedType.I1)]
        public static extern bool Luna_CheckIfNeedInject(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_ConnectProcess(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_DetachProcess(uint pid);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_Settings(
            int flushDelay,
            int defaultCodepage,
            int maxBufferSize,
            int maxHistorySize,
            [MarshalAs(UnmanagedType.I1)] bool enablePCHooks);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_InsertPCHooks(uint pid, int which);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Unicode)]
        public static extern void Luna_InsertHookCode(uint pid, string hookcode);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_RemoveHook(uint pid, ulong addr);

        [DllImport(DllAlias, CallingConvention = CallingConvention.Cdecl)]
        public static extern void Luna_SyncThread(ThreadParam tp, [MarshalAs(UnmanagedType.I1)] bool sync);

        public static string Uni(IntPtr p) => p == IntPtr.Zero ? "" : (Marshal.PtrToStringUni(p) ?? "");
        public static string Utf8(IntPtr p) => p == IntPtr.Zero ? "" : (Marshal.PtrToStringUTF8(p) ?? "");
    }
}
```

## LunaShell/LunaShell.csproj
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net11.0-windows10.0.19041.0</TargetFramework>
    <SupportedOSPlatformVersion>10.0.17763.0</SupportedOSPlatformVersion>
    <UseWPF>true</UseWPF>
    <PlatformTarget>x64</PlatformTarget>
    <Nullable>disable</Nullable>
    <ImplicitUsings>disable</ImplicitUsings>
    <AssemblyName>LunaShell</AssemblyName>
    <UseWindowsForms>true</UseWindowsForms>
    <ApplicationManifest>app.manifest</ApplicationManifest>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Jint" Version="4.19.0" />
    <PackageReference Include="Microsoft.Data.Sqlite" Version="11.0.1" />
    <PackageReference Include="Microsoft.Web.WebView2" Version="1.0.4443.33" />
  </ItemGroup>
  <Target Name="CopyLunaAssets" AfterTargets="Build" Condition="Exists('$(MSBuildProjectDirectory)\..\out\LunaHook')">
    <ItemGroup>
      <_LunaHookDlls Include="$(MSBuildProjectDirectory)\..\out\LunaHook\*.dll" />
      <_BridgeFiles Include="$(MSBuildProjectDirectory)\..\out\LunaHookBridge32.*" />
    </ItemGroup>
    <Copy SourceFiles="@(_LunaHookDlls)" DestinationFolder="$(TargetDir)LunaHook" SkipUnchangedFiles="true" Condition="'$(TargetDir)' != '$(MSBuildProjectDirectory)\..\out\'" />
    <Copy SourceFiles="@(_BridgeFiles)" DestinationFolder="$(TargetDir)" SkipUnchangedFiles="true" Condition="'$(TargetDir)' != '$(MSBuildProjectDirectory)\..\out\'" />
    <Copy SourceFiles="$(MSBuildProjectDirectory)\..\out\config.json" DestinationFolder="$(TargetDir)" Condition="!Exists('$(TargetDir)config.json') And Exists('$(MSBuildProjectDirectory)\..\out\config.json')" />
  </Target>
</Project>
```

## LunaShell/NativeInjector.cs
```csharp
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace LunaHookCore
{
    public static class NativeInjector
    {
        private const uint PROCESS_CREATE_THREAD = 0x0002;
        private const uint PROCESS_QUERY_INFORMATION = 0x0400;
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint PROCESS_VM_OPERATION = 0x0008;
        private const uint PROCESS_VM_WRITE = 0x0020;
        private const uint PROCESS_VM_READ = 0x0010;
        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_READWRITE = 0x04;
        private const uint WAIT_OBJECT_0 = 0;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool IsWow64Process(IntPtr hProc, out bool isWow64);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProc, IntPtr addr, UIntPtr size, uint allocType, uint protect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr hProc, IntPtr addr, UIntPtr size, uint freeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProc, IntPtr addr, byte[] buffer, UIntPtr size, out UIntPtr written);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr GetModuleHandleW(string moduleName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hMod, string procName);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateRemoteThread(IntPtr hProc, IntPtr attr, UIntPtr stack, IntPtr start, IntPtr param, uint flags, IntPtr tid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr h, uint ms);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool QueryFullProcessImageNameW(IntPtr hProc, uint flags, StringBuilder exeName, ref uint size);

        public static bool IsProcess64Bit(uint pid)
        {
            if (!Environment.Is64BitOperatingSystem) return false;
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return false;
            try
            {
                return IsWow64Process(h, out bool isWow64) && !isWow64;
            }
            finally { CloseHandle(h); }
        }

        public static string GetProcessExePath(uint pid)
        {
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return "";
            try
            {
                uint cap = 1024;
                var sb = new StringBuilder((int)cap);
                return QueryFullProcessImageNameW(h, 0, sb, ref cap) ? sb.ToString() : "";
            }
            finally { CloseHandle(h); }
        }

        public static (bool ok, string msg) InjectDll(uint pid, string dllPath)
        {
            if (!File.Exists(dllPath))
                return (false, $"找不到 DLL: {dllPath}");

            IntPtr hProc = OpenProcess(
                PROCESS_CREATE_THREAD | PROCESS_QUERY_INFORMATION | PROCESS_VM_OPERATION | PROCESS_VM_WRITE | PROCESS_VM_READ,
                false, pid);
            if (hProc == IntPtr.Zero)
            {
                int err = Marshal.GetLastWin32Error();
                return (false, err == 5 ? "权限不足，请以管理员身份运行 LunaShell.exe" : $"OpenProcess 失败 (err={err})");
            }

            IntPtr mem = IntPtr.Zero;
            bool safeToFree = true;
            try
            {
                byte[] bytes = Encoding.Unicode.GetBytes(dllPath + "\0");
                mem = VirtualAllocEx(hProc, IntPtr.Zero, (UIntPtr)bytes.Length, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (mem == IntPtr.Zero)
                    return (false, $"VirtualAllocEx 失败 (err={Marshal.GetLastWin32Error()})");

                if (!WriteProcessMemory(hProc, mem, bytes, (UIntPtr)bytes.Length, out _))
                    return (false, $"WriteProcessMemory 失败 (err={Marshal.GetLastWin32Error()})");

                IntPtr pLoadLib = GetProcAddress(GetModuleHandleW("kernel32.dll"), "LoadLibraryW");
                if (pLoadLib == IntPtr.Zero)
                    return (false, "获取 LoadLibraryW 地址失败");

                IntPtr hThread = CreateRemoteThread(hProc, IntPtr.Zero, UIntPtr.Zero, pLoadLib, mem, 0, IntPtr.Zero);
                if (hThread == IntPtr.Zero)
                    return (false, $"CreateRemoteThread 失败 (err={Marshal.GetLastWin32Error()})");

                uint wait = WaitForSingleObject(hThread, 5000);
                CloseHandle(hThread);
                safeToFree = wait == WAIT_OBJECT_0;
                return (true, safeToFree ? "DLL 注入完成" : "DLL 注入等待超时（可能被杀软拦截）");
            }
            finally
            {
                if (mem != IntPtr.Zero && safeToFree)
                    VirtualFreeEx(hProc, mem, UIntPtr.Zero, MEM_RELEASE);
                CloseHandle(hProc);
            }
        }
    }
}
```

## LunaShell/OverlayWindow.xaml
```xml
<Window x:Class="LunaShell.OverlayWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:wv2="clr-namespace:Microsoft.Web.WebView2.Wpf;assembly=Microsoft.Web.WebView2.Wpf"
        Title="LunaShell Overlay"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        Topmost="True"
        ShowInTaskbar="False"
        ResizeMode="NoResize"
        Width="520" Height="100">
    <Grid Background="Transparent">
        <wv2:WebView2CompositionControl x:Name="OverlayView" />
    </Grid>
</Window>
```

## LunaShell/OverlayWindow.xaml.cs
```csharp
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
        private HwndSource _overlaySource;
        private System.Windows.Threading.DispatcherTimer _magpieWatchTimer;
        private FileSystemWatcher _animWatcher;
        private System.Threading.Timer _animReloadTimer;

        private long _gameHwnd;
        private string _currentSpeaker = "";
        private string _currentText = "";
        private string _lastRawText = "";
        private string _lastHookName = "";
        private string _lastHookCode = "";
        private string _lastSpeakerHint = "";
        private GameRecord _lastGameRecord;
        private double _dragStartLeft;
        private double _dragStartTop;
        private bool _exiting;
        private bool _clickThrough;
        private bool _hookPaused;
        private bool _magpieScalingActive;
        private bool _wasMagpieScalingBeforeLookup;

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
      textEl.style.maxWidth = e.data.maxWidth + 'px';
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

        public const string DefaultAnimJs = @"// LunaShell 悬浮窗表现层打字机动画脚本（保存后自动热重载）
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
      else if (/[。！？…!?]/.test(item.ch)) delay = Math.round(baseMs * 2.2);
      else if (/[、，,]/.test(item.ch)) delay = Math.round(baseMs * 1.4);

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
                    if (notify) ShowToast("overlay_anim.js 语法错误");
                    return;
                }
                if (notify) ShowToast("已热重载 overlay_anim.js");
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
            ShowToast("已重置悬浮窗位置");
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
            Topmost = c.Topmost || (_magpieScalingActive && c.MagpieKeepOverlayAbove);
            PostJson(new
            {
                type = "style",
                fontFamily = c.FontFamily,
                fontWeight = c.FontWeight,
                textColor = c.TextColor,
                strokeColor = c.StrokeColor,
                speakerColor = c.SpeakerColor,
                speakerBgColor = c.SpeakerBgColor,
                lineHeight = c.LineHeight,
                textShadow = c.TextShadow,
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
            SyncMagpieZOrderTick();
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

            Reg("toggle_overlay", ToggleOverlay, "显示/隐藏悬浮窗");
            Reg("open_palette", () => _palette?.Open(), "命令面板");
            Reg("toggle_dict", () => { if (_dictWin.IsVisible) _dictWin.ReturnToGame(); else _ = DoLookupAsync(""); }, "切换查词浏览器");
            Reg("prev_line", () => StepBacklog(1), "上一句台词");
            Reg("next_line", () => StepBacklog(-1), "下一句台词");
            Reg("skip_anim", SkipAnimation, "跳过打字机动画");
            Reg("copy_line", CopyCurrentLine, "复制当前台词");
            Reg("lookup_clipboard", LookupClipboardOrCurrent, "查剪贴板/当前句");
            Reg("toggle_passthrough", ToggleClickThrough, "悬浮窗鼠标穿透");
            Reg("toggle_pause_hook", TogglePauseHook, "暂停/恢复 Hook");
            Reg("open_workbench", () => { _wbWin.Show(); _wbWin.Activate(); }, "打开工作台");
            Reg("screenshot", () => { Win32.SendAltShiftS(); ShowToast("已发送截图热键"); }, "截图");
            Reg("latest_line", JumpToLatestLine, "回到最新台词");
            Reg("lookup_current", LookupCurrentLine, "直接查当前句");
            Reg("copy_full_line", CopyFullLine, "复制说话人与台词");
            Reg("reprocess_line", ReprocessLastLine, "重跑当前句文本脚本");
            Reg("edit_game_script", EditCurrentGameScript, "编辑当前游戏脚本");
            Reg("open_games", () => _wbWin.SwitchPage("games"), "打开游戏管理器");
            Reg("open_history", () => _wbWin.SwitchPage("history"), "打开台词数据库");
            Reg("toggle_topmost", ToggleTopmost, "切换悬浮窗置顶");
            Reg("font_up", () => AdjustFontSize(2), "增大悬浮窗字体");
            Reg("font_down", () => AdjustFontSize(-2), "减小悬浮窗字体");
            Reg("toggle_typewriter", ToggleTypewriter, "开关打字机动画");
            Reg("clear_overlay", ClearOverlayText, "清空悬浮窗显示");
            Reg("toggle_magpie", ToggleMagpieScaling, "Magpie 缩放切换");
        }

        private void ToggleMagpieScaling()
        {
            _ = TriggerMagpieInternalAsync();
        }

        private async Task TriggerMagpieInternalAsync()
        {
            bool ok = await Win32.TriggerMagpieAsync(_gameHwnd, msg => Dispatcher.BeginInvoke(() => AppLog.Write(msg)));
            if (!ok)
                Dispatcher.BeginInvoke(() => ShowToast("未找到 Magpie，请在设置中心配置路径"));
            else
                Dispatcher.BeginInvoke(() =>
                {
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                        Win32.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
                });
        }

        private IntPtr OverlayWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_NOACTIVATE = 3;

            if (msg == WM_MOUSEACTIVATE && _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }

            if (Win32.WM_MAGPIE_SCALINGCHANGED != 0 && (uint)msg == Win32.WM_MAGPIE_SCALINGCHANGED)
            {
                int state = wParam.ToInt32();
                if (state == 1 || state == 2 || state == 3)
                {
                    _magpieScalingActive = true;
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                    {
                        Topmost = true;
                        Win32.SetNoActivate(hwnd, true);
                        Win32.EnsureTopmostNoActivate(hwnd);
                        _ = Task.Delay(90).ContinueWith(_ => Dispatcher.BeginInvoke(() =>
                        {
                            if (!_exiting && IsVisible && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                                Win32.EnsureTopmostNoActivate(hwnd);
                        }));
                    }
                }
                else if (state == 0)
                {
                    _magpieScalingActive = false;
                    Win32.SetNoActivate(hwnd, false);
                    Topmost = SharedWebViewEnv.Config.Topmost;
                }
            }
            return IntPtr.Zero;
        }

        private void SyncMagpieZOrderTick()
        {
            if (_exiting || !IsVisible) return;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;

            bool scalingNow = Win32.IsMagpieScaling();
            if (scalingNow && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                if (!_magpieScalingActive)
                {
                    _magpieScalingActive = true;
                    Topmost = true;
                    Win32.SetNoActivate(hwnd, true);
                }
                Win32.EnsureTopmostNoActivate(hwnd);
            }
            else if (_magpieScalingActive)
            {
                _magpieScalingActive = false;
                Win32.SetNoActivate(hwnd, false);
                Topmost = SharedWebViewEnv.Config.Topmost;
            }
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
            ShowToast(_clickThrough ? "已开启鼠标穿透" : "已关闭鼠标穿透");
        }

        private void TogglePauseHook()
        {
            _hookPaused = !_hookPaused;
            ShowToast(_hookPaused ? "已暂停 Hook 捕获" : "已恢复 Hook 捕获");
        }

        private void SkipAnimation() => PostJson(new { type = "skip_anim" });

        private void StepBacklog(int delta)
        {
            var step = _history.Step(delta);
            if (!step.HasValue) return;
            string b = step.Value.offset == 0 ? "" : $"历史 -{step.Value.offset}/{step.Value.total}";
            PushTextToOverlay(step.Value.speaker, step.Value.text, b);
        }

        private void CopyCurrentLine()
        {
            if (string.IsNullOrEmpty(_currentText)) return;
            try
            {
                Clipboard.SetText(_currentText);
                ShowToast("已复制当前台词");
            }
            catch { }
        }

        private void CopyFullLine()
        {
            if (string.IsNullOrEmpty(_currentText)) return;
            try
            {
                string full = string.IsNullOrEmpty(_currentSpeaker) ? _currentText : $"{_currentSpeaker}: {_currentText}";
                Clipboard.SetText(full);
                ShowToast("已复制完整台词");
            }
            catch { }
        }

        private void JumpToLatestLine()
        {
            if (_history.Items.Count == 0) return;
            _history.ResetCursor();
            var latest = _history.Items[0];
            PushTextToOverlay(latest.Speaker, latest.Text);
            ShowToast("已回到最新台词");
        }

        private void LookupCurrentLine()
        {
            if (!string.IsNullOrWhiteSpace(_currentText))
                _ = DoLookupAsync(_currentText);
            else
                _ = DoLookupAsync("");
        }

        private void ReprocessLastLine()
        {
            if (string.IsNullOrEmpty(_lastRawText)) { ShowToast("尚无已捕获的裸文本"); return; }
            var res = TextScriptEngine.Process(_lastGameRecord, _lastRawText, _lastHookName, _lastHookCode, _lastGameRecord?.ExeName ?? "", _lastSpeakerHint);
            if (res.drop)
            {
                ShowToast("脚本返回 drop: true");
                return;
            }
            string sp = (res.speaker ?? "").Trim();
            string tx = (res.text ?? "").Trim();
            if (!string.IsNullOrEmpty(tx))
            {
                PushTextToOverlay(sp, tx);
                ShowToast("已用最新脚本重处理");
            }
        }

        private void EditCurrentGameScript()
        {
            _wbWin.OpenScriptsPageWithRaw(_lastGameRecord, _lastRawText, _lastHookCode, _lastHookName);
        }

        private void ToggleTopmost()
        {
            SharedWebViewEnv.Config.Topmost = !SharedWebViewEnv.Config.Topmost;
            SharedWebViewEnv.SaveConfig();
            ApplyStyleToOverlay();
            _wbWin?.RefreshSettingsUI();
            ShowToast(SharedWebViewEnv.Config.Topmost ? "已开启悬浮窗置顶" : "已取消悬浮窗置顶");
        }

        private void AdjustFontSize(int delta)
        {
            SharedWebViewEnv.Config.FontSize = Math.Clamp(SharedWebViewEnv.Config.FontSize + delta, 16, 52);
            SharedWebViewEnv.SaveConfig();
            ApplyStyleToOverlay();
            _wbWin?.RefreshSettingsUI();
            ShowToast($"字体大小: {SharedWebViewEnv.Config.FontSize}px");
        }

        private void ToggleTypewriter()
        {
            SharedWebViewEnv.Config.TypewriterEnabled = !SharedWebViewEnv.Config.TypewriterEnabled;
            SharedWebViewEnv.SaveConfig();
            ApplyStyleToOverlay();
            _wbWin?.RefreshSettingsUI();
            ShowToast(SharedWebViewEnv.Config.TypewriterEnabled ? "已开启打字机动画" : "已关闭打字机动画");
        }

        private void ClearOverlayText()
        {
            PushTextToOverlay("", "");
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
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && Win32.IsMagpieScaling())
                Win32.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
        }

        private async Task DoLookupAsync(string word)
        {
            word = (word ?? "").Trim();
            _wasMagpieScalingBeforeLookup = Win32.IsMagpieScaling();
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
            new PaletteCommand { Icon = "🎮", Title = "游戏库（转区启动 / VNDB / 封面）", Subtitle = "管理游戏与专属文本脚本", Shortcut = SharedWebViewEnv.GetHotkey("open_workbench"), Keywords = "game library vndb le launch", Run = () => _wbWin.SwitchPage("games") },
            new PaletteCommand { Icon = "🔌", Title = "Hook 工作台（附加游戏 / 线程）", Subtitle = "管理进程注入与 HookCode", Keywords = "hook attach game", Run = () => _wbWin.SwitchPage("hook") },
            new PaletteCommand { Icon = "📜", Title = "台词数据库 (SQLite Backlog)", Subtitle = "搜索 / 导出 / 回看历史句", Keywords = "history backlog log db sqlite", Run = () => _wbWin.SwitchPage("history") },
            new PaletteCommand { Icon = "⛶", Title = "用 Magpie 缩放 / 切换全屏游戏", Subtitle = "启动 Magpie 并对游戏窗口触发缩放", Shortcut = SharedWebViewEnv.GetHotkey("toggle_magpie"), Keywords = "magpie scale fullscreen", Run = ToggleMagpieScaling },
            new PaletteCommand { Icon = "📖", Title = "打开零AI分屏查词浏览器", Subtitle = "Yomitan + Google纯网页", Shortcut = SharedWebViewEnv.GetHotkey("toggle_dict"), Keywords = "dict browser search yomitan", Run = () => _ = DoLookupAsync("") },
            new PaletteCommand { Icon = "⚙", Title = "打开设置中心（外观/动画/LE/快捷键）", Subtitle = "自定义全局快捷键与转区启动器", Keywords = "settings config font hotkey le", Run = () => _wbWin.SwitchPage("settings") },
            new PaletteCommand { Icon = "◫", Title = "显示 / 隐藏悬浮原文窗", Subtitle = "切换游戏内悬浮显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_overlay"), Keywords = "overlay toggle hide show", Run = ToggleOverlay },
            new PaletteCommand { Icon = "➡", Title = "切换悬浮窗鼠标穿透", Subtitle = "防止误点悬浮窗遮挡游戏操作", Shortcut = SharedWebViewEnv.GetHotkey("toggle_passthrough"), Keywords = "passthrough click through", Run = ToggleClickThrough },
            new PaletteCommand { Icon = "⏯", Title = "暂停 / 恢复 Hook 捕获", Subtitle = "临时冻结当前台词显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_pause_hook"), Keywords = "pause resume hook", Run = TogglePauseHook },
            new PaletteCommand { Icon = "📷", Title = "截图", Subtitle = "发送自定义截图快捷键", Shortcut = SharedWebViewEnv.GetHotkey("screenshot"), Keywords = "screenshot shot", Run = Win32.SendAltShiftS },
            new PaletteCommand { Icon = "⧉", Title = "复制当前台词", Subtitle = "复制最终台词到剪贴板", Shortcut = SharedWebViewEnv.GetHotkey("copy_line"), Keywords = "copy", Run = CopyCurrentLine },
            new PaletteCommand { Icon = "🔁", Title = "重跑当前句文本脚本", Subtitle = "用当前游戏 JS 脚本重新处理最近裸文本", Shortcut = SharedWebViewEnv.GetHotkey("reprocess_line"), Keywords = "reprocess script test", Run = ReprocessLastLine },
            new PaletteCommand { Icon = "🧩", Title = "打开文本脚本编辑器与沙盒", Subtitle = "针对当前游戏编辑并测试裸文本处理脚本", Shortcut = SharedWebViewEnv.GetHotkey("edit_game_script"), Keywords = "script js edit sandbox", Run = EditCurrentGameScript },
            new PaletteCommand { Icon = "⏮", Title = "回到最新台词", Subtitle = "退出历史回看状态", Shortcut = SharedWebViewEnv.GetHotkey("latest_line"), Keywords = "latest reset backlog", Run = JumpToLatestLine },
            new PaletteCommand { Icon = "📌", Title = "切换悬浮窗置顶", Subtitle = "开关 Topmost", Shortcut = SharedWebViewEnv.GetHotkey("toggle_topmost"), Keywords = "topmost pin", Run = ToggleTopmost },
            new PaletteCommand { Icon = "⌖", Title = "重置悬浮窗位置", Subtitle = "将悬浮窗移回主屏底部居中", Keywords = "reset position move", Run = ResetPosition },
            new PaletteCommand { Icon = "⏻", Title = "退出 LunaShell", Subtitle = "断开 Hook 并干净退出", Keywords = "exit quit close", Run = ExitApp },
        };

        private async Task InitAsync()
        {
            AppLog.Write("LunaShell Workbench v2 启动中...");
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
            _dictWin.OnReturnedToGame += () =>
            {
                if (_wasMagpieScalingBeforeLookup && SharedWebViewEnv.Config.MagpieRestoreOnBack && !Win32.IsMagpieScaling())
                {
                    _wasMagpieScalingBeforeLookup = false;
                    _ = Task.Delay(180).ContinueWith(_ => Win32.TriggerMagpieAsync(_gameHwnd));
                }
                else
                {
                    _wasMagpieScalingBeforeLookup = false;
                }
            };
            _hook = new HookManager();

            _wbWin = new WorkbenchWindow(
                _hook, _history,
                (rawText, hookName, hookCode, game, hwnd, speakerHint) =>
                {
                    if (hwnd != 0) _gameHwnd = hwnd;
                    _lastRawText = rawText ?? "";
                    _lastHookName = hookName ?? "";
                    _lastHookCode = hookCode ?? "";
                    _lastSpeakerHint = speakerHint ?? "";
                    _lastGameRecord = game;
                    if (_hookPaused) return null;

                    var res = TextScriptEngine.Process(game, rawText, hookName, hookCode, game?.ExeName ?? "", speakerHint);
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
                () => _ = LoadAnimScriptAsync(true),
                () => (_lastRawText, _lastHookName, _lastHookCode, _lastGameRecord)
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

            var overlayHwnd = new WindowInteropHelper(this).EnsureHandle();
            Win32.AllowMagpieMessages(overlayHwnd);
            _overlaySource = HwndSource.FromHwnd(overlayHwnd);
            _overlaySource?.AddHook(OverlayWndProc);
            _magpieWatchTimer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(500)
            };
            _magpieWatchTimer.Tick += (_, __) => SyncMagpieZOrderTick();
            _magpieWatchTimer.Start();

            _hook.InitHost64();
            if (SharedWebViewEnv.Config.ShowWorkbenchOnStart)
            {
                _wbWin.Show();
                _wbWin.Activate();
            }
            AppLog.Write("LunaShell v2 就绪。");
        }

        private void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;
            AppLog.Write("正在退出 LunaShell...");
            try
            {
                SharedWebViewEnv.Config.OverlayLeft = Left;
                SharedWebViewEnv.Config.OverlayTop = Top;
                SharedWebViewEnv.SaveConfig();
            }
            catch { }
            try { _animReloadTimer?.Dispose(); _animWatcher?.Dispose(); } catch { }
            try { _magpieWatchTimer?.Stop(); _overlaySource?.RemoveHook(OverlayWndProc); } catch { }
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
                    case "toggle_magpie": ToggleMagpieScaling(); break;
                    case "screenshot": Win32.SendAltShiftS(); ShowToast("已发送截图热键"); break;
                    case "open_dict": _ = DoLookupAsync(""); break;
                    case "copy_line": CopyCurrentLine(); break;
                    case "wheel": StepBacklog(root.GetProperty("delta").GetInt32()); break;
                    case "latest_line": JumpToLatestLine(); break;
                    case "skip_anim": SkipAnimation(); break;
                    case "lookup": _ = DoLookupAsync(root.GetProperty("word").GetString() ?? ""); break;
                    case "exit": ExitApp(); break;
                }
            }
            catch { }
        }
    }
}
```

## LunaShell/SharedWebViewEnv.cs
```csharp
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
        public string FontFamily { get; set; } = "Yu Gothic UI";
        public int FontWeight { get; set; } = 700;
        public string TextColor { get; set; } = "#FFFFFF";
        public string StrokeColor { get; set; } = "#000000";
        public string SpeakerColor { get; set; } = "#FFFFFF";
        public string SpeakerBgColor { get; set; } = "#3574F0";
        public double LineHeight { get; set; } = 1.38;
        public bool TextShadow { get; set; } = true;
        public bool AutoExtractSpeaker { get; set; } = true;
        public string MagpiePath { get; set; } = "";
        public string MagpieHotkey { get; set; } = "Win+Shift+A";
        public bool AutoScaleWithMagpie { get; set; } = false;
        public bool MagpieKeepOverlayAbove { get; set; } = true;
        public bool MagpieRestoreOnBack { get; set; } = true;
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
        public string ScriptEditorCmd { get; set; } = "";
        public double DictWidth { get; set; } = 1280;
        public double DictHeight { get; set; } = 780;
        public double DictSplitWidth { get; set; } = 460;
        public double WorkbenchWidth { get; set; } = 1120;
        public double WorkbenchHeight { get; set; } = 700;
        public Dictionary<string, List<string>> SavedHooksByExe { get; set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, List<string>> SavedNameHooksByExe { get; set; } = new Dictionary<string, List<string>>();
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
            ["screenshot"] = "Alt+Shift+S",
            ["latest_line"] = "Alt+Shift+Home",
            ["lookup_current"] = "Alt+Shift+L",
            ["copy_full_line"] = "Alt+Shift+X",
            ["reprocess_line"] = "Alt+Shift+R",
            ["edit_game_script"] = "Alt+Shift+E",
            ["open_games"] = "Alt+Shift+G",
            ["open_history"] = "Alt+Shift+H",
            ["toggle_topmost"] = "Alt+Shift+Y",
            ["font_up"] = "Alt+Shift+OemPlus",
            ["font_down"] = "Alt+Shift+OemMinus",
            ["toggle_typewriter"] = "Alt+Shift+M",
            ["clear_overlay"] = "Alt+Shift+Back",
            ["toggle_magpie"] = "Alt+Shift+A"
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
                _cfg.SavedNameHooksByExe ??= new Dictionary<string, List<string>>();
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
```

## LunaShell/TextScriptEngine.cs
```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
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
        public string speakerHint { get; set; } = "";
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
            public string PendingSpeaker = "";
            public DateTime LastErrorLog = DateTime.MinValue;
        }

        private static readonly object _lock = new object();
        private static readonly Dictionary<string, ScriptRuntime> _cache = new Dictionary<string, ScriptRuntime>(StringComparer.OrdinalIgnoreCase);
        private static FileSystemWatcher _watcher;
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string ScriptsDir => Path.Combine(AppContext.BaseDirectory, "scripts");
        public static string GamesScriptsDir => Path.Combine(ScriptsDir, "games");
        public static string DefaultScriptPath => Path.Combine(ScriptsDir, "default.js");

        public const string DefaultScriptContent = @"// LunaShell 每游戏裸文本编辑管道（保存即热重载，入库前执行）
// ctx = { raw, hookName, hookCode, exe, gameTitle, prevRaw, prevText, prevSpeaker, speakerHint, state }
// 返回：{ drop: false, speaker: '', text: '...' } 或 { drop: true } 丢弃本条
function process(ctx) {
  if (!ctx || typeof ctx.raw !== 'string') return { drop: true };
  let s = ctx.raw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
  if (!s) return { drop: true };

  // 0. 独立括号人名行（如【真帆】），暂存并等待下一句正文
  let solo = s.match(/^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]$/);
  if (solo && !/[。！？!?]/.test(solo[1])) {
    ctx.state.pendingSpeaker = solo[1].trim();
    return { drop: true };
  }

  // 1. 拆分【说话人】/ [说话人] / 〔说话人〕/ ＜说话人＞ 与台词
  let m = s.match(/^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]\s*([\s\S]+)$/);
  if (m) {
    ctx.state.pendingSpeaker = '';
    return { speaker: m[1].trim(), text: m[2].trim() };
  }

  // 2. 拆分 “说话人「台词」” / “说话人\n「台词」” / “说话人：「台词」”
  m = s.match(/^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$/);
  if (m) {
    ctx.state.pendingSpeaker = '';
    return { speaker: m[1].trim(), text: m[2].trim() };
  }

  // 3. 拆分 “说话人：台词”
  m = s.match(/^([^\s\n「『【\[〔＜<：:。！？…、,.!?]{1,18})[：:]\s*([^\n][\s\S]*)$/);
  if (m && !/^https?$/i.test(m[1]) && !/^\d+$/.test(m[1])) {
    ctx.state.pendingSpeaker = '';
    return { speaker: m[1].trim(), text: m[2].trim() };
  }

  // 4. 若来自专用人名线程或上一条独立人名行，自动附着说话人
  let sp = (ctx.speakerHint || ctx.state.pendingSpeaker || '').trim();
  ctx.state.pendingSpeaker = '';
  return { speaker: sp, text: s };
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
                    AppLog.Write($"[TextScript] 检测到脚本变更，已热重载: {e?.Name}");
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

        public static string CleanSpeakerName(string raw)
        {
            string s = (raw ?? "").Replace("\r", "").Replace("\n", " ").Trim();
            if (string.IsNullOrEmpty(s)) return "";
            var m = Regex.Match(s, @"^[【\[〔＜<]\s*(.+?)\s*[】\]〕＞>]$");
            if (m.Success) s = m.Groups[1].Value.Trim();
            return s.Trim('：', ':', '　', ' ');
        }

        private static bool TryExtractSpeakerFallback(string text, ScriptRuntime rt, out string speaker, out string cleanText, out bool drop)
        {
            speaker = "";
            cleanText = text;
            drop = false;
            string s = (text ?? "").Replace("\r\n", "\n").Replace("\r", "\n").Trim();
            if (string.IsNullOrEmpty(s)) { drop = true; return true; }

            var mSolo = Regex.Match(s, @"^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]$");
            if (mSolo.Success && !Regex.IsMatch(mSolo.Groups[1].Value, @"[。！？!?]"))
            {
                rt.PendingSpeaker = mSolo.Groups[1].Value.Trim();
                drop = true;
                return true;
            }

            var mBracket = Regex.Match(s, @"^[【\[〔＜<]\s*([^】\]〕＞>\n]{1,24}?)\s*[】\]〕＞>]\s*([\s\S]+)$");
            if (mBracket.Success)
            {
                speaker = mBracket.Groups[1].Value.Trim();
                cleanText = mBracket.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            var mQuote = Regex.Match(s, @"^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$");
            if (mQuote.Success)
            {
                speaker = mQuote.Groups[1].Value.Trim();
                cleanText = mQuote.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            var mColon = Regex.Match(s, @"^([^\s\n「『【\[〔＜<：:。！？…、,.!?]{1,18})[：:]\s*([^\n][\s\S]*)$");
            if (mColon.Success && !mColon.Groups[1].Value.StartsWith("http", StringComparison.OrdinalIgnoreCase) && !Regex.IsMatch(mColon.Groups[1].Value, @"^\d+$"))
            {
                speaker = mColon.Groups[1].Value.Trim();
                cleanText = mColon.Groups[2].Value.Trim();
                rt.PendingSpeaker = "";
                return true;
            }

            if (!string.IsNullOrEmpty(rt.PendingSpeaker))
            {
                speaker = rt.PendingSpeaker;
                cleanText = s;
                rt.PendingSpeaker = "";
                return true;
            }
            return false;
        }

        public static TextProcessResult Process(GameRecord game, string rawText, string hookName, string hookCode, string exeName, string speakerHint = "")
        {
            string scriptPath = GetGameScriptPath(game, false);
            speakerHint = CleanSpeakerName(speakerHint);
            lock (_lock)
            {
                if (!_cache.TryGetValue(scriptPath, out var rt))
                {
                    rt = BuildRuntime(scriptPath);
                    _cache[scriptPath] = rt;
                }
                if (rt.Engine == null)
                {
                    var fallback = new TextProcessResult { drop = false, speaker = speakerHint, text = (rawText ?? "").Trim() };
                    if (string.IsNullOrWhiteSpace(fallback.speaker) && SharedWebViewEnv.Config.AutoExtractSpeaker &&
                        TryExtractSpeakerFallback(fallback.text, rt, out var sp, out var ct, out var dr))
                    {
                        fallback.drop = dr;
                        fallback.speaker = sp;
                        fallback.text = ct;
                    }
                    return fallback;
                }

                try
                {
                    rt.Engine.Constraints.Reset();
                    rt.Engine.SetValue("__in", new TextScriptInput
                    {
                        raw = rawText ?? "",
                        hookName = hookName ?? "",
                        hookCode = hookCode ?? "",
                        exe = exeName ?? (game?.ExeName ?? ""),
                        gameTitle = game?.Title ?? "",
                        prevRaw = rt.PrevRaw,
                        prevText = rt.PrevText,
                        prevSpeaker = rt.PrevSpeaker,
                        speakerHint = speakerHint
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
    speakerHint: __in.speakerHint,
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

                    if (!res.drop && !string.IsNullOrWhiteSpace(res.text) && string.IsNullOrWhiteSpace(res.speaker))
                    {
                        if (SharedWebViewEnv.Config.AutoExtractSpeaker &&
                            TryExtractSpeakerFallback(res.text, rt, out var fbSp, out var fbText, out var fbDrop))
                        {
                            if (fbDrop)
                                res.drop = true;
                            else
                            {
                                res.speaker = fbSp;
                                res.text = fbText;
                            }
                        }
                        if (!res.drop && string.IsNullOrWhiteSpace(res.speaker) && !string.IsNullOrEmpty(speakerHint))
                            res.speaker = speakerHint;
                    }
                    else if (!res.drop && !string.IsNullOrWhiteSpace(res.speaker))
                    {
                        rt.PendingSpeaker = "";
                    }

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
                    return new TextProcessResult { drop = false, speaker = speakerHint, text = (rawText ?? "").Trim() };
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

        public static string EnsureGameScript(GameRecord game) => GetGameScriptPath(game, game != null && game.Id > 0);

        public static void InvalidateCache(string scriptPath)
        {
            if (string.IsNullOrWhiteSpace(scriptPath)) return;
            lock (_lock) _cache.Remove(Path.GetFullPath(scriptPath));
        }

        public static TextProcessResult TestScript(
            string scriptCode,
            string rawText,
            string hookName,
            string hookCode,
            GameRecord game,
            out string error)
        {
            error = "";
            try
            {
                var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
                engine.Execute("var __state = {};");
                engine.Execute(scriptCode ?? "");
                engine.SetValue("__in", new TextScriptInput
                {
                    raw = rawText ?? "",
                    hookName = hookName ?? "",
                    hookCode = hookCode ?? "",
                    exe = game?.ExeName ?? "",
                    gameTitle = game?.Title ?? "",
                    prevRaw = "",
                    prevText = "",
                    prevSpeaker = "",
                    speakerHint = ""
                });
                string json = engine.Evaluate(@"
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
    speakerHint: __in.speakerHint,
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
                return JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { text = rawText ?? "" };
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return new TextProcessResult { drop = false, speaker = "", text = (rawText ?? "").Trim() };
            }
        }

        public static (int updated, int dropped, string error) ReprocessGameLines(GameRecord game, string scriptCode)
        {
            if (game == null || game.Id <= 0) return (0, 0, "未选择有效游戏");
            try
            {
                var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
                engine.Execute("var __state = {};");
                engine.Execute(scriptCode ?? "");

                var rows = GameDb.QueryLinesForGameAsc(game.Id);
                string prevRaw = "", prevText = "", prevSpeaker = "";
                int updated = 0, dropped = 0;

                foreach (var row in rows)
                {
                    string rawInput = !string.IsNullOrEmpty(row.RawText) ? row.RawText : row.Text;
                    engine.Constraints.Reset();
                    engine.SetValue("__in", new TextScriptInput
                    {
                        raw = rawInput ?? "",
                        hookName = row.HookName ?? "",
                        hookCode = row.HookCode ?? "",
                        exe = game.ExeName ?? "",
                        gameTitle = game.Title ?? "",
                        prevRaw = prevRaw,
                        prevText = prevText,
                        prevSpeaker = prevSpeaker
                    });
                    string json = engine.Evaluate(@"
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
                    var res = JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { text = rawInput ?? "" };
                    prevRaw = rawInput ?? "";
                    string sp = (res.speaker ?? "").Trim();
                    string tx = (res.text ?? "").Trim();
                    if (res.drop || string.IsNullOrWhiteSpace(tx))
                    {
                        GameDb.DeleteLine(row.Id);
                        dropped++;
                    }
                    else
                    {
                        GameDb.UpdateLine(row.Id, sp, tx);
                        prevText = tx;
                        prevSpeaker = sp;
                        updated++;
                    }
                }
                return (updated, dropped, "");
            }
            catch (Exception ex)
            {
                return (0, 0, ex.Message);
            }
        }
    }
}
```

## LunaShell/TrayIconHelper.cs
```csharp
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace LunaShell
{
    public class TrayIconHelper : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private readonly Forms.NotifyIcon _notify;
        private readonly IntPtr _hIcon;
        private bool _disposed;

        public TrayIconHelper(
            Action onOpenWorkbench,
            Action onToggleOverlay,
            Action onOpenPalette,
            Action onOpenDict,
            Action onOpenSettings,
            Action onResetPos,
            Action onScreenshot,
            Action onExit)
        {
            _hIcon = CreateAppIconHandle();
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("打开 LunaShell 工作台", null, (_, __) => onOpenWorkbench?.Invoke());
            menu.Items.Add("显示 / 隐藏悬浮窗 (Alt+Shift+D)", null, (_, __) => onToggleOverlay?.Invoke());
            menu.Items.Add("Search Everywhere (Alt+Shift+K)", null, (_, __) => onOpenPalette?.Invoke());
            menu.Items.Add("打开查词浏览器 (Alt+Shift+B)", null, (_, __) => onOpenDict?.Invoke());
            menu.Items.Add("截图 (Alt+Shift+S)", null, (_, __) => onScreenshot?.Invoke());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("设置...", null, (_, __) => onOpenSettings?.Invoke());
            menu.Items.Add("重置悬浮窗位置", null, (_, __) => onResetPos?.Invoke());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出 LunaShell", null, (_, __) => onExit?.Invoke());

            _notify = new Forms.NotifyIcon
            {
                Icon = Icon.FromHandle(_hIcon),
                Text = "LunaShell Workbench",
                ContextMenuStrip = menu,
                Visible = true
            };
            _notify.MouseClick += (_, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                    onOpenWorkbench?.Invoke();
            };
        }

        private static IntPtr CreateAppIconHandle()
        {
            using var bmp = new Bitmap(32, 32);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var path = new GraphicsPath();
            path.AddArc(1, 1, 12, 12, 180, 90);
            path.AddArc(19, 1, 12, 12, 270, 90);
            path.AddArc(19, 19, 12, 12, 0, 90);
            path.AddArc(1, 19, 12, 12, 90, 90);
            path.CloseFigure();
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), Color.FromArgb(53, 116, 240), Color.FromArgb(122, 86, 245), 45f))
                g.FillPath(bg, path);
            using (var font = new Font("Segoe UI", 17, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fg = new SolidBrush(Color.White))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString("L", font, fg, new RectangleF(0, 0, 32, 32), sf);
            return bmp.GetHicon();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                _notify.Visible = false;
                _notify.Dispose();
                if (_hIcon != IntPtr.Zero) DestroyIcon(_hIcon);
            }
            catch { }
        }
    }
}
```

## LunaShell/VndbClient.cs
```csharp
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
        public string Meta => string.Join(" · ", new[] { Id, Developer, Released }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }

    public static class VndbClient
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        static VndbClient()
        {
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("LunaShell/2.0");
        }

        public static string NormalizeVndbId(string input)
        {
            input = (input ?? "").Trim();
            if (string.IsNullOrEmpty(input)) return "";
            var m = Regex.Match(input, @"(?:https?://)?(?:www\.)?vndb\.org/(v\d+)", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.ToLowerInvariant();
            if (Regex.IsMatch(input, @"^v\d+$", RegexOptions.IgnoreCase))
                return input.ToLowerInvariant();
            return "";
        }

        public static string BuildVndbUrl(string inputOrId, string fallbackTitle = "")
        {
            string id = NormalizeVndbId(inputOrId);
            if (!string.IsNullOrEmpty(id))
                return $"https://vndb.org/{id}";
            string raw = (inputOrId ?? "").Trim();
            if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return raw;
            if (!string.IsNullOrWhiteSpace(fallbackTitle))
                return $"https://vndb.org/v?sq={Uri.EscapeDataString(fallbackTitle.Trim())}";
            return "https://vndb.org/";
        }

        public static async Task<VndbEntry> FetchDirectAsync(string inputOrUrl)
        {
            string id = NormalizeVndbId(inputOrUrl);
            if (string.IsNullOrEmpty(id)) return null;
            var list = await SearchAsync(id);
            return list.FirstOrDefault();
        }

        public static async Task<List<VndbEntry>> SearchAsync(string query)
        {
            query = (query ?? "").Trim();
            if (string.IsNullOrEmpty(query)) return new List<VndbEntry>();

            string vndbId = NormalizeVndbId(query);
            object filters = !string.IsNullOrEmpty(vndbId)
                ? new object[] { "id", "=", vndbId }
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
```

## LunaShell/VndbSearchWindow.xaml
```xml
<Window x:Class="LunaShell.VndbSearchWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="VNDB 刮削搜索"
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
                <Button DockPanel.Dock="Right" Content="✕" Style="{StaticResource JbWinCloseBtn}" Height="34" WindowChrome.IsHitTestVisibleInChrome="True" Click="Cancel_Click" />
                <TextBlock Text="VNDB 游戏元数据刮削 (api.vndb.org)" VerticalAlignment="Center" Margin="12,0,0,0" FontWeight="SemiBold" FontSize="12.5" />
            </DockPanel>

            <DockPanel Grid.Row="1" Margin="12,10,12,8">
                <Button x:Name="SearchBtn" DockPanel.Dock="Right" Content="搜索" Style="{StaticResource JbPrimaryBtn}" Margin="8,0,0,0" Padding="14,5" Click="Search_Click" />
                <TextBox x:Name="QueryBox" Style="{StaticResource JbTextBox}" KeyDown="QueryBox_KeyDown" ToolTip="输入游戏名、VNDB ID（如 v17）或完整 VNDB 链接（如 https://vndb.org/v17）" />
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
                            <Image x:Name="PreviewCover" MaxHeight="190" Stretch="Uniform" Margin="0,0,0,8" Visibility="Collapsed" />
                            <TextBlock x:Name="PreviewTitle" Text="请选择一个条目" FontWeight="SemiBold" FontSize="13" TextWrapping="Wrap" Margin="0,0,0,6" />
                            <TextBlock x:Name="PreviewMeta" Text="" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" TextWrapping="Wrap" Margin="0,0,0,8" />
                            <TextBlock x:Name="PreviewDesc" Text="" Foreground="{StaticResource JbText}" FontSize="12" TextWrapping="Wrap" />
                        </StackPanel>
                    </ScrollViewer>
                </Border>
            </Grid>

            <DockPanel Grid.Row="3" Margin="12,0,12,12">
                <TextBlock x:Name="StatusText" Text="支持搜索游戏名、VNDB ID（v12345）或直接粘贴 VNDB 链接" Foreground="{StaticResource JbTextMuted}" VerticalAlignment="Center" FontSize="11.5" />
                <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                    <Button Content="取消" Style="{StaticResource JbBtn}" Margin="0,0,8,0" Click="Cancel_Click" />
                    <Button Content="应用并下载封面" Style="{StaticResource JbPrimaryBtn}" Click="Apply_Click" />
                </StackPanel>
            </DockPanel>
        </Grid>
    </Border>
</Window>
```

## LunaShell/VndbSearchWindow.xaml.cs
```csharp
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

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
            StatusText.Text = "正在查询 VNDB...";
            try
            {
                var res = await VndbClient.SearchAsync(q);
                ResultsList.ItemsSource = res;
                StatusText.Text = res.Count > 0 ? $"找到 {res.Count} 条结果" : "未找到匹配条目";
                if (res.Count > 0) ResultsList.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                StatusText.Text = $"查询失败: {ex.Message}";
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
                if (!string.IsNullOrWhiteSpace(entry.ImageUrl))
                {
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.UriSource = new Uri(entry.ImageUrl, UriKind.Absolute);
                        bmp.DecodePixelWidth = 240;
                        bmp.EndInit();
                        bmp.DownloadFailed += (_, __) => PreviewCover.Visibility = Visibility.Collapsed;
                        PreviewCover.Source = bmp;
                        PreviewCover.Visibility = Visibility.Visible;
                    }
                    catch { PreviewCover.Visibility = Visibility.Collapsed; }
                }
                else PreviewCover.Visibility = Visibility.Collapsed;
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
```

## LunaShell/Win32.cs
```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
        public const string MagpieWindowClass = "Window_Magpie_967EB565-6F73-4E94-AE53-00CC42592A22";
        public static readonly uint WM_MAGPIE_SCALINGCHANGED = RegisterWindowMessageW("MagpieScalingChanged");

        private const int GWL_EXSTYLE = -20;
        private const long WS_EX_TRANSPARENT = 0x00000020L;
        private const long WS_EX_LAYERED = 0x00080000L;

        private const long WS_EX_NOACTIVATE = 0x08000000L;
        private const uint MSGFLT_ADD = 1;
        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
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

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint RegisterWindowMessageW(string lpString);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindWindowW(string lpClassName, string lpWindowName);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool ChangeWindowMessageFilterEx(IntPtr hWnd, uint message, uint action, IntPtr pChangeFilterStruct);

        public static void AllowMagpieMessages(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || WM_MAGPIE_SCALINGCHANGED == 0) return;
            try { ChangeWindowMessageFilterEx(hwnd, WM_MAGPIE_SCALINGCHANGED, MSGFLT_ADD, IntPtr.Zero); } catch { }
        }

        public static IntPtr FindMagpieWindow() => FindWindowW(MagpieWindowClass, null);

        public static bool IsMagpieScaling() => FindMagpieWindow() != IntPtr.Zero;

        public static void EnsureTopmostNoActivate(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
        }

        public static void SetNoActivate(IntPtr hwnd, bool enable)
        {
            if (hwnd == IntPtr.Zero || !IsWindow(hwnd)) return;
            long style = GetWindowLongPtr(hwnd, GWL_EXSTYLE).ToInt64();
            if (enable)
                style |= WS_EX_NOACTIVATE;
            else
                style &= ~WS_EX_NOACTIVATE;
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, new IntPtr(style));
        }

        public static string DetectMagpiePath()
        {
            var cfg = SharedWebViewEnv.Config.MagpiePath;
            if (!string.IsNullOrWhiteSpace(cfg) && File.Exists(cfg))
                return cfg;

            try
            {
                foreach (var p in Process.GetProcessesByName("Magpie"))
                {
                    string exe = NativeInjector.GetProcessExePath((uint)p.Id);
                    if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
                        return exe;
                }
            }
            catch { }

            string[] candidates =
            {
                Path.Combine(AppContext.BaseDirectory, "Magpie", "Magpie.exe"),
                Path.Combine(AppContext.BaseDirectory, "Magpie.exe"),
                @"C:\tool\Magpie\Magpie.exe",
                @"C:\Tools\Magpie\Magpie.exe",
                @"C:\Program Files\Magpie\Magpie.exe",
                @"C:\Program Files (x86)\Magpie\Magpie.exe"
            };
            return candidates.FirstOrDefault(File.Exists) ?? "";
        }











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



        public static void SendShortcutSync(string shortcut)
        {
            if (!GlobalHotkeyHelper.TryParseShortcut(shortcut, out uint mods, out uint vk))
                return;
            var pressed = new List<byte>();
            if ((mods & 2) != 0) pressed.Add(VK_CONTROL);
            if ((mods & 1) != 0) pressed.Add(VK_MENU);
            if ((mods & 4) != 0) pressed.Add(VK_SHIFT);
            if ((mods & 8) != 0) pressed.Add(VK_LWIN);

            foreach (byte b in pressed) keybd_event(b, 0, 0, UIntPtr.Zero);
            keybd_event((byte)vk, 0, 0, UIntPtr.Zero);
            Thread.Sleep(60);
            keybd_event((byte)vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
            for (int i = pressed.Count - 1; i >= 0; i--)
                keybd_event(pressed[i], 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        public static async Task<bool> TriggerMagpieAsync(long gameHwnd, Action<string> log = null)
        {
            string hotkey = SharedWebViewEnv.Config.MagpieHotkey;
            if (string.IsNullOrWhiteSpace(hotkey)) hotkey = "Win+Shift+A";

            bool magpieRunning = Process.GetProcessesByName("Magpie").Length > 0;
            if (!magpieRunning)
            {
                string path = DetectMagpiePath();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    log?.Invoke("[Magpie] 未检测到运行中的 Magpie，且未配置 Magpie.exe 路径");
                    return false;
                }
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = path,
                        WorkingDirectory = Path.GetDirectoryName(path) ?? AppContext.BaseDirectory,
                        WindowStyle = ProcessWindowStyle.Minimized,
                        UseShellExecute = true
                    });
                    log?.Invoke($"[Magpie] 已启动 {path}");
                    await Task.Delay(900);
                }
                catch (Exception ex)
                {
                    log?.Invoke($"[Magpie] 启动失败: {ex.Message}");
                    return false;
                }
            }

            if (gameHwnd != 0 && IsWindow(new IntPtr(gameHwnd)))
            {
                Restore(gameHwnd);
                await Task.Delay(140);
            }

            await Task.Run(() => SendShortcutSync(hotkey));
            log?.Invoke($"[Magpie] 已发送缩放热键: {hotkey}");
            return true;
        }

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
```

## LunaShell/WorkbenchWindow.xaml
```xml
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
                    <Button Content="⌘ Search Everywhere  Ctrl+K" Style="{StaticResource JbBtn}" Padding="10,3" Margin="0,5,6,5"
                            FontSize="11.5" Background="#232529" Foreground="{StaticResource JbTextMuted}" Click="Palette_Click" />
                    <Button Content="⛶" Style="{StaticResource JbIconBtn}" Margin="0,4,2,4" Click="MagpieScale_Click" ToolTip="使用 Magpie 缩放当前游戏" />
                    <Button Content="📷" Style="{StaticResource JbIconBtn}" Margin="0,4,2,4" Click="Shot_Click" ToolTip="截图" />
                    <Button Content="◫" Style="{StaticResource JbIconBtn}" Margin="0,4,4,4" Click="ToggleOverlay_Click" ToolTip="显示/隐藏悬浮窗" />
                    <Button Content="—" Style="{StaticResource JbWinCtrlBtn}" Click="Min_Click" />
                    <Button Content="□" Style="{StaticResource JbWinCtrlBtn}" Click="Max_Click" />
                    <Button Content="✕" Style="{StaticResource JbWinCloseBtn}" Click="HideToTray_Click" ToolTip="隐藏到系统托盘" />
                </StackPanel>
                <StackPanel Orientation="Horizontal" VerticalAlignment="Center" Margin="10,0,0,0">
                    <Border Background="{StaticResource JbAccent}" CornerRadius="5" Width="21" Height="21" Margin="0,0,8,0">
                        <TextBlock Text="L" Foreground="#FFF" FontWeight="Bold" FontSize="12.5" HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                    <TextBlock Text="LunaShell" FontWeight="SemiBold" FontSize="13" VerticalAlignment="Center" Margin="0,0,12,0" />
                    <Border Background="#232529" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="10" Padding="9,2">
                        <StackPanel Orientation="Horizontal">
                            <Ellipse x:Name="GameStatusDot" Width="7" Height="7" Fill="#6F737A" VerticalAlignment="Center" Margin="0,0,6,0" />
                            <TextBlock x:Name="GameStatusText" Text="未附加游戏" FontSize="11.5" Foreground="{StaticResource JbTextMuted}" VerticalAlignment="Center" />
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
                        <Button x:Name="NavSettings" Content="⚙" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="settings" ToolTip="设置中心" />
                        <Button Content="⏻" Style="{StaticResource JbStripBtn}" Foreground="#E07A83" Click="Exit_Click" ToolTip="彻底退出 LunaShell" />
                    </StackPanel>
                    <StackPanel HorizontalAlignment="Center" Margin="0,6,0,0">
                        <Button x:Name="NavGames" Content="🎮" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="games" ToolTip="游戏管理器 (Ctrl+1)" />
                        <Button x:Name="NavHook" Content="🔌" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="hook" ToolTip="Hook 工作台 (Ctrl+2)" />
                        <Button x:Name="NavHistory" Content="📜" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="history" ToolTip="台词数据库 (Ctrl+3)" />
                        <Button x:Name="NavScripts" Content="🧩" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="scripts" ToolTip="文本脚本与沙盒 (Ctrl+4)" />
                        <Button Content="📖" Style="{StaticResource JbStripBtn}" Click="OpenDict_Click" ToolTip="打开零AI分屏查词浏览器" />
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
                        <TextBlock DockPanel.Dock="Top" Text="游戏库（转区启动 / VNDB / 专属文本脚本）" FontSize="12" FontWeight="SemiBold" Foreground="{StaticResource JbTextMuted}" Margin="2,0,0,6" />
                        <WrapPanel DockPanel.Dock="Top" Margin="0,0,0,6">
                            <Button Content="+ 添加 EXE" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,6,4" Click="GameAddExe_Click" />
                            <Button Content="从进程导入" Style="{StaticResource JbBtn}" Margin="0,0,6,4" Click="GameImportProc_Click" />
                            <Button Content="删除" Style="{StaticResource JbDangerBtn}" Margin="0,0,0,4" Click="GameDelete_Click" />
                        </WrapPanel>
                        <TextBox x:Name="GamesSearchBox" DockPanel.Dock="Top" Style="{StaticResource JbTextBox}" Margin="0,0,0,6"
                                 TextChanged="GamesSearchBox_TextChanged" ToolTip="搜索游戏库（支持拖拽 .exe / .lnk 到下方列表入库）" />
                        <Border Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                            <ListBox x:Name="GamesList" Background="Transparent" BorderThickness="0" Padding="3"
                                     AllowDrop="True" DragOver="GamesList_DragOver" Drop="GamesList_Drop"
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
                                        <TextBlock x:Name="DetailHeaderTitle" Text="请选择或添加一个游戏" FontSize="18" FontWeight="Bold" TextWrapping="Wrap" />
                                        <TextBlock x:Name="DetailHeaderMeta" Text="" Foreground="{StaticResource JbTextMuted}" FontSize="12" Margin="0,4,0,4" TextWrapping="Wrap" />
                                        <Button x:Name="DetailVndbLinkBtn" Background="Transparent" BorderThickness="0" Padding="0" Margin="0,0,0,8"
                                                HorizontalAlignment="Left" Cursor="Hand" Visibility="Collapsed" Click="GameOpenVndb_Click"
                                                ToolTip="点击直接在浏览器中打开 VNDB 页面">
                                            <TextBlock x:Name="DetailVndbLinkText" Foreground="{StaticResource JbAccentHover}" TextDecorations="Underline" FontSize="11.5" />
                                        </Button>
                                        <WrapPanel Margin="0,0,0,8">
                                            <Button Content="▶ 启动并 Hook" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,8,6" Click="GameLaunch_Click" />
                                            <Button Content="VNDB 刮削" Style="{StaticResource JbBtn}" Margin="0,0,8,6" Click="GameVndb_Click" />
                                            <Button Content="选封面..." Style="{StaticResource JbBtn}" Margin="0,0,8,6" Click="GamePickCover_Click" />
                                            <Button Content="VNDB 主页" Style="{StaticResource JbBtn}" Margin="0,0,8,6" Click="GameOpenVndb_Click" />
                                            <Button Content="编辑裸文本脚本" Style="{StaticResource JbBtn}" Margin="0,0,8,6" Click="GameEditScript_Click" />
                                            <Button Content="查看台词库" Style="{StaticResource JbBtn}" Margin="0,0,8,6" Click="GameViewLines_Click" />
                                            <Button Content="打开游戏目录" Style="{StaticResource JbBtn}" Margin="0,0,0,6" Click="GameOpenFolder_Click" />
                                        </WrapPanel>
                                        <TextBlock x:Name="DetailDescText" Text="" Foreground="#B4B8C0" FontSize="11.5" TextWrapping="Wrap" MaxHeight="68" TextTrimming="CharacterEllipsis" />
                                    </StackPanel>
                                </DockPanel>

                                <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,12" />

                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="游戏标题" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailTitleBox" Style="{StaticResource JbTextBox}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="原名 / 别名" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailAltTitleBox" Style="{StaticResource JbTextBox}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="EXE 路径" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <Button DockPanel.Dock="Right" Content="浏览..." Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="GameBrowseExe_Click" />
                                    <TextBox x:Name="DetailExeBox" Style="{StaticResource JbTextBox}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="VNDB 链接 / ID" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <Button DockPanel.Dock="Right" Content="内置" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="GameOpenVndbInternal_Click" ToolTip="在内置浏览器中打开 VNDB 页面" />
                                    <Button DockPanel.Dock="Right" Content="打开" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="GameOpenVndb_Click" ToolTip="在系统浏览器中直接打开 VNDB 链接" />
                                    <Button DockPanel.Dock="Right" Content="按链接刮削" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="GameFetchVndbDirect_Click" ToolTip="根据输入或粘贴的 VNDB 链接直接拉取元数据与封面" />
                                    <TextBox x:Name="DetailVndbBox" Style="{StaticResource JbTextBox}" KeyDown="DetailVndbBox_KeyDown" ToolTip="输入 VNDB ID（如 v17）或完整链接（https://vndb.org/v17），按回车可直接刮削" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="开发商 / 发售日" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <Grid>
                                        <Grid.ColumnDefinitions>
                                            <ColumnDefinition Width="*" />
                                            <ColumnDefinition Width="6" />
                                            <ColumnDefinition Width="120" />
                                        </Grid.ColumnDefinitions>
                                        <TextBox x:Name="DetailDevBox" Grid.Column="0" Style="{StaticResource JbTextBox}" ToolTip="开发商" />
                                        <TextBox x:Name="DetailRelBox" Grid.Column="2" Style="{StaticResource JbTextBox}" ToolTip="发售日" />
                                    </Grid>
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="启动参数" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailArgsBox" Style="{StaticResource JbTextBox}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="转区选项" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <CheckBox x:Name="DetailUseLeBox" Style="{StaticResource JbCheckBox}" Content="使用 Locale Emulator 转区启动" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="LE Profile" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <ComboBox x:Name="DetailLePresetBox" DockPanel.Dock="Right" Style="{StaticResource JbComboBox}" Width="165" Margin="6,0,0,0" DisplayMemberPath="Name" SelectionChanged="DetailLePresetBox_SelectionChanged" ToolTip="从 LEConfig.xml 快速选择配置" />
                                    <TextBox x:Name="DetailLeProfileBox" Style="{StaticResource JbTextBox}" ToolTip="可选：LE 配置 GUID，留空则使用设置中心默认值或 -run" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,8">
                                    <TextBlock Text="自定义启动命令" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailCustomCmdBox" Style="{StaticResource JbTextBox}" ToolTip="留空按默认规则；支持占位符 {exe} {dir} {args} {le} {profile}" />
                                </DockPanel>
                                <DockPanel Margin="0,0,0,12">
                                    <TextBlock Text="脚本路径" Width="110" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                                    <TextBox x:Name="DetailScriptBox" Style="{StaticResource JbTextBox}" IsReadOnly="True" Opacity="0.8" />
                                </DockPanel>
                                <Button Content="保存游戏配置" Style="{StaticResource JbPrimaryBtn}" HorizontalAlignment="Left" Padding="14,6" Click="GameSave_Click" />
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
                        <TextBlock DockPanel.Dock="Top" Text="运行中的游戏进程" FontSize="12" FontWeight="SemiBold" Foreground="{StaticResource JbTextMuted}" Margin="2,0,0,6" />
                        <StackPanel DockPanel.Dock="Top" Orientation="Horizontal" Margin="0,0,0,6">
                            <Button Content="刷新" Style="{StaticResource JbBtn}" Margin="0,0,6,0" Click="RefreshProc_Click" />
                            <Button Content="附加选中进程" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,6,0" Click="AttachProc_Click" />
                            <Button Content="断开" Style="{StaticResource JbDangerBtn}" Click="DetachAll_Click" />
                        </StackPanel>
                        <TextBox x:Name="ProcFilterBox" DockPanel.Dock="Top" Style="{StaticResource JbTextBox}" Margin="0,0,0,6"
                                 TextChanged="ProcFilterBox_TextChanged" ToolTip="按进程名/标题过滤" />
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
                            <RowDefinition Height="Auto" />
                            <RowDefinition Height="155" MinHeight="80" />
                        </Grid.RowDefinitions>

                        <DockPanel Grid.Row="0" Margin="2,0,0,6">
                            <Button DockPanel.Dock="Right" Content="编辑当前游戏裸文本脚本" Style="{StaticResource JbBtn}" Padding="8,2" FontSize="11.5" Click="HookEditScript_Click" />
                            <TextBlock Text="Hook 线程（勾选要经脚本处理并入库的文本线程）" FontSize="12" FontWeight="SemiBold" Foreground="{StaticResource JbTextMuted}" VerticalAlignment="Center" />
                        </DockPanel>

                        <Border Grid.Row="1" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                            <ListView x:Name="ThreadList" Background="Transparent" BorderThickness="0" ItemContainerStyle="{StaticResource JbListViewItem}">
                                <ListView.View>
                                    <GridView>
                                        <GridViewColumn Header="显示" Width="46">
                                            <GridViewColumn.CellTemplate>
                                                <DataTemplate>
                                                    <CheckBox Style="{StaticResource JbCheckBox}" IsChecked="{Binding Selected, Mode=TwoWay}" HorizontalAlignment="Center" />
                                                </DataTemplate>
                                            </GridViewColumn.CellTemplate>
                                        </GridViewColumn>
                                        <GridViewColumn Header="人名" Width="46">
                                            <GridViewColumn.CellTemplate>
                                                <DataTemplate>
                                                    <CheckBox Style="{StaticResource JbCheckBox}" IsChecked="{Binding IsNameThread, Mode=TwoWay}" HorizontalAlignment="Center" ToolTip="勾选后该线程专门提供说话人名，不单独输出句子" />
                                                </DataTemplate>
                                            </GridViewColumn.CellTemplate>
                                        </GridViewColumn>
                                        <GridViewColumn Header="HOOK" Width="100" DisplayMemberBinding="{Binding HookName}" />
                                        <GridViewColumn Header="代码" Width="105" DisplayMemberBinding="{Binding HookCode}" />
                                        <GridViewColumn Header="最新裸文本" Width="340" DisplayMemberBinding="{Binding LatestText}" />
                                    </GridView>
                                </ListView.View>
                            </ListView>
                        </Border>

                        <DockPanel Grid.Row="2" Margin="0,8,0,8">
                            <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                                <TextBlock Text="代码页:" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" Margin="10,0,6,0" FontSize="12" />
                                <ComboBox x:Name="CodepageBox" Style="{StaticResource JbComboBox}" Width="125" SelectedIndex="0" SelectionChanged="CodepageBox_SelectionChanged">
                                    <ComboBoxItem Content="932 Shift-JIS" Tag="932" />
                                    <ComboBoxItem Content="65001 UTF-8" Tag="65001" />
                                    <ComboBoxItem Content="936 GBK" Tag="936" />
                                    <ComboBoxItem Content="950 Big5" Tag="950" />
                                    <ComboBoxItem Content="1252 Latin1" Tag="1252" />
                                </ComboBox>
                            </StackPanel>
                            <Button DockPanel.Dock="Right" Content="插入" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="InsertHook_Click" />
                            <TextBox x:Name="HookCodeBox" Style="{StaticResource JbTextBox}" ToolTip="输入自定义 HookCode" />
                        </DockPanel>

                        <Border Grid.Row="3" Margin="0,0,0,8" Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6" Padding="8,5">
                            <DockPanel>
                                <Button DockPanel.Dock="Right" Content="在脚本台调试" Style="{StaticResource JbBtn}" Padding="8,3" Margin="8,0,0,0" VerticalAlignment="Center" Click="HookTestScript_Click" />
                                <StackPanel>
                                    <StackPanel Orientation="Horizontal">
                                        <TextBlock Text="最新裸文本: " Foreground="{StaticResource JbTextMuted}" FontSize="11" />
                                        <TextBlock x:Name="TbLiveRaw" Text="-" Foreground="#A5ABB6" FontSize="11" TextTrimming="CharacterEllipsis" MaxWidth="520" />
                                    </StackPanel>
                                    <StackPanel Orientation="Horizontal" Margin="0,2,0,0">
                                        <TextBlock Text="入库最终句: " Foreground="{StaticResource JbAccent}" FontSize="11.5" FontWeight="SemiBold" />
                                        <TextBlock x:Name="TbLiveFinal" Text="-" Foreground="{StaticResource JbText}" FontSize="11.5" TextTrimming="CharacterEllipsis" MaxWidth="520" />
                                    </StackPanel>
                                </StackPanel>
                            </DockPanel>
                        </Border>

                        <Border Grid.Row="4" Background="#141518" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                            <DockPanel>
                                <Border DockPanel.Dock="Top" Background="{StaticResource JbBgPanel}" Padding="8,3" CornerRadius="6,6,0,0" BorderBrush="{StaticResource JbBorder}" BorderThickness="0,0,0,1">
                                    <TextBlock Text="运行日志" FontSize="11.5" Foreground="{StaticResource JbTextMuted}" />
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
                        <RowDefinition Height="Auto" />
                    </Grid.RowDefinitions>
                    <DockPanel Grid.Row="0" Margin="0,0,0,8">
                        <ComboBox x:Name="HistGameFilterBox" DockPanel.Dock="Left" Style="{StaticResource JbComboBox}" Width="210" Margin="0,0,8,0"
                                  DisplayMemberPath="Title" SelectionChanged="HistGameFilterBox_SelectionChanged" />
                        <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                            <Button Content="复制选中" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="HistCopy_Click" />
                            <Button Content="查词" Style="{StaticResource JbPrimaryBtn}" Margin="6,0,0,0" Click="HistLookup_Click" />
                            <Button Content="推到悬浮窗" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="HistPush_Click" />
                            <Button Content="导出TXT" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="HistExport_Click" />
                            <Button Content="清空" Style="{StaticResource JbDangerBtn}" Margin="6,0,0,0" Click="HistClear_Click" />
                        </StackPanel>
                        <TextBox x:Name="HistFilterBox" Style="{StaticResource JbTextBox}" TextChanged="HistFilterBox_TextChanged" ToolTip="搜索 SQLite 台词数据库..." />
                    </DockPanel>
                    <Border Grid.Row="1" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                        <ListView x:Name="HistoryList" Background="Transparent" BorderThickness="0"
                                  SelectionChanged="HistoryList_SelectionChanged"
                                  ItemContainerStyle="{StaticResource JbListViewItem}" MouseDoubleClick="HistList_DoubleClick">
                            <ListView.View>
                                <GridView>
                                    <GridViewColumn Header="时间" Width="72" DisplayMemberBinding="{Binding TimeText}" />
                                    <GridViewColumn Header="游戏" Width="130" DisplayMemberBinding="{Binding GameTitle}" />
                                    <GridViewColumn Header="说话人" Width="105" DisplayMemberBinding="{Binding Speaker}" />
                                    <GridViewColumn Header="最终台词（双击直接推回悬浮窗）" Width="640" DisplayMemberBinding="{Binding Preview}" />
                                </GridView>
                            </ListView.View>
                        </ListView>
                    </Border>
                    <Border Grid.Row="2" Margin="0,8,0,0" Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6" Padding="10,8">
                        <StackPanel>
                            <DockPanel Margin="0,0,0,6">
                                <TextBlock Text="原始裸文本:" Width="74" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" VerticalAlignment="Center" />
                                <Button DockPanel.Dock="Right" Content="送入脚本沙盒" Style="{StaticResource JbBtn}" Padding="8,2" Margin="6,0,0,0" Click="HistSendToScript_Click" />
                                <TextBox x:Name="HistDetailRaw" IsReadOnly="True" Style="{StaticResource JbTextBox}" FontSize="11.5" Opacity="0.85" />
                            </DockPanel>
                            <DockPanel>
                                <TextBlock Text="最终入库:" Width="74" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" VerticalAlignment="Center" />
                                <Button DockPanel.Dock="Right" Content="保存修正到数据库" Style="{StaticResource JbPrimaryBtn}" Padding="10,3" Margin="6,0,0,0" Click="HistSaveEdit_Click" />
                                <TextBox x:Name="HistEditSpeakerBox" Width="120" Style="{StaticResource JbTextBox}" Margin="0,0,6,0" ToolTip="说话人" />
                                <TextBox x:Name="HistEditTextBox" Style="{StaticResource JbTextBox}" ToolTip="最终台词文本" />
                            </DockPanel>
                        </StackPanel>
                    </Border>
                </Grid>

                <!-- Page 3: Per-Game Text Script Editor & Sandbox -->
                <Grid x:Name="PageScripts" Grid.Column="1" Margin="12" Visibility="Collapsed">
                    <Grid.RowDefinitions>
                        <RowDefinition Height="Auto" />
                        <RowDefinition Height="*" />
                    </Grid.RowDefinitions>
                    <DockPanel Grid.Row="0" Margin="0,0,0,8">
                        <ComboBox x:Name="ScriptGameBox" DockPanel.Dock="Left" Style="{StaticResource JbComboBox}" Width="220" Margin="0,0,8,0"
                                  DisplayMemberPath="Title" SelectionChanged="ScriptGameBox_SelectionChanged" />
                        <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                            <Button Content="保存并热重载 (Ctrl+S)" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,6,0" Click="ScriptSave_Click" />
                            <Button Content="外部编辑器" Style="{StaticResource JbBtn}" Margin="0,0,6,0" Click="ScriptOpenExternal_Click" />
                            <Button Content="重洗该游戏数据库" Style="{StaticResource JbBtn}" Margin="0,0,6,0" Click="ScriptRewashDb_Click" ToolTip="按当前脚本重新清洗该游戏在 SQLite 中已保存的全部裸文本并更新最终台词" />
                            <Button Content="重置模板" Style="{StaticResource JbDangerBtn}" Click="ScriptReset_Click" />
                        </StackPanel>
                        <TextBlock x:Name="ScriptPathLabel" Text="" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" VerticalAlignment="Center" TextTrimming="CharacterEllipsis" />
                    </DockPanel>
                    <Grid Grid.Row="1">
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width="1.35*" MinWidth="360" />
                            <ColumnDefinition Width="10" />
                            <ColumnDefinition Width="*" MinWidth="280" />
                        </Grid.ColumnDefinitions>
                        <Border Grid.Column="0" Background="#141518" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                            <TextBox x:Name="ScriptCodeBox" Background="Transparent" Foreground="#DFE1E5" CaretBrush="#FFF"
                                     BorderThickness="0" FontFamily="Consolas" FontSize="12.5" Padding="10,8"
                                     AcceptsReturn="True" AcceptsTab="True" TextWrapping="NoWrap"
                                     VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Auto" />
                        </Border>
                        <GridSplitter Grid.Column="1" Width="10" HorizontalAlignment="Stretch" Background="Transparent" />
                        <Border Grid.Column="2" Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6" Padding="12">
                            <DockPanel>
                                <DockPanel DockPanel.Dock="Top" Margin="0,0,0,8">
                                    <Button DockPanel.Dock="Right" Content="▶ 测试运行" Style="{StaticResource JbPrimaryBtn}" Padding="10,4" Click="ScriptTestRun_Click" />
                                    <Button DockPanel.Dock="Right" Content="载入最近裸文本" Style="{StaticResource JbBtn}" Padding="8,4" Margin="0,0,6,0" Click="ScriptLoadLastRaw_Click" />
                                    <TextBlock Text="裸文本沙盒测试" FontWeight="SemiBold" FontSize="13" VerticalAlignment="Center" />
                                </DockPanel>
                                <Grid DockPanel.Dock="Top" Margin="0,0,0,8">
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width="*" />
                                        <ColumnDefinition Width="6" />
                                        <ColumnDefinition Width="*" />
                                    </Grid.ColumnDefinitions>
                                    <TextBox x:Name="TestHookNameBox" Grid.Column="0" Style="{StaticResource JbTextBox}" ToolTip="模拟 hookName" />
                                    <TextBox x:Name="TestHookCodeBox" Grid.Column="2" Style="{StaticResource JbTextBox}" ToolTip="模拟 hookCode" />
                                </Grid>
                                <Border DockPanel.Dock="Top" Height="130" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="5" Margin="0,0,0,10">
                                    <TextBox x:Name="TestRawBox" Background="Transparent" Foreground="#DFE1E5" CaretBrush="#FFF" BorderThickness="0" Padding="8,6"
                                             AcceptsReturn="True" TextWrapping="Wrap" VerticalScrollBarVisibility="Auto" FontSize="12.5" />
                                </Border>
                                <StackPanel DockPanel.Dock="Bottom" Orientation="Horizontal" Margin="0,8,0,0">
                                    <Button Content="测试并推到悬浮窗" Style="{StaticResource JbBtn}" Click="ScriptPushOverlay_Click" />
                                </StackPanel>
                                <StackPanel>
                                    <TextBlock x:Name="TestStatusBadge" Text="等待测试" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" Margin="0,0,0,6" />
                                    <TextBlock Text="说话人 (speaker):" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="0,0,0,3" />
                                    <TextBox x:Name="TestSpeakerOut" IsReadOnly="True" Style="{StaticResource JbTextBox}" Margin="0,0,0,8" />
                                    <TextBlock Text="最终入库文本 (text):" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="0,0,0,3" />
                                    <Border Height="115" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="5">
                                        <TextBox x:Name="TestTextOut" IsReadOnly="True" Background="Transparent" Foreground="#DFE1E5" BorderThickness="0" Padding="8,6"
                                                 TextWrapping="Wrap" VerticalScrollBarVisibility="Auto" FontSize="12.5" />
                                    </Border>
                                </StackPanel>
                            </DockPanel>
                        </Border>
                    </Grid>
                </Grid>

                <!-- Page 4: Settings -->
                <ScrollViewer x:Name="PageSettings" Grid.Column="1" Visibility="Collapsed" Padding="24,18">
                    <StackPanel MaxWidth="720" HorizontalAlignment="Left">
                        <TextBlock Text="悬浮原文外观与字体" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,12" />
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="字体名称" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <ComboBox x:Name="FontWeightBox" DockPanel.Dock="Right" Style="{StaticResource JbComboBox}" Width="120" Margin="8,0,0,0" SelectionChanged="FontWeightBox_SelectionChanged">
                                <ComboBoxItem Content="400 常规" Tag="400" />
                                <ComboBoxItem Content="500 中等" Tag="500" />
                                <ComboBoxItem Content="600 半粗" Tag="600" />
                                <ComboBoxItem Content="700 粗体" Tag="700" />
                                <ComboBoxItem Content="800 特粗" Tag="800" />
                            </ComboBox>
                            <ComboBox x:Name="FontFamilyBox" Style="{StaticResource JbComboBox}" IsEditable="True"
                                      SelectionChanged="FontFamilyBox_SelectionChanged" LostFocus="FontFamilyBox_LostFocus"
                                      KeyDown="FontFamilyBox_KeyDown" ToolTip="选择系统已安装字体或输入字体名" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="字体大小" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="FontSizeVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="FontSizeSlider" Style="{StaticResource JbSlider}" Minimum="16" Maximum="52" TickFrequency="1" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="行高倍数" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="LineHeightVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="LineHeightSlider" Style="{StaticResource JbSlider}" Minimum="1.0" Maximum="2.0" TickFrequency="0.05" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="文字 / 描边 / 人名色" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                                <Button Content="经典白" Style="{StaticResource JbBtn}" Padding="7,3" Margin="6,0,0,0" Click="FontPresetWhite_Click" />
                                <Button Content="暖米白" Style="{StaticResource JbBtn}" Padding="7,3" Margin="4,0,0,0" Click="FontPresetWarm_Click" />
                                <Button Content="淡黄字" Style="{StaticResource JbBtn}" Padding="7,3" Margin="4,0,0,0" Click="FontPresetYellow_Click" />
                            </StackPanel>
                            <Grid>
                                <Grid.ColumnDefinitions>
                                    <ColumnDefinition Width="*" />
                                    <ColumnDefinition Width="6" />
                                    <ColumnDefinition Width="*" />
                                    <ColumnDefinition Width="6" />
                                    <ColumnDefinition Width="*" />
                                </Grid.ColumnDefinitions>
                                <TextBox x:Name="TextColorBox" Grid.Column="0" Style="{StaticResource JbTextBox}" TextChanged="FontColorBox_TextChanged" ToolTip="正文字体颜色 (如 #FFFFFF)" />
                                <TextBox x:Name="StrokeColorBox" Grid.Column="2" Style="{StaticResource JbTextBox}" TextChanged="FontColorBox_TextChanged" ToolTip="文字描边颜色 (如 #000000)" />
                                <TextBox x:Name="SpeakerBgColorBox" Grid.Column="4" Style="{StaticResource JbTextBox}" TextChanged="FontColorBox_TextChanged" ToolTip="人名徽章底色 (如 #3574F0)" />
                            </Grid>
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="描边粗细" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="StrokeVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="StrokeSlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="4" TickFrequency="0.2" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="底色透明度" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="OpacityVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="OpacitySlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="100" TickFrequency="1" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,14">
                            <TextBlock Text="最大换行宽度" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="MaxWidthVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="MaxWidthSlider" Style="{StaticResource JbSlider}" Minimum="360" Maximum="1600" TickFrequency="20" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>

                        <CheckBox x:Name="TextShadowBox" Style="{StaticResource JbCheckBox}" Content="启用文字投影" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TopmostBox" Style="{StaticResource JbCheckBox}" Content="悬浮窗始终置顶" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="AutoHideBarBox" Style="{StaticResource JbCheckBox}" Content="鼠标移出时淡出悬浮窗左侧按钮栏" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="AutoMinBox" Style="{StaticResource JbCheckBox}" Content="选词查词时自动最小化游戏" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="AutoExtractSpeakerBox" Style="{StaticResource JbCheckBox}" Content="智能兜底提取对话人名（【人名】、人名「台词」、人名：台词 等）" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="GlobalHotkeyBox" Style="{StaticResource JbCheckBox}" Content="启用全局快捷键" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="ShowOnStartBox" Style="{StaticResource JbCheckBox}" Content="启动时自动显示主工作台" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="打字机动画与 Hook 缓冲" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="Hook 缓冲延迟" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="FlushDelayVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="FlushDelaySlider" Style="{StaticResource JbSlider}" Minimum="50" Maximum="1000" TickFrequency="10" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="打字机速度" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="TypewriterSpeedVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="TypewriterSpeedSlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="80" TickFrequency="1" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <CheckBox x:Name="TypewriterBox" Style="{StaticResource JbCheckBox}" Content="启用打字机动画" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TypewriterFadeBox" Style="{StaticResource JbCheckBox}" Content="逐字淡入效果" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TypewriterIncBox" Style="{StaticResource JbCheckBox}" Content="增量续写（分段吐字时不从头重打）" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="Locale Emulator 转区与启动器" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="LEProc.exe 路径" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <Button DockPanel.Dock="Right" Content="自动探测" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="DetectLe_Click" />
                            <Button DockPanel.Dock="Right" Content="浏览..." Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="BrowseLe_Click" />
                            <TextBox x:Name="LeProcBox" Style="{StaticResource JbTextBox}" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="默认 LE Profile" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <ComboBox x:Name="DefaultLePresetBox" DockPanel.Dock="Right" Style="{StaticResource JbComboBox}" Width="165" Margin="6,0,0,0" DisplayMemberPath="Name" SelectionChanged="DefaultLePresetBox_SelectionChanged" ToolTip="从 LEConfig.xml 快速选择" />
                            <TextBox x:Name="DefaultLeProfileBox" Style="{StaticResource JbTextBox}" ToolTip="可选：LE 配置 GUID，留空则使用 -run" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="默认启动命令模板" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBox x:Name="DefaultLaunchTplBox" Style="{StaticResource JbTextBox}" ToolTip="留空用内置 LE 启动；占位符 {exe} {dir} {args} {le} {profile}" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,16">
                            <CheckBox x:Name="AutoAttachBox" Style="{StaticResource JbCheckBox}" Content="从游戏库启动后自动附加 Hook" Checked="OptChanged" Unchecked="OptChanged" />
                            <Button DockPanel.Dock="Right" Content="保存转区配置" Style="{StaticResource JbBtn}" HorizontalAlignment="Right" Click="SaveLe_Click" />
                        </DockPanel>

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="Magpie 缩放与悬浮层置顶" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="Magpie.exe 路径" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <Button DockPanel.Dock="Right" Content="自动探测" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="DetectMagpie_Click" />
                            <Button DockPanel.Dock="Right" Content="浏览..." Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="BrowseMagpie_Click" />
                            <TextBox x:Name="MagpiePathBox" Style="{StaticResource JbTextBox}" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="Magpie 缩放热键" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <Button DockPanel.Dock="Right" Content="保存 Magpie 配置" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="SaveMagpie_Click" />
                            <TextBox x:Name="MagpieHotkeyBox" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="MagpieHotkeyBox_PreviewKeyDown" ToolTip="填入你在 Magpie 中设置的缩放快捷键（默认 Win+Shift+A）" />
                        </DockPanel>
                        <CheckBox x:Name="MagpieKeepAboveBox" Style="{StaticResource JbCheckBox}" Content="保持悬浮窗/查词窗在 Magpie 缩放层上方（防点击抢焦点退出缩放）" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="AutoScaleMagpieBox" Style="{StaticResource JbCheckBox}" Content="从游戏库启动并附加后自动触发 Magpie 缩放" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="MagpieRestoreBackBox" Style="{StaticResource JbCheckBox}" Content="查词按 Esc 返回游戏后自动恢复 Magpie 缩放" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <DockPanel Margin="0,0,0,10">
                            <Button DockPanel.Dock="Right" Content="恢复默认快捷键" Style="{StaticResource JbBtn}" Click="ResetHotkeys_Click" />
                            <TextBlock Text="全局快捷键（点击输入框直接按键录制，Backspace 清空）" FontSize="15" FontWeight="SemiBold" VerticalAlignment="Center" />
                        </DockPanel>
                        <UniformGrid Columns="2" Margin="0,0,0,14">
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="显隐悬浮窗" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkToggleOverlay" Tag="toggle_overlay" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="命令面板" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkOpenPalette" Tag="open_palette" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="切换查词浏览器" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkToggleDict" Tag="toggle_dict" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="查剪贴板/当前句" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkLookupClip" Tag="lookup_clipboard" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="上一句 (Backlog)" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkPrevLine" Tag="prev_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="下一句 (Backlog)" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkNextLine" Tag="next_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="跳过打字机动画" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkSkipAnim" Tag="skip_anim" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="复制当前台词" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkCopyLine" Tag="copy_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="悬浮窗鼠标穿透" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkPassthrough" Tag="toggle_passthrough" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="暂停/恢复 Hook" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkPauseHook" Tag="toggle_pause_hook" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="打开工作台" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkOpenWb" Tag="open_workbench" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="截图热键" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkScreenshot" Tag="screenshot" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="回到最新台词" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkLatestLine" Tag="latest_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="直接查当前句" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkLookupCurrent" Tag="lookup_current" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="复制完整台词" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkCopyFull" Tag="copy_full_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="重跑当前句脚本" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkReprocess" Tag="reprocess_line" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="打开脚本编辑器" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkEditScript" Tag="edit_game_script" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="打开游戏管理器" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkOpenGames" Tag="open_games" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="打开台词数据库" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkOpenHistory" Tag="open_history" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="切换悬浮窗置顶" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkToggleTopmost" Tag="toggle_topmost" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="增大悬浮窗字体" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkFontUp" Tag="font_up" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="减小悬浮窗字体" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkFontDown" Tag="font_down" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="开关打字机动画" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkToggleTypewriter" Tag="toggle_typewriter" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,0,8"><TextBlock Text="清空悬浮窗显示" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkClearOverlay" Tag="clear_overlay" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                            <DockPanel Margin="0,0,14,8"><TextBlock Text="Magpie 缩放切换" Width="115" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" /><TextBox x:Name="HkToggleMagpie" Tag="toggle_magpie" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="HotkeyBox_PreviewKeyDown" /></DockPanel>
                        </UniformGrid>
                        <DockPanel Margin="0,0,0,16">
                            <TextBlock Text="截图转发按键" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBox x:Name="ScreenshotSendBox" IsReadOnly="True" Style="{StaticResource JbTextBox}" PreviewKeyDown="SendKeyBox_PreviewKeyDown" ToolTip="按下截图时向系统模拟发送的组合键" />
                        </DockPanel>

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="查词浏览器与工具" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <TextBlock Text="自定义搜索引擎 URL（使用 {q} 代表查询词）：" FontSize="12" Foreground="{StaticResource JbTextMuted}" Margin="0,0,0,6" />
                        <DockPanel Margin="0,0,0,14">
                            <Button DockPanel.Dock="Right" Content="保存" Style="{StaticResource JbBtn}" Margin="8,0,0,0" Click="SaveCustomUrl_Click" />
                            <TextBox x:Name="CustomUrlBox" Style="{StaticResource JbTextBox}" />
                        </DockPanel>
                        <TextBlock Text="外部文本脚本编辑器命令（留空使用 Notepad；支持 {file}，例如 code &quot;{file}&quot;）：" FontSize="12" Foreground="{StaticResource JbTextMuted}" Margin="0,0,0,6" />
                        <DockPanel Margin="0,0,0,14">
                            <Button DockPanel.Dock="Right" Content="保存" Style="{StaticResource JbBtn}" Margin="8,0,0,0" Click="SaveScriptEditor_Click" />
                            <TextBox x:Name="ScriptEditorCmdBox" Style="{StaticResource JbTextBox}" />
                        </DockPanel>

                        <WrapPanel>
                            <Button Content="重置悬浮窗位置" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="ResetPos_Click" />
                            <Button Content="选择 Yomitan 拓展..." Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="LoadYomitan_Click" />
                            <Button Content="编辑动画脚本 (overlay_anim.js)" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="EditAnimScript_Click" />
                            <Button Content="重载动画脚本" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="ReloadAnimScript_Click" />
                            <Button Content="编辑默认文本脚本 (default.js)" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="EditDefaultTextScript_Click" />
                            <Button Content="打开程序目录" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="OpenDir_Click" />
                            <Button Content="打开日志目录" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="OpenLogDir_Click" />
                        </WrapPanel>
                    </StackPanel>
                </ScrollViewer>
            </Grid>

            <!-- Bottom Status Bar -->
            <Border Grid.Row="2" Background="#26282C" BorderBrush="{StaticResource JbBorder}" BorderThickness="0,1,0,0" Padding="10,0">
                <DockPanel>
                    <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" VerticalAlignment="Center">
                        <TextBlock x:Name="SbCodepage" Text="CP: 932" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" />
                        <TextBlock x:Name="SbYomitan" Text="Yomitan: 检测中" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" />
                        <TextBlock Text="Ctrl+K 命令面板" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" />
                    </StackPanel>
                    <StackPanel Orientation="Horizontal" VerticalAlignment="Center">
                        <TextBlock x:Name="SbThreads" Text="活跃线程: 0" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="0,0,14,0" />
                        <TextBlock x:Name="SbHistory" Text="台词库: 0 句" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="0,0,14,0" />
                        <TextBlock x:Name="SbHint" Text="就绪" Foreground="#6FAF73" FontSize="11" />
                    </StackPanel>
                </DockPanel>
            </Border>
        </Grid>
    </Border>
</Window>
```

## LunaShell/WorkbenchWindow.xaml.cs
```csharp
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
        private bool _isNameThread;
        private string _latestText = "";
        private readonly Action<HookThreadItem> _onChanged;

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
                _onChanged?.Invoke(this);
            }
        }

        public bool IsNameThread
        {
            get => _isNameThread;
            set
            {
                if (_isNameThread == value) return;
                _isNameThread = value;
                if (value && !_selected)
                {
                    _selected = true;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                }
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsNameThread)));
                _onChanged?.Invoke(this);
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

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem> onChanged)
        {
            Info = info;
            _onChanged = onChanged;
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }

    public partial class WorkbenchWindow : Window
    {
        private readonly HookManager _hook;
        private readonly HistoryStore _history;
        private readonly Func<string, string, string, GameRecord, long, string, (string speaker, string text)?> _onHookText;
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
        private readonly Func<(string raw, string hookName, string hookCode, GameRecord game)> _getLastRaw;

        private List<WindowProcessInfo> _allProcs = new List<WindowProcessInfo>();
        private List<GameRecord> _games = new List<GameRecord>();
        private GameRecord _selectedGame;
        private GameRecord _attachedGameRecord;
        private readonly ObservableCollection<HookThreadItem> _threads = new ObservableCollection<HookThreadItem>();
        private readonly Dictionary<string, HookThreadItem> _threadMap = new Dictionary<string, HookThreadItem>();
        private WindowProcessInfo _currentGame;
        private string _pendingThreadSpeaker = "";
        private DateTime _pendingSpeakerAt = DateTime.MinValue;
        private bool _allowClose;
        private bool _ready;

        public WorkbenchWindow(
            HookManager hook,
            HistoryStore history,
            Func<string, string, string, GameRecord, long, string, (string speaker, string text)?> onHookText,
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
            Action onReloadAnim = null,
            Func<(string raw, string hookName, string hookCode, GameRecord game)> getLastRaw = null)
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
            _getLastRaw = getLastRaw;

            var cfg = SharedWebViewEnv.Config;
            if (cfg.WorkbenchWidth >= 840) Width = cfg.WorkbenchWidth;
            if (cfg.WorkbenchHeight >= 520) Height = cfg.WorkbenchHeight;

            ThreadList.ItemsSource = _threads;
            HistoryList.ItemsSource = _history.Items;
            _history.Changed += () => Dispatcher.BeginInvoke(() =>
            {
                SbHistory.Text = $"台词库: {_history.Items.Count} 句";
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
            PreviewKeyDown += Workbench_PreviewKeyDown;
            _ready = true;
            UpdateStatusBar();
        }

        private void Workbench_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                switch (e.Key)
                {
                    case Key.K: e.Handled = true; _onOpenPalette?.Invoke(); break;
                    case Key.D1: e.Handled = true; SwitchPage("games"); break;
                    case Key.D2: e.Handled = true; SwitchPage("hook"); break;
                    case Key.D3: e.Handled = true; SwitchPage("history"); break;
                    case Key.D4: e.Handled = true; SwitchPage("scripts"); break;
                    case Key.D5: e.Handled = true; SwitchPage("settings"); break;
                    case Key.F:
                        e.Handled = true;
                        if (PageGames.Visibility == Visibility.Visible) GamesSearchBox.Focus();
                        else if (PageHook.Visibility == Visibility.Visible) ProcFilterBox.Focus();
                        else if (PageHistory.Visibility == Visibility.Visible) HistFilterBox.Focus();
                        break;
                    case Key.S:
                        if (PageGames.Visibility == Visibility.Visible) { e.Handled = true; GameSave_Click(this, null); }
                        else if (PageScripts.Visibility == Visibility.Visible) { e.Handled = true; ScriptSave_Click(this, null); }
                        break;
                    case Key.E:
                        e.Handled = true;
                        HookEditScript_Click(this, null);
                        break;
                }
            }
            else if (e.Key == Key.F5)
            {
                e.Handled = true;
                if (PageGames.Visibility == Visibility.Visible) RefreshGamesList();
                else if (PageHook.Visibility == Visibility.Visible) RefreshProcesses();
                else if (PageHistory.Visibility == Visibility.Visible) RefreshHistoryFilter();
                else if (PageScripts.Visibility == Visibility.Visible) ScriptTestRun_Click(this, null);
            }
        }

        public void RefreshSettingsUI()
        {
            bool prev = _ready;
            _ready = false;
            LoadSettingsIntoUI();
            _ready = prev;
        }

        private void LoadSettingsIntoUI()
        {
            var c = SharedWebViewEnv.Config;
            if (FontFamilyBox.Items.Count == 0)
            {
                var fontNames = Fonts.SystemFontFamilies
                    .Select(f => f.FamilyNames.Values.FirstOrDefault() ?? f.Source)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToList();
                foreach (var fn in fontNames) FontFamilyBox.Items.Add(fn);
            }
            FontFamilyBox.Text = string.IsNullOrWhiteSpace(c.FontFamily) ? "Yu Gothic UI" : c.FontFamily;
            foreach (ComboBoxItem item in FontWeightBox.Items)
            {
                if (item.Tag?.ToString() == c.FontWeight.ToString())
                {
                    FontWeightBox.SelectedItem = item;
                    break;
                }
            }
            if (FontWeightBox.SelectedItem == null && FontWeightBox.Items.Count > 3)
                FontWeightBox.SelectedIndex = 3;

            FontSizeSlider.Value = Math.Clamp(c.FontSize, 16, 52);
            LineHeightSlider.Value = Math.Clamp(c.LineHeight, 1.0, 2.0);
            StrokeSlider.Value = Math.Clamp(c.StrokeWidth, 0, 4);
            OpacitySlider.Value = Math.Clamp(Math.Round(c.BgOpacity * 100), 0, 100);
            MaxWidthSlider.Value = Math.Clamp(c.MaxWidth, 360, 1600);
            FlushDelaySlider.Value = Math.Clamp(c.FlushDelay, 50, 1000);
            TypewriterSpeedSlider.Value = Math.Clamp(c.TypewriterSpeedMs, 0, 80);

            TextColorBox.Text = string.IsNullOrWhiteSpace(c.TextColor) ? "#FFFFFF" : c.TextColor;
            StrokeColorBox.Text = string.IsNullOrWhiteSpace(c.StrokeColor) ? "#000000" : c.StrokeColor;
            SpeakerBgColorBox.Text = string.IsNullOrWhiteSpace(c.SpeakerBgColor) ? "#3574F0" : c.SpeakerBgColor;

            TextShadowBox.IsChecked = c.TextShadow;
            TopmostBox.IsChecked = c.Topmost;
            AutoHideBarBox.IsChecked = c.AutoHideToolbar;
            AutoMinBox.IsChecked = c.AutoMinimizeOnLookup;
            AutoExtractSpeakerBox.IsChecked = c.AutoExtractSpeaker;
            GlobalHotkeyBox.IsChecked = c.EnableGlobalHotkeys;
            ShowOnStartBox.IsChecked = c.ShowWorkbenchOnStart;
            TypewriterBox.IsChecked = c.TypewriterEnabled;
            TypewriterFadeBox.IsChecked = c.TypewriterFade;
            TypewriterIncBox.IsChecked = c.TypewriterIncremental;
            AutoAttachBox.IsChecked = c.AutoAttachLaunchedGame;

            LeProcBox.Text = string.IsNullOrWhiteSpace(c.LeProcPath) ? GameLauncher.DetectLeProcPath() : c.LeProcPath;
            DefaultLeProfileBox.Text = c.DefaultLeProfile ?? "";
            DefaultLaunchTplBox.Text = c.DefaultLaunchTemplate ?? "";
            MagpiePathBox.Text = string.IsNullOrWhiteSpace(c.MagpiePath) ? Win32.DetectMagpiePath() : c.MagpiePath;
            MagpieHotkeyBox.Text = string.IsNullOrWhiteSpace(c.MagpieHotkey) ? "Win+Shift+A" : c.MagpieHotkey;
            MagpieKeepAboveBox.IsChecked = c.MagpieKeepOverlayAbove;
            AutoScaleMagpieBox.IsChecked = c.AutoScaleWithMagpie;
            MagpieRestoreBackBox.IsChecked = c.MagpieRestoreOnBack;

            CustomUrlBox.Text = c.CustomSearchUrl ?? "";
            ScriptEditorCmdBox.Text = c.ScriptEditorCmd ?? "";
            RefreshLeProfilePresets();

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

        private void RefreshLeProfilePresets()
        {
            var profiles = GameLauncher.DetectLeProfiles(LeProcBox?.Text);
            DefaultLePresetBox.ItemsSource = profiles;
            DetailLePresetBox.ItemsSource = profiles;
        }

        private void LoadHotkeysIntoUI()
        {
            TextBox[] boxes =
            {
                HkToggleOverlay, HkOpenPalette, HkToggleDict, HkLookupClip,
                HkPrevLine, HkNextLine, HkSkipAnim, HkCopyLine,
                HkPassthrough, HkPauseHook, HkOpenWb, HkScreenshot,
                HkLatestLine, HkLookupCurrent, HkCopyFull, HkReprocess,
                HkEditScript, HkOpenGames, HkOpenHistory, HkToggleTopmost,
                HkFontUp, HkFontDown, HkToggleTypewriter, HkClearOverlay, HkToggleMagpie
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
            LineHeightVal.Text = $"{LineHeightSlider.Value:0.00}";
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
            PageScripts.Visibility = page == "scripts" ? Visibility.Visible : Visibility.Collapsed;
            PageSettings.Visibility = page == "settings" ? Visibility.Visible : Visibility.Collapsed;
            var sel = (Brush)FindResource("JbBgSelected");
            NavGames.Background = page == "games" ? sel : Brushes.Transparent;
            NavHook.Background = page == "hook" ? sel : Brushes.Transparent;
            NavHistory.Background = page == "history" ? sel : Brushes.Transparent;
            NavScripts.Background = page == "scripts" ? sel : Brushes.Transparent;
            NavSettings.Background = page == "settings" ? sel : Brushes.Transparent;
            if (page == "games") RefreshGamesList();
            if (page == "history") RefreshHistoryGameCombo();
            if (page == "scripts") RefreshScriptGamesCombo();
            Show();
            Activate();
        }

        public void UpdateStatusBar()
        {
            SbCodepage.Text = $"CP: {SharedWebViewEnv.Config.Codepage}";
            SbThreads.Text = $"活跃线程: {_threads.Count(t => t.Selected)}";
            SbHistory.Text = $"台词库: {_history.Items.Count} 句";
            bool yr = _isYomitanReady?.Invoke() == true || !string.IsNullOrEmpty(SharedWebViewEnv.Config.YomitanId);
            SbYomitan.Text = yr ? "Yomitan: 已就绪" : "Yomitan: 未加载";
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
                GameStatusText.Text = "未附加游戏";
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
            ApplyGamesFilter(targetId);
            RefreshHistoryGameCombo();
            RefreshScriptGamesCombo();
        }

        private void ApplyGamesFilter(long targetId = 0)
        {
            string q = (GamesSearchBox?.Text ?? "").Trim();
            var list = string.IsNullOrEmpty(q)
                ? _games
                : _games.Where(g =>
                    g.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    g.AltTitle.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    g.ExeName.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    g.Developer.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            GamesList.ItemsSource = list;
            if (list.Count > 0)
            {
                var found = targetId > 0 ? list.FirstOrDefault(g => g.Id == targetId) : list[0];
                GamesList.SelectedItem = found ?? list[0];
            }
            else
            {
                ShowGameDetail(null);
            }
        }

        private void ShowGameDetail(GameRecord g)
        {
            _selectedGame = g;
            GameDetailPanel.IsEnabled = g != null;
            if (g == null)
            {
                DetailCoverImg.Source = null;
                DetailHeaderTitle.Text = "请选择或添加一个游戏";
                DetailHeaderMeta.Text = "";
                DetailVndbLinkBtn.Visibility = Visibility.Collapsed;
                DetailDescText.Text = "";
                DetailTitleBox.Text = "";
                DetailAltTitleBox.Text = "";
                DetailExeBox.Text = "";
                DetailVndbBox.Text = "";
                DetailDevBox.Text = "";
                DetailRelBox.Text = "";
                DetailArgsBox.Text = "";
                DetailUseLeBox.IsChecked = true;
                DetailLeProfileBox.Text = "";
                DetailCustomCmdBox.Text = "";
                DetailScriptBox.Text = "";
                return;
            }
            DetailCoverImg.Source = g.CoverImage;
            DetailHeaderTitle.Text = g.Title;
            DetailHeaderMeta.Text = string.Join(" · ", new[] { g.VndbId, g.Developer, g.Released, $"{g.LineCount} 句" }.Where(x => !string.IsNullOrWhiteSpace(x)));
            string vndbUrl = VndbClient.BuildVndbUrl(g.VndbId, g.Title);
            DetailVndbLinkText.Text = !string.IsNullOrWhiteSpace(g.VndbId)
                ? $"🔗 {vndbUrl}"
                : $"🔍 在 VNDB 中搜索「{g.Title}」";
            DetailVndbLinkBtn.Visibility = Visibility.Visible;
            DetailDescText.Text = g.Description ?? "";
            DetailTitleBox.Text = g.Title;
            DetailAltTitleBox.Text = g.AltTitle;
            DetailExeBox.Text = g.ExePath;
            DetailVndbBox.Text = g.VndbId;
            DetailDevBox.Text = g.Developer;
            DetailRelBox.Text = g.Released;
            DetailArgsBox.Text = g.LaunchArgs;
            DetailUseLeBox.IsChecked = g.UseLe;
            DetailLeProfileBox.Text = g.LeProfile;
            DetailCustomCmdBox.Text = g.CustomLaunchCmd;
            DetailScriptBox.Text = TextScriptEngine.GetGameScriptPath(g, false);
        }

        private GameRecord EnsureGameRecordForExe(string exePath, string exeName, string fallbackTitle, string launchArgs = "")
        {
            var existing = GameDb.FindGameByExe(exePath, exeName);
            if (existing != null)
            {
                if (string.IsNullOrEmpty(existing.ExePath) && !string.IsNullOrEmpty(exePath))
                {
                    existing.ExePath = exePath;
                    GameDb.UpsertGame(existing);
                }
                TextScriptEngine.EnsureGameScript(existing);
                return existing;
            }
            var created = new GameRecord
            {
                Title = string.IsNullOrWhiteSpace(fallbackTitle) ? Path.GetFileNameWithoutExtension(exeName) : fallbackTitle,
                ExePath = exePath ?? "",
                ExeName = exeName ?? "",
                LaunchArgs = launchArgs ?? "",
                UseLe = true
            };
            GameDb.UpsertGame(created);
            TextScriptEngine.EnsureGameScript(created);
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
            if (_currentGame != null)
            {
                string exeKey = _currentGame.ExeName.ToLowerInvariant();
                string sig = MakeSig(info);
                if (SharedWebViewEnv.Config.SavedNameHooksByExe.TryGetValue(exeKey, out var savedNames) &&
                    savedNames.Contains(sig))
                {
                    item.IsNameThread = true;
                }
                else if (SharedWebViewEnv.Config.SavedHooksByExe.TryGetValue(exeKey, out var saved) &&
                    saved.Contains(sig))
                {
                    item.Selected = true;
                }
            }
            UpdateStatusBar();
            return item;
        }

        private void RemoveThread(HookThreadEventArgs info)
        {
            if (_threadMap.Remove(info.Key, out var item)) _threads.Remove(item);
            UpdateStatusBar();
        }

        private void OnThreadToggled(HookThreadItem item)
        {
            _hook.SyncThread(item.Info, item.Selected || item.IsNameThread);
            if (_currentGame != null)
            {
                string k = _currentGame.ExeName.ToLowerInvariant();
                SharedWebViewEnv.Config.SavedHooksByExe[k] = _threads.Where(t => t.Selected && !t.IsNameThread).Select(t => MakeSig(t.Info)).Distinct().ToList();
                SharedWebViewEnv.Config.SavedNameHooksByExe[k] = _threads.Where(t => t.IsNameThread).Select(t => MakeSig(t.Info)).Distinct().ToList();
                SharedWebViewEnv.SaveConfig();
            }
            UpdateStatusBar();
        }

        private void HandleOutput(HookThreadEventArgs info, string text)
        {
            var item = AddOrGetThread(info);
            item.LatestText = text.Replace("\r", "").Replace("\n", " ");

            if (item.IsNameThread)
            {
                string name = TextScriptEngine.CleanSpeakerName(text);
                if (!string.IsNullOrWhiteSpace(name))
                {
                    _pendingThreadSpeaker = name;
                    _pendingSpeakerAt = DateTime.UtcNow;
                }
                return;
            }

            if (item.Selected)
            {
                string hint = "";
                if (!string.IsNullOrEmpty(_pendingThreadSpeaker) && (DateTime.UtcNow - _pendingSpeakerAt).TotalSeconds < 20)
                    hint = _pendingThreadSpeaker;

                var res = _onHookText?.Invoke(text, info.HookName, info.HookCode, _attachedGameRecord, _currentGame?.Hwnd ?? 0, hint);
                TbLiveRaw.Text = item.LatestText;
                if (res.HasValue)
                {
                    _pendingThreadSpeaker = "";
                    string sp = string.IsNullOrEmpty(res.Value.speaker) ? "" : $"[{res.Value.speaker}] ";
                    TbLiveFinal.Text = $"{sp}{res.Value.text.Replace("\r", "").Replace("\n", " ")}";
                }
            }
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
            AppLog.Write($"正在附加 {proc.Display} ...");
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
            var opts = new List<GameRecord> { new GameRecord { Id = 0, Title = "全部游戏" } };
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
            string tpl = (SharedWebViewEnv.Config.ScriptEditorCmd ?? "").Trim();
            if (!string.IsNullOrEmpty(tpl))
            {
                try
                {
                    if (tpl.Contains("{file}", StringComparison.OrdinalIgnoreCase))
                    {
                        string cmd = tpl.Replace("{file}", path);
                        int sp = cmd.StartsWith("\"") ? cmd.IndexOf('"', 1) + 1 : cmd.IndexOf(' ');
                        string exe = sp > 0 ? cmd.Substring(0, sp).Trim('"') : cmd;
                        string args = sp > 0 ? cmd.Substring(sp).Trim() : $"\"{path}\"";
                        Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true });
                        return;
                    }
                    Process.Start(new ProcessStartInfo(tpl, $"\"{path}\"") { UseShellExecute = true });
                    return;
                }
                catch (Exception ex) { AppLog.Write($"[外部编辑器启动失败] {ex.Message}"); }
            }
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = true });
        }

        // Game Manager handlers
        private void GamesSearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (_ready) ApplyGamesFilter(_selectedGame?.Id ?? 0); }
        private void GamesList_DragOver(object sender, DragEventArgs e) => e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        private void GamesList_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
            long lastId = 0;
            foreach (string f in files)
            {
                string exe = f;
                string args = "";
                if (f.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase))
                    (exe, args) = GameLauncher.ResolveShortcut(f);
                if (!string.IsNullOrWhiteSpace(exe) && exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(exe))
                {
                    var g = EnsureGameRecordForExe(exe, Path.GetFileName(exe), Path.GetFileNameWithoutExtension(exe), args);
                    lastId = g.Id;
                    AppLog.Write($"已拖入游戏: {g.Title}");
                }
            }
            if (lastId > 0) RefreshGamesList(lastId);
        }

        private void GamesList_SelectionChanged(object sender, SelectionChangedEventArgs e) => ShowGameDetail(GamesList.SelectedItem as GameRecord);
        private void GamesList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => GameLaunch_Click(sender, e);

        private void GameAddExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择游戏 EXE", Filter = "可执行文件 (*.exe)|*.exe" };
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
                AppLog.Write("请在左侧进程列表中选中游戏进程后再导入或直接附加（附加时会自动入库）");
                return;
            }
            var g = EnsureGameRecordForExe(proc.ExePath, proc.ExeName, proc.Title);
            RefreshGamesList(g.Id);
        }

        private void GameDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            if (MessageBox.Show($"确定从游戏库删除「{_selectedGame.Title}」吗？（已保存的台词数据不会删除）",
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
            string rawVndb = (DetailVndbBox.Text ?? "").Trim();
            string normId = VndbClient.NormalizeVndbId(rawVndb);
            _selectedGame.VndbId = !string.IsNullOrEmpty(normId) ? normId : rawVndb;
            _selectedGame.Developer = (DetailDevBox.Text ?? "").Trim();
            _selectedGame.Released = (DetailRelBox.Text ?? "").Trim();
            _selectedGame.LaunchArgs = (DetailArgsBox.Text ?? "").Trim();
            _selectedGame.UseLe = DetailUseLeBox.IsChecked == true;
            _selectedGame.LeProfile = (DetailLeProfileBox.Text ?? "").Trim();
            _selectedGame.CustomLaunchCmd = (DetailCustomCmdBox.Text ?? "").Trim();
            GameDb.UpsertGame(_selectedGame);
            RefreshGamesList(_selectedGame.Id);
            AppLog.Write($"已保存游戏配置: {_selectedGame.Title}");
        }

        private void GamePickCover_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            var dlg = new OpenFileDialog { Title = "选择游戏封面图", Filter = "图片文件 (*.png;*.jpg;*.jpeg;*.webp;*.bmp)|*.png;*.jpg;*.jpeg;*.webp;*.bmp" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                GameDb.Init();
                string ext = Path.GetExtension(dlg.FileName);
                string rel = Path.Combine("data", "covers", $"game_{_selectedGame.Id}{ext}");
                string dst = Path.Combine(AppContext.BaseDirectory, rel);
                File.Copy(dlg.FileName, dst, true);
                _selectedGame.CoverPath = rel;
                GameDb.UpsertGame(_selectedGame);
                RefreshGamesList(_selectedGame.Id);
                AppLog.Write($"已更新封面: {_selectedGame.Title}");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "设置封面失败", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void GameOpenVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = !string.IsNullOrWhiteSpace(DetailVndbBox.Text) ? DetailVndbBox.Text : _selectedGame.VndbId;
            string url = VndbClient.BuildVndbUrl(input, _selectedGame.Title);
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }

        private void GameOpenVndbInternal_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = !string.IsNullOrWhiteSpace(DetailVndbBox.Text) ? DetailVndbBox.Text : _selectedGame.VndbId;
            string url = VndbClient.BuildVndbUrl(input, _selectedGame.Title);
            _onLookup?.Invoke(url);
        }

        private async void GameFetchVndbDirect_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = (DetailVndbBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(VndbClient.NormalizeVndbId(input)))
            {
                GameVndb_Click(sender, e);
                return;
            }
            try
            {
                AppLog.Write($"正在按 VNDB 链接拉取元数据: {input}");
                var entry = await VndbClient.FetchDirectAsync(input);
                if (entry == null)
                {
                    MessageBox.Show("未从 VNDB 查到该条目，请检查链接或 ID。", "VNDB", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                await ApplyVndbEntryToSelectedGameAsync(entry);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[VNDB 刮削失败] {ex.Message}");
                MessageBox.Show(ex.Message, "VNDB 刮削失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DetailVndbBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                e.Handled = true;
                GameFetchVndbDirect_Click(sender, e);
            }
        }

        private async Task ApplyVndbEntryToSelectedGameAsync(VndbEntry entry)
        {
            if (_selectedGame == null || entry == null) return;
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
                catch (Exception ex) { AppLog.Write($"[VNDB 封面下载失败] {ex.Message}"); }
            }
            GameDb.UpsertGame(_selectedGame);
            RefreshGamesList(_selectedGame.Id);
            AppLog.Write($"已从 VNDB 刮削: {_selectedGame.Title} ({entry.Id})");
        }

        private void DetailLePresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DetailLePresetBox.SelectedItem is LeProfileEntry le)
                DetailLeProfileBox.Text = le.Guid;
        }

        private void DefaultLePresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DefaultLePresetBox.SelectedItem is LeProfileEntry le)
                DefaultLeProfileBox.Text = le.Guid;
        }

        private void GameBrowseExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true) DetailExeBox.Text = dlg.FileName;
        }

        private async void GameVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string initQ = !string.IsNullOrWhiteSpace(_selectedGame.VndbId) ? _selectedGame.VndbId : _selectedGame.Title;
            var dlg = new VndbSearchWindow(initQ) { Owner = this };
            if (dlg.ShowDialog() != true || dlg.SelectedEntry == null) return;
            await ApplyVndbEntryToSelectedGameAsync(dlg.SelectedEntry);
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
                        if (SharedWebViewEnv.Config.AutoScaleWithMagpie)
                        {
                            _ = Task.Delay(700).ContinueWith(_ =>
                                Win32.TriggerMagpieAsync(hwnd, m => Dispatcher.BeginInvoke(() => AppLog.Write(m))));
                        }
                    }));
            }
            catch (Exception ex)
            {
                AppLog.Write($"[启动失败] {ex.Message}");
                MessageBox.Show(ex.Message, "启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GameEditScript_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            OpenScriptsPageWithRaw(_selectedGame, _getLastRaw?.Invoke().raw ?? "", _getLastRaw?.Invoke().hookCode ?? "", _getLastRaw?.Invoke().hookName ?? "");
        }

        private void HookEditScript_Click(object sender, RoutedEventArgs e)
        {
            var last = _getLastRaw?.Invoke();
            OpenScriptsPageWithRaw(_attachedGameRecord ?? _selectedGame, last?.raw ?? "", last?.hookCode ?? "", last?.hookName ?? "");
        }

        private void HookTestScript_Click(object sender, RoutedEventArgs e)
        {
            var last = _getLastRaw?.Invoke();
            OpenScriptsPageWithRaw(_attachedGameRecord ?? _selectedGame, last?.raw ?? TbLiveRaw.Text, last?.hookCode ?? "", last?.hookName ?? "");
        }

        public void OpenScriptsPageWithRaw(GameRecord game, string raw, string hookCode, string hookName)
        {
            SwitchPage("scripts");
            if (game != null && game.Id > 0)
            {
                for (int i = 0; i < ScriptGameBox.Items.Count; i++)
                {
                    if (ScriptGameBox.Items[i] is GameRecord g && g.Id == game.Id)
                    {
                        ScriptGameBox.SelectedIndex = i;
                        break;
                    }
                }
            }
            if (!string.IsNullOrEmpty(raw)) TestRawBox.Text = raw;
            if (!string.IsNullOrEmpty(hookCode)) TestHookCodeBox.Text = hookCode;
            if (!string.IsNullOrEmpty(hookName)) TestHookNameBox.Text = hookName;
            ScriptTestRun_Click(this, null);
        }

        private void RefreshScriptGamesCombo()
        {
            if (ScriptGameBox == null) return;
            long prevId = (ScriptGameBox.SelectedItem as GameRecord)?.Id ?? (_attachedGameRecord?.Id ?? (_selectedGame?.Id ?? 0));
            var opts = new List<GameRecord> { new GameRecord { Id = 0, Title = "默认脚本 (default.js)" } };
            opts.AddRange(_games);
            ScriptGameBox.ItemsSource = opts;
            ScriptGameBox.SelectedItem = opts.FirstOrDefault(x => x.Id == prevId) ?? opts[0];
            LoadSelectedScriptIntoEditor();
        }

        private GameRecord SelectedScriptGame() =>
            ScriptGameBox.SelectedItem is GameRecord g && g.Id > 0 ? g : null;

        private void LoadSelectedScriptIntoEditor()
        {
            var g = SelectedScriptGame();
            string path = TextScriptEngine.GetGameScriptPath(g, g != null);
            ScriptPathLabel.Text = path;
            try { ScriptCodeBox.Text = File.Exists(path) ? File.ReadAllText(path, new System.Text.UTF8Encoding(false)) : TextScriptEngine.DefaultScriptContent; }
            catch { ScriptCodeBox.Text = TextScriptEngine.DefaultScriptContent; }
        }

        private void ScriptGameBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_ready) LoadSelectedScriptIntoEditor();
        }

        private void ScriptSave_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            string path = TextScriptEngine.GetGameScriptPath(g, g != null);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, ScriptCodeBox.Text ?? "", new System.Text.UTF8Encoding(false));
                TextScriptEngine.InvalidateCache(path);
                AppLog.Write($"已保存并热重载脚本: {Path.GetFileName(path)}");
                ScriptTestRun_Click(this, null);
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "保存脚本失败", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void ScriptOpenExternal_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            OpenScriptInEditor(TextScriptEngine.GetGameScriptPath(g, g != null));
        }

        private void ScriptReset_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("确定将该脚本重置为默认模板吗？", "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            ScriptCodeBox.Text = TextScriptEngine.DefaultScriptContent;
            ScriptSave_Click(sender, e);
        }

        private void ScriptLoadLastRaw_Click(object sender, RoutedEventArgs e)
        {
            var last = _getLastRaw?.Invoke();
            if (last.HasValue && !string.IsNullOrEmpty(last.Value.raw))
            {
                TestRawBox.Text = last.Value.raw;
                TestHookNameBox.Text = last.Value.hookName ?? "";
                TestHookCodeBox.Text = last.Value.hookCode ?? "";
                ScriptTestRun_Click(sender, e);
            }
        }

        private void ScriptTestRun_Click(object sender, RoutedEventArgs e)
        {
            var res = TextScriptEngine.TestScript(
                ScriptCodeBox.Text ?? "",
                TestRawBox.Text ?? "",
                TestHookNameBox.Text ?? "",
                TestHookCodeBox.Text ?? "",
                SelectedScriptGame() ?? _attachedGameRecord,
                out string err);
            if (!string.IsNullOrEmpty(err))
            {
                TestStatusBadge.Text = $"脚本错误: {err}";
                TestStatusBadge.Foreground = (Brush)FindResource("JbDanger");
                TestSpeakerOut.Text = "";
                TestTextOut.Text = "";
                return;
            }
            if (res.drop || string.IsNullOrWhiteSpace(res.text))
            {
                TestStatusBadge.Text = "结果: 已丢弃 (drop = true 或空文本，不会入库)";
                TestStatusBadge.Foreground = (Brush)FindResource("JbWarning");
                TestSpeakerOut.Text = res.speaker ?? "";
                TestTextOut.Text = "";
            }
            else
            {
                TestStatusBadge.Text = "结果: 通过，将以以下最终文本入库并显示";
                TestStatusBadge.Foreground = (Brush)FindResource("JbSuccess");
                TestSpeakerOut.Text = (res.speaker ?? "").Trim();
                TestTextOut.Text = (res.text ?? "").Trim();
            }
        }

        private void ScriptPushOverlay_Click(object sender, RoutedEventArgs e)
        {
            ScriptSave_Click(sender, e);
            if (!string.IsNullOrWhiteSpace(TestTextOut.Text))
                _onPushHistoryLine?.Invoke(TestSpeakerOut.Text, TestTextOut.Text);
        }

        private void ScriptRewashDb_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            if (g == null) { MessageBox.Show("请先在左上角下拉框选择一个具体游戏。", "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (MessageBox.Show($"确定使用当前脚本重新清洗「{g.Title}」在 SQLite 数据库中的全部历史台词吗？\n(判定 drop=true 的噪声行将被删除，其余行的说话人与最终文本将被更新)",
                "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            ScriptSave_Click(sender, e);
            var (updated, dropped, err) = TextScriptEngine.ReprocessGameLines(g, ScriptCodeBox.Text ?? "");
            if (!string.IsNullOrEmpty(err))
            {
                MessageBox.Show(err, "重洗失败", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }
            _history.LoadFromDb();
            RefreshGamesList(g.Id);
            AppLog.Write($"已重洗「{g.Title}」台词库: 更新 {updated} 句, 过滤删除 {dropped} 句");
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
        private void MagpieScale_Click(object sender, RoutedEventArgs e) =>
            _ = Win32.TriggerMagpieAsync(_currentGame?.Hwnd ?? 0, m => Dispatcher.BeginInvoke(() => AppLog.Write(m)));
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
            AppLog.Write("已断开所有连接");
            UpdateStatusBar();
        }
        private void InsertHook_Click(object sender, RoutedEventArgs e)
        {
            if (_currentGame == null) { AppLog.Write("请先附加游戏"); return; }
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

        private void HistoryList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (HistoryList.SelectedItem is HistoryEntry h)
            {
                HistDetailRaw.Text = string.IsNullOrEmpty(h.RawText) ? h.Text : h.RawText;
                HistEditSpeakerBox.Text = h.Speaker;
                HistEditTextBox.Text = h.Text;
            }
            else
            {
                HistDetailRaw.Text = "";
                HistEditSpeakerBox.Text = "";
                HistEditTextBox.Text = "";
            }
        }

        private void HistSaveEdit_Click(object sender, RoutedEventArgs e)
        {
            if (HistoryList.SelectedItem is not HistoryEntry h) return;
            string sp = (HistEditSpeakerBox.Text ?? "").Trim();
            string tx = (HistEditTextBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(tx)) return;
            _history.UpdateLineInMemory(h.Id, sp, tx);
            AppLog.Write($"已更新数据库台词 #{h.Id}");
        }

        private void HistSendToScript_Click(object sender, RoutedEventArgs e)
        {
            if (HistoryList.SelectedItem is not HistoryEntry h) return;
            var g = _games.FirstOrDefault(x => x.Id == h.GameId);
            OpenScriptsPageWithRaw(g, string.IsNullOrEmpty(h.RawText) ? h.Text : h.RawText, h.HookCode, "");
        }



        private void HistClear_Click(object sender, RoutedEventArgs e) => _history.Clear(SelectedHistoryGameId());
        private void HistExport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Text File|*.txt", FileName = $"lunashell_history_{DateTime.Now:yyyyMMdd_HHmm}.txt" };
            if (dlg.ShowDialog(this) == true)
            {
                _history.ExportTxt(dlg.FileName, SelectedHistoryGameId());
                AppLog.Write($"已导出台词到: {dlg.FileName}");
            }
        }

        private void SetChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.FontSize = (int)FontSizeSlider.Value;
            c.LineHeight = Math.Round(LineHeightSlider.Value, 2);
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

        private void FontFamilyBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || FontFamilyBox.SelectedItem == null) return;
            SharedWebViewEnv.Config.FontFamily = FontFamilyBox.SelectedItem.ToString();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontFamilyBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            SharedWebViewEnv.Config.FontFamily = (FontFamilyBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontFamilyBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || !_ready) return;
            e.Handled = true;
            SharedWebViewEnv.Config.FontFamily = (FontFamilyBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontWeightBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (FontWeightBox.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int w))
            {
                SharedWebViewEnv.Config.FontWeight = w;
                SharedWebViewEnv.SaveConfig();
                _onStyleUpdated?.Invoke();
            }
        }

        private void FontColorBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.TextColor = (TextColorBox.Text ?? "").Trim();
            c.StrokeColor = (StrokeColorBox.Text ?? "").Trim();
            c.SpeakerBgColor = (SpeakerBgColorBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void ApplyFontColorPreset(string text, string stroke, string speakerBg)
        {
            bool prev = _ready;
            _ready = false;
            TextColorBox.Text = text;
            StrokeColorBox.Text = stroke;
            SpeakerBgColorBox.Text = speakerBg;
            _ready = prev;
            var c = SharedWebViewEnv.Config;
            c.TextColor = text;
            c.StrokeColor = stroke;
            c.SpeakerBgColor = speakerBg;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontPresetWhite_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#FFFFFF", "#000000", "#3574F0");
        private void FontPresetWarm_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#F7F3E9", "#1B1B1E", "#6B5CE7");
        private void FontPresetYellow_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#FFF3B0", "#141414", "#D97706");

        private void DetectMagpie_Click(object sender, RoutedEventArgs e)
        {
            string found = Win32.DetectMagpiePath();
            if (!string.IsNullOrEmpty(found))
            {
                MagpiePathBox.Text = found;
                SharedWebViewEnv.Config.MagpiePath = found;
                SharedWebViewEnv.SaveConfig();
                AppLog.Write($"已探测到 Magpie.exe: {found}");
            }
            else
            {
                AppLog.Write("未自动探测到 Magpie.exe，请点浏览手动选择");
            }
        }

        private void BrowseMagpie_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择 Magpie.exe", Filter = "Magpie.exe|Magpie.exe|可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true)
            {
                MagpiePathBox.Text = dlg.FileName;
                SharedWebViewEnv.Config.MagpiePath = dlg.FileName;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private void MagpieHotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            e.Handled = true;
            if (e.Key == Key.Back || e.Key == Key.Delete)
            {
                MagpieHotkeyBox.Text = "Win+Shift+A";
                SharedWebViewEnv.Config.MagpieHotkey = "Win+Shift+A";
                SharedWebViewEnv.SaveConfig();
                return;
            }
            string formatted = GlobalHotkeyHelper.FormatKeyEvent(e);
            if (string.IsNullOrEmpty(formatted)) return;
            MagpieHotkeyBox.Text = formatted;
            SharedWebViewEnv.Config.MagpieHotkey = formatted;
            SharedWebViewEnv.SaveConfig();
        }

        private void SaveMagpie_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.MagpiePath = (MagpiePathBox.Text ?? "").Trim();
            c.MagpieHotkey = string.IsNullOrWhiteSpace(MagpieHotkeyBox.Text) ? "Win+Shift+A" : MagpieHotkeyBox.Text.Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存 Magpie 缩放配置");
        }

        private void OptChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.TextShadow = TextShadowBox.IsChecked == true;
            c.Topmost = TopmostBox.IsChecked == true;
            c.AutoHideToolbar = AutoHideBarBox.IsChecked == true;
            c.AutoMinimizeOnLookup = AutoMinBox.IsChecked == true;
            c.AutoExtractSpeaker = AutoExtractSpeakerBox.IsChecked == true;
            c.EnableGlobalHotkeys = GlobalHotkeyBox.IsChecked == true;
            c.ShowWorkbenchOnStart = ShowOnStartBox.IsChecked == true;
            c.TypewriterEnabled = TypewriterBox.IsChecked == true;
            c.TypewriterFade = TypewriterFadeBox.IsChecked == true;
            c.TypewriterIncremental = TypewriterIncBox.IsChecked == true;
            c.AutoAttachLaunchedGame = AutoAttachBox.IsChecked == true;
            c.MagpieKeepOverlayAbove = MagpieKeepAboveBox.IsChecked == true;
            c.AutoScaleWithMagpie = AutoScaleMagpieBox.IsChecked == true;
            c.MagpieRestoreOnBack = MagpieRestoreBackBox.IsChecked == true;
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
                RefreshLeProfilePresets();
                AppLog.Write($"已探测到 LEProc.exe: {found}");
            }
            else
            {
                AppLog.Write("未自动探测到 LEProc.exe，请点浏览手动选择");
            }
        }

        private void BrowseLe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择 LEProc.exe", Filter = "LEProc.exe|LEProc.exe|可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true)
            {
                LeProcBox.Text = dlg.FileName;
                RefreshLeProfilePresets();
            }
        }

        private void SaveLe_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.LeProcPath = (LeProcBox.Text ?? "").Trim();
            c.DefaultLeProfile = (DefaultLeProfileBox.Text ?? "").Trim();
            c.DefaultLaunchTemplate = (DefaultLaunchTplBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            RefreshLeProfilePresets();
            AppLog.Write("已保存 Locale Emulator / 启动器配置");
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
            AppLog.Write("已恢复默认全局快捷键");
        }

        private void SaveCustomUrl_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.CustomSearchUrl = (CustomUrlBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存自定义搜索引擎 URL");
        }

        private void SaveScriptEditor_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.ScriptEditorCmd = (ScriptEditorCmdBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存外部文本脚本编辑器命令");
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
```

## tools/PatchShip/PatchShip.csproj
```xml
<Project Sdk="Microsoft.NET.Sdk">
    <PropertyGroup>
        <OutputType>Exe</OutputType>
        <TargetFramework>net8.0</TargetFramework>
        <Nullable>enable</Nullable>
        <ImplicitUsings>enable</ImplicitUsings>
        <AssemblyName>PatchShip</AssemblyName>
        <PackAsTool>true</PackAsTool>
        <ToolCommandName>pship</ToolCommandName>
        <PackageId>PatchShip</PackageId>
        <Version>1.0.0</Version>
    </PropertyGroup>
</Project>
```

## tools/PatchShip/Program.cs
````csharp
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

try
{
    return Run(args);
}
catch (Exception ex)
{
    WriteLineColor($"[ERROR] {ex.Message}", ConsoleColor.Red);
    return 1;
}

static int Run(string[] args)
{
    var opt = ParseArgs(args);
    if (opt.ShowHelp)
    {
        PrintHelp();
        return 0;
    }

    var (rootCode, rootOut, _) = RunCapture("git", ["rev-parse", "--show-toplevel"]);
    var repoRoot = rootOut.Trim();
    if (rootCode != 0 || string.IsNullOrWhiteSpace(repoRoot))
        throw new InvalidOperationException("当前目录不在 Git 仓库内。");

    // 0. 改动前自动提交保存现场（防止未追踪/脏文件影响回滚或混入本次补丁）
    if (!opt.DryRun && !opt.NoPreCommit)
    {
        AutoCommitBeforePatch(repoRoot);
    }

    // 1. 读取内容（文件 / stdin / 剪贴板）
    string raw = opt.FilePath switch
    {
        "-" => Console.In.ReadToEnd(),
        { Length: > 0 } p => File.ReadAllText(Path.GetFullPath(p), new UTF8Encoding(false)),
        _ => ReadClipboardText()
    };

    var parsed = ParsePayload(raw);

    // 2. 识别模式：Search/Replace 块 vs Unified Diff
    var searchBlocks = ParseSearchReplaceBlocks(parsed.Body);
    bool isSearchReplaceMode = searchBlocks.Count > 0;

    var touchedFiles = isSearchReplaceMode
        ? searchBlocks.Select(b => b.RelativePath).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        : SplitIntoFilePatches(parsed.Body).Select(ExtractTargetPath).Where(p => p != null).Select(p => p!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    if (touchedFiles.Count == 0)
        throw new InvalidOperationException("未能从输入中解析到任何有效改动（既未发现 <<<<<<< SEARCH 块，也未发现 diff --git / --- 头部）。");

    WriteLineColor($"[PatchShip] 模式: {(isSearchReplaceMode ? "Search/Replace 块 (免行号·原子校验)" : "Unified Diff")}", ConsoleColor.Cyan);
    WriteLineColor($"  涉及文件 ({touchedFiles.Count}):", ConsoleColor.DarkGray);
    foreach (var f in touchedFiles) WriteLineColor($"    {f}", ConsoleColor.DarkGray);

    if (!string.IsNullOrWhiteSpace(parsed.Subject))
        WriteLineColor($"  Subject: {parsed.Subject}", ConsoleColor.DarkGray);
    if (!string.IsNullOrWhiteSpace(parsed.Branch))
        WriteLineColor($"  Branch:  {parsed.Branch}", ConsoleColor.DarkGray);

    // 3. 分支预切换
    var (_, curBranchOut, _) = RunCapture("git", ["branch", "--show-current"], repoRoot);
    var curBranch = curBranchOut.Trim();
    string? targetBranch = opt.Branch ?? parsed.Branch;
    if (targetBranch is null && opt.CreatePr && curBranch is "" or "main" or "master")
        targetBranch = $"patch/{DateTime.Now:yyyyMMdd-HHmmss}";

    if (!opt.DryRun && !string.IsNullOrWhiteSpace(targetBranch) && !targetBranch.Equals(curBranch, StringComparison.Ordinal))
    {
        var (swCode, _, _) = RunCapture("git", ["show-ref", "--verify", "--quiet", $"refs/heads/{targetBranch}"], repoRoot);
        var switchArgs = swCode == 0 ? new[] { "switch", targetBranch } : new[] { "switch", "-c", targetBranch };
        if (RunLive("git", switchArgs, repoRoot) != 0)
            throw new InvalidOperationException($"切换分支失败: {targetBranch}");
    }

    var appliedFiles = new List<string>();
    var skippedFiles = new List<string>();
    var failedItems = new List<(string File, string Detail)>();

    if (isSearchReplaceMode)
    {
        // ==================== 模式 A：Search / Replace 锚点块（全量内存预校验，全部通过才落盘） ====================
        var fileGroups = searchBlocks.GroupBy(b => b.RelativePath, StringComparer.OrdinalIgnoreCase);
        var pendingWrites = new List<(string RelPath, string FullPath, string Content, int Applied, int Skipped)>();

        foreach (var group in fileGroups)
        {
            var relPath = group.Key;
            var fullPath = Path.Combine(repoRoot, relPath);

            if (!File.Exists(fullPath))
            {
                failedItems.Add((relPath, "文件不存在"));
                WriteLineColor($"  [FAIL]   {relPath} (文件不存在)", ConsoleColor.Red);
                continue;
            }

            string content = File.ReadAllText(fullPath, new UTF8Encoding(false));
            int appliedCount = 0;
            int skippedCount = 0;
            bool groupFailed = false;
            int blockIdx = 0;

            foreach (var b in group)
            {
                blockIdx++;
                var (success, alreadyApplied, nextContent, reason) = ApplySingleSearchReplace(content, b.SearchText, b.ReplaceText);
                if (success)
                {
                    content = nextContent;
                    appliedCount++;
                }
                else if (alreadyApplied)
                {
                    skippedCount++;
                }
                else
                {
                    groupFailed = true;
                    failedItems.Add((relPath, $"第 {blockIdx} 块: {reason}"));
                    break;
                }
            }

            if (groupFailed)
            {
                WriteLineColor($"  [FAIL]   {relPath}", ConsoleColor.Red);
            }
            else if (appliedCount > 0)
            {
                pendingWrites.Add((relPath, fullPath, content, appliedCount, skippedCount));
                appliedFiles.Add(relPath);
                WriteLineColor($"  [OK]     {relPath} (+{appliedCount} 块 / skip {skippedCount})", ConsoleColor.Green);
            }
            else
            {
                skippedFiles.Add(relPath);
                WriteLineColor($"  [SKIP]   {relPath} (已完全包含目标改动)", ConsoleColor.DarkYellow);
            }
        }

        // 仅当所有文件、所有块都校验成功时才实际写入磁盘
        if (failedItems.Count == 0 && !opt.DryRun)
        {
            foreach (var w in pendingWrites)
                File.WriteAllText(w.FullPath, w.Content, new UTF8Encoding(false));
        }
    }
    else
    {
        // ==================== 模式 B：传统 Unified Diff (容错逐 hunk) ====================
        var filePatches = SplitIntoFilePatches(parsed.Body);
        foreach (var fp in filePatches)
        {
            var path = ExtractTargetPath(fp) ?? "(unknown)";
            var whole = TryApplyDiffChunk(fp, repoRoot, opt.DryRun);

            if (whole.Status == ChunkStatus.Applied)
            {
                appliedFiles.Add(path);
                WriteLineColor($"  [OK]     {path}", ConsoleColor.Green);
                continue;
            }

            if (whole.Status == ChunkStatus.Skipped)
            {
                skippedFiles.Add(path);
                WriteLineColor($"  [SKIP]   {path} (已应用)", ConsoleColor.DarkYellow);
                continue;
            }

            var hunks = SplitFilePatchIntoHunks(fp);
            if (hunks.Count <= 1)
            {
                failedItems.Add((path, whole.Error));
                WriteLineColor($"  [FAIL]   {path}", ConsoleColor.Red);
                continue;
            }

            int hOk = 0, hSkip = 0, hFail = 0;
            foreach (var h in hunks)
            {
                var res = TryApplyDiffChunk(h.Text, repoRoot, opt.DryRun);
                if (res.Status == ChunkStatus.Applied) hOk++;
                else if (res.Status == ChunkStatus.Skipped) hSkip++;
                else { hFail++; failedItems.Add((path, $"{h.Header}: {res.Error}")); }
            }

            if (hOk > 0) appliedFiles.Add(path);
            else if (hSkip > 0 && hFail == 0) skippedFiles.Add(path);

            if (hFail == 0)
                WriteLineColor($"  [OK]     {path} (hunk 级: +{hOk} / skip {hSkip})", ConsoleColor.Green);
            else
                WriteLineColor($"  [PART]   {path} (hunk 级: +{hOk} / skip {hSkip} / fail {hFail})", ConsoleColor.Red);
        }

        // 若 Diff 模式有失败，自动回滚已写入文件，保证工作区干净
        if (failedItems.Count > 0 && !opt.DryRun && appliedFiles.Count > 0)
        {
            AutoRestoreFiles(repoRoot, appliedFiles);
        }
    }

    appliedFiles = appliedFiles.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    skippedFiles = skippedFiles.Except(appliedFiles, StringComparer.OrdinalIgnoreCase).Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    // 4. 失败处理
    if (failedItems.Count > 0)
    {
        Console.WriteLine();
        WriteLineColor($"[FAIL] 有 {failedItems.Count} 处无法匹配（已确保工作区未残余半截改动）：", ConsoleColor.Red);
        foreach (var (file, detail) in failedItems)
        {
            WriteLineColor($"  - {file}: {detail}", ConsoleColor.Yellow);
        }
        return 1;
    }

    if (opt.DryRun)
    {
        WriteLineColor($"\n[OK] Dry-run 通过：应用 {appliedFiles.Count} 个，跳过 {skippedFiles.Count} 个。", ConsoleColor.Green);
        return 0;
    }

    var commitFiles = opt.IncludeSkipped
        ? appliedFiles.Concat(skippedFiles).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        : appliedFiles.ToList();

    if (appliedFiles.Count == 0 && skippedFiles.Count > 0 && !opt.IncludeSkipped)
    {
        WriteLineColor("\n[INFO] 所有改动在本地均已存在，无需写入。", ConsoleColor.DarkYellow);
        var (_, dirtyOut, _) = RunCapture("git", ["status", "--porcelain", "--", .. skippedFiles], repoRoot);
        if (!string.IsNullOrWhiteSpace(dirtyOut))
            WriteLineColor("  提示: 这些文件尚有未提交改动，如需直接提交请加参数 --include-skipped", ConsoleColor.Yellow);
        return 0;
    }

    // 5. 自动构建编译
    if (!opt.NoBuild)
    {
        var sln = Directory.GetFiles(repoRoot, "*.sln", SearchOption.TopDirectoryOnly).FirstOrDefault();
        if (sln is not null)
        {
            WriteLineColor($"\n[Build] dotnet build {Path.GetFileName(sln)} -c {opt.Config}", ConsoleColor.Cyan);
            var buildCode = RunLive("dotnet", ["build", sln, "-c", opt.Config], repoRoot);
            if (buildCode != 0)
            {
                if (appliedFiles.Count > 0)
                {
                    AutoRestoreFiles(repoRoot, appliedFiles);
                    WriteLineColor("\n[FAIL] 编译失败，已自动回滚本次补丁写入，并阻断 commit/push。", ConsoleColor.Red);
                }
                return buildCode;
            }
            WriteLineColor($"[OK] 编译通过 ({opt.Config})。", ConsoleColor.Green);
        }
    }

    // 6. 精确提交
    if (!opt.NoCommit && commitFiles.Count > 0)
    {
        var (_, statusOut, _) = RunCapture("git", ["status", "--porcelain", "--", .. commitFiles], repoRoot);
        if (string.IsNullOrWhiteSpace(statusOut))
        {
            WriteLineColor("[Info] 目标文件相对当前 HEAD 无变动，跳过 commit。", ConsoleColor.DarkYellow);
        }
        else
        {
            var autoMsg = !string.IsNullOrWhiteSpace(parsed.Subject)
                ? parsed.Subject!
                : (commitFiles.Count == 1
                    ? $"chore: update {Path.GetFileName(commitFiles[0])}"
                    : $"chore: update {Path.GetFileName(commitFiles[0])} (+{commitFiles.Count - 1} files)");

            var commitMsg = opt.Message ?? autoMsg;

            if (RunLive("git", ["add", "-A", "--", .. commitFiles], repoRoot) != 0)
                throw new InvalidOperationException("git add 失败。");

            if (RunLive("git", ["commit", "-m", commitMsg, "--", .. commitFiles], repoRoot) != 0)
                throw new InvalidOperationException("git commit 失败。");

            WriteLineColor($"[OK] 已提交 ({commitFiles.Count} 文件): {commitMsg}", ConsoleColor.Green);
        }
    }

    // 7. 推送与拉起 GitHub PR
    if (opt.CreatePr)
    {
        WriteLineColor("\n[Push] git push -u origin HEAD", ConsoleColor.Cyan);
        if (RunLive("git", ["push", "-u", "origin", "HEAD"], repoRoot) != 0)
            throw new InvalidOperationException("git push 失败。");

        var (ghChk, _, _) = RunCapture("gh", ["--version"], repoRoot);
        if (ghChk != 0)
        {
            WriteLineColor("[Warn] 未检测到 GitHub CLI (gh)，跳过创建 PR。", ConsoleColor.Yellow);
            return 0;
        }

        var (viewCode, prOut, _) = RunCapture("gh", ["pr", "view", "--json", "url"], repoRoot);
        if (viewCode == 0)
        {
            WriteLineColor("[PR] 检测到已有 PR，召唤 Copilot 评审 ...", ConsoleColor.Cyan);
            RunLive("gh", ["pr", "edit", "--add-reviewer", "@copilot"], repoRoot);
            if (!string.IsNullOrWhiteSpace(prOut)) Console.WriteLine(prOut.Trim());
        }
        else
        {
            WriteLineColor("[PR] 创建 PR 并请求 Copilot 评审 ...", ConsoleColor.Cyan);
            if (RunLive("gh", ["pr", "create", "--fill", "--reviewer", "@copilot"], repoRoot) != 0)
            {
                RunLive("gh", ["pr", "create", "--fill"], repoRoot);
            }
        }
    }

    WriteLineColor("\n[DONE] 全部完成！", ConsoleColor.Green);
    return 0;
}

static void AutoCommitBeforePatch(string repoRoot)
{
    var (_, statusOut, _) = RunCapture("git", ["status", "--porcelain"], repoRoot);
    if (string.IsNullOrWhiteSpace(statusOut))
        return;

    WriteLineColor("[Pre-Commit] 检测到未提交改动，先自动提交保存现场 ...", ConsoleColor.Yellow);
    if (RunLive("git", ["add", "-A"], repoRoot) != 0)
        throw new InvalidOperationException("Pre-commit git add 失败。");

    var (diffChk, _, _) = RunCapture("git", ["diff", "--cached", "--quiet"], repoRoot);
    if (diffChk != 0)
    {
        var msg = $"chore: pre-patch snapshot ({DateTime.Now:yyyy-MM-dd HH:mm:ss})";
        if (RunLive("git", ["commit", "-m", msg], repoRoot) != 0)
            throw new InvalidOperationException("Pre-commit git commit 失败。");
        WriteLineColor($"[Pre-Commit] 已自动提交: {msg}", ConsoleColor.Green);
    }
}

static void AutoRestoreFiles(string repoRoot, IEnumerable<string> files)
{
    var list = files.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    if (list.Count == 0) return;
    RunCapture("git", ["restore", "--worktree", "--", .. list], repoRoot);
}

static List<SearchReplaceBlock> ParseSearchReplaceBlocks(string text)
{
    var blocks = new List<SearchReplaceBlock>();
    var lines = text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');

    var state = BlockParseState.Idle;
    string? currentFile = null;
    string? bareCandidate = null;
    var searchLines = new List<string>();
    var replaceLines = new List<string>();

    foreach (var line in lines)
    {
        switch (state)
        {
            case BlockParseState.Idle:
            {
                if (Regex.IsMatch(line, @"^<{5,9}\s*SEARCH\s*$"))
                {
                    if (string.IsNullOrWhiteSpace(currentFile) && !string.IsNullOrWhiteSpace(bareCandidate))
                        currentFile = bareCandidate;
                    searchLines.Clear();
                    state = BlockParseState.InSearch;
                    break;
                }

                var fileMatch = Regex.Match(line, @"^(?:FILE:\s*|(?:\*{3}|#{3})\s+)([^\r\n]+)$", RegexOptions.IgnoreCase);
                if (fileMatch.Success)
                {
                    currentFile = CleanPath(fileMatch.Groups[1].Value);
                    bareCandidate = null;
                    break;
                }

                var trimmed = line.Trim();
                if (string.IsNullOrEmpty(trimmed) ||
                    trimmed.StartsWith("Subject:", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith("Branch:", StringComparison.OrdinalIgnoreCase) ||
                    trimmed.StartsWith(">>>>>>>", StringComparison.Ordinal) ||
                    trimmed.StartsWith("=======", StringComparison.Ordinal))
                {
                    bareCandidate = null;
                }
                else
                {
                    bareCandidate = CleanPath(trimmed);
                }
                break;
            }
            case BlockParseState.InSearch:
                if (Regex.IsMatch(line, @"^={5,9}\s*$"))
                {
                    replaceLines.Clear();
                    state = BlockParseState.InReplace;
                }
                else
                {
                    searchLines.Add(line);
                }
                break;

            case BlockParseState.InReplace:
                if (Regex.IsMatch(line, @"^>{5,9}\s*REPLACE\s*$"))
                {
                    if (!string.IsNullOrWhiteSpace(currentFile))
                    {
                        blocks.Add(new SearchReplaceBlock(
                            currentFile,
                            string.Join('\n', searchLines),
                            string.Join('\n', replaceLines)));
                    }
                    bareCandidate = null;
                    state = BlockParseState.Idle;
                }
                else
                {
                    replaceLines.Add(line);
                }
                break;
        }
    }

    return blocks;
}

static string CleanPath(string raw)
{
    var p = raw.Trim().Trim('`', '*', '#', '"');
    if (p.StartsWith("a/") || p.StartsWith("b/")) p = p[2..];
    return p;
}

static (bool Success, bool AlreadyApplied, string NewContent, string Error) ApplySingleSearchReplace(
    string source, string search, string replace)
{
    string normSource = source.Replace("\r\n", "\n");
    string normSearch = search.Replace("\r\n", "\n");
    string normReplace = replace.Replace("\r\n", "\n");

    int idx = normSource.IndexOf(normSearch, StringComparison.Ordinal);
    if (idx >= 0)
    {
        var result = normSource.Substring(0, idx) + normReplace + normSource.Substring(idx + normSearch.Length);
        return (true, false, RestoreLineEndings(result, source), "");
    }

    if (normSource.Contains(normReplace.Trim(), StringComparison.Ordinal))
    {
        return (false, true, source, "Already applied");
    }

    var (fFound, fIdx, fLen) = FindFuzzyMatch(normSource, normSearch);
    if (fFound)
    {
        var result = normSource.Substring(0, fIdx) + normReplace + normSource.Substring(fIdx + fLen);
        return (true, false, RestoreLineEndings(result, source), "");
    }

    return (false, false, source, "未在目标文件中找到 SEARCH 指定的代码片段");
}

static (bool Found, int Index, int Length) FindFuzzyMatch(string source, string search)
{
    var sLines = search.Split('\n').Select(l => l.TrimEnd()).ToArray();
    if (sLines.Length == 0 || string.IsNullOrWhiteSpace(search)) return (false, -1, 0);

    var srcLines = source.Split('\n');
    var srcTrimmed = srcLines.Select(l => l.TrimEnd()).ToArray();

    for (int i = 0; i <= srcTrimmed.Length - sLines.Length; i++)
    {
        bool match = true;
        for (int j = 0; j < sLines.Length; j++)
        {
            if (!string.Equals(srcTrimmed[i + j], sLines[j], StringComparison.Ordinal))
            {
                match = false;
                break;
            }
        }

        if (match)
        {
            int charIndex = 0;
            for (int k = 0; k < i; k++) charIndex += srcLines[k].Length + 1;
            int length = 0;
            for (int k = 0; k < sLines.Length; k++)
            {
                length += srcLines[i + k].Length;
                if (k < sLines.Length - 1) length += 1;
            }
            return (true, charIndex, length);
        }
    }

    return (false, -1, 0);
}

static string RestoreLineEndings(string text, string sample)
{
    bool usesCrLf = sample.Contains("\r\n");
    return usesCrLf ? text.Replace("\r\n", "\n").Replace("\n", "\r\n") : text.Replace("\r\n", "\n");
}

static PatchPayload ParsePayload(string raw)
{
    if (string.IsNullOrWhiteSpace(raw))
        throw new InvalidOperationException("剪贴板或输入为空。");

    var lines = raw.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n')
        .Where(l => !l.StartsWith("```", StringComparison.Ordinal))
        .ToArray();

    string? subject = null;
    string? branch = null;
    int bodyStart = 0;

    for (int i = 0; i < lines.Length; i++)
    {
        var line = lines[i];
        if (line.StartsWith("diff --git ", StringComparison.Ordinal) ||
            line.StartsWith("--- ", StringComparison.Ordinal) ||
            line.Contains("<<<<<<< SEARCH", StringComparison.Ordinal) ||
            line.StartsWith("FILE:", StringComparison.OrdinalIgnoreCase))
        {
            bodyStart = i;
            break;
        }

        var sm = Regex.Match(line, @"^Subject:\s*(?:\[PATCH[^\]]*\]\s*)?(.+)$", RegexOptions.IgnoreCase);
        if (sm.Success && subject is null) subject = sm.Groups[1].Value.Trim();

        var bm = Regex.Match(line, @"^Branch:\s*(.+)$", RegexOptions.IgnoreCase);
        if (bm.Success && branch is null) branch = bm.Groups[1].Value.Trim();
    }

    var body = string.Join('\n', lines[bodyStart..]).TrimEnd('\n') + "\n";
    return new PatchPayload(subject, branch, body);
}

static List<string> SplitIntoFilePatches(string patchText)
{
    var lines = patchText.TrimEnd('\n').Split('\n');
    bool hasDiffGit = lines.Any(l => l.StartsWith("diff --git ", StringComparison.Ordinal));
    var blocks = new List<List<string>>();
    List<string>? current = null;

    for (int i = 0; i < lines.Length; i++)
    {
        bool isStart = hasDiffGit
            ? lines[i].StartsWith("diff --git ", StringComparison.Ordinal)
            : (lines[i].StartsWith("--- ", StringComparison.Ordinal) && i + 1 < lines.Length && lines[i + 1].StartsWith("+++ ", StringComparison.Ordinal));

        if (isStart)
        {
            if (current is { Count: > 0 }) blocks.Add(current);
            current = new List<string>();
        }
        current?.Add(lines[i]);
    }
    if (current is { Count: > 0 }) blocks.Add(current);

    return blocks.Select(b => string.Join('\n', b).TrimEnd('\n') + "\n")
        .Where(b => b.Contains("\n@@ ", StringComparison.Ordinal)).ToList();
}

static List<(string Header, string Text)> SplitFilePatchIntoHunks(string filePatch)
{
    var lines = filePatch.TrimEnd('\n').Split('\n');
    int firstHunk = Array.FindIndex(lines, l => l.StartsWith("@@ ", StringComparison.Ordinal));
    if (firstHunk < 0) return new List<(string, string)>();

    var header = string.Join('\n', lines[..firstHunk]);
    var hunks = new List<(string, string)>();
    List<string>? cur = null;

    for (int i = firstHunk; i < lines.Length; i++)
    {
        if (lines[i].StartsWith("@@ ", StringComparison.Ordinal))
        {
            if (cur is { Count: > 0 })
                hunks.Add((cur[0], header + "\n" + string.Join('\n', cur) + "\n"));
            cur = new List<string>();
        }
        cur?.Add(lines[i]);
    }
    if (cur is { Count: > 0 })
        hunks.Add((cur[0], header + "\n" + string.Join('\n', cur) + "\n"));

    return hunks;
}

static string? ExtractTargetPath(string filePatch)
{
    var lines = filePatch.Split('\n');
    foreach (var l in lines)
    {
        if (l.StartsWith("+++ ", StringComparison.Ordinal) && !l.StartsWith("+++ /dev/null", StringComparison.Ordinal))
            return StripPrefix(l[4..]);
    }
    return null;
}

static string StripPrefix(string raw)
{
    var p = raw.Trim().Trim('"');
    return (p.StartsWith("a/") || p.StartsWith("b/")) ? p[2..] : p;
}

static ChunkApplyResult TryApplyDiffChunk(string chunkText, string repoRoot, bool dryRun)
{
    var tmp = Path.Combine(Path.GetTempPath(), $"pship_{Guid.NewGuid():N}.patch");
    try
    {
        File.WriteAllText(tmp, chunkText, new UTF8Encoding(false));
        string[] baseFlags = ["--recount", "--ignore-whitespace", "--whitespace=nowarn"];
        string[] c1Flags = ["--recount", "--ignore-whitespace", "--whitespace=nowarn", "-C1"];

        var (okChk, _, okErr) = RunCapture("git", ["apply", "--check", .. baseFlags, tmp], repoRoot);
        if (okChk == 0)
        {
            if (!dryRun) RunCapture("git", ["apply", .. baseFlags, tmp], repoRoot);
            return new ChunkApplyResult(ChunkStatus.Applied, false, "");
        }

        var (revChk, _, _) = RunCapture("git", ["apply", "-R", "--check", .. baseFlags, tmp], repoRoot);
        if (revChk == 0) return new ChunkApplyResult(ChunkStatus.Skipped, false, "");

        var (c1Chk, _, c1Err) = RunCapture("git", ["apply", "--check", .. c1Flags, tmp], repoRoot);
        if (c1Chk == 0)
        {
            if (!dryRun) RunCapture("git", ["apply", .. c1Flags, tmp], repoRoot);
            return new ChunkApplyResult(ChunkStatus.Applied, true, "");
        }

        return new ChunkApplyResult(ChunkStatus.Failed, false, string.IsNullOrWhiteSpace(c1Err) ? okErr.Trim() : c1Err.Trim());
    }
    finally
    {
        try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
    }
}

static string ReadClipboardText()
{
    if (!OperatingSystem.IsWindows())
        throw new PlatformNotSupportedException("非 Windows 环境请传 -f 或 stdin。");

    for (int i = 0; i < 4; i++)
    {
        if (Win32Clipboard.OpenClipboard(IntPtr.Zero))
        {
            try
            {
                var handle = Win32Clipboard.GetClipboardData(Win32Clipboard.CF_UNICODETEXT);
                if (handle == IntPtr.Zero) return "";
                var ptr = Win32Clipboard.GlobalLock(handle);
                if (ptr == IntPtr.Zero) return "";
                try { return Marshal.PtrToStringUni(ptr) ?? ""; }
                finally { Win32Clipboard.GlobalUnlock(handle); }
            }
            finally { Win32Clipboard.CloseClipboard(); }
        }
        Thread.Sleep(30);
    }
    throw new InvalidOperationException("无法读取剪贴板。");
}

static int RunLive(string exe, IEnumerable<string> arguments, string? workDir = null)
{
    var psi = new ProcessStartInfo(exe) { WorkingDirectory = workDir ?? Environment.CurrentDirectory, UseShellExecute = false };
    foreach (var a in arguments) psi.ArgumentList.Add(a);
    using var p = Process.Start(psi) ?? throw new InvalidOperationException($"无法启动 {exe}");
    p.WaitForExit();
    return p.ExitCode;
}

static (int ExitCode, string StdOut, string StdErr) RunCapture(string exe, IEnumerable<string> arguments, string? workDir = null)
{
    var psi = new ProcessStartInfo(exe)
    {
        WorkingDirectory = workDir ?? Environment.CurrentDirectory,
        UseShellExecute = false,
        RedirectStandardOutput = true,
        RedirectStandardError = true,
        StandardOutputEncoding = Encoding.UTF8,
        StandardErrorEncoding = Encoding.UTF8
    };
    foreach (var a in arguments) psi.ArgumentList.Add(a);
    using var p = Process.Start(psi) ?? throw new InvalidOperationException($"无法启动 {exe}");
    var outTask = p.StandardOutput.ReadToEndAsync();
    var errTask = p.StandardError.ReadToEndAsync();
    p.WaitForExit();
    return (p.ExitCode, outTask.GetAwaiter().GetResult(), errTask.GetAwaiter().GetResult());
}

static void WriteLineColor(string text, ConsoleColor color)
{
    var old = Console.ForegroundColor;
    Console.ForegroundColor = color;
    Console.WriteLine(text);
    Console.ForegroundColor = old;
}

static Options ParseArgs(string[] args)
{
    var o = new Options();
    for (int i = 0; i < args.Length; i++)
    {
        switch (args[i])
        {
            case "-h" or "--help": o.ShowHelp = true; break;
            case "-f" or "--file": o.FilePath = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -f 参数"); break;
            case "-m" or "--message": o.Message = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -m 参数"); break;
            case "-b" or "--branch": o.Branch = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -b 参数"); break;
            case "-c" or "--config": o.Config = i + 1 < args.Length ? args[++i] : throw new ArgumentException("缺少 -c 参数"); break;
            case "-p" or "--pr": o.CreatePr = true; break;
            case "--dry-run": o.DryRun = true; break;
            case "--no-build": o.NoBuild = true; break;
            case "--no-commit": o.NoCommit = true; break;
            case "--no-pre-commit": o.NoPreCommit = true; break;
            case "--include-skipped": o.IncludeSkipped = true; break;
            default: throw new ArgumentException($"未知参数: {args[i]}");
        }
    }
    return o;
}

static void PrintHelp()
{
    Console.WriteLine("""
        PatchShip (pship) v4 - 改前自动提交保存现场 + 双引擎(原子校验/回滚) -> 编译 -> 提交 -> PR

        用法:
          pship                      改前自动提交脏文件 -> 剪贴板补丁 -> 编译 -> 提交
          pship -p                   同上，并推送到远程分支 + 创建 GitHub PR 叫 @copilot 评审
          pship --dry-run            仅模拟匹配，不改动文件
          pship --no-pre-commit      跳过改动前的自动快照提交
          pship --include-skipped    把已包含改动的文件也一并纳入本次 commit/push
          pship -m "msg"             覆盖提交信息
          pship -b branch            指定分支
        """);
}

// ==========================================
// 所有类型声明统一置于文件最末尾
// ==========================================

enum BlockParseState { Idle, InSearch, InReplace }
enum ChunkStatus { Applied, Skipped, Failed }
sealed record ChunkApplyResult(ChunkStatus Status, bool ReducedContext, string Error);
sealed record PatchPayload(string? Subject, string? Branch, string Body);
sealed record SearchReplaceBlock(string RelativePath, string SearchText, string ReplaceText);

sealed class Options
{
    public string? FilePath;
    public string? Message;
    public string? Branch;
    public string Config = "Debug";
    public bool DryRun;
    public bool NoBuild;
    public bool NoCommit;
    public bool NoPreCommit;
    public bool CreatePr;
    public bool IncludeSkipped;
    public bool ShowHelp;
}

static class Win32Clipboard
{
    public const uint CF_UNICODETEXT = 13;
    [DllImport("user32.dll", SetLastError = true)] public static extern bool OpenClipboard(IntPtr hWndNewOwner);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool CloseClipboard();
    [DllImport("user32.dll", SetLastError = true)] public static extern IntPtr GetClipboardData(uint uFormat);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr GlobalLock(IntPtr hMem);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool GlobalUnlock(IntPtr hMem);
}
````

