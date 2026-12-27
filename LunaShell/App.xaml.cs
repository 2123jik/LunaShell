using System;
using System.Threading;
using System.Windows;

namespace LunaShell
{
    public partial class App : Application
    {
        private static Mutex _mutex;

        public App()
        {
            DispatcherUnhandledException += (s, e) =>
            {
                AppLog.Write($"[未捕获异常] {e.Exception}");
                MessageBox.Show(e.Exception.ToString(), "LunaShell 错误", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            _mutex = new Mutex(true, "LunaShell_SingleInstance_Mutex", out bool isNew);
            if (!isNew)
            {
                MessageBox.Show("LunaShell 已经在运行了，请在右下角系统托盘查看。", "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { _mutex?.ReleaseMutex(); _mutex?.Dispose(); } catch { }
            base.OnExit(e);
        }
    }
}