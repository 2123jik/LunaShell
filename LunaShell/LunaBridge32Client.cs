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
                        ResetBridgeLocked();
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
                        if (_bridge32 == null)
                            return (false, "无法启动 LunaHookBridge32.exe");
                    }

                    _bridge32.StandardInput.WriteLine(JsonSerializer.Serialize(new { cmd = "inject", pid }));
                    _bridge32.StandardInput.Flush();

                    var readTask = _bridge32.StandardOutput.ReadLineAsync();
                    if (!readTask.Wait(TimeSpan.FromSeconds(10)))
                    {
                        ResetBridgeLocked();
                        return (false, "x86 注入器响应超时，已重置连接");
                    }

                    string resp = readTask.Result;
                    if (string.IsNullOrEmpty(resp))
                    {
                        ResetBridgeLocked();
                        return (false, "x86 注入器未返回结果");
                    }

                    using var doc = JsonDocument.Parse(resp);
                    return (
                        doc.RootElement.GetProperty("ok").GetBoolean(),
                        doc.RootElement.GetProperty("msg").GetString() ?? ""
                    );
                }
                catch (Exception ex)
                {
                    ResetBridgeLocked();
                    return (false, ex.Message);
                }
            }
        }

        private void ResetBridgeLocked()
        {
            if (_bridge32 == null) return;
            try
            {
                if (!_bridge32.HasExited) _bridge32.Kill();
            }
            catch { }
            try { _bridge32.Dispose(); } catch { }
            _bridge32 = null;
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
                try { _bridge32?.Dispose(); } catch { }
                _bridge32 = null;
            }
        }
    }
}