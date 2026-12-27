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
                _cableUserDisabled = true;
                _cableAutoStarted = false;
                _cable.Stop();
                CableToggleBtn.Content = "▶ 启动实时直通 (0ms漏哔)";
                CableStatusText.Text = "已停止 VB-Cable 实时直通";
                RestoreAutoRoutedGameAudio();
                SyncVoiceCaptureState();
                return;
            }
            _cableUserDisabled = false;
            _cableAutoStarted = false;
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