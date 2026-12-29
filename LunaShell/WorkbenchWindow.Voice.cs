using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private readonly VoiceRepairCoordinator _voice = new VoiceRepairCoordinator();

        private void LoadVoiceSettingsUI()
        {
            _voice.StatusChanged += msg => Dispatcher.BeginInvoke(() => VoiceStatusText.Text = msg);
            _voice.RepairedReady += outPath => Dispatcher.BeginInvoke(() =>
            {
                VoiceLastOutBox.Text = outPath;
                if (SharedWebViewEnv.Config.VoiceAutoPlayRepaired)
                    AudioSplicer.PlayWavAsync(outPath);
            });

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
            _voice.SyncState(
                c.VoiceRepairEnabled,
                c.VoiceAutoCaptureOnTrigger,
                _currentGame?.Pid ?? 0,
                _cable.IsRunning,
                c.VoiceWatchDir);
        }

        private void OnLineMatchedForVoice(string rawText, string finalText, string gameTitle)
        {
            var c = SharedWebViewEnv.Config;
            if (!c.VoiceRepairEnabled) return;
            if (!VoiceTriggerMatcher.TryMatchAndRestore(rawText, finalText, out _)) return;

            _cable.Arm(TimeSpan.FromSeconds(15));
            _voice.OnLineMatched(rawText, finalText, gameTitle, _cable.IsRunning, _currentGame?.Pid ?? 0, c.VoiceAutoCaptureOnTrigger);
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
                await _voice.ProcessSamplesAsync(mono, sr, restored, _attachedGameRecord?.Title ?? "manual_test");
            }
            catch (Exception ex)
            {
                VoiceStatusText.Text = $"读取或处理音频失败: {ex.Message}";
                AppLog.Write($"[VoiceRepair] 手动测试失败: {ex.Message}");
            }
        }

        private void VoicePlayOrig_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_voice.LastOrigWav) && File.Exists(_voice.LastOrigWav))
                AudioSplicer.PlayWavAsync(_voice.LastOrigWav);
        }

        private void VoicePlayLast_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_voice.LastRepairedWav) && File.Exists(_voice.LastRepairedWav))
                AudioSplicer.PlayWavAsync(_voice.LastRepairedWav);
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