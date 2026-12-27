using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;

namespace LunaShell
{
    public class HistoryEntry
    {
        public DateTime Time { get; set; }
        public string TimeText => Time.ToString("HH:mm:ss");
        public string Text { get; set; } = "";
        public string Preview => Text.Replace("\r", "").Replace("\n", " ");
    }

    public class HistoryStore
    {
        private const int MaxEntries = 1000;
        public ObservableCollection<HistoryEntry> Items { get; } = new ObservableCollection<HistoryEntry>();
        public int Offset { get; private set; } = 0; // 0 = 最新

        public event Action Changed;

        public void Add(string text)
        {
            text = (text ?? "").Trim();
            if (string.IsNullOrEmpty(text)) return;
            if (Items.Count > 0 && Items[0].Text == text) return;
            Items.Insert(0, new HistoryEntry { Time = DateTime.Now, Text = text });
            if (Items.Count > MaxEntries) Items.RemoveAt(Items.Count - 1);
            Offset = 0;
            Changed?.Invoke();
        }

        public (string text, int offset, int total)? Step(int delta)
        {
            if (Items.Count == 0) return null;
            int next = Math.Clamp(Offset + delta, 0, Items.Count - 1);
            Offset = next;
            return (Items[next].Text, Offset, Items.Count);
        }

        public void ResetCursor() => Offset = 0;

        public void Clear()
        {
            Items.Clear();
            Offset = 0;
            Changed?.Invoke();
        }

        public void ExportTxt(string path)
        {
            var lines = Items.Reverse().Select(i => $"[{i.TimeText}] {i.Preview}");
            File.WriteAllLines(path, lines, new UTF8Encoding(false));
        }

        public List<HistoryEntry> Filter(string q)
        {
            q = (q ?? "").Trim();
            if (string.IsNullOrEmpty(q)) return Items.ToList();
            return Items.Where(i => i.Text.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
        }
    }
}