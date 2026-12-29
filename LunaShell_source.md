# Project Source Export: LunaShell
Generated: 2026-12-29 16:48:28
Files: 74

## File Index
- LunaHookBridge32/LunaHookBridge32.csproj (19 lines)
- LunaHookBridge32/Program.cs (47 lines)
- LunaShell.slnx (4 lines)
- LunaShell/app.manifest (9 lines)
- LunaShell/App.xaml (12 lines)
- LunaShell/App.xaml.cs (55 lines)
- LunaShell/AppAudioRouter.cs (38 lines)
- LunaShell/AppConfig.cs (119 lines)
- LunaShell/AppLog.cs (71 lines)
- LunaShell/AudioSplicer.cs (168 lines)
- LunaShell/BleepDetector.cs (211 lines)
- LunaShell/CableDspEngine.cs (154 lines)
- LunaShell/CommandPaletteWindow.xaml (44 lines)
- LunaShell/CommandPaletteWindow.xaml.cs (111 lines)
- LunaShell/DictBrowserWindow.Commands.cs (164 lines)
- LunaShell/DictBrowserWindow.xaml (96 lines)
- LunaShell/DictBrowserWindow.xaml.cs (459 lines)
- LunaShell/GameAudioCapture.cs (281 lines)
- LunaShell/GameDb.cs (173 lines)
- LunaShell/GameLauncher.cs (200 lines)
- LunaShell/GameModels.cs (109 lines)
- LunaShell/GlobalHotkeyHelper.cs (297 lines)
- LunaShell/HistoryStore.cs (183 lines)
- LunaShell/HookManager.cs (181 lines)
- LunaShell/HookThreadItem.cs (46 lines)
- LunaShell/JapaneseTokenizer.cs (401 lines)
- LunaShell/JetBrainsTheme.xaml (593 lines)
- LunaShell/LineDb.cs (139 lines)
- LunaShell/LineDeduper.cs (450 lines)
- LunaShell/LunaBridge32Client.cs (69 lines)
- LunaShell/LunaHookNative.cs (112 lines)
- LunaShell/LunaShell.csproj (44 lines)
- LunaShell/MagpieInterop.cs (140 lines)
- LunaShell/NasalInpainter.cs (151 lines)
- LunaShell/NativeInjector.cs (100 lines)
- LunaShell/NativeMethods.json (4 lines)
- LunaShell/OverlayDefaultAnim.cs (103 lines)
- LunaShell/OverlayHtmlTemplate.cs (249 lines)
- LunaShell/OverlayWindow.Anim.cs (637 lines)
- LunaShell/OverlayWindow.Hotkeys.cs (236 lines)
- LunaShell/OverlayWindow.Magpie.cs (152 lines)
- LunaShell/OverlayWindow.Messages.cs (324 lines)
- LunaShell/OverlayWindow.xaml (159 lines)
- LunaShell/OverlayWindow.xaml.cs (212 lines)
- LunaShell/RealtimeBeepGuard.cs (178 lines)
- LunaShell/RealtimeCablePassthrough.cs (291 lines)
- LunaShell/SharedWebViewEnv.cs (431 lines)
- LunaShell/TextScriptEngine.cs (335 lines)
- LunaShell/TextScriptModels.cs (253 lines)
- LunaShell/TextScriptSandbox.cs (115 lines)
- LunaShell/TrayIconHelper.cs (95 lines)
- LunaShell/VndbClient.cs (126 lines)
- LunaShell/VndbSearchWindow.xaml (74 lines)
- LunaShell/VndbSearchWindow.xaml.cs (90 lines)
- LunaShell/VoiceModels.cs (72 lines)
- LunaShell/VoiceUnbleepPipeline.cs (98 lines)
- LunaShell/WebBrowserWindow.xaml (100 lines)
- LunaShell/WebBrowserWindow.xaml.cs (675 lines)
- LunaShell/WebContentFilter.cs (371 lines)
- LunaShell/Win32.cs (155 lines)
- LunaShell/WorkbenchWindow.Appearance.cs (151 lines)
- LunaShell/WorkbenchWindow.Cable.cs (77 lines)
- LunaShell/WorkbenchWindow.Commands.cs (60 lines)
- LunaShell/WorkbenchWindow.GameDetail.cs (216 lines)
- LunaShell/WorkbenchWindow.Games.cs (178 lines)
- LunaShell/WorkbenchWindow.History.cs (151 lines)
- LunaShell/WorkbenchWindow.Hook.cs (257 lines)
- LunaShell/WorkbenchWindow.Scripts.cs (248 lines)
- LunaShell/WorkbenchWindow.Settings.cs (159 lines)
- LunaShell/WorkbenchWindow.ToolSettings.cs (297 lines)
- LunaShell/WorkbenchWindow.Vndb.cs (91 lines)
- LunaShell/WorkbenchWindow.Voice.cs (259 lines)
- LunaShell/WorkbenchWindow.xaml (923 lines)
- LunaShell/WorkbenchWindow.xaml.cs (209 lines)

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
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
  </PropertyGroup>
  <ItemGroup>
    <AdditionalFiles Include="NativeMethods.txt" />
    <AdditionalFiles Include="..\LunaShell\NativeMethods.json" Link="NativeMethods.json" />
    <PackageReference Include="Microsoft.Windows.CsWin32" Version="0.3.382" PrivateAssets="all" />
    <Compile Remove="LunaHookNative.cs;NativeInjector.cs" />
    <Compile Include="..\LunaShell\LunaHookNative.cs" Link="LunaHookNative.cs" />
    <Compile Include="..\LunaShell\NativeInjector.cs" Link="NativeInjector.cs" />
  </ItemGroup>
</Project>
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
using System.Threading.Tasks;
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
                AppLog.Write($"[UI未捕获异常] {e.Exception}");
                MessageBox.Show(e.Exception.ToString(), "LunaShell 错误", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                AppLog.Write($"[后台致命异常 IsTerminating={e.IsTerminating}] {e.ExceptionObject}");
                if (e.IsTerminating) AppLog.Flush();
            };
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                AppLog.Write($"[后台Task未观察异常] {e.Exception}");
                e.SetObserved();
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            _mutex = new Mutex(true, "LunaShell_SingleInstance_Mutex", out bool isNew);
            if (!isNew)
            {
                try { _mutex.Dispose(); } catch { }
                _mutex = null;
                MessageBox.Show("LunaShell 已经在运行了，请在右下角系统托盘查看。", "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { _mutex?.ReleaseMutex(); } catch { }
            try { _mutex?.Dispose(); } catch { }
            _mutex = null;
            base.OnExit(e);
            AppLog.Flush();
        }
    }
}
```

## LunaShell/AppAudioRouter.cs
```csharp
using System;
using NAudio.CoreAudioApi;

namespace LunaShell
{
    internal static class AppAudioRouter
    {
        public static bool TryGetVbCableDevices(out string cableInputRenderId, out string cableOutputCaptureId)
        {
            cableInputRenderId = "";
            cableOutputCaptureId = "";
            try
            {
                using var en = new MMDeviceEnumerator();
                foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                {
                    using (d)
                    {
                        if (string.IsNullOrEmpty(cableInputRenderId) &&
                            d.FriendlyName.IndexOf("CABLE Input", StringComparison.OrdinalIgnoreCase) >= 0)
                            cableInputRenderId = d.ID;
                    }
                }
                foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
                {
                    using (d)
                    {
                        if (string.IsNullOrEmpty(cableOutputCaptureId) &&
                            d.FriendlyName.IndexOf("CABLE Output", StringComparison.OrdinalIgnoreCase) >= 0)
                            cableOutputCaptureId = d.ID;
                    }
                }
            }
            catch { }
            return !string.IsNullOrEmpty(cableInputRenderId) && !string.IsNullOrEmpty(cableOutputCaptureId);
        }
    }
}
```

## LunaShell/AppConfig.cs
```csharp
using System.Collections.Generic;

namespace LunaShell
{
    public class AppConfig
    {
        public string YomitanDir { get; set; } = "";
        public string YomitanId { get; set; } = "";
        public string DefaultEngine { get; set; } = "google";
        public string CustomSearchUrl { get; set; } = "https://www.google.co.jp/search?q={q}&udm=14";
        public string WebViewDataDir { get; set; } = "";
        public int Codepage { get; set; } = 932;
        public int FlushDelay { get; set; } = 80;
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
        public bool SudachiEnabled { get; set; } = true;
        public bool OverlayClickLookup { get; set; } = true;
        public bool OverlayWordSpacing { get; set; } = false;
        public bool OverlayShowFurigana { get; set; } = false;
        public double RubyFontScale { get; set; } = 0.42;
        public double WordSpacingEm { get; set; } = 0.25;
        public string SudachiDictPath { get; set; } = "";
        public bool EnableDbDedup { get; set; } = true;
        public int DbDedupWindow { get; set; } = 500;
        public string MagpiePath { get; set; } = "";
        public string MagpieHotkey { get; set; } = "Win+Shift+A";
        public bool AutoScaleWithMagpie { get; set; } = false;
        public bool MagpieKeepOverlayAbove { get; set; } = true;
        public bool MagpieRestoreOnBack { get; set; } = true;
        public bool Topmost { get; set; } = true;
        public bool AutoHideToolbar { get; set; } = false;
        public bool AutoMinimizeOnLookup { get; set; } = true;
        public bool AutoWebSearchOnLookup { get; set; } = false;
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
        public double DictWidth { get; set; } = 1040;
        public double DictHeight { get; set; } = 640;
        public double DictSplitWidth { get; set; } = 420;
        public double DictLeft { get; set; } = double.NaN;
        public double DictTop { get; set; } = double.NaN;
        public double BrowserWidth { get; set; } = 0;
        public double BrowserHeight { get; set; } = 0;
        public bool BrowserMaximized { get; set; } = false;
        public string BrowserSearchEngine { get; set; } = "google";
        public bool WebBlockAdsAndAi { get; set; } = true;
        public string WebBlockedDomains { get; set; } = WebContentFilter.DefaultBlockedDomains;
        public double WorkbenchWidth { get; set; } = 1120;
        public double WorkbenchHeight { get; set; } = 700;
        public int ConfigVersion { get; set; } = 0;
        public int GameCardHeight { get; set; } = 220;
        public bool VoiceRepairEnabled { get; set; } = true;
        public bool VoiceAutoCaptureOnTrigger { get; set; } = true;
        public bool VoiceAutoPlayRepaired { get; set; } = true;
        public string VoiceWatchDir { get; set; } = "";
        public int VoiceMaskPaddingMs { get; set; } = 25;
        public bool CableAlwaysGuard { get; set; } = false;
        public string CableInputDeviceId { get; set; } = "";
        public string CableOutputDeviceId { get; set; } = "";
        public string VoiceTriggerPatterns { get; set; } = VoiceTriggerMatcher.DefaultPatterns;
        public string VoiceRestoreMap { get; set; } = VoiceTriggerMatcher.DefaultRestoreMap;
        public Dictionary<string, string> ExtensionDirs { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, string> ExtensionPages { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, List<string>> SavedHooksByExe { get; set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, List<string>> SavedNameHooksByExe { get; set; } = new Dictionary<string, List<string>>();
        public Dictionary<string, string> Hotkeys { get; set; } = new Dictionary<string, string>();

        public static Dictionary<string, string> CreateDefaultHotkeys() => new Dictionary<string, string>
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
            ["screenshot"] = "",
            ["latest_line"] = "Alt+Shift+Home",
            ["lookup_current"] = "Alt+Shift+L",
            ["copy_full_line"] = "",
            ["reprocess_line"] = "",
            ["edit_game_script"] = "",
            ["open_games"] = "",
            ["open_history"] = "",
            ["toggle_topmost"] = "",
            ["font_up"] = "",
            ["font_down"] = "",
            ["toggle_typewriter"] = "",
            ["clear_overlay"] = "",
            ["toggle_magpie"] = "Alt+Shift+A"
        };
    }
}
```

## LunaShell/AppLog.cs
```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Serilog;
using Serilog.Core;

namespace LunaShell
{
    public static class AppLog
    {
        private static readonly object _lock = new object();
        private static readonly object _fileLock = new object();
        private static readonly List<string> _lines = new List<string>();
        private static readonly string _logDir = Path.Combine(AppContext.BaseDirectory, "logs");
        private static Logger _fileLogger;

        public static event Action<string> OnLine;

        static AppLog()
        {
            try
            {
                Directory.CreateDirectory(_logDir);
                _fileLogger = new LoggerConfiguration()
                    .WriteTo.File(
                        Path.Combine(_logDir, "lunashell-.log"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 7,
                        fileSizeLimitBytes: 10 * 1024 * 1024,
                        rollOnFileSizeLimit: true,
                        buffered: false,
                        encoding: new UTF8Encoding(false),
                        outputTemplate: "{Message:lj}{NewLine}")
                    .CreateLogger();
            }
            catch { }
        }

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
            }
            lock (_fileLock)
            {
                try { _fileLogger?.Information("{Line}", line); } catch { }
            }
            OnLine?.Invoke(line);
        }

        public static void Flush()
        {
            Logger logger;
            lock (_fileLock)
            {
                logger = _fileLogger;
                _fileLogger = null;
            }
            try { logger?.Dispose(); } catch { }
        }
    }
}
```

## LunaShell/AudioSplicer.cs
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Dsp;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LunaShell
{
    internal sealed class FloatArraySampleProvider : ISampleProvider
    {
        private readonly float[] _data;
        private int _pos;
        public WaveFormat WaveFormat { get; }

        public FloatArraySampleProvider(float[] data, int sampleRate)
        {
            _data = data;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
        }

        public int Read(float[] buffer, int offset, int count)
        {
            int avail = Math.Min(count, _data.Length - _pos);
            if (avail <= 0) return 0;
            Array.Copy(_data, _pos, buffer, offset, avail);
            _pos += avail;
            return avail;
        }
    }

    public static class AudioSplicer
    {
        private static readonly object _playLock = new object();
        private static CancellationTokenSource _playCts;

        public static bool TryNotchFilter(float[] mono, int sampleRate, List<CensoredSpan> spans, out float[] filtered, out List<CensoredSpan> remainingSpans)
        {
            filtered = (float[])mono.Clone();
            remainingSpans = new List<CensoredSpan>();
            bool anyAdditiveRecovered = false;

            foreach (var sp in spans)
            {
                if (sp.IsPureMute || sp.DominantFreqHz <= 0)
                {
                    remainingSpans.Add(sp);
                    continue;
                }
                int sIdx = Math.Clamp((int)((sp.StartMs - 10) / 1000.0 * sampleRate), 0, filtered.Length);
                int eIdx = Math.Clamp((int)((sp.EndMs + 10) / 1000.0 * sampleRate), sIdx, filtered.Length);
                if (eIdx - sIdx < 64)
                {
                    remainingSpans.Add(sp);
                    continue;
                }

                var notch1 = BiQuadFilter.NotchFilter(sampleRate, sp.DominantFreqHz, 8f);
                var notch2 = sp.DominantFreqHz * 2f < sampleRate * 0.48f
                    ? BiQuadFilter.NotchFilter(sampleRate, sp.DominantFreqHz * 2f, 10f)
                    : null;

                double spanSq = 0;
                for (int i = sIdx; i < eIdx; i++)
                {
                    float v = notch1.Transform(filtered[i]);
                    if (notch2 != null) v = notch2.Transform(v);
                    filtered[i] = v;
                    spanSq += v * v;
                }
                double spanRms = Math.Sqrt(spanSq / (eIdx - sIdx));
                double neighborRms = ComputeNeighborRms(mono, sampleRate, sIdx, eIdx);
                if (neighborRms > 0.008 && spanRms > neighborRms * 0.25)
                    anyAdditiveRecovered = true;
                else
                    remainingSpans.Add(sp);
            }
            return anyAdditiveRecovered;
        }

        public static float[] ResampleMono(float[] src, int srcRate, int dstRate)
        {
            if (srcRate == dstRate || src.Length == 0) return src;
            var resampler = new WdlResamplingSampleProvider(new FloatArraySampleProvider(src, srcRate), dstRate);
            int est = (int)Math.Ceiling((double)src.Length * dstRate / srcRate) + 64;
            var outList = new List<float>(est);
            float[] buf = new float[4096];
            int n;
            while ((n = resampler.Read(buf, 0, buf.Length)) > 0)
                for (int i = 0; i < n; i++) outList.Add(buf[i]);
            return outList.ToArray();
        }

        public static void SpliceSegmentWithCrossfade(float[] target, float[] patchSegment, int sampleRate, double startMs, double endMs, int fadeMs = 15)
        {
            if (patchSegment == null || patchSegment.Length == 0) return;
            int startIdx = Math.Clamp((int)(startMs / 1000.0 * sampleRate), 0, target.Length);
            int endIdx = Math.Clamp((int)(endMs / 1000.0 * sampleRate), startIdx, target.Length);
            int spanLen = endIdx - startIdx;
            if (spanLen <= 0) return;

            double targetRms = ComputeNeighborRms(target, sampleRate, startIdx, endIdx);
            double patchSq = 0;
            for (int i = 0; i < patchSegment.Length; i++) patchSq += patchSegment[i] * patchSegment[i];
            double patchRms = Math.Sqrt(patchSq / patchSegment.Length);
            float gain = (patchRms > 1e-4 && targetRms > 1e-4) ? Math.Clamp((float)(targetRms / patchRms), 0.25f, 3.0f) : 1.0f;

            int fade = Math.Min((int)(fadeMs / 1000.0 * sampleRate), spanLen / 3);
            for (int k = 0; k < spanLen; k++)
            {
                double srcPos = (double)k * (patchSegment.Length - 1) / Math.Max(1, spanLen - 1);
                int idx0 = Math.Clamp((int)srcPos, 0, patchSegment.Length - 1);
                int idx1 = Math.Min(idx0 + 1, patchSegment.Length - 1);
                float frac = (float)(srcPos - idx0);
                float p = (patchSegment[idx0] * (1f - frac) + patchSegment[idx1] * frac) * gain;

                float alpha = 1f;
                if (fade > 0 && k < fade)
                    alpha = 0.5f * (1f - MathF.Cos(MathF.PI * k / fade));
                else if (fade > 0 && k >= spanLen - fade)
                    alpha = 0.5f * (1f - MathF.Cos(MathF.PI * (spanLen - 1 - k) / fade));

                target[startIdx + k] = target[startIdx + k] * (1f - alpha) + p * alpha;
            }
        }

        private static double ComputeNeighborRms(float[] mono, int sampleRate, int sIdx, int eIdx)
        {
            int win = (int)(0.08 * sampleRate);
            double sum = 0; int cnt = 0;
            for (int i = Math.Max(0, sIdx - win); i < sIdx; i++) { sum += mono[i] * mono[i]; cnt++; }
            for (int i = eIdx; i < Math.Min(mono.Length, eIdx + win); i++) { sum += mono[i] * mono[i]; cnt++; }
            return cnt > 0 ? Math.Sqrt(sum / cnt) : 0;
        }

        public static void WriteWav16(string path, float[] mono, int sampleRate)
        {
            using var writer = new WaveFileWriter(path, new WaveFormat(sampleRate, 16, 1));
            writer.WriteSamples(mono, 0, mono.Length);
        }

        public static void PlayWavAsync(string path)
        {
            CancellationToken ct;
            lock (_playLock)
            {
                try { _playCts?.Cancel(); _playCts?.Dispose(); } catch { }
                _playCts = new CancellationTokenSource();
                ct = _playCts.Token;
            }
            Task.Run(async () =>
            {
                try
                {
                    using var reader = new AudioFileReader(path);
                    using var wo = new WaveOutEvent();
                    wo.Init(reader);
                    wo.Play();
                    while (wo.PlaybackState == PlaybackState.Playing && !ct.IsCancellationRequested)
                        await Task.Delay(40, ct);
                    if (ct.IsCancellationRequested) wo.Stop();
                }
                catch { }
            });
        }
    }
}
```

## LunaShell/BleepDetector.cs
```csharp
using System;
using System.Collections.Generic;
using NAudio.Vorbis;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NWaves.Transforms;
using NWaves.Windows;

namespace LunaShell
{
    public static class BleepDetector
    {
        public static (float[] mono, int sampleRate) LoadMonoSamples(string audioPath)
        {
            WaveStream stream = audioPath.EndsWith(".ogg", StringComparison.OrdinalIgnoreCase)
                ? new VorbisWaveReader(audioPath)
                : new AudioFileReader(audioPath);
            using (stream)
            {
                ISampleProvider sp = (ISampleProvider)stream;
                int sr = sp.WaveFormat.SampleRate;
                int ch = sp.WaveFormat.Channels;
                if (ch == 2)
                    sp = new StereoToMonoSampleProvider(sp) { LeftVolume = 0.5f, RightVolume = 0.5f };

                var list = new List<float>(sr * 4);
                int readCh = ch == 2 ? 1 : ch;
                float[] buf = new float[sr * readCh];
                int read;
                while ((read = sp.Read(buf, 0, buf.Length)) > 0)
                {
                    if (readCh == 1)
                    {
                        for (int i = 0; i < read; i++) list.Add(buf[i]);
                    }
                    else
                    {
                        for (int i = 0; i < read; i += readCh)
                        {
                            float sum = 0;
                            for (int c = 0; c < readCh; c++) sum += buf[i + c];
                            list.Add(sum / readCh);
                        }
                    }
                }
                return (list.ToArray(), sr);
            }
        }

        public static List<CensoredSpan> Detect(float[] mono, int sampleRate, out string diagnostics, float minFreq = 350f, float maxFreq = 4200f)
        {
            const int fftSize = 2048;
            const int hopSize = 256;
            diagnostics = "";
            if (mono == null || mono.Length < fftSize) return new List<CensoredSpan>();

            var rfft = new RealFft(fftSize);
            var hann = Window.OfType(WindowType.Hann, fftSize);
            var frame = new float[fftSize];
            var spectrum = new float[fftSize];
            double hopMs = (double)hopSize / sampleRate * 1000.0;
            double totalMs = mono.Length * 1000.0 / sampleRate;

            var frameRms = new List<(double tMs, double rms)>();
            var frameSpec = new List<(double tMs, double rms, float freq, double ratio)>();
            double maxRms = 0, bestRatio = 0;
            float bestFreq = 0;

            for (int offset = 0; offset + fftSize <= mono.Length; offset += hopSize)
            {
                double sqSum = 0;
                for (int i = 0; i < fftSize; i++)
                {
                    float s = mono[offset + i];
                    sqSum += s * s;
                    frame[i] = s * hann[i];
                }
                double rms = Math.Sqrt(sqSum / fftSize);
                if (rms > maxRms) maxRms = rms;
                double tMs = (double)offset / sampleRate * 1000.0;
                frameRms.Add((tMs, rms));

                rfft.PowerSpectrum(frame, spectrum);
                double totalE = 0, maxE = 0;
                int maxBin = 0, half = fftSize / 2;
                for (int k = 1; k < half; k++)
                {
                    double mag = spectrum[k];
                    totalE += mag;
                    if (mag > maxE) { maxE = mag; maxBin = k; }
                }

                // 抛物线插值估计亚 bin 频率精度 (<2Hz)，用于区分恒频哔声与滑音女声
                double refinedBin = maxBin;
                if (maxBin > 1 && maxBin < half - 1)
                {
                    double a = Math.Sqrt(spectrum[maxBin - 1]);
                    double b = Math.Sqrt(spectrum[maxBin]);
                    double c = Math.Sqrt(spectrum[maxBin + 1]);
                    double denom = a - 2.0 * b + c;
                    if (Math.Abs(denom) > 1e-12) refinedBin = maxBin + Math.Clamp(0.5 * (a - c) / denom, -0.5, 0.5);
                }

                double bandE = 0;
                for (int k = Math.Max(1, maxBin - 1); k <= Math.Min(half - 1, maxBin + 1); k++)
                    bandE += spectrum[k];

                float peakFreq = (float)(refinedBin * sampleRate / fftSize);
                double ratio = bandE / (totalE + 1e-9);
                frameSpec.Add((tMs, rms, peakFreq, ratio));

                if (rms > Math.Max(0.002, maxRms * 0.08) && peakFreq >= minFreq && peakFreq <= maxFreq && ratio > bestRatio)
                {
                    bestRatio = ratio;
                    bestFreq = peakFreq;
                }
            }

            double minBleepRms = Math.Max(0.002, maxRms * 0.12);
            var bleepCandidates = new List<(double tMs, double rms, float freq)>();
            foreach (var f in frameSpec)
            {
                if (f.rms > minBleepRms && f.freq >= minFreq && f.freq <= maxFreq && f.ratio > 0.80)
                    bleepCandidates.Add((f.tMs, f.rms, f.freq));
            }

            // 仅保留“频率锁死(std<=10Hz) + 响度平直(cv<=0.18)”的真·振荡器哔声，彻底过滤女声喘息
            var spans = MergeStableBeepSpans(bleepCandidates, hopMs);
            var mutes = DetectAbruptMutes(frameRms, hopMs, maxRms, out double minMidRms, out double voicedMed);
            if (spans.Count == 0) spans.AddRange(mutes);

            diagnostics = $"时长={totalMs:0}ms, 峰值RMS={maxRms:F4}, 最强纯音={bestFreq:0}Hz(占比{bestRatio:F2}), 句中最低/中位={minMidRms:F4}/{voicedMed:F4}";
            return spans;
        }

        private static List<CensoredSpan> MergeStableBeepSpans(List<(double tMs, double rms, float freq)> frames, double hopMs)
        {
            var res = new List<CensoredSpan>();
            if (frames.Count == 0) return res;
            int s = 0;
            for (int i = 1; i <= frames.Count; i++)
            {
                bool breakHere = (i == frames.Count) ||
                    (frames[i].tMs - frames[i - 1].tMs > hopMs * 2.5) ||
                    (Math.Abs(frames[i].freq - frames[i - 1].freq) > 10f);
                if (!breakHere) continue;

                int count = i - s;
                double durMs = (frames[i - 1].tMs - frames[s].tMs) + hopMs;
                if (count >= 12 && durMs >= 100)
                {
                    double fMean = 0, rMean = 0;
                    for (int k = s; k < i; k++) { fMean += frames[k].freq; rMean += frames[k].rms; }
                    fMean /= count; rMean /= count;
                    double fVar = 0, rVar = 0;
                    for (int k = s; k < i; k++)
                    {
                        fVar += (frames[k].freq - fMean) * (frames[k].freq - fMean);
                        rVar += (frames[k].rms - rMean) * (frames[k].rms - rMean);
                    }
                    double fStd = Math.Sqrt(fVar / count);
                    double rCv = Math.Sqrt(rVar / count) / (rMean + 1e-9);
                    if (fStd <= 5.5 && rCv <= 0.12)
                        res.Add(new CensoredSpan(frames[s].tMs, frames[i - 1].tMs + hopMs, (float)fMean, false));
                }
                s = i;
            }
            return res;
        }

        private static List<CensoredSpan> DetectAbruptMutes(List<(double tMs, double rms)> frames, double hopMs, double maxRms, out double minMidRms, out double voicedMedian)
        {
            var res = new List<CensoredSpan>();
            minMidRms = 0; voicedMedian = 0;
            double voiceThr = Math.Max(0.002, maxRms * 0.16);
            int first = frames.FindIndex(f => f.rms > voiceThr);
            int last = frames.FindLastIndex(f => f.rms > voiceThr);
            if (first < 0 || last - first < 12) return res;

            var active = new List<double>();
            minMidRms = double.MaxValue;
            for (int i = first; i <= last; i++)
            {
                if (frames[i].rms > voiceThr * 0.8) active.Add(frames[i].rms);
                if (frames[i].rms < minMidRms) minMidRms = frames[i].rms;
            }
            if (active.Count == 0) { minMidRms = 0; return res; }
            active.Sort();
            voicedMedian = active[active.Count / 2];

            // 硬静音消音：能量骤降至极低 (< max(0.00025, 0.04*median)) 且前后紧贴有声段
            double zeroThr = Math.Max(0.00025, voicedMedian * 0.04);
            int mStart = -1;
            for (int i = first; i <= last; i++)
            {
                bool silent = frames[i].rms < zeroThr;
                if (silent && mStart < 0) mStart = i;
                else if (!silent && mStart >= 0)
                {
                    double dur = (i - mStart) * hopMs;
                    bool abruptLeft = mStart >= 2 && frames[mStart - 2].rms > voicedMedian * 0.45;
                    bool abruptRight = i + 2 < frames.Count && frames[i + 2].rms > voicedMedian * 0.45;
                    if (dur >= 45 && dur <= 320 && abruptLeft && abruptRight)
                        res.Add(new CensoredSpan(frames[mStart].tMs, frames[i].tMs, 0f, true));
                    mStart = -1;
                }
            }
            return res;
        }
    }
}
```

## LunaShell/CableDspEngine.cs
```csharp
using System;
using NAudio.Dsp;
using NWaves.Features;
using NWaves.Signals;

namespace LunaShell
{
    internal sealed class CableDspEngine
    {
        private readonly int _sr;
        private readonly float[] _history;
        private int _histWrite;
        private int _histCount;

        private float[] _cycle = Array.Empty<float>();
        private float[] _olaBuf = Array.Empty<float>();
        private int _olaPos;
        private double _targetRms;
        private float _smoothGain = 1f;
        private int _beepBlocks;
        private BiQuadFilter _lp1;
        private BiQuadFilter _lp2;
        private BiQuadFilter _nasalPeak;

        public CableDspEngine(int sampleRate)
        {
            _sr = sampleRate;
            _history = new float[Math.Max(512, (int)(sampleRate * 0.08))];
            ResetFilters();
        }

        public static double GoertzelRatio(float[] x, float freqHz, int sr, out double rms)
        {
            double sumSq = 0;
            double w = 2.0 * Math.PI * freqHz / sr;
            double coeff = 2.0 * Math.Cos(w);
            double s1 = 0, s2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                float v = x[i];
                sumSq += v * v;
                double s0 = v + coeff * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            rms = Math.Sqrt(sumSq / Math.Max(1, x.Length));
            if (sumSq < 1e-10) return 0;
            double power = s1 * s1 + s2 * s2 - coeff * s1 * s2;
            return (2.0 * power) / (x.Length * sumSq + 1e-9);
        }

        public void PushCleanHistory(float[] mono)
        {
            for (int i = 0; i < mono.Length; i++)
            {
                _history[_histWrite] = mono[i];
                _histWrite = (_histWrite + 1) % _history.Length;
                if (_histCount < _history.Length) _histCount++;
            }
        }

        public void BeginBeep()
        {
            ResetFilters();
            _beepBlocks = 0;
            _olaPos = 0;

            int len = Math.Min(_histCount, (int)(_sr * 0.055));
            if (len < 64) { _cycle = Array.Empty<float>(); _olaBuf = Array.Empty<float>(); _targetRms = 0; return; }

            var donor = new float[len];
            int start = (_histWrite - len + _history.Length) % _history.Length;
            double sq = 0;
            for (int i = 0; i < len; i++) { donor[i] = _history[(start + i) % _history.Length]; sq += donor[i] * donor[i]; }
            _targetRms = Math.Sqrt(sq / len) * 0.68;

            int period = EstimatePitchPeriod(donor, _sr);
            int cLen = Math.Clamp(period, 32, len);
            _cycle = new float[cLen];
            double mean = 0;
            for (int i = 0; i < cLen; i++) { _cycle[i] = donor[len - cLen + i]; mean += _cycle[i]; }
            mean /= cLen;
            for (int i = 0; i < cLen; i++) _cycle[i] -= (float)mean;

            // 预构一段 25% 重叠相加的无缝基频周期环，实时逐块取样零相位爆音
            int hop = Math.Max(16, (int)(cLen * 0.75));
            int ov = Math.Max(1, cLen - hop);
            int ringLen = hop * 4;
            _olaBuf = new float[ringLen];
            for (int p = 0; p < 4; p++)
            {
                int baseOff = p * hop;
                for (int i = 0; i < cLen; i++)
                {
                    float w = 1f;
                    if (i < ov) w = 0.5f * (1f - MathF.Cos(MathF.PI * i / ov));
                    else if (i >= hop) w = 0.5f * (1f + MathF.Cos(MathF.PI * (i - hop) / ov));
                    _olaBuf[(baseOff + i) % ringLen] += _cycle[i] * w;
                }
            }
            _smoothGain = 1f;
        }

        public float[] RenderNasalBlock(int count)
        {
            var outBuf = new float[count];
            _beepBlocks++;
            if (_olaBuf.Length == 0 || _targetRms < 1e-5) return outBuf;

            double sq = 0;
            for (int i = 0; i < count; i++)
            {
                float raw = _olaBuf[_olaPos];
                _olaPos = (_olaPos + 1) % _olaBuf.Length;
                float v = _nasalPeak.Transform(_lp2.Transform(_lp1.Transform(raw)));
                outBuf[i] = v;
                sq += v * v;
            }
            double rms = Math.Sqrt(sq / Math.Max(1, count));
            float want = rms > 1e-5 ? Math.Clamp((float)(_targetRms / rms), 0.2f, 3.0f) : 1f;
            _smoothGain = _smoothGain * 0.7f + want * 0.3f;

            // 超过 ~220ms 逐渐收音，模拟「ん -> こ」前软腭闭塞停顿
            float taper = _beepBlocks >= 22 ? Math.Max(0.18f, 1f - (_beepBlocks - 21) * 0.08f) : 1f;
            float g = _smoothGain * taper;
            for (int i = 0; i < count; i++) outBuf[i] = Math.Clamp(outBuf[i] * g, -0.95f, 0.95f);
            return outBuf;
        }

        private void ResetFilters()
        {
            _lp1 = BiQuadFilter.LowPassFilter(_sr, 440f, 0.707f);
            _lp2 = BiQuadFilter.LowPassFilter(_sr, 520f, 0.707f);
            _nasalPeak = BiQuadFilter.PeakingEQ(_sr, 260f, 1.8f, 4.5f);
        }

        private static int EstimatePitchPeriod(float[] donor, int sr)
        {
            int len = donor.Length;
            int minLag = Math.Max(16, sr / 520);
            int maxLag = Math.Min(len / 2, sr / 95);
            int fallback = Math.Clamp(sr / 260, minLag, Math.Max(minLag, len / 2));
            if (maxLag <= minLag) return fallback;
            try
            {
                float f0 = Pitch.FromYin(new DiscreteSignal(sr, donor), 0, len, 95f, 520f);
                if (float.IsFinite(f0) && f0 >= 80f)
                    return Math.Clamp((int)Math.Round(sr / f0), minLag, maxLag);
            }
            catch { }
            return fallback;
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
            if (MagpieInterop.IsMagpieScaling())
                MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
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

## LunaShell/DictBrowserWindow.Commands.cs
```csharp
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace LunaShell
{
    public partial class DictBrowserWindow
    {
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

        private void UpdateEngineHighlight()
        {
            var accent = (Brush)FindResource("JbAccent");
            var def = new SolidColorBrush(Color.FromRgb(49, 51, 56));
            Button[] btns = { EngGoogle, EngKotobank, EngWeblio, EngPixiv, EngWiki, EngCustom };
            foreach (var b in btns)
                b.Background = (b.Tag?.ToString() == _currentEngine) ? accent : def;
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

        private static string BuildEngineUrl(string engine, string word)
        {
            string q = Uri.EscapeDataString(word);
            return engine switch
            {
                "kotobank" => $"https://kotobank.jp/word/{q}",
                "weblio" => $"https://www.weblio.jp/content/{q}",
                "pixiv" => $"https://dic.pixiv.net/a/{q}",
                "wiki" => $"https://ja.wikipedia.org/wiki/{q}",
                "custom" => WebContentFilter.BuildSearchUrl("custom", word),
                _ => WebContentFilter.BuildSearchUrl("google", word),
            };
        }

        private async void SelectEngine(string eng)
        {
            _currentEngine = eng;
            SharedWebViewEnv.Config.DefaultEngine = eng;
            SharedWebViewEnv.SaveConfig();
            UpdateEngineHighlight();
            if (!string.IsNullOrEmpty(_currentWord))
            {
                try
                {
                    await EnsureWebPaneAsync();
                    WebPane.CoreWebView2?.Navigate(BuildEngineUrl(eng, _currentWord));
                }
                catch (Exception ex) { AppLog.Write($"[WebPaneInitError] {ex.Message}"); }
            }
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
            try { await LookupAsync(SearchBox.Text, _lastGameHwnd); }
            catch (Exception ex) { AppLog.Write($"[LookupError] {ex.Message}"); }
        }

        private void EngineBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string eng)
                SelectEngine(eng);
        }

        private void OpenVndbHome_Click(object sender, RoutedEventArgs e)
        {
            string url = string.IsNullOrEmpty(_currentWord) || _currentWord.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? "https://vndb.org/"
                : $"https://vndb.org/v?sq={Uri.EscapeDataString(_currentWord)}";
            WebBrowserWindow.OpenUrl(url);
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

## LunaShell/DictBrowserWindow.xaml
```xml
<Window x:Class="LunaShell.DictBrowserWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:wv2="clr-namespace:Microsoft.Web.WebView2.Wpf;assembly=Microsoft.Web.WebView2.Wpf"
        Title="LunaShell 零AI查词浏览器"
        WindowStyle="None" ResizeMode="CanResize"
        Width="1040" Height="640" MinWidth="680" MinHeight="420"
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
                    <Button x:Name="EngCustom" Content="自定义" Tag="custom" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,6,0" Click="EngineBtn_Click" />
                    <Button Content="VNDB" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,6,0" Click="OpenVndbHome_Click" ToolTip="在内置浏览器中打开 VNDB" />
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
                    <Grid Grid.Row="1" Background="{StaticResource JbBgBase}">
                        <wv2:WebView2 x:Name="YomitanView" Visibility="Hidden" />
                    </Grid>
                </Grid>

                <GridSplitter Grid.Column="1" Width="4" HorizontalAlignment="Stretch" Background="{StaticResource JbBorder}" />

                <!-- 右栏：零 AI 网页参考 -->
                <Grid Grid.Column="2" Background="{StaticResource JbBgBase}">
                    <wv2:WebView2 x:Name="WebPane" Visibility="Hidden" />
                </Grid>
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
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class DictBrowserWindow : Window
    {
        private Task _initTask;
        private Task _webPaneInitTask;
        private string _yomitanId = "";
        private string _currentWord = "";
        private string _currentEngine = "google";
        private long _lastGameHwnd;
        private bool _allowClose;
        private bool _tempTopmostForMagpie;
        private bool _prewarming;
        private bool _lookupActive;
        private double _prewarmSavedLeft;
        private double _prewarmSavedTop;
        private readonly Action _onOpenPalette;

        public bool IsYomitanReady => !string.IsNullOrEmpty(_yomitanId);
        public event Action OnYomitanChanged;
        public event Action OnReturnedToGame;

        public DictBrowserWindow(Action onOpenPalette)
        {
            InitializeComponent();
            _onOpenPalette = onOpenPalette;
            _currentEngine = SharedWebViewEnv.Config.DefaultEngine ?? "google";
            var wa = SystemParameters.WorkArea;
            double cfgW = SharedWebViewEnv.Config.DictWidth;
            double cfgH = SharedWebViewEnv.Config.DictHeight;
            double targetW = (cfgW >= 680 && cfgW != 1280) ? cfgW : Math.Round(Math.Clamp(wa.Width * 0.80, 680, 1200));
            double targetH = (cfgH >= 420 && cfgH != 780) ? cfgH : Math.Round(Math.Clamp(wa.Height * 0.82, 420, 760));
            Width = Math.Min(targetW, Math.Max(MinWidth, wa.Width - 24));
            Height = Math.Min(targetH, Math.Max(MinHeight, wa.Height - 24));

            double cfgL = SharedWebViewEnv.Config.DictLeft;
            double cfgT = SharedWebViewEnv.Config.DictTop;
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (double.IsFinite(cfgL) && double.IsFinite(cfgT) &&
                cfgL >= vx - 40 && cfgL <= vx + vw - 120 &&
                cfgT >= vy - 40 && cfgT <= vy + vh - 80)
            {
                Left = cfgL;
                Top = cfgT;
            }
            else
            {
                Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2);
                Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2);
            }

            if (SharedWebViewEnv.Config.DictSplitWidth >= 240)
                LeftCol.Width = new GridLength(Math.Min(SharedWebViewEnv.Config.DictSplitWidth, Width * 0.55));
            UpdateEngineHighlight();

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += Dict_PreviewKeyDown;
            KeyDown += Dict_PreviewKeyDown;
        }

        public void ForceClose()
        {
            SaveWindowMetrics();
            _allowClose = true;
            Close();
        }

        private void SaveWindowMetrics()
        {
            if (_prewarming) return;
            if (WindowState == WindowState.Normal)
            {
                SharedWebViewEnv.Config.DictWidth = Width;
                SharedWebViewEnv.Config.DictHeight = Height;
                SharedWebViewEnv.Config.DictLeft = Left;
                SharedWebViewEnv.Config.DictTop = Top;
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

        public async Task EnsureInitializedAsync()
        {
            _initTask ??= InitAsync();
            try { await _initTask; }
            catch { _initTask = null; throw; }
        }

        private async Task EnsureWebPaneAsync()
        {
            await EnsureInitializedAsync();
            _webPaneInitTask ??= InitWebPaneAsync();
            try { await _webPaneInitTask; }
            catch { _webPaneInitTask = null; throw; }
        }

        private void ExitPrewarmVisualState()
        {
            if (!_prewarming) return;
            _prewarming = false;
            Opacity = 1;
            ShowInTaskbar = true;
            ShowActivated = true;
            Left = _prewarmSavedLeft;
            Top = _prewarmSavedTop;
        }

        public async Task PrewarmAsync()
        {
            if (_initTask != null || _lookupActive) return;
            _prewarmSavedLeft = Left;
            _prewarmSavedTop = Top;
            _prewarming = true;
            try
            {
                ShowActivated = false;
                ShowInTaskbar = false;
                Opacity = 0;
                Left = -32000;
                Top = -32000;
                Show();
                await EnsureInitializedAsync();
            }
            catch (Exception ex)
            {
                AppLog.Write($"[DictPrewarm] 后台预热失败: {ex.Message}");
            }
            finally
            {
                if (_prewarming)
                {
                    if (!_lookupActive)
                        Hide();
                    ExitPrewarmVisualState();
                }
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

        private const string VndbFullSizeCoversScript = """
            (function () {
                'use strict';
                if (location.hostname !== 'vndb.org' && !location.hostname.endsWith('.vndb.org')) return;

                const THUMB_RE = /((?:https?:)?\/\/t\.vndb\.org\/)(cv)\.t(\/)/g;
                const SELECTOR = 'img[src*="cv.t/"], img[srcset*="cv.t/"], [style*="cv.t/"]';

                function upgradeUrl(str) {
                    return str.replace(THUMB_RE, '$1$2$3');
                }

                function upgradeImg(img) {
                    const attrSrc = img.getAttribute('src');
                    if (attrSrc) {
                        if (!(img.dataset.vndbFallback && attrSrc === img.dataset.vndbOrigSrc)) {
                            const nextSrc = upgradeUrl(attrSrc);
                            if (nextSrc !== attrSrc) {
                                delete img.dataset.vndbFallback;
                                img.dataset.vndbOrigSrc = attrSrc;
                                if (!img.dataset.vndbErrBound) {
                                    img.dataset.vndbErrBound = '1';
                                    img.addEventListener('error', () => {
                                        if (img.dataset.vndbOrigSrc && img.getAttribute('src') !== img.dataset.vndbOrigSrc) {
                                            img.dataset.vndbFallback = '1';
                                            img.setAttribute('src', img.dataset.vndbOrigSrc);
                                        }
                                    });
                                }
                                img.setAttribute('src', nextSrc);
                            }
                        }
                    }

                    const attrSrcset = img.getAttribute('srcset');
                    if (attrSrcset) {
                        const nextSrcset = upgradeUrl(attrSrcset);
                        if (nextSrcset !== attrSrcset) {
                            img.setAttribute('srcset', nextSrcset);
                        }
                    }
                }

                function upgradeStyleBg(el) {
                    const bg = el.style && el.style.backgroundImage;
                    if (!bg) return;
                    const nextBg = upgradeUrl(bg);
                    if (nextBg !== bg) {
                        el.style.backgroundImage = nextBg;
                    }
                }

                function processElement(el) {
                    if (!(el instanceof Element)) return;
                    if (el.tagName === 'IMG') {
                        upgradeImg(el);
                    }
                    upgradeStyleBg(el);
                }

                function processTree(root) {
                    if (!(root instanceof Element)) return;
                    processElement(root);
                    const targets = root.querySelectorAll(SELECTOR);
                    for (const el of targets) {
                        processElement(el);
                    }
                }

                const observer = new MutationObserver((mutations) => {
                    for (const m of mutations) {
                        if (m.type === 'attributes') {
                            processElement(m.target);
                        } else if (m.type === 'childList') {
                            for (const node of m.addedNodes) {
                                if (node.nodeType === Node.ELEMENT_NODE) {
                                    processTree(node);
                                }
                            }
                        }
                    }
                });

                observer.observe(document, {
                    childList: true,
                    subtree: true,
                    attributes: true,
                    attributeFilter: ['src', 'srcset', 'style']
                });

                if (document.documentElement) {
                    processTree(document.documentElement);
                }

                document.addEventListener('DOMContentLoaded', () => {
                    processTree(document.documentElement);
                }, { once: true });
            })();
            """;

        private async Task InitAsync()
        {
            await WaitLoadedAsync();
            await SharedWebViewEnv.EnsureAppViewAsync(YomitanView);
            YomitanView.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
            YomitanView.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
            _yomitanId = await SharedWebViewEnv.EnsureYomitanAsync(YomitanView.CoreWebView2.Profile);

            if (string.IsNullOrEmpty(_yomitanId))
                ShowYomitanHint();
            else if (string.IsNullOrEmpty(_currentWord))
                YomitanView.CoreWebView2.Navigate($"chrome-extension://{_yomitanId}/search.html");

            OnYomitanChanged?.Invoke();
        }

        private async Task InitWebPaneAsync()
        {
            await WaitLoadedAsync();
            await SharedWebViewEnv.EnsureAppViewAsync(WebPane);
            WebPane.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
            WebPane.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
            await WebPane.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(VndbFullSizeCoversScript);
            await WebContentFilter.AttachAsync(WebPane.CoreWebView2);
            WebPane.CoreWebView2.NewWindowRequested += (s, e) => { e.Handled = true; WebBrowserWindow.OpenUrl(e.Uri); };
            WebPane.CoreWebView2.NavigationCompleted += (s, e) =>
            {
                if (WebPane.Source != null && !SearchBox.IsKeyboardFocused)
                {
                    string host = WebPane.Source.Host;
                    if (!string.IsNullOrEmpty(host))
                    {
                        bool isUrl = _currentWord.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                                     _currentWord.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                        DictWordBadge.Text = (string.IsNullOrEmpty(_currentWord) || isUrl)
                            ? host
                            : $"查词: {_currentWord} ({host})";
                    }
                    if (host.Equals("vndb.org", StringComparison.OrdinalIgnoreCase) ||
                        host.EndsWith(".vndb.org", StringComparison.OrdinalIgnoreCase))
                    {
                        SearchBox.Text = WebPane.Source.AbsoluteUri;
                    }
                }
            };
        }

        private async Task QueryYomitanAsync(string word)
        {
            if (string.IsNullOrEmpty(_yomitanId) || YomitanView.CoreWebView2 == null)
            {
                ShowYomitanHint();
                return;
            }

            string targetUrl = $"chrome-extension://{_yomitanId}/search.html?query={Uri.EscapeDataString(word)}";
            string cur = YomitanView.CoreWebView2.Source ?? "";
            string prefix = $"chrome-extension://{_yomitanId}/search.html";
            if (cur.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                string wordJson = JsonSerializer.Serialize(word);
                string js = $$"""
                    (function(q) {
                        const input = document.querySelector('#search-textbox');
                        if (!input) return false;
                        const setter = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value')?.set
                                    || Object.getOwnPropertyDescriptor(HTMLTextAreaElement.prototype, 'value')?.set;
                        if (setter) setter.call(input, q);
                        else input.value = q;
                        input.dispatchEvent(new Event('input', { bubbles: true }));
                        try { history.replaceState(null, '', '?query=' + encodeURIComponent(q)); } catch {}
                        const btn = document.querySelector('#search-button') || document.querySelector('.search-button');
                        if (btn) btn.click();
                        else input.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', code: 'Enter', keyCode: 13, bubbles: true }));
                        return true;
                    })({{wordJson}})
                    """;
                try
                {
                    string res = await YomitanView.CoreWebView2.ExecuteScriptAsync(js);
                    if (string.Equals(res, "true", StringComparison.OrdinalIgnoreCase))
                        return;
                }
                catch { }
            }
            YomitanView.CoreWebView2.Navigate(targetUrl);
        }

        public async Task LookupAsync(string word, long gameHwnd, string displayBadgeHint = null)
        {
            if (gameHwnd != 0) _lastGameHwnd = gameHwnd;
            word = (word ?? "").Trim();
            _currentWord = word;
            _lookupActive = true;
            ExitPrewarmVisualState();

            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && MagpieInterop.IsMagpieScaling())
            {
                _tempTopmostForMagpie = true;
                Topmost = true;
            }
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            var dictHwnd = new WindowInteropHelper(this).Handle;
            if (dictHwnd != IntPtr.Zero)
                Win32.Restore(dictHwnd.ToInt64());
            Activate();
            if (_tempTopmostForMagpie && dictHwnd != IntPtr.Zero)
                MagpieInterop.EnsureTopmostNoActivate(dictHwnd);
            await EnsureInitializedAsync();
            if (string.IsNullOrEmpty(word))
            {
                DictWordBadge.Text = "";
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
                await EnsureWebPaneAsync();
                WebPane.CoreWebView2.Navigate(word);
                return;
            }

            DictWordBadge.Text = string.IsNullOrWhiteSpace(displayBadgeHint) ? $"查词: {word}" : $"查词: {displayBadgeHint}";
            await QueryYomitanAsync(word);

            if (SharedWebViewEnv.Config.AutoWebSearchOnLookup)
            {
                await EnsureWebPaneAsync();
                WebPane.CoreWebView2.Navigate(BuildEngineUrl(_currentEngine, word));
            }
        }

        public async Task PromptLoadYomitanAsync()
        {
            Show(); Activate();
            await EnsureInitializedAsync();
            var dlg = new OpenFileDialog { Title = "选择 Yomitan 目录下的 manifest.json", Filter = "manifest.json|manifest.json" };
            if (dlg.ShowDialog(this) != true) return;
            try
            {
                string prevId = _yomitanId;
                _yomitanId = await SharedWebViewEnv.LoadYomitanFromDirAsync(YomitanView.CoreWebView2.Profile, Path.GetDirectoryName(dlg.FileName));
                if (!string.IsNullOrEmpty(prevId) && prevId != _yomitanId)
                {
                    try
                    {
                        var exts = await YomitanView.CoreWebView2.Profile.GetBrowserExtensionsAsync();
                        foreach (var ext in exts)
                        {
                            if (ext.Id == prevId) await ext.RemoveAsync();
                        }
                    }
                    catch { }
                }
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
            _lookupActive = false;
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
    }
}
```

## LunaShell/GameAudioCapture.cs
```csharp
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;

namespace LunaShell
{
    public sealed class GameAudioCapture : IDisposable
    {
        private WasapiLoopbackCapture _cap;
        private BufferedWaveProvider _convBuf;
        private ISampleProvider _convSample;
        private float[] _readFloatBuf = Array.Empty<float>();
        private readonly object _lock = new object();
        private float[] _ring;
        private int _ringWrite;
        private int _ringCount;
        private int _sampleRate = 48000;
        private bool _capturingUtterance;
        private List<float> _utterance;
        private TaskCompletionSource<(float[] samples, int sampleRate)> _tcs;
        private CancellationTokenRegistration _tcsReg;
        private bool _speechSeen;
        private int _silentSamplesAfterSpeech;
        private double _speechThreshold = 0.006;
        private double _capturePeakRms;
        private int _captureCallbacks;
        private string _formatDesc = "未启动";

        public bool IsRunning => _cap != null;
        public event Action<float[], int> OnMonoChunk;
        public string LastDiagnostic => $"格式={_formatDesc}, 峰值RMS={_capturePeakRms:F4}, 门限={_speechThreshold:F4}, 回调={_captureCallbacks}次";

        public void Start()
        {
            if (_cap != null) return;
            try
            {
                _cap = new WasapiLoopbackCapture();
                var wf = _cap.WaveFormat;
                _sampleRate = wf.SampleRate;
                _formatDesc = $"{wf.SampleRate}Hz/{wf.Channels}ch/{wf.BitsPerSample}bit";
                _convBuf = new BufferedWaveProvider(wf) { DiscardOnBufferOverflow = true, ReadFully = false };
                _convSample = _convBuf.ToSampleProvider();
                _ring = new float[_sampleRate]; // 1000ms 预录环形缓冲
                _ringWrite = 0;
                _ringCount = 0;
                _cap.DataAvailable += OnData;
                _cap.StartRecording();
                AppLog.Write($"[AudioCapture] 已启动 WASAPI 回环: {_formatDesc}");
            }
            catch (Exception ex)
            {
                AppLog.Write($"[AudioCapture] 启动失败: {ex.Message}");
                Stop();
            }
        }

        private void OnData(object sender, WaveInEventArgs e)
        {
            if (e.BytesRecorded <= 0) return;

            float[] monoChunk;
            int sr;
            TaskCompletionSource<(float[], int)> finishTcs = null;
            CancellationTokenRegistration finishReg = default;
            float[] finishSamples = null;

            lock (_lock)
            {
                var cap = _cap;
                var convBuf = _convBuf;
                var convSample = _convSample;
                if (cap == null || convBuf == null || convSample == null) return;

                WaveFormat wf;
                try { wf = cap.WaveFormat; }
                catch { return; }
                if (wf == null || wf.BlockAlign <= 0) return;

                int ch = wf.Channels;
                int estSamples = (e.BytesRecorded / wf.BlockAlign) * ch;
                if (estSamples <= 0) return;
                if (_readFloatBuf.Length < estSamples) _readFloatBuf = new float[estSamples];

                convBuf.AddSamples(e.Buffer, 0, e.BytesRecorded);
                int read = convSample.Read(_readFloatBuf, 0, estSamples);
                int frameCount = read / ch;
                if (frameCount <= 0) return;

                monoChunk = new float[frameCount];
                double sqSum = 0;
                for (int f = 0; f < frameCount; f++)
                {
                    float sum = 0;
                    int baseOff = f * ch;
                    for (int c = 0; c < ch; c++) sum += _readFloatBuf[baseOff + c];
                    float m = sum / ch;
                    monoChunk[f] = m;
                    sqSum += m * m;
                }
                double rms = Math.Sqrt(sqSum / frameCount);
                sr = _sampleRate;

                foreach (float s in monoChunk)
                {
                    _ring[_ringWrite] = s;
                    _ringWrite = (_ringWrite + 1) % _ring.Length;
                    if (_ringCount < _ring.Length) _ringCount++;
                }

                if (_capturingUtterance && _utterance != null)
                {
                    _captureCallbacks++;
                    if (rms > _capturePeakRms) _capturePeakRms = rms;
                    _utterance.AddRange(monoChunk);

                    if (rms > _speechThreshold) { _speechSeen = true; _silentSamplesAfterSpeech = 0; }
                    else if (_speechSeen) _silentSamplesAfterSpeech += frameCount;

                    bool trailingSilence = _speechSeen && _silentSamplesAfterSpeech >= (int)(_sampleRate * 1.0);
                    bool maxReached = _utterance.Count >= _sampleRate * 12;
                    if (trailingSilence || maxReached)
                    {
                        bool hasSignal = _speechSeen || _capturePeakRms >= 0.0018;
                        finishTcs = _tcs;
                        finishReg = _tcsReg;
                        finishSamples = hasSignal ? TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold) : Array.Empty<float>();
                        _capturingUtterance = false;
                        _utterance = null;
                        _tcs = null;
                        _tcsReg = default;
                    }
                }
            }

            try { finishReg.Dispose(); } catch { }
            finishTcs?.TrySetResult((finishSamples, sr));
            OnMonoChunk?.Invoke(monoChunk, sr);
        }

        private static float[] TrimPreRollSilence(List<float> samples, int sr, double thr)
        {
            int win = Math.Max(128, sr / 50);
            int firstActive = 0;
            for (int i = 0; i + win <= samples.Count; i += win)
            {
                double sq = 0;
                for (int j = 0; j < win; j++) sq += samples[i + j] * samples[i + j];
                if (Math.Sqrt(sq / win) > thr * 0.75) { firstActive = i; break; }
            }
            int keepFrom = Math.Max(0, firstActive - (int)(sr * 0.12));
            return samples.GetRange(keepFrom, samples.Count - keepFrom).ToArray();
        }

        private static (double threshold, double peak) AnalyzePreRoll(List<float> preRoll, int sr)
        {
            int win = Math.Max(128, sr / 50);
            var rmsList = new List<double>();
            double peak = 0;
            for (int i = 0; i + win <= preRoll.Count; i += win)
            {
                double sq = 0;
                for (int j = 0; j < win; j++) sq += preRoll[i + j] * preRoll[i + j];
                double r = Math.Sqrt(sq / win);
                rmsList.Add(r);
                if (r > peak) peak = r;
            }
            if (rmsList.Count == 0) return (0.004, peak);
            rmsList.Sort();
            double floor = rmsList[Math.Min(rmsList.Count - 1, rmsList.Count / 4)];
            double thr = Math.Clamp(Math.Max(0.0025, floor * 1.45), 0.0025, 0.05);
            return (thr, peak);
        }

        public Task<(float[] samples, int sampleRate)> CaptureTriggeredUtteranceAsync(CancellationToken ct)
        {
            if (ct.IsCancellationRequested) return Task.FromResult((Array.Empty<float>(), _sampleRate));
            if (_cap == null) Start();
            if (_cap == null) return Task.FromResult((Array.Empty<float>(), _sampleRate));

            TaskCompletionSource<(float[], int)> prevTcs = null;
            CancellationTokenRegistration prevReg = default;
            float[] prevSamples = null;
            int sr;
            TaskCompletionSource<(float[], int)> tcs;

            lock (_lock)
            {
                if (_cap == null) return Task.FromResult((Array.Empty<float>(), _sampleRate));
                sr = _sampleRate;

                if (_capturingUtterance && _tcs != null)
                {
                    var prev = _utterance != null ? TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold) : Array.Empty<float>();
                    prevTcs = _tcs;
                    prevReg = _tcsReg;
                    prevSamples = (_speechSeen || _capturePeakRms >= 0.0018) ? prev : Array.Empty<float>();
                    _tcs = null;
                    _tcsReg = default;
                }

                var pre = new List<float>(_sampleRate * 3);
                int start = (_ringWrite - _ringCount + _ring.Length) % _ring.Length;
                for (int i = 0; i < _ringCount; i++)
                    pre.Add(_ring[(start + i) % _ring.Length]);

                (_speechThreshold, _capturePeakRms) = AnalyzePreRoll(pre, _sampleRate);
                _captureCallbacks = 0;
                _utterance = pre;
                _speechSeen = _capturePeakRms > _speechThreshold;
                _silentSamplesAfterSpeech = 0;
                _capturingUtterance = true;
                tcs = new TaskCompletionSource<(float[], int)>(TaskCreationOptions.RunContinuationsAsynchronously);
                _tcs = tcs;
            }

            try { prevReg.Dispose(); } catch { }
            prevTcs?.TrySetResult((prevSamples, sr));

            var reg = ct.Register(() =>
            {
                float[] arr = null;
                int regSr;
                bool shouldComplete = false;
                lock (_lock)
                {
                    regSr = _sampleRate;
                    if (ReferenceEquals(_tcs, tcs) && !tcs.Task.IsCompleted)
                    {
                        arr = ((_speechSeen || _capturePeakRms >= 0.0018) && _utterance != null)
                            ? TrimPreRollSilence(_utterance, _sampleRate, _speechThreshold)
                            : Array.Empty<float>();
                        _capturingUtterance = false;
                        _utterance = null;
                        _tcs = null;
                        _tcsReg = default;
                        shouldComplete = true;
                    }
                }
                if (shouldComplete) tcs.TrySetResult((arr, regSr));
            });

            lock (_lock)
            {
                if (ReferenceEquals(_tcs, tcs)) _tcsReg = reg;
                else try { reg.Dispose(); } catch { }
            }
            return tcs.Task;
        }

        public void Stop()
        {
            WasapiLoopbackCapture cap;
            TaskCompletionSource<(float[], int)> pendingTcs;
            CancellationTokenRegistration pendingReg;
            int sr;
            lock (_lock)
            {
                cap = _cap;
                _cap = null;
                _convBuf = null;
                _convSample = null;
                pendingTcs = _tcs;
                pendingReg = _tcsReg;
                sr = _sampleRate;
                _capturingUtterance = false;
                _utterance = null;
                _tcs = null;
                _tcsReg = default;
            }
            try { pendingReg.Dispose(); } catch { }
            pendingTcs?.TrySetResult((Array.Empty<float>(), sr));
            try { cap?.StopRecording(); } catch { }
            try { cap?.Dispose(); } catch { }
        }

        public void Dispose() => Stop();
    }
}
```

## LunaShell/GameDb.cs
```csharp
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using Dapper;
using Microsoft.Data.Sqlite;

namespace LunaShell
{
    internal sealed class SqliteUtcDateTimeHandler : SqlMapper.TypeHandler<DateTime>
    {
        public override void SetValue(IDbDataParameter parameter, DateTime value)
            => parameter.Value = value.ToUniversalTime().ToString("o");

        public override DateTime Parse(object value)
        {
            if (value is DateTime dt)
                return dt.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : dt;
            return DateTime.TryParse(value?.ToString(), null, DateTimeStyles.RoundtripKind, out var parsed)
                ? parsed
                : DateTime.UtcNow;
        }
    }

    public static class GameDb
    {
        internal static readonly object SyncRoot = new object();
        private static bool _inited;

        public static string DataDir => Path.Combine(AppContext.BaseDirectory, "data");
        public static string CoversDir => Path.Combine(DataDir, "covers");
        public static string DbPath => Path.Combine(DataDir, "lunashell.db");
        internal static string ConnStr => $"Data Source={DbPath}";

        internal static SqliteConnection OpenConnection()
        {
            var conn = new SqliteConnection(ConnStr);
            conn.Open();
            return conn;
        }

        public static void Init()
        {
            lock (SyncRoot)
            {
                if (_inited) return;
                DefaultTypeMap.MatchNamesWithUnderscores = true;
                SqlMapper.AddTypeHandler(new SqliteUtcDateTimeHandler());
                Directory.CreateDirectory(DataDir);
                Directory.CreateDirectory(CoversDir);
                using var conn = OpenConnection();
                conn.Execute(@"
PRAGMA journal_mode=WAL;
CREATE TABLE IF NOT EXISTS games (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    title TEXT NOT NULL, alt_title TEXT NOT NULL DEFAULT '',
    exe_path TEXT NOT NULL DEFAULT '', exe_name TEXT NOT NULL DEFAULT '',
    launch_args TEXT NOT NULL DEFAULT '', use_le INTEGER NOT NULL DEFAULT 1,
    le_profile TEXT NOT NULL DEFAULT '', custom_launch_cmd TEXT NOT NULL DEFAULT '',
    vndb_id TEXT NOT NULL DEFAULT '', developer TEXT NOT NULL DEFAULT '',
    released TEXT NOT NULL DEFAULT '', cover_path TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '', script_file TEXT NOT NULL DEFAULT '',
    last_played_at TEXT NOT NULL DEFAULT '', created_at TEXT NOT NULL DEFAULT '',
    custom_width INTEGER NOT NULL DEFAULT 0, custom_height INTEGER NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_games_exe_name ON games(exe_name);
CREATE TABLE IF NOT EXISTS lines (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    game_id INTEGER NOT NULL DEFAULT 0, game_title TEXT NOT NULL DEFAULT '',
    time_utc TEXT NOT NULL, speaker TEXT NOT NULL DEFAULT '',
    text TEXT NOT NULL, raw_text TEXT NOT NULL DEFAULT '',
    hook_code TEXT NOT NULL DEFAULT '', hook_name TEXT NOT NULL DEFAULT '',
    speaker_hint TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS idx_lines_game_id ON lines(game_id, id DESC);");
                EnsureColumn(conn, "games", "custom_width", "INTEGER NOT NULL DEFAULT 0");
                EnsureColumn(conn, "games", "custom_height", "INTEGER NOT NULL DEFAULT 0");
                EnsureColumn(conn, "lines", "speaker_hint", "TEXT NOT NULL DEFAULT ''");
                _inited = true;
            }
        }

        private static void EnsureColumn(SqliteConnection conn, string table, string col, string defSql)
        {
            try { conn.Execute($"ALTER TABLE {table} ADD COLUMN {col} {defSql};"); }
            catch { }
        }

        public static List<GameRecord> ListGames()
        {
            Init();
            lock (SyncRoot)
            {
                using var conn = OpenConnection();
                return conn.Query<GameRecord>(@"
SELECT g.*, (SELECT COUNT(*) FROM lines l WHERE l.game_id = g.id) AS line_count
FROM games g
ORDER BY CASE WHEN g.last_played_at = '' THEN 1 ELSE 0 END, g.last_played_at DESC, g.id DESC;").AsList();
            }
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
            return !string.IsNullOrWhiteSpace(exeName)
                ? games.FirstOrDefault(g => string.Equals(g.ExeName, exeName, StringComparison.OrdinalIgnoreCase))
                : null;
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

            g.Title ??= ""; g.AltTitle ??= ""; g.ExePath ??= ""; g.ExeName ??= "";
            g.LaunchArgs ??= ""; g.LeProfile ??= ""; g.CustomLaunchCmd ??= "";
            g.VndbId ??= ""; g.Developer ??= ""; g.Released ??= "";
            g.CoverPath ??= ""; g.Description ??= ""; g.ScriptFile ??= "";
            g.LastPlayedAt ??= "";

            lock (SyncRoot)
            {
                using var conn = OpenConnection();
                string sql = g.Id <= 0
                    ? @"INSERT INTO games (title, alt_title, exe_path, exe_name, launch_args, use_le, le_profile, custom_launch_cmd,
                        vndb_id, developer, released, cover_path, description, script_file, last_played_at, created_at, custom_width, custom_height)
                        VALUES (@Title, @AltTitle, @ExePath, @ExeName, @LaunchArgs, @UseLe, @LeProfile, @CustomLaunchCmd,
                        @VndbId, @Developer, @Released, @CoverPath, @Description, @ScriptFile, @LastPlayedAt, @CreatedAt, @CustomWidth, @CustomHeight);
                        SELECT last_insert_rowid();"
                    : @"UPDATE games SET title=@Title, alt_title=@AltTitle, exe_path=@ExePath, exe_name=@ExeName, launch_args=@LaunchArgs,
                        use_le=@UseLe, le_profile=@LeProfile, custom_launch_cmd=@CustomLaunchCmd, vndb_id=@VndbId, developer=@Developer,
                        released=@Released, cover_path=@CoverPath, description=@Description, script_file=@ScriptFile, last_played_at=@LastPlayedAt,
                        custom_width=@CustomWidth, custom_height=@CustomHeight WHERE id=@Id; SELECT @Id;";
                g.Id = conn.ExecuteScalar<long>(sql, g);
                return g.Id;
            }
        }

        public static void UpdateLastPlayed(long id)
        {
            if (id <= 0) return;
            Init();
            lock (SyncRoot)
            {
                using var conn = OpenConnection();
                conn.Execute("UPDATE games SET last_played_at = @t WHERE id = @id;", new { t = DateTime.UtcNow.ToString("o"), id });
            }
        }

        public static void DeleteGame(long id)
        {
            Init();
            lock (SyncRoot)
            {
                using var conn = OpenConnection();
                conn.Execute("DELETE FROM games WHERE id = @id;", new { id });
            }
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
        public override string ToString() => string.IsNullOrEmpty(Name) ? Guid : Name;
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
                using var sc = WindowsShortcutFactory.WindowsShortcut.Load(lnkPath);
                return (sc.Path ?? "", sc.Arguments ?? "");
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

            var existingPids = new HashSet<uint>();
            foreach (var ep in Process.GetProcessesByName(exeNameNoExt))
            {
                using (ep) existingPids.Add((uint)ep.Id);
            }

            Process.Start(psi)?.Dispose();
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
                        try
                        {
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
                        finally
                        {
                            foreach (var p in procs) p.Dispose();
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

## LunaShell/GameModels.cs
```csharp
using System;
using System.IO;
using System.Linq;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LunaShell
{
    public partial class GameRecord : ObservableObject
    {
        private string _cachedCoverPath;
        private BitmapSource _cachedCoverImage;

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
        public int CustomWidth { get; set; }
        public int CustomHeight { get; set; }
        public int LineCount { get; set; }

        public string Subtitle => !string.IsNullOrWhiteSpace(AltTitle) ? AltTitle : ExeName;
        public string LaunchBadge => !string.IsNullOrWhiteSpace(CustomLaunchCmd) ? "自定义" : (UseLe ? "LE转区" : "直启");
        public string MetaLine => string.Join(" · ", new[] { Developer, Released, $"{LineCount} 句" }.Where(x => !string.IsNullOrWhiteSpace(x)));
        public override string ToString() => Title ?? "";

        public double EffectiveCoverHeight =>
            CustomHeight > 0 ? CustomHeight : Math.Clamp(SharedWebViewEnv.Config.GameCardHeight, 130, 360);

        public double EffectiveCoverWidth
        {
            get
            {
                if (CustomWidth > 0) return CustomWidth;
                double h = EffectiveCoverHeight;
                if (CoverImage is BitmapSource bmp && bmp.PixelWidth > 0 && bmp.PixelHeight > 0)
                {
                    double ratio = (double)bmp.PixelWidth / bmp.PixelHeight;
                    return Math.Round(Math.Clamp(h * ratio, h * 0.56, h * 1.85));
                }
                return Math.Round(h * 0.72);
            }
        }

        public void NotifyCardSizeChanged()
        {
            OnPropertyChanged(nameof(EffectiveCoverWidth));
            OnPropertyChanged(nameof(EffectiveCoverHeight));
        }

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
        public string SpeakerHint { get; set; } = "";
    }
}
```

## LunaShell/GlobalHotkeyHelper.cs
```csharp
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using NHotkey.Wpf;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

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

    public sealed class HotkeyRecorder : IDisposable
    {
        private const int WM_KEYDOWN = 0x0100;
        private const int WM_KEYUP = 0x0101;
        private const int WM_SYSKEYDOWN = 0x0104;
        private const int WM_SYSKEYUP = 0x0105;

        private HHOOK _hook;
        private HOOKPROC _proc;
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
        private LineDeduper _deduper;
        private long _deduperGameId = -1;
        private int _deduperWindow;

        public ObservableCollection<HistoryEntry> Items { get; } = new ObservableCollection<HistoryEntry>();
        public int Offset { get; private set; } = 0;

        public event Action Changed;

        private void InvalidateDeduper()
        {
            _deduper = null;
            _deduperGameId = -1;
        }

        private LineDeduper EnsureDeduper(long gameId)
        {
            int win = Math.Clamp(SharedWebViewEnv.Config.DbDedupWindow, 20, 2000);
            if (_deduper == null || _deduperGameId != gameId || _deduperWindow != win)
            {
                _deduper = new LineDeduper(win);
                _deduper.SeedFromDesc(LineDb.QueryRecentByGame(gameId, win));
                _deduperGameId = gameId;
                _deduperWindow = win;
            }
            return _deduper;
        }

        public void LoadFromDb(long? gameId = null, string keyword = "")
        {
            var rows = LineDb.QueryLines(gameId, keyword, MaxMemoryEntries);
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
            InvalidateDeduper();
            Offset = 0;
            Changed?.Invoke();
        }

        public bool IsDuplicateLatest(long gameId, string speaker, string text)
        {
            if (Items.Count == 0) return false;
            return Items[0].GameId == gameId && Items[0].Text == text && Items[0].Speaker == (speaker ?? "");
        }

        public bool IsDuplicateInDb(long gameId, string speaker, string text, out string reason)
        {
            reason = "";
            if (!SharedWebViewEnv.Config.EnableDbDedup)
            {
                if (IsDuplicateLatest(gameId, speaker, text))
                {
                    reason = "latest-exact";
                    return true;
                }
                return false;
            }
            return EnsureDeduper(gameId).IsDuplicate(speaker, text, out reason);
        }

        public void AddProcessed(long gameId, string gameTitle, string speaker, string text, string rawText, string hookCode, string hookName, string speakerHint = "")
        {
            speaker = (speaker ?? "").Trim();
            text = (text ?? "").Trim();
            if (string.IsNullOrEmpty(text)) return;
            if (IsDuplicateInDb(gameId, speaker, text, out _)) return;

            long id = LineDb.InsertLine(gameId, gameTitle, speaker, text, rawText, hookCode, hookName, speakerHint);
            if (_deduper != null && _deduperGameId == gameId)
                _deduper.Remember(speaker, text);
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
            LineDb.UpdateLine(id, speaker, text);
            var existing = Items.FirstOrDefault(x => x.Id == id);
            if (existing != null)
            {
                existing.Speaker = speaker ?? "";
                existing.Text = text ?? "";
                int idx = Items.IndexOf(existing);
                if (idx >= 0)
                    Items[idx] = existing;
            }
            InvalidateDeduper();
            Changed?.Invoke();
        }

        public void DeleteLineInMemory(long id)
        {
            LineDb.DeleteLine(id);
            var existing = Items.FirstOrDefault(x => x.Id == id);
            if (existing != null) Items.Remove(existing);
            InvalidateDeduper();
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
            LineDb.ClearLines(gameId);
            LoadFromDb();
        }

        public void ExportTxt(string path, long? gameId = null) => LineDb.ExportLinesTxt(path, gameId);

        public List<HistoryEntry> Filter(long? gameId, string q)
        {
            var rows = LineDb.QueryLines(gameId, q, MaxMemoryEntries);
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
using System.IO;
using System.Linq;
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
        private readonly LunaBridge32Client _bridge32 = new LunaBridge32Client();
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
                void SafeCb(Action act)
                {
                    try { act(); }
                    catch (Exception ex) { Log($"[Hook回调异常] {ex.Message}"); }
                }
                _onConn = pid => SafeCb(() => { lock (_pids) _pids.Add(pid); Log($"进程 {pid} 已连接"); OnConnected?.Invoke(pid); });
                _onDisc = pid => SafeCb(() => { lock (_pids) _pids.Remove(pid); lock (_pidArch) _pidArch.Remove(pid); Log($"进程 {pid} 已断开"); OnDisconnected?.Invoke(pid); });
                _onCreate = (hc, hn, tp, _) => SafeCb(() => OnThreadCreated?.Invoke(MakeArgs(hc, hn, tp)));
                _onDestroy = (hc, hn, tp) => SafeCb(() => OnThreadRemoved?.Invoke(MakeArgs(hc, hn, tp)));
                _onOutput = (hc, hn, tp, text) => SafeCb(() => OnOutput?.Invoke(MakeArgs(hc, hn, tp), LunaHostNative.Uni(text)));
                _onInfo = (_, log) => SafeCb(() => Log(LunaHostNative.Uni(log)));
                _onHookInsert = (pid, addr, hc) => SafeCb(() => Log($"[HookInsert] pid={pid} {addr:X} {LunaHostNative.Uni(hc)}"));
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

        private HookThreadEventArgs MakeArgs(IntPtr hc, IntPtr hn, ThreadParam tp) => new HookThreadEventArgs
        {
            Is64Bit = IsPid64(tp.processId),
            HookCode = LunaHostNative.Uni(hc),
            HookName = LunaHostNative.Utf8(hn),
            Tp = tp
        };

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
                try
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
                        var (_, msg) = NativeInjector.InjectDll(pid, dll);
                        Log($"[x64注入] {msg}");
                    }
                    else
                    {
                        var (_, msg) = _bridge32.Inject(pid);
                        Log($"[x86注入] {msg}");
                    }
                }
                catch (Exception ex)
                {
                    Log($"[附加失败 pid={pid}] {ex.Message}");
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

        public void DetachProcess(uint pid)
        {
            if (!_host64Ready || pid == 0) return;
            lock (_pids) _pids.Remove(pid);
            LunaHostNative.Luna_DetachProcess(pid);
        }

        public void DetachAll()
        {
            if (!_host64Ready) return;
            uint[] list;
            lock (_pids)
            {
                list = _pids.ToArray();
                _pids.Clear();
            }
            foreach (var p in list)
                LunaHostNative.Luna_DetachProcess(p);
        }

        public void Dispose()
        {
            try { DetachAll(); } catch { }
            _bridge32.Dispose();
        }
    }
}
```

## LunaShell/HookThreadItem.cs
```csharp
using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LunaShell
{
    public partial class HookThreadItem : ObservableObject
    {
        [ObservableProperty]
        private bool _selected;

        [ObservableProperty]
        private bool _isNameThread;

        [ObservableProperty]
        private string _latestText = "";

        private readonly Action<HookThreadItem> _onChanged;

        public HookThreadEventArgs Info { get; }
        public string Key => Info.Key;
        public string HookName => Info.HookName;
        public string HookCode => Info.HookCode;

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem> onChanged)
        {
            Info = info;
            _onChanged = onChanged;
        }

        partial void OnSelectedChanged(bool value) => _onChanged?.Invoke(this);

        partial void OnIsNameThreadChanged(bool value)
        {
            if (value && !Selected) Selected = true;
            _onChanged?.Invoke(this);
        }

        public void RestoreState(bool selected, bool isNameThread)
        {
            _isNameThread = isNameThread;
            _selected = selected || isNameThread;
            OnPropertyChanged(nameof(Selected));
            OnPropertyChanged(nameof(IsNameThread));
        }
    }
}
```

## LunaShell/JapaneseTokenizer.cs
```csharp
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using SudachiSharp;

namespace LunaShell
{
    public sealed record DisplayTokenSpan(int DisplayStart, int DisplayLength, JapaneseToken Token);

    public sealed record RubySplit(string Prefix, string KanjiCore, string CoreReading, string Suffix);

    public sealed record JapaneseToken(
        int Start,
        int Length,
        string Surface,
        string DictionaryForm,
        string NormalizedForm,
        string ReadingForm,
        string Pos)
    {
        public string BestLookupForm
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(DictionaryForm) && DictionaryForm != "*")
                    return DictionaryForm.Trim();
                if (!string.IsNullOrWhiteSpace(NormalizedForm) && NormalizedForm != "*")
                    return NormalizedForm.Trim();
                return (Surface ?? "").Trim();
            }
        }

        public bool IsSkippable
        {
            get
            {
                if (string.IsNullOrWhiteSpace(Surface)) return true;
                if (!string.IsNullOrEmpty(Pos) && (Pos.StartsWith("補助記号", StringComparison.Ordinal) || Pos.StartsWith("空白", StringComparison.Ordinal)))
                    return true;
                return Surface.All(c => char.IsWhiteSpace(c) || char.IsPunctuation(c) || char.IsSymbol(c));
            }
        }
    }

    public static class JapaneseTokenizerService
    {
        private static readonly object _sync = new object();
        private static SudachiDictionary _dict;
        private static string _loadedDictPath = "";
        private static string _statusMessage = "未加载词典";
        private static bool _loading;

        private static bool _metaProbed;
        private static PropertyInfo _propDictForm;
        private static MethodInfo _methDictForm;
        private static PropertyInfo _propPos;
        private static MethodInfo _methPos;

        public static string DefaultDictDir => Path.Combine(AppContext.BaseDirectory, "data", "sudachi");

        public static bool IsAvailable
        {
            get { lock (_sync) return _dict != null; }
        }

        public static string StatusMessage
        {
            get { lock (_sync) return _statusMessage; }
        }

        public static string ResolveDictPath()
        {
            string cfg = (SharedWebViewEnv.Config.SudachiDictPath ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(cfg))
            {
                string full = Path.IsPathRooted(cfg) ? cfg : Path.GetFullPath(cfg, AppContext.BaseDirectory);
                if (File.Exists(full)) return full;
            }

            string[] candidates =
            {
                Path.Combine(DefaultDictDir, "system_core.dic"),
                Path.Combine(DefaultDictDir, "system_small.dic"),
                Path.Combine(DefaultDictDir, "system_full.dic"),
                Path.Combine(AppContext.BaseDirectory, "sudachi", "system_core.dic"),
                Path.Combine(AppContext.BaseDirectory, "system_core.dic")
            };
            return candidates.FirstOrDefault(File.Exists) ?? "";
        }

        public static void WarmupInBackground(Action onDone = null)
        {
            if (!SharedWebViewEnv.Config.SudachiEnabled) return;
            lock (_sync)
            {
                if (_loading) return;
                _loading = true;
            }

            _ = Task.Run(() =>
            {
                try { EnsureLoaded(); }
                finally
                {
                    lock (_sync) _loading = false;
                    onDone?.Invoke();
                }
            });
        }

        public static void ReloadInBackground(Action onDone = null)
        {
            lock (_sync)
            {
                _dict = null;
                _loadedDictPath = "";
                _statusMessage = "正在加载词典...";
            }
            WarmupInBackground(onDone);
        }

        public static bool EnsureLoaded()
        {
            if (!SharedWebViewEnv.Config.SudachiEnabled)
            {
                lock (_sync) _statusMessage = "已禁用";
                return false;
            }

            string path = ResolveDictPath();
            if (string.IsNullOrEmpty(path))
            {
                lock (_sync)
                {
                    _dict = null;
                    _loadedDictPath = "";
                    _statusMessage = "未找到 Sudachi V1 词典，请将 system_core.dic 放入 data\\sudachi\\";
                }
                return false;
            }

            lock (_sync)
            {
                if (_dict != null && string.Equals(_loadedDictPath, path, StringComparison.OrdinalIgnoreCase))
                    return true;

                try
                {
                    var loaded = SudachiDictionary.Load(path);
                    _dict = loaded;
                    _loadedDictPath = path;
                    _statusMessage = $"已就绪: {Path.GetFileName(path)}";
                    AppLog.Write($"[Sudachi] 已加载词典: {path}");
                    return true;
                }
                catch (Exception ex)
                {
                    _dict = null;
                    _loadedDictPath = "";
                    _statusMessage = $"词典加载失败（需 V1 格式）: {ex.Message}";
                    AppLog.Write($"[Sudachi] 词典加载失败: {ex.Message}");
                    return false;
                }
            }
        }

        public static IReadOnlyList<JapaneseToken> Tokenize(string text)
        {
            if (string.IsNullOrEmpty(text) || !SharedWebViewEnv.Config.SudachiEnabled)
                return Array.Empty<JapaneseToken>();

            if (!EnsureLoaded())
                return Array.Empty<JapaneseToken>();

            var result = new List<JapaneseToken>();
            lock (_sync)
            {
                if (_dict == null) return result;
                int cursor = 0;
                foreach (var m in _dict.Tokenize(text))
                {
                    string surf = m.Surface ?? "";
                    if (surf.Length == 0) continue;

                    ProbeMorphemeType(m.GetType());
                    string dictForm = ReadStringMember(m, _propDictForm, _methDictForm);
                    string pos = ReadPos(m);

                    int idx = text.IndexOf(surf, cursor, StringComparison.Ordinal);
                    if (idx < 0) continue;

                    result.Add(new JapaneseToken(
                        idx,
                        surf.Length,
                        surf,
                        dictForm,
                        m.NormalizedForm ?? "",
                        m.ReadingForm ?? "",
                        pos));
                    cursor = idx + surf.Length;
                }
            }
            return result;
        }

        public static JapaneseToken FindTokenAt(IReadOnlyList<JapaneseToken> tokens, int charIndex)
        {
            if (tokens == null || tokens.Count == 0 || charIndex < 0) return null;
            for (int i = 0; i < tokens.Count; i++)
            {
                var t = tokens[i];
                if (charIndex >= t.Start && charIndex < t.Start + t.Length)
                    return t;
            }
            return null;
        }

        public static DisplayTokenSpan FindDisplayTokenAt(IReadOnlyList<DisplayTokenSpan> spans, int charIndex)
        {
            if (spans == null || spans.Count == 0 || charIndex < 0) return null;
            for (int i = 0; i < spans.Count; i++)
            {
                var s = spans[i];
                if (charIndex >= s.DisplayStart && charIndex < s.DisplayStart + s.DisplayLength)
                    return s;
            }
            return null;
        }

        public static bool ShouldInsertSpace(JapaneseToken prev, JapaneseToken next)
        {
            if (prev == null || next == null) return false;
            string a = prev.Surface ?? "";
            string b = next.Surface ?? "";
            if (a.Length == 0 || b.Length == 0) return false;

            char lastA = a[^1];
            char firstB = b[0];
            if (char.IsWhiteSpace(lastA) || char.IsWhiteSpace(firstB)) return false;
            if (lastA is '「' or '『' or '（' or '(' or '【' or '[' or '〔' or '＜' or '<' or '\n' or '\r') return false;
            if (firstB is '」' or '』' or '）' or ')' or '】' or ']' or '〔' or '〕' or '＞' or '>' or '。' or '、' or '，' or ',' or '．' or '.' or '！' or '!' or '？' or '?' or '…' or '‥' or '・' or '：' or ':' or '；' or ';' or '\n' or '\r')
                return false;
            return true;
        }

        public static (string text, List<DisplayTokenSpan> spans) BuildDisplaySpans(
            string rawText,
            IReadOnlyList<JapaneseToken> tokens,
            bool insertWordSpaces)
        {
            rawText ??= "";
            if (tokens == null || tokens.Count == 0)
                return (rawText, new List<DisplayTokenSpan>());

            var spans = new List<DisplayTokenSpan>(tokens.Count);
            if (!insertWordSpaces)
            {
                for (int i = 0; i < tokens.Count; i++)
                    spans.Add(new DisplayTokenSpan(tokens[i].Start, tokens[i].Length, tokens[i]));
                return (rawText, spans);
            }

            var sb = new StringBuilder(rawText.Length + tokens.Count);
            int prevEnd = 0;
            JapaneseToken prevTok = null;
            for (int i = 0; i < tokens.Count; i++)
            {
                var tok = tokens[i];
                if (tok.Start > prevEnd)
                {
                    sb.Append(rawText, prevEnd, tok.Start - prevEnd);
                }
                else if (prevTok != null && ShouldInsertSpace(prevTok, tok))
                {
                    sb.Append(' ');
                }

                int dStart = sb.Length;
                sb.Append(tok.Surface);
                spans.Add(new DisplayTokenSpan(dStart, tok.Surface.Length, tok));
                prevEnd = tok.Start + tok.Length;
                prevTok = tok;
            }
            if (prevEnd < rawText.Length)
                sb.Append(rawText, prevEnd, rawText.Length - prevEnd);

            return (sb.ToString(), spans);
        }

        public static bool IsKanji(char c) =>
            (c >= '\u4E00' && c <= '\u9FFF') ||
            (c >= '\u3400' && c <= '\u4DBF') ||
            c is '々' or '〆';

        public static bool HasKanji(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
                if (IsKanji(s[i])) return true;
            return false;
        }

        public static char ToHiraganaChar(char c) =>
            (c >= '\u30A1' && c <= '\u30F6') ? (char)(c - 0x60) : c;

        public static string ToHiragana(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            var chars = new char[s.Length];
            for (int i = 0; i < s.Length; i++)
                chars[i] = ToHiraganaChar(s[i]);
            return new string(chars);
        }

        public static RubySplit SplitRuby(string surface, string katakanaReading)
        {
            surface ??= "";
            string hira = ToHiragana(katakanaReading);
            if (string.IsNullOrWhiteSpace(surface) || string.IsNullOrWhiteSpace(hira) || !HasKanji(surface))
                return new RubySplit("", "", "", surface);

            if (string.Equals(ToHiragana(surface), hira, StringComparison.Ordinal))
                return new RubySplit("", "", "", surface);

            int p = 0;
            while (p < surface.Length && p < hira.Length &&
                   !IsKanji(surface[p]) && ToHiraganaChar(surface[p]) == hira[p])
            {
                p++;
            }

            int s = 0;
            while (s < surface.Length - p && s < hira.Length - p)
            {
                char sc = surface[^(s + 1)];
                char rc = hira[^(s + 1)];
                if (IsKanji(sc) || ToHiraganaChar(sc) != rc) break;
                s++;
            }

            string prefix = surface[..p];
            string kanjiCore = surface[p..(surface.Length - s)];
            string coreReading = hira[p..(hira.Length - s)];
            string suffix = surface[(surface.Length - s)..];

            if (string.IsNullOrEmpty(kanjiCore) || string.IsNullOrEmpty(coreReading) || !HasKanji(kanjiCore))
                return new RubySplit("", surface, hira, "");

            return new RubySplit(prefix, kanjiCore, coreReading, suffix);
        }

        private static void ProbeMorphemeType(Type t)
        {
            if (_metaProbed) return;
            _metaProbed = true;
            const BindingFlags flags = BindingFlags.Public | BindingFlags.Instance;
            _propDictForm = t.GetProperty("DictionaryForm", flags);
            if (_propDictForm == null) _methDictForm = t.GetMethod("DictionaryForm", flags, null, Type.EmptyTypes, null);
            _propPos = t.GetProperty("PartOfSpeech", flags);
            if (_propPos == null) _methPos = t.GetMethod("PartOfSpeech", flags, null, Type.EmptyTypes, null);
        }

        private static string ReadStringMember(object obj, PropertyInfo prop, MethodInfo meth)
        {
            try
            {
                if (prop != null) return prop.GetValue(obj)?.ToString() ?? "";
                if (meth != null) return meth.Invoke(obj, null)?.ToString() ?? "";
            }
            catch { }
            return "";
        }

        private static string ReadPos(object obj)
        {
            try
            {
                object val = _propPos != null ? _propPos.GetValue(obj) : _methPos?.Invoke(obj, null);
                if (val == null) return "";
                if (val is string s) return s;
                if (val is IEnumerable en)
                {
                    var parts = new List<string>();
                    foreach (var item in en)
                    {
                        string str = item?.ToString();
                        if (!string.IsNullOrEmpty(str)) parts.Add(str);
                    }
                    return string.Join(",", parts);
                }
                return val.ToString() ?? "";
            }
            catch { return ""; }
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

    <!-- ContextMenu / MenuItem / Separator -->
    <Style TargetType="ContextMenu">
        <Setter Property="Background" Value="{StaticResource JbBgPanel}" />
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="BorderBrush" Value="#43454A" />
        <Setter Property="BorderThickness" Value="1" />
        <Setter Property="Padding" Value="0,4" />
        <Setter Property="SnapsToDevicePixels" Value="True" />
        <Setter Property="HasDropShadow" Value="True" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="ContextMenu">
                    <Border Margin="8" Background="{TemplateBinding Background}"
                            BorderBrush="{TemplateBinding BorderBrush}"
                            BorderThickness="{TemplateBinding BorderThickness}"
                            CornerRadius="7" Padding="{TemplateBinding Padding}">
                        <Border.Effect>
                            <DropShadowEffect BlurRadius="14" ShadowDepth="4" Opacity="0.45" Color="#000000" />
                        </Border.Effect>
                        <StackPanel IsItemsHost="True" KeyboardNavigation.DirectionalNavigation="Cycle" />
                    </Border>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style x:Key="{x:Static MenuItem.SeparatorStyleKey}" TargetType="Separator">
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="Separator">
                    <Border Height="1" Margin="8,4" Background="{StaticResource JbBorder}" SnapsToDevicePixels="True" />
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <Style TargetType="MenuItem">
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="FontSize" Value="12.5" />
        <Setter Property="Padding" Value="12,5" />
        <Setter Property="Cursor" Value="Hand" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="MenuItem">
                    <Border x:Name="bd" Margin="4,1" Padding="{TemplateBinding Padding}"
                            CornerRadius="4" Background="Transparent">
                        <Grid>
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width="*" />
                                <ColumnDefinition Width="Auto" />
                            </Grid.ColumnDefinitions>
                            <ContentPresenter Grid.Column="0" ContentSource="Header"
                                              RecognizesAccessKey="True" VerticalAlignment="Center" />
                            <TextBlock x:Name="gesture" Grid.Column="1"
                                       Text="{TemplateBinding InputGestureText}"
                                       Foreground="{StaticResource JbTextMuted}"
                                       FontSize="11.5" Margin="20,0,0,0"
                                       VerticalAlignment="Center" />
                        </Grid>
                    </Border>
                    <ControlTemplate.Triggers>
                        <Trigger Property="InputGestureText" Value="">
                            <Setter TargetName="gesture" Property="Visibility" Value="Collapsed" />
                        </Trigger>
                        <Trigger Property="IsHighlighted" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="{StaticResource JbBgSelected}" />
                            <Setter Property="Foreground" Value="#FFFFFF" />
                        </Trigger>
                        <Trigger Property="IsEnabled" Value="False">
                            <Setter Property="Opacity" Value="0.42" />
                        </Trigger>
                    </ControlTemplate.Triggers>
                </ControlTemplate>
            </Setter.Value>
        </Setter>
    </Style>

    <ContextMenu x:Key="JbReadOnlyTextContextMenu" x:Shared="False"
                 Background="{StaticResource JbBgPanel}"
                 Foreground="{StaticResource JbText}"
                 BorderBrush="#43454A"
                 BorderThickness="1">
        <MenuItem Header="复制"
                  Command="ApplicationCommands.Copy"
                  CommandTarget="{Binding PlacementTarget, RelativeSource={RelativeSource AncestorType=ContextMenu}}" />
        <MenuItem Header="全选"
                  Command="ApplicationCommands.SelectAll"
                  CommandTarget="{Binding PlacementTarget, RelativeSource={RelativeSource AncestorType=ContextMenu}}" />
    </ContextMenu>

    <!-- Read-only selectable text (looks like TextBlock, supports drag-select & Ctrl+C) -->
    <Style x:Key="JbReadOnlyText" TargetType="TextBox">
        <Setter Property="IsReadOnly" Value="True" />
        <Setter Property="IsReadOnlyCaretVisible" Value="False" />
        <Setter Property="Background" Value="Transparent" />
        <Setter Property="BorderThickness" Value="0" />
        <Setter Property="Padding" Value="0" />
        <Setter Property="Margin" Value="0" />
        <Setter Property="Foreground" Value="{StaticResource JbText}" />
        <Setter Property="SelectionBrush" Value="{StaticResource JbAccent}" />
        <Setter Property="VerticalContentAlignment" Value="Center" />
        <Setter Property="HorizontalScrollBarVisibility" Value="Hidden" />
        <Setter Property="VerticalScrollBarVisibility" Value="Hidden" />
        <Setter Property="Cursor" Value="IBeam" />
        <Setter Property="ContextMenu" Value="{StaticResource JbReadOnlyTextContextMenu}" />
        <Setter Property="Template">
            <Setter.Value>
                <ControlTemplate TargetType="TextBox">
                    <ScrollViewer x:Name="PART_ContentHost" Margin="0" Padding="{TemplateBinding Padding}"
                                  Background="{TemplateBinding Background}"
                                  VerticalAlignment="{TemplateBinding VerticalContentAlignment}"
                                  HorizontalScrollBarVisibility="{TemplateBinding HorizontalScrollBarVisibility}"
                                  VerticalScrollBarVisibility="{TemplateBinding VerticalScrollBarVisibility}"
                                  Focusable="False" />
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
                        <Trigger Property="IsSelected" Value="True">
                            <Setter TargetName="bd" Property="Background" Value="#253450" />
                        </Trigger>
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
                        <ContentPresenter x:Name="ContentSite" IsHitTestVisible="False" Margin="9,4,22,4"
                                          VerticalAlignment="Center" HorizontalAlignment="Left"
                                          Content="{TemplateBinding SelectionBoxItem}"
                                          ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}"
                                          ContentTemplateSelector="{TemplateBinding ItemTemplateSelector}"
                                          ContentStringFormat="{TemplateBinding SelectionBoxItemStringFormat}" />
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
        <Setter Property="HorizontalContentAlignment" Value="Stretch" />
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

## LunaShell/LineDb.cs
```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Dapper;

namespace LunaShell
{
    public static class LineDb
    {
        public static long InsertLine(long gameId, string gameTitle, string speaker, string text, string rawText, string hookCode, string hookName, string speakerHint = "")
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                return conn.ExecuteScalar<long>(@"
INSERT INTO lines (game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name, speaker_hint)
VALUES (@gid, @gt, @t, @sp, @tx, @raw, @hc, @hn, @sh);
SELECT last_insert_rowid();",
                    new
                    {
                        gid = gameId, gt = gameTitle ?? "", t = DateTime.UtcNow,
                        sp = speaker ?? "", tx = text ?? "", raw = rawText ?? "",
                        hc = hookCode ?? "", hn = hookName ?? "", sh = speakerHint ?? ""
                    });
            }
        }

        public static List<DbLine> QueryLines(long? gameId, string keyword, int limit = 1000)
        {
            GameDb.Init();
            keyword = (keyword ?? "").Trim();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                var sb = new StringBuilder("SELECT * FROM lines WHERE 1=1");
                if (gameId.HasValue && gameId.Value > 0) sb.Append(" AND game_id = @gid");
                if (!string.IsNullOrEmpty(keyword)) sb.Append(" AND (text LIKE @kw OR speaker LIKE @kw)");
                sb.Append(" ORDER BY id DESC LIMIT @lim;");
                return conn.Query<DbLine>(sb.ToString(), new { gid = gameId ?? 0, kw = $"%{keyword}%", lim = limit }).AsList();
            }
        }

        public static void UpdateLine(long id, string speaker, string text)
        {
            if (id <= 0) return;
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                conn.Execute("UPDATE lines SET speaker = @sp, text = @tx WHERE id = @id;", new { sp = speaker ?? "", tx = text ?? "", id });
            }
        }

        public static void DeleteLine(long id)
        {
            if (id <= 0) return;
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                conn.Execute("DELETE FROM lines WHERE id = @id;", new { id });
            }
        }

        public static void ApplyBatchChanges(IEnumerable<(long id, string speaker, string text)> updates, IEnumerable<long> deletes)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                using var tx = conn.BeginTransaction();
                foreach (var (id, speaker, text) in updates)
                    conn.Execute("UPDATE lines SET speaker = @sp, text = @tx WHERE id = @id;", new { sp = speaker ?? "", tx = text ?? "", id }, tx);
                foreach (var id in deletes)
                    conn.Execute("DELETE FROM lines WHERE id = @id;", new { id }, tx);
                tx.Commit();
            }
        }

        public static List<DbLine> QueryLinesForGameAsc(long gameId)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                return conn.Query<DbLine>("SELECT * FROM lines WHERE game_id = @gid ORDER BY id ASC;", new { gid = gameId }).AsList();
            }
        }

        public static List<DbLine> QueryRecentByGame(long gameId, int limit = 500)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                return conn.Query<DbLine>("SELECT * FROM lines WHERE game_id = @gid ORDER BY id DESC LIMIT @lim;", new { gid = gameId, lim = limit }).AsList();
            }
        }

        public static List<long> ListGameIds()
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                return conn.Query<long>("SELECT DISTINCT game_id FROM lines ORDER BY game_id ASC;").AsList();
            }
        }

        public static void ClearLines(long? gameId)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                if (gameId.HasValue && gameId.Value > 0)
                    conn.Execute("DELETE FROM lines WHERE game_id = @gid;", new { gid = gameId.Value });
                else
                    conn.Execute("DELETE FROM lines;");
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

## LunaShell/LineDeduper.cs
```csharp
using System;
using System.Collections.Generic;
using System.Linq;

namespace LunaShell
{
    public sealed class LineDeduper
    {
        private const int GramLen = 8;

        private sealed record Entry(
            string FullCompact,
            string TextCompact,
            int TextMeaningful,
            int FullMeaningful,
            string[] Grams);

        private readonly int _windowSize;
        private readonly List<Entry> _recent = new List<Entry>();
        private readonly Dictionary<string, int> _gramCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private int _lastMatchedIndex = -1;
        private int _nonDupStreak;

        public LineDeduper(int windowSize = 500)
        {
            _windowSize = Math.Clamp(windowSize, 20, 2000);
        }

        public void SeedFromDesc(IEnumerable<DbLine> rowsDesc)
        {
            _recent.Clear();
            _gramCounts.Clear();
            _lastMatchedIndex = -1;
            _nonDupStreak = 0;
            if (rowsDesc == null) return;
            foreach (var r in rowsDesc.Reverse())
                RememberInternal(r.Speaker, r.Text, resetScrollState: false);
        }

        public void Remember(string speaker, string text) => RememberInternal(speaker, text, resetScrollState: true);

        private void RememberInternal(string speaker, string text, bool resetScrollState)
        {
            string textCompact = Compact(text);
            if (textCompact.Length == 0) return;
            string full = string.Concat(speaker ?? "", text ?? "");
            string fullCompact = Compact(full);
            string[] grams = BuildGrams(textCompact, fullCompact);
            foreach (var g in grams)
                _gramCounts[g] = _gramCounts.TryGetValue(g, out int cnt) ? cnt + 1 : 1;

            _recent.Add(new Entry(fullCompact, textCompact, CountMeaningful(text), CountMeaningful(full), grams));
            if (_recent.Count > _windowSize)
            {
                var evicted = _recent[0];
                _recent.RemoveAt(0);
                foreach (var g in evicted.Grams)
                {
                    if (_gramCounts.TryGetValue(g, out int cnt))
                    {
                        if (cnt <= 1) _gramCounts.Remove(g);
                        else _gramCounts[g] = cnt - 1;
                    }
                }
                if (_lastMatchedIndex >= 0) _lastMatchedIndex--;
            }

            if (resetScrollState)
            {
                _nonDupStreak++;
                if (_nonDupStreak >= 2)
                    _lastMatchedIndex = -1;
            }
        }

        public bool IsDuplicate(string speaker, string text, out string reason)
        {
            reason = "";
            if (_recent.Count == 0) return false;

            string textCompact = Compact(text);
            if (textCompact.Length == 0) return false;

            string full = string.Concat(speaker ?? "", text ?? "");
            string fullCompact = Compact(full);
            int textMeaningful = CountMeaningful(text);

            // 1. 紧接上一条完全重复（含短句/标点）
            var latest = _recent[^1];
            if (latest.TextCompact == textCompact && (latest.FullCompact == fullCompact || string.IsNullOrEmpty(speaker)))
            {
                MarkMatched(_recent.Count - 1);
                reason = "latest-exact";
                return true;
            }

            if (textMeaningful == 0) return false;

            // 2. 单句完全重放（连续上下翻阅 + 近期 30 句 + 全窗口长句）
            int recentStart = Math.Max(0, _recent.Count - 30);
            for (int i = _recent.Count - 1; i >= 0; i--)
            {
                var e = _recent[i];
                bool exact = e.TextCompact == textCompact || e.FullCompact == fullCompact || e.FullCompact == textCompact;
                if (!exact) continue;

                // 连续翻阅历史记录（相邻 ±4 条内），短句（如「ふむ……」「むむ！」）同样拦截
                if (_lastMatchedIndex >= 0 && Math.Abs(i - _lastMatchedIndex) <= 4 && textMeaningful >= 2)
                {
                    MarkMatched(i);
                    reason = "backlog-scroll";
                    return true;
                }
                if (i >= recentStart && (textMeaningful >= 6 || (textMeaningful >= 5 && textCompact.Length >= 7)))
                {
                    MarkMatched(i);
                    reason = "recent-replay";
                    return true;
                }
                if (textMeaningful >= 12)
                {
                    MarkMatched(i);
                    reason = "db-exact";
                    return true;
                }
            }

            // 3. 历史短句自重复拼接（如「ふむ……」　「ふむ……」重复出现）
            if (IsRepeatedKnownUnit(textCompact, out int repIdx, out reason) ||
                (fullCompact != textCompact && IsRepeatedKnownUnit(fullCompact, out repIdx, out reason)))
            {
                MarkMatched(repIdx);
                return true;
            }

            // 4. 多句拼接回文（Backlog 整屏爆发）与单句重复/带噪回放覆盖率检测
            string incoming = fullCompact;
            var covered = new bool[incoming.Length];
            int distinctLines = 0;
            int maxSingleKeyMeaningful = 0;
            int maxSingleMatchCount = 0;
            int firstMatchedIdx = -1;

            for (int i = _recent.Count - 1; i >= 0; i--)
            {
                var e = _recent[i];
                bool lineMatched = false;

                bool fullEligible = e.FullMeaningful >= 3 || e.FullCompact.Length >= 4;
                if (fullEligible && e.FullCompact.Length <= incoming.Length &&
                    MarkMatches(incoming, e.FullCompact, covered, out int newFull, out int cntFull))
                {
                    if (newFull >= 4 || newFull * 2 >= e.FullCompact.Length) lineMatched = true;
                    if (e.FullMeaningful > maxSingleKeyMeaningful)
                    {
                        maxSingleKeyMeaningful = e.FullMeaningful;
                        maxSingleMatchCount = cntFull;
                    }
                    else if (e.FullMeaningful == maxSingleKeyMeaningful && cntFull > maxSingleMatchCount)
                    {
                        maxSingleMatchCount = cntFull;
                    }
                }

                bool textEligible = e.TextMeaningful >= 3 || e.TextCompact.Length >= 4;
                if (e.TextCompact != e.FullCompact && textEligible && e.TextCompact.Length <= incoming.Length &&
                    MarkMatches(incoming, e.TextCompact, covered, out int newText, out int cntText))
                {
                    if (newText >= 4 || newText * 2 >= e.TextCompact.Length) lineMatched = true;
                    if (e.TextMeaningful > maxSingleKeyMeaningful)
                    {
                        maxSingleKeyMeaningful = e.TextMeaningful;
                        maxSingleMatchCount = cntText;
                    }
                    else if (e.TextMeaningful == maxSingleKeyMeaningful && cntText > maxSingleMatchCount)
                    {
                        maxSingleMatchCount = cntText;
                    }
                }

                if (lineMatched)
                {
                    distinctLines++;
                    if (firstMatchedIdx < 0) firstMatchedIdx = i;
                }
            }

            if (distinctLines > 0)
            {
                ComputeCoverage(incoming, covered, out int coveredChars, out int coveredMeaningful);
                double coverage = (double)coveredChars / incoming.Length;

                // 命中 >=2 条且覆盖有效字 >=32（即使其中夹杂注音差异句或被截断的新句），判定为 Backlog 整屏回文
                if (distinctLines >= 2 && coveredMeaningful >= 32)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-{distinctLines}lines-{coveredMeaningful}ch";
                    return true;
                }
                if (distinctLines >= 2 && coverage >= 0.70 && coveredMeaningful >= 12)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-{distinctLines}lines-{coverage:P0}";
                    return true;
                }
                if (distinctLines >= 3 && coverage >= 0.55 && coveredMeaningful >= 16)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-{distinctLines}lines-{coverage:P0}";
                    return true;
                }
                if (distinctLines >= 2 && coverage >= 0.85 && coveredChars >= 8)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-{distinctLines}lines-{coverage:P0}";
                    return true;
                }
                if (maxSingleKeyMeaningful >= 12 && coverage >= 0.80)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = $"backlog-1line-{coverage:P0}";
                    return true;
                }
                if (maxSingleMatchCount >= 2 && maxSingleKeyMeaningful >= 6 && coverage >= 0.90)
                {
                    MarkMatched(firstMatchedIdx);
                    reason = "backlog-repeat";
                    return true;
                }
            }

            // 5. 8-gram 滑窗容错覆盖率检测（解决中间漏抓注音词如「反物」「駕籠」或被拆行导致整句匹配失效）
            if (incoming.Length >= 14 && _gramCounts.Count > 0)
            {
                bool anyGramHit = false;
                for (int i = 0; i <= incoming.Length - GramLen; i++)
                {
                    bool allCovered = true;
                    for (int j = i; j < i + GramLen; j++)
                    {
                        if (!covered[j]) { allCovered = false; break; }
                    }
                    if (allCovered) continue;

                    string gram = incoming.Substring(i, GramLen);
                    if (_gramCounts.ContainsKey(gram))
                    {
                        anyGramHit = true;
                        for (int j = i; j < i + GramLen; j++)
                            covered[j] = true;
                    }
                }

                if (anyGramHit)
                {
                    ComputeCoverage(incoming, covered, out int gramChars, out int gramMeaningful);
                    double gramCoverage = (double)gramChars / incoming.Length;
                    if ((gramCoverage >= 0.72 && gramMeaningful >= 12) ||
                        (incoming.Length >= 40 && gramCoverage >= 0.65 && gramMeaningful >= 24))
                    {
                        _nonDupStreak = 0;
                        reason = $"backlog-ngram-{gramCoverage:P0}";
                        return true;
                    }
                }
            }

            // 6. 被屏幕截断的长句片段（完全落入已有历史台词内部）
            if (textMeaningful >= 12)
            {
                for (int i = _recent.Count - 1; i >= 0; i--)
                {
                    var e = _recent[i];
                    if (e.TextCompact.Length > textCompact.Length &&
                        e.TextCompact.Contains(textCompact, StringComparison.Ordinal))
                    {
                        MarkMatched(i);
                        reason = "backlog-clipped";
                        return true;
                    }
                    if (e.FullCompact.Length > fullCompact.Length &&
                        e.FullCompact.Contains(fullCompact, StringComparison.Ordinal))
                    {
                        MarkMatched(i);
                        reason = "backlog-clipped";
                        return true;
                    }
                }
            }

            return false;
        }

        private void MarkMatched(int idx)
        {
            _lastMatchedIndex = idx;
            _nonDupStreak = 0;
        }

        private bool IsRepeatedKnownUnit(string incoming, out int matchedIdx, out string reason)
        {
            matchedIdx = -1;
            reason = "";
            int len = incoming.Length;
            if (len < 4) return false;

            for (int reps = 2; reps <= 6; reps++)
            {
                if (len % reps != 0) continue;
                int uLen = len / reps;
                if (uLen < 2) break;

                bool allSame = true;
                for (int r = 1; r < reps; r++)
                {
                    if (!incoming.AsSpan(0, uLen).SequenceEqual(incoming.AsSpan(r * uLen, uLen)))
                    {
                        allSame = false;
                        break;
                    }
                }
                if (!allSame) continue;

                string unit = incoming.Substring(0, uLen);
                if (CountMeaningful(unit) < 2) continue;
                for (int i = _recent.Count - 1; i >= 0; i--)
                {
                    if (_recent[i].TextCompact == unit || _recent[i].FullCompact == unit)
                    {
                        matchedIdx = i;
                        reason = $"backlog-repeat-x{reps}";
                        return true;
                    }
                }
            }
            return false;
        }

        public static List<(DbLine Line, string Reason)> ScanGameDuplicates(long gameId, int windowSize = 500)
        {
            var rows = LineDb.QueryLinesForGameAsc(gameId);
            var deduper = new LineDeduper(windowSize);
            var hits = new List<(DbLine Line, string Reason)>();
            foreach (var row in rows)
            {
                if (deduper.IsDuplicate(row.Speaker, row.Text, out string reason))
                    hits.Add((row, reason));
                else
                    deduper.Remember(row.Speaker, row.Text);
            }
            return hits;
        }

        public static List<(DbLine Line, string Reason)> ScanAllGamesDuplicates(int windowSize = 500)
        {
            var all = new List<(DbLine Line, string Reason)>();
            foreach (var gid in LineDb.ListGameIds())
                all.AddRange(ScanGameDuplicates(gid, windowSize));
            return all;
        }

        private static string[] BuildGrams(string textCompact, string fullCompact)
        {
            if (textCompact.Length < GramLen && fullCompact.Length < GramLen)
                return Array.Empty<string>();
            var set = new HashSet<string>(StringComparer.Ordinal);
            AddGrams(set, textCompact);
            if (fullCompact != textCompact) AddGrams(set, fullCompact);
            return set.Count == 0 ? Array.Empty<string>() : set.ToArray();
        }

        private static void AddGrams(HashSet<string> set, string s)
        {
            if (s.Length < GramLen) return;
            for (int i = 0; i <= s.Length - GramLen; i++)
            {
                string gram = s.Substring(i, GramLen);
                if (CountMeaningful(gram) >= 4)
                    set.Add(gram);
            }
        }

        private static void ComputeCoverage(string incoming, bool[] covered, out int coveredChars, out int coveredMeaningful)
        {
            coveredChars = 0;
            coveredMeaningful = 0;
            for (int i = 0; i < covered.Length; i++)
            {
                if (!covered[i]) continue;
                coveredChars++;
                if (!IsPunctOnlyChar(incoming[i])) coveredMeaningful++;
            }
        }

        private static bool MarkMatches(string incoming, string candidate, bool[] covered, out int newlyCovered, out int matchCount)
        {
            newlyCovered = 0;
            matchCount = 0;
            int idx = incoming.IndexOf(candidate, 0, StringComparison.Ordinal);
            while (idx >= 0)
            {
                matchCount++;
                for (int i = idx; i < idx + candidate.Length; i++)
                {
                    if (!covered[i])
                    {
                        covered[i] = true;
                        newlyCovered++;
                    }
                }
                idx = incoming.IndexOf(candidate, idx + candidate.Length, StringComparison.Ordinal);
            }
            return matchCount > 0;
        }

        private static string Compact(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            char[] buf = new char[s.Length];
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!IsNoiseChar(c)) buf[n++] = c;
            }
            return n == 0 ? "" : new string(buf, 0, n);
        }

        private static int CountMeaningful(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int n = 0;
            for (int i = 0; i < s.Length; i++)
            {
                if (!IsPunctOnlyChar(s[i])) n++;
            }
            return n;
        }

        private static bool IsNoiseChar(char c) =>
            char.IsWhiteSpace(c) || c is '\u3000' or '\u200B' or '\uFEFF'
            or '「' or '」' or '『' or '』' or '【' or '】' or '〔' or '〕'
            or '：' or ':' or '｜' or '|' or '─' or '―';

        private static bool IsPunctOnlyChar(char c) =>
            IsNoiseChar(c) || c is '…' or '‥' or '・' or 'ー' or '〜' or '~' or '～'
            or '。' or '、' or '，' or '．' or '.' or ',' or '！' or '!' or '？' or '?'
            or '；' or ';' or '（' or '）' or '(' or ')' or '-' or '－' or '—';
    }
}
```

## LunaShell/LunaBridge32Client.cs
```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace LunaShell
{
    internal sealed class LunaBridge32Client : IDisposable
    {
        private Process _bridge32;
        private readonly object _lock = new object();

        public (bool ok, string msg) Inject(uint pid)
        {
            lock (_lock)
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

        public void Dispose()
        {
            lock (_lock)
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
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <ApplicationManifest>app.manifest</ApplicationManifest>
  </PropertyGroup>
  <ItemGroup>
    <AdditionalFiles Include="NativeMethods.txt" />
    <AdditionalFiles Include="NativeMethods.json" />
    <PackageReference Include="Microsoft.Windows.CsWin32" Version="0.3.382" PrivateAssets="all" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.4.2" />
    <PackageReference Include="Dapper" Version="2.1.100" />
    <PackageReference Include="H.NotifyIcon.Wpf" Version="2.4.1" />
    <PackageReference Include="Jint" Version="4.19.0" />
    <PackageReference Include="Microsoft.Data.Sqlite" Version="11.0.1" />
    <PackageReference Include="NAudio" Version="2.2.1" />
    <PackageReference Include="NAudio.Vorbis" Version="1.5.0" />
    <PackageReference Include="NHotkey.Wpf" Version="4.0.0" />
    <PackageReference Include="NWaves" Version="0.9.6" />
    <PackageReference Include="Serilog" Version="4.4.2" />
    <PackageReference Include="Serilog.Sinks.File" Version="8.0.0" />
    <PackageReference Include="SharedWebView" Version="1.0.0" />
    <PackageReference Include="SudachiSharp" Version="0.1.0" />
    <PackageReference Include="WindowsShortcutFactory" Version="1.2.0" />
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

## LunaShell/MagpieInterop.cs
```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using LunaHookCore;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.WindowsAndMessaging;

namespace LunaShell
{
    public static class MagpieInterop
    {
        public const string MagpieWindowClass = "Window_Magpie_967EB565-6F73-4E94-AE53-00CC42592A22";
        public static readonly uint WM_MAGPIE_SCALINGCHANGED = PInvoke.RegisterWindowMessage("MagpieScalingChanged");

        private const long WS_EX_NOACTIVATE = 0x08000000L;

        public static unsafe void AllowMagpieMessages(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || WM_MAGPIE_SCALINGCHANGED == 0) return;
            try
            {
                PInvoke.ChangeWindowMessageFilterEx(
                    new HWND(hwnd),
                    WM_MAGPIE_SCALINGCHANGED,
                    WINDOW_MESSAGE_FILTER_ACTION.MSGFLT_ALLOW,
                    null);
            }
            catch { }
        }

        public static unsafe IntPtr FindMagpieWindow() => (IntPtr)PInvoke.FindWindow(MagpieWindowClass, null).Value;

        public static bool IsMagpieScaling() => !PInvoke.FindWindow(MagpieWindowClass, null).IsNull;

        public static void EnsureTopmostNoActivate(IntPtr hwnd)
        {
            var h = new HWND(hwnd);
            if (h.IsNull || !PInvoke.IsWindow(h)) return;
            PInvoke.SetWindowPos(
                h, new HWND(new IntPtr(-1)), 0, 0, 0, 0,
                SET_WINDOW_POS_FLAGS.SWP_NOMOVE | SET_WINDOW_POS_FLAGS.SWP_NOSIZE | SET_WINDOW_POS_FLAGS.SWP_NOACTIVATE);
        }

        public static void SetNoActivate(IntPtr hwnd, bool enable)
        {
            var h = new HWND(hwnd);
            if (h.IsNull || !PInvoke.IsWindow(h)) return;
            long style = PInvoke.GetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
            if (enable) style |= WS_EX_NOACTIVATE;
            else style &= ~WS_EX_NOACTIVATE;
            PInvoke.SetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (nint)style);
        }

        public static string DetectMagpiePath()
        {
            var cfg = SharedWebViewEnv.Config.MagpiePath;
            if (!string.IsNullOrWhiteSpace(cfg) && File.Exists(cfg))
                return cfg;
            try
            {
                var procs = Process.GetProcessesByName("Magpie");
                try
                {
                    foreach (var p in procs)
                    {
                        string exe = NativeInjector.GetProcessExePath((uint)p.Id);
                        if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
                            return exe;
                    }
                }
                finally
                {
                    foreach (var p in procs) p.Dispose();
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

        public static async Task<bool> TriggerMagpieAsync(long gameHwnd, Action<string> log = null)
        {
            string hotkey = SharedWebViewEnv.Config.MagpieHotkey;
            if (string.IsNullOrWhiteSpace(hotkey)) hotkey = "Win+Shift+A";

            var runningMagpie = Process.GetProcessesByName("Magpie");
            bool magpieRunning = runningMagpie.Length > 0;
            foreach (var p in runningMagpie) p.Dispose();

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
                    using var _ = Process.Start(new ProcessStartInfo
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

            if (gameHwnd != 0 && Win32.IsWindow(new IntPtr(gameHwnd)))
            {
                Win32.Restore(gameHwnd);
                await Task.Delay(140);
            }

            await Task.Run(() => Win32.SendShortcutSync(hotkey));
            log?.Invoke($"[Magpie] 已发送缩放热键: {hotkey}");
            return true;
        }
    }
}
```

## LunaShell/NasalInpainter.cs
```csharp
using System;
using System.IO;
using System.Linq;
using NAudio.Dsp;
using NWaves.Features;
using NWaves.Signals;

namespace LunaShell
{
    public static class NasalInpainter
    {
        public static string WordBankDir => Path.Combine(AppContext.BaseDirectory, "data", "voice_bank");

        public static bool TryLoadWordBankSample(string restoredText, out float[] samples, out int sampleRate, out string matchedWord)
        {
            samples = null;
            sampleRate = 0;
            matchedWord = "";
            if (string.IsNullOrWhiteSpace(restoredText) || !Directory.Exists(WordBankDir)) return false;

            string[] exts = { ".wav", ".ogg", ".mp3" };
            var candidates = Directory.GetFiles(WordBankDir)
                .Where(f => exts.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .Select(f => new { Path = f, Word = Path.GetFileNameWithoutExtension(f) })
                .Where(x => !string.IsNullOrWhiteSpace(x.Word) && restoredText.IndexOf(x.Word, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(x => x.Word.Length)
                .ToList();

            if (candidates.Count == 0) return false;
            try
            {
                var pick = candidates[0];
                (samples, sampleRate) = BleepDetector.LoadMonoSamples(pick.Path);
                matchedWord = pick.Word;
                return samples != null && samples.Length > 0;
            }
            catch (Exception ex)
            {
                AppLog.Write($"[VoiceBank] 读取样本失败: {ex.Message}");
                return false;
            }
        }

        public static float[] SynthesizeNasalFill(float[] mono, int sampleRate, double startMs, double endMs)
        {
            int sIdx = Math.Clamp((int)(startMs / 1000.0 * sampleRate), 0, mono.Length);
            int eIdx = Math.Clamp((int)(endMs / 1000.0 * sampleRate), sIdx, mono.Length);
            int spanLen = eIdx - sIdx;
            if (spanLen <= 0) return Array.Empty<float>();

            int winLen = Math.Min((int)(0.055 * sampleRate), Math.Max(128, mono.Length));
            int leftStart = Math.Max(0, sIdx - winLen);
            int rightEnd = Math.Min(mono.Length, eIdx + winLen);

            double leftRms = ComputeRms(mono, leftStart, sIdx);
            double rightRms = ComputeRms(mono, eIdx, rightEnd);
            bool useLeft = (sIdx - leftStart) >= 64 && leftRms >= rightRms * 0.55;
            int donorStart = useLeft ? leftStart : eIdx;
            int donorEnd = useLeft ? sIdx : rightEnd;

            if (donorEnd - donorStart < 64)
                return new float[spanLen];

            int period = EstimatePitchPeriod(mono, sampleRate, donorStart, donorEnd);
            int cycleLen = Math.Min(period, donorEnd - donorStart);
            int cStart = useLeft ? (donorEnd - cycleLen) : donorStart;

            var cycle = new float[cycleLen];
            double mean = 0;
            for (int i = 0; i < cycleLen; i++) { cycle[i] = mono[cStart + i]; mean += cycle[i]; }
            mean /= cycleLen;
            for (int i = 0; i < cycleLen; i++) cycle[i] -= (float)mean;

            // 相位连续重叠相加 (25% OLA)，把原声优基频周期平滑铺满缺口
            var fill = new float[spanLen];
            int hop = Math.Max(16, (int)(cycleLen * 0.75));
            int overlap = Math.Max(1, cycleLen - hop);
            int pos = 0;
            while (pos < spanLen)
            {
                for (int i = 0; i < cycleLen && pos + i < spanLen; i++)
                {
                    float w = 1f;
                    if (i < overlap && pos > 0) w = 0.5f * (1f - MathF.Cos(MathF.PI * i / overlap));
                    else if (i >= hop) w = 0.5f * (1f + MathF.Cos(MathF.PI * (i - hop) / overlap));
                    fill[pos + i] += cycle[i] * w;
                }
                pos += hop;
            }

            // 低通 + 260Hz 鼻腔共振峰塑形，将元音尾音转为自然鼻音「ん」
            var lp1 = BiQuadFilter.LowPassFilter(sampleRate, 440f, 0.707f);
            var lp2 = BiQuadFilter.LowPassFilter(sampleRate, 520f, 0.707f);
            var nasalPeak = BiQuadFilter.PeakingEQ(sampleRate, 260f, 1.8f, 4.5f);

            double outSq = 0;
            for (int i = 0; i < spanLen; i++)
            {
                float v = nasalPeak.Transform(lp2.Transform(lp1.Transform(fill[i])));
                fill[i] = v;
                outSq += v * v;
            }

            double neighborRms = Math.Max(leftRms, rightRms);
            double targetRms = neighborRms * 0.68; // 日语「ん」略低于相邻元音，听感更自然
            double outRms = Math.Sqrt(outSq / spanLen);
            float gain = (outRms > 1e-5 && targetRms > 1e-5) ? Math.Clamp((float)(targetRms / outRms), 0.2f, 3.0f) : 1f;

            // 自然包络：长缺口(>=140ms)尾部模拟塞音前的软腭闭塞收音，接「こ」的 k 爆破更自然
            int taperStart = spanLen >= (int)(sampleRate * 0.14) ? (int)(spanLen * 0.76) : spanLen;
            int taperLen = Math.Max(1, spanLen - taperStart);
            for (int i = 0; i < spanLen; i++)
            {
                float env = 1f;
                if (i >= taperStart)
                {
                    float t = (float)(i - taperStart) / taperLen;
                    env = 0.16f + 0.84f * 0.5f * (1f + MathF.Cos(MathF.PI * t));
                }
                fill[i] = Math.Clamp(fill[i] * gain * env, -0.95f, 0.95f);
            }
            return fill;
        }

        private static int EstimatePitchPeriod(float[] mono, int sr, int start, int end)
        {
            int len = end - start;
            int minLag = Math.Max(16, sr / 520);
            int maxLag = Math.Min(len / 2, sr / 95);
            int fallback = Math.Clamp(sr / 260, minLag, Math.Max(minLag, len / 2));
            if (maxLag <= minLag) return fallback;
            try
            {
                float f0 = Pitch.FromYin(new DiscreteSignal(sr, mono), start, end, 95f, 520f);
                if (float.IsFinite(f0) && f0 >= 80f)
                    return Math.Clamp((int)Math.Round(sr / f0), minLag, maxLag);
            }
            catch { }
            return fallback;
        }

        private static double ComputeRms(float[] mono, int start, int end)
        {
            int n = end - start;
            if (n <= 0) return 0;
            double sq = 0;
            for (int i = start; i < end; i++) sq += mono[i] * mono[i];
            return Math.Sqrt(sq / n);
        }
    }
}
```

## LunaShell/NativeInjector.cs
```csharp
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Memory;
using Windows.Win32.System.Threading;

namespace LunaHookCore
{
    public static class NativeInjector
    {
        public static bool IsProcess64Bit(uint pid)
        {
            if (!Environment.Is64BitOperatingSystem) return false;
            HANDLE h = PInvoke.OpenProcess(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h.IsNull) return false;
            try
            {
                return PInvoke.IsWow64Process(h, out BOOL isWow64) && !isWow64;
            }
            finally { PInvoke.CloseHandle(h); }
        }

        public static string GetProcessExePath(uint pid)
        {
            HANDLE h = PInvoke.OpenProcess(PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h.IsNull) return "";
            try
            {
                Span<char> buf = stackalloc char[1024];
                uint cap = (uint)buf.Length;
                return PInvoke.QueryFullProcessImageName(h, PROCESS_NAME_FORMAT.PROCESS_NAME_WIN32, buf, ref cap)
                    ? new string(buf[..(int)cap])
                    : "";
            }
            finally { PInvoke.CloseHandle(h); }
        }

        public static unsafe (bool ok, string msg) InjectDll(uint pid, string dllPath)
        {
            if (!File.Exists(dllPath))
                return (false, $"找不到 DLL: {dllPath}");

            HANDLE hProc = PInvoke.OpenProcess(
                PROCESS_ACCESS_RIGHTS.PROCESS_CREATE_THREAD |
                PROCESS_ACCESS_RIGHTS.PROCESS_QUERY_INFORMATION |
                PROCESS_ACCESS_RIGHTS.PROCESS_VM_OPERATION |
                PROCESS_ACCESS_RIGHTS.PROCESS_VM_WRITE |
                PROCESS_ACCESS_RIGHTS.PROCESS_VM_READ,
                false, pid);
            if (hProc.IsNull)
            {
                int err = Marshal.GetLastWin32Error();
                return (false, err == 5 ? "权限不足，请以管理员身份运行 LunaShell.exe" : $"OpenProcess 失败 (err={err})");
            }

            void* mem = null;
            bool safeToFree = true;
            try
            {
                byte[] bytes = Encoding.Unicode.GetBytes(dllPath + "\0");
                mem = PInvoke.VirtualAllocEx(
                    hProc, null, (nuint)bytes.Length,
                    VIRTUAL_ALLOCATION_TYPE.MEM_COMMIT | VIRTUAL_ALLOCATION_TYPE.MEM_RESERVE,
                    PAGE_PROTECTION_FLAGS.PAGE_READWRITE);
                if (mem == null)
                    return (false, $"VirtualAllocEx 失败 (err={Marshal.GetLastWin32Error()})");

                fixed (byte* pBytes = bytes)
                {
                    if (!PInvoke.WriteProcessMemory(hProc, mem, pBytes, (nuint)bytes.Length, null))
                        return (false, $"WriteProcessMemory 失败 (err={Marshal.GetLastWin32Error()})");
                }

                HMODULE hKernel = PInvoke.GetModuleHandle("kernel32.dll");
                FARPROC pLoadLib = PInvoke.GetProcAddress(hKernel, "LoadLibraryW");
                if (pLoadLib.IsNull)
                    return (false, "获取 LoadLibraryW 地址失败");

                var startAddr = pLoadLib.CreateDelegate<LPTHREAD_START_ROUTINE>();
                HANDLE hThread = PInvoke.CreateRemoteThread(hProc, null, 0, startAddr, mem, 0, null);
                if (hThread.IsNull)
                    return (false, $"CreateRemoteThread 失败 (err={Marshal.GetLastWin32Error()})");

                WAIT_EVENT wait = PInvoke.WaitForSingleObject(hThread, 5000);
                PInvoke.CloseHandle(hThread);
                safeToFree = wait == WAIT_EVENT.WAIT_OBJECT_0;
                return (true, safeToFree ? "DLL 注入完成" : "DLL 注入等待超时（可能被杀软拦截）");
            }
            finally
            {
                if (mem != null && safeToFree)
                    PInvoke.VirtualFreeEx(hProc, mem, 0, VIRTUAL_FREE_TYPE.MEM_RELEASE);
                PInvoke.CloseHandle(hProc);
            }
        }
    }
}
```

## LunaShell/NativeMethods.json
```json
{
  "$schema": "https://aka.ms/CsWin32.schema.json",
  "useSafeHandles": false
}
```

## LunaShell/OverlayDefaultAnim.cs
```csharp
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
```

## LunaShell/OverlayHtmlTemplate.cs
```csharp
namespace LunaShell
{
    internal static class OverlayHtmlTemplate
    {
        public const string Html = @"
<!DOCTYPE html>
<html><head><meta charset='utf-8'>
<style>
  * { box-sizing: border-box; }
  html { margin: 0; padding: 0; background: transparent; overflow: hidden; }
  body {
    margin: 0; padding: 0; width: max-content; min-width: 100%;
    background: transparent; overflow: hidden;
    font-family: 'Yu Gothic UI', 'Meiryo', 'Noto Sans JP', sans-serif;
    -webkit-font-smoothing: antialiased;
    text-rendering: optimizeLegibility;
    font-kerning: normal;
  }
  #root { display: inline-flex; width: max-content; align-items: flex-start; gap: 6px; padding: 4px; position: relative; }
  #bar {
    display: flex; flex-direction: column; gap: 1px; width: 24px; padding: 2px;
    background: rgba(24, 25, 29, 0.84);
    border: 1px solid rgba(255,255,255,0.10);
    border-radius: 7px; flex-shrink: 0; user-select: none; cursor: move;
    transition: opacity 0.16s ease;
  }
  body.autohide #bar { opacity: 0.12; }
  body.autohide #root:hover #bar { opacity: 1; }
  body.passthrough #bar { opacity: 0.18; }
  .btn { width: 18px; height: 18px; display: flex; align-items: center; justify-content: center; font-size: 11px; color: #dfe1e5; border-radius: 4px; cursor: pointer; }
  .btn:hover { background: rgba(255,255,255,0.14); color: #fff; }
  #drag { cursor: move; }
  #close:hover { background: rgba(201,79,79,0.9); color: #fff; }
  #text-wrap { position: relative; }
  #text-box {
    display: inline-block; min-width: 140px; max-width: 960px; padding: 7px 15px 8px;
    border-radius: 8px;
    background: rgba(24, 25, 29, 0.78);
    border: 1px solid rgba(255,255,255,0.08);
    color: #FFFFFF;
    font-size: 28px;
    font-weight: 700;
    line-height: 1.42;
    letter-spacing: 0.015em;
    font-feature-settings: 'palt' 1;
    line-break: strict;
    overflow-wrap: anywhere;
    text-wrap: pretty;
    white-space: pre-wrap;
    -webkit-text-stroke: 1.2px #000;
    paint-order: stroke fill;
    text-shadow: 0 1px 2px rgba(0,0,0,0.92), 0 2px 10px rgba(0,0,0,0.52);
    user-select: text;
  }
  #speaker {
    display: none;
    color: inherit;
    font-size: inherit;
    font-weight: inherit;
    line-height: inherit;
    background: transparent;
    border: none;
    padding: 0;
    margin: 0;
  }
  #speaker.has-sep {
    padding-right: 0.42em;
    margin-right: 0.42em;
    border-right: 1.5px solid rgba(255,255,255,0.34);
  }
  #text {
    color: inherit;
    font-size: inherit;
    font-weight: inherit;
    line-height: inherit;
  }
  #hist-badge {
    display: none; position: absolute; right: 7px; top: 5px;
    padding: 1px 6px; font-size: 10px; border-radius: 4px;
    background: rgba(255,255,255,0.18); color: #fff; pointer-events: none;
  }
  #toast {
    display: none; position: absolute; left: 10px; bottom: -22px;
    padding: 2px 8px; font-size: 11px; border-radius: 4px;
    background: rgba(28,30,34,0.92); border: 1px solid rgba(255,255,255,0.22); color: #f2f3f5;
    pointer-events: none; white-space: nowrap;
  }
  .tw-ch { transition: none; }
  .tw-ch.tw-fade { transition: opacity 0.13s ease-out; }
  .tw-ch.tw-wait { opacity: 0; }
  .tw-ch.tw-show { opacity: 1; }
</style></head>
<body>
<div id='root'>
  <div id='bar'>
    <div id='drag' class='btn' title='拖动悬浮窗（也可 Alt+左键 拖动字幕）'>⠿</div>
    <div id='pal' class='btn' title='命令面板'>⌘</div>
    <div id='wb' class='btn' title='工作台 (游戏库/Hook/台词库/设置)'>▤</div>
    <div id='magpie' class='btn' title='Magpie 缩放游戏'>⛶</div>
    <div id='shot' class='btn' title='截图'>📷</div>
    <div id='dict' class='btn' title='查词浏览器'>📖</div>
    <div id='copy' class='btn' title='复制当前台词'>⧉</div>
    <div id='close' class='btn' title='隐藏悬浮窗（退出请点托盘或工作台）'>✕</div>
  </div>
  <div id='text-wrap'>
    <div id='text-box'><span id='speaker'></span><span id='text'>LunaShell 已就绪 · 点 ▤ 启动或附加游戏</span></div>
    <div id='hist-badge'></div>
    <div id='toast'></div>
  </div>
</div>
<script>
  const send = obj => window.chrome.webview.postMessage(obj);
  const textBox = document.getElementById('text-box');
  const speakerEl = document.getElementById('speaker');
  const textEl = document.getElementById('text');
  const rootEl = document.getElementById('root');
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

  function applyInlineSpeaker(sp, tx) {
    sp = (sp || '').trim();
    tx = (tx || '').trimStart();
    if (!sp) {
      speakerEl.textContent = '';
      speakerEl.style.display = 'none';
      speakerEl.classList.remove('has-sep');
      return;
    }
    speakerEl.textContent = sp;
    speakerEl.style.display = 'inline';
    const startsWithBracket = /^[「『（(【\[]/.test(tx);
    speakerEl.classList.toggle('has-sep', !startsWithBracket && tx.length > 0);
  }

  function startNativeDrag(e) {
    if (e.button !== 0) return;
    e.preventDefault();
    send({ action: 'drag_start' });
  }
  document.getElementById('drag').addEventListener('mousedown', startNativeDrag);
  document.getElementById('bar').addEventListener('mousedown', e => {
    if (e.target.id === 'bar') startNativeDrag(e);
  });
  textBox.addEventListener('mousedown', e => {
    if (e.altKey && e.button === 0) { startNativeDrag(e); return; }
    if (window.LunaAnim && window.LunaAnim.stop) window.LunaAnim.stop(true);
  });

  document.getElementById('pal').onclick = () => send({ action: 'open_palette' });
  document.getElementById('wb').onclick = () => send({ action: 'open_wb' });
  document.getElementById('magpie').onclick = () => send({ action: 'toggle_magpie' });
  document.getElementById('shot').onclick = () => send({ action: 'screenshot' });
  document.getElementById('dict').onclick = () => send({ action: 'open_dict' });
  document.getElementById('copy').onclick = () => send({ action: 'copy_line' });
  document.getElementById('close').onclick = () => send({ action: 'hide_overlay' });

  const currentSel = () => (window.getSelection()?.toString() || '').trim();
  let lastCopyLookupAt = 0;
  function lookupSelectionOnCopy() {
    const sel = currentSel();
    if (!sel) return;
    const now = Date.now();
    if (now - lastCopyLookupAt < 180) return;
    lastCopyLookupAt = now;
    send({ action: 'lookup', word: sel });
  }
  document.addEventListener('copy', () => setTimeout(lookupSelectionOnCopy, 0));
  document.addEventListener('keydown', e => {
    if (e.ctrlKey && !e.altKey && !e.shiftKey && e.key.toLowerCase() === 'c') {
      if (currentSel()) setTimeout(lookupSelectionOnCopy, 30);
    }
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
      const isHist = !!e.data.badge;
      if (isHist) { badge.textContent = e.data.badge; badge.style.display = 'block'; }
      else { badge.style.display = 'none'; }
      const sp = e.data.speaker || '';
      const tx = e.data.text || '';
      const cfg = isHist ? Object.assign({}, styleCfg, { typewriterEnabled: false }) : styleCfg;
      if (window.LunaAnim && typeof window.LunaAnim.renderLine === 'function') {
        window.LunaAnim.renderLine(speakerEl, textEl, { speaker: sp, text: tx }, cfg);
      } else if (window.LunaAnim && typeof window.LunaAnim.render === 'function') {
        window.LunaAnim.render(textEl, tx, cfg);
      } else {
        textEl.textContent = tx;
      }
      // 统一收口同行白字人名样式（兼容磁盘上旧的 overlay_anim.js）
      applyInlineSpeaker(sp, tx);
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
      textBox.style.fontFamily = stack;
      textBox.style.fontSize = e.data.fontSize + 'px';
      textBox.style.fontWeight = String(e.data.fontWeight || 700);
      textBox.style.lineHeight = String(e.data.lineHeight || 1.42);
      textBox.style.color = e.data.textColor || '#FFFFFF';
      textBox.style.webkitTextStroke = e.data.strokeWidth + 'px ' + (e.data.strokeColor || '#000000');
      textBox.style.textShadow = e.data.textShadow ? '0 1px 2px rgba(0,0,0,0.92), 0 2px 10px rgba(0,0,0,0.52)' : 'none';
      const screenCap = Math.max(320, (window.screen && window.screen.availWidth ? window.screen.availWidth : 1920) - 80);
      textBox.style.maxWidth = Math.min(Number(e.data.maxWidth) || 960, screenCap) + 'px';
      const op = Number(e.data.bgOpacity);
      textBox.style.background = `rgba(24,25,29,${op})`;
      textBox.style.borderColor = op > 0.05 ? 'rgba(255,255,255,0.08)' : 'transparent';
      textBox.style.backdropFilter = 'none';
      document.body.classList.toggle('autohide', !!e.data.autoHideBar);
    } else if (e.data.type === 'toast') {
      showToast(e.data.msg);
    }
  });
</script>
</body></html>";
    }
}
```

## LunaShell/OverlayWindow.Anim.cs
```csharp
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private string _twFullText = "";
        private string _twLastRendered = "";
        private readonly List<string> _twClusters = new List<string>();
        private int _twIndex;
        private int _currentTextStartInDisplay;
        private IReadOnlyList<JapaneseToken> _currentTokens = Array.Empty<JapaneseToken>();
        private IReadOnlyList<DisplayTokenSpan> _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
        private string _tokenizedForText = "";
        private readonly List<(Border box, int charWeight)> _rubyTokens = new List<(Border, int)>();
        private bool _rubyTypewriterActive;
        private int _rubyTwIndex;
        private static readonly Brush RubyHoverBrush = CreateFrozenBrush(Color.FromArgb(72, 53, 116, 240));

        private Task LoadAnimScriptAsync(bool notify)
        {
            if (notify) ShowToast("当前为原生零拷贝悬浮窗，已启用内置打字机动画");
            return Task.CompletedTask;
        }

        private static string FormatDisplayLine(string speaker, string text, out int textStartOffset)
        {
            string sp = (speaker ?? "").Trim();
            string tx = text ?? "";
            if (string.IsNullOrEmpty(sp))
            {
                textStartOffset = 0;
                return tx;
            }
            string trimmed = tx.TrimStart();
            if (trimmed.Length == 0)
            {
                textStartOffset = sp.Length;
                return sp;
            }
            bool startsWithBracket = trimmed[0] is '「' or '『' or '（' or '(' or '【' or '[';
            textStartOffset = startsWithBracket ? sp.Length : sp.Length + 3;
            return startsWithBracket ? sp + tx : $"{sp} ｜ {tx}";
        }

        private static Brush CreateFrozenBrush(Color color)
        {
            var b = new SolidColorBrush(color);
            b.Freeze();
            return b;
        }

        private IReadOnlyList<JapaneseToken> ResolveTokensSyncOrSchedule(string rawDialogue)
        {
            if (string.IsNullOrEmpty(rawDialogue) || !SharedWebViewEnv.Config.SudachiEnabled)
            {
                _currentTokens = Array.Empty<JapaneseToken>();
                _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
                _tokenizedForText = "";
                return _currentTokens;
            }

            if (_tokenizedForText == rawDialogue && _currentTokens.Count > 0)
                return _currentTokens;

            if (JapaneseTokenizerService.IsAvailable)
            {
                var toks = JapaneseTokenizerService.Tokenize(rawDialogue);
                _currentTokens = toks;
                _tokenizedForText = rawDialogue;
                return toks;
            }

            _currentTokens = Array.Empty<JapaneseToken>();
            _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
            _tokenizedForText = "";
            string captured = rawDialogue;
            JapaneseTokenizerService.WarmupInBackground(() =>
            {
                var toks = JapaneseTokenizerService.Tokenize(captured);
                _ = Dispatcher.BeginInvoke(() =>
                {
                    if (!_exiting && string.Equals(_currentText, captured, StringComparison.Ordinal))
                    {
                        _currentTokens = toks;
                        _tokenizedForText = captured;
                        if (SharedWebViewEnv.Config.OverlayWordSpacing || SharedWebViewEnv.Config.OverlayShowFurigana)
                            RenderSubtitle(_currentSpeaker, _currentText, allowTypewriter: false);
                    }
                });
            });
            return _currentTokens;
        }

        private void RenderSubtitle(string speaker, string text, bool allowTypewriter)
        {
            StopTypewriter(false);
            var c = SharedWebViewEnv.Config;
            string sp = (speaker ?? "").Trim();
            string tx = text ?? "";

            if (string.IsNullOrEmpty(sp) && string.IsNullOrEmpty(tx))
            {
                _currentTokens = Array.Empty<JapaneseToken>();
                _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
                _rubyTokens.Clear();
                RubySubtitleBlock.Inlines.Clear();
                MeasureBlock.Text = "";
                SubtitleBox.Text = "";
                _twFullText = "";
                _twLastRendered = "";
                TextBoxBorder.Visibility = Visibility.Collapsed;
                return;
            }

            TextBoxBorder.Visibility = Visibility.Visible;
            var tokens = ResolveTokensSyncOrSchedule(tx);

            if (c.SudachiEnabled && c.OverlayShowFurigana)
            {
                MeasureBlock.Visibility = Visibility.Collapsed;
                SubtitleBox.Visibility = Visibility.Collapsed;
                RubySubtitleBlock.Visibility = Visibility.Visible;
                _rubyTypewriterActive = true;
                RenderRubySubtitle(sp, tx, tokens, allowTypewriter && !_subtitleHidden && c.TypewriterEnabled && c.TypewriterSpeedMs > 0);
                return;
            }

            _rubyTypewriterActive = false;
            _rubyTokens.Clear();
            RubySubtitleBlock.Visibility = Visibility.Collapsed;
            MeasureBlock.Visibility = Visibility.Visible;
            SubtitleBox.Visibility = Visibility.Visible;

            string displayTx = tx;
            if (c.SudachiEnabled && c.OverlayWordSpacing && tokens.Count > 0)
            {
                var (spaced, spans) = JapaneseTokenizerService.BuildDisplaySpans(tx, tokens, insertWordSpaces: true);
                displayTx = spaced;
                _displayTokenSpans = spans;
            }
            else if (tokens.Count > 0)
            {
                var (_, spans) = JapaneseTokenizerService.BuildDisplaySpans(tx, tokens, insertWordSpaces: false);
                _displayTokenSpans = spans;
            }
            else
            {
                _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
            }

            string full = FormatDisplayLine(sp, displayTx, out _currentTextStartInDisplay);
            string prev = _twLastRendered;
            _twLastRendered = full;
            _twFullText = full;
            MeasureBlock.Text = full;

            if (_subtitleHidden || !allowTypewriter || !c.TypewriterEnabled || c.TypewriterSpeedMs <= 0)
            {
                SubtitleBox.Text = full;
                return;
            }

            int startChar = 0;
            if (c.TypewriterIncremental && !string.IsNullOrEmpty(prev) &&
                full.StartsWith(prev, StringComparison.Ordinal) && full.Length > prev.Length)
            {
                startChar = prev.Length;
            }

            if (startChar >= full.Length)
            {
                SubtitleBox.Text = full;
                return;
            }

            _twClusters.Clear();
            var en = StringInfo.GetTextElementEnumerator(full);
            int curPos = 0;
            int startCluster = 0;
            bool startFound = startChar == 0;
            while (en.MoveNext())
            {
                string elem = en.GetTextElement();
                if (!startFound && curPos >= startChar)
                {
                    startCluster = _twClusters.Count;
                    startFound = true;
                }
                _twClusters.Add(elem);
                curPos += elem.Length;
            }

            if (startCluster >= _twClusters.Count)
            {
                SubtitleBox.Text = full;
                return;
            }

            _twIndex = startCluster;
            var sb = new StringBuilder(full.Length);
            for (int i = 0; i < _twIndex; i++) sb.Append(_twClusters[i]);
            SubtitleBox.Text = sb.ToString();

            _twTimer.Interval = TimeSpan.FromMilliseconds(1);
            _twTimer.Start();
        }

        private static (double mainSize, double rubySize, double mainLineH, double rubyLineH, double blockLineH, double extraLeading, double spacePx) GetRubyMetrics(AppConfig c)
        {
            double mainSize = Math.Clamp(c.FontSize, 12, 96);
            double rubyScale = Math.Clamp(c.RubyFontScale > 0 ? c.RubyFontScale : 0.42, 0.25, 0.70);
            double rubySize = Math.Max(9.0, Math.Round(mainSize * rubyScale));
            double mainLineH = Math.Ceiling(mainSize * 1.15);
            double rubyLineH = Math.Ceiling(rubySize * 1.15);
            double lhMult = Math.Clamp(c.LineHeight > 0 ? c.LineHeight : 1.38, 1.0, 2.5);
            double extraLeading = Math.Max(0.0, (lhMult - 1.0) * mainSize);
            double blockLineH = Math.Ceiling(mainLineH + rubyLineH + extraLeading);
            double spaceEm = Math.Clamp(c.WordSpacingEm > 0 ? c.WordSpacingEm : 0.25, 0.10, 0.80);
            double spacePx = Math.Max(3.0, Math.Round(mainSize * spaceEm));
            return (mainSize, rubySize, mainLineH, rubyLineH, blockLineH, extraLeading, spacePx);
        }

        private void RenderRubySubtitle(string sp, string tx, IReadOnlyList<JapaneseToken> tokens, bool useTypewriter)
        {
            var c = SharedWebViewEnv.Config;
            var m = GetRubyMetrics(c);
            double mainSize = m.mainSize;
            double rubySize = m.rubySize;
            double spacePx = m.spacePx;
            var mainBrush = SubtitleBox.Foreground ?? Brushes.White;
            var baseColor = mainBrush is SolidColorBrush scb ? scb.Color : Colors.White;
            var rubyBrush = CreateFrozenBrush(Color.FromArgb(225, baseColor.R, baseColor.G, baseColor.B));

            string prevRaw = _twLastRendered;
            _twLastRendered = FormatDisplayLine(sp, tx, out _currentTextStartInDisplay);
            _twFullText = _twLastRendered;

            RubySubtitleBlock.Inlines.Clear();
            _rubyTokens.Clear();

            Border CreatePlainCell(string txt, double rightMargin)
            {
                var panel = new StackPanel();
                panel.Children.Add(new TextBlock
                {
                    Text = " ",
                    FontSize = rubySize,
                    LineHeight = m.rubyLineH,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    Opacity = 0,
                    IsHitTestVisible = false
                });
                panel.Children.Add(new TextBlock
                {
                    Text = txt,
                    FontFamily = SubtitleBox.FontFamily,
                    FontWeight = SubtitleBox.FontWeight,
                    FontSize = mainSize,
                    LineHeight = m.mainLineH,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    Foreground = mainBrush
                });
                return new Border
                {
                    Background = Brushes.Transparent,
                    CornerRadius = new CornerRadius(3),
                    Margin = new Thickness(0, 0, rightMargin, 0),
                    Child = panel
                };
            }

            if (!string.IsNullOrEmpty(sp))
            {
                string trimmed = tx.TrimStart();
                bool startsWithBracket = trimmed.Length > 0 && trimmed[0] is '「' or '『' or '（' or '(' or '【' or '[';
                string spShow = (startsWithBracket || trimmed.Length == 0) ? sp : $"{sp} ｜ ";
                var spCell = CreatePlainCell(spShow, 0);
                RubySubtitleBlock.Inlines.Add(new InlineUIContainer(spCell) { BaselineAlignment = BaselineAlignment.Bottom });
            }

            void EmitTextWithNewlines(string seg)
            {
                if (string.IsNullOrEmpty(seg)) return;
                string normalized = seg.Replace("\r\n", "\n").Replace("\r", "\n");
                string[] parts = normalized.Split('\n');
                for (int p = 0; p < parts.Length; p++)
                {
                    if (p > 0) RubySubtitleBlock.Inlines.Add(new LineBreak());
                    if (!string.IsNullOrEmpty(parts[p]))
                    {
                        var cell = CreatePlainCell(parts[p], 0);
                        RubySubtitleBlock.Inlines.Add(new InlineUIContainer(cell) { BaselineAlignment = BaselineAlignment.Bottom });
                        _rubyTokens.Add((cell, parts[p].Length));
                    }
                }
            }

            if (tokens == null || tokens.Count == 0)
            {
                EmitTextWithNewlines(tx);
            }
            else
            {
                int prevEnd = 0;
                for (int i = 0; i < tokens.Count; i++)
                {
                    var tok = tokens[i];
                    if (tok.Start > prevEnd)
                        EmitTextWithNewlines(tx.Substring(prevEnd, tok.Start - prevEnd));

                    bool trailingSpace = false;
                    if (c.OverlayWordSpacing && i + 1 < tokens.Count && tokens[i + 1].Start == tok.Start + tok.Length)
                        trailingSpace = JapaneseTokenizerService.ShouldInsertSpace(tok, tokens[i + 1]);

                    string surf = tok.Surface ?? "";
                    if (surf.Contains('\n') || surf.Contains('\r'))
                    {
                        EmitTextWithNewlines(surf);
                        prevEnd = tok.Start + tok.Length;
                        continue;
                    }

                    var split = JapaneseTokenizerService.SplitRuby(surf, tok.ReadingForm);
                    var row = new StackPanel { Orientation = Orientation.Horizontal };

                    void AddPart(string textPart, string rubyPart)
                    {
                        if (string.IsNullOrEmpty(textPart)) return;
                        var col = new StackPanel();
                        col.Children.Add(new TextBlock
                        {
                            Text = string.IsNullOrEmpty(rubyPart) ? " " : rubyPart,
                            FontFamily = SubtitleBox.FontFamily,
                            FontSize = rubySize,
                            LineHeight = m.rubyLineH,
                            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                            Foreground = rubyBrush,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Opacity = string.IsNullOrEmpty(rubyPart) ? 0 : 1,
                            IsHitTestVisible = false
                        });
                        col.Children.Add(new TextBlock
                        {
                            Text = textPart,
                            FontFamily = SubtitleBox.FontFamily,
                            FontWeight = SubtitleBox.FontWeight,
                            FontSize = mainSize,
                            LineHeight = m.mainLineH,
                            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                            Foreground = mainBrush,
                            HorizontalAlignment = HorizontalAlignment.Center
                        });
                        row.Children.Add(col);
                    }

                    AddPart(split.Prefix, "");
                    AddPart(split.KanjiCore, split.CoreReading);
                    AddPart(split.Suffix, "");

                    var box = new Border
                    {
                        Background = Brushes.Transparent,
                        CornerRadius = new CornerRadius(3),
                        Padding = new Thickness(1, 0, 1, 0),
                        Margin = new Thickness(0, 0, trailingSpace ? spacePx : 0, 0),
                        Cursor = tok.IsSkippable ? Cursors.Arrow : Cursors.Hand,
                        Child = row
                    };

                    if (!tok.IsSkippable)
                    {
                        var capturedTok = tok;
                        box.MouseEnter += (_, __) => box.Background = RubyHoverBrush;
                        box.MouseLeave += (_, __) => box.Background = Brushes.Transparent;
                        box.MouseLeftButtonUp += (_, ev) =>
                        {
                            if (!TryConsumeRubyTokenClick(ev)) return;
                            ev.Handled = true;
                            LookupToken(capturedTok);
                        };
                    }

                    RubySubtitleBlock.Inlines.Add(new InlineUIContainer(box) { BaselineAlignment = BaselineAlignment.Bottom });
                    _rubyTokens.Add((box, Math.Max(1, surf.Length)));

                    prevEnd = tok.Start + tok.Length;
                }

                if (prevEnd < tx.Length)
                    EmitTextWithNewlines(tx.Substring(prevEnd));
            }

            if (!useTypewriter || _rubyTokens.Count == 0) return;

            int revealCount = 0;
            if (c.TypewriterIncremental && !string.IsNullOrEmpty(prevRaw) &&
                _twLastRendered.StartsWith(prevRaw, StringComparison.Ordinal) && _twLastRendered.Length > prevRaw.Length)
            {
                int skipChars = Math.Max(0, prevRaw.Length - _currentTextStartInDisplay);
                int acc = 0;
                while (revealCount < _rubyTokens.Count && acc < skipChars)
                {
                    acc += _rubyTokens[revealCount].charWeight;
                    revealCount++;
                }
            }

            if (revealCount >= _rubyTokens.Count) return;

            for (int i = revealCount; i < _rubyTokens.Count; i++)
                _rubyTokens[i].box.Opacity = 0;

            _rubyTwIndex = revealCount;
            _twTimer.Interval = TimeSpan.FromMilliseconds(1);
            _twTimer.Start();
        }

        private void TypewriterTimer_Tick(object sender, EventArgs e)
        {
            if (_rubyTypewriterActive)
            {
                if (_rubyTwIndex >= _rubyTokens.Count)
                {
                    _twTimer.Stop();
                    return;
                }
                var item = _rubyTokens[_rubyTwIndex++];
                item.box.Opacity = 1;
                if (_rubyTwIndex >= _rubyTokens.Count)
                {
                    _twTimer.Stop();
                    return;
                }
                int bMs = Math.Max(1, SharedWebViewEnv.Config.TypewriterSpeedMs);
                _twTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(12, bMs * item.charWeight));
                return;
            }

            if (_twIndex >= _twClusters.Count)
            {
                _twTimer.Stop();
                if (SubtitleBox.Text != _twFullText)
                    SubtitleBox.Text = _twFullText;
                return;
            }

            string ch = _twClusters[_twIndex++];
            SubtitleBox.Text += ch;

            if (_twIndex >= _twClusters.Count)
            {
                _twTimer.Stop();
                return;
            }

            int baseMs = Math.Max(1, SharedWebViewEnv.Config.TypewriterSpeedMs);
            int delay = baseMs;
            if (string.IsNullOrWhiteSpace(ch)) delay = 1;
            else if (ch.Length == 1 && "。！？…!?".Contains(ch[0])) delay = (int)Math.Round(baseMs * 2.2);
            else if (ch.Length == 1 && "、，,".Contains(ch[0])) delay = (int)Math.Round(baseMs * 1.4);

            _twTimer.Interval = TimeSpan.FromMilliseconds(delay);
        }

        private void StopTypewriter(bool finishNow)
        {
            _twTimer?.Stop();
            if (finishNow)
            {
                if (_rubyTypewriterActive)
                {
                    for (int i = 0; i < _rubyTokens.Count; i++)
                        _rubyTokens[i].box.Opacity = 1;
                }
                else if (SubtitleBox != null && SubtitleBox.Text != _twFullText)
                {
                    SubtitleBox.Text = _twFullText;
                }
            }
        }

        private void RestorePositionSafe()
        {
            double l = SharedWebViewEnv.Config.OverlayLeft;
            double t = SharedWebViewEnv.Config.OverlayTop;
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (double.IsNaN(l) || double.IsNaN(t) || l < vx - 20 || l > vx + vw - 60 || t < vy - 20 || t > vy + vh - 40)
            {
                ResetPosition();
                return;
            }
            Left = l;
            Top = t;
        }

        private void ResetPosition()
        {
            double w = ActualWidth > 0 ? ActualWidth : 520;
            Left = Math.Max(40, (SystemParameters.PrimaryScreenWidth - w) / 2);
            Top = Math.Max(40, SystemParameters.PrimaryScreenHeight - 200);
            SharedWebViewEnv.Config.OverlayLeft = Left;
            SharedWebViewEnv.Config.OverlayTop = Top;
            SharedWebViewEnv.SaveConfig();
            bool noAct = _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove;
            ShowActivated = !noAct;
            Show();
            if (!noAct) Activate();
            else MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
            ShowActivated = true;
            ShowToast("已重置悬浮窗位置");
        }

        private void ShowToast(string msg)
        {
            if (_exiting || string.IsNullOrEmpty(msg)) return;
            ToastText.Text = msg;
            ToastBorder.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void UpdateToolbarOpacity()
        {
            if (_clickThrough)
                BarBorder.Opacity = 0.18;
            else if (SharedWebViewEnv.Config.AutoHideToolbar && !_pointerInOverlay)
                BarBorder.Opacity = 0.12;
            else
                BarBorder.Opacity = 1.0;
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            try
            {
                var obj = ColorConverter.ConvertFromString(hex.Trim());
                return obj is Color col ? col : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        private void ApplyStyleToOverlay()
        {
            var c = SharedWebViewEnv.Config;
            Topmost = c.Topmost || (_magpieScalingActive && c.MagpieKeepOverlayAbove);

            string ff = (c.FontFamily ?? "").Trim().Replace("'", "").Replace("\"", "");
            string stack = string.IsNullOrEmpty(ff)
                ? "Yu Gothic UI, Meiryo, Noto Sans JP, sans-serif"
                : $"{ff}, Yu Gothic UI, Meiryo, Noto Sans JP, sans-serif";
            var fontFamily = new FontFamily(stack);
            var fontWeight = FontWeight.FromOpenTypeWeight(Math.Clamp(c.FontWeight, 100, 900));
            double fontSize = Math.Clamp(c.FontSize, 12, 96);
            double lineHeight = fontSize * Math.Clamp(c.LineHeight > 0 ? c.LineHeight : 1.38, 1.0, 2.5);
            var textColor = ParseColor(c.TextColor, Colors.White);
            var strokeColor = ParseColor(c.StrokeColor, Colors.Black);

            MeasureBlock.FontFamily = fontFamily;
            MeasureBlock.FontWeight = fontWeight;
            MeasureBlock.FontSize = fontSize;
            MeasureBlock.LineHeight = lineHeight;
            MeasureBlock.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;

            SubtitleBox.FontFamily = fontFamily;
            SubtitleBox.FontWeight = fontWeight;
            SubtitleBox.FontSize = fontSize;
            SubtitleBox.Foreground = new SolidColorBrush(textColor);
            TextBlock.SetLineHeight(SubtitleBox, lineHeight);
            TextBlock.SetLineStackingStrategy(SubtitleBox, LineStackingStrategy.BlockLineHeight);

            if (c.TextShadow || c.StrokeWidth > 0)
            {
                var fx = new DropShadowEffect
                {
                    Color = strokeColor,
                    ShadowDepth = c.TextShadow ? 1.0 : 0.0,
                    Direction = 270,
                    BlurRadius = c.TextShadow ? Math.Max(3.5, c.StrokeWidth * 2.0 + 2.0) : Math.Max(1.5, c.StrokeWidth * 1.4),
                    Opacity = 0.95
                };
                SubtitleBox.Effect = fx;
                RubySubtitleBlock.Effect = fx;
            }
            else
            {
                SubtitleBox.Effect = null;
                RubySubtitleBlock.Effect = null;
            }

            var rm = GetRubyMetrics(c);
            RubySubtitleBlock.FontFamily = fontFamily;
            RubySubtitleBlock.FontWeight = fontWeight;
            RubySubtitleBlock.FontSize = fontSize;
            RubySubtitleBlock.Foreground = SubtitleBox.Foreground;
            RubySubtitleBlock.LineHeight = rm.blockLineH;
            RubySubtitleBlock.LineStackingStrategy = LineStackingStrategy.MaxHeight;
            double topComp = rm.extraLeading > 2.0 ? -Math.Round(rm.extraLeading * 0.65) : 0.0;
            RubySubtitleBlock.Margin = new Thickness(0, topComp, 0, 0);

            double screenCap = Math.Max(320, SystemParameters.WorkArea.Width - 110);
            TextBoxBorder.MaxWidth = Math.Min(c.MaxWidth > 0 ? c.MaxWidth : 960, screenCap);

            byte bgAlpha = (byte)Math.Round(Math.Clamp(c.BgOpacity, 0.0, 1.0) * 255.0);
            // 保持文字框内最低 alpha=1，防止 BgOpacity=0 时点在字缝间被分层窗口穿透给游戏
            byte hitAlpha = Math.Max((byte)1, bgAlpha);
            TextBoxBorder.Background = new SolidColorBrush(Color.FromArgb(hitAlpha, 24, 25, 29));
            TextBoxBorder.BorderBrush = bgAlpha > 12
                ? new SolidColorBrush(Color.FromArgb(22, 255, 255, 255))
                : Brushes.Transparent;

            if (!string.IsNullOrEmpty(_currentText) || !string.IsNullOrEmpty(_currentSpeaker))
                RenderSubtitle(_currentSpeaker, _currentText, allowTypewriter: false);

            UpdateToolbarOpacity();
            SyncMagpieZOrderTick();
        }
    }
}
```

## LunaShell/OverlayWindow.Hotkeys.cs
```csharp
using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;

namespace LunaShell
{
    public partial class OverlayWindow
    {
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
            Reg("screenshot", SendScreenshotSafe, "截图");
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

        private List<PaletteCommand> BuildCommands() => new List<PaletteCommand>
        {
            new PaletteCommand { Icon = "🎮", Title = "游戏库（转区启动 / VNDB / 封面）", Subtitle = "管理游戏与专属文本脚本", Shortcut = SharedWebViewEnv.GetHotkey("open_workbench"), Keywords = "game library vndb le launch", Run = () => _wbWin.SwitchPage("games") },
            new PaletteCommand { Icon = "🔌", Title = "Hook 工作台（附加游戏 / 线程）", Subtitle = "管理进程注入与 HookCode", Keywords = "hook attach game", Run = () => _wbWin.SwitchPage("hook") },
            new PaletteCommand { Icon = "📜", Title = "台词数据库 (SQLite Backlog)", Subtitle = "搜索 / 导出 / 回看历史句", Keywords = "history backlog log db sqlite", Run = () => _wbWin.SwitchPage("history") },
            new PaletteCommand { Icon = "⛶", Title = "用 Magpie 缩放 / 切换全屏游戏", Subtitle = "启动 Magpie 并对游戏窗口触发缩放", Shortcut = SharedWebViewEnv.GetHotkey("toggle_magpie"), Keywords = "magpie scale fullscreen", Run = ToggleMagpieScaling },
            new PaletteCommand { Icon = "🌐", Title = "打开多标签内置浏览器 (VNDB / Bangumi)", Subtitle = "新窗口浏览 VNDB / Bangumi（记住密码 + 高清原图）", Keywords = "browser web vndb bangumi tab", Run = () => WebBrowserWindow.OpenUrl("https://vndb.org/") },
            new PaletteCommand { Icon = "📖", Title = "打开零AI分屏查词浏览器", Subtitle = "Yomitan + Google纯网页", Shortcut = SharedWebViewEnv.GetHotkey("toggle_dict"), Keywords = "dict browser search yomitan", Run = () => _ = DoLookupAsync("") },
            new PaletteCommand { Icon = "⚙", Title = "打开设置中心（外观/动画/LE/快捷键）", Subtitle = "自定义全局快捷键与转区启动器", Keywords = "settings config font hotkey le", Run = () => _wbWin.SwitchPage("settings") },
            new PaletteCommand { Icon = "◫", Title = "显示 / 隐藏悬浮原文窗", Subtitle = "切换游戏内悬浮显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_overlay"), Keywords = "overlay toggle hide show", Run = ToggleOverlay },
            new PaletteCommand { Icon = "➡", Title = "切换悬浮窗鼠标穿透", Subtitle = "防止误点悬浮窗遮挡游戏操作", Shortcut = SharedWebViewEnv.GetHotkey("toggle_passthrough"), Keywords = "passthrough click through", Run = ToggleClickThrough },
            new PaletteCommand { Icon = "⏯", Title = "暂停 / 恢复 Hook 捕获", Subtitle = "临时冻结当前台词显示", Shortcut = SharedWebViewEnv.GetHotkey("toggle_pause_hook"), Keywords = "pause resume hook", Run = TogglePauseHook },
            new PaletteCommand { Icon = "📷", Title = "截图", Subtitle = "发送自定义截图快捷键", Shortcut = SharedWebViewEnv.GetHotkey("screenshot"), Keywords = "screenshot shot", Run = SendScreenshotSafe },
            new PaletteCommand { Icon = "⧉", Title = "复制当前台词", Subtitle = "复制最终台词到剪贴板", Shortcut = SharedWebViewEnv.GetHotkey("copy_line"), Keywords = "copy", Run = CopyCurrentLine },
            new PaletteCommand { Icon = "🔁", Title = "重跑当前句文本脚本", Subtitle = "用当前游戏 JS 脚本重新处理最近裸文本", Shortcut = SharedWebViewEnv.GetHotkey("reprocess_line"), Keywords = "reprocess script test", Run = ReprocessLastLine },
            new PaletteCommand { Icon = "🧩", Title = "打开文本脚本编辑器与沙盒", Subtitle = "针对当前游戏编辑并测试裸文本处理脚本", Shortcut = SharedWebViewEnv.GetHotkey("edit_game_script"), Keywords = "script js edit sandbox", Run = EditCurrentGameScript },
            new PaletteCommand { Icon = "⏮", Title = "回到最新台词", Subtitle = "退出历史回看状态", Shortcut = SharedWebViewEnv.GetHotkey("latest_line"), Keywords = "latest reset backlog", Run = JumpToLatestLine },
            new PaletteCommand { Icon = "📌", Title = "切换悬浮窗置顶", Subtitle = "开关 Topmost", Shortcut = SharedWebViewEnv.GetHotkey("toggle_topmost"), Keywords = "topmost pin", Run = ToggleTopmost },
            new PaletteCommand { Icon = "⌖", Title = "重置悬浮窗位置", Subtitle = "将悬浮窗移回主屏底部居中", Keywords = "reset position move", Run = ResetPosition },
            new PaletteCommand { Icon = "⏻", Title = "退出 LunaShell", Subtitle = "断开 Hook 并干净退出", Keywords = "exit quit close", Run = ExitApp }
        };

        private void SetSubtitleHidden(bool hidden)
        {
            _subtitleHidden = hidden;
            TextWrap.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
            BarToolsPanel.Visibility = hidden ? Visibility.Collapsed : Visibility.Visible;
            BarBorder.Margin = hidden ? new Thickness(0) : new Thickness(0, 0, 6, 0);
            if (hidden)
            {
                StopTypewriter(true);
                HideBtn.Content = "◫";
                HideBtn.Style = (Style)FindResource("OvBtn");
                HideBtn.ToolTip = "显示字幕";
            }
            else
            {
                HideBtn.Content = "✕";
                HideBtn.Style = (Style)FindResource("OvCloseBtn");
                HideBtn.ToolTip = "隐藏字幕（仅保留此按钮）";
            }
            SyncMagpieZOrderTick();
        }

        private void ToggleOverlay()
        {
            if (!IsVisible)
            {
                bool noAct = _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove;
                ShowActivated = !noAct;
                Show();
                if (!noAct) Activate();
                else MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
                ShowActivated = true;
                SetSubtitleHidden(false);
                return;
            }
            SetSubtitleHidden(!_subtitleHidden);
        }

        private async void SendScreenshotSafe()
        {
            if (_sendingShortcut) return;
            _sendingShortcut = true;
            try
            {
                string key = SharedWebViewEnv.Config.ScreenshotSendKey;
                if (string.IsNullOrWhiteSpace(key)) return;
                if (_hotkeys != null)
                    await _hotkeys.SuspendAllDuringAsync(() => System.Threading.Tasks.Task.Run(() => Win32.SendShortcutSync(key)));
                else
                    await System.Threading.Tasks.Task.Run(() => Win32.SendShortcutSync(key));
                ShowToast("已发送截图热键");
            }
            finally
            {
                _sendingShortcut = false;
            }
        }

        private void ToggleClickThrough()
        {
            _clickThrough = !_clickThrough;
            Win32.SetClickThrough(new WindowInteropHelper(this).Handle, _clickThrough);
            UpdateToolbarOpacity();
            ShowToast(_clickThrough ? "已开启鼠标穿透" : "已关闭鼠标穿透");
        }

        private void TogglePauseHook()
        {
            _hookPaused = !_hookPaused;
            ShowToast(_hookPaused ? "已暂停 Hook 捕获" : "已恢复 Hook 捕获");
        }

        private void SkipAnimation() => StopTypewriter(true);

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
            try { Clipboard.SetText(_currentText); ShowToast("已复制当前台词"); } catch { }
        }

        private void CopyFullLine()
        {
            if (string.IsNullOrEmpty(_currentText)) return;
            try
            {
                Clipboard.SetText(string.IsNullOrEmpty(_currentSpeaker) ? _currentText : $"{_currentSpeaker}: {_currentText}");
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

        private void LookupCurrentLine() => _ = DoLookupAsync(string.IsNullOrWhiteSpace(_currentText) ? "" : _currentText);

        private void ReprocessLastLine()
        {
            if (string.IsNullOrEmpty(_lastRawText)) { ShowToast("尚无已捕获的裸文本"); return; }
            var res = TextScriptEngine.Process(_lastGameRecord, _lastRawText, _lastHookName, _lastHookCode, _lastGameRecord?.ExeName ?? "", _lastSpeakerHint);
            if (res.drop) { ShowToast("脚本返回 drop: true"); return; }
            string sp = (res.speaker ?? "").Trim();
            string tx = (res.text ?? "").Trim();
            if (!string.IsNullOrEmpty(tx))
            {
                if (_history.Items.Count > 0 && _history.Items[0].RawText == _lastRawText && _history.Items[0].GameId == (_lastGameRecord?.Id ?? 0))
                    _history.UpdateLineInMemory(_history.Items[0].Id, sp, tx);
                PushTextToOverlay(sp, tx);
                ShowToast("已用最新脚本重处理");
            }
        }

        private void EditCurrentGameScript() => _wbWin.OpenScriptsPageWithRaw(_lastGameRecord, _lastRawText, _lastHookCode, _lastHookName);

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

        private void ClearOverlayText() => PushTextToOverlay("", "");

        private void LookupClipboardOrCurrent()
        {
            string w = "";
            try { if (Clipboard.ContainsText()) w = (Clipboard.GetText() ?? "").Trim(); } catch { }
            if (string.IsNullOrEmpty(w)) w = _currentText;
            _ = DoLookupAsync(w);
        }
    }
}
```

## LunaShell/OverlayWindow.Magpie.cs
```csharp
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetCursorPos(out POINT lpPoint);

        private static bool IsWindowAbove(IntPtr hwnd, IntPtr target)
        {
            if (hwnd == IntPtr.Zero || target == IntPtr.Zero) return true;
            IntPtr cur = hwnd;
            for (int i = 0; i < 64; i++)
            {
                cur = GetWindow(cur, 3); // GW_HWNDPREV
                if (cur == IntPtr.Zero) return true;
                if (cur == target) return false;
            }
            return true;
        }

        private bool IsCursorInSubtitleBox()
        {
            if (TextBoxBorder == null || !TextBoxBorder.IsVisible)
                return false;
            if (!GetCursorPos(out var pt)) return false;
            try
            {
                var local = TextBoxBorder.PointFromScreen(new Point(pt.X, pt.Y));
                return local.X >= 0 && local.Y >= 0 &&
                       local.X <= TextBoxBorder.ActualWidth &&
                       local.Y <= TextBoxBorder.ActualHeight;
            }
            catch
            {
                return false;
            }
        }

        private void ToggleMagpieScaling() => _ = TriggerMagpieInternalAsync();

        private async Task TriggerMagpieInternalAsync()
        {
            bool ok = await MagpieInterop.TriggerMagpieAsync(_gameHwnd, msg => _ = Dispatcher.BeginInvoke(() => AppLog.Write(msg)));
            if (!ok)
                _ = Dispatcher.BeginInvoke(() => ShowToast("未找到 Magpie，请在设置中心配置路径"));
            else
                _ = Dispatcher.BeginInvoke(() =>
                {
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                        MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
                });
        }

        private IntPtr OverlayWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int WM_MOUSEACTIVATE = 0x0021;
            const int MA_ACTIVATE = 1;
            const int MA_NOACTIVATE = 3;
            const int VK_MENU = 0x12;

            if (msg == WM_MOUSEACTIVATE && _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                bool isAltDown = (GetAsyncKeyState(VK_MENU) & 0x8000) != 0;
                if (!isAltDown && IsCursorInSubtitleBox())
                {
                    // 直接点击字幕区选词/复制：放行激活，并提前记住当前处于 Magpie 缩放态，方便查词 Esc 后自动恢复
                    _subtitleActivatedWhileMagpieAt = DateTime.UtcNow;
                    handled = true;
                    return new IntPtr(MA_ACTIVATE);
                }
                handled = true;
                return new IntPtr(MA_NOACTIVATE);
            }

            if (MagpieInterop.WM_MAGPIE_SCALINGCHANGED != 0 && (uint)msg == MagpieInterop.WM_MAGPIE_SCALINGCHANGED)
            {
                long state = wParam.ToInt64();
                if (state == 1 || state == 2 || state == 3)
                {
                    _magpieScalingActive = true;
                    _subtitleActivatedWhileMagpieAt = DateTime.MinValue;
                    if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                    {
                        Topmost = true;
                        // 不再加 WS_EX_NOACTIVATE，改由 WM_MOUSEACTIVATE 按点击区域精准分流
                        MagpieInterop.SetNoActivate(hwnd, false);
                        MagpieInterop.EnsureTopmostNoActivate(hwnd);
                        _ = Task.Delay(90).ContinueWith(delayTask =>
                        {
                            _ = Dispatcher.BeginInvoke(() =>
                            {
                                if (!_exiting && IsVisible && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
                                    MagpieInterop.EnsureTopmostNoActivate(hwnd);
                            });
                        });
                    }
                }
                else if (state == 0)
                {
                    _magpieScalingActive = false;
                    MagpieInterop.SetNoActivate(hwnd, false);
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

            IntPtr magpieHwnd = MagpieInterop.FindMagpieWindow();
            bool scalingNow = magpieHwnd != IntPtr.Zero;
            if (scalingNow && SharedWebViewEnv.Config.MagpieKeepOverlayAbove)
            {
                if (!_magpieScalingActive)
                {
                    _magpieScalingActive = true;
                    Topmost = true;
                    MagpieInterop.SetNoActivate(hwnd, false);
                }
                if (!IsWindowAbove(hwnd, magpieHwnd))
                    MagpieInterop.EnsureTopmostNoActivate(hwnd);
            }
            else if (_magpieScalingActive)
            {
                _magpieScalingActive = false;
                MagpieInterop.SetNoActivate(hwnd, false);
                Topmost = SharedWebViewEnv.Config.Topmost;
            }
        }
    }
}
```

## LunaShell/OverlayWindow.Messages.cs
```csharp
using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HTCAPTION = 2;
        private const int VK_LBUTTON = 0x01;

        private DateTime _lastCopyLookupAt = DateTime.MinValue;
        private DateTime _subtitleActivatedWhileMagpieAt = DateTime.MinValue;
        private bool _mouseDownInSubtitle;
        private bool _mouseDownInRuby;
        private Point _mouseDownPoint;
        private bool _mouseDownWasStoppingTypewriter;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private void PushTextToOverlay(string speaker, string text, string badge = "")
        {
            _currentSpeaker = speaker ?? "";
            _currentText = text ?? "";

            bool isHist = !string.IsNullOrEmpty(badge);
            if (isHist)
            {
                HistBadgeText.Text = badge;
                HistBadgeBorder.Visibility = Visibility.Visible;
            }
            else
            {
                HistBadgeBorder.Visibility = Visibility.Collapsed;
            }

            RenderSubtitle(_currentSpeaker, _currentText, allowTypewriter: !isHist);
            SyncMagpieZOrderTick();
        }

        private async Task DoLookupAsync(string word, bool skipClipboard = false, string displayBadgeHint = null)
        {
            word = (word ?? "").Trim();
            bool recentMagpieSelect = (DateTime.UtcNow - _subtitleActivatedWhileMagpieAt).TotalSeconds < 10;
            _subtitleActivatedWhileMagpieAt = DateTime.MinValue;
            if (!_dictWin.IsVisible)
                _wasMagpieScalingBeforeLookup = MagpieInterop.IsMagpieScaling() || recentMagpieSelect;
            else
                _wasMagpieScalingBeforeLookup |= MagpieInterop.IsMagpieScaling() || recentMagpieSelect;
            bool isUrl = word.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                         word.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(word) && !isUrl)
            {
                if (!skipClipboard)
                {
                    try { Clipboard.SetText(word); } catch { }
                }
                if (SharedWebViewEnv.Config.AutoMinimizeOnLookup && !_wasMagpieScalingBeforeLookup)
                    Win32.Minimize(_gameHwnd);
            }
            try
            {
                await _dictWin.LookupAsync(word, _gameHwnd, displayBadgeHint);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[LookupError] {ex}");
                MessageBox.Show(ex.Message, "LunaShell Dict Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StartNativeDrag()
        {
            if ((GetAsyncKeyState(VK_LBUTTON) & 0x8000) == 0) return;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            ReleaseCapture();
            SendMessageW(hwnd, WM_NCLBUTTONDOWN, new IntPtr(HTCAPTION), IntPtr.Zero);
            SharedWebViewEnv.Config.OverlayLeft = Left;
            SharedWebViewEnv.Config.OverlayTop = Top;
            SharedWebViewEnv.SaveConfig();
        }

        private void DragBtn_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            StartNativeDrag();
        }

        private void Bar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, BarBorder))
            {
                e.Handled = true;
                StartNativeDrag();
            }
        }

        private void PaletteBtn_Click(object sender, RoutedEventArgs e) => _palette.Open();
        private void WorkbenchBtn_Click(object sender, RoutedEventArgs e) { _wbWin.Show(); _wbWin.Activate(); }
        private void MagpieBtn_Click(object sender, RoutedEventArgs e) => ToggleMagpieScaling();
        private void ShotBtn_Click(object sender, RoutedEventArgs e) => SendScreenshotSafe();
        private void DictBtn_Click(object sender, RoutedEventArgs e) => _ = DoLookupAsync("");
        private void CopyBtn_Click(object sender, RoutedEventArgs e) => CopyCurrentLine();
        private void HideBtn_Click(object sender, RoutedEventArgs e) => ToggleOverlay();

        private void RootStack_MouseEnter(object sender, MouseEventArgs e)
        {
            _pointerInOverlay = true;
            UpdateToolbarOpacity();
        }

        private void RootStack_MouseLeave(object sender, MouseEventArgs e)
        {
            _pointerInOverlay = false;
            UpdateToolbarOpacity();
        }

        private void TriggerSelectionLookup(string sel, bool skipClipboard)
        {
            sel = (sel ?? "").Trim();
            if (string.IsNullOrEmpty(sel)) return;
            var now = DateTime.UtcNow;
            if ((now - _lastCopyLookupAt).TotalMilliseconds < 180) return;
            _lastCopyLookupAt = now;
            Dispatcher.BeginInvoke(() => _ = DoLookupAsync(sel, skipClipboard));
        }

        private void SubtitleBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
            {
                e.Handled = true;
                _mouseDownInSubtitle = false;
                StartNativeDrag();
                return;
            }
            _mouseDownWasStoppingTypewriter = _twTimer.IsEnabled;
            _mouseDownInSubtitle = true;
            _mouseDownPoint = e.GetPosition(SubtitleBox);
            StopTypewriter(true);
            if (!IsActive) Activate();
            Keyboard.Focus(SubtitleBox);
        }

        private void LookupToken(JapaneseToken token, int? displaySelStart = null, int? displaySelLen = null)
        {
            if (token == null || token.IsSkippable) return;

            if (displaySelStart.HasValue && displaySelLen.HasValue && SubtitleBox.Visibility == Visibility.Visible)
            {
                int selStart = displaySelStart.Value;
                int selLen = displaySelLen.Value;
                _ = Dispatcher.BeginInvoke(() =>
                {
                    if (selStart >= 0 && selStart + selLen <= (SubtitleBox.Text?.Length ?? 0))
                        SubtitleBox.Select(selStart, selLen);
                });
            }

            string lookupWord = token.BestLookupForm;
            string badgeHint = string.Equals(token.Surface, lookupWord, StringComparison.Ordinal)
                ? null
                : $"{token.Surface} → {lookupWord}";
            _ = DoLookupAsync(lookupWord, skipClipboard: false, displayBadgeHint: badgeHint);
        }

        private void SubtitleBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_mouseDownInSubtitle) return;
            _mouseDownInSubtitle = false;

            if (_mouseDownWasStoppingTypewriter || e.ClickCount > 1) return;
            if (!SharedWebViewEnv.Config.SudachiEnabled || !SharedWebViewEnv.Config.OverlayClickLookup) return;
            if (!string.IsNullOrEmpty(SubtitleBox.SelectedText)) return;

            var upPoint = e.GetPosition(SubtitleBox);
            if (Math.Abs(upPoint.X - _mouseDownPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(upPoint.Y - _mouseDownPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
                return;

            string displayText = SubtitleBox.Text ?? "";
            if (string.IsNullOrEmpty(displayText)) return;

            int charIdx = SubtitleBox.GetCharacterIndexFromPoint(upPoint, snapToText: false);
            if (charIdx < 0 || charIdx >= displayText.Length) return;

            int textIdx = charIdx - _currentTextStartInDisplay;
            if (textIdx < 0) return;

            if (!JapaneseTokenizerService.IsAvailable)
            {
                ShowToast(JapaneseTokenizerService.StatusMessage);
                return;
            }

            if (_displayTokenSpans.Count > 0)
            {
                var span = JapaneseTokenizerService.FindDisplayTokenAt(_displayTokenSpans, textIdx);
                if (span == null || span.Token.IsSkippable) return;
                LookupToken(span.Token, _currentTextStartInDisplay + span.DisplayStart, span.DisplayLength);
                return;
            }

            if (textIdx >= _currentText.Length) return;
            var tokens = (_tokenizedForText == _currentText && _currentTokens.Count > 0)
                ? _currentTokens
                : JapaneseTokenizerService.Tokenize(_currentText);
            _currentTokens = tokens;
            _tokenizedForText = _currentText;

            var token = JapaneseTokenizerService.FindTokenAt(tokens, textIdx);
            if (token == null || token.IsSkippable) return;
            LookupToken(token, _currentTextStartInDisplay + token.Start, token.Length);
        }

        private void RubySubtitleBlock_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
            {
                e.Handled = true;
                _mouseDownInRuby = false;
                StartNativeDrag();
                return;
            }
            _mouseDownWasStoppingTypewriter = _twTimer.IsEnabled;
            _mouseDownInRuby = true;
            _mouseDownPoint = e.GetPosition(RubySubtitleBlock);
            StopTypewriter(true);
            if (!IsActive) Activate();
        }

        private bool TryConsumeRubyTokenClick(MouseButtonEventArgs e)
        {
            if (!_mouseDownInRuby) return false;
            _mouseDownInRuby = false;
            if (_mouseDownWasStoppingTypewriter || e.ClickCount > 1) return false;
            if (!SharedWebViewEnv.Config.SudachiEnabled || !SharedWebViewEnv.Config.OverlayClickLookup) return false;

            var upPoint = e.GetPosition(RubySubtitleBlock);
            return Math.Abs(upPoint.X - _mouseDownPoint.X) <= SystemParameters.MinimumHorizontalDragDistance &&
                   Math.Abs(upPoint.Y - _mouseDownPoint.Y) <= SystemParameters.MinimumVerticalDragDistance;
        }

        private void RubySubtitleBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _mouseDownInRuby = false;
        }

        private void SubtitleLookupCurrent_Click(object sender, RoutedEventArgs e)
        {
            _ = DoLookupAsync(_currentText);
        }

        private void SubtitleBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C)
            {
                string sel = (SubtitleBox.SelectedText ?? "").Trim();
                if (!string.IsNullOrEmpty(sel))
                    TriggerSelectionLookup(sel, skipClipboard: true);
            }
        }

        private void SubtitleBox_Copying(object sender, DataObjectCopyingEventArgs e)
        {
            TriggerSelectionLookup(SubtitleBox.SelectedText, skipClipboard: true);
        }

        private void SubtitleLookup_Click(object sender, RoutedEventArgs e)
        {
            string sel = (SubtitleBox.SelectedText ?? "").Trim();
            _ = DoLookupAsync(string.IsNullOrEmpty(sel) ? _currentText : sel);
        }

        private void Overlay_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Delta == 0) return;
            e.Handled = true;
            StepBacklog(e.Delta > 0 ? 1 : -1);
        }

        private void Overlay_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool hasSel = !string.IsNullOrWhiteSpace(SubtitleBox.SelectedText);
            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                _palette.Open();
            }
            else if (e.Key == Key.PageUp || (e.Key == Key.Up && !hasSel))
            {
                e.Handled = true;
                StepBacklog(1);
            }
            else if (e.Key == Key.PageDown || (e.Key == Key.Down && !hasSel))
            {
                e.Handled = true;
                StepBacklog(-1);
            }
            else if (e.Key == Key.End)
            {
                e.Handled = true;
                JumpToLatestLine();
            }
            else if (e.Key == Key.Space)
            {
                e.Handled = true;
                SkipAnimation();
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
        Title="LunaShell Overlay"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        Topmost="True"
        ShowInTaskbar="False"
        ResizeMode="NoResize"
        SizeToContent="WidthAndHeight"
        PreviewMouseWheel="Overlay_PreviewMouseWheel"
        PreviewKeyDown="Overlay_PreviewKeyDown">
    <Window.Resources>
        <Style x:Key="OvBtn" TargetType="Button">
            <Setter Property="Width" Value="18" />
            <Setter Property="Height" Value="18" />
            <Setter Property="Margin" Value="0,0.5" />
            <Setter Property="Padding" Value="0" />
            <Setter Property="FontSize" Value="11" />
            <Setter Property="Foreground" Value="#DFE1E5" />
            <Setter Property="Background" Value="Transparent" />
            <Setter Property="BorderThickness" Value="0" />
            <Setter Property="Cursor" Value="Hand" />
            <Setter Property="Focusable" Value="False" />
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="Button">
                        <Border x:Name="bd" Background="{TemplateBinding Background}" CornerRadius="4">
                            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property="IsMouseOver" Value="True">
                                <Setter TargetName="bd" Property="Background" Value="#24FFFFFF" />
                                <Setter Property="Foreground" Value="#FFFFFF" />
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>

        <Style x:Key="OvCloseBtn" TargetType="Button" BasedOn="{StaticResource OvBtn}">
            <Setter Property="Template">
                <Setter.Value>
                    <ControlTemplate TargetType="Button">
                        <Border x:Name="bd" Background="{TemplateBinding Background}" CornerRadius="4">
                            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                        </Border>
                        <ControlTemplate.Triggers>
                            <Trigger Property="IsMouseOver" Value="True">
                                <Setter TargetName="bd" Property="Background" Value="#E6C94F4F" />
                                <Setter Property="Foreground" Value="#FFFFFF" />
                            </Trigger>
                        </ControlTemplate.Triggers>
                    </ControlTemplate>
                </Setter.Value>
            </Setter>
        </Style>
    </Window.Resources>

    <Grid x:Name="RootGrid" Background="{x:Null}">
        <StackPanel x:Name="RootStack" Orientation="Horizontal" VerticalAlignment="Top" Margin="4" Background="{x:Null}"
                    MouseEnter="RootStack_MouseEnter" MouseLeave="RootStack_MouseLeave">
            <!-- Left compact toolbar -->
            <Border x:Name="BarBorder" Width="24" Padding="2" Margin="0,0,6,0"
                    CornerRadius="7" VerticalAlignment="Top"
                    Background="#D618191D" BorderBrush="#1AFFFFFF" BorderThickness="1"
                    Cursor="SizeAll" MouseLeftButtonDown="Bar_MouseLeftButtonDown">
                <StackPanel>
                    <StackPanel x:Name="BarToolsPanel">
                        <Border Width="18" Height="18" Margin="0,0.5" CornerRadius="4" Background="Transparent"
                                Cursor="SizeAll" ToolTip="拖动悬浮窗（也可 Alt+左键 拖动字幕）"
                                MouseLeftButtonDown="DragBtn_MouseLeftButtonDown">
                            <TextBlock Text="⠿" FontSize="11" Foreground="#DFE1E5" HorizontalAlignment="Center" VerticalAlignment="Center" />
                        </Border>
                        <Button Content="⌘" Style="{StaticResource OvBtn}" Click="PaletteBtn_Click" ToolTip="命令面板" />
                        <Button Content="▤" Style="{StaticResource OvBtn}" Click="WorkbenchBtn_Click" ToolTip="工作台 (游戏库/Hook/台词库/设置)" />
                        <Button Content="⛶" Style="{StaticResource OvBtn}" Click="MagpieBtn_Click" ToolTip="Magpie 缩放游戏" />
                        <Button Content="📷" Style="{StaticResource OvBtn}" Click="ShotBtn_Click" ToolTip="截图" />
                        <Button Content="📖" Style="{StaticResource OvBtn}" Click="DictBtn_Click" ToolTip="查词浏览器" />
                        <Button Content="⧉" Style="{StaticResource OvBtn}" Click="CopyBtn_Click" ToolTip="复制当前台词" />
                    </StackPanel>
                    <Button x:Name="HideBtn" Content="✕" Style="{StaticResource OvCloseBtn}" Click="HideBtn_Click" ToolTip="隐藏字幕（仅保留此按钮）" />
                </StackPanel>
            </Border>

            <!-- Right subtitle box + toast -->
            <StackPanel VerticalAlignment="Top" Background="{x:Null}">
                <Grid x:Name="TextWrap" Background="{x:Null}">
                    <Border x:Name="TextBoxBorder" CornerRadius="8" Padding="14,7,14,8"
                            Background="#C718191D" BorderBrush="#14FFFFFF" BorderThickness="1"
                            HorizontalAlignment="Left" VerticalAlignment="Top">
                        <Grid>
                            <!-- Hidden TextBlock enforces exact shrink-wrap width/height for SizeToContent -->
                            <TextBlock x:Name="MeasureBlock" Visibility="Hidden" IsHitTestVisible="False"
                                       TextWrapping="Wrap" Margin="2,0,2,0" Padding="0" />
                            <TextBox x:Name="SubtitleBox" Style="{StaticResource JbReadOnlyText}"
                                     TextWrapping="Wrap" Margin="0" Padding="0"
                                     HorizontalScrollBarVisibility="Disabled"
                                     VerticalScrollBarVisibility="Disabled"
                                     VerticalContentAlignment="Top"
                                     SelectionBrush="#803574F0"
                                     IsInactiveSelectionHighlightEnabled="True"
                                     PreviewMouseLeftButtonDown="SubtitleBox_PreviewMouseLeftButtonDown"
                                     PreviewMouseLeftButtonUp="SubtitleBox_PreviewMouseLeftButtonUp"
                                     PreviewKeyDown="SubtitleBox_PreviewKeyDown"
                                     DataObject.Copying="SubtitleBox_Copying">
                                <TextBox.ContextMenu>
                                    <ContextMenu Background="{StaticResource JbBgPanel}"
                                                 Foreground="{StaticResource JbText}"
                                                 BorderBrush="{StaticResource JbBorder}"
                                                 BorderThickness="1">
                                        <MenuItem Header="查词" Click="SubtitleLookup_Click" />
                                        <Separator />
                                        <MenuItem Header="复制"
                                                  Command="ApplicationCommands.Copy"
                                                  CommandTarget="{Binding PlacementTarget, RelativeSource={RelativeSource AncestorType=ContextMenu}}" />
                                        <MenuItem Header="全选"
                                                  Command="ApplicationCommands.SelectAll"
                                                  CommandTarget="{Binding PlacementTarget, RelativeSource={RelativeSource AncestorType=ContextMenu}}" />
                                    </ContextMenu>
                                </TextBox.ContextMenu>
                            </TextBox>
                            <TextBlock x:Name="RubySubtitleBlock" Visibility="Collapsed"
                                       TextWrapping="Wrap" Margin="0" Padding="0"
                                       LineStackingStrategy="MaxHeight"
                                       PreviewMouseLeftButtonDown="RubySubtitleBlock_PreviewMouseLeftButtonDown"
                                       MouseLeftButtonUp="RubySubtitleBlock_MouseLeftButtonUp">
                                <TextBlock.ContextMenu>
                                    <ContextMenu Background="{StaticResource JbBgPanel}"
                                                 Foreground="{StaticResource JbText}"
                                                 BorderBrush="{StaticResource JbBorder}"
                                                 BorderThickness="1">
                                        <MenuItem Header="查当前句" Click="SubtitleLookupCurrent_Click" />
                                        <MenuItem Header="复制当前台词" Click="CopyBtn_Click" />
                                    </ContextMenu>
                                </TextBlock.ContextMenu>
                            </TextBlock>
                        </Grid>
                    </Border>

                    <Border x:Name="HistBadgeBorder" HorizontalAlignment="Right" VerticalAlignment="Top"
                            Margin="0,5,7,0" Padding="6,1" CornerRadius="4"
                            Background="#29FFFFFF" IsHitTestVisible="False" Visibility="Collapsed">
                        <TextBlock x:Name="HistBadgeText" FontSize="10" Foreground="#FFFFFF" />
                    </Border>
                </Grid>

                <Border x:Name="ToastBorder" HorizontalAlignment="Left" Margin="4,4,0,0"
                        Padding="8,2" CornerRadius="4"
                        Background="#EB1C1E22" BorderBrush="#38FFFFFF" BorderThickness="1"
                        IsHitTestVisible="False" Visibility="Collapsed">
                    <TextBlock x:Name="ToastText" FontSize="11" Foreground="#F2F3F5" />
                </Border>
            </StackPanel>
        </StackPanel>
    </Grid>
</Window>
```

## LunaShell/OverlayWindow.xaml.cs
```csharp
using System;
using System.ComponentModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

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
        private DispatcherTimer _magpieWatchTimer;
        private DispatcherTimer _twTimer;
        private DispatcherTimer _toastTimer;

        private long _gameHwnd;
        private string _currentSpeaker = "";
        private string _currentText = "";
        private string _lastRawText = "";
        private string _lastHookName = "";
        private string _lastHookCode = "";
        private string _lastSpeakerHint = "";
        private GameRecord _lastGameRecord;
        private bool _exiting;
        private bool _clickThrough;
        private bool _hookPaused;
        private bool _magpieScalingActive;
        private bool _wasMagpieScalingBeforeLookup;
        private bool _sendingShortcut;
        private bool _pointerInOverlay;
        private bool _subtitleHidden;

        public OverlayWindow()
        {
            InitializeComponent();
            Topmost = SharedWebViewEnv.Config.Topmost;
            RestorePositionSafe();

            _twTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(22) };
            _twTimer.Tick += TypewriterTimer_Tick;

            _toastTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1600) };
            _toastTimer.Tick += (_, __) =>
            {
                _toastTimer.Stop();
                ToastBorder.Visibility = Visibility.Collapsed;
            };

            Loaded += (_, __) => Init();
        }

        private void Init()
        {
            try
            {
                AppLog.Write("LunaShell Workbench v2 启动中...");
                GameDb.Init();
                TextScriptEngine.StartWatcher();

                _history = new HistoryStore();
                _history.LoadFromDb();
                _palette = new CommandPaletteWindow(BuildCommands(), w => _ = DoLookupAsync(w));
                _dictWin = new DictBrowserWindow(() => _palette.Open());
                _dictWin.OnReturnedToGame += OnDictReturnedToGame;
                _hook = new HookManager();

                _wbWin = CreateWorkbenchWindow();
                _dictWin.OnYomitanChanged += () => Dispatcher.BeginInvoke(() => _wbWin?.UpdateStatusBar());
                _wbWin.UpdateStatusBar();

                _tray = new TrayIconHelper(
                    () => Dispatcher.Invoke(() => { _wbWin.Show(); _wbWin.Activate(); }),
                    () => Dispatcher.Invoke(ToggleOverlay),
                    () => Dispatcher.Invoke(() => _palette.Open()),
                    () => Dispatcher.Invoke(() => _ = DoLookupAsync("")),
                    () => Dispatcher.Invoke(() => _wbWin.SwitchPage("settings")),
                    () => Dispatcher.Invoke(ResetPosition),
                    () => Dispatcher.Invoke(SendScreenshotSafe),
                    () => Dispatcher.Invoke(ExitApp));

                _hotkeys = new GlobalHotkeyHelper();
                _hotkeys.Attach(this);
                ApplyGlobalHotkeys();

                var overlayHwnd = new WindowInteropHelper(this).EnsureHandle();
                MagpieInterop.AllowMagpieMessages(overlayHwnd);
                _overlaySource = HwndSource.FromHwnd(overlayHwnd);
                _overlaySource?.AddHook(OverlayWndProc);
                _magpieWatchTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
                _magpieWatchTimer.Tick += (_, __) => SyncMagpieZOrderTick();
                _magpieWatchTimer.Start();

                ApplyStyleToOverlay();
                RenderSubtitle("", "LunaShell 已就绪 · 点 ▤ 启动或附加游戏", allowTypewriter: false);

                _hook.InitHost64();
                if (SharedWebViewEnv.Config.SudachiEnabled)
                    JapaneseTokenizerService.WarmupInBackground(() => Dispatcher.BeginInvoke(() => _wbWin?.UpdateSudachiStatusUI()));
                _ = Task.Delay(600).ContinueWith(delayTask =>
                {
                    _ = Dispatcher.BeginInvoke(() =>
                    {
                        if (!_exiting && _dictWin != null)
                            _ = _dictWin.PrewarmAsync();
                    });
                });
                if (SharedWebViewEnv.Config.ShowWorkbenchOnStart)
                {
                    _wbWin.Show();
                    _wbWin.Activate();
                }
                AppLog.Write("LunaShell v2 就绪（原生零拷贝悬浮窗）。");
            }
            catch (Exception ex)
            {
                AppLog.Write($"[启动初始化失败] {ex}");
                MessageBox.Show($"LunaShell 启动初始化失败：\n{ex.Message}\n\n详情已写入 logs/lunashell.log", "LunaShell 启动错误", MessageBoxButton.OK, MessageBoxImage.Error);
                ExitApp();
            }
        }

        private WorkbenchWindow CreateWorkbenchWindow() => new WorkbenchWindow(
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
                long gid = game?.Id ?? 0;
                if (string.IsNullOrEmpty(tx)) return null;
                if (_history.IsDuplicateInDb(gid, sp, tx, out string dupReason))
                {
                    string preview = tx.Replace("\r", "").Replace("\n", " ");
                    if (preview.Length > 60) preview = preview.Substring(0, 60) + "…";
                    AppLog.Write($"[DB去重] 已拦截 ({dupReason}): {preview}");
                    return null;
                }

                _history.AddProcessed(gid, game?.Title ?? "", sp, tx, rawText, hookCode, hookName, speakerHint);
                PushTextToOverlay(sp, tx);
                return (sp, tx);
            },
            (hwnd, _) => { if (hwnd != 0) _gameHwnd = hwnd; },
            (sp, tx) => PushTextToOverlay(sp, tx),
            ApplyStyleToOverlay, ToggleOverlay, () => _palette.Open(), w => _ = DoLookupAsync(w),
            ResetPosition, () => _ = _dictWin.PromptLoadYomitanAsync(), ApplyGlobalHotkeys,
            () => _dictWin.IsYomitanReady, ExitApp, () => _ = LoadAnimScriptAsync(true),
            () => (_lastRawText, _lastHookName, _lastHookCode, _lastGameRecord), SendScreenshotSafe);

        private void OnDictReturnedToGame()
        {
            if (_wasMagpieScalingBeforeLookup && SharedWebViewEnv.Config.MagpieRestoreOnBack && !MagpieInterop.IsMagpieScaling())
            {
                _wasMagpieScalingBeforeLookup = false;
                _ = Task.Delay(180).ContinueWith(_ => MagpieInterop.TriggerMagpieAsync(_gameHwnd));
            }
            else
            {
                _wasMagpieScalingBeforeLookup = false;
            }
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
            try { _twTimer?.Stop(); _toastTimer?.Stop(); } catch { }
            try { _magpieWatchTimer?.Stop(); _overlaySource?.RemoveHook(OverlayWndProc); } catch { }
            try { TextScriptEngine.StopWatcher(); } catch { }
            try { _hotkeys?.Dispose(); } catch { }
            try { _tray?.Dispose(); } catch { }
            try { _palette?.Close(); } catch { }
            try { _wbWin?.ForceClose(); } catch { }
            try { _dictWin?.ForceClose(); } catch { }
            try { _hook?.Dispose(); } catch { }
            try { AppLog.Flush(); } catch { }
            try { Application.Current.Shutdown(); } catch { }
            Environment.Exit(0);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            if (!_exiting) { e.Cancel = true; ExitApp(); return; }
            base.OnClosing(e);
        }
    }
}
```

## LunaShell/RealtimeBeepGuard.cs
```csharp
using System;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;

namespace LunaShell
{
    public sealed class RealtimeBeepGuard : IDisposable
    {
        private readonly object _lock = new object();
        private uint _targetPid;
        private DateTime _armedUntil = DateTime.MinValue;
        private DateTime _mutedAt = DateTime.MinValue;
        private DateTime _muteHoldUntil = DateTime.MinValue;
        private bool _isMuted;
        private int _hitStreak;
        private AudioSessionControl _cachedSession;
        private DateTime _lastSessionProbeAt = DateTime.MinValue;
        private float _targetFreqHz = 1000f;

        public bool IsMuted { get { lock (_lock) return _isMuted; } }

        public void BindPid(uint pid)
        {
            lock (_lock)
            {
                if (_targetPid == pid) return;
                SetMutedLocked(false);
                ReleaseSessionLocked();
                _targetPid = pid;
                _lastSessionProbeAt = DateTime.MinValue;
                _hitStreak = 0;
            }
        }

        public void Arm(TimeSpan duration, float targetFreqHz = 1000f)
        {
            lock (_lock)
            {
                _targetFreqHz = targetFreqHz > 200f ? targetFreqHz : 1000f;
                _armedUntil = DateTime.UtcNow + duration;
                _hitStreak = 0;
            }
        }

        public void ProcessChunk(float[] mono, int sampleRate)
        {
            if (mono == null || mono.Length < 64) return;
            lock (_lock)
            {
                if (_targetPid == 0) return;

                var now = DateTime.UtcNow;
                if (now > _armedUntil)
                {
                    if (_isMuted) SetMutedLocked(false);
                    _hitStreak = 0;
                    return;
                }

                if (_isMuted)
                {
                    if (now >= _muteHoldUntil || (now - _mutedAt).TotalMilliseconds > 450)
                    {
                        SetMutedLocked(false);
                        _hitStreak = 0;
                    }
                    return;
                }

                double sumSq = 0;
                for (int i = 0; i < mono.Length; i++) sumSq += mono[i] * mono[i];
                double rms = Math.Sqrt(sumSq / mono.Length);
                double ratio = GoertzelToneRatio(mono, sampleRate, _targetFreqHz, sumSq);

                if (rms > 0.0015 && ratio >= 0.78)
                {
                    _hitStreak++;
                    if (_hitStreak >= 2)
                    {
                        _muteHoldUntil = now.AddMilliseconds(280);
                        SetMutedLocked(true);
                    }
                }
                else
                {
                    _hitStreak = 0;
                }
            }
        }

        private static double GoertzelToneRatio(float[] x, int sr, float freq, double sumSq)
        {
            if (sumSq < 1e-10) return 0;
            double w = 2.0 * Math.PI * freq / sr;
            double coeff = 2.0 * Math.Cos(w);
            double s1 = 0, s2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double s0 = x[i] + coeff * s1 - s2;
                s2 = s1;
                s1 = s0;
            }
            double power = s1 * s1 + s2 * s2 - coeff * s1 * s2;
            return (2.0 * power) / (x.Length * sumSq + 1e-9);
        }

        private void SetMutedLocked(bool mute)
        {
            if (_isMuted == mute) return;
            try
            {
                var session = EnsureSessionLocked();
                if (session != null)
                {
                    session.SimpleAudioVolume.Mute = mute;
                    _isMuted = mute;
                    if (mute) _mutedAt = DateTime.UtcNow;
                    AppLog.Write(mute ? "[RealtimeBeep] 检测到 1kHz 哔声，已瞬时静音游戏进程" : "[RealtimeBeep] 哔声结束，已恢复游戏音量");
                }
            }
            catch (COMException)
            {
                ReleaseSessionLocked();
                _isMuted = false;
            }
            catch { _isMuted = false; }
        }

        private AudioSessionControl EnsureSessionLocked()
        {
            if (_cachedSession != null)
            {
                try
                {
                    if ((int)_cachedSession.State != 2) return _cachedSession;
                }
                catch { }
                ReleaseSessionLocked();
            }
            if (_targetPid == 0) return null;

            var now = DateTime.UtcNow;
            if ((now - _lastSessionProbeAt).TotalMilliseconds < 500) return null;
            _lastSessionProbeAt = now;

            using var enumerator = new MMDeviceEnumerator();
            using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
            var sessions = device.AudioSessionManager.Sessions;
            AudioSessionControl found = null;
            for (int i = 0; i < sessions.Count; i++)
            {
                var s = sessions[i];
                if (found == null && s.GetProcessID == _targetPid)
                    found = s;
                else
                    s.Dispose();
            }
            _cachedSession = found;
            return found;
        }

        private void ReleaseSessionLocked()
        {
            try { _cachedSession?.Dispose(); } catch { }
            _cachedSession = null;
        }

        public void Dispose()
        {
            lock (_lock)
            {
                SetMutedLocked(false);
                ReleaseSessionLocked();
                _targetPid = 0;
            }
        }
    }
}
```

## LunaShell/RealtimeCablePassthrough.cs
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace LunaShell
{
    public sealed record AudioDeviceItem(string Id, string Name) { public override string ToString() => Name; }

    public sealed class RealtimeCablePassthrough : IDisposable
    {
        private sealed class Block
        {
            public float[] L, R, Mono;
            public double Ratio, Rms;
            public bool IsBeep;
        }

        private readonly object _lock = new object();
        private MMDevice _capDev;
        private MMDevice _renDev;
        private WasapiCapture _cap;
        private WasapiOut _out;
        private BufferedWaveProvider _convBuf;
        private ISampleProvider _convSample;
        private float[] _readFloatBuf = Array.Empty<float>();
        private BufferedWaveProvider _outBuf;
        private CableDspEngine _dsp;
        private readonly Queue<Block> _lookahead = new Queue<Block>();
        private readonly List<float> _accL = new List<float>();
        private readonly List<float> _accR = new List<float>();
        private int _blockSize = 480;
        private int _sr = 48000;
        private const int LookaheadBlocks = 6; // 60ms 前瞻，连第 1ms 哔声都能提前拦截
        private bool _inBeep;
        private float[] _lastNasalTail = Array.Empty<float>();
        private DateTime _armedUntil = DateTime.MinValue;
        private byte[] _writeBytes = Array.Empty<byte>();

        public bool IsRunning { get { lock (_lock) return _cap != null; } }
        public int ReplacedCount { get; private set; }
        public bool AlwaysGuard { get; set; }
        public event Action<string> OnStatus;

        public static (List<AudioDeviceItem> inputs, List<AudioDeviceItem> outputs) ListDevices()
        {
            var ins = new List<AudioDeviceItem>();
            var outs = new List<AudioDeviceItem>();
            using var en = new MMDeviceEnumerator();
            foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
                using (d) ins.Add(new AudioDeviceItem(d.ID, d.FriendlyName));
            foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                using (d) outs.Add(new AudioDeviceItem(d.ID, d.FriendlyName));
            return (ins, outs);
        }

        public void Arm(TimeSpan duration) { lock (_lock) _armedUntil = DateTime.UtcNow + duration; }

        public bool Start(string captureId, string renderId, out string message)
        {
            Stop();
            try
            {
                using var en = new MMDeviceEnumerator();
                MMDevice capDev = null;
                if (!string.IsNullOrEmpty(captureId))
                {
                    try
                    {
                        var d = en.GetDevice(captureId);
                        if (d.State == DeviceState.Active) capDev = d;
                        else d.Dispose();
                    }
                    catch { }
                }
                if (capDev == null)
                {
                    foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
                    {
                        if (capDev == null && d.FriendlyName.IndexOf("CABLE Output", StringComparison.OrdinalIgnoreCase) >= 0)
                            capDev = d;
                        else
                            d.Dispose();
                    }
                }
                if (capDev == null) { message = "未找到 CABLE Output 输入设备，请确认 VB-Cable 已安装并启用"; return false; }
                _capDev = capDev;

                MMDevice renDev = null;
                if (!string.IsNullOrEmpty(renderId))
                {
                    try
                    {
                        var d = en.GetDevice(renderId);
                        if (d.State == DeviceState.Active && d.FriendlyName.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) < 0)
                            renDev = d;
                        else
                            d.Dispose();
                    }
                    catch { }
                }
                if (renDev == null)
                {
                    try
                    {
                        var def = en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                        if (def.State == DeviceState.Active && def.FriendlyName.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) < 0)
                            renDev = def;
                        else
                            def.Dispose();
                    }
                    catch { }
                }
                if (renDev == null)
                {
                    foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                    {
                        if (renDev == null && d.FriendlyName.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) < 0)
                            renDev = d;
                        else
                            d.Dispose();
                    }
                }
                if (renDev == null) { Stop(); message = "未找到可用的真实扬声器/耳机输出设备"; return false; }
                _renDev = renDev;

                _cap = new WasapiCapture(capDev, false, 20);
                var wf = _cap.WaveFormat;
                _sr = wf.SampleRate;
                _convBuf = new BufferedWaveProvider(wf) { DiscardOnBufferOverflow = true, ReadFully = false };
                _convSample = _convBuf.ToSampleProvider();
                _blockSize = Math.Max(128, _sr / 100); // 10ms 帧块
                _dsp = new CableDspEngine(_sr);
                _lookahead.Clear(); _accL.Clear(); _accR.Clear(); _inBeep = false; ReplacedCount = 0;

                var outFmt = WaveFormat.CreateIeeeFloatWaveFormat(_sr, 2);
                _outBuf = new BufferedWaveProvider(outFmt) { DiscardOnBufferOverflow = true, BufferDuration = TimeSpan.FromMilliseconds(500) };

                int renSr = _sr;
                try { renSr = renDev.AudioClient.MixFormat.SampleRate; } catch { }
                _out = new WasapiOut(renDev, AudioClientShareMode.Shared, false, 40);
                if (renSr != _sr) _out.Init(new WdlResamplingSampleProvider(_outBuf.ToSampleProvider(), renSr));
                else _out.Init(_outBuf);

                _cap.DataAvailable += OnCaptureData;
                _out.Play();
                _cap.StartRecording();
                message = $"直通运行中: {capDev.FriendlyName} → {renDev.FriendlyName} ({_sr}Hz, 60ms 前瞻)";
                AppLog.Write($"[VB-Cable] {message}");
                return true;
            }
            catch (Exception ex)
            {
                Stop();
                message = $"VB-Cable 直通启动失败: {ex.Message}";
                AppLog.Write($"[VB-Cable] {message}");
                return false;
            }
        }

        private void OnCaptureData(object sender, WaveInEventArgs e)
        {
            var cap = _cap;
            var convBuf = _convBuf;
            var convSample = _convSample;
            if (e.BytesRecorded <= 0 || cap == null || convBuf == null || convSample == null) return;
            WaveFormat wf;
            try { wf = cap.WaveFormat; }
            catch { return; }
            if (wf == null || wf.BlockAlign <= 0) return;

            int ch = wf.Channels;
            int estSamples = (e.BytesRecorded / wf.BlockAlign) * ch;
            if (estSamples <= 0) return;

            lock (_lock)
            {
                if (_cap == null || _convBuf == null || _convSample == null) return;
                if (_readFloatBuf.Length < estSamples) _readFloatBuf = new float[estSamples];
                _convBuf.AddSamples(e.Buffer, 0, e.BytesRecorded);
                int read = _convSample.Read(_readFloatBuf, 0, estSamples);
                int frames = read / ch;
                for (int f = 0; f < frames; f++)
                {
                    int off0 = f * ch;
                    float l = _readFloatBuf[off0];
                    float r = ch > 1 ? _readFloatBuf[off0 + 1] : l;
                    _accL.Add(l); _accR.Add(r);
                }

                while (_accL.Count >= _blockSize)
                {
                    var blk = new Block { L = new float[_blockSize], R = new float[_blockSize], Mono = new float[_blockSize] };
                    for (int i = 0; i < _blockSize; i++)
                    {
                        blk.L[i] = _accL[i]; blk.R[i] = _accR[i];
                        blk.Mono[i] = 0.5f * (_accL[i] + _accR[i]);
                    }
                    _accL.RemoveRange(0, _blockSize);
                    _accR.RemoveRange(0, _blockSize);

                    bool armed = AlwaysGuard || DateTime.UtcNow <= _armedUntil;
                    blk.Ratio = CableDspEngine.GoertzelRatio(blk.Mono, 1000f, _sr, out blk.Rms);
                    blk.IsBeep = armed && blk.Rms > 0.0012 && blk.Ratio >= 0.72;

                    // 回溯前瞻队列末尾一块，提前吃掉哔声刚起音的前 2~5ms 边缘，做到 0ms 漏音
                    if (blk.IsBeep && _lookahead.Count > 0)
                    {
                        var prev = _lookahead.Last();
                        if (!prev.IsBeep && prev.Ratio >= 0.30) prev.IsBeep = true;
                    }

                    _lookahead.Enqueue(blk);
                    if (_lookahead.Count > LookaheadBlocks) FlushBlock(_lookahead.Dequeue());
                }
            }
        }

        private void FlushBlock(Block blk)
        {
            float[] outL = blk.L, outR = blk.R;
            if (blk.IsBeep)
            {
                bool entering = !_inBeep;
                if (entering) { _dsp.BeginBeep(); _inBeep = true; ReplacedCount++; OnStatus?.Invoke($"[VB-Cable] 实时拦截并替换 1kHz 哔声 (累计 {ReplacedCount} 次)"); }
                var nasal = _dsp.RenderNasalBlock(_blockSize);
                outL = new float[_blockSize]; outR = new float[_blockSize];
                for (int i = 0; i < _blockSize; i++)
                {
                    float a = entering ? 0.5f * (1f - MathF.Cos(MathF.PI * i / _blockSize)) : 1f;
                    outL[i] = blk.L[i] * (1f - a) + nasal[i] * a;
                    outR[i] = blk.R[i] * (1f - a) + nasal[i] * a;
                }
                _lastNasalTail = nasal;
            }
            else
            {
                if (_inBeep && _lastNasalTail.Length == _blockSize)
                {
                    outL = new float[_blockSize]; outR = new float[_blockSize];
                    for (int i = 0; i < _blockSize; i++)
                    {
                        float a = 0.5f * (1f - MathF.Cos(MathF.PI * i / _blockSize));
                        outL[i] = _lastNasalTail[i] * (1f - a) + blk.L[i] * a;
                        outR[i] = _lastNasalTail[i] * (1f - a) + blk.R[i] * a;
                    }
                    _inBeep = false;
                }
                _dsp.PushCleanHistory(blk.Mono);
            }

            int bytes = _blockSize * 2 * 4;
            if (_writeBytes.Length < bytes) _writeBytes = new byte[bytes];
            var floatSpan = MemoryMarshal.Cast<byte, float>(_writeBytes.AsSpan(0, bytes));
            for (int i = 0; i < _blockSize; i++)
            {
                floatSpan[i * 2] = outL[i];
                floatSpan[i * 2 + 1] = outR[i];
            }
            _outBuf?.AddSamples(_writeBytes, 0, bytes);
        }

        public void Stop()
        {
            WasapiCapture cap;
            WasapiOut outDev;
            MMDevice capDev, renDev;
            lock (_lock)
            {
                cap = _cap; _cap = null;
                outDev = _out; _out = null;
                capDev = _capDev; _capDev = null;
                renDev = _renDev; _renDev = null;
                _convBuf = null; _convSample = null;
                _outBuf = null;
                _lookahead.Clear();
            }
            try { cap?.StopRecording(); } catch { }
            try { cap?.Dispose(); } catch { }
            try { outDev?.Stop(); } catch { }
            try { outDev?.Dispose(); } catch { }
            try { capDev?.Dispose(); } catch { }
            try { renDev?.Dispose(); } catch { }
        }

        public void Dispose() => Stop();
    }
}
```

## LunaShell/SharedWebViewEnv.cs
```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using SharedWebView;

namespace LunaShell
{
    public static class SharedWebViewEnv
    {
        public const string ProfileName = "LunaShell";

        private static readonly object _configLock = new object();
        private static readonly SemaphoreSlim _extLock = new SemaphoreSlim(1, 1);
        private static AppConfig _cfg;
        private static CoreWebView2Profile _lastProfile;
        private static CoreWebView2Profile _extraExtsProfile;

        public static string ConfigPath => Path.Combine(AppContext.BaseDirectory, "config.json");
        public static string ExtensionsDir => Path.Combine(AppContext.BaseDirectory, "data", "extensions");

        public static string UserDataFolder
        {
            get
            {
                ApplyFolderOverride();
                return SharedWebViewHost.UserDataFolder;
            }
        }

        public static Dictionary<string, string> DefaultHotkeys() => AppConfig.CreateDefaultHotkeys();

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
                _cfg.ExtensionDirs ??= new Dictionary<string, string>();
                _cfg.ExtensionPages ??= new Dictionary<string, string>();
                _cfg.SavedHooksByExe ??= new Dictionary<string, List<string>>();
                _cfg.SavedNameHooksByExe ??= new Dictionary<string, List<string>>();
                _cfg.Hotkeys ??= new Dictionary<string, string>();
                foreach (var kv in DefaultHotkeys())
                {
                    if (!_cfg.Hotkeys.ContainsKey(kv.Key))
                        _cfg.Hotkeys[kv.Key] = kv.Value;
                }
                if (_cfg.ConfigVersion < 3)
                {
                    _cfg.VoiceRepairEnabled = true;
                    if (string.IsNullOrWhiteSpace(_cfg.ScreenshotSendKey) || _cfg.ScreenshotSendKey == "Win+Shift+S")
                        _cfg.ScreenshotSendKey = "Alt+Shift+S";
                    _cfg.ConfigVersion = 3;
                    SaveConfig();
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
            lock (_configLock)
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
        }

        private static void ApplyFolderOverride()
        {
            string envDir = Environment.GetEnvironmentVariable("LUNASHELL_WEBVIEW_DATA");
            if (!string.IsNullOrWhiteSpace(envDir))
            {
                SharedWebViewHost.Configure(Path.GetFullPath(Environment.ExpandEnvironmentVariables(envDir.Trim()), AppContext.BaseDirectory));
                return;
            }

            string cfgDir = Config.WebViewDataDir;
            if (!string.IsNullOrWhiteSpace(cfgDir))
            {
                SharedWebViewHost.Configure(Path.GetFullPath(Environment.ExpandEnvironmentVariables(cfgDir.Trim()), AppContext.BaseDirectory));
                return;
            }

            SharedWebViewHost.Configure(null);
        }

        public static Task<CoreWebView2Environment> GetAsync()
        {
            ApplyFolderOverride();
            return SharedWebViewHost.GetEnvironmentAsync();
        }

        public static Task<CoreWebView2> EnsureOverlayAsync(WebView2 webView)
        {
            ApplyFolderOverride();
            return SharedWebViewHost.EnsureAsync(webView, ProfileName, inPrivate: true, defaultBackground: Color.Transparent);
        }

        public static async Task<CoreWebView2> EnsureAppViewAsync(
            WebView2 webView,
            Func<bool> shouldShow = null,
            Action onRevealed = null)
        {
            ApplyFolderOverride();
            var core = await SharedWebViewHost.EnsureAsync(
                webView,
                ProfileName,
                inPrivate: false,
                shouldShow: shouldShow,
                onRevealed: onRevealed);
            _lastProfile = core.Profile;
            await EnsureExtraExtensionsAsync(core.Profile);
            return core;
        }

        public static Task ClearDiskCacheAsync() => SharedWebViewHost.ClearCacheAsync(_lastProfile);

        public static async Task EnsureExtraExtensionsAsync(CoreWebView2Profile profile)
        {
            if (profile == null) return;
            await _extLock.WaitAsync();
            try
            {
                if (ReferenceEquals(_extraExtsProfile, profile)) return;
                _extraExtsProfile = profile;
                if (Config.ExtensionDirs.Count == 0) return;

                var installed = await profile.GetBrowserExtensionsAsync();
                var installedIds = new HashSet<string>(installed.Select(e => e.Id), StringComparer.OrdinalIgnoreCase);
                bool changed = false;

                foreach (var kv in Config.ExtensionDirs.ToArray())
                {
                    if (installedIds.Contains(kv.Key)) continue;
                    string dir = kv.Value;
                    string manifest = string.IsNullOrWhiteSpace(dir) ? "" : Path.Combine(dir, "manifest.json");
                    if (!File.Exists(manifest)) continue;
                    try
                    {
                        var added = await profile.AddBrowserExtensionAsync(dir);
                        if (!string.Equals(added.Id, kv.Key, StringComparison.OrdinalIgnoreCase))
                        {
                            Config.ExtensionDirs.Remove(kv.Key);
                            Config.ExtensionDirs[added.Id] = dir;
                            changed = true;
                        }
                        if (!Config.ExtensionPages.ContainsKey(added.Id))
                        {
                            string page = ReadManifestEntryPage(manifest);
                            if (!string.IsNullOrEmpty(page))
                            {
                                Config.ExtensionPages[added.Id] = page;
                                changed = true;
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        AppLog.Write($"[拓展恢复失败] {dir}: {ex.Message}");
                    }
                }
                if (changed) SaveConfig();
            }
            finally
            {
                _extLock.Release();
            }
        }

        public static async Task<(CoreWebView2BrowserExtension ext, string entryPage)> InstallExtensionAsync(
            CoreWebView2Profile profile,
            string fileOrDirPath)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            if (string.IsNullOrWhiteSpace(fileOrDirPath)) throw new ArgumentException("路径为空");

            string extDir;
            if (Directory.Exists(fileOrDirPath))
            {
                extDir = Path.GetFullPath(fileOrDirPath);
            }
            else if (File.Exists(fileOrDirPath))
            {
                string ext = Path.GetExtension(fileOrDirPath).ToLowerInvariant();
                if (Path.GetFileName(fileOrDirPath).Equals("manifest.json", StringComparison.OrdinalIgnoreCase))
                    extDir = Path.GetDirectoryName(Path.GetFullPath(fileOrDirPath))!;
                else if (ext == ".zip" || ext == ".crx")
                    extDir = ExtractExtensionPackage(fileOrDirPath);
                else
                    throw new NotSupportedException("仅支持拓展文件夹、manifest.json、.zip 或 .crx 文件");
            }
            else
            {
                throw new FileNotFoundException("找不到指定的拓展文件或目录", fileOrDirPath);
            }

            string manifestPath = Path.Combine(extDir, "manifest.json");
            if (!File.Exists(manifestPath))
                throw new FileNotFoundException("目标目录内未找到 manifest.json", manifestPath);

            string entryPage = ReadManifestEntryPage(manifestPath);

            await _extLock.WaitAsync();
            try
            {
                var added = await profile.AddBrowserExtensionAsync(extDir);
                Config.ExtensionDirs[added.Id] = extDir;
                if (!string.IsNullOrEmpty(entryPage))
                    Config.ExtensionPages[added.Id] = entryPage;
                SaveConfig();
                AppLog.Write($"已安装浏览器拓展: {added.Name} ({added.Id})");
                return (added, GetExtensionEntryUrl(added));
            }
            finally
            {
                _extLock.Release();
            }
        }

        public static async Task RemoveExtensionAsync(CoreWebView2Profile profile, CoreWebView2BrowserExtension ext)
        {
            if (ext == null) return;
            await _extLock.WaitAsync();
            try
            {
                string id = ext.Id;
                string name = ext.Name;
                await ext.RemoveAsync();
                bool changed = Config.ExtensionDirs.Remove(id) | Config.ExtensionPages.Remove(id);
                if (string.Equals(Config.YomitanId, id, StringComparison.OrdinalIgnoreCase))
                {
                    Config.YomitanId = "";
                    changed = true;
                }
                if (changed) SaveConfig();
                AppLog.Write($"已卸载浏览器拓展: {name} ({id})");
            }
            finally
            {
                _extLock.Release();
            }
        }

        public static string GetExtensionEntryUrl(CoreWebView2BrowserExtension ext)
        {
            if (ext == null) return "";
            if (Config.ExtensionPages.TryGetValue(ext.Id, out var page) && !string.IsNullOrWhiteSpace(page))
                return $"chrome-extension://{ext.Id}/{page.TrimStart('/')}";
            if (string.Equals(ext.Id, Config.YomitanId, StringComparison.OrdinalIgnoreCase) ||
                (ext.Name != null && ext.Name.IndexOf("Yomitan", StringComparison.OrdinalIgnoreCase) >= 0))
                return $"chrome-extension://{ext.Id}/settings.html";
            return $"chrome-extension://{ext.Id}/options.html";
        }

        private static string ExtractExtensionPackage(string packagePath)
        {
            Directory.CreateDirectory(ExtensionsDir);
            string baseName = Path.GetFileNameWithoutExtension(packagePath);
            string safeName = string.Concat(baseName.Where(c => !Path.GetInvalidFileNameChars().Contains(c) && c != '.')).Trim();
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "ext";
            string targetDir = Path.Combine(ExtensionsDir, $"{safeName}_{DateTime.Now:yyyyMMddHHmmss}");
            Directory.CreateDirectory(targetDir);

            try
            {
                using var fs = new FileStream(packagePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                long zipOffset = DetectCrxZipOffset(fs);
                using Stream zipStream = zipOffset == 0 ? fs : CopySliceToMemoryStream(fs, zipOffset);
                using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read, leaveOpen: true);

                string fullRoot = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                                  + Path.DirectorySeparatorChar;
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;
                    string destPath = Path.GetFullPath(Path.Combine(targetDir, entry.FullName));
                    if (!destPath.StartsWith(fullRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    string dir = Path.GetDirectoryName(destPath);
                    if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                    entry.ExtractToFile(destPath, overwrite: true);
                }

                if (File.Exists(Path.Combine(targetDir, "manifest.json")))
                    return targetDir;

                var manifests = Directory.GetFiles(targetDir, "manifest.json", SearchOption.AllDirectories)
                    .OrderBy(p => p.Length)
                    .ToList();
                if (manifests.Count > 0)
                    return Path.GetDirectoryName(manifests[0])!;

                throw new FileNotFoundException("压缩包内未找到 manifest.json");
            }
            catch
            {
                try { if (Directory.Exists(targetDir)) Directory.Delete(targetDir, true); } catch { }
                throw;
            }
        }

        private static long DetectCrxZipOffset(FileStream fs)
        {
            if (fs.Length < 12) return 0;
            Span<byte> hdr = stackalloc byte[16];
            int read = fs.Read(hdr);
            fs.Position = 0;
            if (read < 12) return 0;

            if (hdr[0] == (byte)'C' && hdr[1] == (byte)'r' && hdr[2] == (byte)'2' && hdr[3] == (byte)'4')
            {
                uint version = BitConverter.ToUInt32(hdr.Slice(4, 4));
                if (version == 2 && read >= 16)
                {
                    uint pubLen = BitConverter.ToUInt32(hdr.Slice(8, 4));
                    uint sigLen = BitConverter.ToUInt32(hdr.Slice(12, 4));
                    return 16L + pubLen + sigLen;
                }
                if (version == 3)
                {
                    uint hdrSize = BitConverter.ToUInt32(hdr.Slice(8, 4));
                    return 12L + hdrSize;
                }
                throw new InvalidDataException($"不支持的 CRX 格式版本: {version}");
            }
            return 0;
        }

        private static MemoryStream CopySliceToMemoryStream(FileStream fs, long offset)
        {
            if (offset < 0 || offset >= fs.Length)
                throw new InvalidDataException("CRX 包头偏移无效");
            var ms = new MemoryStream();
            fs.Position = offset;
            fs.CopyTo(ms);
            ms.Position = 0;
            return ms;
        }

        private static string ReadManifestEntryPage(string manifestPath)
        {
            try
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
                var root = doc.RootElement;
                if (root.TryGetProperty("options_page", out var op) && op.ValueKind == JsonValueKind.String)
                    return op.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("options_ui", out var oui) && oui.ValueKind == JsonValueKind.Object &&
                    oui.TryGetProperty("page", out var ouip) && ouip.ValueKind == JsonValueKind.String)
                    return ouip.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("action", out var act) && act.ValueKind == JsonValueKind.Object &&
                    act.TryGetProperty("default_popup", out var ap) && ap.ValueKind == JsonValueKind.String)
                    return ap.GetString()?.TrimStart('/') ?? "";
                if (root.TryGetProperty("browser_action", out var ba) && ba.ValueKind == JsonValueKind.Object &&
                    ba.TryGetProperty("default_popup", out var bp) && bp.ValueKind == JsonValueKind.String)
                    return bp.GetString()?.TrimStart('/') ?? "";
            }
            catch { }
            return "";
        }

        public static async Task<string> EnsureYomitanAsync(CoreWebView2Profile profile)
        {
            _lastProfile = profile;
            await EnsureExtraExtensionsAsync(profile);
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
using Jint;

namespace LunaShell
{
    public static class TextScriptEngine
    {
        private static readonly object _lock = new object();
        private static readonly Dictionary<string, ScriptRuntime> _cache = new Dictionary<string, ScriptRuntime>(StringComparer.OrdinalIgnoreCase);
        private static FileSystemWatcher _watcher;
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public const string DefaultScriptContent = TextScriptDefaults.DefaultScriptContent;
        public const string GameScriptTemplate = TextScriptDefaults.GameScriptTemplate;
        public static string ScriptsDir => Path.Combine(AppContext.BaseDirectory, "scripts");
        public static string GamesScriptsDir => Path.Combine(ScriptsDir, "games");
        public static string DefaultScriptPath => Path.Combine(ScriptsDir, "default.js");
        public static string CleanSpeakerName(string raw) => TextScriptDefaults.CleanSpeakerName(raw);

        public static void EnsureDefaultScript()
        {
            Directory.CreateDirectory(ScriptsDir);
            Directory.CreateDirectory(GamesScriptsDir);
            if (!File.Exists(DefaultScriptPath))
                File.WriteAllText(DefaultScriptPath, DefaultScriptContent, Utf8NoBom);
        }

        public static string GetGameScriptCandidatePath(GameRecord game)
        {
            EnsureDefaultScript();
            if (game == null || game.Id <= 0) return Path.GetFullPath(DefaultScriptPath);
            string rel = !string.IsNullOrWhiteSpace(game.ScriptFile)
                ? game.ScriptFile
                : Path.Combine("scripts", "games", $"game_{game.Id}.js");
            string full = Path.IsPathRooted(rel) ? rel : Path.Combine(AppContext.BaseDirectory, rel);
            return Path.GetFullPath(full);
        }

        public static bool HasGameCustomScript(GameRecord game) =>
            game != null && game.Id > 0 && File.Exists(GetGameScriptCandidatePath(game));

        public static string GetGameScriptPath(GameRecord game, bool createIfMissing)
        {
            EnsureDefaultScript();
            if (game == null || game.Id <= 0) return Path.GetFullPath(DefaultScriptPath);
            string rel = !string.IsNullOrWhiteSpace(game.ScriptFile)
                ? game.ScriptFile
                : Path.Combine("scripts", "games", $"game_{game.Id}.js");
            string full = GetGameScriptCandidatePath(game);
            if (createIfMissing && !File.Exists(full))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllText(full, GameScriptTemplate, Utf8NoBom);
                game.ScriptFile = rel;
                GameDb.UpsertGame(game);
            }
            return File.Exists(full) ? full : Path.GetFullPath(DefaultScriptPath);
        }

        public static string EnsureGameScript(GameRecord game) => GetGameScriptPath(game, game != null && game.Id > 0);

        public static void InvalidateCache(string scriptPath)
        {
            if (string.IsNullOrWhiteSpace(scriptPath)) return;
            string full = Path.GetFullPath(scriptPath);
            lock (_lock)
            {
                // 修改 default.js 时需清空全部游戏缓存，让串联的 DefaultEngine 同步热重载
                if (string.Equals(full, Path.GetFullPath(DefaultScriptPath), StringComparison.OrdinalIgnoreCase))
                    _cache.Clear();
                else
                    _cache.Remove(full);
            }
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
                    if (e != null && !string.IsNullOrEmpty(e.FullPath)) InvalidateCache(e.FullPath);
                    else lock (_lock) _cache.Clear();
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

        internal static Engine CreateCompiledEngine(string scriptCode)
        {
            var engine = new Engine(opts => opts.TimeoutInterval(TimeSpan.FromMilliseconds(200)).MaxStatements(10000));
            engine.Execute("var __state = {};");
            engine.Execute(scriptCode ?? "");
            return engine;
        }

        internal static bool HasFunction(Engine engine, string name) =>
            engine != null && engine.Evaluate($"typeof {name} === 'function'").AsBoolean();

        internal static TextProcessResult EvaluateProcess(Engine engine, TextScriptInput input)
        {
            engine.Constraints.Reset();
            engine.SetValue("__in", input);
            string json = engine.Evaluate(@"
(function(){
  if (typeof process !== 'function') return JSON.stringify({ drop: false, speaker: '', text: __in.raw });
  var r = process({
    raw: __in.raw, hookName: __in.hookName, hookCode: __in.hookCode, exe: __in.exe,
    gameTitle: __in.gameTitle, prevRaw: __in.prevRaw, prevText: __in.prevText,
    prevSpeaker: __in.prevSpeaker, speakerHint: __in.speakerHint,
    autoExtractSpeaker: __in.autoExtractSpeaker, state: __state
  });
  if (r == null) return JSON.stringify({ drop: true, speaker: '', text: '' });
  if (typeof r === 'string') return JSON.stringify({ drop: false, speaker: '', text: r });
  return JSON.stringify({ drop: !!r.drop, speaker: r.speaker != null ? String(r.speaker) : '', text: r.text != null ? String(r.text) : '' });
})()").AsString();
            return JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { text = input.raw ?? "" };
        }

        internal static TextProcessResult EvaluateHook(Engine engine, string fnName, TextScriptInput input, string fallbackSpeaker, string fallbackText)
        {
            engine.Constraints.Reset();
            engine.SetValue("__in", input);
            string json = engine.Evaluate($$"""
(function(){
  var fn = typeof {{fnName}} === 'function' ? {{fnName}} : null;
  if (!fn) return JSON.stringify({ drop: false, speaker: __in.speaker || '', text: __in.text || '' });
  var r = fn({
    raw: __in.raw, hookName: __in.hookName, hookCode: __in.hookCode, exe: __in.exe,
    gameTitle: __in.gameTitle, prevRaw: __in.prevRaw, prevText: __in.prevText,
    prevSpeaker: __in.prevSpeaker, speakerHint: __in.speakerHint,
    autoExtractSpeaker: __in.autoExtractSpeaker,
    speaker: __in.speaker, text: __in.text, state: __state
  });
  if (r == null) return JSON.stringify({ drop: true, speaker: '', text: '' });
  if (typeof r === 'string') return JSON.stringify({ drop: false, speaker: __in.speaker || '', text: r });
  return JSON.stringify({
    drop: !!r.drop,
    speaker: r.speaker !== undefined && r.speaker !== null ? String(r.speaker) : (__in.speaker || ''),
    text: r.text !== undefined && r.text !== null ? String(r.text) : (__in.text || '')
  });
})()
""").AsString();
            return JsonSerializer.Deserialize<TextProcessResult>(json) ?? new TextProcessResult { speaker = fallbackSpeaker, text = fallbackText };
        }

        internal static TextProcessResult ExecutePipeline(
            Engine defaultEngine,
            Engine gameEngine,
            bool hasPre,
            bool hasProcess,
            bool hasPost,
            TextScriptInput input)
        {
            string originalRaw = input.raw ?? "";
            string procRaw = originalRaw;
            string procSpeakerHint = input.speakerHint ?? "";

            if (gameEngine != null && hasPre)
            {
                input.speaker = procSpeakerHint;
                input.text = procRaw;
                var pre = EvaluateHook(gameEngine, "preProcess", input, procSpeakerHint, procRaw);
                if (pre.drop) return new TextProcessResult { drop = true };
                procRaw = pre.text ?? procRaw;
                if (!string.IsNullOrWhiteSpace(pre.speaker))
                    procSpeakerHint = pre.speaker;
            }

            Engine procEngine = (gameEngine != null && hasProcess) ? gameEngine : defaultEngine;
            TextProcessResult res;
            if (procEngine != null)
            {
                input.raw = procRaw;
                input.speakerHint = procSpeakerHint;
                res = EvaluateProcess(procEngine, input);
            }
            else
            {
                res = new TextProcessResult { drop = false, speaker = procSpeakerHint, text = procRaw.Trim() };
            }

            if (res.drop || string.IsNullOrWhiteSpace(res.text))
                return res;

            if (gameEngine != null && hasPost)
            {
                input.raw = originalRaw;
                input.speakerHint = procSpeakerHint;
                input.speaker = res.speaker ?? "";
                input.text = res.text ?? "";
                res = EvaluateHook(gameEngine, "postProcess", input, res.speaker ?? "", res.text ?? "");
            }
            return res;
        }

        internal static string ReadDefaultScriptCode()
        {
            EnsureDefaultScript();
            return File.Exists(DefaultScriptPath) ? File.ReadAllText(DefaultScriptPath, Utf8NoBom) : DefaultScriptContent;
        }

        private static ScriptRuntime BuildRuntime(string scriptPath)
        {
            var rt = new ScriptRuntime();
            bool isDefault = string.Equals(Path.GetFullPath(scriptPath), Path.GetFullPath(DefaultScriptPath), StringComparison.OrdinalIgnoreCase);
            try
            {
                var compiled = CreateCompiledEngine(File.ReadAllText(scriptPath, Utf8NoBom));
                if (isDefault)
                {
                    rt.DefaultEngine = compiled;
                }
                else
                {
                    rt.Engine = compiled;
                    rt.HasPreProcess = HasFunction(compiled, "preProcess");
                    rt.HasProcess = HasFunction(compiled, "process");
                    rt.HasPostProcess = HasFunction(compiled, "postProcess");
                    if (!rt.HasProcess)
                    {
                        try { rt.DefaultEngine = CreateCompiledEngine(ReadDefaultScriptCode()); }
                        catch (Exception dex) { AppLog.Write($"[TextScript Default Load Error] {dex.Message}"); }
                    }
                }
            }
            catch (Exception ex)
            {
                AppLog.Write($"[TextScript Load Error] {Path.GetFileName(scriptPath)}: {ex.Message}");
                if (!isDefault)
                {
                    try { rt.DefaultEngine = CreateCompiledEngine(ReadDefaultScriptCode()); }
                    catch { }
                }
            }
            return rt;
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
                if (rt.Engine == null && rt.DefaultEngine == null)
                {
                    var fb = new TextProcessResult { drop = false, speaker = speakerHint, text = (rawText ?? "").Trim() };
                    if (string.IsNullOrWhiteSpace(fb.speaker) && SharedWebViewEnv.Config.AutoExtractSpeaker &&
                        TextScriptDefaults.TryExtractSpeakerFallback(fb.text, rt, out var sp, out var ct, out var dr))
                    {
                        fb.drop = dr; fb.speaker = sp; fb.text = ct;
                    }
                    return fb;
                }

                try
                {
                    var res = ExecutePipeline(
                        rt.DefaultEngine,
                        rt.Engine,
                        rt.HasPreProcess,
                        rt.HasProcess,
                        rt.HasPostProcess,
                        new TextScriptInput
                        {
                            raw = rawText ?? "",
                            hookName = hookName ?? "",
                            hookCode = hookCode ?? "",
                            exe = exeName ?? (game?.ExeName ?? ""),
                            gameTitle = game?.Title ?? "",
                            prevRaw = rt.PrevRaw,
                            prevText = rt.PrevText,
                            prevSpeaker = rt.PrevSpeaker,
                            speakerHint = speakerHint,
                            autoExtractSpeaker = SharedWebViewEnv.Config.AutoExtractSpeaker
                        });
                    rt.PrevRaw = rawText ?? "";

                    if (!res.drop && !string.IsNullOrWhiteSpace(res.text) && string.IsNullOrWhiteSpace(res.speaker))
                    {
                        if (!string.IsNullOrEmpty(speakerHint))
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
    }
}
```

## LunaShell/TextScriptModels.cs
```csharp
using System;
using System.Linq;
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
        public bool autoExtractSpeaker { get; set; } = true;
        public string speaker { get; set; } = "";
        public string text { get; set; } = "";
    }

    public class TextProcessResult
    {
        public bool drop { get; set; }
        public string speaker { get; set; } = "";
        public string text { get; set; } = "";
    }

    internal class ScriptRuntime
    {
        public Engine Engine;
        public Engine DefaultEngine;
        public bool HasPreProcess;
        public bool HasProcess;
        public bool HasPostProcess;
        public string PrevRaw = "";
        public string PrevText = "";
        public string PrevSpeaker = "";
        public string PendingSpeaker = "";
        public DateTime LastErrorLog = DateTime.MinValue;
    }

    public static class TextScriptDefaults
    {
        public const string DefaultScriptContent = @"// LunaShell 裸文本处理默认模板 & 规则示范文档（保存即热重载，入库前执行）
// 约定：
//   - default.js 只保留通用、稳妥的默认逻辑与示范注释，不混入特定游戏规则；
//   - 每个游戏的特殊处理（如 BGI 历史窗口回文、引擎控制符、线程噪声），
//     请在「游戏管理 -> 属性/配置 -> 专属脚本 -> 编辑」中单独创建 scripts/games/game_<id>.js！
//
// 输入 ctx 字段：
//   ctx.raw                本次 Hook 到的原始裸文本 (string)
//   ctx.hookName           Hook 函数名 (string)
//   ctx.hookCode           Hook 代码 (string)
//   ctx.exe                游戏进程文件名 (string)
//   ctx.gameTitle          游戏库标题 (string)
//   ctx.prevRaw            上一条原始裸文本 (string)
//   ctx.prevText           上一条入库最终台词 (string)
//   ctx.prevSpeaker        上一条入库说话人 (string)
//   ctx.speakerHint        来自「人名线程」的说话人提示 (string)
//   ctx.autoExtractSpeaker 是否开启智能提取说话人 (bool)
//   ctx.state              当前游戏会话持久对象 (object，可跨句缓存状态)
//
// 返回值：
//   { drop: true }                          丢弃本条（不入库、不上屏）
//   { speaker: '角色名', text: '最终台词' } 正常入库并上屏
function process(ctx) {
  if (!ctx || typeof ctx.raw !== 'string') return { drop: true };
  let s = ctx.raw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
  if (!s) return { drop: true };

  // =========================================================================
  // 通用安全默认逻辑
  // =========================================================================

  // 通用 1：若 Hook 在上一句完整引号后直接追加下一句，剥离已显示过的上一句前缀
  if (ctx.prevRaw) {
    let prev = ctx.prevRaw.replace(/\r\n/g, '\n').replace(/\r/g, '\n').trim();
    if (prev.length >= 2 && /[」』]$/.test(prev) && s.startsWith(prev) && s.length > prev.length) {
      let rest = s.slice(prev.length).trim();
      if (rest) s = rest;
    }
  }

  const fmt = t => t.replace(/([」』])\s*([「『])/g, '$1\n$2');

  // =========================================================================
  // 示范规则文档（默认全部注释掉，按需复制到单个游戏的专属脚本中启用）
  // =========================================================================

  // --- 示范 1：拦截历史窗口 (Backlog) 重绘爆发/回文串（如 BGI 引擎） ---
  // const segs = s.match(/(?:[^\s「『」』]{1,18})?[「『][^「『」』]+[」』]/g) || [];
  // if (segs.length >= 3) {
  //   const recent = Array.isArray(ctx.state.recent) ? ctx.state.recent : [];
  //   const seen = new Set();
  //   let dupCount = 0, recentHits = 0;
  //   for (const seg of segs) {
  //     const key = seg.trim();
  //     if (key.length < 8) continue;
  //     if (seen.has(key)) dupCount++;
  //     seen.add(key);
  //     if (recent.includes(key)) recentHits++;
  //   }
  //   if (dupCount >= 1 || recentHits >= 2) return { drop: true };
  // }
  //
  // // 配合示范 1 在 return 前记录已读台词：
  // const recordRecent = (sp, tx) => {
  //   const list = Array.isArray(ctx.state.recent) ? ctx.state.recent : [];
  //   if (tx && tx.length >= 8) list.push(tx.trim());
  //   if (sp && tx && (sp + tx).length >= 8) list.push((sp + tx).trim());
  //   if (list.length > 80) list.splice(0, list.length - 80);
  //   ctx.state.recent = list;
  // };

  // --- 示范 2：清洗特定引擎的控制符 / 注音标记 ---
  // s = s.replace(/<ruby=[^>]*>([^<]+)<\/ruby>/g, '$1');
  // s = s.replace(/\[r\]|%n|\\n/g, '\n');

  // --- 示范 3：按 HookCode 或正则过滤菜单 / UI 噪声 ---
  // if (ctx.hookCode === 'HS-4@123456') return { drop: true };
  // if (/^(セーブ|ロード|コンフィグ|バックログ)$/.test(s)) return { drop: true };

  // --- 示范 4：强制丢弃异常长说话人 / 修正错别字人名映射 ---
  // const nameMap = { '悠月？': '悠月' };
  // if (ctx.speakerHint && nameMap[ctx.speakerHint]) ctx.speakerHint = nameMap[ctx.speakerHint];

  if (ctx.autoExtractSpeaker !== false) {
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
      return { speaker: m[1].trim(), text: fmt(m[2].trim()) };
    }

    // 2. 拆分 '说话人「台词」' / '说话人\n「台词」' / '说话人：「台词」'
    m = s.match(/^([^\n「『【\[〔＜<（(。！？…、,.!?]{1,22}?)[：:\s\u3000]*([「『][\s\S]+)$/);
    if (m) {
      ctx.state.pendingSpeaker = '';
      return { speaker: m[1].trim(), text: fmt(m[2].trim()) };
    }

    // 3. 拆分 '说话人：台词'
    m = s.match(/^([^\s\n「『【\[〔＜<：:。！？…、,.!?]{1,18})[：:]\s*([^\n][\s\S]*)$/);
    if (m && !/^https?$/i.test(m[1]) && !/^\d+$/.test(m[1])) {
      ctx.state.pendingSpeaker = '';
      return { speaker: m[1].trim(), text: fmt(m[2].trim()) };
    }
  }

  // 4. 若来自专用人名线程或上一条独立人名行，自动附着说话人
  let sp = (ctx.speakerHint || ctx.state.pendingSpeaker || '').trim();
  ctx.state.pendingSpeaker = '';
  return { speaker: sp, text: fmt(s) };
}
";

        public const string GameScriptTemplate = @"// 游戏专属脚本（自动与 scripts/default.js 串联执行，保存即热重载）
// 执行管线：
//   1. preProcess(ctx)            -> 预处理裸文本（清洗控制符/注音/多轮回文），返回 { text } 或 { drop: true }
//   2. default.js 的 process(ctx) -> 自动复用通用去重、滚动重叠剥离、说话人提取
//   3. postProcess(ctx)           -> 后处理最终结果（改人名映射、格式化、过滤），返回 { speaker, text } 或 { drop: true }
//
// 如需完全绕过 default.js 自行接管，直接定义 function process(ctx) { ... } 即可。

function preProcess(ctx) {
  return { text: ctx.raw };
}

// function postProcess(ctx) {
//   return { speaker: ctx.speaker, text: ctx.text };
// }
";

        public static string CleanSpeakerName(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            var lines = raw.Replace("\r\n", "\n").Replace("\r", "\n")
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => l.Trim())
                .Where(l => l.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .ToArray();
            if (lines.Length == 0) return "";
            string s = lines.Length == 1 ? lines[0] : lines[^1];
            var m = Regex.Match(s, @"^[【\[〔＜<]\s*(.+?)\s*[】\]〕＞>]$");
            if (m.Success) s = m.Groups[1].Value.Trim();
            return s.Trim('：', ':', '　', ' ');
        }

        internal static bool TryExtractSpeakerFallback(string text, ScriptRuntime rt, out string speaker, out string cleanText, out bool drop)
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
    }
}
```

## LunaShell/TextScriptSandbox.cs
```csharp
using System;
using System.Collections.Generic;

namespace LunaShell
{
    public static class TextScriptSandbox
    {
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
                bool isGameScript = game != null && game.Id > 0;
                var compiled = TextScriptEngine.CreateCompiledEngine(scriptCode);
                var input = new TextScriptInput
                {
                    raw = rawText ?? "",
                    hookName = hookName ?? "",
                    hookCode = hookCode ?? "",
                    exe = game?.ExeName ?? "",
                    gameTitle = game?.Title ?? "",
                    autoExtractSpeaker = SharedWebViewEnv.Config.AutoExtractSpeaker
                };

                if (!isGameScript)
                    return TextScriptEngine.EvaluateProcess(compiled, input);

                bool hasPre = TextScriptEngine.HasFunction(compiled, "preProcess");
                bool hasProcess = TextScriptEngine.HasFunction(compiled, "process");
                bool hasPost = TextScriptEngine.HasFunction(compiled, "postProcess");
                var defaultEngine = hasProcess ? null : TextScriptEngine.CreateCompiledEngine(TextScriptEngine.ReadDefaultScriptCode());
                return TextScriptEngine.ExecutePipeline(defaultEngine, compiled, hasPre, hasProcess, hasPost, input);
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
                var compiled = TextScriptEngine.CreateCompiledEngine(scriptCode);
                bool hasPre = TextScriptEngine.HasFunction(compiled, "preProcess");
                bool hasProcess = TextScriptEngine.HasFunction(compiled, "process");
                bool hasPost = TextScriptEngine.HasFunction(compiled, "postProcess");
                var defaultEngine = hasProcess ? null : TextScriptEngine.CreateCompiledEngine(TextScriptEngine.ReadDefaultScriptCode());

                var rows = LineDb.QueryLinesForGameAsc(game.Id);
                var deduper = SharedWebViewEnv.Config.EnableDbDedup
                    ? new LineDeduper(SharedWebViewEnv.Config.DbDedupWindow)
                    : null;
                string prevRaw = "", prevText = "", prevSpeaker = "";
                var updates = new List<(long id, string speaker, string text)>(rows.Count);
                var deletes = new List<long>();

                foreach (var row in rows)
                {
                    string rawInput = !string.IsNullOrEmpty(row.RawText) ? row.RawText : row.Text;
                    var res = TextScriptEngine.ExecutePipeline(
                        defaultEngine,
                        compiled,
                        hasPre,
                        hasProcess,
                        hasPost,
                        new TextScriptInput
                        {
                            raw = rawInput ?? "",
                            hookName = row.HookName ?? "",
                            hookCode = row.HookCode ?? "",
                            exe = game.ExeName ?? "",
                            gameTitle = game.Title ?? "",
                            prevRaw = prevRaw,
                            prevText = prevText,
                            prevSpeaker = prevSpeaker,
                            speakerHint = row.SpeakerHint ?? "",
                            autoExtractSpeaker = SharedWebViewEnv.Config.AutoExtractSpeaker
                        });
                    prevRaw = rawInput ?? "";
                    string sp = (res.speaker ?? "").Trim();
                    if (string.IsNullOrEmpty(sp) && !string.IsNullOrWhiteSpace(row.SpeakerHint))
                        sp = TextScriptEngine.CleanSpeakerName(row.SpeakerHint);
                    string tx = (res.text ?? "").Trim();
                    if (res.drop || string.IsNullOrWhiteSpace(tx) || (deduper != null && deduper.IsDuplicate(sp, tx, out _)))
                    {
                        deletes.Add(row.Id);
                    }
                    else
                    {
                        updates.Add((row.Id, sp, tx));
                        deduper?.Remember(sp, tx);
                        prevText = tx;
                        prevSpeaker = sp;
                    }
                }

                LineDb.ApplyBatchChanges(updates, deletes);
                return (updates.Count, deletes.Count, "");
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
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using H.NotifyIcon;

namespace LunaShell
{
    public class TrayIconHelper : IDisposable
    {
        private readonly TaskbarIcon _tray;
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
            var menu = new ContextMenu
            {
                Background = new SolidColorBrush(Color.FromRgb(43, 45, 48)),
                Foreground = new SolidColorBrush(Color.FromRgb(223, 225, 229)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(57, 59, 64)),
                BorderThickness = new Thickness(1)
            };

            static MenuItem Item(string title, Action cb)
            {
                var mi = new MenuItem
                {
                    Header = title,
                    Foreground = new SolidColorBrush(Color.FromRgb(223, 225, 229))
                };
                mi.Click += (_, __) => cb?.Invoke();
                return mi;
            }

            menu.Items.Add(Item("打开 LunaShell 工作台", onOpenWorkbench));
            var itemToggleOverlay = Item("显示 / 隐藏悬浮窗", onToggleOverlay);
            var itemPalette = Item("Search Everywhere", onOpenPalette);
            var itemDict = Item("打开查词浏览器", onOpenDict);
            var itemShot = Item("截图", onScreenshot);
            menu.Items.Add(itemToggleOverlay);
            menu.Items.Add(itemPalette);
            menu.Items.Add(itemDict);
            menu.Items.Add(itemShot);
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("设置...", onOpenSettings));
            menu.Items.Add(Item("重置悬浮窗位置", onResetPos));
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("退出 LunaShell", onExit));

            menu.Opened += (_, __) =>
            {
                static string Fmt(string title, string action)
                {
                    string hk = SharedWebViewEnv.GetHotkey(action);
                    return string.IsNullOrWhiteSpace(hk) ? title : $"{title} ({hk})";
                }
                itemToggleOverlay.Header = Fmt("显示 / 隐藏悬浮窗", "toggle_overlay");
                itemPalette.Header = Fmt("Search Everywhere", "open_palette");
                itemDict.Header = Fmt("打开查词浏览器", "toggle_dict");
                itemShot.Header = Fmt("截图", "screenshot");
            };

            _tray = new TaskbarIcon
            {
                ToolTipText = "LunaShell Workbench",
                ContextMenu = menu,
                IconSource = new GeneratedIconSource
                {
                    Text = "L",
                    Foreground = Brushes.White,
                    FontSize = 20,
                    FontWeight = FontWeights.Bold,
                    Background = new LinearGradientBrush(Color.FromRgb(53, 116, 240), Color.FromRgb(122, 86, 245), 45)
                }
            };
            _tray.TrayLeftMouseDown += (_, __) => onOpenWorkbench?.Invoke();
            _tray.ForceCreate(enablesEfficiencyMode: false);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _tray.Dispose(); } catch { }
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
using System.Net.Http.Json;
using System.Text.Json.Serialization;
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
        private sealed record VndbResponse([property: JsonPropertyName("results")] List<VndbItem> Results);
        private sealed record VndbItem(
            [property: JsonPropertyName("id")] string Id,
            [property: JsonPropertyName("title")] string Title,
            [property: JsonPropertyName("alttitle")] string AltTitle,
            [property: JsonPropertyName("released")] string Released,
            [property: JsonPropertyName("description")] string Description,
            [property: JsonPropertyName("image")] VndbImage Image,
            [property: JsonPropertyName("developers")] List<VndbDev> Developers);
        private sealed record VndbImage([property: JsonPropertyName("url")] string Url);
        private sealed record VndbDev([property: JsonPropertyName("name")] string Name);

        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        static VndbClient() => _http.DefaultRequestHeaders.UserAgent.ParseAdd("LunaShell/2.0");

        public static string NormalizeVndbId(string input)
        {
            input = (input ?? "").Trim();
            if (string.IsNullOrEmpty(input)) return "";
            var m = Regex.Match(input, @"(?:https?://)?(?:www\.)?vndb\.org/(v\d+)", RegexOptions.IgnoreCase);
            if (m.Success) return m.Groups[1].Value.ToLowerInvariant();
            return Regex.IsMatch(input, @"^v\d+$", RegexOptions.IgnoreCase) ? input.ToLowerInvariant() : "";
        }

        public static string BuildVndbUrl(string inputOrId, string fallbackTitle = "")
        {
            string id = NormalizeVndbId(inputOrId);
            if (!string.IsNullOrEmpty(id)) return $"https://vndb.org/{id}";
            string raw = (inputOrId ?? "").Trim();
            if (raw.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                raw.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                return raw;
            return !string.IsNullOrWhiteSpace(fallbackTitle)
                ? $"https://vndb.org/v?sq={Uri.EscapeDataString(fallbackTitle.Trim())}"
                : "https://vndb.org/";
        }

        public static async Task<VndbEntry> FetchDirectAsync(string inputOrUrl)
        {
            string id = NormalizeVndbId(inputOrUrl);
            return string.IsNullOrEmpty(id) ? null : (await SearchAsync(id)).FirstOrDefault();
        }

        public static async Task<List<VndbEntry>> SearchAsync(string query)
        {
            query = (query ?? "").Trim();
            if (string.IsNullOrEmpty(query)) return new List<VndbEntry>();

            string vndbId = NormalizeVndbId(query);
            var payload = new
            {
                filters = !string.IsNullOrEmpty(vndbId) ? new object[] { "id", "=", vndbId } : new object[] { "search", "=", query },
                fields = "id, title, alttitle, released, image.url, developers{id, name}, description",
                results = 12
            };

            using var resp = await _http.PostAsJsonAsync("https://api.vndb.org/kana/vn", payload);
            resp.EnsureSuccessStatusCode();
            var data = await resp.Content.ReadFromJsonAsync<VndbResponse>();
            if (data?.Results == null) return new List<VndbEntry>();

            return data.Results.Select(x => new VndbEntry
            {
                Id = x.Id ?? "",
                Title = x.Title ?? "",
                AltTitle = x.AltTitle ?? "",
                Released = x.Released ?? "",
                Developer = x.Developers != null ? string.Join(", ", x.Developers.Select(d => d.Name).Where(n => !string.IsNullOrEmpty(n))) : "",
                ImageUrl = UpgradeCoverUrl(x.Image?.Url),
                Description = Regex.Replace(x.Description ?? "", @"\[/?[a-z]+(=[^\]]+)?\]", "", RegexOptions.IgnoreCase)
            }).ToList();
        }

        public static string UpgradeCoverUrl(string url)
        {
            url = (url ?? "").Trim();
            if (string.IsNullOrEmpty(url)) return "";
            if (url.StartsWith("//")) url = "https:" + url;
            return Regex.Replace(url, @"(https?://t\.vndb\.org/)(cv)\.t(/)", "$1$2$3", RegexOptions.IgnoreCase);
        }

        public static async Task<string> DownloadCoverAsync(string imageUrl, string vndbId)
        {
            if (string.IsNullOrWhiteSpace(imageUrl) || string.IsNullOrWhiteSpace(vndbId)) return "";
            GameDb.Init();
            string upgraded = UpgradeCoverUrl(imageUrl);
            string ext = Path.GetExtension(new Uri(upgraded).AbsolutePath);
            if (string.IsNullOrWhiteSpace(ext) || ext.Length > 5) ext = ".jpg";
            string relPath = Path.Combine("data", "covers", $"{vndbId}{ext}");
            string fullPath = Path.Combine(AppContext.BaseDirectory, relPath);
            byte[] bytes;
            try { bytes = await _http.GetByteArrayAsync(upgraded); }
            catch when (upgraded != imageUrl) { bytes = await _http.GetByteArrayAsync(imageUrl); }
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
                        bmp.DecodePixelWidth = 800;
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

## LunaShell/VoiceModels.cs
```csharp
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace LunaShell
{
    public record CensoredSpan(double StartMs, double EndMs, float DominantFreqHz, bool IsPureMute);

    public class VoiceRepairResult
    {
        public bool Success { get; set; }
        public string Method { get; set; } = "";
        public string RestoredText { get; set; } = "";
        public string OriginalWavPath { get; set; } = "";
        public string OutputWavPath { get; set; } = "";
        public string Diagnostics { get; set; } = "";
        public List<CensoredSpan> Spans { get; set; } = new List<CensoredSpan>();
        public string Message { get; set; } = "";
    }

    public static class VoiceTriggerMatcher
    {
        public const string DefaultPatterns = "お?ち[ん〇○◯×x\\*＊■●]ちん\nお[〇○◯×x\\*＊■●]{1,3}ち?ん\nおち[〇○◯×x\\*＊■●]{1,2}ん\nお?ま[ん〇○◯×x\\*＊■●]こ\nお[〇○◯×x\\*＊■●]{1,2}こ\nochinchin\nomanko";
        public const string DefaultRestoreMap = "おち[ん〇○◯×x\\*＊■●]ちん => おちんちん\nち[ん〇○◯×x\\*＊■●]ちん => ちんちん\nお[〇○◯×x\\*＊■●]{1,3}ち?ん => おちんちん\nおち[〇○◯×x\\*＊■●]{1,2}ん => おちんちん\nおま[ん〇○◯×x\\*＊■●]こ => おまんこ\nま[ん〇○◯×x\\*＊■●]こ => まんこ\nお[〇○◯×x\\*＊■●]{1,2}こ => おまんこ\nochinchin => おちんちん\nomanko => おまんこ";

        public static bool TryMatchAndRestore(string rawText, string finalText, out string restoredText)
        {
            restoredText = string.IsNullOrWhiteSpace(finalText) ? (rawText ?? "") : finalText;
            string patCfg = SharedWebViewEnv.Config.VoiceTriggerPatterns ?? "";
            string[] lines = patCfg.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);

            bool matched = false;
            foreach (string rawPat in lines)
            {
                string pat = rawPat.Trim();
                if (string.IsNullOrEmpty(pat) || pat.StartsWith("#")) continue;
                try
                {
                    if (Regex.IsMatch(rawText ?? "", pat, RegexOptions.IgnoreCase) ||
                        Regex.IsMatch(finalText ?? "", pat, RegexOptions.IgnoreCase))
                    {
                        matched = true;
                        break;
                    }
                }
                catch
                {
                    if ((rawText ?? "").IndexOf(pat, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        (finalText ?? "").IndexOf(pat, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matched = true;
                        break;
                    }
                }
            }
            if (!matched) return false;

            string mapCfg = SharedWebViewEnv.Config.VoiceRestoreMap ?? "";
            foreach (string line in mapCfg.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                int sep = line.IndexOf("=>", StringComparison.Ordinal);
                if (sep <= 0) continue;
                string from = line.Substring(0, sep).Trim();
                string to = line.Substring(sep + 2).Trim();
                if (string.IsNullOrEmpty(from)) continue;
                try { restoredText = Regex.Replace(restoredText, from, to, RegexOptions.IgnoreCase); }
                catch { restoredText = restoredText.Replace(from, to, StringComparison.OrdinalIgnoreCase); }
            }
            return true;
        }
    }
}
```

## LunaShell/VoiceUnbleepPipeline.cs
```csharp
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace LunaShell
{
    public static class VoiceUnbleepPipeline
    {
        public static string OutputDir => Path.Combine(AppContext.BaseDirectory, "data", "repaired_voice");

        public static Task<VoiceRepairResult> ProcessAsync(float[] mono, int sampleRate, string restoredText, string gameTitle)
            => Task.Run(() => ProcessCore(mono, sampleRate, restoredText, gameTitle));

        private static VoiceRepairResult ProcessCore(float[] mono, int sampleRate, string restoredText, string gameTitle)
        {
            var res = new VoiceRepairResult { RestoredText = restoredText };
            if (mono == null || mono.Length < sampleRate / 10)
            {
                res.Message = "未检测到有效语音采样";
                return res;
            }

            Directory.CreateDirectory(OutputDir);
            string safeName = string.Concat((gameTitle ?? "voice").Where(c => !Path.GetInvalidFileNameChars().Contains(c)));
            if (string.IsNullOrWhiteSpace(safeName)) safeName = "voice";
            string stamp = DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            string origPath = Path.Combine(OutputDir, $"{safeName}_{stamp}_orig.wav");
            string outPath = Path.Combine(OutputDir, $"{safeName}_{stamp}_fixed.wav");
            AudioSplicer.WriteWav16(origPath, mono, sampleRate);
            res.OriginalWavPath = origPath;

            var spans = BleepDetector.Detect(mono, sampleRate, out string diag);
            res.Spans = spans;
            res.Diagnostics = diag;
            if (spans.Count == 0)
            {
                res.Method = "NoBleepDetected";
                res.Message = "未检测到恒频哔声或硬切断消音（已保存原声供试听）";
                return res;
            }
            if (spans.Count > 4)
            {
                res.Method = "SkippedSafety";
                res.Message = $"疑似误检过多 ({spans.Count} 处)，已跳过以保护原声";
                return res;
            }

            bool anyNotchRecovered = AudioSplicer.TryNotchFilter(mono, sampleRate, spans, out var notched, out var remainingSpans);
            if (remainingSpans.Count == 0)
            {
                AudioSplicer.WriteWav16(outPath, notched, sampleRate);
                res.Success = true;
                res.Method = "DSP-Notch";
                res.OutputWavPath = outPath;
                res.Message = $"叠加型哔声已用陷波滤除 ({spans.Count} 处)";
                return res;
            }

            int pad = Math.Clamp(SharedWebViewEnv.Config.VoiceMaskPaddingMs, 0, 60);
            double totalMs = mono.Length * 1000.0 / sampleRate;
            float[] finalOut = (float[])notched.Clone();
            bool usedBank = false;
            string bankWord = "";

            foreach (var sp in remainingSpans)
            {
                // 纯振荡器哔声起止边界利落，少外扩以保留完整「ま」尾音与「こ」起音
                double spanPad = sp.IsPureMute ? pad : Math.Min(pad, 6);
                int fadeMs = sp.IsPureMute ? 16 : 10;
                double ps = Math.Max(0, sp.StartMs - spanPad);
                double pe = Math.Min(totalMs, sp.EndMs + spanPad);
                double durMs = pe - ps;

                if (durMs >= 220 && NasalInpainter.TryLoadWordBankSample(restoredText, out var bankMono, out int bankSr, out bankWord))
                {
                    float[] resampled = AudioSplicer.ResampleMono(bankMono, bankSr, sampleRate);
                    AudioSplicer.SpliceSegmentWithCrossfade(finalOut, resampled, sampleRate, ps, pe, fadeMs);
                    usedBank = true;
                }
                else
                {
                    float[] nasal = NasalInpainter.SynthesizeNasalFill(notched, sampleRate, ps, pe);
                    AudioSplicer.SpliceSegmentWithCrossfade(finalOut, nasal, sampleRate, ps, pe, fadeMs);
                }
            }

            AudioSplicer.WriteWav16(outPath, finalOut, sampleRate);
            res.Success = true;
            res.Method = anyNotchRecovered ? "Hybrid-DSP" : (usedBank ? "VoiceBank" : "Nasal-DSP");
            res.OutputWavPath = outPath;
            res.Message = usedBank
                ? $"已用样本库「{bankWord}」替换整词 ({remainingSpans.Count}/{spans.Count} 处)"
                : $"已用纯 C# 鼻音基频延拓补全「ん」({remainingSpans.Count}/{spans.Count} 处)";
            return res;
        }
    }
}
```

## LunaShell/WebBrowserWindow.xaml
```xml
<Window x:Class="LunaShell.WebBrowserWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="LunaShell 内置浏览器"
        WindowStyle="None" ResizeMode="CanResize"
        Width="1040" Height="640" MinWidth="680" MinHeight="420"
        Background="{StaticResource JbBgBase}"
        WindowStartupLocation="Manual">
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

            <!-- 标题栏 + 多标签页栏 -->
            <DockPanel Grid.Row="0" Background="{StaticResource JbBgHeader}">
                <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" WindowChrome.IsHitTestVisibleInChrome="True">
                    <Button Content="新窗口" Style="{StaticResource JbBtn}" Padding="8,3" Margin="4,5,6,5" FontSize="11.5" Click="NewWindowBtn_Click" ToolTip="打开新浏览器窗口 (Ctrl+N)" />
                    <Button Content="—" Style="{StaticResource JbWinCtrlBtn}" Click="Min_Click" />
                    <Button Content="□" Style="{StaticResource JbWinCtrlBtn}" Click="Max_Click" />
                    <Button Content="✕" Style="{StaticResource JbWinCloseBtn}" Click="CloseWin_Click" />
                </StackPanel>
                <StackPanel DockPanel.Dock="Left" Orientation="Horizontal" VerticalAlignment="Center" Margin="10,0,6,0" WindowChrome.IsHitTestVisibleInChrome="True">
                    <Border Background="{StaticResource JbAccent}" CornerRadius="5" Width="20" Height="20" Margin="0,0,8,0">
                        <TextBlock Text="W" Foreground="#FFF" FontWeight="Bold" FontSize="11.5" HorizontalAlignment="Center" VerticalAlignment="Center" />
                    </Border>
                </StackPanel>
                <DockPanel WindowChrome.IsHitTestVisibleInChrome="True">
                    <Button DockPanel.Dock="Right" Content="+" Style="{StaticResource JbIconBtn}" Margin="2,5,6,5" Click="NewTabBtn_Click" ToolTip="新建标签页 (Ctrl+T)" />
                    <ScrollViewer HorizontalScrollBarVisibility="Hidden" VerticalScrollBarVisibility="Disabled">
                        <ItemsControl x:Name="TabsStrip">
                            <ItemsControl.ItemsPanel>
                                <ItemsPanelTemplate>
                                    <StackPanel Orientation="Horizontal" />
                                </ItemsPanelTemplate>
                            </ItemsControl.ItemsPanel>
                            <ItemsControl.ItemTemplate>
                                <DataTemplate>
                                    <Border x:Name="TabBd" CornerRadius="6,6,0,0" Padding="10,4,6,4" Margin="2,4,2,0"
                                            Background="#232529" BorderBrush="{StaticResource JbBorder}" BorderThickness="1,1,1,0"
                                            MaxWidth="210" MinWidth="95" Cursor="Hand"
                                            MouseLeftButtonUp="TabItem_MouseLeftButtonUp"
                                            MouseDown="TabItem_MouseDown">
                                        <DockPanel>
                                            <Button DockPanel.Dock="Right" Content="✕" Width="18" Height="18" FontSize="10"
                                                    Margin="6,0,0,0" Padding="0" Style="{StaticResource JbIconBtn}"
                                                    Tag="{Binding}" Click="CloseTabBtn_Click" ToolTip="关闭标签页 (Ctrl+W)" />
                                            <TextBlock Text="{Binding Title}" Foreground="{StaticResource JbText}" FontSize="11.5"
                                                       VerticalAlignment="Center" TextTrimming="CharacterEllipsis" ToolTip="{Binding Title}" />
                                        </DockPanel>
                                    </Border>
                                    <DataTemplate.Triggers>
                                        <DataTrigger Binding="{Binding IsActive}" Value="True">
                                            <Setter TargetName="TabBd" Property="Background" Value="{StaticResource JbBgBase}" />
                                            <Setter TargetName="TabBd" Property="BorderBrush" Value="{StaticResource JbAccent}" />
                                        </DataTrigger>
                                    </DataTemplate.Triggers>
                                </DataTemplate>
                            </ItemsControl.ItemTemplate>
                        </ItemsControl>
                    </ScrollViewer>
                </DockPanel>
            </DockPanel>

            <!-- 地址栏、引擎切换、去广告/AI 开关与快捷站点 -->
            <DockPanel Grid.Row="1" Background="#232529" LastChildFill="True">
                <Border DockPanel.Dock="Bottom" Height="1" Background="{StaticResource JbBorder}" />
                <StackPanel DockPanel.Dock="Left" Orientation="Horizontal" Margin="8,4,6,4" VerticalAlignment="Center">
                    <Button Content="←" Style="{StaticResource JbIconBtn}" Click="NavBack_Click" ToolTip="后退 (Alt+Left)" />
                    <Button Content="→" Style="{StaticResource JbIconBtn}" Click="NavFwd_Click" ToolTip="前进 (Alt+Right)" />
                    <Button Content="↻" Style="{StaticResource JbIconBtn}" Click="NavReload_Click" ToolTip="刷新 (F5)" />
                </StackPanel>
                <StackPanel DockPanel.Dock="Right" Orientation="Horizontal" Margin="6,4,8,4" VerticalAlignment="Center">
                    <ComboBox x:Name="EngineBox" Style="{StaticResource JbComboBox}" Width="128" Margin="0,0,6,0" SelectionChanged="EngineBox_SelectionChanged" ToolTip="地址栏搜词使用的搜索引擎">
                        <ComboBoxItem Content="Google 无AI" Tag="google" />
                        <ComboBoxItem Content="Google 纯词典" Tag="google_clean" />
                        <ComboBoxItem Content="DuckDuckGo" Tag="ddg" />
                        <ComboBoxItem Content="Startpage" Tag="startpage" />
                        <ComboBoxItem Content="SearXNG" Tag="searx" />
                        <ComboBoxItem Content="自定义引擎" Tag="custom" />
                    </ComboBox>
                    <Button x:Name="PurifyToggleBtn" Content="🛡 净化:开" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,6,0" Click="PurifyToggleBtn_Click" ToolTip="开关广告拦截、AI摘要隐藏与垃圾站过滤" />
                    <Button x:Name="ExtensionsBtn" Content="🧩 拓展" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,6,0" Click="ExtensionsBtn_Click" ToolTip="安装或管理浏览器拓展（支持油猴 Tampermonkey 的 .crx / .zip / 解压目录）" />
                    <Button Content="VNDB" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,4,0" Click="OpenVndbTab_Click" ToolTip="新标签页打开 VNDB" />
                    <Button Content="Bangumi" Style="{StaticResource JbBtn}" Padding="8,3" Click="OpenBangumiTab_Click" ToolTip="新标签页打开 Bangumi" />
                </StackPanel>
                <TextBox x:Name="AddressBox" Style="{StaticResource JbTextBox}" Margin="0,4"
                         KeyDown="AddressBox_KeyDown" ToolTip="输入网址或搜索词 (Ctrl+L)" />
            </DockPanel>

            <!-- 标签页 WebView2 容器 -->
            <Grid x:Name="BrowserHost" Grid.Row="2" Background="{StaticResource JbBgBase}" />
        </Grid>
    </Border>
</Window>
```

## LunaShell/WebBrowserWindow.xaml.cs
```csharp
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Win32;

namespace LunaShell
{
    public sealed partial class BrowserTab : ObservableObject
    {
        [ObservableProperty]
        private string _title = "加载中...";

        [ObservableProperty]
        private bool _isActive;

        public WebView2 WebView { get; }
        public Task InitTask { get; set; }
        public bool IsReady { get; set; }

        public BrowserTab(WebView2 webView) => WebView = webView;

        partial void OnTitleChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                _title = "新标签页";
                OnPropertyChanged(nameof(Title));
            }
        }
    }

    public partial class WebBrowserWindow : Window
    {
        private const string VndbFullSizeCoversScript = """
            (function () {
                'use strict';
                if (location.hostname !== 'vndb.org' && !location.hostname.endsWith('.vndb.org')) return;

                const THUMB_RE = /((?:https?:)?\/\/t\.vndb\.org\/)(cv)\.t(\/)/g;
                const SELECTOR = 'img[src*="cv.t/"], img[srcset*="cv.t/"], [style*="cv.t/"]';

                function upgradeUrl(str) {
                    return str.replace(THUMB_RE, '$1$2$3');
                }

                function upgradeImg(img) {
                    const attrSrc = img.getAttribute('src');
                    if (attrSrc) {
                        if (!(img.dataset.vndbFallback && attrSrc === img.dataset.vndbOrigSrc)) {
                            const nextSrc = upgradeUrl(attrSrc);
                            if (nextSrc !== attrSrc) {
                                delete img.dataset.vndbFallback;
                                img.dataset.vndbOrigSrc = attrSrc;
                                if (!img.dataset.vndbErrBound) {
                                    img.dataset.vndbErrBound = '1';
                                    img.addEventListener('error', () => {
                                        if (img.dataset.vndbOrigSrc && img.getAttribute('src') !== img.dataset.vndbOrigSrc) {
                                            img.dataset.vndbFallback = '1';
                                            img.setAttribute('src', img.dataset.vndbOrigSrc);
                                        }
                                    });
                                }
                                img.setAttribute('src', nextSrc);
                            }
                        }
                    }

                    const attrSrcset = img.getAttribute('srcset');
                    if (attrSrcset) {
                        const nextSrcset = upgradeUrl(attrSrcset);
                        if (nextSrcset !== attrSrcset) {
                            img.setAttribute('srcset', nextSrcset);
                        }
                    }
                }

                function upgradeStyleBg(el) {
                    const bg = el.style && el.style.backgroundImage;
                    if (!bg) return;
                    const nextBg = upgradeUrl(bg);
                    if (nextBg !== bg) {
                        el.style.backgroundImage = nextBg;
                    }
                }

                function processElement(el) {
                    if (!(el instanceof Element)) return;
                    if (el.tagName === 'IMG') {
                        upgradeImg(el);
                    }
                    upgradeStyleBg(el);
                }

                function processTree(root) {
                    if (!(root instanceof Element)) return;
                    processElement(root);
                    const targets = root.querySelectorAll(SELECTOR);
                    for (const el of targets) {
                        processElement(el);
                    }
                }

                const observer = new MutationObserver((mutations) => {
                    for (const m of mutations) {
                        if (m.type === 'attributes') {
                            processElement(m.target);
                        } else if (m.type === 'childList') {
                            for (const node of m.addedNodes) {
                                if (node.nodeType === Node.ELEMENT_NODE) {
                                    processTree(node);
                                }
                            }
                        }
                    }
                });

                observer.observe(document, {
                    childList: true,
                    subtree: true,
                    attributes: true,
                    attributeFilter: ['src', 'srcset', 'style']
                });

                if (document.documentElement) {
                    processTree(document.documentElement);
                }

                document.addEventListener('DOMContentLoaded', () => {
                    processTree(document.documentElement);
                }, { once: true });
            })();
            """;

        private static WebBrowserWindow _shared;
        private static readonly List<WebBrowserWindow> _openWindows = new List<WebBrowserWindow>();

        private readonly ObservableCollection<BrowserTab> _tabs = new ObservableCollection<BrowserTab>();
        private BrowserTab _activeTab;
        private bool _isClosed;
        private bool _tempTopmostForMagpie;
        private bool _uiReady;

        public WebBrowserWindow()
        {
            InitializeComponent();
            TabsStrip.ItemsSource = _tabs;
            ApplyAdaptiveWindowSize();
            LoadToolbarState();
            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            PreviewKeyDown += Browser_PreviewKeyDown;
            KeyDown += Browser_PreviewKeyDown;
            _openWindows.Add(this);
            _uiReady = true;
        }

        public static void SyncPurifyAll()
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(async () =>
            {
                foreach (var w in _openWindows.ToArray())
                {
                    w.UpdatePurifyButtonVisual();
                    foreach (var t in w._tabs.ToArray())
                    {
                        if (t.WebView.CoreWebView2 != null)
                            await WebContentFilter.PushSettingsToPageAsync(t.WebView.CoreWebView2);
                    }
                }
            });
        }

        private void ApplyAdaptiveWindowSize()
        {
            var wa = SystemParameters.WorkArea;
            var cfg = SharedWebViewEnv.Config;
            double targetW = cfg.BrowserWidth >= 680 ? cfg.BrowserWidth : Math.Round(Math.Clamp(wa.Width * 0.80, 680, 1260));
            double targetH = cfg.BrowserHeight >= 420 ? cfg.BrowserHeight : Math.Round(Math.Clamp(wa.Height * 0.84, 420, 780));
            Width = Math.Min(targetW, Math.Max(MinWidth, wa.Width - 24));
            Height = Math.Min(targetH, Math.Max(MinHeight, wa.Height - 24));
            Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2);
            Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2);
            if (cfg.BrowserMaximized)
                WindowState = WindowState.Maximized;
        }

        private void LoadToolbarState()
        {
            string eng = SharedWebViewEnv.Config.BrowserSearchEngine ?? "google";
            foreach (ComboBoxItem item in EngineBox.Items)
            {
                if (item.Tag?.ToString() == eng) { EngineBox.SelectedItem = item; break; }
            }
            if (EngineBox.SelectedItem == null && EngineBox.Items.Count > 0)
                EngineBox.SelectedIndex = 0;
            UpdatePurifyButtonVisual();
        }

        private void UpdatePurifyButtonVisual()
        {
            bool on = SharedWebViewEnv.Config.WebBlockAdsAndAi;
            PurifyToggleBtn.Content = on ? "🛡 净化:开" : "🛡 净化:关";
            PurifyToggleBtn.Opacity = on ? 1.0 : 0.65;
        }

        private void SaveWindowMetrics()
        {
            var cfg = SharedWebViewEnv.Config;
            cfg.BrowserMaximized = WindowState == WindowState.Maximized;
            if (WindowState == WindowState.Normal)
            {
                cfg.BrowserWidth = Width;
                cfg.BrowserHeight = Height;
            }
            SharedWebViewEnv.SaveConfig();
        }

        public static void OpenUrl(string url, bool newWindow = false)
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(() =>
            {
                WebBrowserWindow win;
                if (!newWindow && _shared != null && !_shared._isClosed)
                {
                    win = _shared;
                }
                else
                {
                    win = new WebBrowserWindow();
                    if (!newWindow || _shared == null) _shared = win;
                }
                win.ShowAndFocus();
                _ = win.OpenTabAsync(url);
            });
        }

        public static void OpenExtensionsManager()
        {
            var disp = Application.Current?.Dispatcher;
            if (disp == null) return;
            disp.BeginInvoke(async () =>
            {
                WebBrowserWindow win;
                bool created = false;
                if (_shared != null && !_shared._isClosed)
                {
                    win = _shared;
                }
                else
                {
                    win = new WebBrowserWindow();
                    _shared = win;
                    created = true;
                }
                win.ShowAndFocus();
                if (created || win._tabs.Count == 0)
                    await win.OpenTabAsync("https://vndb.org/");
                else if (win._activeTab?.InitTask != null)
                    await win._activeTab.InitTask;
                if (!win._isClosed)
                    await win.ShowExtensionsMenuAsync(win.ExtensionsBtn);
            });
        }

        public void ShowAndFocus()
        {
            if (SharedWebViewEnv.Config.MagpieKeepOverlayAbove && MagpieInterop.IsMagpieScaling())
            {
                _tempTopmostForMagpie = true;
                Topmost = true;
            }
            else if (_tempTopmostForMagpie)
            {
                _tempTopmostForMagpie = false;
                Topmost = false;
            }
            Show();
            if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
            Activate();
            if (_tempTopmostForMagpie)
                MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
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

        public async Task OpenTabAsync(string url)
        {
            await WaitLoadedAsync();
            if (_isClosed) return;

            string target = string.IsNullOrWhiteSpace(url) ? "https://vndb.org/" : url.Trim();
            var wv = new WebView2
            {
                Visibility = Visibility.Hidden,
                IsHitTestVisible = false
            };
            BrowserHost.Children.Add(wv);

            var tab = new BrowserTab(wv) { Title = target };
            var readyTcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            tab.InitTask = readyTcs.Task;
            _tabs.Add(tab);
            SelectTab(tab);

            try
            {
                await SharedWebViewEnv.EnsureAppViewAsync(
                    wv,
                    shouldShow: () => !_isClosed && _tabs.Contains(tab) && ReferenceEquals(_activeTab, tab),
                    onRevealed: () => tab.IsReady = true);
                readyTcs.TrySetResult(true);
                if (_isClosed || !_tabs.Contains(tab)) return;

                wv.CoreWebView2.Settings.IsPasswordAutosaveEnabled = true;
                wv.CoreWebView2.Settings.IsGeneralAutofillEnabled = true;
                await wv.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(VndbFullSizeCoversScript);
                await WebContentFilter.AttachAsync(wv.CoreWebView2);

                wv.CoreWebView2.NewWindowRequested += (_, e) =>
                {
                    e.Handled = true;
                    _ = OpenTabAsync(e.Uri);
                };
                wv.CoreWebView2.DocumentTitleChanged += (_, __) =>
                {
                    tab.Title = wv.CoreWebView2.DocumentTitle;
                    if (ReferenceEquals(_activeTab, tab))
                        Title = $"{tab.Title} - LunaShell 浏览器";
                };
                wv.CoreWebView2.SourceChanged += (_, __) =>
                {
                    if (ReferenceEquals(_activeTab, tab) && !AddressBox.IsKeyboardFocused)
                        AddressBox.Text = wv.CoreWebView2.Source;
                };
                wv.CoreWebView2.NavigationCompleted += (_, __) =>
                {
                    if (string.IsNullOrWhiteSpace(wv.CoreWebView2.DocumentTitle) && wv.Source != null)
                        tab.Title = wv.Source.Host;
                    if (ReferenceEquals(_activeTab, tab) && !AddressBox.IsKeyboardFocused)
                        AddressBox.Text = wv.CoreWebView2.Source;
                };

                wv.CoreWebView2.Navigate(target);
            }
            catch (Exception ex)
            {
                readyTcs.TrySetResult(false);
                AppLog.Write($"[BrowserTabError] {ex.Message}");
                tab.Title = "加载失败";
            }
        }

        private void SelectTab(BrowserTab tab)
        {
            if (tab == null || !_tabs.Contains(tab)) return;
            _activeTab = tab;
            foreach (var t in _tabs)
            {
                bool active = ReferenceEquals(t, tab);
                t.IsActive = active;
                bool show = active && t.IsReady;
                t.WebView.Visibility = show ? Visibility.Visible : Visibility.Hidden;
                t.WebView.IsHitTestVisible = show;
            }
            Title = $"{tab.Title} - LunaShell 浏览器";
            if (!AddressBox.IsKeyboardFocused)
                AddressBox.Text = tab.WebView.CoreWebView2?.Source ?? tab.WebView.Source?.AbsoluteUri ?? "";
        }

        private void CloseTab(BrowserTab tab)
        {
            if (tab == null) return;
            int idx = _tabs.IndexOf(tab);
            if (idx < 0) return;

            _tabs.RemoveAt(idx);
            BrowserHost.Children.Remove(tab.WebView);
            try { tab.WebView.Dispose(); } catch { }

            if (_tabs.Count == 0)
            {
                Close();
                return;
            }

            if (ReferenceEquals(_activeTab, tab))
                SelectTab(_tabs[Math.Clamp(idx, 0, _tabs.Count - 1)]);
        }

        private static string NormalizeInputToUrl(string input)
        {
            input = (input ?? "").Trim();
            if (string.IsNullOrEmpty(input)) return "https://vndb.org/";
            if (input.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("chrome-extension://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("extension://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("about:", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("edge://", StringComparison.OrdinalIgnoreCase) ||
                input.StartsWith("file://", StringComparison.OrdinalIgnoreCase))
                return input;
            if (!input.Contains(' ') && input.Contains('.'))
                return "https://" + input;
            return WebContentFilter.BuildSearchUrl(SharedWebViewEnv.Config.BrowserSearchEngine ?? "google", input);
        }

        private void EngineBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_uiReady) return;
            if (EngineBox.SelectedItem is ComboBoxItem item && item.Tag is string eng)
            {
                SharedWebViewEnv.Config.BrowserSearchEngine = eng;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private async void PurifyToggleBtn_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.WebBlockAdsAndAi = !SharedWebViewEnv.Config.WebBlockAdsAndAi;
            SharedWebViewEnv.SaveConfig();
            UpdatePurifyButtonVisual();
            foreach (var t in _tabs)
            {
                if (t.WebView.CoreWebView2 != null)
                    await WebContentFilter.PushSettingsToPageAsync(t.WebView.CoreWebView2);
            }
        }

        private async void ExtensionsBtn_Click(object sender, RoutedEventArgs e)
            => await ShowExtensionsMenuAsync(ExtensionsBtn);

        private async Task<CoreWebView2Profile> GetProfileAsync()
        {
            if (_activeTab?.InitTask != null)
                await _activeTab.InitTask;
            return _activeTab?.WebView?.CoreWebView2?.Profile;
        }

        private async Task ShowExtensionsMenuAsync(FrameworkElement anchor)
        {
            var profile = await GetProfileAsync();
            if (profile == null)
            {
                MessageBox.Show("浏览器内核仍在初始化，请稍后再试。", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            IReadOnlyList<CoreWebView2BrowserExtension> exts;
            try { exts = await profile.GetBrowserExtensionsAsync(); }
            catch (Exception ex)
            {
                MessageBox.Show($"读取拓展列表失败: {ex.Message}", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var menu = new ContextMenu();

            var miInstallFile = new MenuItem { Header = "➕ 安装拓展 (.crx / .zip / manifest.json)..." };
            miInstallFile.Click += async (_, __) => await InstallExtensionFromFileAsync(profile);
            menu.Items.Add(miInstallFile);

            var miInstallFolder = new MenuItem { Header = "📁 从已解压文件夹安装拓展..." };
            miInstallFolder.Click += async (_, __) => await InstallExtensionFromFolderAsync(profile);
            menu.Items.Add(miInstallFolder);

            menu.Items.Add(new Separator());

            if (exts.Count == 0)
            {
                menu.Items.Add(new MenuItem { Header = "（当前尚未安装任何浏览器拓展）", IsEnabled = false });
            }
            else
            {
                foreach (var ext in exts)
                {
                    string state = ext.IsEnabled ? "已启用" : "已禁用";
                    var miOpen = new MenuItem { Header = $"⚙ 打开「{ext.Name}」设置/管理面板 ({state})" };
                    miOpen.Click += (_, __) =>
                    {
                        string url = SharedWebViewEnv.GetExtensionEntryUrl(ext);
                        if (!string.IsNullOrEmpty(url))
                            _ = OpenTabAsync(url);
                    };
                    menu.Items.Add(miOpen);

                    var miToggle = new MenuItem { Header = ext.IsEnabled ? $"⏸ 禁用「{ext.Name}」" : $"▶ 启用「{ext.Name}」" };
                    miToggle.Click += async (_, __) =>
                    {
                        try { await ext.EnableAsync(!ext.IsEnabled); }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "切换拓展状态失败", MessageBoxButton.OK, MessageBoxImage.Error); }
                    };
                    menu.Items.Add(miToggle);

                    var miRemove = new MenuItem { Header = $"🗑 卸载「{ext.Name}」" };
                    miRemove.Click += async (_, __) =>
                    {
                        if (MessageBox.Show($"确定要卸载拓展「{ext.Name}」吗？", "LunaShell 拓展", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes)
                            return;
                        try { await SharedWebViewEnv.RemoveExtensionAsync(profile, ext); }
                        catch (Exception ex) { MessageBox.Show(ex.Message, "卸载拓展失败", MessageBoxButton.OK, MessageBoxImage.Error); }
                    };
                    menu.Items.Add(miRemove);

                    menu.Items.Add(new Separator());
                }
            }

            var miHelp = new MenuItem { Header = "❓ 如何获取并安装油猴 (Tampermonkey)？" };
            miHelp.Click += (_, __) => MessageBox.Show(
                "安装油猴 (Tampermonkey) 任意一种方式即可：\n\n" +
                "方式 1（最简单，直接从 Edge 复制）：\n" +
                "  1. 在 Edge 浏览器安装好 Tampermonkey。\n" +
                "  2. 点「📁 从已解压文件夹安装拓展...」，选择：\n" +
                "     %LocalAppData%\\Microsoft\\Edge\\User Data\\Default\\Extensions\\iikmkjmpaadaobahmlepeloendndfphd\\<版本号>\n" +
                "     （或 Chrome 版 ID dhdgffkkebhmkfjojejmpbldmpobfkfo）\n\n" +
                "方式 2（安装包导入）：\n" +
                "  下载 Tampermonkey 的 .crx 或 .zip，点「➕ 安装拓展...」直接选中即可，程序会自动解压并打开油猴管理面板。",
                "安装油猴拓展说明",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            menu.Items.Add(miHelp);

            menu.PlacementTarget = anchor;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }

        private async Task InstallExtensionFromFileAsync(CoreWebView2Profile profile)
        {
            var dlg = new OpenFileDialog
            {
                Title = "选择拓展包或 manifest.json（支持 Tampermonkey .crx / .zip）",
                Filter = "拓展文件 (*.crx;*.zip;manifest.json)|*.crx;*.zip;manifest.json|所有文件 (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) != true) return;
            await RunInstallExtensionAsync(profile, dlg.FileName);
        }

        private async Task InstallExtensionFromFolderAsync(CoreWebView2Profile profile)
        {
            var dlg = new OpenFolderDialog { Title = "选择包含 manifest.json 的拓展文件夹" };
            if (dlg.ShowDialog(this) != true) return;
            await RunInstallExtensionAsync(profile, dlg.FolderName);
        }

        private async Task RunInstallExtensionAsync(CoreWebView2Profile profile, string path)
        {
            try
            {
                var (ext, entryUrl) = await SharedWebViewEnv.InstallExtensionAsync(profile, path);
                if (!string.IsNullOrEmpty(entryUrl))
                    await OpenTabAsync(entryUrl);
                MessageBox.Show($"已安装拓展：{ext.Name}\n（已自动打开管理/设置页面）", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[安装拓展失败] {ex.Message}");
                MessageBox.Show($"安装拓展失败：\n{ex.Message}", "LunaShell 拓展", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Browser_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (e.Key == Key.T) { e.Handled = true; _ = OpenTabAsync("https://vndb.org/"); }
                else if (e.Key == Key.W) { e.Handled = true; CloseTab(_activeTab); }
                else if (e.Key == Key.N) { e.Handled = true; OpenUrl(_activeTab?.WebView?.CoreWebView2?.Source ?? "https://vndb.org/", true); }
                else if (e.Key == Key.L) { e.Handled = true; AddressBox.Focus(); AddressBox.SelectAll(); }
                else if (e.Key == Key.R) { e.Handled = true; _activeTab?.WebView?.CoreWebView2?.Reload(); }
                else if (e.Key == Key.Tab && _tabs.Count > 1)
                {
                    e.Handled = true;
                    int next = (_tabs.IndexOf(_activeTab) + 1) % _tabs.Count;
                    SelectTab(_tabs[next]);
                }
            }
            else if (e.Key == Key.F5)
            {
                e.Handled = true;
                _activeTab?.WebView?.CoreWebView2?.Reload();
            }
            else if (e.Key == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (_activeTab?.WebView?.CoreWebView2?.CanGoBack == true) _activeTab.WebView.CoreWebView2.GoBack();
            }
            else if (e.Key == Key.Right && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                e.Handled = true;
                if (_activeTab?.WebView?.CoreWebView2?.CanGoForward == true) _activeTab.WebView.CoreWebView2.GoForward();
            }
        }

        private void TabItem_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.DataContext is BrowserTab tab)
                SelectTab(tab);
        }

        private void TabItem_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Middle && sender is FrameworkElement fe && fe.DataContext is BrowserTab tab)
            {
                e.Handled = true;
                CloseTab(tab);
            }
        }

        private void CloseTabBtn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is FrameworkElement fe && fe.Tag is BrowserTab tab)
                CloseTab(tab);
        }

        private void NewTabBtn_Click(object sender, RoutedEventArgs e) => _ = OpenTabAsync("https://vndb.org/");
        private void NewWindowBtn_Click(object sender, RoutedEventArgs e) => OpenUrl(_activeTab?.WebView?.CoreWebView2?.Source ?? "https://vndb.org/", true);
        private void OpenVndbTab_Click(object sender, RoutedEventArgs e) => _ = OpenTabAsync("https://vndb.org/");
        private void OpenBangumiTab_Click(object sender, RoutedEventArgs e) => _ = OpenTabAsync("https://bgm.tv/");
        private void NavBack_Click(object sender, RoutedEventArgs e) { if (_activeTab?.WebView?.CoreWebView2?.CanGoBack == true) _activeTab.WebView.CoreWebView2.GoBack(); }
        private void NavFwd_Click(object sender, RoutedEventArgs e) { if (_activeTab?.WebView?.CoreWebView2?.CanGoForward == true) _activeTab.WebView.CoreWebView2.GoForward(); }
        private void NavReload_Click(object sender, RoutedEventArgs e) => _activeTab?.WebView?.CoreWebView2?.Reload();
        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void CloseWin_Click(object sender, RoutedEventArgs e) => Close();

        private void AddressBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            string url = NormalizeInputToUrl(AddressBox.Text);
            if (_activeTab?.WebView?.CoreWebView2 != null)
                _activeTab.WebView.CoreWebView2.Navigate(url);
            else
                _ = OpenTabAsync(url);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            SaveWindowMetrics();
            _isClosed = true;
            _openWindows.Remove(this);
            if (ReferenceEquals(_shared, this)) _shared = null;
            foreach (var t in _tabs.ToList())
            {
                BrowserHost.Children.Remove(t.WebView);
                try { t.WebView.Dispose(); } catch { }
            }
            _tabs.Clear();
            base.OnClosing(e);
        }
    }
}
```

## LunaShell/WebContentFilter.cs
```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Web.WebView2.Core;

namespace LunaShell
{
    public static class WebContentFilter
    {
        public const string DefaultBlockedDomains =
            "mayonez.jp\ntrans-suite.jp\nkurashi-no.jp\ntap-biz.jp\neigobu.jp\n" +
            "meaning-book.com\nmeaning.jp\nkotonohaweb.net\nword-dictionary.jp\n" +
            "chigai-allguide.com\nproverb-encyclopedia.com\ndomani.shogakukan.co.jp\n" +
            "oggi.jp\nprecious.jp\ncancam.jp\ncareer-picks.com\nboxil.jp\n" +
            "ferret-plus.com\npinterest.com\npinterest.jp";

        private static readonly string[] AdNetworkHosts =
        {
            "doubleclick.net", "googlesyndication.com", "googleadservices.com",
            "adservice.google.com", "adservice.google.co.jp", "criteo.com", "criteo.net",
            "taboola.com", "outbrain.com", "adnxs.com", "amazon-adsystem.com",
            "microad.jp", "microad.net", "geniee.jp", "i-mobile.co.jp", "imobile.co.jp",
            "nend.net", "fluct.jp", "adingo.jp", "popin.cc", "yads.c.yimg.jp",
            "yads.yjtag.yahoo.co.jp", "logly.co.jp", "glossom.co.jp", "fout.jp",
            "rubiconproject.com", "pubmatic.com", "openx.net", "casalemedia.com",
            "scorecardresearch.com", "quantserve.com", "adsafeprotected.com"
        };


        public static event Action BlockedDomainsChanged;

        public static string BuildSearchUrl(string engine, string query)
        {
            string q = Uri.EscapeDataString((query ?? "").Trim());
            switch (engine)
            {
                case "google_clean":
                    return $"https://www.google.co.jp/search?q={q}+(site:kotobank.jp+OR+site:weblio.jp+OR+site:dic.pixiv.net+OR+site:ja.wikipedia.org+OR+site:ja.wiktionary.org+OR+site:detail.chiebukuro.yahoo.co.jp)&udm=14";
                case "ddg":
                    return $"https://html.duckduckgo.com/html/?q={q}";
                case "startpage":
                    return $"https://www.startpage.com/sp/search?query={q}";
                case "searx":
                    return $"https://searx.be/search?q={q}";
                case "custom":
                {
                    string tpl = (SharedWebViewEnv.Config.CustomSearchUrl ?? "").Trim();
                    if (string.IsNullOrEmpty(tpl))
                        return $"https://www.google.co.jp/search?q={q}&udm=14&hl=ja";
                    return tpl.Contains("{q}", StringComparison.Ordinal) ? tpl.Replace("{q}", q) : tpl + q;
                }
                default:
                    return $"https://www.google.co.jp/search?q={q}&udm=14&hl=ja";
            }
        }

        public static List<string> GetBlockedDomainList()
        {
            string raw = SharedWebViewEnv.Config.WebBlockedDomains ?? "";
            return raw.Split(new[] { '\r', '\n', ',', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim().TrimStart('.').ToLowerInvariant())
                .Where(x => !string.IsNullOrWhiteSpace(x) && !x.StartsWith("#"))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static void AddBlockedDomain(string domain)
        {
            domain = (domain ?? "").Trim().TrimStart('.').ToLowerInvariant();
            if (string.IsNullOrWhiteSpace(domain)) return;
            var list = GetBlockedDomainList();
            if (list.Contains(domain, StringComparer.OrdinalIgnoreCase)) return;
            list.Add(domain);
            SharedWebViewEnv.Config.WebBlockedDomains = string.Join(Environment.NewLine, list);
            SharedWebViewEnv.SaveConfig();
            AppLog.Write($"[网页净化] 已拉黑域名: {domain}");
            BlockedDomainsChanged?.Invoke();
        }

        private static bool HostMatches(string host, string pattern) =>
            host.Equals(pattern, StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith("." + pattern, StringComparison.OrdinalIgnoreCase);

        public static async System.Threading.Tasks.Task AttachAsync(CoreWebView2 webView)
        {
            if (webView == null) return;
            try { webView.Profile.PreferredColorScheme = CoreWebView2PreferredColorScheme.Dark; } catch { }
            webView.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            webView.WebResourceRequested += (_, e) =>
            {
                if (!SharedWebViewEnv.Config.WebBlockAdsAndAi) return;
                if (!Uri.TryCreate(e.Request.Uri, UriKind.Absolute, out var uri)) return;
                if (uri.Scheme != "http" && uri.Scheme != "https") return;
                string host = uri.Host;

                bool block = false;
                if (e.ResourceContext != CoreWebView2WebResourceContext.Document)
                {
                    foreach (var ad in AdNetworkHosts)
                    {
                        if (HostMatches(host, ad)) { block = true; break; }
                    }
                }
                if (!block)
                {
                    foreach (var bad in GetBlockedDomainList())
                    {
                        if (HostMatches(host, bad)) { block = true; break; }
                    }
                }
                if (block)
                {
                    try { e.Response = webView.Environment.CreateWebResourceResponse(Stream.Null, 204, "Blocked", ""); }
                    catch { }
                }
            };

            webView.WebMessageReceived += (_, e) =>
            {
                try
                {
                    using var doc = JsonDocument.Parse(e.WebMessageAsJson);
                    var root = doc.RootElement;
                    if (root.TryGetProperty("action", out var act) && act.GetString() == "block_domain" &&
                        root.TryGetProperty("domain", out var dom))
                    {
                        AddBlockedDomain(dom.GetString());
                    }
                }
                catch { }
            };

            await webView.AddScriptToExecuteOnDocumentCreatedAsync(BuildPurifyScript());
            webView.NavigationCompleted += async (_, __) => await PushSettingsToPageAsync(webView);
        }

        public static async System.Threading.Tasks.Task PushSettingsToPageAsync(CoreWebView2 webView)
        {
            if (webView == null) return;
            try
            {
                string enabled = SharedWebViewEnv.Config.WebBlockAdsAndAi ? "true" : "false";
                string domainsJson = JsonSerializer.Serialize(GetBlockedDomainList());
                await webView.ExecuteScriptAsync($"window.__lunaSetPurify && window.__lunaSetPurify({enabled}, {domainsJson});");
            }
            catch { }
        }

        private static string BuildPurifyScript()
        {
            string enabled = SharedWebViewEnv.Config.WebBlockAdsAndAi ? "true" : "false";
            string domainsJson = JsonSerializer.Serialize(GetBlockedDomainList());
            return """
                (function () {
                    'use strict';
                    if (window.__lunaPurifyInstalled) return;
                    window.__lunaPurifyInstalled = true;

                    let enabled = __ENABLED__;
                    let blocked = __DOMAINS__;
                    let timer = null;

                    const AD_CSS = `
                        ins.adsbygoogle,
                        iframe[id^="google_ads_"],
                        div[id^="div-gpt-ad"],
                        div[id^="google_ads_"],
                        .adsbygoogle,
                        [data-ad-slot],
                        [data-text-ad],
                        #tads, #tadsb, #bottomads,
                        .commercial-unit-desktop-top,
                        .commercial-unit-desktop-rhs,
                        .pla-unit-container {
                            display: none !important;
                        }
                        .luna-block-btn {
                            display: inline-block;
                            margin-left: 8px;
                            padding: 0 6px;
                            font-size: 11px;
                            line-height: 17px;
                            border-radius: 4px;
                            border: 1px solid rgba(140,145,155,0.45);
                            color: #9aa0a6;
                            background: rgba(30,31,34,0.65);
                            cursor: pointer;
                            user-select: none;
                            vertical-align: middle;
                        }
                        .luna-block-btn:hover {
                            background: #c94f4f;
                            color: #fff;
                            border-color: #c94f4f;
                        }
                        #luna-purify-badge {
                            position: fixed;
                            right: 12px;
                            bottom: 12px;
                            z-index: 2147483647;
                            padding: 4px 10px;
                            border-radius: 6px;
                            font-size: 11.5px;
                            background: rgba(30,31,34,0.9);
                            color: #dfe1e5;
                            border: 1px solid #3574f0;
                            pointer-events: none;
                        }
                    `;

                    function ensureStyle() {
                        let st = document.getElementById('luna-purify-style');
                        if (enabled) {
                            if (!st) {
                                st = document.createElement('style');
                                st.id = 'luna-purify-style';
                                st.textContent = AD_CSS;
                                (document.head || document.documentElement).appendChild(st);
                            }
                        } else if (st) {
                            st.remove();
                        }
                    }

                    function isBlockedHost(host) {
                        host = (host || '').toLowerCase();
                        if (!host) return false;
                        for (const d of blocked) {
                            if (host === d || host.endsWith('.' + d)) return true;
                        }
                        return false;
                    }

                    function isSearchPage() {
                        const h = location.hostname.toLowerCase();
                        return h.includes('google.') || h.includes('duckduckgo.com') || h.includes('startpage.com') || h.includes('bing.com');
                    }

                    function runPurify() {
                        ensureStyle();
                        if (!document.body) return;
                        if (!enabled) {
                            document.querySelectorAll('[data-luna-hidden="1"]').forEach(el => {
                                el.style.display = '';
                                delete el.dataset.lunaHidden;
                            });
                            const oldBadge = document.getElementById('luna-purify-badge');
                            if (oldBadge) oldBadge.remove();
                            return;
                        }

                        if (!isSearchPage()) return;

                        let hiddenCount = 0;
                        const host = location.hostname.toLowerCase();

                        // 屏蔽 Google AI 摘要块（不误伤正常搜索结果容器）
                        if (host.includes('google.')) {
                            document.querySelectorAll('div[data-mcpr], div[data-attrid*="ai_overview"]').forEach(el => {
                                if (!el.querySelector('#rso') && !el.querySelector('#search')) {
                                    el.style.display = 'none';
                                    el.dataset.lunaHidden = '1';
                                    hiddenCount++;
                                }
                            });
                            document.querySelectorAll('#rcnt strong, #rcnt span, #rcnt h1, #rcnt h2').forEach(lbl => {
                                const t = (lbl.textContent || '').trim();
                                if (t === 'AI による概要' || t === 'AI Overview') {
                                    let box = lbl.closest('div[data-hveid]');
                                    while (box && box.parentElement && !box.parentElement.matches('#center_col, #rcnt, #rso')) {
                                        box = box.parentElement;
                                    }
                                    if (box && !box.querySelector('#rso') && !box.querySelector('#search')) {
                                        box.style.display = 'none';
                                        box.dataset.lunaHidden = '1';
                                        hiddenCount++;
                                    }
                                }
                            });
                        }

                        const selectors = host.includes('google.')
                            ? '#rso .MjjYud, #rso .g'
                            : host.includes('duckduckgo.com')
                                ? '.result, .web-result'
                                : host.includes('startpage.com')
                                    ? '.w-gl__result'
                                    : '#b_results > li.b_algo';

                        document.querySelectorAll(selectors).forEach(card => {
                            if (card.querySelector('#rso')) return;
                            const links = card.querySelectorAll('a[href^="http"]');
                            let targetUrl = null;
                            for (const a of links) {
                                try {
                                    const u = new URL(a.href);
                                    if (u.hostname.includes('google.') && u.pathname.startsWith('/search')) continue;
                                    if (u.hostname.includes('webcache.googleusercontent.com')) continue;
                                    targetUrl = u;
                                    break;
                                } catch {}
                            }
                            if (!targetUrl) return;
                            const rHost = targetUrl.hostname.replace(/^www\./i, '').toLowerCase();
                            if (isBlockedHost(rHost)) {
                                card.style.display = 'none';
                                card.dataset.lunaHidden = '1';
                                hiddenCount++;
                                return;
                            }
                            if (card.dataset.lunaHidden === '1') {
                                card.style.display = '';
                                delete card.dataset.lunaHidden;
                            }
                            if (!card.querySelector('.luna-block-btn')) {
                                const h3 = card.querySelector('h2, h3, .result__title');
                                if (h3 && h3.parentElement) {
                                    const btn = document.createElement('span');
                                    btn.className = 'luna-block-btn';
                                    btn.textContent = '屏蔽 ' + rHost;
                                    btn.title = '永久拉黑此域名 (' + rHost + ')';
                                    btn.addEventListener('click', ev => {
                                        ev.preventDefault();
                                        ev.stopPropagation();
                                        if (!isBlockedHost(rHost)) blocked.push(rHost);
                                        if (window.chrome && window.chrome.webview) {
                                            window.chrome.webview.postMessage({ action: 'block_domain', domain: rHost });
                                        }
                                        runPurify();
                                    });
                                    h3.parentElement.appendChild(btn);
                                }
                            }
                        });

                        let badge = document.getElementById('luna-purify-badge');
                        if (hiddenCount > 0) {
                            if (!badge) {
                                badge = document.createElement('div');
                                badge.id = 'luna-purify-badge';
                                document.body.appendChild(badge);
                            }
                            badge.textContent = '🛡 已过滤 ' + hiddenCount + ' 条商业/AI/垃圾站结果';
                        } else if (badge) {
                            badge.remove();
                        }
                    }

                    window.__lunaSetPurify = function (en, list) {
                        enabled = !!en;
                        if (Array.isArray(list)) blocked = list;
                        runPurify();
                    };

                    const obs = new MutationObserver(() => {
                        clearTimeout(timer);
                        timer = setTimeout(runPurify, 120);
                    });

                    if (document.documentElement) {
                        ensureStyle();
                        obs.observe(document.documentElement, { childList: true, subtree: true });
                    }
                    document.addEventListener('DOMContentLoaded', runPurify);
                })();
                """.Replace("__ENABLED__", enabled).Replace("__DOMAINS__", domainsJson);
        }
    }
}
```

## LunaShell/Win32.cs
```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using LunaHookCore;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.WindowsAndMessaging;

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
        private const long WS_EX_TRANSPARENT = 0x00000020L;
        private const long WS_EX_LAYERED = 0x00080000L;
        private const byte VK_MENU = 0x12;
        private const byte VK_CONTROL = 0x11;
        private const byte VK_SHIFT = 0x10;
        private const byte VK_LWIN = 0x5B;

        public static bool IsWindow(IntPtr hWnd) => PInvoke.IsWindow(new HWND(hWnd));
        public static bool IsIconic(IntPtr hWnd) => PInvoke.IsIconic(new HWND(hWnd));

        public static void Minimize(long hwnd)
        {
            var h = new HWND(new IntPtr(hwnd));
            if (hwnd != 0 && PInvoke.IsWindow(h))
                PInvoke.ShowWindow(h, SHOW_WINDOW_CMD.SW_MINIMIZE);
        }

        public static void Restore(long hwnd)
        {
            var h = new HWND(new IntPtr(hwnd));
            if (hwnd == 0 || !PInvoke.IsWindow(h)) return;
            if (PInvoke.IsIconic(h)) PInvoke.ShowWindow(h, SHOW_WINDOW_CMD.SW_RESTORE);
            PInvoke.BringWindowToTop(h);
            PInvoke.SetForegroundWindow(h);
        }

        public static void SetClickThrough(IntPtr hwnd, bool enable)
        {
            var h = new HWND(hwnd);
            if (h.IsNull || !PInvoke.IsWindow(h)) return;
            long style = PInvoke.GetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE);
            if (enable)
                style |= WS_EX_TRANSPARENT | WS_EX_LAYERED;
            else
                style &= ~WS_EX_TRANSPARENT;
            PInvoke.SetWindowLongPtr(h, WINDOW_LONG_PTR_INDEX.GWL_EXSTYLE, (nint)style);
        }

        public static unsafe long FindWindowByPid(uint targetPid)
        {
            long titled = 0, untitled = 0;
            PInvoke.EnumWindows((hwnd, _) =>
            {
                if (!PInvoke.IsWindowVisible(hwnd)) return true;
                uint pid = 0;
                PInvoke.GetWindowThreadProcessId(hwnd, &pid);
                if (pid != targetPid) return true;
                if (PInvoke.GetWindowTextLength(hwnd) > 0) { titled = ((IntPtr)hwnd.Value).ToInt64(); return false; }
                if (untitled == 0) untitled = ((IntPtr)hwnd.Value).ToInt64();
                return true;
            }, 0);
            return titled != 0 ? titled : untitled;
        }

        public static void SendShortcut(string shortcut) => Task.Run(() => SendShortcutSync(shortcut, 50));

        private static bool IsExtendedKey(uint vk) =>
            vk is 0x21 or 0x22 or 0x23 or 0x24 or 0x25 or 0x26 or 0x27 or 0x28 or 0x2C or 0x2D or 0x2E or 0x5B or 0x5C or 0xA3 or 0xA5;

        private static void SendKeyVk(byte vk, bool up)
        {
            byte scan = (byte)PInvoke.MapVirtualKey(vk, MAP_VIRTUAL_KEY_TYPE.MAPVK_VK_TO_VSC);
            KEYBD_EVENT_FLAGS flags = (IsExtendedKey(vk) ? KEYBD_EVENT_FLAGS.KEYEVENTF_EXTENDEDKEY : 0) |
                                      (up ? KEYBD_EVENT_FLAGS.KEYEVENTF_KEYUP : 0);
            PInvoke.keybd_event(vk, scan, flags, 0);
        }

        public static void SendShortcutSync(string shortcut, int holdMs = 60)
        {
            if (!GlobalHotkeyHelper.TryParseShortcut(shortcut, out uint mods, out uint vk))
                return;

            if ((mods & 2) == 0 && (PInvoke.GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0) SendKeyVk(VK_CONTROL, true);
            if ((mods & 1) == 0 && (PInvoke.GetAsyncKeyState(VK_MENU) & 0x8000) != 0) SendKeyVk(VK_MENU, true);
            if ((mods & 4) == 0 && (PInvoke.GetAsyncKeyState(VK_SHIFT) & 0x8000) != 0) SendKeyVk(VK_SHIFT, true);
            if ((mods & 8) == 0 && (PInvoke.GetAsyncKeyState(VK_LWIN) & 0x8000) != 0) SendKeyVk(VK_LWIN, true);

            var pressed = new List<byte>();
            if ((mods & 2) != 0) pressed.Add(VK_CONTROL);
            if ((mods & 1) != 0) pressed.Add(VK_MENU);
            if ((mods & 4) != 0) pressed.Add(VK_SHIFT);
            if ((mods & 8) != 0) pressed.Add(VK_LWIN);

            foreach (byte b in pressed) SendKeyVk(b, false);
            SendKeyVk((byte)vk, false);
            Thread.Sleep(holdMs);
            SendKeyVk((byte)vk, true);
            for (int i = pressed.Count - 1; i >= 0; i--)
                SendKeyVk(pressed[i], true);
        }

        public static void SendAltShiftS() => SendShortcut(SharedWebViewEnv.Config.ScreenshotSendKey);

        public static unsafe List<WindowProcessInfo> ListWindowedProcesses()
        {
            uint myPid = (uint)Environment.ProcessId;
            var seen = new HashSet<uint>();
            var list = new List<WindowProcessInfo>();
            PInvoke.EnumWindows((hwnd, _) =>
            {
                if (!PInvoke.IsWindowVisible(hwnd)) return true;
                int len = PInvoke.GetWindowTextLength(hwnd);
                if (len <= 0) return true;
                uint pid = 0;
                PInvoke.GetWindowThreadProcessId(hwnd, &pid);
                if (pid == 0 || pid == myPid || !seen.Add(pid)) return true;
                Span<char> buf = len <= 256 ? stackalloc char[len + 1] : new char[len + 1];
                int copied = PInvoke.GetWindowText(hwnd, buf);
                if (copied <= 0) return true;
                string title = new string(buf[..copied]);
                if (string.IsNullOrWhiteSpace(title)) return true;
                string exePath = NativeInjector.GetProcessExePath(pid);
                string exeName = string.IsNullOrEmpty(exePath) ? $"pid_{pid}" : Path.GetFileName(exePath);
                list.Add(new WindowProcessInfo
                {
                    Pid = pid,
                    Hwnd = ((IntPtr)hwnd.Value).ToInt64(),
                    Is64Bit = NativeInjector.IsProcess64Bit(pid),
                    ExeName = exeName,
                    ExePath = exePath,
                    Title = title
                });
                return true;
            }, 0);
            return list;
        }
    }
}
```

## LunaShell/WorkbenchWindow.Appearance.cs
```csharp
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private void SetChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.FontSize = (int)FontSizeSlider.Value;
            c.LineHeight = Math.Round(LineHeightSlider.Value, 2);
            if (RubyScaleSlider != null)
                c.RubyFontScale = Math.Round(RubyScaleSlider.Value, 2);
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
            c.TextShadow = TextShadowBox.IsChecked == true;
            c.Topmost = TopmostBox.IsChecked == true;
            c.AutoHideToolbar = AutoHideBarBox.IsChecked == true;
            c.AutoMinimizeOnLookup = AutoMinBox.IsChecked == true;
            c.AutoWebSearchOnLookup = AutoWebSearchOnLookupBox.IsChecked == true;
            c.AutoExtractSpeaker = AutoExtractSpeakerBox.IsChecked == true;
            c.EnableGlobalHotkeys = GlobalHotkeyBox.IsChecked == true;
            c.ShowWorkbenchOnStart = ShowOnStartBox.IsChecked == true;
            c.TypewriterEnabled = TypewriterBox.IsChecked == true;
            c.TypewriterFade = TypewriterFadeBox.IsChecked == true;
            c.TypewriterIncremental = TypewriterIncBox.IsChecked == true;
            c.EnableDbDedup = DbDedupBox.IsChecked == true;
            c.SudachiEnabled = SudachiEnabledBox.IsChecked == true;
            c.OverlayClickLookup = OverlayClickLookupBox.IsChecked == true;
            c.OverlayWordSpacing = OverlayWordSpacingBox.IsChecked == true;
            c.OverlayShowFurigana = OverlayShowFuriganaBox.IsChecked == true;
            c.AutoAttachLaunchedGame = AutoAttachBox.IsChecked == true;
            c.MagpieKeepOverlayAbove = MagpieKeepAboveBox.IsChecked == true;
            c.AutoScaleWithMagpie = AutoScaleMagpieBox.IsChecked == true;
            c.MagpieRestoreOnBack = MagpieRestoreBackBox.IsChecked == true;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
            if (ReferenceEquals(sender, SudachiEnabledBox))
            {
                if (c.SudachiEnabled)
                    JapaneseTokenizerService.WarmupInBackground(() => Dispatcher.BeginInvoke(UpdateSudachiStatusUI));
                else
                    UpdateSudachiStatusUI();
            }
            if (ReferenceEquals(sender, GlobalHotkeyBox))
                _onHotkeySettingChanged?.Invoke();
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
            static bool ValidHex(string s) => System.Text.RegularExpressions.Regex.IsMatch(s, "^#[0-9A-Fa-f]{6}([0-9A-Fa-f]{2})?$");
            string tc = (TextColorBox.Text ?? "").Trim();
            string sc = (StrokeColorBox.Text ?? "").Trim();
            string sbc = (SpeakerBgColorBox.Text ?? "").Trim();
            if (!ValidHex(tc) || !ValidHex(sc) || !ValidHex(sbc)) return;
            var c = SharedWebViewEnv.Config;
            c.TextColor = tc;
            c.StrokeColor = sc;
            c.SpeakerBgColor = sbc;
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
    }
}
```

## LunaShell/WorkbenchWindow.Cable.cs
```csharp
using System;
using System.Linq;
using System.Windows;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private readonly RealtimeCablePassthrough _cable = new RealtimeCablePassthrough();

        private void LoadCableUI()
        {
            _cable.OnStatus += msg => Dispatcher.BeginInvoke(() => CableStatusText.Text = msg);
            CableAlwaysGuardBox.IsChecked = SharedWebViewEnv.Config.CableAlwaysGuard;
            _cable.AlwaysGuard = SharedWebViewEnv.Config.CableAlwaysGuard;
            RefreshCableDevices();
        }

        private void RefreshCableDevices()
        {
            var (ins, outs) = RealtimeCablePassthrough.ListDevices();
            CableInputBox.ItemsSource = ins;
            CableOutputBox.ItemsSource = outs;

            var savedIn = SharedWebViewEnv.Config.CableInputDeviceId;
            CableInputBox.SelectedItem = ins.FirstOrDefault(d => d.Id == savedIn)
                ?? ins.FirstOrDefault(d => d.Name.IndexOf("CABLE Output", StringComparison.OrdinalIgnoreCase) >= 0)
                ?? ins.FirstOrDefault();

            var savedOut = SharedWebViewEnv.Config.CableOutputDeviceId;
            CableOutputBox.SelectedItem = outs.FirstOrDefault(d => d.Id == savedOut)
                ?? outs.FirstOrDefault(d => d.Name.IndexOf("CABLE", StringComparison.OrdinalIgnoreCase) < 0)
                ?? outs.FirstOrDefault();
        }

        private void CableRefreshDevices_Click(object sender, RoutedEventArgs e) => RefreshCableDevices();

        private void CableAlwaysGuard_Changed(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            bool on = CableAlwaysGuardBox.IsChecked == true;
            _cable.AlwaysGuard = on;
            SharedWebViewEnv.Config.CableAlwaysGuard = on;
            SharedWebViewEnv.SaveConfig();
        }

        private void CableToggle_Click(object sender, RoutedEventArgs e)
        {
            if (_cable.IsRunning)
            {
                _cable.Stop();
                CableToggleBtn.Content = "▶ 启动实时直通 (0ms漏哔)";
                CableStatusText.Text = "已停止 VB-Cable 实时直通";
                SyncVoiceCaptureState();
                return;
            }
            var inDev = CableInputBox.SelectedItem as AudioDeviceItem;
            var outDev = CableOutputBox.SelectedItem as AudioDeviceItem;
            _cable.AlwaysGuard = CableAlwaysGuardBox.IsChecked == true;
            SharedWebViewEnv.Config.CableInputDeviceId = inDev?.Id ?? "";
            SharedWebViewEnv.Config.CableOutputDeviceId = outDev?.Id ?? "";
            SharedWebViewEnv.Config.CableAlwaysGuard = _cable.AlwaysGuard;
            SharedWebViewEnv.SaveConfig();

            if (_cable.Start(inDev?.Id, outDev?.Id, out string msg))
            {
                CableToggleBtn.Content = "■ 停止实时直通";
                CableStatusText.Text = msg;
                SyncVoiceCaptureState();
            }
            else
            {
                CableStatusText.Text = msg;
            }
        }
    }
}
```

## LunaShell/WorkbenchWindow.Commands.cs
```csharp
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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
                    case Key.D5: e.Handled = true; SwitchPage("voice"); break;
                    case Key.D6: e.Handled = true; SwitchPage("settings"); break;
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

        private void Nav_Click(object sender, RoutedEventArgs e) { if (sender is Button b && b.Tag is string tag) SwitchPage(tag); }
        private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void Max_Click(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        private void HideToTray_Click(object sender, RoutedEventArgs e) { SaveMetrics(); Hide(); }
        private void Palette_Click(object sender, RoutedEventArgs e) => _onOpenPalette?.Invoke();
        private void MagpieScale_Click(object sender, RoutedEventArgs e) =>
            _ = MagpieInterop.TriggerMagpieAsync(_currentGame?.Hwnd ?? 0, m => Dispatcher.BeginInvoke(() => AppLog.Write(m)));
        private void Shot_Click(object sender, RoutedEventArgs e) => (_onScreenshot ?? Win32.SendAltShiftS).Invoke();
        private void ToggleOverlay_Click(object sender, RoutedEventArgs e) => _onToggleOverlay?.Invoke();
        private void OpenDict_Click(object sender, RoutedEventArgs e) => _onLookup?.Invoke("");
        private void Exit_Click(object sender, RoutedEventArgs e) => _onExit?.Invoke();
    }
}
```

## LunaShell/WorkbenchWindow.GameDetail.cs
```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private GameRecord _resizingGame;
        private Point _resizeStartPos;
        private double _resizeStartW;
        private double _resizeStartH;
        private double _resizeAspect = 0.72;

        private void ShowGameDetail(GameRecord g)
        {
            _selectedGame = g;
            GameDetailPanel.IsEnabled = g != null;
            if (GameQuickBar != null) GameQuickBar.IsEnabled = g != null;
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
                DetailCardWidthBox.Text = "0";
                DetailCardHeightBox.Text = "0";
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
            DetailCardWidthBox.Text = g.CustomWidth.ToString();
            DetailCardHeightBox.Text = g.CustomHeight.ToString();
            DetailScriptBox.Text = TextScriptEngine.HasGameCustomScript(g)
                ? TextScriptEngine.GetGameScriptPath(g, false)
                : "继承 default.js（点「编辑」创建专属脚本）";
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
            if (int.TryParse(DetailCardWidthBox.Text, out int cw)) _selectedGame.CustomWidth = cw > 0 ? Math.Clamp(cw, 100, 640) : 0;
            if (int.TryParse(DetailCardHeightBox.Text, out int ch)) _selectedGame.CustomHeight = ch > 0 ? Math.Clamp(ch, 110, 560) : 0;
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
                File.Copy(dlg.FileName, Path.Combine(AppContext.BaseDirectory, rel), true);
                _selectedGame.CoverPath = rel;
                GameDb.UpsertGame(_selectedGame);
                RefreshGamesList(_selectedGame.Id);
                AppLog.Write($"已更新封面: {_selectedGame.Title}");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "设置封面失败", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void GameBrowseExe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Filter = "可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true) DetailExeBox.Text = dlg.FileName;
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

        private void CoverHeightSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            SharedWebViewEnv.Config.GameCardHeight = (int)CoverHeightSlider.Value;
            SharedWebViewEnv.SaveConfig();
            foreach (var g in _games) g.NotifyCardSizeChanged();
        }

        private void CardResizeThumb_DragStarted(object sender, DragStartedEventArgs e)
        {
            if (sender is not Thumb t || t.DataContext is not GameRecord g) return;
            _resizingGame = g;
            GamesList.SelectedItem = g;
            _resizeStartPos = Mouse.GetPosition(this);
            _resizeStartW = g.EffectiveCoverWidth;
            _resizeStartH = g.EffectiveCoverHeight;
            _resizeAspect = _resizeStartH > 0 ? _resizeStartW / _resizeStartH : 0.72;
        }

        private void CardResizeThumb_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var g = _resizingGame;
            if (g == null) return;
            var cur = Mouse.GetPosition(this);
            double dx = cur.X - _resizeStartPos.X;
            double dy = cur.Y - _resizeStartPos.Y;

            int nextW, nextH;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                nextW = (int)Math.Clamp(Math.Round(_resizeStartW + dx), 100, 640);
                nextH = (int)Math.Clamp(Math.Round(_resizeStartH + dy), 110, 560);
            }
            else
            {
                double scale = Math.Abs(dy) >= Math.Abs(dx)
                    ? (_resizeStartH + dy) / Math.Max(1.0, _resizeStartH)
                    : (_resizeStartW + dx) / Math.Max(1.0, _resizeStartW);
                nextH = (int)Math.Clamp(Math.Round(_resizeStartH * scale), 110, 560);
                nextW = (int)Math.Clamp(Math.Round(nextH * _resizeAspect), 100, 640);
            }

            if (g.CustomWidth == nextW && g.CustomHeight == nextH) return;
            g.CustomWidth = nextW;
            g.CustomHeight = nextH;
            g.NotifyCardSizeChanged();
            if (ReferenceEquals(_selectedGame, g))
            {
                DetailCardWidthBox.Text = g.CustomWidth.ToString();
                DetailCardHeightBox.Text = g.CustomHeight.ToString();
            }
        }

        private void CardResizeThumb_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            if (_resizingGame != null)
            {
                GameDb.UpsertGame(_resizingGame);
                _resizingGame = null;
            }
        }

        private void GameResetCardSize_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            _selectedGame.CustomWidth = 0;
            _selectedGame.CustomHeight = 0;
            _selectedGame.NotifyCardSizeChanged();
            DetailCardWidthBox.Text = "0";
            DetailCardHeightBox.Text = "0";
            GameDb.UpsertGame(_selectedGame);
        }
    }
}
```

## LunaShell/WorkbenchWindow.Games.cs
```csharp
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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
            RefreshGamesList(created.Id);
            return created;
        }

        private void GamesSearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (GamesSearchHint != null)
                GamesSearchHint.Visibility = string.IsNullOrEmpty(GamesSearchBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            if (_ready) ApplyGamesFilter(_selectedGame?.Id ?? 0);
        }

        private void SetDetailDrawerOpen(bool open)
        {
            GameDetailDrawer.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            DetailDrawerCol.Width = open ? new GridLength(410) : new GridLength(0);
            GameToggleDetailBtn.Content = open ? "⚙ 收起属性" : "⚙ 属性/配置";
        }

        private void GameToggleDetail_Click(object sender, RoutedEventArgs e) =>
            SetDetailDrawerOpen(GameDetailDrawer.Visibility != Visibility.Visible);

        private void CloseDetailDrawer_Click(object sender, RoutedEventArgs e) =>
            SetDetailDrawerOpen(false);
        private void GamesList_DragOver(object sender, DragEventArgs e) => e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;

        private void GamesList_Drop(object sender, DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
            if (e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
            long lastId = 0;
            foreach (string f in files)
            {
                string exe = f, args = "";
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

        private void GameLaunch_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            if (GameDetailDrawer.Visibility == Visibility.Visible)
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
                            Pid = pid, Hwnd = hwnd, Is64Bit = is64,
                            ExeName = target.ExeName, ExePath = target.ExePath, Title = target.Title
                        };
                        AttachProcess(pInfo, target);
                        if (SharedWebViewEnv.Config.AutoScaleWithMagpie)
                        {
                            _ = Task.Delay(700).ContinueWith(_ =>
                                MagpieInterop.TriggerMagpieAsync(hwnd, m => Dispatcher.BeginInvoke(() => AppLog.Write(m))));
                        }
                    }));
            }
            catch (Exception ex)
            {
                AppLog.Write($"[启动失败] {ex.Message}");
                MessageBox.Show(ex.Message, "启动失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
```

## LunaShell/WorkbenchWindow.History.cs
```csharp
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private long? SelectedHistoryGameId() =>
            (HistGameFilterBox.SelectedItem is GameRecord g && g.Id > 0) ? g.Id : null;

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
            HistoryList.ItemsSource = (!gid.HasValue && string.IsNullOrEmpty(q))
                ? _history.Items
                : _history.Filter(gid, q);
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

        private void HistDelete_Click(object sender, RoutedEventArgs e)
        {
            if (HistoryList.SelectedItem is not HistoryEntry h) return;
            _history.DeleteLineInMemory(h.Id);
            AppLog.Write($"已删除台词 #{h.Id}");
        }

        private void HistClear_Click(object sender, RoutedEventArgs e)
        {
            long? gid = SelectedHistoryGameId();
            string scope = gid.HasValue ? $"「{(HistGameFilterBox.SelectedItem as GameRecord)?.Title}」的" : "全部游戏的";
            if (MessageBox.Show($"确定清空{scope}所有历史台词吗？此操作不可撤销。", "LunaShell",
                MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            _history.Clear(gid);
        }

        private async void HistDedup_Click(object sender, RoutedEventArgs e)
        {
            long? gid = SelectedHistoryGameId();
            string scope = gid.HasValue ? $"「{(HistGameFilterBox.SelectedItem as GameRecord)?.Title}」" : "全部游戏";
            int win = Math.Clamp(SharedWebViewEnv.Config.DbDedupWindow, 20, 2000);
            HistDedupBtn.IsEnabled = false;
            try
            {
                var hits = await System.Threading.Tasks.Task.Run(() =>
                    gid.HasValue
                        ? LineDeduper.ScanGameDuplicates(gid.Value, win)
                        : LineDeduper.ScanAllGamesDuplicates(win));

                if (hits.Count == 0)
                {
                    MessageBox.Show($"{scope} 未检测到重复或历史回放台词。", "LunaShell 去重清洗", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                string samples = string.Join("\n", hits.Take(4).Select(h =>
                {
                    string pv = (h.Line.Text ?? "").Replace("\r", "").Replace("\n", " ");
                    if (pv.Length > 42) pv = pv.Substring(0, 42) + "…";
                    return $"• [{h.Reason}] {pv}";
                }));
                var confirm = MessageBox.Show(
                    $"在 {scope} 中检测到 {hits.Count} 条疑似历史回放/重复台词，是否从数据库删除？\n\n示例：\n{samples}",
                    "LunaShell 去重清洗",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;

                var delIds = hits.Select(h => h.Line.Id).ToList();
                await System.Threading.Tasks.Task.Run(() =>
                    LineDb.ApplyBatchChanges(Array.Empty<(long, string, string)>(), delIds));
                _history.LoadFromDb();
                RefreshGamesList();
                AppLog.Write($"[DB去重] 已清洗 {scope}: 删除 {delIds.Count} 条重复/历史回放台词");
            }
            catch (Exception ex)
            {
                AppLog.Write($"[DB去重失败] {ex.Message}");
                MessageBox.Show(ex.Message, "去重清洗失败", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                HistDedupBtn.IsEnabled = true;
            }
        }

        private void HistExport_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "Text File|*.txt", FileName = $"lunashell_history_{DateTime.Now:yyyyMMdd_HHmm}.txt" };
            if (dlg.ShowDialog(this) == true)
            {
                _history.ExportTxt(dlg.FileName, SelectedHistoryGameId());
                AppLog.Write($"已导出台词到: {dlg.FileName}");
            }
        }
    }
}
```

## LunaShell/WorkbenchWindow.Hook.cs
```csharp
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private DateTime _lastDialogueAt = DateTime.MinValue;
        private string _lastDialogueRaw = "";
        private string _lastDialogueText = "";
        private string _lastDialogueSpeaker = "";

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

        private static string MakeSig(HookThreadEventArgs info) =>
            $"{info.HookCode}|{info.Tp.ctx & 0xFFFF:X}|{info.Tp.ctx2 & 0xFFFF:X}";

        private static bool LooksLikeSpokenLine(string tx)
        {
            tx = (tx ?? "").TrimStart();
            return tx.Length > 0 && (tx[0] == '「' || tx[0] == '『');
        }

        private void ResetSpeakerSyncState()
        {
            _pendingThreadSpeaker = "";
            _pendingSpeakerAt = DateTime.MinValue;
            _lastDialogueAt = DateTime.MinValue;
            _lastDialogueRaw = "";
            _lastDialogueText = "";
            _lastDialogueSpeaker = "";
        }

        private HookThreadItem AddOrGetThread(HookThreadEventArgs info)
        {
            if (_currentGame == null || info.Tp.processId != _currentGame.Pid) return null;
            if (_threadMap.TryGetValue(info.Key, out var existing)) return existing;
            var item = new HookThreadItem(info, OnThreadToggled);
            _threadMap[info.Key] = item;
            _threads.Add(item);

            string exeKey = _currentGame.ExeName.ToLowerInvariant();
            string sig = MakeSig(info);
            bool isSavedName = SharedWebViewEnv.Config.SavedNameHooksByExe.TryGetValue(exeKey, out var savedNames) && savedNames.Contains(sig);
            bool isSavedText = SharedWebViewEnv.Config.SavedHooksByExe.TryGetValue(exeKey, out var saved) && saved.Contains(sig);
            if (isSavedName || isSavedText)
            {
                item.RestoreState(isSavedText, isSavedName);
                _hook.SyncThread(item.Info, true);
            }
            UpdateStatusBar();
            return item;
        }

        private void RemoveThread(HookThreadEventArgs info)
        {
            if (_currentGame == null || info.Tp.processId != _currentGame.Pid) return;
            if (_threadMap.Remove(info.Key, out var item)) _threads.Remove(item);
            UpdateStatusBar();
        }

        private void HandleProcessDisconnected(uint pid)
        {
            if (_currentGame == null || _currentGame.Pid != pid) return;
            _threads.Clear();
            _threadMap.Clear();
            _currentGame = null;
            _attachedGameRecord = null;
            ResetSpeakerSyncState();
            SyncVoiceCaptureState();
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
            if (item == null) return;
            item.LatestText = text.Replace("\r", "").Replace("\n", " ");

            if (item.IsNameThread)
            {
                string name = TextScriptEngine.CleanSpeakerName(text);
                if (!string.IsNullOrWhiteSpace(name) && name.Length <= 32 &&
                    !name.Contains('「') && !name.Contains('」') &&
                    !name.Contains('『') && !name.Contains('』'))
                {
                    var now = DateTime.UtcNow;
                    bool isLateForPrevDialogue =
                        (now - _lastDialogueAt).TotalMilliseconds <= 350 &&
                        string.IsNullOrEmpty(_lastDialogueSpeaker) &&
                        LooksLikeSpokenLine(_lastDialogueText) &&
                        _history.Items.Count > 0 &&
                        _history.Items[0].Text == _lastDialogueText;

                    if (isLateForPrevDialogue)
                    {
                        _lastDialogueSpeaker = name;
                        _pendingThreadSpeaker = "";
                        _pendingSpeakerAt = DateTime.MinValue;
                        _history.UpdateLineInMemory(_history.Items[0].Id, name, _lastDialogueText);
                        _onPushHistoryLine?.Invoke(name, _lastDialogueText);
                        TbLiveFinal.Text = $"[{name}] {_lastDialogueText.Replace("\r", "").Replace("\n", " ")}";
                        return;
                    }

                    _pendingThreadSpeaker = name;
                    _pendingSpeakerAt = now;
                }
                return;
            }

            if (item.Selected)
            {
                string hint = (!string.IsNullOrEmpty(_pendingThreadSpeaker) && (DateTime.UtcNow - _pendingSpeakerAt).TotalSeconds < 20)
                    ? _pendingThreadSpeaker : "";
                bool isContinuation =
                    !string.IsNullOrEmpty(_lastDialogueRaw) &&
                    text.StartsWith(_lastDialogueRaw, StringComparison.Ordinal) &&
                    text.Length > _lastDialogueRaw.Length;
                if (string.IsNullOrEmpty(hint) && isContinuation && !string.IsNullOrEmpty(_lastDialogueSpeaker))
                    hint = _lastDialogueSpeaker;

                var res = _onHookText?.Invoke(text, info.HookName, info.HookCode, _attachedGameRecord, _currentGame?.Hwnd ?? 0, hint);
                TbLiveRaw.Text = item.LatestText;
                if (res.HasValue)
                {
                    _lastDialogueAt = DateTime.UtcNow;
                    _lastDialogueRaw = text;
                    _lastDialogueText = res.Value.text ?? "";
                    _lastDialogueSpeaker = res.Value.speaker ?? "";
                    _pendingThreadSpeaker = "";
                    _pendingSpeakerAt = DateTime.MinValue;
                    string sp = string.IsNullOrEmpty(res.Value.speaker) ? "" : $"[{res.Value.speaker}] ";
                    TbLiveFinal.Text = $"{sp}{res.Value.text.Replace("\r", "").Replace("\n", " ")}";
                    OnLineMatchedForVoice(text, res.Value.text, _attachedGameRecord?.Title ?? "");
                }
            }
        }

        private void AttachProcess(WindowProcessInfo proc, GameRecord explicitGame = null)
        {
            if (proc == null) return;
            if (_currentGame != null && _currentGame.Pid != proc.Pid)
                _hook.DetachAll();
            _currentGame = proc;
            _attachedGameRecord = explicitGame ?? EnsureGameRecordForExe(proc.ExePath, proc.ExeName, proc.Title);
            GameDb.UpdateLastPlayed(_attachedGameRecord.Id);
            _onGameBound?.Invoke(proc.Hwnd, _attachedGameRecord);
            _threads.Clear();
            _threadMap.Clear();
            ResetSpeakerSyncState();
            AppLog.Write($"正在附加 {proc.Display} ...");
            _hook.Attach(proc.Pid, proc.Is64Bit);
            SyncVoiceCaptureState();
            UpdateStatusBar();
        }

        private void AttachSelected() { if (ProcList.SelectedItem is WindowProcessInfo proc) AttachProcess(proc); }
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
            ResetSpeakerSyncState();
            SyncVoiceCaptureState();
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

        private static void CopyToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try { Clipboard.SetText(text); } catch { }
        }

        private void ProcList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Handled || Keyboard.Modifiers != ModifierKeys.Control || e.Key != Key.C) return;
            if (ProcList.SelectedItem is WindowProcessInfo proc)
            {
                e.Handled = true;
                CopyToClipboard(proc.Display);
            }
        }

        private void ProcCopyDisplay_Click(object sender, RoutedEventArgs e) { if (ProcList.SelectedItem is WindowProcessInfo p) CopyToClipboard(p.Display); }
        private void ProcCopyExeName_Click(object sender, RoutedEventArgs e) { if (ProcList.SelectedItem is WindowProcessInfo p) CopyToClipboard(p.ExeName); }
        private void ProcCopyExePath_Click(object sender, RoutedEventArgs e) { if (ProcList.SelectedItem is WindowProcessInfo p) CopyToClipboard(p.ExePath); }
        private void ProcCopyPid_Click(object sender, RoutedEventArgs e) { if (ProcList.SelectedItem is WindowProcessInfo p) CopyToClipboard(p.Pid.ToString()); }

        private void ThreadList_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Handled || e.OriginalSource is TextBox) return;
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C && ThreadList.SelectedItem is HookThreadItem item)
            {
                e.Handled = true;
                CopyToClipboard($"{item.HookName}\t{item.HookCode}\t{item.LatestText}");
            }
        }

        private void ThreadCopyCode_Click(object sender, RoutedEventArgs e) { if (ThreadList.SelectedItem is HookThreadItem t) CopyToClipboard(t.HookCode); }
        private void ThreadCopyName_Click(object sender, RoutedEventArgs e) { if (ThreadList.SelectedItem is HookThreadItem t) CopyToClipboard(t.HookName); }
        private void ThreadCopyText_Click(object sender, RoutedEventArgs e) { if (ThreadList.SelectedItem is HookThreadItem t) CopyToClipboard(t.LatestText); }
        private void ThreadCopyRow_Click(object sender, RoutedEventArgs e) { if (ThreadList.SelectedItem is HookThreadItem t) CopyToClipboard($"{t.HookName}\t{t.HookCode}\t{t.LatestText}"); }
    }
}
```

## LunaShell/WorkbenchWindow.Scripts.cs
```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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

        private void GameEditScript_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            var last = _getLastRaw?.Invoke();
            OpenScriptsPageWithRaw(_selectedGame, last?.raw ?? "", last?.hookCode ?? "", last?.hookName ?? "");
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
                    if (ScriptGameBox.Items[i] is GameRecord g && g.Id == game.Id) { ScriptGameBox.SelectedIndex = i; break; }
                }
            }
            if (!string.IsNullOrEmpty(raw)) TestRawBox.Text = raw;
            if (!string.IsNullOrEmpty(hookCode)) TestHookCodeBox.Text = hookCode;
            if (!string.IsNullOrEmpty(hookName)) TestHookNameBox.Text = hookName;
            ScriptTestRun_Click(this, null);
        }

        private bool _updatingScriptCombo;

        private static string FormatShortScriptPath(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return "";
            string baseDir = AppContext.BaseDirectory;
            return fullPath.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase)
                ? fullPath.Substring(baseDir.Length).TrimStart('\\', '/')
                : fullPath;
        }

        private void RefreshScriptGamesCombo()
        {
            if (ScriptGameBox == null) return;
            long prevId = (ScriptGameBox.SelectedItem as GameRecord)?.Id ?? (_attachedGameRecord?.Id ?? (_selectedGame?.Id ?? 0));
            var opts = new List<GameRecord> { new GameRecord { Id = 0, Title = "默认脚本 (default.js)" } };
            opts.AddRange(_games);
            _updatingScriptCombo = true;
            try
            {
                ScriptGameBox.ItemsSource = opts;
                ScriptGameBox.SelectedItem = opts.FirstOrDefault(x => x.Id == prevId) ?? opts[0];
            }
            finally
            {
                _updatingScriptCombo = false;
            }
            LoadSelectedScriptIntoEditor();
        }

        private GameRecord SelectedScriptGame() =>
            ScriptGameBox.SelectedItem is GameRecord g && g.Id > 0 ? g : null;

        private void LoadSelectedScriptIntoEditor()
        {
            var g = SelectedScriptGame();
            string path = TextScriptEngine.GetGameScriptPath(g, false);
            bool hasCustom = TextScriptEngine.HasGameCustomScript(g);
            if (g != null && !hasCustom)
            {
                string cand = TextScriptEngine.GetGameScriptCandidatePath(g);
                ScriptPathLabel.Text = $"{FormatShortScriptPath(cand)}（将与 default.js 串联执行，保存后创建）";
                ScriptPathLabel.ToolTip = cand;
                ScriptCodeBox.Text = TextScriptEngine.GameScriptTemplate;
                return;
            }
            ScriptPathLabel.Text = FormatShortScriptPath(path);
            ScriptPathLabel.ToolTip = path;
            try { ScriptCodeBox.Text = File.Exists(path) ? File.ReadAllText(path, new UTF8Encoding(false)) : TextScriptEngine.DefaultScriptContent; }
            catch { ScriptCodeBox.Text = TextScriptEngine.DefaultScriptContent; }
        }

        private void ScriptGameBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || _updatingScriptCombo) return;
            LoadSelectedScriptIntoEditor();
        }

        private void ScriptSave_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            string path = TextScriptEngine.GetGameScriptPath(g, g != null);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, ScriptCodeBox.Text ?? "", new UTF8Encoding(false));
                TextScriptEngine.InvalidateCache(path);
                ScriptPathLabel.Text = FormatShortScriptPath(path);
                ScriptPathLabel.ToolTip = path;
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
            var g = SelectedScriptGame();
            if (g != null)
            {
                if (MessageBox.Show($"确定清除「{g.Title}」的专属脚本并恢复继承 default.js 吗？", "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                string cand = TextScriptEngine.GetGameScriptCandidatePath(g);
                try { if (File.Exists(cand)) File.Delete(cand); } catch { }
                TextScriptEngine.InvalidateCache(cand);
                if (!string.IsNullOrEmpty(g.ScriptFile))
                {
                    g.ScriptFile = "";
                    GameDb.UpsertGame(g);
                }
                LoadSelectedScriptIntoEditor();
                ScriptTestRun_Click(this, null);
                return;
            }
            if (MessageBox.Show("确定将默认脚本 (default.js) 重置为内置模板吗？", "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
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
            var res = TextScriptSandbox.TestScript(
                ScriptCodeBox.Text ?? "", TestRawBox.Text ?? "",
                TestHookNameBox.Text ?? "", TestHookCodeBox.Text ?? "",
                SelectedScriptGame() ?? _attachedGameRecord, out string err);
            if (!string.IsNullOrEmpty(err))
            {
                TestStatusBadge.Text = $"脚本错误: {err}";
                TestStatusBadge.Foreground = (Brush)FindResource("JbDanger");
                TestSpeakerOut.Text = ""; TestTextOut.Text = "";
                return;
            }
            if (res.drop || string.IsNullOrWhiteSpace(res.text))
            {
                TestStatusBadge.Text = "结果: 已丢弃 (drop = true 或空文本，不会入库)";
                TestStatusBadge.Foreground = (Brush)FindResource("JbWarning");
                TestSpeakerOut.Text = res.speaker ?? ""; TestTextOut.Text = "";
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
            ScriptTestRun_Click(sender, e);
            if (!string.IsNullOrWhiteSpace(TestTextOut.Text))
                _onPushHistoryLine?.Invoke(TestSpeakerOut.Text, TestTextOut.Text);
        }

        private async void ScriptRewashDb_Click(object sender, RoutedEventArgs e)
        {
            var g = SelectedScriptGame();
            if (g == null) { MessageBox.Show("请先在左上角下拉框选择一个具体游戏。", "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information); return; }
            if (MessageBox.Show($"确定使用当前脚本重新清洗「{g.Title}」在 SQLite 数据库中的全部历史台词吗？\n(判定 drop=true 的噪声行将被删除，其余行的说话人与最终文本将被更新)",
                "LunaShell", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            ScriptSave_Click(sender, e);
            string code = ScriptCodeBox.Text ?? "";
            ScriptRewashDbBtn.IsEnabled = false;
            try
            {
                var (updated, dropped, err) = await System.Threading.Tasks.Task.Run(() => TextScriptSandbox.ReprocessGameLines(g, code));
                if (!string.IsNullOrEmpty(err)) { MessageBox.Show(err, "重洗失败", MessageBoxButton.OK, MessageBoxImage.Error); return; }
                _history.LoadFromDb();
                RefreshGamesList(g.Id);
                AppLog.Write($"已重洗「{g.Title}」台词库: 更新 {updated} 句, 过滤删除 {dropped} 句");
            }
            finally
            {
                ScriptRewashDbBtn.IsEnabled = true;
            }
        }
    }
}
```

## LunaShell/WorkbenchWindow.Settings.cs
```csharp
using System;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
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
                try
                {
                    var fontNames = Fonts.SystemFontFamilies
                        .Select(f => f.FamilyNames.Values.FirstOrDefault() ?? f.Source)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    foreach (var fn in fontNames) FontFamilyBox.Items.Add(fn);
                }
                catch (Exception ex)
                {
                    AppLog.Write($"[字体枚举警告] {ex.Message}");
                }
            }
            FontFamilyBox.Text = string.IsNullOrWhiteSpace(c.FontFamily) ? "Yu Gothic UI" : c.FontFamily;
            foreach (ComboBoxItem item in FontWeightBox.Items)
            {
                if (item.Tag?.ToString() == c.FontWeight.ToString()) { FontWeightBox.SelectedItem = item; break; }
            }
            if (FontWeightBox.SelectedItem == null && FontWeightBox.Items.Count > 3)
                FontWeightBox.SelectedIndex = 3;

            if (CoverHeightSlider != null)
                CoverHeightSlider.Value = Math.Clamp(c.GameCardHeight, 130, 360);
            FontSizeSlider.Value = Math.Clamp(c.FontSize, 16, 52);
            LineHeightSlider.Value = Math.Clamp(c.LineHeight, 1.0, 2.0);
            if (RubyScaleSlider != null)
                RubyScaleSlider.Value = Math.Clamp(c.RubyFontScale > 0 ? c.RubyFontScale : 0.42, 0.30, 0.65);
            StrokeSlider.Value = Math.Clamp(c.StrokeWidth, 0, 4);
            OpacitySlider.Value = Math.Clamp(Math.Round(c.BgOpacity * 100), 0, 100);
            MaxWidthSlider.Value = Math.Clamp(c.MaxWidth, 360, 1600);
            FlushDelaySlider.Value = Math.Clamp(c.FlushDelay, 10, 1000);
            TypewriterSpeedSlider.Value = Math.Clamp(c.TypewriterSpeedMs, 0, 80);

            TextColorBox.Text = string.IsNullOrWhiteSpace(c.TextColor) ? "#FFFFFF" : c.TextColor;
            StrokeColorBox.Text = string.IsNullOrWhiteSpace(c.StrokeColor) ? "#000000" : c.StrokeColor;
            SpeakerBgColorBox.Text = string.IsNullOrWhiteSpace(c.SpeakerBgColor) ? "#3574F0" : c.SpeakerBgColor;

            TextShadowBox.IsChecked = c.TextShadow;
            TopmostBox.IsChecked = c.Topmost;
            AutoHideBarBox.IsChecked = c.AutoHideToolbar;
            AutoMinBox.IsChecked = c.AutoMinimizeOnLookup;
            AutoWebSearchOnLookupBox.IsChecked = c.AutoWebSearchOnLookup;
            AutoExtractSpeakerBox.IsChecked = c.AutoExtractSpeaker;
            GlobalHotkeyBox.IsChecked = c.EnableGlobalHotkeys;
            ShowOnStartBox.IsChecked = c.ShowWorkbenchOnStart;
            TypewriterBox.IsChecked = c.TypewriterEnabled;
            TypewriterFadeBox.IsChecked = c.TypewriterFade;
            TypewriterIncBox.IsChecked = c.TypewriterIncremental;
            DbDedupBox.IsChecked = c.EnableDbDedup;
            SudachiEnabledBox.IsChecked = c.SudachiEnabled;
            OverlayClickLookupBox.IsChecked = c.OverlayClickLookup;
            OverlayWordSpacingBox.IsChecked = c.OverlayWordSpacing;
            OverlayShowFuriganaBox.IsChecked = c.OverlayShowFurigana;
            SudachiDictPathBox.Text = c.SudachiDictPath ?? "";
            UpdateSudachiStatusUI();
            AutoAttachBox.IsChecked = c.AutoAttachLaunchedGame;

            LeProcBox.Text = string.IsNullOrWhiteSpace(c.LeProcPath) ? GameLauncher.DetectLeProcPath() : c.LeProcPath;
            DefaultLeProfileBox.Text = c.DefaultLeProfile ?? "";
            DefaultLaunchTplBox.Text = c.DefaultLaunchTemplate ?? "";
            MagpiePathBox.Text = string.IsNullOrWhiteSpace(c.MagpiePath) ? MagpieInterop.DetectMagpiePath() : c.MagpiePath;
            MagpieHotkeyBox.Text = string.IsNullOrWhiteSpace(c.MagpieHotkey) ? "Win+Shift+A" : c.MagpieHotkey;
            MagpieKeepAboveBox.IsChecked = c.MagpieKeepOverlayAbove;
            AutoScaleMagpieBox.IsChecked = c.AutoScaleWithMagpie;
            MagpieRestoreBackBox.IsChecked = c.MagpieRestoreOnBack;

            CustomUrlBox.Text = c.CustomSearchUrl ?? "";
            if (BrowserEngineDefaultBox != null)
            {
                string bEng = string.IsNullOrWhiteSpace(c.BrowserSearchEngine) ? "google" : c.BrowserSearchEngine;
                foreach (ComboBoxItem item in BrowserEngineDefaultBox.Items)
                {
                    if (item.Tag?.ToString() == bEng) { BrowserEngineDefaultBox.SelectedItem = item; break; }
                }
            }
            if (WebBlockAdsAndAiBox != null)
                WebBlockAdsAndAiBox.IsChecked = c.WebBlockAdsAndAi;
            if (WebBlockedDomainsBox != null)
                WebBlockedDomainsBox.Text = c.WebBlockedDomains ?? "";
            if (WebViewDataDirBox != null)
                WebViewDataDirBox.Text = c.WebViewDataDir ?? "";
            ScriptEditorCmdBox.Text = c.ScriptEditorCmd ?? "";
            RefreshLeProfilePresets();

            foreach (ComboBoxItem item in CodepageBox.Items)
            {
                if (item.Tag?.ToString() == c.Codepage.ToString()) { CodepageBox.SelectedItem = item; break; }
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
                AttachHotkeyRecorder(b);
                if (b.Tag is string act)
                    b.Text = SharedWebViewEnv.GetHotkey(act);
            }
            AttachHotkeyRecorder(MagpieHotkeyBox);
            AttachHotkeyRecorder(ScreenshotSendBox);
            ScreenshotSendBox.Text = SharedWebViewEnv.Config.ScreenshotSendKey ?? "Win+Shift+S";
        }

        private void UpdateSettingLabels()
        {
            FontSizeVal.Text = $"{(int)FontSizeSlider.Value}px";
            LineHeightVal.Text = $"{LineHeightSlider.Value:0.00}";
            if (RubyScaleVal != null && RubyScaleSlider != null)
                RubyScaleVal.Text = $"{(int)Math.Round(RubyScaleSlider.Value * 100)}%";
            StrokeVal.Text = $"{StrokeSlider.Value:0.0}px";
            OpacityVal.Text = $"{(int)OpacitySlider.Value}%";
            MaxWidthVal.Text = $"{(int)MaxWidthSlider.Value}px";
            FlushDelayVal.Text = $"{(int)FlushDelaySlider.Value}ms";
            TypewriterSpeedVal.Text = $"{(int)TypewriterSpeedSlider.Value}ms";
        }
    }
}
```

## LunaShell/WorkbenchWindow.ToolSettings.cs
```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private void DetectMagpie_Click(object sender, RoutedEventArgs e)
        {
            string found = MagpieInterop.DetectMagpiePath();
            if (!string.IsNullOrEmpty(found))
            {
                MagpiePathBox.Text = found;
                SharedWebViewEnv.Config.MagpiePath = found;
                SharedWebViewEnv.SaveConfig();
                AppLog.Write($"已探测到 Magpie.exe: {found}");
            }
            else
                AppLog.Write("未自动探测到 Magpie.exe，请点浏览手动选择");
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

        private readonly HotkeyRecorder _hotkeyRecorder = new HotkeyRecorder();
        private readonly System.Collections.Generic.HashSet<TextBox> _boundHotkeyBoxes = new System.Collections.Generic.HashSet<TextBox>();

        private void AttachHotkeyRecorder(TextBox tb)
        {
            if (tb == null || !_boundHotkeyBoxes.Add(tb)) return;
            tb.GotKeyboardFocus += (s, _) =>
            {
                if (s is TextBox box)
                    _hotkeyRecorder.Start(box, CommitRecordedHotkey, ClearRecordedHotkey);
            };
            tb.LostKeyboardFocus += (_, __) => _hotkeyRecorder.Stop();
        }

        private void CommitRecordedHotkey(TextBox tb, string formatted)
        {
            if (ReferenceEquals(tb, MagpieHotkeyBox))
            {
                MagpieHotkeyBox.Text = formatted;
                SharedWebViewEnv.Config.MagpieHotkey = formatted;
                SharedWebViewEnv.SaveConfig();
            }
            else if (ReferenceEquals(tb, ScreenshotSendBox))
            {
                ScreenshotSendBox.Text = formatted;
                SharedWebViewEnv.Config.ScreenshotSendKey = formatted;
                SharedWebViewEnv.SaveConfig();
            }
            else if (tb.Tag is string action)
            {
                tb.Text = formatted;
                SharedWebViewEnv.Config.Hotkeys[action] = formatted;
                SharedWebViewEnv.SaveConfig();
                _onHotkeySettingChanged?.Invoke();
            }
        }

        private void ClearRecordedHotkey(TextBox tb)
        {
            if (ReferenceEquals(tb, MagpieHotkeyBox))
            {
                MagpieHotkeyBox.Text = "Win+Shift+A";
                SharedWebViewEnv.Config.MagpieHotkey = "Win+Shift+A";
                SharedWebViewEnv.SaveConfig();
            }
            else if (ReferenceEquals(tb, ScreenshotSendBox))
            {
                ScreenshotSendBox.Text = "Alt+Shift+S";
                SharedWebViewEnv.Config.ScreenshotSendKey = "Alt+Shift+S";
                SharedWebViewEnv.SaveConfig();
            }
            else if (tb.Tag is string action)
            {
                tb.Text = "";
                SharedWebViewEnv.Config.Hotkeys[action] = "";
                SharedWebViewEnv.SaveConfig();
                _onHotkeySettingChanged?.Invoke();
            }
        }

        private void MagpieHotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e) => e.Handled = true;

        private void SaveMagpie_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.MagpiePath = (MagpiePathBox.Text ?? "").Trim();
            c.MagpieHotkey = string.IsNullOrWhiteSpace(MagpieHotkeyBox.Text) ? "Win+Shift+A" : MagpieHotkeyBox.Text.Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存 Magpie 缩放配置");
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
                AppLog.Write("未自动探测到 LEProc.exe，请点浏览手动选择");
        }

        private void BrowseLe_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择 LEProc.exe", Filter = "LEProc.exe|LEProc.exe|可执行文件 (*.exe)|*.exe" };
            if (dlg.ShowDialog(this) == true) { LeProcBox.Text = dlg.FileName; RefreshLeProfilePresets(); }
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

        private void HotkeyBox_PreviewKeyDown(object sender, KeyEventArgs e) => e.Handled = true;
        private void SendKeyBox_PreviewKeyDown(object sender, KeyEventArgs e) => e.Handled = true;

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

        private void BrowserEngineDefaultBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (BrowserEngineDefaultBox.SelectedItem is ComboBoxItem item && item.Tag is string eng)
            {
                SharedWebViewEnv.Config.BrowserSearchEngine = eng;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private void SearchPreset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not string tpl) return;
            CustomUrlBox.Text = tpl;
            SharedWebViewEnv.Config.CustomSearchUrl = tpl;
            SharedWebViewEnv.Config.BrowserSearchEngine = "custom";
            SharedWebViewEnv.SaveConfig();
            RefreshSettingsUI();
            AppLog.Write($"已套用搜索引擎模板: {btn.Content}");
        }

        private void WebPurifyOptChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            SharedWebViewEnv.Config.WebBlockAdsAndAi = WebBlockAdsAndAiBox.IsChecked == true;
            SharedWebViewEnv.SaveConfig();
            WebBrowserWindow.SyncPurifyAll();
        }

        private void SaveWebBlockedDomains_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.WebBlockedDomains = WebBlockedDomainsBox.Text ?? "";
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存网页黑名单过滤域名");
        }

        private void ResetWebBlockedDomains_Click(object sender, RoutedEventArgs e)
        {
            WebBlockedDomainsBox.Text = WebContentFilter.DefaultBlockedDomains;
            SharedWebViewEnv.Config.WebBlockedDomains = WebContentFilter.DefaultBlockedDomains;
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已恢复默认网页屏蔽域名列表");
        }

        private void SaveScriptEditor_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.ScriptEditorCmd = (ScriptEditorCmdBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write("已保存外部文本脚本编辑器命令");
        }

        private void BrowseWebViewDataDir_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFolderDialog { Title = "选择共享 WebView2 数据目录" };
            if (dlg.ShowDialog(this) == true)
                WebViewDataDirBox.Text = dlg.FolderName;
        }

        private void SaveWebViewDataDir_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.WebViewDataDir = (WebViewDataDirBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            AppLog.Write($"已保存 WebView2 数据目录: {SharedWebViewEnv.UserDataFolder}（重启程序后生效）");
            MessageBox.Show($"已保存数据目录：\n{SharedWebViewEnv.UserDataFolder}\n\n请重启 LunaShell 生效（如需保留旧词典/密码，把原 webview_data 里的文件拷过去即可）。",
                "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private async void ClearWebViewCache_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                await SharedWebViewEnv.ClearDiskCacheAsync();
                AppLog.Write("已清理 WebView2 网页磁盘缓存（保留了 Yomitan 词典、Cookie 与已保存密码）");
                MessageBox.Show("已清理网页磁盘缓存（Yomitan 词典、登录状态与已记住密码均已保留）。",
                    "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[清理缓存失败] {ex.Message}");
            }
        }

        private void ResetPos_Click(object sender, RoutedEventArgs e) => _onResetPos?.Invoke();
        private void LoadYomitan_Click(object sender, RoutedEventArgs e) => _onLoadYomitan?.Invoke();
        private void ManageExtensions_Click(object sender, RoutedEventArgs e) => WebBrowserWindow.OpenExtensionsManager();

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

        private void OpenDir_Click(object sender, RoutedEventArgs e) =>
            Process.Start(new ProcessStartInfo("explorer.exe", AppContext.BaseDirectory) { UseShellExecute = true });

        public void UpdateSudachiStatusUI()
        {
            if (SudachiStatusText == null) return;
            SudachiStatusText.Text = JapaneseTokenizerService.StatusMessage;
        }

        private void BrowseSudachiDict_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "选择 Sudachi V1 词典文件 (system_core.dic)",
                Filter = "Sudachi 词典 (*.dic)|*.dic"
            };
            if (dlg.ShowDialog(this) != true) return;
            SudachiDictPathBox.Text = dlg.FileName;
            SharedWebViewEnv.Config.SudachiDictPath = dlg.FileName;
            SharedWebViewEnv.SaveConfig();
            JapaneseTokenizerService.ReloadInBackground(() => Dispatcher.BeginInvoke(UpdateSudachiStatusUI));
        }

        private void ReloadSudachiDict_Click(object sender, RoutedEventArgs e)
        {
            SharedWebViewEnv.Config.SudachiDictPath = (SudachiDictPathBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            JapaneseTokenizerService.ReloadInBackground(() => Dispatcher.BeginInvoke(UpdateSudachiStatusUI));
        }

        private void OpenLogDir_Click(object sender, RoutedEventArgs e)
        {
            string d = Path.Combine(AppContext.BaseDirectory, "logs");
            Directory.CreateDirectory(d);
            Process.Start(new ProcessStartInfo("explorer.exe", d) { UseShellExecute = true });
        }
    }
}
```

## LunaShell/WorkbenchWindow.Vndb.cs
```csharp
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private void GameOpenVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = !string.IsNullOrWhiteSpace(DetailVndbBox.Text) ? DetailVndbBox.Text : _selectedGame.VndbId;
            WebBrowserWindow.OpenUrl(VndbClient.BuildVndbUrl(input, _selectedGame.Title));
        }

        private void GameOpenVndbInternal_Click(object sender, RoutedEventArgs e) => GameOpenVndb_Click(sender, e);

        private void GameOpenVndbExternal_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string input = !string.IsNullOrWhiteSpace(DetailVndbBox.Text) ? DetailVndbBox.Text : _selectedGame.VndbId;
            string url = VndbClient.BuildVndbUrl(input, _selectedGame.Title);
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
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
            if (e.Key != Key.Enter) return;
            e.Handled = true;
            GameFetchVndbDirect_Click(sender, e);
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
                try { _selectedGame.CoverPath = await VndbClient.DownloadCoverAsync(entry.ImageUrl, entry.Id); }
                catch (Exception ex) { AppLog.Write($"[VNDB 封面下载失败] {ex.Message}"); }
            }
            GameDb.UpsertGame(_selectedGame);
            RefreshGamesList(_selectedGame.Id);
            AppLog.Write($"已从 VNDB 刮削: {_selectedGame.Title} ({entry.Id})");
        }

        private async void GameVndb_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            string initQ = !string.IsNullOrWhiteSpace(_selectedGame.VndbId) ? _selectedGame.VndbId : _selectedGame.Title;
            var dlg = new VndbSearchWindow(initQ) { Owner = this };
            if (dlg.ShowDialog() != true || dlg.SelectedEntry == null) return;
            await ApplyVndbEntryToSelectedGameAsync(dlg.SelectedEntry);
        }
    }
}
```

## LunaShell/WorkbenchWindow.Voice.cs
```csharp
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private readonly GameAudioCapture _voiceCapture = new GameAudioCapture();
        private readonly RealtimeBeepGuard _beepGuard = new RealtimeBeepGuard();
        private bool _beepGuardHooked;
        private FileSystemWatcher _voiceDirWatcher;
        private CancellationTokenSource _voiceCaptureCts;
        private string _pendingVoiceRestoredText = "";
        private string _pendingVoiceGameTitle = "";
        private DateTime _pendingVoiceAt = DateTime.MinValue;
        private string _lastOrigWav = "";
        private string _lastRepairedWav = "";

        private void LoadVoiceSettingsUI()
        {
            var c = SharedWebViewEnv.Config;
            string curPats = (c.VoiceTriggerPatterns ?? "").Trim();
            if (curPats.Contains("おち[〇○◯×x\\*＊■●]?んちん") ||
                curPats == "お?ち[ん〇○◯×x\\*＊■●]ちん\nお[〇○◯×x\\*＊■●]{1,3}ち?ん\nおち[〇○◯×x\\*＊■●]{1,2}ん\nochinchin")
            {
                c.VoiceTriggerPatterns = VoiceTriggerMatcher.DefaultPatterns;
                c.VoiceRestoreMap = VoiceTriggerMatcher.DefaultRestoreMap;
                SharedWebViewEnv.SaveConfig();
            }
            VoiceRepairEnableBox.IsChecked = c.VoiceRepairEnabled;
            VoiceAutoCapBox.IsChecked = c.VoiceAutoCaptureOnTrigger;
            VoiceAutoPlayBox.IsChecked = c.VoiceAutoPlayRepaired;
            VoiceWatchDirBox.Text = c.VoiceWatchDir ?? "";
            VoicePadSlider.Value = Math.Clamp(c.VoiceMaskPaddingMs, 0, 60);
            VoicePadVal.Text = $"{(int)VoicePadSlider.Value}ms";
            VoiceTriggersBox.Text = c.VoiceTriggerPatterns ?? "";
            VoiceRestoreMapBox.Text = c.VoiceRestoreMap ?? "";
            SyncVoiceCaptureState();
        }

        private void VoicePadSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (VoicePadVal != null) VoicePadVal.Text = $"{(int)VoicePadSlider.Value}ms";
            if (!_ready) return;
            SharedWebViewEnv.Config.VoiceMaskPaddingMs = (int)VoicePadSlider.Value;
            SharedWebViewEnv.SaveConfig();
        }

        private void VoiceOptChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.VoiceRepairEnabled = VoiceRepairEnableBox.IsChecked == true;
            c.VoiceAutoCaptureOnTrigger = VoiceAutoCapBox.IsChecked == true;
            c.VoiceAutoPlayRepaired = VoiceAutoPlayBox.IsChecked == true;
            SharedWebViewEnv.SaveConfig();
            SyncVoiceCaptureState();
        }

        private void SyncVoiceCaptureState()
        {
            var c = SharedWebViewEnv.Config;
            if (!_beepGuardHooked)
            {
                _beepGuardHooked = true;
                _voiceCapture.OnMonoChunk += (chunk, sr) =>
                {
                    if (SharedWebViewEnv.Config.VoiceRepairEnabled)
                        _beepGuard.ProcessChunk(chunk, sr);
                };
            }

            bool cableActive = _cable.IsRunning;
            _beepGuard.BindPid(cableActive ? 0 : (_currentGame?.Pid ?? 0));
            if (c.VoiceRepairEnabled && c.VoiceAutoCaptureOnTrigger && _currentGame != null && !cableActive)
                _voiceCapture.Start();
            else
                _voiceCapture.Stop();

            try { _voiceDirWatcher?.Dispose(); _voiceDirWatcher = null; } catch { }
            if (c.VoiceRepairEnabled && !string.IsNullOrWhiteSpace(c.VoiceWatchDir) && Directory.Exists(c.VoiceWatchDir))
            {
                _voiceDirWatcher = new FileSystemWatcher(c.VoiceWatchDir)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                FileSystemEventHandler onFile = (_, e) => OnWatchedVoiceFile(e.FullPath);
                _voiceDirWatcher.Created += onFile;
                _voiceDirWatcher.Changed += onFile;
            }
        }

        private void OnLineMatchedForVoice(string rawText, string finalText, string gameTitle)
        {
            if (!SharedWebViewEnv.Config.VoiceRepairEnabled) return;
            if (!VoiceTriggerMatcher.TryMatchAndRestore(rawText, finalText, out string restored)) return;

            bool cableActive = _cable.IsRunning;
            if (!cableActive)
            {
                _beepGuard.BindPid(_currentGame?.Pid ?? 0);
                _beepGuard.Arm(TimeSpan.FromSeconds(12), 1000f);
            }
            _cable.Arm(TimeSpan.FromSeconds(15));
            _pendingVoiceRestoredText = restored;
            _pendingVoiceGameTitle = gameTitle;
            _pendingVoiceAt = DateTime.UtcNow;
            VoiceStatusText.Text = cableActive
                ? $"命中关键词 -> VB-Cable 实时消哔已武装 (跳过重复回环重录): {restored}"
                : $"命中关键词 -> 已武装实时消哔护耳并抓取语音: {restored}";
            AppLog.Write($"[VoiceRepair] 命中文本门控: {restored}");

            if (!cableActive && SharedWebViewEnv.Config.VoiceAutoCaptureOnTrigger)
            {
                var prevCts = _voiceCaptureCts;
                var cts = new CancellationTokenSource();
                _voiceCaptureCts = cts;
                try { prevCts?.Cancel(); } catch { }
                var ct = cts.Token;
                _ = Task.Run(async () =>
                {
                    try
                    {
                        var (samples, sr) = await _voiceCapture.CaptureTriggeredUtteranceAsync(ct);
                        if (ct.IsCancellationRequested) return;
                        if (samples.Length == 0)
                        {
                            string diag = _voiceCapture.LastDiagnostic;
                            _ = Dispatcher.BeginInvoke(() => VoiceStatusText.Text = $"命中「{restored}」，但未捕获到语音信号 ({diag})");
                            return;
                        }
                        await RunVoiceRepairSamplesAsync(samples, sr, restored, gameTitle);
                    }
                    catch (OperationCanceledException) { }
                    catch (Exception ex)
                    {
                        AppLog.Write($"[VoiceRepair] 捕获处理失败: {ex.Message}");
                    }
                    finally
                    {
                        cts.Dispose();
                    }
                });
            }
        }

        private void OnWatchedVoiceFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".wav" && ext != ".ogg" && ext != ".mp3") return;
            if ((DateTime.UtcNow - _pendingVoiceAt).TotalSeconds > 4.0 || string.IsNullOrEmpty(_pendingVoiceRestoredText))
                return;

            string text = _pendingVoiceRestoredText;
            string title = _pendingVoiceGameTitle;
            _pendingVoiceAt = DateTime.MinValue;
            _ = Task.Run(async () =>
            {
                await Task.Delay(120);
                try
                {
                    var (mono, sr) = BleepDetector.LoadMonoSamples(path);
                    await RunVoiceRepairSamplesAsync(mono, sr, text, title);
                }
                catch (Exception ex) { AppLog.Write($"[VoiceRepair] 读取语音文件失败: {ex.Message}"); }
            });
        }

        private async Task RunVoiceRepairSamplesAsync(float[] mono, int sr, string restoredText, string gameTitle)
        {
            var res = await VoiceUnbleepPipeline.ProcessAsync(mono, sr, restoredText, gameTitle);
            await Dispatcher.BeginInvoke(() =>
            {
                string spanDesc = res.Spans.Count == 0
                    ? "0 处"
                    : string.Join(", ", res.Spans.Select(s => $"{s.StartMs:0}~{s.EndMs:0}ms({(s.IsPureMute ? "静音" : $"{s.DominantFreqHz:0}Hz")})"));
                string diagSuffix = string.IsNullOrEmpty(res.Diagnostics) ? "" : $"\n{res.Diagnostics}";
                VoiceStatusText.Text = $"[{res.Method}] {res.Message} | 区间: {spanDesc}{diagSuffix}";
                if (!string.IsNullOrEmpty(res.OriginalWavPath)) _lastOrigWav = res.OriginalWavPath;
                if (res.Success && !string.IsNullOrEmpty(res.OutputWavPath))
                {
                    _lastRepairedWav = res.OutputWavPath;
                    VoiceLastOutBox.Text = res.OutputWavPath;
                    if (SharedWebViewEnv.Config.VoiceAutoPlayRepaired)
                        AudioSplicer.PlayWavAsync(res.OutputWavPath);
                }
            });
        }

        private void VoiceSave_Click(object sender, RoutedEventArgs e)
        {
            var c = SharedWebViewEnv.Config;
            c.VoiceRepairEnabled = VoiceRepairEnableBox.IsChecked == true;
            c.VoiceAutoCaptureOnTrigger = VoiceAutoCapBox.IsChecked == true;
            c.VoiceAutoPlayRepaired = VoiceAutoPlayBox.IsChecked == true;
            c.VoiceWatchDir = (VoiceWatchDirBox.Text ?? "").Trim();
            c.VoiceMaskPaddingMs = (int)VoicePadSlider.Value;
            c.VoiceTriggerPatterns = VoiceTriggersBox.Text ?? "";
            c.VoiceRestoreMap = VoiceRestoreMapBox.Text ?? "";
            VoicePadVal.Text = $"{c.VoiceMaskPaddingMs}ms";
            SharedWebViewEnv.SaveConfig();
            SyncVoiceCaptureState();
            AppLog.Write("已保存语音修复配置");
        }

        private async void VoicePickTestFile_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog { Title = "选择带哔声/消音的语音文件", Filter = "音频文件 (*.wav;*.ogg;*.mp3)|*.wav;*.ogg;*.mp3" };
            if (dlg.ShowDialog(this) != true) return;
            string sampleText = string.IsNullOrWhiteSpace(VoiceTestTextBox.Text) ? "おち〇ちん" : VoiceTestTextBox.Text;
            if (!VoiceTriggerMatcher.TryMatchAndRestore(sampleText, sampleText, out string restored))
            {
                VoiceStatusText.Text = $"测试文本「{sampleText}」未命中触发词门控，已跳过";
                return;
            }
            try
            {
                var (mono, sr) = BleepDetector.LoadMonoSamples(dlg.FileName);
                await RunVoiceRepairSamplesAsync(mono, sr, restored, _attachedGameRecord?.Title ?? "manual_test");
            }
            catch (Exception ex)
            {
                VoiceStatusText.Text = $"读取或处理音频失败: {ex.Message}";
                AppLog.Write($"[VoiceRepair] 手动测试失败: {ex.Message}");
            }
        }

        private void VoicePlayOrig_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_lastOrigWav) && File.Exists(_lastOrigWav)) AudioSplicer.PlayWavAsync(_lastOrigWav);
        }

        private void VoicePlayLast_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_lastRepairedWav) && File.Exists(_lastRepairedWav)) AudioSplicer.PlayWavAsync(_lastRepairedWav);
        }

        private void VoiceOpenOutDir_Click(object sender, RoutedEventArgs e)
        {
            Directory.CreateDirectory(VoiceUnbleepPipeline.OutputDir);
            Process.Start(new ProcessStartInfo("explorer.exe", VoiceUnbleepPipeline.OutputDir) { UseShellExecute = true });
        }

        private void VoiceOpenBankDir_Click(object sender, RoutedEventArgs e)
        {
            Directory.CreateDirectory(NasalInpainter.WordBankDir);
            Process.Start(new ProcessStartInfo("explorer.exe", NasalInpainter.WordBankDir) { UseShellExecute = true });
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
                        <Button x:Name="NavVoice" Content="🎙" Style="{StaticResource JbStripBtn}" Click="Nav_Click" Tag="voice" ToolTip="语音消哔修复 (Ctrl+5)" />
                        <Button Content="📖" Style="{StaticResource JbStripBtn}" Click="OpenDict_Click" ToolTip="打开零AI分屏查词浏览器" />
                    </StackPanel>
                </DockPanel>

                <!-- Page 0: Game Manager (Cover Gallery + Toggleable Detail Drawer) -->
                <Grid x:Name="PageGames" Grid.Column="1" Margin="10">
                    <Grid.RowDefinitions>
                        <RowDefinition Height="Auto" />
                        <RowDefinition Height="*" />
                    </Grid.RowDefinitions>

                    <!-- Compact Top Toolbar -->
                    <DockPanel Grid.Row="0" Margin="0,0,0,10">
                        <StackPanel DockPanel.Dock="Left" Orientation="Horizontal">
                            <Button Content="+ 添加 EXE" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,6,0" Click="GameAddExe_Click" />
                            <Button Content="从进程导入" Style="{StaticResource JbBtn}" Margin="0,0,6,0" Click="GameImportProc_Click" />
                        </StackPanel>
                        <StackPanel DockPanel.Dock="Right" Orientation="Horizontal">
                            <StackPanel Orientation="Horizontal" VerticalAlignment="Center" Margin="8,0,4,0" ToolTip="自动排列时的全局封面高度（也可拖动单张封面右下角自由调整）">
                                <TextBlock Text="封面" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" VerticalAlignment="Center" Margin="0,0,4,0" />
                                <Slider x:Name="CoverHeightSlider" Style="{StaticResource JbSlider}" Width="82" Minimum="130" Maximum="360" TickFrequency="5" IsSnapToTickEnabled="True" ValueChanged="CoverHeightSlider_ValueChanged" />
                            </StackPanel>
                            <StackPanel x:Name="GameQuickBar" Orientation="Horizontal">
                                <Button Content="▶ 启动并 Hook" Style="{StaticResource JbPrimaryBtn}" Margin="6,0,6,0" Click="GameLaunch_Click" />
                                <Button Content="VNDB 刮削" Style="{StaticResource JbBtn}" Margin="0,0,6,0" Click="GameVndb_Click" />
                                <Button x:Name="GameToggleDetailBtn" Content="⚙ 属性/配置" Style="{StaticResource JbBtn}" Click="GameToggleDetail_Click" />
                            </StackPanel>
                        </StackPanel>
                        <Grid Margin="4,0,0,0">
                            <TextBox x:Name="GamesSearchBox" Style="{StaticResource JbTextBox}"
                                     TextChanged="GamesSearchBox_TextChanged" ToolTip="搜索游戏库（支持直接拖拽 .exe / .lnk 到下方封面墙入库）" />
                            <TextBlock x:Name="GamesSearchHint" Text="搜索游戏名称、开发商 / 拖入 .exe 或 .lnk 入库..."
                                       IsHitTestVisible="False" Foreground="{StaticResource JbTextMuted}" FontSize="12"
                                       VerticalAlignment="Center" Margin="10,0,0,0" />
                        </Grid>
                    </DockPanel>

                    <!-- Main Body: Cover Wall + Collapsible Detail Drawer -->
                    <Grid Grid.Row="1">
                        <Grid.ColumnDefinitions>
                            <ColumnDefinition Width="*" />
                            <ColumnDefinition x:Name="DetailDrawerCol" Width="0" />
                        </Grid.ColumnDefinitions>

                        <Border Grid.Column="0" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="8" Padding="8">
                            <ListBox x:Name="GamesList" Background="Transparent" BorderThickness="0"
                                     ScrollViewer.HorizontalScrollBarVisibility="Disabled"
                                     AllowDrop="True" DragOver="GamesList_DragOver" Drop="GamesList_Drop"
                                     SelectionChanged="GamesList_SelectionChanged"
                                     MouseDoubleClick="GamesList_MouseDoubleClick">
                                <ListBox.ItemsPanel>
                                    <ItemsPanelTemplate>
                                        <WrapPanel IsItemsHost="True" />
                                    </ItemsPanelTemplate>
                                </ListBox.ItemsPanel>
                                <ListBox.ContextMenu>
                                    <ContextMenu Background="{StaticResource JbBgPanel}" Foreground="{StaticResource JbText}" BorderBrush="{StaticResource JbBorder}">
                                        <MenuItem Header="▶ 启动并 Hook" Click="GameLaunch_Click" />
                                        <MenuItem Header="VNDB 刮削" Click="GameVndb_Click" />
                                        <MenuItem Header="打开 VNDB 主页" Click="GameOpenVndb_Click" />
                                        <Separator />
                                        <MenuItem Header="⚙ 属性 / 配置" Click="GameToggleDetail_Click" />
                                        <MenuItem Header="重置卡片为自适应尺寸" Click="GameResetCardSize_Click" />
                                        <MenuItem Header="编辑裸文本脚本" Click="GameEditScript_Click" />
                                        <MenuItem Header="查看台词库" Click="GameViewLines_Click" />
                                        <MenuItem Header="打开游戏目录" Click="GameOpenFolder_Click" />
                                        <Separator />
                                        <MenuItem Header="删除" Click="GameDelete_Click" />
                                    </ContextMenu>
                                </ListBox.ContextMenu>
                                <ListBox.ItemContainerStyle>
                                    <Style TargetType="ListBoxItem">
                                        <Setter Property="Margin" Value="6" />
                                        <Setter Property="Padding" Value="0" />
                                        <Setter Property="VerticalAlignment" Value="Top" />
                                        <Setter Property="Cursor" Value="Hand" />
                                        <Setter Property="Template">
                                            <Setter.Value>
                                                <ControlTemplate TargetType="ListBoxItem">
                                                    <Border x:Name="card" Width="{Binding EffectiveCoverWidth}" Background="#232529" BorderBrush="#2E3036"
                                                            BorderThickness="1.5" CornerRadius="8" ClipToBounds="True">
                                                        <ContentPresenter />
                                                    </Border>
                                                    <ControlTemplate.Triggers>
                                                        <Trigger Property="IsMouseOver" Value="True">
                                                            <Setter TargetName="card" Property="Background" Value="#2A2D34" />
                                                            <Setter TargetName="card" Property="BorderBrush" Value="#545A66" />
                                                        </Trigger>
                                                        <Trigger Property="IsSelected" Value="True">
                                                            <Setter TargetName="card" Property="Background" Value="#243350" />
                                                            <Setter TargetName="card" Property="BorderBrush" Value="{StaticResource JbAccent}" />
                                                        </Trigger>
                                                    </ControlTemplate.Triggers>
                                                </ControlTemplate>
                                            </Setter.Value>
                                        </Setter>
                                    </Style>
                                </ListBox.ItemContainerStyle>
                                <ListBox.ItemTemplate>
                                    <DataTemplate>
                                        <Grid>
                                            <StackPanel>
                                                <Grid Height="{Binding EffectiveCoverHeight}" Background="#191A1E" ClipToBounds="True">
                                                    <TextBlock Text="🎮" FontSize="34" Opacity="0.22" HorizontalAlignment="Center" VerticalAlignment="Center" />
                                                    <Image Source="{Binding CoverImage}" Stretch="UniformToFill" RenderOptions.BitmapScalingMode="HighQuality" />
                                                    <Border HorizontalAlignment="Right" VerticalAlignment="Top" Margin="6"
                                                            Background="#CC1E1F22" BorderBrush="#44FFFFFF" BorderThickness="1" CornerRadius="4" Padding="5,1.5">
                                                        <TextBlock Text="{Binding LaunchBadge}" FontSize="10" Foreground="#E6E8EC" />
                                                    </Border>
                                                </Grid>
                                                <StackPanel Margin="9,7,18,8">
                                                    <TextBlock Text="{Binding Title}" Foreground="{StaticResource JbText}" FontWeight="SemiBold"
                                                               FontSize="12.5" TextTrimming="CharacterEllipsis" ToolTip="{Binding Title}" />
                                                    <TextBlock Text="{Binding MetaLine}" Foreground="{StaticResource JbTextMuted}"
                                                               FontSize="10.5" TextTrimming="CharacterEllipsis" Margin="0,2,0,0" />
                                                </StackPanel>
                                            </StackPanel>
                                            <Thumb HorizontalAlignment="Right" VerticalAlignment="Bottom" Width="22" Height="22" Margin="0"
                                                   Cursor="SizeNWSE" ToolTip="拖拽等比缩放封面（按住 Shift 自由拉伸，右键重置自适应）"
                                                   DragStarted="CardResizeThumb_DragStarted"
                                                   DragDelta="CardResizeThumb_DragDelta"
                                                   DragCompleted="CardResizeThumb_DragCompleted">
                                                <Thumb.Template>
                                                    <ControlTemplate TargetType="Thumb">
                                                        <Border x:Name="grip" Background="Transparent" CornerRadius="0,0,7,0">
                                                            <Path Data="M 8,18 L 18,8 M 13,18 L 18,13" Stroke="#7B808A" StrokeThickness="1.5" StrokeStartLineCap="Round" StrokeEndLineCap="Round" />
                                                        </Border>
                                                        <ControlTemplate.Triggers>
                                                            <Trigger Property="IsMouseOver" Value="True">
                                                                <Setter TargetName="grip" Property="Background" Value="#333574F0" />
                                                            </Trigger>
                                                        </ControlTemplate.Triggers>
                                                    </ControlTemplate>
                                                </Thumb.Template>
                                            </Thumb>
                                        </Grid>
                                    </DataTemplate>
                                </ListBox.ItemTemplate>
                            </ListBox>
                        </Border>

                        <!-- Collapsible Right Property Drawer -->
                        <Border x:Name="GameDetailDrawer" Grid.Column="1" Margin="10,0,0,0" Visibility="Collapsed"
                                Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="8" Padding="14">
                            <DockPanel>
                                <DockPanel DockPanel.Dock="Top" Margin="0,0,0,10">
                                    <Button DockPanel.Dock="Right" Content="✕" Style="{StaticResource JbIconBtn}" Click="CloseDetailDrawer_Click" ToolTip="收起属性面板" />
                                    <TextBlock Text="游戏属性与配置" FontSize="13.5" FontWeight="SemiBold" VerticalAlignment="Center" />
                                </DockPanel>
                                <ScrollViewer VerticalScrollBarVisibility="Auto">
                                    <StackPanel x:Name="GameDetailPanel">
                                        <DockPanel Margin="0,0,0,12">
                                            <Border DockPanel.Dock="Left" Width="88" Height="124" CornerRadius="6" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" Margin="0,0,12,0" ClipToBounds="True">
                                                <Image x:Name="DetailCoverImg" Stretch="UniformToFill" RenderOptions.BitmapScalingMode="HighQuality" />
                                            </Border>
                                            <StackPanel>
                                                <TextBlock x:Name="DetailHeaderTitle" Text="请选择或添加一个游戏" FontSize="15" FontWeight="Bold" TextWrapping="Wrap" />
                                                <TextBlock x:Name="DetailHeaderMeta" Text="" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" Margin="0,3,0,4" TextWrapping="Wrap" />
                                                <Button x:Name="DetailVndbLinkBtn" Background="Transparent" BorderThickness="0" Padding="0" Margin="0,0,0,6"
                                                        HorizontalAlignment="Left" Cursor="Hand" Visibility="Collapsed" Click="GameOpenVndb_Click"
                                                        ToolTip="点击在内置浏览器中打开 VNDB 页面">
                                                    <TextBlock x:Name="DetailVndbLinkText" Foreground="{StaticResource JbAccentHover}" TextDecorations="Underline" FontSize="11" TextTrimming="CharacterEllipsis" />
                                                </Button>
                                                <WrapPanel>
                                                    <Button Content="选封面..." Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,6,4" Click="GamePickCover_Click" />
                                                    <Button Content="打开目录" Style="{StaticResource JbBtn}" Padding="8,3" Margin="0,0,0,4" Click="GameOpenFolder_Click" />
                                                </WrapPanel>
                                            </StackPanel>
                                        </DockPanel>
                                        <TextBlock x:Name="DetailDescText" Text="" Foreground="#B4B8C0" FontSize="11" TextWrapping="Wrap" MaxHeight="52" TextTrimming="CharacterEllipsis" Margin="0,0,0,10" />
                                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,10" />

                                        <DockPanel Margin="0,0,0,7"><TextBlock Text="游戏标题" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" /><TextBox x:Name="DetailTitleBox" Style="{StaticResource JbTextBox}" /></DockPanel>
                                        <DockPanel Margin="0,0,0,7"><TextBlock Text="原名 / 别名" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" /><TextBox x:Name="DetailAltTitleBox" Style="{StaticResource JbTextBox}" /></DockPanel>
                                        <DockPanel Margin="0,0,0,7">
                                            <TextBlock Text="EXE 路径" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" />
                                            <Button DockPanel.Dock="Right" Content="浏览" Style="{StaticResource JbBtn}" Padding="8,4" Margin="6,0,0,0" Click="GameBrowseExe_Click" />
                                            <TextBox x:Name="DetailExeBox" Style="{StaticResource JbTextBox}" />
                                        </DockPanel>
                                        <DockPanel Margin="0,0,0,7">
                                            <TextBlock Text="VNDB / 链接" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" />
                                            <Button DockPanel.Dock="Right" Content="外部" Style="{StaticResource JbBtn}" Padding="7,4" Margin="4,0,0,0" Click="GameOpenVndbExternal_Click" ToolTip="在系统默认浏览器中打开 VNDB" />
                                            <Button DockPanel.Dock="Right" Content="刮削" Style="{StaticResource JbBtn}" Padding="7,4" Margin="4,0,0,0" Click="GameFetchVndbDirect_Click" ToolTip="按输入链接直接拉取元数据与封面" />
                                            <TextBox x:Name="DetailVndbBox" Style="{StaticResource JbTextBox}" KeyDown="DetailVndbBox_KeyDown" />
                                        </DockPanel>
                                        <DockPanel Margin="0,0,0,7">
                                            <TextBlock Text="开发商 / 发售" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" />
                                            <Grid>
                                                <Grid.ColumnDefinitions><ColumnDefinition Width="*" /><ColumnDefinition Width="6" /><ColumnDefinition Width="105" /></Grid.ColumnDefinitions>
                                                <TextBox x:Name="DetailDevBox" Grid.Column="0" Style="{StaticResource JbTextBox}" />
                                                <TextBox x:Name="DetailRelBox" Grid.Column="2" Style="{StaticResource JbTextBox}" />
                                            </Grid>
                                        </DockPanel>
                                        <DockPanel Margin="0,0,0,7"><TextBlock Text="启动参数" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" /><TextBox x:Name="DetailArgsBox" Style="{StaticResource JbTextBox}" /></DockPanel>
                                        <DockPanel Margin="0,0,0,7"><TextBlock Text="转区选项" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" /><CheckBox x:Name="DetailUseLeBox" Style="{StaticResource JbCheckBox}" Content="使用 Locale Emulator 启动" /></DockPanel>
                                        <DockPanel Margin="0,0,0,7">
                                            <TextBlock Text="LE Profile" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" />
                                            <ComboBox x:Name="DetailLePresetBox" DockPanel.Dock="Right" Style="{StaticResource JbComboBox}" Width="125" Margin="6,0,0,0" DisplayMemberPath="Name" SelectionChanged="DetailLePresetBox_SelectionChanged" />
                                            <TextBox x:Name="DetailLeProfileBox" Style="{StaticResource JbTextBox}" />
                                        </DockPanel>
                                        <DockPanel Margin="0,0,0,7"><TextBlock Text="自定义命令" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" /><TextBox x:Name="DetailCustomCmdBox" Style="{StaticResource JbTextBox}" /></DockPanel>
                                        <DockPanel Margin="0,0,0,7">
                                            <TextBlock Text="卡片宽/高" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" />
                                            <Button DockPanel.Dock="Right" Content="自动" Style="{StaticResource JbBtn}" Padding="8,4" Margin="6,0,0,0" Click="GameResetCardSize_Click" ToolTip="重置为按原图比例自动编排" />
                                            <Grid>
                                                <Grid.ColumnDefinitions><ColumnDefinition Width="*" /><ColumnDefinition Width="6" /><ColumnDefinition Width="*" /></Grid.ColumnDefinitions>
                                                <TextBox x:Name="DetailCardWidthBox" Grid.Column="0" Style="{StaticResource JbTextBox}" ToolTip="宽 (0=自动)" />
                                                <TextBox x:Name="DetailCardHeightBox" Grid.Column="2" Style="{StaticResource JbTextBox}" ToolTip="高 (0=自动)" />
                                            </Grid>
                                        </DockPanel>
                                        <DockPanel Margin="0,0,0,12">
                                            <TextBlock Text="专属脚本" Width="96" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="12" />
                                            <Button DockPanel.Dock="Right" Content="编辑" Style="{StaticResource JbBtn}" Padding="10,4" Margin="6,0,0,0" Click="GameEditScript_Click" ToolTip="打开本游戏专属文本处理脚本（保存后独立于 default.js）" />
                                            <TextBox x:Name="DetailScriptBox" Style="{StaticResource JbTextBox}" IsReadOnly="True" Opacity="0.85" />
                                        </DockPanel>
                                        <Button Content="保存游戏配置" Style="{StaticResource JbPrimaryBtn}" HorizontalAlignment="Left" Padding="14,6" Click="GameSave_Click" />
                                    </StackPanel>
                                </ScrollViewer>
                            </DockPanel>
                        </Border>
                    </Grid>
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
                                     DisplayMemberPath="Display" MouseDoubleClick="ProcList_MouseDoubleClick"
                                     KeyDown="ProcList_KeyDown">
                                <ListBox.ContextMenu>
                                    <ContextMenu Background="{StaticResource JbBgPanel}" Foreground="{StaticResource JbText}" BorderBrush="{StaticResource JbBorder}">
                                        <MenuItem Header="附加选中进程" Click="AttachProc_Click" />
                                        <Separator />
                                        <MenuItem Header="复制进程信息 (Ctrl+C)" Click="ProcCopyDisplay_Click" />
                                        <MenuItem Header="复制进程名" Click="ProcCopyExeName_Click" />
                                        <MenuItem Header="复制 EXE 路径" Click="ProcCopyExePath_Click" />
                                        <MenuItem Header="复制 PID" Click="ProcCopyPid_Click" />
                                    </ContextMenu>
                                </ListBox.ContextMenu>
                            </ListBox>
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
                            <ListView x:Name="ThreadList" Background="Transparent" BorderThickness="0"
                                      ItemContainerStyle="{StaticResource JbListViewItem}"
                                      KeyDown="ThreadList_KeyDown">
                                <ListView.ContextMenu>
                                    <ContextMenu Background="{StaticResource JbBgPanel}" Foreground="{StaticResource JbText}" BorderBrush="{StaticResource JbBorder}">
                                        <MenuItem Header="复制 Hook 代码" Click="ThreadCopyCode_Click" />
                                        <MenuItem Header="复制 Hook 名称" Click="ThreadCopyName_Click" />
                                        <MenuItem Header="复制最新裸文本" Click="ThreadCopyText_Click" />
                                        <Separator />
                                        <MenuItem Header="复制整行信息 (Ctrl+C)" Click="ThreadCopyRow_Click" />
                                    </ContextMenu>
                                </ListView.ContextMenu>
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
                                        <GridViewColumn Header="HOOK" Width="100">
                                            <GridViewColumn.CellTemplate>
                                                <DataTemplate>
                                                    <TextBox Style="{StaticResource JbReadOnlyText}" Text="{Binding HookName, Mode=OneWay}" ToolTip="{Binding HookName}" />
                                                </DataTemplate>
                                            </GridViewColumn.CellTemplate>
                                        </GridViewColumn>
                                        <GridViewColumn Header="代码" Width="105">
                                            <GridViewColumn.CellTemplate>
                                                <DataTemplate>
                                                    <TextBox Style="{StaticResource JbReadOnlyText}" Text="{Binding HookCode, Mode=OneWay}" ToolTip="{Binding HookCode}" />
                                                </DataTemplate>
                                            </GridViewColumn.CellTemplate>
                                        </GridViewColumn>
                                        <GridViewColumn Header="最新裸文本" Width="340">
                                            <GridViewColumn.CellTemplate>
                                                <DataTemplate>
                                                    <TextBox Style="{StaticResource JbReadOnlyText}" Text="{Binding LatestText, Mode=OneWay}" ToolTip="{Binding LatestText}" />
                                                </DataTemplate>
                                            </GridViewColumn.CellTemplate>
                                        </GridViewColumn>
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
                                    <DockPanel>
                                        <TextBlock DockPanel.Dock="Left" Text="最新裸文本: " Foreground="{StaticResource JbTextMuted}" FontSize="11" VerticalAlignment="Center" />
                                        <TextBox x:Name="TbLiveRaw" Style="{StaticResource JbReadOnlyText}" Text="-" Foreground="#A5ABB6" FontSize="11" ToolTip="{Binding Text, RelativeSource={RelativeSource Self}}" />
                                    </DockPanel>
                                    <DockPanel Margin="0,2,0,0">
                                        <TextBlock DockPanel.Dock="Left" Text="入库最终句: " Foreground="{StaticResource JbAccent}" FontSize="11.5" FontWeight="SemiBold" VerticalAlignment="Center" />
                                        <TextBox x:Name="TbLiveFinal" Style="{StaticResource JbReadOnlyText}" Text="-" Foreground="{StaticResource JbText}" FontSize="11.5" ToolTip="{Binding Text, RelativeSource={RelativeSource Self}}" />
                                    </DockPanel>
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
                            <Button x:Name="HistDedupBtn" Content="去重清洗" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="HistDedup_Click" ToolTip="基于已存数据库检测并清理历史窗口回放与多句合并重复行" />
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
                                <Button DockPanel.Dock="Right" Content="删除" Style="{StaticResource JbDangerBtn}" Padding="8,3" Margin="6,0,0,0" Click="HistDelete_Click" ToolTip="删除当前选中的单条台词" />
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
                            <Button x:Name="ScriptRewashDbBtn" Content="重洗该游戏数据库" Style="{StaticResource JbBtn}" Margin="0,0,6,0" Click="ScriptRewashDb_Click" ToolTip="按当前脚本重新清洗该游戏在 SQLite 中已保存的全部裸文本并更新最终台词" />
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

                <!-- Page 5: Voice Unbleep -->
                <ScrollViewer x:Name="PageVoice" Grid.Column="1" Visibility="Collapsed" Padding="24,18">
                    <StackPanel MaxWidth="740" HorizontalAlignment="Left">
                        <TextBlock Text="语音消哔 / 消音局部修复（关键词门控触发）" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,6" />
                        <TextBlock Text="纯 C# 零依赖即时修复：叠加型直接陷波；缺「ん」用原声优基频周期延拓+鼻腔低通塑形；整词消音可放 WAV 进样本库自动贴回。"
                                   Foreground="{StaticResource JbTextMuted}" FontSize="12" Margin="0,0,0,12" />

                        <Border Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbAccent}" BorderThickness="1" CornerRadius="8" Padding="12" Margin="0,0,0,14">
                            <StackPanel>
                                <DockPanel Margin="0,0,0,6">
                                    <Button x:Name="CableToggleBtn" DockPanel.Dock="Right" Content="▶ 启动实时直通 (0ms漏哔)" Style="{StaticResource JbPrimaryBtn}" Padding="10,4" Click="CableToggle_Click" />
                                    <Button DockPanel.Dock="Right" Content="↻" Style="{StaticResource JbIconBtn}" Margin="0,0,6,0" Click="CableRefreshDevices_Click" ToolTip="刷新音频设备列表" />
                                    <TextBlock Text="VB-Cable 实时 0ms 消哔并替换「ん」直通（推荐）" FontWeight="SemiBold" FontSize="13" VerticalAlignment="Center" />
                                </DockPanel>
                                <TextBlock Text="在 Windows 声音设置「应用音量和设备首选项」把游戏输出设为 CABLE Input，此处输入选 CABLE Output、输出选真实耳机即可同步实时听见修复。"
                                           Foreground="{StaticResource JbTextMuted}" FontSize="11.5" TextWrapping="Wrap" Margin="0,0,0,8" />
                                <Grid Margin="0,0,0,6">
                                    <Grid.ColumnDefinitions>
                                        <ColumnDefinition Width="*" />
                                        <ColumnDefinition Width="10" />
                                        <ColumnDefinition Width="*" />
                                    </Grid.ColumnDefinitions>
                                    <DockPanel Grid.Column="0"><TextBlock Text="输入" Width="34" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" /><ComboBox x:Name="CableInputBox" Style="{StaticResource JbComboBox}" /></DockPanel>
                                    <DockPanel Grid.Column="2"><TextBlock Text="输出" Width="34" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" /><ComboBox x:Name="CableOutputBox" Style="{StaticResource JbComboBox}" /></DockPanel>
                                </Grid>
                                <DockPanel>
                                    <CheckBox x:Name="CableAlwaysGuardBox" Style="{StaticResource JbCheckBox}" Content="不限关键词，持续实时监测 1kHz 哔声" Checked="CableAlwaysGuard_Changed" Unchecked="CableAlwaysGuard_Changed" />
                                    <TextBlock x:Name="CableStatusText" Text="未启动" Foreground="{StaticResource JbAccentHover}" FontSize="11.5" Margin="14,0,0,0" VerticalAlignment="Center" TextTrimming="CharacterEllipsis" />
                                </DockPanel>
                            </StackPanel>
                        </Border>

                        <CheckBox x:Name="VoiceRepairEnableBox" Style="{StaticResource JbCheckBox}" Content="启用关键词门控语音修复" Margin="0,0,0,8" Checked="VoiceOptChanged" Unchecked="VoiceOptChanged" />
                        <CheckBox x:Name="VoiceAutoCapBox" Style="{StaticResource JbCheckBox}" Content="Hook 命中瞬间自动抓取游戏输出音频 (1000ms 预录 + 自适应尾音截断)" Margin="0,0,0,8" Checked="VoiceOptChanged" Unchecked="VoiceOptChanged" />
                        <CheckBox x:Name="VoiceAutoPlayBox" Style="{StaticResource JbCheckBox}" Content="修复完成后自动试听输出音频" Margin="0,0,0,14" Checked="VoiceOptChanged" Unchecked="VoiceOptChanged" />

                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="监听语音目录" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBox x:Name="VoiceWatchDirBox" Style="{StaticResource JbTextBox}" ToolTip="可选：填写解包/导出的语音文件夹路径，文本命中时若出现新音频将自动修复" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="固定词样本库 (可选)" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <Button DockPanel.Dock="Right" Content="打开样本库目录" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="VoiceOpenBankDir_Click" />
                            <TextBlock Text="data/voice_bank/（放入 おちんちん.wav / おまんこ.wav 等，仅整词 ≥220ms 消音时启用）" Foreground="{StaticResource JbTextMuted}" FontSize="11.5" VerticalAlignment="Center" TextTrimming="CharacterEllipsis" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,12">
                            <TextBlock Text="遮罩外扩 Padding" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="VoicePadVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="VoicePadSlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="60" TickFrequency="5" IsSnapToTickEnabled="True" ValueChanged="VoicePadSlider_ValueChanged" />
                        </DockPanel>

                        <Grid Margin="0,0,0,12">
                            <Grid.ColumnDefinitions>
                                <ColumnDefinition Width="*" />
                                <ColumnDefinition Width="12" />
                                <ColumnDefinition Width="*" />
                            </Grid.ColumnDefinitions>
                            <StackPanel Grid.Column="0">
                                <TextBlock Text="触发关键词 / 正则（每行一条）" Foreground="{StaticResource JbTextMuted}" FontSize="12" Margin="0,0,0,5" />
                                <Border Height="110" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                                    <TextBox x:Name="VoiceTriggersBox" Background="Transparent" Foreground="{StaticResource JbText}" BorderThickness="0" Padding="8,6" AcceptsReturn="True" VerticalScrollBarVisibility="Auto" />
                                </Border>
                            </StackPanel>
                            <StackPanel Grid.Column="2">
                                <TextBlock Text="屏蔽词还原字典（格式: 原正则 => 还原词）" Foreground="{StaticResource JbTextMuted}" FontSize="12" Margin="0,0,0,5" />
                                <Border Height="110" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6">
                                    <TextBox x:Name="VoiceRestoreMapBox" Background="Transparent" Foreground="{StaticResource JbText}" BorderThickness="0" Padding="8,6" AcceptsReturn="True" VerticalScrollBarVisibility="Auto" />
                                </Border>
                            </StackPanel>
                        </Grid>

                        <WrapPanel Margin="0,0,0,14">
                            <Button Content="保存语音修复配置" Style="{StaticResource JbPrimaryBtn}" Margin="0,0,8,0" Click="VoiceSave_Click" />
                            <Button Content="打开输出目录" Style="{StaticResource JbBtn}" Margin="0,0,8,0" Click="VoiceOpenOutDir_Click" />
                            <Button Content="试听抓取原声" Style="{StaticResource JbBtn}" Margin="0,0,8,0" Click="VoicePlayOrig_Click" />
                            <Button Content="试听最近修复" Style="{StaticResource JbBtn}" Click="VoicePlayLast_Click" />
                        </WrapPanel>

                        <Border Background="{StaticResource JbBgPanel}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="8" Padding="12">
                            <StackPanel>
                                <TextBlock Text="手动语音文件测试" FontWeight="SemiBold" FontSize="13" Margin="0,0,0,8" />
                                <DockPanel Margin="0,0,0,8">
                                    <Button DockPanel.Dock="Right" Content="选择音频测试修复..." Style="{StaticResource JbPrimaryBtn}" Margin="8,0,0,0" Click="VoicePickTestFile_Click" />
                                    <TextBox x:Name="VoiceTestTextBox" Style="{StaticResource JbTextBox}" Text="おち〇ちん" ToolTip="模拟 Hook 到的文本（必须命中触发词才会执行）" />
                                </DockPanel>
                                <TextBlock x:Name="VoiceStatusText" Text="就绪（等待 Hook 文本命中目标词）" Foreground="{StaticResource JbAccentHover}" FontSize="12" TextWrapping="Wrap" Margin="0,0,0,6" />
                                <TextBox x:Name="VoiceLastOutBox" Style="{StaticResource JbTextBox}" IsReadOnly="True" Opacity="0.85" ToolTip="最近输出的修复后 WAV 路径" />
                            </StackPanel>
                        </Border>
                    </StackPanel>
                </ScrollViewer>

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
                        <CheckBox x:Name="AutoWebSearchOnLookupBox" Style="{StaticResource JbCheckBox}" Content="查词时自动在右栏网络搜索" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="AutoExtractSpeakerBox" Style="{StaticResource JbCheckBox}" Content="智能兜底提取对话人名（【人名】、人名「台词」、人名：台词 等）" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="GlobalHotkeyBox" Style="{StaticResource JbCheckBox}" Content="启用全局快捷键" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="ShowOnStartBox" Style="{StaticResource JbCheckBox}" Content="启动时自动显示主工作台" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="打字机动画与 Hook 缓冲" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="Hook 缓冲延迟" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="FlushDelayVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="FlushDelaySlider" Style="{StaticResource JbSlider}" Minimum="10" Maximum="1000" TickFrequency="10" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="打字机速度" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="TypewriterSpeedVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="TypewriterSpeedSlider" Style="{StaticResource JbSlider}" Minimum="0" Maximum="80" TickFrequency="1" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <CheckBox x:Name="TypewriterBox" Style="{StaticResource JbCheckBox}" Content="启用打字机动画" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TypewriterFadeBox" Style="{StaticResource JbCheckBox}" Content="逐字淡入效果" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="TypewriterIncBox" Style="{StaticResource JbCheckBox}" Content="增量续写（分段吐字时不从头重打）" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="DbDedupBox" Style="{StaticResource JbCheckBox}" Content="启用基于数据库的自动去重（拦截历史窗口回放 / 多句合并回文）" Margin="0,0,0,16" Checked="OptChanged" Unchecked="OptChanged" />

                        <Border Height="1" Background="{StaticResource JbBorder}" Margin="0,0,0,14" />

                        <TextBlock Text="Sudachi 日语分词与悬浮窗单击查词" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <CheckBox x:Name="SudachiEnabledBox" Style="{StaticResource JbCheckBox}" Content="启用 Sudachi 日语分词（V1 词典，查词时自动还原词干原形）" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="OverlayClickLookupBox" Style="{StaticResource JbCheckBox}" Content="悬浮窗左键单击词汇直接查词（保留按住拖拽划词与 Alt+左键拖窗）" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="OverlayWordSpacingBox" Style="{StaticResource JbCheckBox}" Content="在分词之间自动插入空格（わかち書き）" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <CheckBox x:Name="OverlayShowFuriganaBox" Style="{StaticResource JbCheckBox}" Content="在汉字上方显示假名注音（振假名，带悬停高亮）" Margin="0,0,0,8" Checked="OptChanged" Unchecked="OptChanged" />
                        <DockPanel Margin="0,0,0,10">
                            <TextBlock Text="注音字号比例" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <TextBlock x:Name="RubyScaleVal" DockPanel.Dock="Right" Width="54" TextAlignment="Right" VerticalAlignment="Center" />
                            <Slider x:Name="RubyScaleSlider" Style="{StaticResource JbSlider}" Minimum="0.30" Maximum="0.65" TickFrequency="0.02" IsSnapToTickEnabled="True" ValueChanged="SetChanged" />
                        </DockPanel>
                        <DockPanel Margin="0,0,0,6">
                            <TextBlock Text="Sudachi 词典" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <Button DockPanel.Dock="Right" Content="重新加载" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="ReloadSudachiDict_Click" />
                            <Button DockPanel.Dock="Right" Content="浏览..." Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="BrowseSudachiDict_Click" />
                            <TextBox x:Name="SudachiDictPathBox" Style="{StaticResource JbTextBox}" ToolTip="留空自动探测 data\sudachi\system_core.dic（需 SudachiDict V1 格式）" />
                        </DockPanel>
                        <TextBlock x:Name="SudachiStatusText" Text="状态: 检测中..." Foreground="{StaticResource JbTextMuted}" FontSize="11.5" Margin="130,0,0,16" TextWrapping="Wrap" />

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

                        <TextBlock Text="浏览器搜索引擎与防广告/去AI净化" FontSize="15" FontWeight="SemiBold" Margin="0,0,0,10" />
                        <DockPanel Margin="0,0,0,8">
                            <TextBlock Text="默认浏览器引擎" Width="130" VerticalAlignment="Center" Foreground="{StaticResource JbTextMuted}" />
                            <ComboBox x:Name="BrowserEngineDefaultBox" Style="{StaticResource JbComboBox}" SelectionChanged="BrowserEngineDefaultBox_SelectionChanged">
                                <ComboBoxItem Content="Google 无AI (udm=14)" Tag="google" />
                                <ComboBoxItem Content="Google 纯净词典 (限定百科/词典站)" Tag="google_clean" />
                                <ComboBoxItem Content="DuckDuckGo 纯HTML (零JS/零AI)" Tag="ddg" />
                                <ComboBoxItem Content="Startpage (Google结果去追踪无AI)" Tag="startpage" />
                                <ComboBoxItem Content="SearXNG (开源聚合)" Tag="searx" />
                                <ComboBoxItem Content="自定义引擎 URL (下方填写)" Tag="custom" />
                            </ComboBox>
                        </DockPanel>
                        <TextBlock Text="自定义搜索引擎 URL（使用 {q} 代表查询词，查词窗「自定义」与内置浏览器共用）：" FontSize="12" Foreground="{StaticResource JbTextMuted}" Margin="0,0,0,6" />
                        <DockPanel Margin="0,0,0,8">
                            <Button DockPanel.Dock="Right" Content="保存" Style="{StaticResource JbBtn}" Margin="8,0,0,0" Click="SaveCustomUrl_Click" />
                            <TextBox x:Name="CustomUrlBox" Style="{StaticResource JbTextBox}" />
                        </DockPanel>
                        <WrapPanel Margin="0,0,0,12">
                            <Button Content="预设: Google无AI" Style="{StaticResource JbBtn}" Padding="7,3" Margin="0,0,6,4" Tag="https://www.google.co.jp/search?q={q}&amp;udm=14&amp;hl=ja" Click="SearchPreset_Click" />
                            <Button Content="预设: 纯词典百科站" Style="{StaticResource JbBtn}" Padding="7,3" Margin="0,0,6,4" Tag="https://www.google.co.jp/search?q={q}+(site:kotobank.jp+OR+site:weblio.jp+OR+site:dic.pixiv.net+OR+site:ja.wikipedia.org+OR+site:ja.wiktionary.org)&amp;udm=14" Click="SearchPreset_Click" />
                            <Button Content="预设: DuckDuckGo HTML" Style="{StaticResource JbBtn}" Padding="7,3" Margin="0,0,6,4" Tag="https://html.duckduckgo.com/html/?q={q}" Click="SearchPreset_Click" />
                            <Button Content="预设: Startpage" Style="{StaticResource JbBtn}" Padding="7,3" Margin="0,0,6,4" Tag="https://www.startpage.com/sp/search?query={q}" Click="SearchPreset_Click" />
                            <Button Content="预设: 日文Wiktionary" Style="{StaticResource JbBtn}" Padding="7,3" Margin="0,0,0,4" Tag="https://ja.wiktionary.org/wiki/{q}" Click="SearchPreset_Click" />
                        </WrapPanel>
                        <CheckBox x:Name="WebBlockAdsAndAiBox" Style="{StaticResource JbCheckBox}" Content="启用网页净化（拦截广告网络 + 隐藏 Google AI 摘要 + 过滤垃圾站，结果旁可一键拉黑）" Margin="0,0,0,8" Checked="WebPurifyOptChanged" Unchecked="WebPurifyOptChanged" />
                        <TextBlock Text="屏蔽域名黑名单（每行一个域名，搜索时自动隐藏且拦截其请求）：" FontSize="12" Foreground="{StaticResource JbTextMuted}" Margin="0,0,0,6" />
                        <Border Height="92" Background="{StaticResource JbBgInput}" BorderBrush="{StaticResource JbBorder}" BorderThickness="1" CornerRadius="6" Margin="0,0,0,6">
                            <TextBox x:Name="WebBlockedDomainsBox" Background="Transparent" Foreground="{StaticResource JbText}" BorderThickness="0" Padding="8,6" AcceptsReturn="True" VerticalScrollBarVisibility="Auto" />
                        </Border>
                        <StackPanel Orientation="Horizontal" Margin="0,0,0,16">
                            <Button Content="保存黑名单" Style="{StaticResource JbBtn}" Margin="0,0,8,0" Click="SaveWebBlockedDomains_Click" />
                            <Button Content="恢复默认黑名单" Style="{StaticResource JbBtn}" Click="ResetWebBlockedDomains_Click" />
                        </StackPanel>
                        <TextBlock Text="外部文本脚本编辑器命令（留空使用 Notepad；支持 {file}，例如 code &quot;{file}&quot;）：" FontSize="12" Foreground="{StaticResource JbTextMuted}" Margin="0,0,0,6" />
                        <DockPanel Margin="0,0,0,14">
                            <Button DockPanel.Dock="Right" Content="保存" Style="{StaticResource JbBtn}" Margin="8,0,0,0" Click="SaveScriptEditor_Click" />
                            <TextBox x:Name="ScriptEditorCmdBox" Style="{StaticResource JbTextBox}" />
                        </DockPanel>

                        <TextBlock Text="WebView2 共享数据目录（留空则全电脑自研 App 共用 %LocalAppData%\SharedWebView；需要单独隔离时再指定自定义目录，修改后重启生效）："
                                   FontSize="12" Foreground="{StaticResource JbTextMuted}" TextWrapping="Wrap" Margin="0,0,0,6" />
                        <DockPanel Margin="0,0,0,14">
                            <Button DockPanel.Dock="Right" Content="保存" Style="{StaticResource JbBtn}" Margin="6,0,0,0" Click="SaveWebViewDataDir_Click" />
                            <Button DockPanel.Dock="Right" Content="浏览..." Style="{StaticResource JbBtn}" Margin="8,0,0,0" Click="BrowseWebViewDataDir_Click" />
                            <TextBox x:Name="WebViewDataDirBox" Style="{StaticResource JbTextBox}" ToolTip="留空使用全机共享目录 %LocalAppData%\SharedWebView" />
                        </DockPanel>
                        <WrapPanel>
                            <Button Content="重置悬浮窗位置" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="ResetPos_Click" />
                            <Button Content="选择 Yomitan 拓展..." Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="LoadYomitan_Click" />
                            <Button Content="浏览器拓展管理 (油猴等)..." Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="ManageExtensions_Click" ToolTip="打开内置浏览器并管理/安装油猴 (Tampermonkey) 等拓展" />
                            <Button Content="清理网页缓存 (保密码/词典)" Style="{StaticResource JbBtn}" Margin="0,0,8,8" Click="ClearWebViewCache_Click" />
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
                        <TextBlock x:Name="SbCodepage" Text="CP: 932" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" Cursor="Hand" MouseLeftButtonUp="SbHook_Click" ToolTip="点击跳转到 Hook 工作台" />
                        <TextBlock x:Name="SbYomitan" Text="Yomitan: 检测中" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" Cursor="Hand" MouseLeftButtonUp="SbYomitan_Click" ToolTip="点击打开查词或加载 Yomitan" />
                        <TextBlock Text="Ctrl+K 命令面板" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="12,0,0,0" Cursor="Hand" MouseLeftButtonUp="SbPalette_Click" />
                    </StackPanel>
                    <StackPanel Orientation="Horizontal" VerticalAlignment="Center">
                        <TextBlock x:Name="SbThreads" Text="活跃线程: 0" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="0,0,14,0" Cursor="Hand" MouseLeftButtonUp="SbHook_Click" />
                        <TextBlock x:Name="SbHistory" Text="台词库: 0 句" Foreground="{StaticResource JbTextMuted}" FontSize="11" Margin="0,0,14,0" Cursor="Hand" MouseLeftButtonUp="SbHistory_Click" />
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
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace LunaShell
{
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
        private readonly Action _onScreenshot;
        private readonly Action<string> _logHandler;
        private readonly Action<uint> _hookDiscHandler;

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
            Func<(string raw, string hookName, string hookCode, GameRecord game)> getLastRaw = null,
            Action onScreenshot = null)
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
            _onScreenshot = onScreenshot;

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
            LoadVoiceSettingsUI();
            LoadCableUI();
            RefreshGamesList();
            SwitchPage("games");
            RefreshProcesses();

            foreach (var l in AppLog.Snapshot()) LogBox.AppendText(l + "\n");
            _logHandler = line => Dispatcher.BeginInvoke(() =>
            {
                if (LogBox.Text.Length > 60000)
                    LogBox.Text = LogBox.Text.Substring(LogBox.Text.Length - 30000);
                LogBox.AppendText(line + "\n");
                LogBox.ScrollToEnd();
                SbHint.Text = line.Length > 15 ? line.Substring(15) : line;
            });
            AppLog.OnLine += _logHandler;

            _hookDiscHandler = pid => Dispatcher.BeginInvoke(() => HandleProcessDisconnected(pid));
            _hook.OnLog += msg => AppLog.Write(msg);
            _hook.OnDisconnected += _hookDiscHandler;
            _hook.OnThreadCreated += info => Dispatcher.BeginInvoke(() => AddOrGetThread(info));
            _hook.OnThreadRemoved += info => Dispatcher.BeginInvoke(() => RemoveThread(info));
            _hook.OnOutput += (info, text) => Dispatcher.BeginInvoke(() => HandleOutput(info, text));

            StateChanged += (_, __) => RootBorder.Margin = WindowState == WindowState.Maximized ? new Thickness(7) : new Thickness(0);
            Deactivated += (_, __) => _hotkeyRecorder.Stop();
            IsVisibleChanged += (_, __) => { if (!IsVisible) _hotkeyRecorder.Stop(); };
            Closed += (_, __) => _hotkeyRecorder.Dispose();
            PreviewKeyDown += Workbench_PreviewKeyDown;
            _ready = true;
            UpdateStatusBar();
        }

        public void SwitchPage(string page)
        {
            PageGames.Visibility = page == "games" ? Visibility.Visible : Visibility.Collapsed;
            PageHook.Visibility = page == "hook" ? Visibility.Visible : Visibility.Collapsed;
            PageHistory.Visibility = page == "history" ? Visibility.Visible : Visibility.Collapsed;
            PageScripts.Visibility = page == "scripts" ? Visibility.Visible : Visibility.Collapsed;
            PageVoice.Visibility = page == "voice" ? Visibility.Visible : Visibility.Collapsed;
            PageSettings.Visibility = page == "settings" ? Visibility.Visible : Visibility.Collapsed;
            var sel = (Brush)FindResource("JbBgSelected");
            NavGames.Background = page == "games" ? sel : Brushes.Transparent;
            NavHook.Background = page == "hook" ? sel : Brushes.Transparent;
            NavHistory.Background = page == "history" ? sel : Brushes.Transparent;
            NavScripts.Background = page == "scripts" ? sel : Brushes.Transparent;
            NavVoice.Background = page == "voice" ? sel : Brushes.Transparent;
            NavSettings.Background = page == "settings" ? sel : Brushes.Transparent;
            if (page == "games") RefreshGamesList();
            if (page == "hook") RefreshProcesses();
            if (page == "history") RefreshHistoryGameCombo();
            if (page == "scripts") RefreshScriptGamesCombo();
            Show();
            Activate();
        }

        private void SbHook_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => SwitchPage("hook");
        private void SbHistory_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => SwitchPage("history");
        private void SbPalette_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) => _onOpenPalette?.Invoke();
        private void SbYomitan_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (_isYomitanReady?.Invoke() == true) _onLookup?.Invoke("");
            else _onLoadYomitan?.Invoke();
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
                GameStatusText.Text = $"{_attachedGameRecord?.Title ?? _currentGame.ExeName} [{_currentGame.Arch}]";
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
            try { AppLog.OnLine -= _logHandler; _hook.OnDisconnected -= _hookDiscHandler; } catch { }
            try { _voiceCaptureCts?.Cancel(); } catch { }
            try { _voiceDirWatcher?.Dispose(); _voiceCapture.Dispose(); _beepGuard.Dispose(); _cable.Dispose(); } catch { }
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
    }
}
```

