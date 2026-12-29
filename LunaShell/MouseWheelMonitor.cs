using System;
using System.Runtime.InteropServices;

namespace LunaShell
{
    internal sealed class MouseWheelMonitor : IDisposable
    {
        private const int WM_INPUT = 0x00FF;
        private const uint RID_INPUT = 0x10000003;
        private const uint RIM_TYPEMOUSE = 0;
        private const ushort RI_MOUSE_WHEEL = 0x0400;
        private const uint RIDEV_INPUTSINK = 0x00000100;
        private const uint RIDEV_REMOVE = 0x00000001;

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTDEVICE
        {
            public ushort usUsagePage;
            public ushort usUsage;
            public uint dwFlags;
            public IntPtr hwndTarget;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWINPUTHEADER
        {
            public uint dwType;
            public uint dwSize;
            public IntPtr hDevice;
            public IntPtr wParam;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RAWMOUSE
        {
            public ushort usFlags;
            public ushort usPad;
            public ushort usButtonFlags;
            public ushort usButtonData;
            public uint ulRawButtons;
            public int lLastX;
            public int lLastY;
            public uint ulExtraInformation;
        }

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] pRawInputDevices, uint uiNumDevices, uint cbSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint GetRawInputData(IntPtr hRawInput, uint uiCommand, IntPtr pData, ref uint pcbSize, uint cbSizeHeader);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        private readonly Func<long> _getGameHwnd;
        private readonly Action<bool> _onWheel;
        private bool _registered;

        public MouseWheelMonitor(IntPtr targetHwnd, Func<long> getGameHwnd, Action<bool> onWheel)
        {
            _getGameHwnd = getGameHwnd;
            _onWheel = onWheel;
            if (targetHwnd == IntPtr.Zero) return;
            var rid = new[]
            {
                new RAWINPUTDEVICE { usUsagePage = 0x01, usUsage = 0x02, dwFlags = RIDEV_INPUTSINK, hwndTarget = targetHwnd }
            };
            _registered = RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>());
        }

        public unsafe void HandleWndProc(int msg, IntPtr lParam)
        {
            if (!_registered || msg != WM_INPUT) return;
            long gameHwnd = _getGameHwnd?.Invoke() ?? 0;
            if (gameHwnd == 0) return;

            byte* buf = stackalloc byte[64];
            uint size = 64;
            uint read = GetRawInputData(lParam, RID_INPUT, (IntPtr)buf, ref size, (uint)sizeof(RAWINPUTHEADER));
            if (read == uint.MaxValue || read < sizeof(RAWINPUTHEADER) + sizeof(RAWMOUSE)) return;

            var hdr = *(RAWINPUTHEADER*)buf;
            if (hdr.dwType != RIM_TYPEMOUSE) return;

            var mouse = *(RAWMOUSE*)(buf + sizeof(RAWINPUTHEADER));
            if ((mouse.usButtonFlags & RI_MOUSE_WHEEL) == 0) return;

            short delta = unchecked((short)mouse.usButtonData);
            if (delta != 0 && IsGameOrMagpieForeground(gameHwnd))
                _onWheel?.Invoke(delta > 0);
        }

        private static bool IsGameOrMagpieForeground(long gameHwnd)
        {
            IntPtr fg = GetForegroundWindow();
            if (fg == IntPtr.Zero) return false;
            IntPtr g = new IntPtr(gameHwnd);
            if (fg == g) return true;
            IntPtr magpie = MagpieInterop.FindMagpieWindow();
            if (magpie != IntPtr.Zero && fg == magpie) return true;
            _ = GetWindowThreadProcessId(fg, out uint fgPid);
            _ = GetWindowThreadProcessId(g, out uint gamePid);
            return fgPid != 0 && fgPid == gamePid;
        }

        public void Dispose()
        {
            if (!_registered) return;
            _registered = false;
            try
            {
                var rid = new[]
                {
                    new RAWINPUTDEVICE { usUsagePage = 0x01, usUsage = 0x02, dwFlags = RIDEV_REMOVE, hwndTarget = IntPtr.Zero }
                };
                RegisterRawInputDevices(rid, 1, (uint)Marshal.SizeOf<RAWINPUTDEVICE>());
            }
            catch { }
        }
    }
}