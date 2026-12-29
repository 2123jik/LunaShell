using System;
using System.Collections.Generic;
using NAudio.CoreAudioApi;

namespace LunaShell
{
    public sealed record AudioDeviceItem(string Id, string Name) { public override string ToString() => Name; }

    internal static class AudioDeviceCatalog
    {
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

        public static bool ResolveDevices(
            string captureId,
            string renderId,
            out MMDevice capDev,
            out MMDevice renDev,
            out string error)
        {
            capDev = null;
            renDev = null;
            error = "";
            using var en = new MMDeviceEnumerator();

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
            if (capDev == null)
            {
                error = "未找到 CABLE Output 输入设备，请确认 VB-Cable 已安装并启用";
                return false;
            }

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
            if (renDev == null)
            {
                try { capDev.Dispose(); } catch { }
                capDev = null;
                error = "未找到可用的真实扬声器/耳机输出设备";
                return false;
            }

            return true;
        }
    }
}