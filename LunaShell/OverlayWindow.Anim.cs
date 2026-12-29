using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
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
        private string _tokenizedForText = "";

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

        private void ScheduleTokenizeCurrentText(string rawDialogue)
        {
            _currentTokens = Array.Empty<JapaneseToken>();
            _tokenizedForText = "";
            if (string.IsNullOrEmpty(rawDialogue) || !SharedWebViewEnv.Config.SudachiEnabled)
                return;

            string captured = rawDialogue;
            _ = Task.Run(() => JapaneseTokenizerService.Tokenize(captured)).ContinueWith(t =>
            {
                if (t.IsFaulted || t.IsCanceled) return;
                var tokens = t.Result;
                _ = Dispatcher.BeginInvoke(() =>
                {
                    if (!_exiting && string.Equals(_currentText, captured, StringComparison.Ordinal))
                    {
                        _currentTokens = tokens;
                        _tokenizedForText = captured;
                    }
                });
            });
        }

        private void RenderSubtitle(string speaker, string text, bool allowTypewriter)
        {
            StopTypewriter(false);
            string full = FormatDisplayLine(speaker, text, out _currentTextStartInDisplay);
            ScheduleTokenizeCurrentText(text ?? "");
            string prev = _twLastRendered;
            _twLastRendered = full;
            _twFullText = full;

            if (string.IsNullOrEmpty(full))
            {
                MeasureBlock.Text = "";
                SubtitleBox.Text = "";
                TextBoxBorder.Visibility = Visibility.Collapsed;
                return;
            }

            TextBoxBorder.Visibility = Visibility.Visible;
            MeasureBlock.Text = full;

            var c = SharedWebViewEnv.Config;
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

        private void TypewriterTimer_Tick(object sender, EventArgs e)
        {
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
            if (finishNow && SubtitleBox != null && SubtitleBox.Text != _twFullText)
                SubtitleBox.Text = _twFullText;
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
            double lineHeight = fontSize * Math.Clamp(c.LineHeight > 0 ? c.LineHeight : 1.42, 1.0, 2.5);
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
                SubtitleBox.Effect = new DropShadowEffect
                {
                    Color = strokeColor,
                    ShadowDepth = c.TextShadow ? 1.0 : 0.0,
                    Direction = 270,
                    BlurRadius = c.TextShadow ? Math.Max(3.5, c.StrokeWidth * 2.0 + 2.0) : Math.Max(1.5, c.StrokeWidth * 1.4),
                    Opacity = 0.95
                };
            }
            else
            {
                SubtitleBox.Effect = null;
            }

            double screenCap = Math.Max(320, SystemParameters.WorkArea.Width - 110);
            TextBoxBorder.MaxWidth = Math.Min(c.MaxWidth > 0 ? c.MaxWidth : 960, screenCap);

            byte bgAlpha = (byte)Math.Round(Math.Clamp(c.BgOpacity, 0.0, 1.0) * 255.0);
            // 保持文字框内最低 alpha=1，防止 BgOpacity=0 时点在字缝间被分层窗口穿透给游戏
            byte hitAlpha = Math.Max((byte)1, bgAlpha);
            TextBoxBorder.Background = new SolidColorBrush(Color.FromArgb(hitAlpha, 24, 25, 29));
            TextBoxBorder.BorderBrush = bgAlpha > 12
                ? new SolidColorBrush(Color.FromArgb(22, 255, 255, 255))
                : Brushes.Transparent;

            UpdateToolbarOpacity();
            SyncMagpieZOrderTick();
        }
    }
}