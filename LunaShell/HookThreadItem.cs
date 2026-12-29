using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LunaShell
{
    public class HookThreadItem : ObservableObject
    {
        private bool _selected;
        private bool _isNameThread;
        private string _latestText = "";
        private bool _suppressNotify;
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
                if (SetProperty(ref _selected, value) && !_suppressNotify)
                    _onChanged?.Invoke(this);
            }
        }

        public bool IsNameThread
        {
            get => _isNameThread;
            set
            {
                if (!SetProperty(ref _isNameThread, value)) return;
                if (value && !_selected) Selected = true;
                if (!_suppressNotify) _onChanged?.Invoke(this);
            }
        }

        public string LatestText
        {
            get => _latestText;
            set => SetProperty(ref _latestText, value);
        }

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem> onChanged)
        {
            Info = info;
            _onChanged = onChanged;
        }

        public void RestoreState(bool selected, bool isNameThread)
        {
            _suppressNotify = true;
            try
            {
                IsNameThread = isNameThread;
                Selected = selected || isNameThread;
            }
            finally
            {
                _suppressNotify = false;
            }
        }
    }
}