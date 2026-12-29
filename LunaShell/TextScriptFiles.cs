using System;
using System.IO;
using System.Text;

namespace LunaShell
{
    internal static class TextScriptFiles
    {
        public static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static string ScriptsDir => Path.Combine(AppContext.BaseDirectory, "scripts");
        public static string GamesScriptsDir => Path.Combine(ScriptsDir, "games");
        public static string DefaultScriptPath => Path.Combine(ScriptsDir, "default.js");

        public static void EnsureDefaultScript()
        {
            Directory.CreateDirectory(ScriptsDir);
            Directory.CreateDirectory(GamesScriptsDir);
            if (!File.Exists(DefaultScriptPath))
                File.WriteAllText(DefaultScriptPath, TextScriptDefaults.DefaultScriptContent, Utf8NoBom);
        }

        public static string GetGameScriptCandidatePath(GameRecord game)
        {
            EnsureDefaultScript();
            if (game == null || game.Id <= 0) return Path.GetFullPath(DefaultScriptPath);
            string rel = !string.IsNullOrWhiteSpace(game.ScriptFile)
                ? game.ScriptFile
                : Path.Combine("scripts", "games", $"game_{game.Id}.js");
            string full = Path.IsPathRooted(rel) ? rel : Path.Combine(AppContext.BaseDirectory, rel);
            return Path.GetFullPath(full);
        }

        public static bool HasGameCustomScript(GameRecord game) =>
            game != null && game.Id > 0 && File.Exists(GetGameScriptCandidatePath(game));

        public static string GetGameScriptPath(GameRecord game, bool createIfMissing)
        {
            EnsureDefaultScript();
            if (game == null || game.Id <= 0) return Path.GetFullPath(DefaultScriptPath);
            string rel = !string.IsNullOrWhiteSpace(game.ScriptFile)
                ? game.ScriptFile
                : Path.Combine("scripts", "games", $"game_{game.Id}.js");
            string full = GetGameScriptCandidatePath(game);
            if (createIfMissing && !File.Exists(full))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(full));
                File.WriteAllText(full, TextScriptDefaults.GameScriptTemplate, Utf8NoBom);
                game.ScriptFile = rel;
                GameDb.UpsertGame(game);
            }
            return File.Exists(full) ? full : Path.GetFullPath(DefaultScriptPath);
        }

        public static string ReadDefaultScriptCode()
        {
            EnsureDefaultScript();
            return File.Exists(DefaultScriptPath) ? File.ReadAllText(DefaultScriptPath, Utf8NoBom) : TextScriptDefaults.DefaultScriptContent;
        }
    }
}