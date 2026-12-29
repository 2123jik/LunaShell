using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private void RestorePositionSafe()
        {
            double l = SharedWebViewEnv.Config.OverlayLeft;
            double t = SharedWebViewEnv.Config.OverlayTop;
            double vx = SystemParameters.VirtualScreenLeft;
            double vy = SystemParameters.VirtualScreenTop;
            double vw = SystemParameters.VirtualScreenWidth;
            double vh = SystemParameters.VirtualScreenHeight;
            if (double.IsNaN(l) || double.IsNaN(t) || l < vx - 20 || l > vx + vw - 60 || t < vy - 20 || t > vy + vh - 40)
            {
                ResetPosition();
                return;
            }
            Left = l;
            Top = t;
        }

        private void ResetPosition()
        {
            double w = ActualWidth > 0 ? ActualWidth : 520;
            Left = Math.Max(40, (SystemParameters.PrimaryScreenWidth - w) / 2);
            Top = Math.Max(40, SystemParameters.PrimaryScreenHeight - 200);
            SharedWebViewEnv.Config.OverlayLeft = Left;
            SharedWebViewEnv.Config.OverlayTop = Top;
            SharedWebViewEnv.SaveConfig();
            bool noAct = _magpieScalingActive && SharedWebViewEnv.Config.MagpieKeepOverlayAbove;
            ShowActivated = !noAct;
            Show();
            if (!noAct) Activate();
            else MagpieInterop.EnsureTopmostNoActivate(new WindowInteropHelper(this).Handle);
            ShowActivated = true;
            ShowToast("已重置悬浮窗位置");
        }

        private void ShowToast(string msg)
        {
            if (_exiting || string.IsNullOrEmpty(msg)) return;
            ToastText.Text = msg;
            ToastBorder.Visibility = Visibility.Visible;
            _toastTimer.Stop();
            _toastTimer.Start();
        }

        private void UpdateToolbarOpacity()
        {
            if (_clickThrough)
                BarBorder.Opacity = 0.18;
            else if (SharedWebViewEnv.Config.AutoHideToolbar && !_pointerInOverlay)
                BarBorder.Opacity = 0.12;
            else
                BarBorder.Opacity = 1.0;
        }

        private static Color ParseColor(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex)) return fallback;
            try
            {
                var obj = ColorConverter.ConvertFromString(hex.Trim());
                return obj is Color col ? col : fallback;
            }
            catch
            {
                return fallback;
            }
        }

        private void ApplyStyleToOverlay()
        {
            var c = SharedWebViewEnv.Config;
            Topmost = c.Topmost || (_magpieScalingActive && c.MagpieKeepOverlayAbove);

            string ff = (c.FontFamily ?? "").Trim().Replace("'", "").Replace("\"", "");
            string stack = string.IsNullOrEmpty(ff)
                ? "Yu Gothic UI, Meiryo, Noto Sans JP, sans-serif"
                : $"{ff}, Yu Gothic UI, Meiryo, Noto Sans JP, sans-serif";
            var fontFamily = new FontFamily(stack);
            var fontWeight = FontWeight.FromOpenTypeWeight(Math.Clamp(c.FontWeight, 100, 900));
            double fontSize = Math.Clamp(c.FontSize, 12, 96);
            double lineHeight = fontSize * Math.Clamp(c.LineHeight > 0 ? c.LineHeight : 1.38, 1.0, 2.5);
            var textColor = ParseColor(c.TextColor, Colors.White);
            var strokeColor = ParseColor(c.StrokeColor, Colors.Black);

            MeasureBlock.FontFamily = fontFamily;
            MeasureBlock.FontWeight = fontWeight;
            MeasureBlock.FontSize = fontSize;
            MeasureBlock.LineHeight = lineHeight;
            MeasureBlock.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;

            SubtitleBox.FontFamily = fontFamily;
            SubtitleBox.FontWeight = fontWeight;
            SubtitleBox.FontSize = fontSize;
            SubtitleBox.Foreground = new SolidColorBrush(textColor);
            TextBlock.SetLineHeight(SubtitleBox, lineHeight);
            TextBlock.SetLineStackingStrategy(SubtitleBox, LineStackingStrategy.BlockLineHeight);

            if (c.TextShadow || c.StrokeWidth > 0)
            {
                var fx = new DropShadowEffect
                {
                    Color = strokeColor,
                    ShadowDepth = c.TextShadow ? 1.0 : 0.0,
                    Direction = 270,
                    BlurRadius = c.TextShadow ? Math.Max(3.5, c.StrokeWidth * 2.0 + 2.0) : Math.Max(1.5, c.StrokeWidth * 1.4),
                    Opacity = 0.95
                };
                SubtitleBox.Effect = fx;
                RubySubtitleBlock.Effect = fx;
            }
            else
            {
                SubtitleBox.Effect = null;
                RubySubtitleBlock.Effect = null;
            }

            var rm = OverlayRubyFactory.ComputeMetrics(c);
            RubySubtitleBlock.FontFamily = fontFamily;
            RubySubtitleBlock.FontWeight = fontWeight;
            RubySubtitleBlock.FontSize = fontSize;
            RubySubtitleBlock.Foreground = SubtitleBox.Foreground;
            RubySubtitleBlock.LineHeight = rm.BlockLineH;
            RubySubtitleBlock.LineStackingStrategy = LineStackingStrategy.MaxHeight;
            double topComp = rm.ExtraLeading > 2.0 ? -Math.Round(rm.ExtraLeading * 0.65) : 0.0;
            RubySubtitleBlock.Margin = new Thickness(0, topComp, 0, 0);

            double screenCap = Math.Max(320, SystemParameters.WorkArea.Width - 110);
            TextBoxBorder.MaxWidth = Math.Min(c.MaxWidth > 0 ? c.MaxWidth : 960, screenCap);

            byte bgAlpha = (byte)Math.Round(Math.Clamp(c.BgOpacity, 0.0, 1.0) * 255.0);
            byte hitAlpha = Math.Max((byte)1, bgAlpha);
            TextBoxBorder.Background = new SolidColorBrush(Color.FromArgb(hitAlpha, 24, 25, 29));
            TextBoxBorder.BorderBrush = bgAlpha > 12
                ? new SolidColorBrush(Color.FromArgb(22, 255, 255, 255))
                : Brushes.Transparent;

            if (!string.IsNullOrEmpty(_currentText) || !string.IsNullOrEmpty(_currentSpeaker))
                RenderSubtitle(_currentSpeaker, _currentText, allowTypewriter: false);

            UpdateToolbarOpacity();
            SyncMagpieZOrderTick();
        }
    }
}