using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using Dapper;
using Microsoft.Data.Sqlite;

namespace LunaShell
{
    internal sealed class SqliteUtcDateTimeHandler : SqlMapper.TypeHandler<DateTime>
    {
        public override void SetValue(IDbDataParameter parameter, DateTime value)
            => parameter.Value = value.ToUniversalTime().ToString("o");

        public override DateTime Parse(object value)
        {
            if (value is DateTime dt)
                return dt.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : dt;
            return DateTime.TryParse(value?.ToString(), null, DateTimeStyles.RoundtripKind, out var parsed)
                ? parsed
                : DateTime.UtcNow;
        }
    }

    public static class GameDb
    {
        internal static readonly object SyncRoot = new object();
        private static bool _inited;

        public static string DataDir => Path.Combine(AppContext.BaseDirectory, "data");
        public static string CoversDir => Path.Combine(DataDir, "covers");
        public static string DbPath => Path.Combine(DataDir, "lunashell.db");
        internal static string ConnStr => $"Data Source={DbPath}";

        internal static SqliteConnection OpenConnection()
        {
            var conn = new SqliteConnection(ConnStr);
            conn.Open();
            return conn;
        }

        public static void Init()
        {
            lock (SyncRoot)
            {
                if (_inited) return;
                DefaultTypeMap.MatchNamesWithUnderscores = true;
                SqlMapper.AddTypeHandler(new SqliteUtcDateTimeHandler());
                Directory.CreateDirectory(DataDir);
                Directory.CreateDirectory(CoversDir);
                using var conn = OpenConnection();
                conn.Execute(@"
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
CREATE INDEX IF NOT EXISTS idx_lines_game_id ON lines(game_id, id DESC);");
                EnsureColumn(conn, "games", "custom_width", "INTEGER NOT NULL DEFAULT 0");
                EnsureColumn(conn, "games", "custom_height", "INTEGER NOT NULL DEFAULT 0");
                EnsureColumn(conn, "lines", "speaker_hint", "TEXT NOT NULL DEFAULT ''");
                _inited = true;
            }
        }

        private static void EnsureColumn(SqliteConnection conn, string table, string col, string defSql)
        {
            try { conn.Execute($"ALTER TABLE {table} ADD COLUMN {col} {defSql};"); }
            catch { }
        }

        public static List<GameRecord> ListGames()
        {
            Init();
            lock (SyncRoot)
            {
                using var conn = OpenConnection();
                return conn.Query<GameRecord>(@"
SELECT g.*, (SELECT COUNT(*) FROM lines l WHERE l.game_id = g.id) AS line_count
FROM games g
ORDER BY CASE WHEN g.last_played_at = '' THEN 1 ELSE 0 END, g.last_played_at DESC, g.id DESC;").AsList();
            }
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

            g.Title ??= ""; g.AltTitle ??= ""; g.ExePath ??= ""; g.ExeName ??= "";
            g.LaunchArgs ??= ""; g.LeProfile ??= ""; g.CustomLaunchCmd ??= "";
            g.VndbId ??= ""; g.Developer ??= ""; g.Released ??= "";
            g.CoverPath ??= ""; g.Description ??= ""; g.ScriptFile ??= "";
            g.LastPlayedAt ??= "";

            lock (SyncRoot)
            {
                using var conn = OpenConnection();
                string sql = g.Id <= 0
                    ? @"INSERT INTO games (title, alt_title, exe_path, exe_name, launch_args, use_le, le_profile, custom_launch_cmd,
                        vndb_id, developer, released, cover_path, description, script_file, last_played_at, created_at, custom_width, custom_height)
                        VALUES (@Title, @AltTitle, @ExePath, @ExeName, @LaunchArgs, @UseLe, @LeProfile, @CustomLaunchCmd,
                        @VndbId, @Developer, @Released, @CoverPath, @Description, @ScriptFile, @LastPlayedAt, @CreatedAt, @CustomWidth, @CustomHeight);
                        SELECT last_insert_rowid();"
                    : @"UPDATE games SET title=@Title, alt_title=@AltTitle, exe_path=@ExePath, exe_name=@ExeName, launch_args=@LaunchArgs,
                        use_le=@UseLe, le_profile=@LeProfile, custom_launch_cmd=@CustomLaunchCmd, vndb_id=@VndbId, developer=@Developer,
                        released=@Released, cover_path=@CoverPath, description=@Description, script_file=@ScriptFile, last_played_at=@LastPlayedAt,
                        custom_width=@CustomWidth, custom_height=@CustomHeight WHERE id=@Id; SELECT @Id;";
                g.Id = conn.ExecuteScalar<long>(sql, g);
                return g.Id;
            }
        }

        public static void UpdateLastPlayed(long id)
        {
            if (id <= 0) return;
            Init();
            lock (SyncRoot)
            {
                using var conn = OpenConnection();
                conn.Execute("UPDATE games SET last_played_at = @t WHERE id = @id;", new { t = DateTime.UtcNow.ToString("o"), id });
            }
        }

        public static void DeleteGame(long id)
        {
            Init();
            lock (SyncRoot)
            {
                using var conn = OpenConnection();
                conn.Execute("DELETE FROM games WHERE id = @id;", new { id });
            }
        }
    }
}