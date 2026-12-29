using System;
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
}