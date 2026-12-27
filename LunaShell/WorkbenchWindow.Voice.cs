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
        private uint _autoRoutedPid;
        private bool _cableAutoStarted;
        private bool _cableUserDisabled;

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
            if (c.VoiceRepairEnabled && _currentGame != null)
            {
                if (!_cableUserDisabled && AppAudioRouter.TryGetVbCableDevices(out string cableInId, out string cableOutId))
                {
                    if (!_cable.IsRunning)
                    {
                        _cable.AlwaysGuard = c.CableAlwaysGuard;
                        string inId = string.IsNullOrWhiteSpace(c.CableInputDeviceId) ? cableOutId : c.CableInputDeviceId;
                        if (_cable.Start(inId, c.CableOutputDeviceId, out string msg))
                        {
                            _cableAutoStarted = true;
                            CableToggleBtn.Content = "■ 停止实时直通";
                            CableStatusText.Text = msg;
                        }
                    }
                    if (_cable.IsRunning && _autoRoutedPid != _currentGame.Pid)
                    {
                        if (_autoRoutedPid != 0)
                            AppAudioRouter.TrySetAppRenderEndpoint(_autoRoutedPid, null, out _);
                        if (AppAudioRouter.TrySetAppRenderEndpoint(_currentGame.Pid, cableInId, out string routeErr))
                        {
                            _autoRoutedPid = _currentGame.Pid;
                            VoiceStatusText.Text = $"已自动接管「{_currentGame.ExeName}」音频至 VB-Cable（命中关键词即 0ms 消哔）";
                            AppLog.Write($"[VoiceRepair] 已自动将 {_currentGame.ExeName} (pid={_currentGame.Pid}) 路由至 CABLE Input");
                        }
                        else if (!string.IsNullOrEmpty(routeErr))
                        {
                            AppLog.Write($"[VoiceRepair] 自动路由失败，回退回环模式: {routeErr}");
                        }
                    }
                }
            }
            else
            {
                RestoreAutoRoutedGameAudio();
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

        private void RestoreAutoRoutedGameAudio()
        {
            if (_autoRoutedPid != 0)
            {
                uint pid = _autoRoutedPid;
                _autoRoutedPid = 0;
                if (AppAudioRouter.TrySetAppRenderEndpoint(pid, null, out _))
                    AppLog.Write($"[VoiceRepair] 已恢复进程 {pid} 默认音频输出");
            }
            if (_cableAutoStarted && _cable.IsRunning)
            {
                _cable.Stop();
                _cableAutoStarted = false;
                CableToggleBtn.Content = "▶ 启动实时直通 (0ms漏哔)";
                CableStatusText.Text = "未启动";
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
                _voiceCaptureCts?.Cancel();
                _voiceCaptureCts?.Dispose();
                _voiceCaptureCts = new CancellationTokenSource();
                var ct = _voiceCaptureCts.Token;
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
                    catch (Exception ex)
                    {
                        AppLog.Write($"[VoiceRepair] 捕获处理失败: {ex.Message}");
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