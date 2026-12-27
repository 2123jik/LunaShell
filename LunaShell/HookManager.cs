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