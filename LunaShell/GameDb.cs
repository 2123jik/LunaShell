using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace LunaShell
{
    public static class GameDb
    {
        internal static readonly object SyncRoot = new object();
        private static bool _inited;

        public static string DataDir => Path.Combine(AppContext.BaseDirectory, "data");
        public static string CoversDir => Path.Combine(DataDir, "covers");
        public static string DbPath => Path.Combine(DataDir, "lunashell.db");
        internal static string ConnStr => $"Data Source={DbPath}";

        public static void Init()
        {
            lock (SyncRoot)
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
    title TEXT NOT NULL, alt_title TEXT NOT NULL DEFAULT '',
    exe_path TEXT NOT NULL DEFAULT '', exe_name TEXT NOT NULL DEFAULT '',
    launch_args TEXT NOT NULL DEFAULT '', use_le INTEGER NOT NULL DEFAULT 1,
    le_profile TEXT NOT NULL DEFAULT '', custom_launch_cmd TEXT NOT NULL DEFAULT '',
    vndb_id TEXT NOT NULL DEFAULT '', developer TEXT NOT NULL DEFAULT '',
    released TEXT NOT NULL DEFAULT '', cover_path TEXT NOT NULL DEFAULT '',
    description TEXT NOT NULL DEFAULT '', script_file TEXT NOT NULL DEFAULT '',
    last_played_at TEXT NOT NULL DEFAULT '', created_at TEXT NOT NULL DEFAULT '',
    custom_width INTEGER NOT NULL DEFAULT 0, custom_height INTEGER NOT NULL DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_games_exe_name ON games(exe_name);
CREATE TABLE IF NOT EXISTS lines (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    game_id INTEGER NOT NULL DEFAULT 0, game_title TEXT NOT NULL DEFAULT '',
    time_utc TEXT NOT NULL, speaker TEXT NOT NULL DEFAULT '',
    text TEXT NOT NULL, raw_text TEXT NOT NULL DEFAULT '',
    hook_code TEXT NOT NULL DEFAULT '', hook_name TEXT NOT NULL DEFAULT '',
    speaker_hint TEXT NOT NULL DEFAULT ''
);
CREATE INDEX IF NOT EXISTS idx_lines_game_id ON lines(game_id, id DESC);";
                cmd.ExecuteNonQuery();
                EnsureColumn(conn, "games", "custom_width", "INTEGER NOT NULL DEFAULT 0");
                EnsureColumn(conn, "games", "custom_height", "INTEGER NOT NULL DEFAULT 0");
                EnsureColumn(conn, "lines", "speaker_hint", "TEXT NOT NULL DEFAULT ''");
                _inited = true;
            }
        }

        private static void EnsureColumn(SqliteConnection conn, string table, string col, string defSql)
        {
            try
            {
                using var c = conn.CreateCommand();
                c.CommandText = $"ALTER TABLE {table} ADD COLUMN {col} {defSql};";
                c.ExecuteNonQuery();
            }
            catch { }
        }

        private static GameRecord ReadGame(SqliteDataReader r) => new GameRecord
        {
            Id = r.GetInt64(0), Title = r.GetString(1), AltTitle = r.GetString(2),
            ExePath = r.GetString(3), ExeName = r.GetString(4), LaunchArgs = r.GetString(5),
            UseLe = r.GetInt64(6) != 0, LeProfile = r.GetString(7), CustomLaunchCmd = r.GetString(8),
            VndbId = r.GetString(9), Developer = r.GetString(10), Released = r.GetString(11),
            CoverPath = r.GetString(12), Description = r.GetString(13), ScriptFile = r.GetString(14),
            LastPlayedAt = r.GetString(15), CreatedAt = r.GetString(16),
            CustomWidth = r.GetInt32(17), CustomHeight = r.GetInt32(18),
            LineCount = r.FieldCount > 19 ? r.GetInt32(19) : 0
        };

        public static List<GameRecord> ListGames()
        {
            Init();
            var list = new List<GameRecord>();
            lock (SyncRoot)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
SELECT g.id, g.title, g.alt_title, g.exe_path, g.exe_name, g.launch_args,
       g.use_le, g.le_profile, g.custom_launch_cmd, g.vndb_id, g.developer,
       g.released, g.cover_path, g.description, g.script_file, g.last_played_at, g.created_at,
       g.custom_width, g.custom_height,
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
            return !string.IsNullOrWhiteSpace(exeName)
                ? games.FirstOrDefault(g => string.Equals(g.ExeName, exeName, StringComparison.OrdinalIgnoreCase))
                : null;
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

            lock (SyncRoot)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = g.Id <= 0
                    ? @"INSERT INTO games (title, alt_title, exe_path, exe_name, launch_args, use_le, le_profile, custom_launch_cmd,
                        vndb_id, developer, released, cover_path, description, script_file, last_played_at, created_at, custom_width, custom_height)
                        VALUES ($title, $alt, $ep, $en, $la, $ule, $lep, $clc, $vid, $dev, $rel, $cp, $desc, $sf, $lpa, $ca, $cw, $ch);
                        SELECT last_insert_rowid();"
                    : @"UPDATE games SET title=$title, alt_title=$alt, exe_path=$ep, exe_name=$en, launch_args=$la,
                        use_le=$ule, le_profile=$lep, custom_launch_cmd=$clc, vndb_id=$vid, developer=$dev,
                        released=$rel, cover_path=$cp, description=$desc, script_file=$sf, last_played_at=$lpa,
                        custom_width=$cw, custom_height=$ch WHERE id=$id; SELECT $id;";
                if (g.Id > 0) cmd.Parameters.AddWithValue("$id", g.Id);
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
                cmd.Parameters.AddWithValue("$cw", g.CustomWidth);
                cmd.Parameters.AddWithValue("$ch", g.CustomHeight);
                g.Id = Convert.ToInt64(cmd.ExecuteScalar());
                return g.Id;
            }
        }

        public static void UpdateLastPlayed(long id)
        {
            if (id <= 0) return;
            Init();
            lock (SyncRoot)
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
            lock (SyncRoot)
            {
                using var conn = new SqliteConnection(ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM games WHERE id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }
    }
}