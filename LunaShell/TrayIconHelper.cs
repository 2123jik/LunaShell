using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace LunaShell
{
    public class TrayIconHelper : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private readonly Forms.NotifyIcon _notify;
        private readonly IntPtr _hIcon;
        private bool _disposed;

        public TrayIconHelper(
            Action onOpenWorkbench,
            Action onToggleOverlay,
            Action onOpenPalette,
            Action onOpenDict,
            Action onOpenSettings,
            Action onResetPos,
            Action onScreenshot,
            Action onExit)
        {
            _hIcon = CreateAppIconHandle();
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("打开 LunaShell 工作台", null, (_, __) => onOpenWorkbench?.Invoke());
            var itemToggleOverlay = menu.Items.Add("显示 / 隐藏悬浮窗", null, (_, __) => onToggleOverlay?.Invoke());
            var itemPalette = menu.Items.Add("Search Everywhere", null, (_, __) => onOpenPalette?.Invoke());
            var itemDict = menu.Items.Add("打开查词浏览器", null, (_, __) => onOpenDict?.Invoke());
            var itemShot = menu.Items.Add("截图", null, (_, __) => onScreenshot?.Invoke());
            menu.Opening += (_, __) =>
            {
                static string Fmt(string title, string action)
                {
                    string hk = SharedWebViewEnv.GetHotkey(action);
                    return string.IsNullOrWhiteSpace(hk) ? title : $"{title} ({hk})";
                }
                itemToggleOverlay.Text = Fmt("显示 / 隐藏悬浮窗", "toggle_overlay");
                itemPalette.Text = Fmt("Search Everywhere", "open_palette");
                itemDict.Text = Fmt("打开查词浏览器", "toggle_dict");
                itemShot.Text = Fmt("截图", "screenshot");
            };
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("设置...", null, (_, __) => onOpenSettings?.Invoke());
            menu.Items.Add("重置悬浮窗位置", null, (_, __) => onResetPos?.Invoke());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出 LunaShell", null, (_, __) => onExit?.Invoke());

            _notify = new Forms.NotifyIcon
            {
                Icon = Icon.FromHandle(_hIcon),
                Text = "LunaShell Workbench",
                ContextMenuStrip = menu,
                Visible = true
            };
            _notify.MouseClick += (_, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                    onOpenWorkbench?.Invoke();
            };
        }

        private static IntPtr CreateAppIconHandle()
        {
            using var bmp = new Bitmap(32, 32);
            using var g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);
            using var path = new GraphicsPath();
            path.AddArc(1, 1, 12, 12, 180, 90);
            path.AddArc(19, 1, 12, 12, 270, 90);
            path.AddArc(19, 19, 12, 12, 0, 90);
            path.AddArc(1, 19, 12, 12, 90, 90);
            path.CloseFigure();
            using (var bg = new LinearGradientBrush(new Rectangle(0, 0, 32, 32), Color.FromArgb(53, 116, 240), Color.FromArgb(122, 86, 245), 45f))
                g.FillPath(bg, path);
            using (var font = new Font("Segoe UI", 17, FontStyle.Bold, GraphicsUnit.Pixel))
            using (var fg = new SolidBrush(Color.White))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString("L", font, fg, new RectangleF(0, 0, 32, 32), sf);
            return bmp.GetHicon();
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try
            {
                _notify.Visible = false;
                _notify.Dispose();
                if (_hIcon != IntPtr.Zero) DestroyIcon(_hIcon);
            }
            catch { }
        }
    }
}