using System;
using System.ComponentModel;

namespace LunaShell
{
    public class HookThreadItem : INotifyPropertyChanged
    {
        private bool _selected;
        private bool _isNameThread;
        private string _latestText = "";
        private readonly Action<HookThreadItem> _onChanged;

        public HookThreadEventArgs Info { get; }
        public string Key => Info.Key;
        public string HookName => Info.HookName;
        public string HookCode => Info.HookCode;

        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected == value) return;
                _selected = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                _onChanged?.Invoke(this);
            }
        }

        public bool IsNameThread
        {
            get => _isNameThread;
            set
            {
                if (_isNameThread == value) return;
                _isNameThread = value;
                if (value && !_selected)
                {
                    _selected = true;
                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
                }
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsNameThread)));
                _onChanged?.Invoke(this);
            }
        }

        public string LatestText
        {
            get => _latestText;
            set
            {
                if (_latestText == value) return;
                _latestText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(LatestText)));
            }
        }

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem> onChanged)
        {
            Info = info;
            _onChanged = onChanged;
        }

        public void RestoreState(bool selected, bool isNameThread)
        {
            _isNameThread = isNameThread;
            _selected = selected || isNameThread;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Selected)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsNameThread)));
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}