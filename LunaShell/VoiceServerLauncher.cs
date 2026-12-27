using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace LunaShell
{
    internal static class VoiceServerLauncher
    {
        private static Process _proc;
        private static readonly object _lock = new object();

        public static string ScriptPath => Path.Combine(AppContext.BaseDirectory, "scripts", "voice_inpaint_server.py");
        public static bool IsRunning { get { lock (_lock) return _proc != null && !_proc.HasExited; } }

        public static bool Toggle(string endpointUrl, out string statusMsg)
        {
            lock (_lock)
            {
                if (_proc != null && !_proc.HasExited)
                {
                    StopInternal();
                    statusMsg = "已停止本地语音推理服务";
                    return false;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(ScriptPath));
                if (!File.Exists(ScriptPath))
                    File.WriteAllText(ScriptPath, VoiceServerTemplate.PythonServerScript, new UTF8Encoding(false));

                int port = 8765;
                if (Uri.TryCreate(endpointUrl, UriKind.Absolute, out var u) && u.Port > 0)
                    port = u.Port;

                try
                {
                    var psi = new ProcessStartInfo("python", $"-u \"{ScriptPath}\" --port {port}")
                    {
                        WorkingDirectory = Path.GetDirectoryName(ScriptPath) ?? AppContext.BaseDirectory,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8
                    };
                    _proc = Process.Start(psi);
                    _proc.OutputDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) AppLog.Write($"[VoiceSrv] {e.Data}"); };
                    _proc.ErrorDataReceived += (_, e) => { if (!string.IsNullOrWhiteSpace(e.Data)) AppLog.Write($"[VoiceSrv] {e.Data}"); };
                    _proc.BeginOutputReadLine();
                    _proc.BeginErrorReadLine();
                    statusMsg = $"已在端口 {port} 启动本地语音服务";
                    AppLog.Write($"[VoiceSrv] 已启动: python voice_inpaint_server.py --port {port}");
                    return true;
                }
                catch (Exception ex)
                {
                    statusMsg = $"启动失败（请确认已安装 Python 并加入 PATH）: {ex.Message}";
                    AppLog.Write($"[VoiceSrv] {statusMsg}");
                    return false;
                }
            }
        }

        public static void Stop() { lock (_lock) StopInternal(); }

        private static void StopInternal()
        {
            try { if (_proc != null && !_proc.HasExited) _proc.Kill(true); } catch { }
            try { _proc?.Dispose(); } catch { }
            _proc = null;
        }
    }
}