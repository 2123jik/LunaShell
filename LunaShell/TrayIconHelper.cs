using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using H.NotifyIcon;

namespace LunaShell
{
    public class TrayIconHelper : IDisposable
    {
        private readonly TaskbarIcon _tray;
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
            var menu = new ContextMenu
            {
                Background = new SolidColorBrush(Color.FromRgb(43, 45, 48)),
                Foreground = new SolidColorBrush(Color.FromRgb(223, 225, 229)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(57, 59, 64)),
                BorderThickness = new Thickness(1)
            };

            static MenuItem Item(string title, Action cb)
            {
                var mi = new MenuItem
                {
                    Header = title,
                    Foreground = new SolidColorBrush(Color.FromRgb(223, 225, 229))
                };
                mi.Click += (_, __) => cb?.Invoke();
                return mi;
            }

            menu.Items.Add(Item("打开 LunaShell 工作台", onOpenWorkbench));
            var itemToggleOverlay = Item("显示 / 隐藏悬浮窗", onToggleOverlay);
            var itemPalette = Item("Search Everywhere", onOpenPalette);
            var itemDict = Item("打开查词浏览器", onOpenDict);
            var itemShot = Item("截图", onScreenshot);
            menu.Items.Add(itemToggleOverlay);
            menu.Items.Add(itemPalette);
            menu.Items.Add(itemDict);
            menu.Items.Add(itemShot);
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("设置...", onOpenSettings));
            menu.Items.Add(Item("重置悬浮窗位置", onResetPos));
            menu.Items.Add(new Separator());
            menu.Items.Add(Item("退出 LunaShell", onExit));

            menu.Opened += (_, __) =>
            {
                static string Fmt(string title, string action)
                {
                    string hk = SharedWebViewEnv.GetHotkey(action);
                    return string.IsNullOrWhiteSpace(hk) ? title : $"{title} ({hk})";
                }
                itemToggleOverlay.Header = Fmt("显示 / 隐藏悬浮窗", "toggle_overlay");
                itemPalette.Header = Fmt("Search Everywhere", "open_palette");
                itemDict.Header = Fmt("打开查词浏览器", "toggle_dict");
                itemShot.Header = Fmt("截图", "screenshot");
            };

            _tray = new TaskbarIcon
            {
                ToolTipText = "LunaShell Workbench",
                ContextMenu = menu,
                IconSource = new GeneratedIconSource
                {
                    Text = "L",
                    Foreground = Brushes.White,
                    FontSize = 20,
                    FontWeight = FontWeights.Bold,
                    Background = new LinearGradientBrush(Color.FromRgb(53, 116, 240), Color.FromRgb(122, 86, 245), 45)
                }
            };
            _tray.TrayLeftMouseDown += (_, __) => onOpenWorkbench?.Invoke();
            _tray.ForceCreate(enablesEfficiencyMode: false);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { _tray.Dispose(); } catch { }
        }
    }
}