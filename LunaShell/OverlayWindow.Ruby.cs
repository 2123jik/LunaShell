using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private readonly List<(Border box, int charWeight)> _rubyTokens = new List<(Border, int)>();
        private bool _rubyTypewriterActive;
        private int _rubyTwIndex;

        private void RenderRubySubtitle(string sp, string tx, IReadOnlyList<JapaneseToken> tokens, bool useTypewriter)
        {
            var c = SharedWebViewEnv.Config;
            var m = OverlayRubyFactory.ComputeMetrics(c);
            var mainBrush = SubtitleBox.Foreground ?? Brushes.White;
            var baseColor = mainBrush is SolidColorBrush scb ? scb.Color : Colors.White;
            var rubyBrush = OverlayRubyFactory.CreateFrozenBrush(Color.FromArgb(225, baseColor.R, baseColor.G, baseColor.B));

            string prevRaw = _twLastRendered;
            _twLastRendered = FormatDisplayLine(sp, tx, out _currentTextStartInDisplay);
            _twFullText = _twLastRendered;

            RubySubtitleBlock.Inlines.Clear();
            _rubyTokens.Clear();

            if (!string.IsNullOrEmpty(sp))
            {
                string trimmed = tx.TrimStart();
                bool startsWithBracket = trimmed.Length > 0 && trimmed[0] is '「' or '『' or '（' or '(' or '【' or '[';
                string spShow = (startsWithBracket || trimmed.Length == 0) ? sp : $"{sp} ｜ ";
                var spCell = OverlayRubyFactory.CreatePlainCell(
                    spShow, 0, SubtitleBox.FontFamily, SubtitleBox.FontWeight, mainBrush, m);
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
                        var cell = OverlayRubyFactory.CreatePlainCell(
                            parts[p], 0, SubtitleBox.FontFamily, SubtitleBox.FontWeight, mainBrush, m);
                        RubySubtitleBlock.Inlines.Add(new InlineUIContainer(cell) { BaselineAlignment = BaselineAlignment.Bottom });
                        _rubyTokens.Add((cell, parts[p].Length));
                    }
                }
            }

            void HandleTokenClick(JapaneseToken tok, MouseButtonEventArgs ev)
            {
                if (!TryConsumeRubyTokenClick(ev)) return;
                ev.Handled = true;
                LookupToken(tok);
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

                    bool trailingSpace = c.OverlayWordSpacing && i + 1 < tokens.Count &&
                                         tokens[i + 1].Start == tok.Start + tok.Length &&
                                         JapaneseRubyHelper.ShouldInsertSpace(tok, tokens[i + 1]);

                    string surf = tok.Surface ?? "";
                    if (surf.Contains('\n') || surf.Contains('\r'))
                    {
                        EmitTextWithNewlines(surf);
                        prevEnd = tok.Start + tok.Length;
                        continue;
                    }

                    var box = OverlayRubyFactory.CreateTokenBox(
                        tok, trailingSpace ? m.SpacePx : 0,
                        SubtitleBox.FontFamily, SubtitleBox.FontWeight, mainBrush, rubyBrush, m,
                        HandleTokenClick);
                    RubySubtitleBlock.Inlines.Add(new InlineUIContainer(box) { BaselineAlignment = BaselineAlignment.Bottom });
                    _rubyTokens.Add((box, Math.Max(1, surf.Length)));
                    prevEnd = tok.Start + tok.Length;
                }

                if (prevEnd < tx.Length)
                    EmitTextWithNewlines(tx.Substring(prevEnd));
            }

            StartRubyTypewriter(c, prevRaw, useTypewriter);
        }

        private void StartRubyTypewriter(AppConfig c, string prevRaw, bool useTypewriter)
        {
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
    }
}