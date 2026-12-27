using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace LunaShell
{
    public static class AppLog
    {
        private static readonly object _lock = new object();
        private static readonly List<string> _lines = new List<string>();
        private static readonly string _logDir = Path.Combine(AppContext.BaseDirectory, "logs");
        private static readonly string _logFile = Path.Combine(_logDir, "lunashell.log");

        public static event Action<string> OnLine;

        public static string[] Snapshot()
        {
            lock (_lock) return _lines.ToArray();
        }

        public static void Write(string msg)
        {
            string line = $"[{DateTime.Now:HH:mm:ss.fff}] {msg}";
            lock (_lock)
            {
                _lines.Add(line);
                if (_lines.Count > 600) _lines.RemoveAt(0);
                try
                {
                    Directory.CreateDirectory(_logDir);
                    File.AppendAllText(_logFile, line + Environment.NewLine, Encoding.UTF8);
                }
                catch { }
            }
            OnLine?.Invoke(line);
        }
    }
}