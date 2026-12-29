using System;
using System.Diagnostics;

namespace LunaShell
{
    internal static class ExternalEditorLauncher
    {
        public static void OpenFile(string path)
        {
            string tpl = (SharedWebViewEnv.Config.ScriptEditorCmd ?? "").Trim();
            if (!string.IsNullOrEmpty(tpl))
            {
                try
                {
                    if (tpl.Contains("{file}", StringComparison.OrdinalIgnoreCase))
                    {
                        string cmd = tpl.Replace("{file}", path);
                        int sp = cmd.StartsWith("\"") ? cmd.IndexOf('"', 1) + 1 : cmd.IndexOf(' ');
                        string exe = sp > 0 ? cmd.Substring(0, sp).Trim('"') : cmd;
                        string args = sp > 0 ? cmd.Substring(sp).Trim() : $"\"{path}\"";
                        Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = true });
                        return;
                    }
                    Process.Start(new ProcessStartInfo(tpl, $"\"{path}\"") { UseShellExecute = true });
                    return;
                }
                catch (Exception ex)
                {
                    AppLog.Write($"[外部编辑器启动失败] {ex.Message}");
                }
            }
            Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = true });
        }
    }
}