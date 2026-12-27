using System;
using System.Threading;
using System.Threading.Tasks;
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
                AppLog.Write($"[UI未捕获异常] {e.Exception}");
                MessageBox.Show(e.Exception.ToString(), "LunaShell 错误", MessageBoxButton.OK, MessageBoxImage.Error);
                e.Handled = true;
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                AppLog.Write($"[后台致命异常 IsTerminating={e.IsTerminating}] {e.ExceptionObject}");
                if (e.IsTerminating) AppLog.Flush();
            };
            TaskScheduler.UnobservedTaskException += (s, e) =>
            {
                AppLog.Write($"[后台Task未观察异常] {e.Exception}");
                e.SetObserved();
            };
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            _mutex = new Mutex(true, "LunaShell_SingleInstance_Mutex", out bool isNew);
            if (!isNew)
            {
                try { _mutex.Dispose(); } catch { }
                _mutex = null;
                MessageBox.Show("LunaShell 已经在运行了，请在右下角系统托盘查看。", "LunaShell", MessageBoxButton.OK, MessageBoxImage.Information);
                Shutdown();
                return;
            }
            base.OnStartup(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try { _mutex?.ReleaseMutex(); } catch { }
            try { _mutex?.Dispose(); } catch { }
            _mutex = null;
            base.OnExit(e);
            AppLog.Flush();
        }
    }
}