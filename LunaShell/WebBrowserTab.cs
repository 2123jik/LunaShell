using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Web.WebView2.Wpf;

namespace LunaShell
{
    public sealed partial class BrowserTab : ObservableObject
    {
        [ObservableProperty]
        private string _title = "加载中...";

        [ObservableProperty]
        private bool _isActive;

        public WebView2 WebView { get; }
        public Task InitTask { get; set; }
        public bool IsReady { get; set; }

        public BrowserTab(WebView2 webView) => WebView = webView;

        partial void OnTitleChanged(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                _title = "新标签页";
                OnPropertyChanged(nameof(Title));
            }
        }
    }
}