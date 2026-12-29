using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private string _twFullText = "";
        private string _twLastRendered = "";
        private readonly List<string> _twClusters = new List<string>();
        private int _twIndex;
        private int _currentTextStartInDisplay;
        private IReadOnlyList<JapaneseToken> _currentTokens = Array.Empty<JapaneseToken>();
        private IReadOnlyList<DisplayTokenSpan> _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
        private string _tokenizedForText = "";
        private readonly List<(Border box, int charWeight)> _rubyTokens = new List<(Border, int)>();
        private bool _rubyTypewriterActive;
        private int _rubyTwIndex;
        private static readonly Brush RubyHoverBrush = CreateFrozenBrush(Color.FromArgb(72, 53, 116, 240));

        private Task LoadAnimScriptAsync(bool notify)
        {
            if (notify) ShowToast("当前为原生零拷贝悬浮窗，已启用内置打字机动画");
            return Task.CompletedTask;
        }

        private static string FormatDisplayLine(string speaker, string text, out int textStartOffset)
        {
            string sp = (speaker ?? "").Trim();
            string tx = text ?? "";
            if (string.IsNullOrEmpty(sp))
            {
                textStartOffset = 0;
                return tx;
            }
            string trimmed = tx.TrimStart();
            if (trimmed.Length == 0)
            {
                textStartOffset = sp.Length;
                return sp;
            }
            bool startsWithBracket = trimmed[0] is '「' or '『' or '（' or '(' or '【' or '[';
            textStartOffset = startsWithBracket ? sp.Length : sp.Length + 3;
            return startsWithBracket ? sp + tx : $"{sp} ｜ {tx}";
        }

        private static Brush CreateFrozenBrush(Color color)
        {
            var b = new SolidColorBrush(color);
            b.Freeze();
            return b;
        }

        private IReadOnlyList<JapaneseToken> ResolveTokensSyncOrSchedule(string rawDialogue)
        {
            if (string.IsNullOrEmpty(rawDialogue) || !SharedWebViewEnv.Config.SudachiEnabled)
            {
                _currentTokens = Array.Empty<JapaneseToken>();
                _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
                _tokenizedForText = "";
                return _currentTokens;
            }

            if (_tokenizedForText == rawDialogue && _currentTokens.Count > 0)
                return _currentTokens;

            if (JapaneseTokenizerService.IsAvailable)
            {
                var toks = JapaneseTokenizerService.Tokenize(rawDialogue);
                _currentTokens = toks;
                _tokenizedForText = rawDialogue;
                return toks;
            }

            _currentTokens = Array.Empty<JapaneseToken>();
            _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
            _tokenizedForText = "";
            string captured = rawDialogue;
            JapaneseTokenizerService.WarmupInBackground(() =>
            {
                var toks = JapaneseTokenizerService.Tokenize(captured);
                _ = Dispatcher.BeginInvoke(() =>
                {
                    if (!_exiting && string.Equals(_currentText, captured, StringComparison.Ordinal))
                    {
                        _currentTokens = toks;
                        _tokenizedForText = captured;
                        if (SharedWebViewEnv.Config.OverlayWordSpacing || SharedWebViewEnv.Config.OverlayShowFurigana)
                            RenderSubtitle(_currentSpeaker, _currentText, allowTypewriter: false);
                    }
                });
            });
            return _currentTokens;
        }

        private void RenderSubtitle(string speaker, string text, bool allowTypewriter)
        {
            StopTypewriter(false);
            var c = SharedWebViewEnv.Config;
            string sp = (speaker ?? "").Trim();
            string tx = text ?? "";

            if (string.IsNullOrEmpty(sp) && string.IsNullOrEmpty(tx))
            {
                _currentTokens = Array.Empty<JapaneseToken>();
                _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
                _rubyTokens.Clear();
                RubySubtitleBlock.Inlines.Clear();
                MeasureBlock.Text = "";
                SubtitleBox.Text = "";
                _twFullText = "";
                _twLastRendered = "";
                TextBoxBorder.Visibility = Visibility.Collapsed;
                return;
            }

            TextBoxBorder.Visibility = Visibility.Visible;
            var tokens = ResolveTokensSyncOrSchedule(tx);

            if (c.SudachiEnabled && c.OverlayShowFurigana)
            {
                MeasureBlock.Visibility = Visibility.Collapsed;
                SubtitleBox.Visibility = Visibility.Collapsed;
                RubySubtitleBlock.Visibility = Visibility.Visible;
                _rubyTypewriterActive = true;
                RenderRubySubtitle(sp, tx, tokens, allowTypewriter && !_subtitleHidden && c.TypewriterEnabled && c.TypewriterSpeedMs > 0);
                return;
            }

            _rubyTypewriterActive = false;
            _rubyTokens.Clear();
            RubySubtitleBlock.Visibility = Visibility.Collapsed;
            MeasureBlock.Visibility = Visibility.Visible;
            SubtitleBox.Visibility = Visibility.Visible;

            string displayTx = tx;
            if (c.SudachiEnabled && c.OverlayWordSpacing && tokens.Count > 0)
            {
                var (spaced, spans) = JapaneseTokenizerService.BuildDisplaySpans(tx, tokens, insertWordSpaces: true);
                displayTx = spaced;
                _displayTokenSpans = spans;
            }
            else if (tokens.Count > 0)
            {
                var (_, spans) = JapaneseTokenizerService.BuildDisplaySpans(tx, tokens, insertWordSpaces: false);
                _displayTokenSpans = spans;
            }
            else
            {
                _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
            }

            string full = FormatDisplayLine(sp, displayTx, out _currentTextStartInDisplay);
            string prev = _twLastRendered;
            _twLastRendered = full;
            _twFullText = full;
            MeasureBlock.Text = full;

            if (_subtitleHidden || !allowTypewriter || !c.TypewriterEnabled || c.TypewriterSpeedMs <= 0)
            {
                SubtitleBox.Text = full;
                return;
            }

            int startChar = 0;
            if (c.TypewriterIncremental && !string.IsNullOrEmpty(prev) &&
                full.StartsWith(prev, StringComparison.Ordinal) && full.Length > prev.Length)
            {
                startChar = prev.Length;
            }

            if (startChar >= full.Length)
            {
                SubtitleBox.Text = full;
                return;
            }

            _twClusters.Clear();
            var en = StringInfo.GetTextElementEnumerator(full);
            int curPos = 0;
            int startCluster = 0;
            bool startFound = startChar == 0;
            while (en.MoveNext())
            {
                string elem = en.GetTextElement();
                if (!startFound && curPos >= startChar)
                {
                    startCluster = _twClusters.Count;
                    startFound = true;
                }
                _twClusters.Add(elem);
                curPos += elem.Length;
            }

            if (startCluster >= _twClusters.Count)
            {
                SubtitleBox.Text = full;
                return;
            }

            _twIndex = startCluster;
            var sb = new StringBuilder(full.Length);
            for (int i = 0; i < _twIndex; i++) sb.Append(_twClusters[i]);
            SubtitleBox.Text = sb.ToString();

            _twTimer.Interval = TimeSpan.FromMilliseconds(1);
            _twTimer.Start();
        }

        private static (double mainSize, double rubySize, double mainLineH, double rubyLineH, double blockLineH, double extraLeading, double spacePx) GetRubyMetrics(AppConfig c)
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
            return (mainSize, rubySize, mainLineH, rubyLineH, blockLineH, extraLeading, spacePx);
        }

        private void RenderRubySubtitle(string sp, string tx, IReadOnlyList<JapaneseToken> tokens, bool useTypewriter)
        {
            var c = SharedWebViewEnv.Config;
            var m = GetRubyMetrics(c);
            double mainSize = m.mainSize;
            double rubySize = m.rubySize;
            double spacePx = m.spacePx;
            var mainBrush = SubtitleBox.Foreground ?? Brushes.White;
            var baseColor = mainBrush is SolidColorBrush scb ? scb.Color : Colors.White;
            var rubyBrush = CreateFrozenBrush(Color.FromArgb(225, baseColor.R, baseColor.G, baseColor.B));

            string prevRaw = _twLastRendered;
            _twLastRendered = FormatDisplayLine(sp, tx, out _currentTextStartInDisplay);
            _twFullText = _twLastRendered;

            RubySubtitleBlock.Inlines.Clear();
            _rubyTokens.Clear();

            Border CreatePlainCell(string txt, double rightMargin)
            {
                var panel = new StackPanel();
                panel.Children.Add(new TextBlock
                {
                    Text = " ",
                    FontSize = rubySize,
                    LineHeight = m.rubyLineH,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    Opacity = 0,
                    IsHitTestVisible = false
                });
                panel.Children.Add(new TextBlock
                {
                    Text = txt,
                    FontFamily = SubtitleBox.FontFamily,
                    FontWeight = SubtitleBox.FontWeight,
                    FontSize = mainSize,
                    LineHeight = m.mainLineH,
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

            if (!string.IsNullOrEmpty(sp))
            {
                string trimmed = tx.TrimStart();
                bool startsWithBracket = trimmed.Length > 0 && trimmed[0] is '「' or '『' or '（' or '(' or '【' or '[';
                string spShow = (startsWithBracket || trimmed.Length == 0) ? sp : $"{sp} ｜ ";
                var spCell = CreatePlainCell(spShow, 0);
                RubySubtitleBlock.Inlines.Add(new InlineUIContainer(spCell) { BaselineAlignment = BaselineAlignment.Bottom });
            }

            void EmitTextWithNewlines(string seg)
            {
                if (string.IsNullOrEmpty(seg)) return;
                string normalized = seg.Replace("\r\n", "\n").Replace("\r", "\n");
                string[] parts = normalized.Split('\n');
                for (int p = 0; p < parts.Length; p++)
                {
                    if (p > 0) RubySubtitleBlock.Inlines.Add(new LineBreak());
                    if (!string.IsNullOrEmpty(parts[p]))
                    {
                        var cell = CreatePlainCell(parts[p], 0);
                        RubySubtitleBlock.Inlines.Add(new InlineUIContainer(cell) { BaselineAlignment = BaselineAlignment.Bottom });
                        _rubyTokens.Add((cell, parts[p].Length));
                    }
                }
            }

            if (tokens == null || tokens.Count == 0)
            {
                EmitTextWithNewlines(tx);
            }
            else
            {
                int prevEnd = 0;
                for (int i = 0; i < tokens.Count; i++)
                {
                    var tok = tokens[i];
                    if (tok.Start > prevEnd)
                        EmitTextWithNewlines(tx.Substring(prevEnd, tok.Start - prevEnd));

                    bool trailingSpace = false;
                    if (c.OverlayWordSpacing && i + 1 < tokens.Count && tokens[i + 1].Start == tok.Start + tok.Length)
                        trailingSpace = JapaneseTokenizerService.ShouldInsertSpace(tok, tokens[i + 1]);

                    string surf = tok.Surface ?? "";
                    if (surf.Contains('\n') || surf.Contains('\r'))
                    {
                        EmitTextWithNewlines(surf);
                        prevEnd = tok.Start + tok.Length;
                        continue;
                    }

                    var split = JapaneseTokenizerService.SplitRuby(surf, tok.ReadingForm);
                    var row = new StackPanel { Orientation = Orientation.Horizontal };

                    void AddPart(string textPart, string rubyPart)
                    {
                        if (string.IsNullOrEmpty(textPart)) return;
                        var col = new StackPanel();
                        col.Children.Add(new TextBlock
                        {
                            Text = string.IsNullOrEmpty(rubyPart) ? " " : rubyPart,
                            FontFamily = SubtitleBox.FontFamily,
                            FontSize = rubySize,
                            LineHeight = m.rubyLineH,
                            LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                            Foreground = rubyBrush,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            Opacity = string.IsNullOrEmpty(rubyPart) ? 0 : 1,
                            IsHitTestVisible = false
                        });
                        col.Children.Add(new TextBlock
                        {
                            Text = textPart,
                            FontFamily = SubtitleBox.FontFamily,
                            FontWeight = SubtitleBox.FontWeight,
                            FontSize = mainSize,
                            LineHeight = m.mainLineH,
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
                        Margin = new Thickness(0, 0, trailingSpace ? spacePx : 0, 0),
                        Cursor = tok.IsSkippable ? Cursors.Arrow : Cursors.Hand,
                        Child = row
                    };

                    if (!tok.IsSkippable)
                    {
                        var capturedTok = tok;
                        box.MouseEnter += (_, __) => box.Background = RubyHoverBrush;
                        box.MouseLeave += (_, __) => box.Background = Brushes.Transparent;
                        box.MouseLeftButtonUp += (_, ev) =>
                        {
                            if (!TryConsumeRubyTokenClick(ev)) return;
                            ev.Handled = true;
                            LookupToken(capturedTok);
                        };
                    }

                    RubySubtitleBlock.Inlines.Add(new InlineUIContainer(box) { BaselineAlignment = BaselineAlignment.Bottom });
                    _rubyTokens.Add((box, Math.Max(1, surf.Length)));

                    prevEnd = tok.Start + tok.Length;
                }

                if (prevEnd < tx.Length)
                    EmitTextWithNewlines(tx.Substring(prevEnd));
            }

            if (!useTypewriter || _rubyTokens.Count == 0) return;

            int revealCount = 0;
            if (c.TypewriterIncremental && !string.IsNullOrEmpty(prevRaw) &&
                _twLastRendered.StartsWith(prevRaw, StringComparison.Ordinal) && _twLastRendered.Length > prevRaw.Length)
            {
                int skipChars = Math.Max(0, prevRaw.Length - _currentTextStartInDisplay);
                int acc = 0;
                while (revealCount < _rubyTokens.Count && acc < skipChars)
                {
                    acc += _rubyTokens[revealCount].charWeight;
                    revealCount++;
                }
            }

            if (revealCount >= _rubyTokens.Count) return;

            for (int i = revealCount; i < _rubyTokens.Count; i++)
                _rubyTokens[i].box.Opacity = 0;

            _rubyTwIndex = revealCount;
            _twTimer.Interval = TimeSpan.FromMilliseconds(1);
            _twTimer.Start();
        }

        private void TypewriterTimer_Tick(object sender, EventArgs e)
        {
            if (_rubyTypewriterActive)
            {
                if (_rubyTwIndex >= _rubyTokens.Count)
                {
                    _twTimer.Stop();
                    return;
                }
                var item = _rubyTokens[_rubyTwIndex++];
                item.box.Opacity = 1;
                if (_rubyTwIndex >= _rubyTokens.Count)
                {
                    _twTimer.Stop();
                    return;
                }
                int bMs = Math.Max(1, SharedWebViewEnv.Config.TypewriterSpeedMs);
                _twTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(12, bMs * item.charWeight));
                return;
            }

            if (_twIndex >= _twClusters.Count)
            {
                _twTimer.Stop();
                if (SubtitleBox.Text != _twFullText)
                    SubtitleBox.Text = _twFullText;
                return;
            }

            string ch = _twClusters[_twIndex++];
            SubtitleBox.Text += ch;

            if (_twIndex >= _twClusters.Count)
            {
                _twTimer.Stop();
                return;
            }

            int baseMs = Math.Max(1, SharedWebViewEnv.Config.TypewriterSpeedMs);
            int delay = baseMs;
            if (string.IsNullOrWhiteSpace(ch)) delay = 1;
            else if (ch.Length == 1 && "。！？…!?".Contains(ch[0])) delay = (int)Math.Round(baseMs * 2.2);
            else if (ch.Length == 1 && "、，,".Contains(ch[0])) delay = (int)Math.Round(baseMs * 1.4);

            _twTimer.Interval = TimeSpan.FromMilliseconds(delay);
        }

        private void StopTypewriter(bool finishNow)
        {
            _twTimer?.Stop();
            if (finishNow)
            {
                if (_rubyTypewriterActive)
                {
                    for (int i = 0; i < _rubyTokens.Count; i++)
                        _rubyTokens[i].box.Opacity = 1;
                }
                else if (SubtitleBox != null && SubtitleBox.Text != _twFullText)
                {
                    SubtitleBox.Text = _twFullText;
                }
            }
        }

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

            var rm = GetRubyMetrics(c);
            RubySubtitleBlock.FontFamily = fontFamily;
            RubySubtitleBlock.FontWeight = fontWeight;
            RubySubtitleBlock.FontSize = fontSize;
            RubySubtitleBlock.Foreground = SubtitleBox.Foreground;
            RubySubtitleBlock.LineHeight = rm.blockLineH;
            RubySubtitleBlock.LineStackingStrategy = LineStackingStrategy.MaxHeight;
            double topComp = rm.extraLeading > 2.0 ? -Math.Round(rm.extraLeading * 0.65) : 0.0;
            RubySubtitleBlock.Margin = new Thickness(0, topComp, 0, 0);

            double screenCap = Math.Max(320, SystemParameters.WorkArea.Width - 110);
            TextBoxBorder.MaxWidth = Math.Min(c.MaxWidth > 0 ? c.MaxWidth : 960, screenCap);

            byte bgAlpha = (byte)Math.Round(Math.Clamp(c.BgOpacity, 0.0, 1.0) * 255.0);
            // 保持文字框内最低 alpha=1，防止 BgOpacity=0 时点在字缝间被分层窗口穿透给游戏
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