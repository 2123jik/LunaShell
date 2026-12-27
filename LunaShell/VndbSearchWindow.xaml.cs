using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;

namespace LunaShell
{
    public partial class VndbSearchWindow : Window
    {
        public VndbEntry SelectedEntry { get; private set; }

        public VndbSearchWindow(string initialQuery = "")
        {
            InitializeComponent();
            QueryBox.Text = initialQuery ?? "";
            Loaded += async (_, __) =>
            {
                QueryBox.Focus();
                QueryBox.SelectAll();
                if (!string.IsNullOrWhiteSpace(QueryBox.Text))
                    await DoSearchAsync();
            };
        }

        private async System.Threading.Tasks.Task DoSearchAsync()
        {
            string q = (QueryBox.Text ?? "").Trim();
            if (string.IsNullOrEmpty(q)) return;
            SearchBtn.IsEnabled = false;
            StatusText.Text = "正在查询 VNDB...";
            try
            {
                var res = await VndbClient.SearchAsync(q);
                ResultsList.ItemsSource = res;
                StatusText.Text = res.Count > 0 ? $"找到 {res.Count} 条结果" : "未找到匹配条目";
                if (res.Count > 0) ResultsList.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                StatusText.Text = $"查询失败: {ex.Message}";
            }
            finally
            {
                SearchBtn.IsEnabled = true;
            }
        }

        private async void Search_Click(object sender, RoutedEventArgs e) => await DoSearchAsync();
        private async void QueryBox_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) { e.Handled = true; await DoSearchAsync(); } }

        private void ResultsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (ResultsList.SelectedItem is VndbEntry entry)
            {
                PreviewTitle.Text = entry.DisplayTitle;
                PreviewMeta.Text = entry.Meta;
                PreviewDesc.Text = entry.Description;
                if (!string.IsNullOrWhiteSpace(entry.ImageUrl))
                {
                    try
                    {
                        var bmp = new BitmapImage();
                        bmp.BeginInit();
                        bmp.UriSource = new Uri(entry.ImageUrl, UriKind.Absolute);
                        bmp.DecodePixelWidth = 240;
                        bmp.EndInit();
                        bmp.DownloadFailed += (_, __) => PreviewCover.Visibility = Visibility.Collapsed;
                        PreviewCover.Source = bmp;
                        PreviewCover.Visibility = Visibility.Visible;
                    }
                    catch { PreviewCover.Visibility = Visibility.Collapsed; }
                }
                else PreviewCover.Visibility = Visibility.Collapsed;
            }
        }

        private void AcceptCurrent()
        {
            if (ResultsList.SelectedItem is not VndbEntry entry) return;
            SelectedEntry = entry;
            DialogResult = true;
            Close();
        }

        private void ResultsList_DoubleClick(object sender, MouseButtonEventArgs e) => AcceptCurrent();
        private void Apply_Click(object sender, RoutedEventArgs e) => AcceptCurrent();
        private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
    }
}