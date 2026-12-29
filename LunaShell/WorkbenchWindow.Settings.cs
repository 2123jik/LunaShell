using System;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Media;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        public void RefreshSettingsUI()
        {
            bool prev = _ready;
            _ready = false;
            LoadSettingsIntoUI();
            _ready = prev;
        }

        private void LoadSettingsIntoUI()
        {
            var c = SharedWebViewEnv.Config;
            if (FontFamilyBox.Items.Count == 0)
            {
                try
                {
                    var fontNames = Fonts.SystemFontFamilies
                        .Select(f => f.FamilyNames.Values.FirstOrDefault() ?? f.Source)
                        .Where(n => !string.IsNullOrWhiteSpace(n))
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                        .ToList();
                    foreach (var fn in fontNames) FontFamilyBox.Items.Add(fn);
                }
                catch (Exception ex)
                {
                    AppLog.Write($"[字体枚举警告] {ex.Message}");
                }
            }
            FontFamilyBox.Text = string.IsNullOrWhiteSpace(c.FontFamily) ? "Yu Gothic UI" : c.FontFamily;
            foreach (ComboBoxItem item in FontWeightBox.Items)
            {
                if (item.Tag?.ToString() == c.FontWeight.ToString()) { FontWeightBox.SelectedItem = item; break; }
            }
            if (FontWeightBox.SelectedItem == null && FontWeightBox.Items.Count > 3)
                FontWeightBox.SelectedIndex = 3;

            if (CoverHeightSlider != null)
                CoverHeightSlider.Value = Math.Clamp(c.GameCardHeight, 130, 360);
            FontSizeSlider.Value = Math.Clamp(c.FontSize, 16, 52);
            LineHeightSlider.Value = Math.Clamp(c.LineHeight, 1.0, 2.0);
            if (RubyScaleSlider != null)
                RubyScaleSlider.Value = Math.Clamp(c.RubyFontScale > 0 ? c.RubyFontScale : 0.42, 0.30, 0.65);
            StrokeSlider.Value = Math.Clamp(c.StrokeWidth, 0, 4);
            OpacitySlider.Value = Math.Clamp(Math.Round(c.BgOpacity * 100), 0, 100);
            MaxWidthSlider.Value = Math.Clamp(c.MaxWidth, 360, 1600);
            FlushDelaySlider.Value = Math.Clamp(c.FlushDelay, 10, 1000);
            TypewriterSpeedSlider.Value = Math.Clamp(c.TypewriterSpeedMs, 0, 80);

            TextColorBox.Text = string.IsNullOrWhiteSpace(c.TextColor) ? "#FFFFFF" : c.TextColor;
            StrokeColorBox.Text = string.IsNullOrWhiteSpace(c.StrokeColor) ? "#000000" : c.StrokeColor;

            TextShadowBox.IsChecked = c.TextShadow;
            TopmostBox.IsChecked = c.Topmost;
            AutoHideBarBox.IsChecked = c.AutoHideToolbar;
            AutoMinBox.IsChecked = c.AutoMinimizeOnLookup;
            AutoWebSearchOnLookupBox.IsChecked = c.AutoWebSearchOnLookup;
            AutoExtractSpeakerBox.IsChecked = c.AutoExtractSpeaker;
            GlobalHotkeyBox.IsChecked = c.EnableGlobalHotkeys;
            ShowOnStartBox.IsChecked = c.ShowWorkbenchOnStart;
            TypewriterBox.IsChecked = c.TypewriterEnabled;
            TypewriterIncBox.IsChecked = c.TypewriterIncremental;
            DbDedupBox.IsChecked = c.EnableDbDedup;
            SudachiEnabledBox.IsChecked = c.SudachiEnabled;
            OverlayClickLookupBox.IsChecked = c.OverlayClickLookup;
            if (OverlayClickModeBox != null)
            {
                string clickMode = string.IsNullOrWhiteSpace(c.OverlayClickLookupMode) ? "left" : c.OverlayClickLookupMode;
                foreach (ComboBoxItem item in OverlayClickModeBox.Items)
                {
                    if (item.Tag?.ToString() == clickMode) { OverlayClickModeBox.SelectedItem = item; break; }
                }
                if (OverlayClickModeBox.SelectedItem == null && OverlayClickModeBox.Items.Count > 0)
                    OverlayClickModeBox.SelectedIndex = 0;
            }
            OverlayWordSpacingBox.IsChecked = c.OverlayWordSpacing;
            OverlayShowFuriganaBox.IsChecked = c.OverlayShowFurigana;
            SudachiDictPathBox.Text = c.SudachiDictPath ?? "";
            UpdateSudachiStatusUI();
            AutoAttachBox.IsChecked = c.AutoAttachLaunchedGame;

            LeProcBox.Text = string.IsNullOrWhiteSpace(c.LeProcPath) ? GameLauncher.DetectLeProcPath() : c.LeProcPath;
            DefaultLeProfileBox.Text = c.DefaultLeProfile ?? "";
            DefaultLaunchTplBox.Text = c.DefaultLaunchTemplate ?? "";
            MagpiePathBox.Text = string.IsNullOrWhiteSpace(c.MagpiePath) ? MagpieInterop.DetectMagpiePath() : c.MagpiePath;
            MagpieHotkeyBox.Text = string.IsNullOrWhiteSpace(c.MagpieHotkey) ? "Win+Shift+A" : c.MagpieHotkey;
            MagpieKeepAboveBox.IsChecked = c.MagpieKeepOverlayAbove;
            AutoScaleMagpieBox.IsChecked = c.AutoScaleWithMagpie;
            MagpieRestoreBackBox.IsChecked = c.MagpieRestoreOnBack;

            CustomUrlBox.Text = c.CustomSearchUrl ?? "";
            if (BrowserEngineDefaultBox != null)
            {
                string bEng = string.IsNullOrWhiteSpace(c.BrowserSearchEngine) ? "google" : c.BrowserSearchEngine;
                foreach (ComboBoxItem item in BrowserEngineDefaultBox.Items)
                {
                    if (item.Tag?.ToString() == bEng) { BrowserEngineDefaultBox.SelectedItem = item; break; }
                }
            }
            if (WebBlockAdsAndAiBox != null)
                WebBlockAdsAndAiBox.IsChecked = c.WebBlockAdsAndAi;
            if (WebBlockedDomainsBox != null)
                WebBlockedDomainsBox.Text = c.WebBlockedDomains ?? "";
            if (WebViewDataDirBox != null)
                WebViewDataDirBox.Text = c.WebViewDataDir ?? "";
            ScriptEditorCmdBox.Text = c.ScriptEditorCmd ?? "";
            RefreshLeProfilePresets();

            foreach (ComboBoxItem item in CodepageBox.Items)
            {
                if (item.Tag?.ToString() == c.Codepage.ToString()) { CodepageBox.SelectedItem = item; break; }
            }
            LoadHotkeysIntoUI();
            UpdateSettingLabels();
        }

        private void RefreshLeProfilePresets()
        {
            var profiles = GameLauncher.DetectLeProfiles(LeProcBox?.Text);
            DefaultLePresetBox.ItemsSource = profiles;
            DetailLePresetBox.ItemsSource = profiles;
        }

        private void LoadHotkeysIntoUI()
        {
            TextBox[] boxes =
            {
                HkToggleOverlay, HkOpenPalette, HkToggleDict, HkLookupClip,
                HkPrevLine, HkNextLine, HkSkipAnim, HkCopyLine,
                HkPassthrough, HkPauseHook, HkOpenWb, HkScreenshot,
                HkLatestLine, HkLookupCurrent, HkCopyFull, HkReprocess,
                HkEditScript, HkOpenGames, HkOpenHistory, HkToggleTopmost,
                HkFontUp, HkFontDown, HkToggleTypewriter, HkClearOverlay, HkToggleMagpie
            };
            foreach (var b in boxes)
            {
                AttachHotkeyRecorder(b);
                if (b.Tag is string act)
                    b.Text = SharedWebViewEnv.GetHotkey(act);
            }
            AttachHotkeyRecorder(MagpieHotkeyBox);
            AttachHotkeyRecorder(ScreenshotSendBox);
            ScreenshotSendBox.Text = string.IsNullOrWhiteSpace(SharedWebViewEnv.Config.ScreenshotSendKey)
                ? "Alt+Shift+S"
                : SharedWebViewEnv.Config.ScreenshotSendKey;
        }

        private void UpdateSettingLabels()
        {
            FontSizeVal.Text = $"{(int)FontSizeSlider.Value}px";
            LineHeightVal.Text = $"{LineHeightSlider.Value:0.00}";
            if (RubyScaleVal != null && RubyScaleSlider != null)
                RubyScaleVal.Text = $"{(int)Math.Round(RubyScaleSlider.Value * 100)}%";
            StrokeVal.Text = $"{StrokeSlider.Value:0.0}px";
            OpacityVal.Text = $"{(int)OpacitySlider.Value}%";
            MaxWidthVal.Text = $"{(int)MaxWidthSlider.Value}px";
            FlushDelayVal.Text = $"{(int)FlushDelaySlider.Value}ms";
            TypewriterSpeedVal.Text = $"{(int)TypewriterSpeedSlider.Value}ms";
        }
    }
}