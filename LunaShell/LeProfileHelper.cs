using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace LunaShell
{
    public class LeProfileEntry
    {
        public string Name { get; set; } = "";
        public string Guid { get; set; } = "";
        public string Display => string.IsNullOrEmpty(Name) ? Guid : $"{Name} ({Guid})";
        public override string ToString() => string.IsNullOrEmpty(Name) ? Guid : Name;
    }

    internal static class LeProfileHelper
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
                using var sc = WindowsShortcutFactory.WindowsShortcut.Load(lnkPath);
                return (sc.Path ?? "", sc.Arguments ?? "");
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
    }
}