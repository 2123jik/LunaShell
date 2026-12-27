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