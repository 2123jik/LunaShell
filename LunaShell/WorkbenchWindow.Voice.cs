using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private readonly GameAudioCapture _voiceCapture = new GameAudioCapture();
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
            VoiceEndpointBox.Text = string.IsNullOrWhiteSpace(c.VoiceInpaintEndpoint) ? "http://127.0.0.1:8765/inpaint" : c.VoiceInpaintEndpoint;
            VoicePadSlider.Value = Math.Clamp(c.VoiceMaskPaddingMs, 0, 80);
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
            if (c.VoiceRepairEnabled && c.VoiceAutoCaptureOnTrigger && _currentGame != null)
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

            _pendingVoiceRestoredText = restored;
            _pendingVoiceGameTitle = gameTitle;
            _pendingVoiceAt = DateTime.UtcNow;
            VoiceStatusText.Text = $"命中关键词 -> 还原文本: {restored}（等待捕获/获取语音...）";
            AppLog.Write($"[VoiceRepair] 命中文本门控: {restored}");

            if (SharedWebViewEnv.Config.VoiceAutoCaptureOnTrigger)
            {
                _voiceCaptureCts?.Cancel();
                _voiceCaptureCts = new CancellationTokenSource();
                var ct = _voiceCaptureCts.Token;
                _ = Task.Run(async () =>
                {
                    var (samples, sr) = await _voiceCapture.CaptureTriggeredUtteranceAsync(ct);
                    if (samples.Length == 0)
                    {
                        string diag = _voiceCapture.LastDiagnostic;
                        _ = Dispatcher.BeginInvoke(() => VoiceStatusText.Text = $"命中「{restored}」，但未捕获到语音信号 ({diag})");
                        return;
                    }
                    await RunVoiceRepairSamplesAsync(samples, sr, restored, gameTitle);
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
                VoiceStatusText.Text = $"[{res.Method}] {res.Message} | 区间: {spanDesc}";
                if (!string.IsNullOrEmpty(res.OriginalWavPath))
                    _lastOrigWav = res.OriginalWavPath;
                if (res.Success && !string.IsNullOrEmpty(res.OutputWavPath))
                {
                    _lastRepairedWav = res.OutputWavPath;
                    VoiceLastOutBox.Text = res.OutputWavPath;
                    if (SharedWebViewEnv.Config.VoiceAutoPlayRepaired && (res.Method == "DSP-Notch" || res.Method == "AI-Inpaint"))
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
            c.VoiceInpaintEndpoint = (VoiceEndpointBox.Text ?? "").Trim();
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
            var (mono, sr) = BleepDetector.LoadMonoSamples(dlg.FileName);
            await RunVoiceRepairSamplesAsync(mono, sr, restored, _attachedGameRecord?.Title ?? "manual_test");
        }

        private void VoicePlayOrig_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_lastOrigWav) && File.Exists(_lastOrigWav))
                AudioSplicer.PlayWavAsync(_lastOrigWav);
        }

        private void VoicePlayLast_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_lastRepairedWav) && File.Exists(_lastRepairedWav))
                AudioSplicer.PlayWavAsync(_lastRepairedWav);
        }

        private void VoiceOpenOutDir_Click(object sender, RoutedEventArgs e)
        {
            Directory.CreateDirectory(VoiceUnbleepPipeline.OutputDir);
            Process.Start(new ProcessStartInfo("explorer.exe", VoiceUnbleepPipeline.OutputDir) { UseShellExecute = true });
        }

        private void VoiceToggleServer_Click(object sender, RoutedEventArgs e)
        {
            bool running = VoiceServerLauncher.Toggle(VoiceEndpointBox.Text, out string msg);
            VoiceServerBtn.Content = running ? "■ 停止服务" : "▶ 启动服务 (8765)";
            VoiceStatusText.Text = msg;
        }

        private void VoiceExportServer_Click(object sender, RoutedEventArgs e)
        {
            string dst = VoiceServerLauncher.ScriptPath;
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            File.WriteAllText(dst, VoiceServerTemplate.PythonServerScript, new UTF8Encoding(false));
            AppLog.Write($"已导出本地 AI 服务端脚本: {dst}");
            OpenScriptInEditor(dst);
        }
    }
}