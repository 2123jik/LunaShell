using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Dapper;

namespace LunaShell
{
    public static class LineDb
    {
        public static long InsertLine(long gameId, string gameTitle, string speaker, string text, string rawText, string hookCode, string hookName, string speakerHint = "")
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                return conn.ExecuteScalar<long>(@"
INSERT INTO lines (game_id, game_title, time_utc, speaker, text, raw_text, hook_code, hook_name, speaker_hint)
VALUES (@gid, @gt, @t, @sp, @tx, @raw, @hc, @hn, @sh);
SELECT last_insert_rowid();",
                    new
                    {
                        gid = gameId, gt = gameTitle ?? "", t = DateTime.UtcNow,
                        sp = speaker ?? "", tx = text ?? "", raw = rawText ?? "",
                        hc = hookCode ?? "", hn = hookName ?? "", sh = speakerHint ?? ""
                    });
            }
        }

        public static List<DbLine> QueryLines(long? gameId, string keyword, int limit = 1000)
        {
            GameDb.Init();
            keyword = (keyword ?? "").Trim();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                var sb = new StringBuilder("SELECT * FROM lines WHERE 1=1");
                if (gameId.HasValue && gameId.Value > 0) sb.Append(" AND game_id = @gid");
                if (!string.IsNullOrEmpty(keyword)) sb.Append(" AND (text LIKE @kw OR speaker LIKE @kw)");
                sb.Append(" ORDER BY id DESC LIMIT @lim;");
                return conn.Query<DbLine>(sb.ToString(), new { gid = gameId ?? 0, kw = $"%{keyword}%", lim = limit }).AsList();
            }
        }

        public static void UpdateLine(long id, string speaker, string text)
        {
            if (id <= 0) return;
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                conn.Execute("UPDATE lines SET speaker = @sp, text = @tx WHERE id = @id;", new { sp = speaker ?? "", tx = text ?? "", id });
            }
        }

        public static void DeleteLine(long id)
        {
            if (id <= 0) return;
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                conn.Execute("DELETE FROM lines WHERE id = @id;", new { id });
            }
        }

        public static void ApplyBatchChanges(IEnumerable<(long id, string speaker, string text)> updates, IEnumerable<long> deletes)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                using var tx = conn.BeginTransaction();
                foreach (var (id, speaker, text) in updates)
                    conn.Execute("UPDATE lines SET speaker = @sp, text = @tx WHERE id = @id;", new { sp = speaker ?? "", tx = text ?? "", id }, tx);
                foreach (var id in deletes)
                    conn.Execute("DELETE FROM lines WHERE id = @id;", new { id }, tx);
                tx.Commit();
            }
        }

        public static List<DbLine> QueryLinesForGameAsc(long gameId)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                return conn.Query<DbLine>("SELECT * FROM lines WHERE game_id = @gid ORDER BY id ASC;", new { gid = gameId }).AsList();
            }
        }

        public static List<DbLine> QueryRecentByGame(long gameId, int limit = 500)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                return conn.Query<DbLine>("SELECT * FROM lines WHERE game_id = @gid ORDER BY id DESC LIMIT @lim;", new { gid = gameId, lim = limit }).AsList();
            }
        }

        public static List<long> ListGameIds()
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                return conn.Query<long>("SELECT DISTINCT game_id FROM lines ORDER BY game_id ASC;").AsList();
            }
        }

        public static void ClearLines(long? gameId)
        {
            GameDb.Init();
            lock (GameDb.SyncRoot)
            {
                using var conn = GameDb.OpenConnection();
                if (gameId.HasValue && gameId.Value > 0)
                    conn.Execute("DELETE FROM lines WHERE game_id = @gid;", new { gid = gameId.Value });
                else
                    conn.Execute("DELETE FROM lines;");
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