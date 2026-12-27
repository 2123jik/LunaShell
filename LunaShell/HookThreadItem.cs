using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LunaShell
{
    public partial class HookThreadItem : ObservableObject
    {
        [ObservableProperty]
        private bool _selected;

        [ObservableProperty]
        private bool _isNameThread;

        [ObservableProperty]
        private string _latestText = "";

        private readonly Action<HookThreadItem> _onChanged;

        public HookThreadEventArgs Info { get; }
        public string Key => Info.Key;
        public string HookName => Info.HookName;
        public string HookCode => Info.HookCode;

        public HookThreadItem(HookThreadEventArgs info, Action<HookThreadItem> onChanged)
        {
            Info = info;
            _onChanged = onChanged;
        }

        partial void OnSelectedChanged(bool value) => _onChanged?.Invoke(this);

        partial void OnIsNameThreadChanged(bool value)
        {
            if (value && !Selected) Selected = true;
            _onChanged?.Invoke(this);
        }

        public void RestoreState(bool selected, bool isNameThread)
        {
            _isNameThread = isNameThread;
            _selected = selected || isNameThread;
            OnPropertyChanged(nameof(Selected));
            OnPropertyChanged(nameof(IsNameThread));
        }
    }
}