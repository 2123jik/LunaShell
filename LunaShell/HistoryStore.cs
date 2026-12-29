using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LunaShell
{
    public class HistoryEntry : ObservableObject
    {
        private string _speaker = "";
        private string _text = "";

        public long Id { get; set; }
        public long GameId { get; set; }
        public string GameTitle { get; set; } = "";
        public DateTime Time { get; set; }
        public string TimeText => Time.ToLocalTime().ToString("HH:mm:ss");

        public string Speaker
        {
            get => _speaker;
            set
            {
                if (SetProperty(ref _speaker, value ?? ""))
                    OnPropertyChanged(nameof(CopyText));
            }
        }

        public string Text
        {
            get => _text;
            set
            {
                if (SetProperty(ref _text, value ?? ""))
                {
                    OnPropertyChanged(nameof(Preview));
                    OnPropertyChanged(nameof(CopyText));
                }
            }
        }

        public string RawText { get; set; } = "";
        public string HookCode { get; set; } = "";
        public string Preview => Text.Replace("\r", "").Replace("\n", " ");
        public string CopyText => string.IsNullOrEmpty(Speaker) ? Text : $"{Speaker}: {Text}";
    }

    public class HistoryStore
    {
        private const int MaxMemoryEntries = 1000;
        private LineDeduper _deduper;
        private long _deduperGameId = -1;
        private int _deduperWindow;

        public ObservableCollection<HistoryEntry> Items { get; } = new ObservableCollection<HistoryEntry>();
        public int Offset { get; private set; }

        public event Action Changed;

        private void InvalidateDeduper()
        {
            _deduper = null;
            _deduperGameId = -1;
        }

        private LineDeduper EnsureDeduper(long gameId)
        {
            int win = Math.Clamp(SharedWebViewEnv.Config.DbDedupWindow, 20, 2000);
            if (_deduper == null || _deduperGameId != gameId || _deduperWindow != win)
            {
                _deduper = new LineDeduper(win);
                _deduper.SeedFromDesc(LineDb.QueryRecentByGame(gameId, win));
                _deduperGameId = gameId;
                _deduperWindow = win;
            }
            return _deduper;
        }

        public void LoadFromDb(long? gameId = null, string keyword = "")
        {
            var rows = LineDb.QueryLines(gameId, keyword, MaxMemoryEntries);
            Items.Clear();
            foreach (var r in rows)
            {
                Items.Add(new HistoryEntry
                {
                    Id = r.Id,
                    GameId = r.GameId,
                    GameTitle = r.GameTitle,
                    Time = r.TimeUtc,
                    Speaker = r.Speaker,
                    Text = r.Text,
                    RawText = r.RawText,
                    HookCode = r.HookCode
                });
            }
            InvalidateDeduper();
            Offset = 0;
            Changed?.Invoke();
        }

        public bool IsDuplicateLatest(long gameId, string speaker, string text)
        {
            if (Items.Count == 0) return false;
            return Items[0].GameId == gameId && Items[0].Text == text && Items[0].Speaker == (speaker ?? "");
        }

        public bool IsDuplicateInDb(long gameId, string speaker, string text, out string reason)
        {
            reason = "";
            if (!SharedWebViewEnv.Config.EnableDbDedup)
            {
                if (IsDuplicateLatest(gameId, speaker, text))
                {
                    reason = "latest-exact";
                    return true;
                }
                return false;
            }
            return EnsureDeduper(gameId).IsDuplicate(speaker, text, out reason);
        }

        public void AddProcessed(long gameId, string gameTitle, string speaker, string text, string rawText, string hookCode, string hookName, string speakerHint = "")
        {
            speaker = (speaker ?? "").Trim();
            text = (text ?? "").Trim();
            if (string.IsNullOrEmpty(text)) return;
            if (IsDuplicateInDb(gameId, speaker, text, out _)) return;

            long id = LineDb.InsertLine(gameId, gameTitle, speaker, text, rawText, hookCode, hookName, speakerHint);
            if (_deduper != null && _deduperGameId == gameId)
                _deduper.Remember(speaker, text);
            Items.Insert(0, new HistoryEntry
            {
                Id = id,
                GameId = gameId,
                GameTitle = gameTitle ?? "",
                Time = DateTime.UtcNow,
                Speaker = speaker,
                Text = text,
                RawText = rawText ?? "",
                HookCode = hookCode ?? ""
            });
            if (Items.Count > MaxMemoryEntries) Items.RemoveAt(Items.Count - 1);
            Offset = 0;
            Changed?.Invoke();
        }

        public void UpdateLineInMemory(long id, string speaker, string text)
        {
            LineDb.UpdateLine(id, speaker, text);
            var existing = Items.FirstOrDefault(x => x.Id == id);
            if (existing != null)
            {
                existing.Speaker = speaker ?? "";
                existing.Text = text ?? "";
            }
            InvalidateDeduper();
            Changed?.Invoke();
        }

        public void DeleteLineInMemory(long id)
        {
            LineDb.DeleteLine(id);
            var existing = Items.FirstOrDefault(x => x.Id == id);
            if (existing != null) Items.Remove(existing);
            InvalidateDeduper();
            Changed?.Invoke();
        }

        public (string speaker, string text, int offset, int total)? Step(int delta)
        {
            if (Items.Count == 0) return null;
            int next = Math.Clamp(Offset + delta, 0, Items.Count - 1);
            Offset = next;
            return (Items[next].Speaker, Items[next].Text, Offset, Items.Count);
        }

        public void ResetCursor() => Offset = 0;

        public void Clear(long? gameId = null)
        {
            LineDb.ClearLines(gameId);
            LoadFromDb();
        }

        public void ExportTxt(string path, long? gameId = null) => LineDb.ExportLinesTxt(path, gameId);

        public List<HistoryEntry> Filter(long? gameId, string q)
        {
            var rows = LineDb.QueryLines(gameId, q, MaxMemoryEntries);
            return rows.Select(r => new HistoryEntry
            {
                Id = r.Id,
                GameId = r.GameId,
                GameTitle = r.GameTitle,
                Time = r.TimeUtc,
                Speaker = r.Speaker,
                Text = r.Text,
                RawText = r.RawText,
                HookCode = r.HookCode
            }).ToList();
        }
    }
}