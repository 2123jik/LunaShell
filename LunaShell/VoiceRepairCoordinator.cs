using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace LunaShell
{
    internal sealed class VoiceRepairCoordinator : IDisposable
    {
        private readonly GameAudioCapture _capture = new GameAudioCapture();
        private readonly RealtimeBeepGuard _beepGuard = new RealtimeBeepGuard();
        private readonly object _sync = new object();
        private bool _beepGuardHooked;
        private FileSystemWatcher _dirWatcher;
        private CancellationTokenSource _captureCts;
        private string _pendingRestoredText = "";
        private string _pendingGameTitle = "";
        private DateTime _pendingAt = DateTime.MinValue;
        private bool _disposed;

        public string LastOrigWav { get; private set; } = "";
        public string LastRepairedWav { get; private set; } = "";

        public event Action<string> StatusChanged;
        public event Action<string> RepairedReady;

        public void SyncState(bool enabled, bool autoCapture, uint pid, bool cableRunning, string watchDir)
        {
            if (!_beepGuardHooked)
            {
                _beepGuardHooked = true;
                _capture.OnMonoChunk += (chunk, sr) =>
                {
                    if (SharedWebViewEnv.Config.VoiceRepairEnabled)
                        _beepGuard.ProcessChunk(chunk, sr);
                };
            }

            _beepGuard.BindPid(cableRunning ? 0 : pid);
            if (enabled && autoCapture && pid != 0 && !cableRunning)
                _capture.Start();
            else
                _capture.Stop();

            try { _dirWatcher?.Dispose(); _dirWatcher = null; } catch { }
            if (enabled && !string.IsNullOrWhiteSpace(watchDir) && Directory.Exists(watchDir))
            {
                _dirWatcher = new FileSystemWatcher(watchDir)
                {
                    IncludeSubdirectories = true,
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.CreationTime | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                FileSystemEventHandler onFile = (_, e) => OnWatchedFile(e.FullPath);
                _dirWatcher.Created += onFile;
                _dirWatcher.Changed += onFile;
            }
        }

        public void OnLineMatched(string rawText, string finalText, string gameTitle, bool cableRunning, uint pid, bool autoCapture)
        {
            if (!VoiceTriggerMatcher.TryMatchAndRestore(rawText, finalText, out string restored)) return;

            if (!cableRunning)
            {
                _beepGuard.BindPid(pid);
                _beepGuard.Arm(TimeSpan.FromSeconds(12), 1000f);
            }

            lock (_sync)
            {
                if (_disposed) return;
                _pendingRestoredText = restored;
                _pendingGameTitle = gameTitle ?? "";
                _pendingAt = DateTime.UtcNow;
            }

            StatusChanged?.Invoke(cableRunning
                ? $"命中关键词 -> VB-Cable 实时消哔已武装 (跳过重复回环重录): {restored}"
                : $"命中关键词 -> 已武装实时消哔护耳并抓取语音: {restored}");
            AppLog.Write($"[VoiceRepair] 命中文本门控: {restored}");

            if (cableRunning || !autoCapture) return;

            CancellationTokenSource cts;
            CancellationTokenSource prev;
            lock (_sync)
            {
                if (_disposed) return;
                prev = _captureCts;
                cts = new CancellationTokenSource();
                _captureCts = cts;
            }
            try { prev?.Cancel(); } catch { }

            var ct = cts.Token;
            _ = Task.Run(async () =>
            {
                try
                {
                    var (samples, sr) = await _capture.CaptureTriggeredUtteranceAsync(ct);
                    if (ct.IsCancellationRequested) return;
                    if (samples.Length == 0)
                    {
                        StatusChanged?.Invoke($"命中「{restored}」，但未捕获到语音信号 ({_capture.LastDiagnostic})");
                        return;
                    }
                    await ProcessSamplesAsync(samples, sr, restored, gameTitle);
                }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    AppLog.Write($"[VoiceRepair] 捕获处理失败: {ex.Message}");
                }
                finally
                {
                    lock (_sync)
                    {
                        if (ReferenceEquals(_captureCts, cts))
                            _captureCts = null;
                    }
                    cts.Dispose();
                }
            });
        }

        private void OnWatchedFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return;
            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext != ".wav" && ext != ".ogg" && ext != ".mp3") return;

            string text;
            string title;
            lock (_sync)
            {
                if (_disposed || (DateTime.UtcNow - _pendingAt).TotalSeconds > 4.0 || string.IsNullOrEmpty(_pendingRestoredText))
                    return;
                text = _pendingRestoredText;
                title = _pendingGameTitle;
                _pendingAt = DateTime.MinValue;
            }

            _ = Task.Run(async () =>
            {
                await Task.Delay(120);
                try
                {
                    var (mono, sr) = BleepDetector.LoadMonoSamples(path);
                    await ProcessSamplesAsync(mono, sr, text, title);
                }
                catch (Exception ex) { AppLog.Write($"[VoiceRepair] 读取语音文件失败: {ex.Message}"); }
            });
        }

        public async Task ProcessSamplesAsync(float[] mono, int sr, string restoredText, string gameTitle)
        {
            var res = await VoiceUnbleepPipeline.ProcessAsync(mono, sr, restoredText, gameTitle);
            string spanDesc = res.Spans.Count == 0
                ? "0 处"
                : string.Join(", ", res.Spans.Select(s => $"{s.StartMs:0}~{s.EndMs:0}ms({(s.IsPureMute ? "静音" : $"{s.DominantFreqHz:0}Hz")})"));
            string diagSuffix = string.IsNullOrEmpty(res.Diagnostics) ? "" : $"\n{res.Diagnostics}";

            if (!string.IsNullOrEmpty(res.OriginalWavPath)) LastOrigWav = res.OriginalWavPath;
            StatusChanged?.Invoke($"[{res.Method}] {res.Message} | 区间: {spanDesc}{diagSuffix}");

            if (res.Success && !string.IsNullOrEmpty(res.OutputWavPath))
            {
                LastRepairedWav = res.OutputWavPath;
                RepairedReady?.Invoke(res.OutputWavPath);
            }
        }

        public void Dispose()
        {
            CancellationTokenSource cts;
            lock (_sync)
            {
                _disposed = true;
                cts = _captureCts;
                _captureCts = null;
            }
            try { cts?.Cancel(); } catch { }
            try { _dirWatcher?.Dispose(); _dirWatcher = null; } catch { }
            try { _capture.Dispose(); } catch { }
            try { _beepGuard.Dispose(); } catch { }
        }
    }
}