using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Microsoft.Data.Sqlite;

namespace LunaShell
{
    public static class LineDb
    {
        private static DbLine ReadLine(SqliteDataReader r)
        {
            DateTime.TryParse(r.GetString(3), null, DateTimeStyles.RoundtripKind, out var dt);
            return new DbLine
            {
                Id = r.GetInt64(0),
                GameId = r.GetInt64(1),
                GameTitle = r.GetString(2),
                TimeUtc = dt == default ? DateTime.UtcNow : dt,
                Speaker = r.GetString(4),
                Text = r.GetString(5),
                RawText = r.GetString(6),
                HookCode = r.GetString(7),
                HookName = r.GetString(8),
                SpeakerHint = r.FieldCount > 9 ? r.GetString(9) : ""
            };
        }

        public static long InsertLine(long gameId, string gameTitle, string speaker, string text, string rawText, string hookCode, string hookName, string speakerHint = "")
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = new SqliteConnection(GameDb.ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
INSERT INTO lines (game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name, speaker_hint)
VALUES ($gid, $gt, $t, $sp, $tx, $raw, $hc, $hn, $sh);
SELECT last_insert_rowid();";
                cmd.Parameters.AddWithValue("$gid", gameId);
                cmd.Parameters.AddWithValue("$gt", gameTitle ?? "");
                cmd.Parameters.AddWithValue("$t", DateTime.UtcNow.ToString("o"));
                cmd.Parameters.AddWithValue("$sp", speaker ?? "");
                cmd.Parameters.AddWithValue("$tx", text ?? "");
                cmd.Parameters.AddWithValue("$raw", rawText ?? "");
                cmd.Parameters.AddWithValue("$hc", hookCode ?? "");
                cmd.Parameters.AddWithValue("$hn", hookName ?? "");
                cmd.Parameters.AddWithValue("$sh", speakerHint ?? "");
                return Convert.ToInt64(cmd.ExecuteScalar());
            }
        }

        public static List<DbLine> QueryLines(long? gameId, string keyword, int limit = 1000)
        {
            GameDb.Init();
            var list = new List<DbLine>();
            keyword = (keyword ?? "").Trim();
            lock (GameDb.SyncRoot)
            {
                using var conn = new SqliteConnection(GameDb.ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                var sb = new StringBuilder("SELECT id, game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name, speaker_hint FROM lines WHERE 1=1");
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
                while (r.Read()) list.Add(ReadLine(r));
            }
            return list;
        }

        public static void UpdateLine(long id, string speaker, string text)
        {
            if (id <= 0) return;
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = new SqliteConnection(GameDb.ConnStr);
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
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = new SqliteConnection(GameDb.ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "DELETE FROM lines WHERE id = $id;";
                cmd.Parameters.AddWithValue("$id", id);
                cmd.ExecuteNonQuery();
            }
        }

        public static List<DbLine> QueryLinesForGameAsc(long gameId)
        {
            GameDb.Init();
            var list = new List<DbLine>();
            lock (GameDb.SyncRoot)
            {
                using var conn = new SqliteConnection(GameDb.ConnStr);
                conn.Open();
                using var cmd = conn.CreateCommand();
                cmd.CommandText = "SELECT id, game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name, speaker_hint FROM lines WHERE game_id = $gid ORDER BY id ASC;";
                cmd.Parameters.AddWithValue("$gid", gameId);
                using var r = cmd.ExecuteReader();
                while (r.Read()) list.Add(ReadLine(r));
            }
            return list;
        }

        public static void ClearLines(long? gameId)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = new SqliteConnection(GameDb.ConnStr);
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