using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace LunaShell
{
    internal sealed record RubyLayoutMetrics(
        double MainSize,
        double RubySize,
        double MainLineH,
        double RubyLineH,
        double BlockLineH,
        double ExtraLeading,
        double SpacePx);

    internal static class OverlayRubyFactory
    {
        private static readonly Brush HoverBrush = CreateFrozenBrush(Color.FromArgb(72, 53, 116, 240));

        public static Brush CreateFrozenBrush(Color color)
        {
            var b = new SolidColorBrush(color);
            b.Freeze();
            return b;
        }

        public static RubyLayoutMetrics ComputeMetrics(AppConfig c)
        {
            double mainSize = Math.Clamp(c.FontSize, 12, 96);
            double rubyScale = Math.Clamp(c.RubyFontScale > 0 ? c.RubyFontScale : 0.42, 0.25, 0.70);
            double rubySize = Math.Max(9.0, Math.Round(mainSize * rubyScale));
            double mainLineH = Math.Ceiling(mainSize * 1.15);
            double rubyLineH = Math.Ceiling(rubySize * 1.15);
            double lhMult = Math.Clamp(c.LineHeight > 0 ? c.LineHeight : 1.38, 1.0, 2.5);
            double extraLeading = Math.Max(0.0, (lhMult - 1.0) * mainSize);
            double blockLineH = Math.Ceiling(mainLineH + rubyLineH + extraLeading);
            double spaceEm = Math.Clamp(c.WordSpacingEm > 0 ? c.WordSpacingEm : 0.25, 0.10, 0.80);
            double spacePx = Math.Max(3.0, Math.Round(mainSize * spaceEm));
            return new RubyLayoutMetrics(mainSize, rubySize, mainLineH, rubyLineH, blockLineH, extraLeading, spacePx);
        }

        public static Border CreatePlainCell(
            string text,
            double rightMargin,
            FontFamily fontFamily,
            FontWeight fontWeight,
            Brush mainBrush,
            RubyLayoutMetrics m)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock
            {
                Text = " ",
                FontSize = m.RubySize,
                LineHeight = m.RubyLineH,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                Opacity = 0,
                IsHitTestVisible = false
            });
            panel.Children.Add(new TextBlock
            {
                Text = text,
                FontFamily = fontFamily,
                FontWeight = fontWeight,
                FontSize = m.MainSize,
                LineHeight = m.MainLineH,
                LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                Foreground = mainBrush
            });
            return new Border
            {
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(3),
                Margin = new Thickness(0, 0, rightMargin, 0),
                Child = panel
            };
        }

        public static Border CreateTokenBox(
            JapaneseToken tok,
            double trailingSpacePx,
            FontFamily fontFamily,
            FontWeight fontWeight,
            Brush mainBrush,
            Brush rubyBrush,
            RubyLayoutMetrics m,
            Action<JapaneseToken, MouseButtonEventArgs> onTokenClick)
        {
            var split = JapaneseRubyHelper.SplitRuby(tok.Surface ?? "", tok.ReadingForm);
            var row = new StackPanel { Orientation = Orientation.Horizontal };

            void AddPart(string textPart, string rubyPart)
            {
                if (string.IsNullOrEmpty(textPart)) return;
                var col = new StackPanel();
                col.Children.Add(new TextBlock
                {
                    Text = string.IsNullOrEmpty(rubyPart) ? " " : rubyPart,
                    FontFamily = fontFamily,
                    FontSize = m.RubySize,
                    LineHeight = m.RubyLineH,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    Foreground = rubyBrush,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Opacity = string.IsNullOrEmpty(rubyPart) ? 0 : 1,
                    IsHitTestVisible = false
                });
                col.Children.Add(new TextBlock
                {
                    Text = textPart,
                    FontFamily = fontFamily,
                    FontWeight = fontWeight,
                    FontSize = m.MainSize,
                    LineHeight = m.MainLineH,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    Foreground = mainBrush,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                row.Children.Add(col);
            }

            AddPart(split.Prefix, "");
            AddPart(split.KanjiCore, split.CoreReading);
            AddPart(split.Suffix, "");

            var box = new Border
            {
                Background = Brushes.Transparent,
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(1, 0, 1, 0),
                Margin = new Thickness(0, 0, trailingSpacePx, 0),
                Cursor = tok.IsSkippable ? Cursors.Arrow : Cursors.Hand,
                Child = row
            };

            if (!tok.IsSkippable)
            {
                box.MouseEnter += (_, __) => box.Background = HoverBrush;
                box.MouseLeave += (_, __) => box.Background = Brushes.Transparent;
                box.MouseLeftButtonUp += (_, ev) => onTokenClick?.Invoke(tok, ev);
            }

            return box;
        }
    }
}