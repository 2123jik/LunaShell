using System;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.CoreAudioApi;

namespace LunaShell
{
    internal static class AppAudioRouter
    {
        private static readonly Guid IidWin11 = new Guid("ab3d4648-e242-459f-b02f-541c70306324");
        private static readonly Guid IidWin10 = new Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258");

        [DllImport("combase.dll", ExactSpelling = true)]
        private static extern int RoGetActivationFactory(IntPtr activatableClassId, ref Guid iid, out IntPtr factory);

        [DllImport("combase.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int WindowsCreateString(string sourceString, uint length, out IntPtr hstring);

        [DllImport("combase.dll", ExactSpelling = true)]
        private static extern int WindowsDeleteString(IntPtr hstring);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int SetPersistedDefaultAudioEndpointDelegate(
            IntPtr thisPtr, uint processId, int flow, int role, IntPtr deviceIdHString);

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

        public static bool TrySetAppRenderEndpoint(uint pid, string renderDeviceId, out string error)
        {
            error = "";
            if (pid == 0) { error = "无效 PID"; return false; }

            bool ok = false;
            string errLocal = "";
            var thread = new Thread(() =>
            {
                IntPtr cls = IntPtr.Zero;
                IntPtr factory = IntPtr.Zero;
                try
                {
                    const string clsName = "Windows.Media.Internal.AudioPolicyConfig";
                    int hr = WindowsCreateString(clsName, (uint)clsName.Length, out cls);
                    if (hr != 0 || cls == IntPtr.Zero)
                    {
                        errLocal = $"WindowsCreateString 失败 (0x{hr:X8})";
                        return;
                    }

                    int slot = 25;
                    var iid = IidWin11;
                    hr = RoGetActivationFactory(cls, ref iid, out factory);
                    if (hr != 0 || factory == IntPtr.Zero)
                    {
                        slot = 19;
                        iid = IidWin10;
                        hr = RoGetActivationFactory(cls, ref iid, out factory);
                    }
                    if (hr != 0 || factory == IntPtr.Zero)
                    {
                        errLocal = $"无法获取 AudioPolicyConfig (0x{hr:X8})";
                        return;
                    }

                    IntPtr vtbl = Marshal.ReadIntPtr(factory);
                    IntPtr fnPtr = Marshal.ReadIntPtr(vtbl, slot * IntPtr.Size);
                    var setFn = Marshal.GetDelegateForFunctionPointer<SetPersistedDefaultAudioEndpointDelegate>(fnPtr);

                    IntPtr hDev = IntPtr.Zero;
                    try
                    {
                        if (!string.IsNullOrEmpty(renderDeviceId))
                        {
                            string swd = $@"\\?\SWD#MMDEVAPI#{renderDeviceId}#{{e6327cad-dcec-4949-ae8a-991e976a79d2}}";
                            hr = WindowsCreateString(swd, (uint)swd.Length, out hDev);
                            if (hr != 0)
                            {
                                errLocal = $"创建设备 HSTRING 失败 (0x{hr:X8})";
                                return;
                            }
                        }

                        int hr0 = setFn(factory, pid, 0, 0, hDev);
                        int hr1 = setFn(factory, pid, 0, 1, hDev);
                        if (hr0 != 0 && hr1 != 0)
                        {
                            errLocal = $"SetPersistedDefaultAudioEndpoint 失败 (0x{hr0:X8} / 0x{hr1:X8})";
                            return;
                        }
                        ok = true;
                    }
                    finally
                    {
                        if (hDev != IntPtr.Zero) WindowsDeleteString(hDev);
                    }
                }
                catch (Exception ex)
                {
                    errLocal = ex.Message;
                }
                finally
                {
                    if (factory != IntPtr.Zero) Marshal.Release(factory);
                    if (cls != IntPtr.Zero) WindowsDeleteString(cls);
                }
            });
            thread.SetApartmentState(ApartmentState.MTA);
            thread.Start();
            thread.Join();

            error = errLocal;
            return ok;
        }
    }
}