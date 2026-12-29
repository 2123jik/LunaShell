using System;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private void SetChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.FontSize = (int)FontSizeSlider.Value;
            c.LineHeight = Math.Round(LineHeightSlider.Value, 2);
            if (RubyScaleSlider != null)
                c.RubyFontScale = Math.Round(RubyScaleSlider.Value, 2);
            c.StrokeWidth = Math.Round(StrokeSlider.Value, 1);
            c.BgOpacity = Math.Round(OpacitySlider.Value / 100.0, 2);
            c.MaxWidth = (int)MaxWidthSlider.Value;
            c.TypewriterSpeedMs = (int)TypewriterSpeedSlider.Value;
            int newDelay = (int)FlushDelaySlider.Value;
            if (c.FlushDelay != newDelay)
                _hook.ApplySettings(c.Codepage, newDelay);
            SharedWebViewEnv.SaveConfig();
            UpdateSettingLabels();
            _onStyleUpdated?.Invoke();
        }

        private void OptChanged(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            var c = SharedWebViewEnv.Config;
            c.TextShadow = TextShadowBox.IsChecked == true;
            c.Topmost = TopmostBox.IsChecked == true;
            c.AutoHideToolbar = AutoHideBarBox.IsChecked == true;
            c.AutoMinimizeOnLookup = AutoMinBox.IsChecked == true;
            c.AutoWebSearchOnLookup = AutoWebSearchOnLookupBox.IsChecked == true;
            c.AutoExtractSpeaker = AutoExtractSpeakerBox.IsChecked == true;
            c.EnableGlobalHotkeys = GlobalHotkeyBox.IsChecked == true;
            c.ShowWorkbenchOnStart = ShowOnStartBox.IsChecked == true;
            c.TypewriterEnabled = TypewriterBox.IsChecked == true;
            c.TypewriterIncremental = TypewriterIncBox.IsChecked == true;
            c.EnableDbDedup = DbDedupBox.IsChecked == true;
            c.SudachiEnabled = SudachiEnabledBox.IsChecked == true;
            c.OverlayClickLookup = OverlayClickLookupBox.IsChecked == true;
            c.OverlayWordSpacing = OverlayWordSpacingBox.IsChecked == true;
            c.OverlayShowFurigana = OverlayShowFuriganaBox.IsChecked == true;
            c.AutoAttachLaunchedGame = AutoAttachBox.IsChecked == true;
            c.MagpieKeepOverlayAbove = MagpieKeepAboveBox.IsChecked == true;
            c.AutoScaleWithMagpie = AutoScaleMagpieBox.IsChecked == true;
            c.MagpieRestoreOnBack = MagpieRestoreBackBox.IsChecked == true;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
            if (ReferenceEquals(sender, SudachiEnabledBox))
            {
                if (c.SudachiEnabled)
                    JapaneseTokenizerService.WarmupInBackground(() => Dispatcher.BeginInvoke(UpdateSudachiStatusUI));
                else
                    UpdateSudachiStatusUI();
            }
            if (ReferenceEquals(sender, GlobalHotkeyBox))
                _onHotkeySettingChanged?.Invoke();
        }

        private void FontFamilyBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready || FontFamilyBox.SelectedItem == null) return;
            SharedWebViewEnv.Config.FontFamily = FontFamilyBox.SelectedItem.ToString();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontFamilyBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (!_ready) return;
            SharedWebViewEnv.Config.FontFamily = (FontFamilyBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontFamilyBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key != Key.Enter || !_ready) return;
            e.Handled = true;
            SharedWebViewEnv.Config.FontFamily = (FontFamilyBox.Text ?? "").Trim();
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontWeightBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (FontWeightBox.SelectedItem is ComboBoxItem item && int.TryParse(item.Tag?.ToString(), out int w))
            {
                SharedWebViewEnv.Config.FontWeight = w;
                SharedWebViewEnv.SaveConfig();
                _onStyleUpdated?.Invoke();
            }
        }

        private void FontColorBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_ready) return;
            static bool ValidHex(string s) => Regex.IsMatch(s, "^#[0-9A-Fa-f]{6}([0-9A-Fa-f]{2})?$");
            string tc = (TextColorBox.Text ?? "").Trim();
            string sc = (StrokeColorBox.Text ?? "").Trim();
            if (!ValidHex(tc) || !ValidHex(sc)) return;
            var c = SharedWebViewEnv.Config;
            c.TextColor = tc;
            c.StrokeColor = sc;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void ApplyFontColorPreset(string text, string stroke)
        {
            bool prev = _ready;
            _ready = false;
            TextColorBox.Text = text;
            StrokeColorBox.Text = stroke;
            _ready = prev;
            var c = SharedWebViewEnv.Config;
            c.TextColor = text;
            c.StrokeColor = stroke;
            SharedWebViewEnv.SaveConfig();
            _onStyleUpdated?.Invoke();
        }

        private void FontPresetWhite_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#FFFFFF", "#000000");
        private void FontPresetWarm_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#F7F3E9", "#1B1B1E");
        private void FontPresetYellow_Click(object sender, RoutedEventArgs e) => ApplyFontColorPreset("#FFF3B0", "#141414");

        private void OverlayClickModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_ready) return;
            if (OverlayClickModeBox.SelectedItem is ComboBoxItem item && item.Tag is string mode)
            {
                SharedWebViewEnv.Config.OverlayClickLookupMode = mode;
                SharedWebViewEnv.SaveConfig();
            }
        }

        private void DetailLePresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DetailLePresetBox.SelectedItem is LeProfileEntry le)
                DetailLeProfileBox.Text = le.Guid;
        }

        private void DefaultLePresetBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DefaultLePresetBox.SelectedItem is LeProfileEntry le)
                DefaultLeProfileBox.Text = le.Guid;
        }
    }
}