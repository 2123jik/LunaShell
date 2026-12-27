using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Interop;

namespace LunaShell
{
    public class PaletteCommand
    {
        public string Icon { get; set; } = "▸";
        public string Title { get; set; } = "";
        public string Subtitle { get; set; } = "";
        public string Shortcut { get; set; } = "";
        public string Keywords { get; set; } = "";
        public Action Run { get; set; }
    }

    public partial class CommandPaletteWindow : Window
    {
        private readonly List<PaletteCommand> _commands;
        private readonly Action<string> _onQuickLookup;

        public CommandPaletteWindow(List<PaletteCommand> commands, Action<string> onQuickLookup)
        {
            InitializeComponent();
            _commands = commands;
            _onQuickLookup = onQuickLookup;
            Deactivated += (_, __) => Hide();
        }

        public void Open()
        {
            Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
            Top = Math.Max(80, SystemParameters.PrimaryScreenHeight * 0.14);
            QueryBox.Text = "";
            ApplyFilter();
            Show();
            Activate();
            if (Win32.IsMagpieScaling())
                Win32.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
            QueryBox.Focus();
        }

        private void ApplyFilter()
        {
            string q = (QueryBox.Text ?? "").Trim();
            var filtered = string.IsNullOrEmpty(q)
                ? _commands
                : _commands.Where(c =>
                    c.Title.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    c.Subtitle.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    c.Keywords.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0).ToList();

            if (!string.IsNullOrEmpty(q))
            {
                filtered.Add(new PaletteCommand
                {
                    Icon = "📖",
                    Title = $"查词：{q}",
                    Subtitle = "在零 AI 分屏查词浏览器中打开",
                    Shortcut = "Enter",
                    Run = () => _onQuickLookup?.Invoke(q)
                });
            }

            ResultsList.ItemsSource = filtered;
            if (filtered.Count > 0) ResultsList.SelectedIndex = 0;
        }

        private void RunSelected()
        {
            if (ResultsList.SelectedItem is PaletteCommand cmd)
            {
                Hide();
                cmd.Run?.Invoke();
            }
        }

        private void QueryBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();
        private void ResultsList_MouseDoubleClick(object sender, MouseButtonEventArgs e) => RunSelected();

        private void QueryBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                e.Handled = true;
                Hide();
            }
            else if (e.Key == Key.Down && ResultsList.Items.Count > 0)
            {
                e.Handled = true;
                ResultsList.SelectedIndex = Math.Min(ResultsList.SelectedIndex + 1, ResultsList.Items.Count - 1);
                ResultsList.ScrollIntoView(ResultsList.SelectedItem);
            }
            else if (e.Key == Key.Up && ResultsList.Items.Count > 0)
            {
                e.Handled = true;
                ResultsList.SelectedIndex = Math.Max(ResultsList.SelectedIndex - 1, 0);
                ResultsList.ScrollIntoView(ResultsList.SelectedItem);
            }
            else if (e.Key == Key.Enter)
            {
                e.Handled = true;
                RunSelected();
            }
        }
    }
}