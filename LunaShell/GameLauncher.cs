using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using LunaHookCore;

namespace LunaShell
{
    public static class GameLauncher
    {
        public static List<LeProfileEntry> DetectLeProfiles(string leProcPath = null)
            => LeProfileHelper.DetectLeProfiles(leProcPath);

        public static (string target, string args) ResolveShortcut(string lnkPath)
            => LeProfileHelper.ResolveShortcut(lnkPath);

        public static string DetectLeProcPath()
            => LeProfileHelper.DetectLeProcPath();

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
                psi = new ProcessStartInfo { FileName = f, Arguments = a, WorkingDirectory = dir, UseShellExecute = true };
                log?.Invoke($"按自定义模板启动: {f} {a}");
            }
            else if (game.UseLe)
            {
                if (string.IsNullOrEmpty(leProc) || !File.Exists(leProc))
                    throw new FileNotFoundException("未找到 LEProc.exe，请在「设置中心」中配置 Locale Emulator 路径");
                string args = string.IsNullOrWhiteSpace(profile)
                    ? $"-run \"{exe}\" {extraArgs}".Trim()
                    : $"-runas \"{profile}\" \"{exe}\" {extraArgs}".Trim();
                psi = new ProcessStartInfo { FileName = leProc, Arguments = args, WorkingDirectory = dir, UseShellExecute = true };
                log?.Invoke($"使用 Locale Emulator 启动: {Path.GetFileName(exe)}");
            }
            else
            {
                psi = new ProcessStartInfo { FileName = exe, Arguments = extraArgs, WorkingDirectory = dir, UseShellExecute = true };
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