using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using LunaHookCore;

namespace LunaShell
{
    public class LeProfileEntry
    {
        public string Name { get; set; } = "";
        public string Guid { get; set; } = "";
        public string Display => string.IsNullOrEmpty(Name) ? Guid : $"{Name} ({Guid})";
    }

    public static class GameLauncher
    {
        public static List<LeProfileEntry> DetectLeProfiles(string leProcPath = null)
        {
            var list = new List<LeProfileEntry>();
            try
            {
                string proc = !string.IsNullOrWhiteSpace(leProcPath) ? leProcPath : DetectLeProcPath();
                if (string.IsNullOrWhiteSpace(proc) || !File.Exists(proc)) return list;
                string cfg = Path.Combine(Path.GetDirectoryName(proc) ?? "", "LEConfig.xml");
                if (!File.Exists(cfg)) return list;
                var doc = XDocument.Load(cfg);
                foreach (var p in doc.Descendants("Profile"))
                {
                    string name = p.Attribute("Name")?.Value ?? "";
                    string guid = p.Attribute("Guid")?.Value ?? "";
                    if (!string.IsNullOrWhiteSpace(guid))
                        list.Add(new LeProfileEntry { Name = name, Guid = guid });
                }
            }
            catch { }
            return list;
        }

        public static (string target, string args) ResolveShortcut(string lnkPath)
        {
            try
            {
                Type shellType = Type.GetTypeFromProgID("WScript.Shell");
                if (shellType == null) return ("", "");
                dynamic shell = Activator.CreateInstance(shellType);
                dynamic sc = shell.CreateShortcut(lnkPath);
                return (sc.TargetPath as string ?? "", sc.Arguments as string ?? "");
            }
            catch { return ("", ""); }
        }

        public static string DetectLeProcPath()
        {
            var cfgPath = SharedWebViewEnv.Config.LeProcPath;
            if (!string.IsNullOrWhiteSpace(cfgPath) && File.Exists(cfgPath))
                return cfgPath;

            string[] candidates =
            {
                Path.Combine(AppContext.BaseDirectory, "LocaleEmulator", "LEProc.exe"),
                Path.Combine(AppContext.BaseDirectory, "LEProc.exe"),
                @"C:\tool\Locale.Emulator\LEProc.exe",
                @"C:\tool\LocaleEmulator\LEProc.exe",
                @"C:\Program Files\Locale Emulator\LEProc.exe",
                @"C:\Program Files (x86)\Locale Emulator\LEProc.exe"
            };
            return candidates.FirstOrDefault(File.Exists) ?? "";
        }

        private static (string file, string args) SplitCommandLine(string cmd)
        {
            cmd = (cmd ?? "").Trim();
            if (string.IsNullOrEmpty(cmd)) return ("", "");
            if (cmd.StartsWith("\""))
            {
                int end = cmd.IndexOf('"', 1);
                if (end > 1)
                    return (cmd.Substring(1, end - 1), cmd.Substring(end + 1).Trim());
            }
            int sp = cmd.IndexOf(' ');
            if (sp > 0)
                return (cmd.Substring(0, sp), cmd.Substring(sp + 1).Trim());
            return (cmd, "");
        }

        public static void LaunchAndWatch(
            GameRecord game,
            Action<string> log,
            Action<uint, long, bool> onReadyToAttach)
        {
            if (game == null || string.IsNullOrWhiteSpace(game.ExePath) || !File.Exists(game.ExePath))
                throw new FileNotFoundException($"找不到游戏 EXE: {game?.ExePath}");

            string exe = game.ExePath;
            string dir = Path.GetDirectoryName(exe) ?? AppContext.BaseDirectory;
            string exeNameNoExt = Path.GetFileNameWithoutExtension(exe);
            string extraArgs = game.LaunchArgs ?? "";
            string leProc = DetectLeProcPath();
            string profile = !string.IsNullOrWhiteSpace(game.LeProfile) ? game.LeProfile : (SharedWebViewEnv.Config.DefaultLeProfile ?? "");

            string template = !string.IsNullOrWhiteSpace(game.CustomLaunchCmd)
                ? game.CustomLaunchCmd
                : (game.UseLe ? SharedWebViewEnv.Config.DefaultLaunchTemplate : "");

            ProcessStartInfo psi;
            if (!string.IsNullOrWhiteSpace(template))
            {
                string expanded = template
                    .Replace("{exe}", exe)
                    .Replace("{dir}", dir)
                    .Replace("{args}", extraArgs)
                    .Replace("{le}", leProc)
                    .Replace("{profile}", profile)
                    .Trim();
                var (f, a) = SplitCommandLine(expanded);
                if (string.IsNullOrEmpty(f))
                    throw new InvalidOperationException("自定义启动命令无效");
                psi = new ProcessStartInfo
                {
                    FileName = f,
                    Arguments = a,
                    WorkingDirectory = dir,
                    UseShellExecute = true
                };
                log?.Invoke($"按自定义模板启动: {f} {a}");
            }
            else if (game.UseLe)
            {
                if (string.IsNullOrEmpty(leProc) || !File.Exists(leProc))
                    throw new FileNotFoundException("未找到 LEProc.exe，请在「设置中心」中配置 Locale Emulator 路径");
                string args = string.IsNullOrWhiteSpace(profile)
                    ? $"-run \"{exe}\" {extraArgs}".Trim()
                    : $"-runas \"{profile}\" \"{exe}\" {extraArgs}".Trim();
                psi = new ProcessStartInfo
                {
                    FileName = leProc,
                    Arguments = args,
                    WorkingDirectory = dir,
                    UseShellExecute = true
                };
                log?.Invoke($"使用 Locale Emulator 启动: {Path.GetFileName(exe)}");
            }
            else
            {
                psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = extraArgs,
                    WorkingDirectory = dir,
                    UseShellExecute = true
                };
                log?.Invoke($"直接启动游戏: {Path.GetFileName(exe)}");
            }

            var existingPids = new HashSet<uint>();
            foreach (var ep in Process.GetProcessesByName(exeNameNoExt))
            {
                using (ep) existingPids.Add((uint)ep.Id);
            }

            Process.Start(psi)?.Dispose();
            GameDb.UpdateLastPlayed(game.Id);

            if (!SharedWebViewEnv.Config.AutoAttachLaunchedGame) return;

            Task.Run(async () =>
            {
                for (int i = 0; i < 60; i++)
                {
                    await Task.Delay(450);
                    try
                    {
                        var procs = Process.GetProcessesByName(exeNameNoExt);
                        try
                        {
                            foreach (var p in procs)
                            {
                                uint pid = (uint)p.Id;
                                if (existingPids.Contains(pid)) continue;
                                long hwnd = Win32.FindWindowByPid(pid);
                                if (hwnd == 0) continue;
                                bool is64 = NativeInjector.IsProcess64Bit(pid);
                                onReadyToAttach?.Invoke(pid, hwnd, is64);
                                return;
                            }
                        }
                        finally
                        {
                            foreach (var p in procs) p.Dispose();
                        }
                    }
                    catch { }
                }
                log?.Invoke("[提示] 超时未检测到游戏主窗口，可在 Hook 工作台手动附加");
            });
        }
    }
}