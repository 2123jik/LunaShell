using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Serilog;
using Serilog.Core;

namespace LunaShell
{
    public static class AppLog
    {
        private static readonly object _lock = new object();
        private static readonly List<string> _lines = new List<string>();
        private static readonly string _logDir = Path.Combine(AppContext.BaseDirectory, "logs");
        private static readonly Logger _fileLogger;

        public static event Action<string> OnLine;

        static AppLog()
        {
            try
            {
                Directory.CreateDirectory(_logDir);
                _fileLogger = new LoggerConfiguration()
                    .WriteTo.File(
                        Path.Combine(_logDir, "lunashell-.log"),
                        rollingInterval: RollingInterval.Day,
                        retainedFileCountLimit: 7,
                        fileSizeLimitBytes: 10 * 1024 * 1024,
                        rollOnFileSizeLimit: true,
                        buffered: true,
                        flushToDiskInterval: TimeSpan.FromSeconds(1),
                        encoding: new UTF8Encoding(false),
                        outputTemplate: "{Message:lj}{NewLine}")
                    .CreateLogger();
            }
            catch { }
        }

        public static string[] Snapshot()
        {
            lock (_lock) return _lines.ToArray();
        }

        public static void Write(string msg)
        {
            WriteCore(msg, false);
        }

        public static void WriteFatal(string msg)
        {
            WriteCore(msg, true);
        }

        private static void WriteCore(string msg, bool fatal)
        {
            string line = $"[{DateTime.Now:HH:mm:ss.fff}] {msg}";
            lock (_lock)
            {
                _lines.Add(line);
                if (_lines.Count > 600) _lines.RemoveAt(0);
            }
            try
            {
                if (fatal) _fileLogger?.Fatal("{Line}", line);
                else _fileLogger?.Information("{Line}", line);
            }
            catch { }
            OnLine?.Invoke(line);
        }

        public static void Flush()
        {
            try { _fileLogger?.Dispose(); } catch { }
        }
    }
}