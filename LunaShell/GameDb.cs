using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Data.Sqlite;

namespace LunaShell
{
    public class GameRecord
    {
        private string _cachedCoverPath;
        private ImageSource _cachedCoverImage;

        public long Id { get; set; }
        public string Title { get; set; } = "";
        public string AltTitle { get; set; } = "";
        public string ExePath { get; set; } = "";
        public string ExeName { get; set; } = "";
        public string LaunchArgs { get; set; } = "";
        public bool UseLe { get; set; } = true;
        public string LeProfile { get; set; } = "";
        public string CustomLaunchCmd { get; set; } = "";
        public string VndbId { get; set; } = "";
        public string Developer { get; set; } = "";
        public string Released { get; set; } = "";
        public string CoverPath { get; set; } = "";
        public string Description { get; set; } = "";
        public string ScriptFile { get; set; } = "";
        public string LastPlayedAt { get; set; } = "";
        public string CreatedAt { get; set; } = "";
        public int LineCount { get; set; }

        public string Subtitle => !string.IsNullOrWhiteSpace(AltTitle) ? AltTitle : ExeName;
        public string LaunchBadge => !string.IsNullOrWhiteSpace(CustomLaunchCmd) ? "自定义" : (UseLe ? "LE转区" : "直启");
        public string MetaLine => string.Join(" · ", new[] { Developer, Released, $"{LineCount} 句" }.Where(x => !string.IsNullOrWhiteSpace(x)));

        public ImageSource CoverImage
        {
            get
            {
                string full = ResolvePath(CoverPath);
                if (string.IsNullOrEmpty(full) || !File.Exists(full)) return null;
                if (_cachedCoverPath == full && _cachedCoverImage != null) return _cachedCoverImage;
                try
                {
                    var bmp = new BitmapImage();
                    bmp.BeginInit();
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
                    bmp.UriSource = new Uri(full, UriKind.Absolute);
                    bmp.DecodePixelWidth = 220;
                    bmp.EndInit();
                    bmp.Freeze();
                    _cachedCoverPath = full;
                    _cachedCoverImage = bmp;
                    return bmp;
                }
                catch { return null; }
            }
        }

        public static string ResolvePath(string p)
        {
            if (string.IsNullOrWhiteSpace(p)) return "";
            return Path.IsPathRooted(p) ? p : Path.Combine(AppContext.BaseDirectory, p);
        }
    }

    public class DbLine
    {
        public long Id { get; set; }
        public long GameId { get; set; }
        public string GameTitle { get; set; } = "";
        public DateTime TimeUtc { get; set; }
        public string Speaker { get; set; } = "";
        public string Text { get; set; } = "";
        public string RawText { get; set; } = "";
        public string HookCode { get; set; } = "";
        public string HookName { get; set; } = "";
    }

    public static class GameDb
    {
        private static readonly object _lock = new object();
        private static bool _inited;

        public static string DataDir => Path.Combine(AppContext.BaseDirectory, "data");
        public static string CoversDir => Path.Combine(DataDir, "covers");
        public static string DbPath => Path.Combine(DataDir, "lunashell.db");
        private static string ConnStr => $"Data Source={DbPath}";

        public static void Init()
        {
            lock (_lock)
            {
                if (_inited) return;
                Directory.CreateDirectory(DataDir);
                Directory.CreateDirectory(CoversDir);
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
PRAGMA journal_mode=WAL;
CREATE TABLE IF NOT EXISTS games (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    title TEXT NOT NULL,
    alt_title TEXT NOT NULL DEFAULT '',
    exe_path TEXT NOT NULL DEFAULT '',
    exe_name TEXT NOT NULL DEFAULT '',
    launch_args TEXT NOT NULL DEFAULT '',
    use_le INTEGER NOT NULL DEFAULT 1,
    le_profile TEXT NOT NULL DEFAULT '',
    custom_launch_cmd TEXT NOT NULL DEFAULT '',
    vndb_id TEXT NOT NULL DEFAULT '',
    developer TEXT NOT NULL DEFAULT '',
    released TEXT NOT NULL DEFAULT '',
    cover_path TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '',
    script_file TEXT NOT NULL DEFAULT '',
    last_played_at TEXT NOT NULL DEFAULT '',
    created_at TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS idx_games_exe_name ON games(exe_name);
CREATE TABLE IF NOT EXISTS lines (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    game_id INTEGER NOT NULL DEFAULT 0,
    game_title TEXT NOT NULL DEFAULT '',
    time_utc TEXT NOT NULL,
    speaker TEXT NOT NULL DEFAULT '',
    text TEXT NOT NULL,
    raw_text TEXT NOT NULL DEFAULT '',
    hook_code TEXT NOT NULL DEFAULT '',
    hook_name TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS idx_lines_game_id ON lines(game_id, id DESC);
";
                cmd.ExecuteNonQuery();
                _inited = true;
            }
        }

        private static GameRecord ReadGame(SqliteDataReader r) => new GameRecord
        {
            Id = r.GetInt64(0),
            Title = r.GetString(1),
            AltTitle = r.GetString(2),
            ExePath = r.GetString(3),
            ExeName = r.GetString(4),
            LaunchArgs = r.GetString(5),
            UseLe = r.GetInt64(6) != 0,
            LeProfile = r.GetString(7),
            CustomLaunchCmd = r.GetString(8),
            VndbId = r.GetString(9),
            Developer = r.GetString(10),
            Released = r.GetString(11),
            CoverPath = r.GetString(12),
            Description = r.GetString(13),
            ScriptFile = r.GetString(14),
            LastPlayedAt = r.GetString(15),
            CreatedAt = r.GetString(16),
            LineCount = r.FieldCount > 17 ? r.GetInt32(17) : 0
        };

        public static List<GameRecord> ListGames()
        {
            Init();
            var list = new List<GameRecord>();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
SELECT g.id, g.title, g.alt_title, g.exe_path, g.exe_name, g.launch_args,
       g.use_le, g.le_profile, g.custom_launch_cmd, g.vndb_id, g.developer,
       g.released, g.cover_path, g.description, g.script_file, g.last_played_at, g.created_at,
       (SELECT COUNT(*) FROM lines l WHERE l.game_id = g.id) AS line_count
FROM games g
ORDER BY CASE WHEN g.last_played_at = '' THEN 1 ELSE 0 END, g.last_played_at DESC, g.id DESC;";
                using var r = cmd.ExecuteReader();
                while (r.Read()) list.Add(ReadGame(r));
            }
            return list;
        }

        public static GameRecord FindGameByExe(string exePath, string exeName)
        {
            Init();
            var games = ListGames();
            if (!string.IsNullOrWhiteSpace(exePath))
            {
                var byPath = games.FirstOrDefault(g => string.Equals(g.ExePath, exePath, StringComparison.OrdinalIgnoreCase));
                if (byPath != null) return byPath;
            }
            if (!string.IsNullOrWhiteSpace(exeName))
            {
                var byName = games.FirstOrDefault(g => string.Equals(g.ExeName, exeName, StringComparison.OrdinalIgnoreCase));
                if (byName != null) return byName;
            }
            return null;
        }

        public static long UpsertGame(GameRecord g)
        {
            Init();
            if (string.IsNullOrWhiteSpace(g.ExeName) && !string.IsNullOrWhiteSpace(g.ExePath))
                g.ExeName = Path.GetFileName(g.ExePath);
            if (string.IsNullOrWhiteSpace(g.Title))
                g.Title = string.IsNullOrWhiteSpace(g.ExeName) ? "Untitled Game" : Path.GetFileNameWithoutExtension(g.ExeName);
            if (string.IsNullOrWhiteSpace(g.CreatedAt))
                g.CreatedAt = DateTime.UtcNow.ToString("o");

            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                if (g.Id <= 0)
                {
                    cmd.CommandText = @"
INSERT INTO games (title, alt_title, exe_path, exe_name, launch_args, use_le, le_profile, custom_launch_cmd,
                   vndb_id, developer, released, cover_path, description, script_file, last_played_at, created_at)
VALUES ($title, $alt, $ep, $en, $la, $ule, $lep, $clc, $vid, $dev, $rel, $cp, $desc, $sf, $lpa, $ca);
SELECT last_insert_rowid();";
                }
                else
                {
                    cmd.CommandText = @"
UPDATE games SET title=$title, alt_title=$alt, exe_path=$ep, exe_name=$en, launch_args=$la,
    use_le=$ule, le_profile=$lep, custom_launch_cmd=$clc, vndb_id=$vid, developer=$dev,
    released=$rel, cover_path=$cp, description=$desc, script_file=$sf, last_played_at=$lpa
WHERE id=$id;
SELECT $id;";
                    cmd.Parameters.AddWithValue("$id", g.Id);
                }
                cmd.Parameters.AddWithValue("$title", g.Title ?? "");
                cmd.Parameters.AddWithValue("$alt", g.AltTitle ?? "");
                cmd.Parameters.AddWithValue("$ep", g.ExePath ?? "");
                cmd.Parameters.AddWithValue("$en", g.ExeName ?? "");
                cmd.Parameters.AddWithValue("$la", g.LaunchArgs ?? "");
                cmd.Parameters.AddWithValue("$ule", g.UseLe ? 1 : 0);
                cmd.Parameters.AddWithValue("$lep", g.LeProfile ?? "");
                cmd.Parameters.AddWithValue("$clc", g.CustomLaunchCmd ?? "");
                cmd.Parameters.AddWithValue("$vid", g.VndbId ?? "");
                cmd.Parameters.AddWithValue("$dev", g.Developer ?? "");
                cmd.Parameters.AddWithValue("$rel", g.Released ?? "");
                cmd.Parameters.AddWithValue("$cp", g.CoverPath ?? "");
                cmd.Parameters.AddWithValue("$desc", g.Description ?? "");
                cmd.Parameters.AddWithValue("$sf", g.ScriptFile ?? "");
                cmd.Parameters.AddWithValue("$lpa", g.LastPlayedAt ?? "");
                cmd.Parameters.AddWithValue("$ca", g.CreatedAt ?? "");
                g.Id = Convert.ToInt64(cmd.ExecuteScalar());
                return g.Id;
            }
        }

        public static void UpdateLastPlayed(long id)
        {
            if (id <= 0) return;
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE games SET last_played_at = $t WHERE id = $id;";
                cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteGame(long id)
        {
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM games WHERE id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static long InsertLine(long gameId, string gameTitle, string speaker, string text, string rawText, string hookCode, string hookName)
        {
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
INSERT INTO lines (game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name)
VALUES ($gid, $gt, $t, $sp, $tx, $raw, $hc, $hn);
SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$gid", gameId);
                cmd.Parameters.AddWithValue("$gt", gameTitle ?? "");
                cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
                cmd.Parameters.AddWithValue("$sp", speaker ?? "");
                cmd.Parameters.AddWithValue("$tx", text ?? "");
                cmd.Parameters.AddWithValue("$raw", rawText ?? "");
                cmd.Parameters.AddWithValue("$hc", hookCode ?? "");
                cmd.Parameters.AddWithValue("$hn", hookName ?? "");
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        public static List<DbLine> QueryLines(long? gameId, string keyword, int limit = 1000)
        {
            Init();
            var list = new List<DbLine>();
            keyword = (keyword ?? "").Trim();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                var sb = new StringBuilder("SELECT id, game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name FROM lines WHERE 1=1");
                if (gameId.HasValue && gameId.Value > 0)
                {
                    sb.Append(" AND game_id = $gid");
                    cmd.Parameters.AddWithValue("$gid", gameId.Value);
                }
                if (!string.IsNullOrEmpty(keyword))
                {
                    sb.Append(" AND (text LIKE $kw OR speaker LIKE $kw)");
                    cmd.Parameters.AddWithValue("$kw", $"%{keyword}%");
                }
                sb.Append(" ORDER BY id DESC LIMIT $lim;");
                cmd.Parameters.AddWithValue("$lim", limit);
                cmd.CommandText = sb.ToString();
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    DateTime.TryParse(r.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt);
                    list.Add(new DbLine
                    {
                        Id = r.GetInt64(0),
                        GameId = r.GetInt64(1),
                        GameTitle = r.GetString(2),
                        TimeUtc = dt == default ? DateTime.UtcNow : dt,
                        Speaker = r.GetString(4),
                        Text = r.GetString(5),
                        RawText = r.GetString(6),
                        HookCode = r.GetString(7),
                        HookName = r.GetString(8)
                    });
                }
            }
            return list;
        }

        public static void UpdateLine(long id, string speaker, string text)
        {
            if (id <= 0) return;
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "UPDATE lines SET speaker = $sp, text = $tx WHERE id = $id;";
                cmd.Parameters.AddWithValue("$sp", speaker ?? "");
                cmd.Parameters.AddWithValue("$tx", text ?? "");
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static void DeleteLine(long id)
        {
            if (id <= 0) return;
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM lines WHERE id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static List<DbLine> QueryLinesForGameAsc(long gameId)
        {
            Init();
            var list = new List<DbLine>();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT id, game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name FROM lines WHERE game_id = $gid ORDER BY id ASC;";
                cmd.Parameters.AddWithValue("$gid", gameId);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    DateTime.TryParse(r.GetString(3), null, System.Globalization.DateTimeStyles.RoundtripKind, out var dt);
                    list.Add(new DbLine
                    {
                        Id = r.GetInt64(0),
                        GameId = r.GetInt64(1),
                        GameTitle = r.GetString(2),
                        TimeUtc = dt == default ? DateTime.UtcNow : dt,
                        Speaker = r.GetString(4),
                        Text = r.GetString(5),
                        RawText = r.GetString(6),
                        HookCode = r.GetString(7),
                        HookName = r.GetString(8)
                    });
                }
            }
            return list;
        }

        public static void ClearLines(long? gameId)
        {
            Init();
            lock (_lock)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                if (gameId.HasValue && gameId.Value > 0)
                {
                    cmd.CommandText = "DELETE FROM lines WHERE game_id = $gid;";
                    cmd.Parameters.AddWithValue("$gid", gameId.Value);
                }
                else
                {
                    cmd.CommandText = "DELETE FROM lines;";
                }
                cmd.ExecuteNonQuery();
            }
        }

        public static void ExportLinesTxt(string path, long? gameId)
        {
            var rows = QueryLines(gameId, "", 100000);
            rows.Reverse();
            var lines = rows.Select(i =>
            {
                string t = i.TimeUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
                string sp = string.IsNullOrEmpty(i.Speaker) ? "" : $"[{i.Speaker}] ";
                return $"[{t}] {sp}{i.Text.Replace("\r", "").Replace("\n", " ")}";
            });
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
        }
    }
}