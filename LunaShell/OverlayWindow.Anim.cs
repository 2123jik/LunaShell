using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;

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
        private bool[] _insertedSpaceMask;
        private string _tokenizedForText = "";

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
                _insertedSpaceMask = null;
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
                _insertedSpaceMask = null;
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
            HashSet<int> inserted = null;
            if (tokens.Count > 0)
            {
                var (spaced, spans, ins) = JapaneseRubyHelper.BuildDisplaySpansWithMask(
                    tx, tokens, insertWordSpaces: c.SudachiEnabled && c.OverlayWordSpacing);
                displayTx = spaced;
                _displayTokenSpans = spans;
                inserted = ins;
            }
            else
            {
                _displayTokenSpans = Array.Empty<DisplayTokenSpan>();
            }

            string full = FormatDisplayLine(sp, displayTx, out _currentTextStartInDisplay);
            _insertedSpaceMask = BuildInsertedMask(full.Length, _currentTextStartInDisplay, inserted);
            string prev = _twLastRendered;
            _twLastRendered = full;
            _twFullText = full;
            MeasureBlock.Text = full;

            if (_subtitleHidden || !allowTypewriter || !c.TypewriterEnabled || c.TypewriterSpeedMs <= 0)
            {
                SubtitleBox.Text = full;
                return;
            }

            StartPlainTypewriter(c, full, prev);
        }

        private void StartPlainTypewriter(AppConfig c, string full, string prev)
        {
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
            int curPos = 0, startCluster = 0;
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
            if (_rubyTypewriterActive)
            {
                if (_rubyTwIndex >= _rubyTokens.Count) { _twTimer.Stop(); return; }
                var item = _rubyTokens[_rubyTwIndex++];
                item.box.Opacity = 1;
                if (_rubyTwIndex >= _rubyTokens.Count) { _twTimer.Stop(); return; }
                int bMs = Math.Max(1, SharedWebViewEnv.Config.TypewriterSpeedMs);
                _twTimer.Interval = TimeSpan.FromMilliseconds(Math.Max(12, bMs * item.charWeight));
                return;
            }

            if (_twIndex >= _twClusters.Count)
            {
                _twTimer.Stop();
                if (SubtitleBox.Text != _twFullText) SubtitleBox.Text = _twFullText;
                return;
            }

            string ch = _twClusters[_twIndex++];
            SubtitleBox.Text += ch;
            if (_twIndex >= _twClusters.Count) { _twTimer.Stop(); return; }

            int baseMs = Math.Max(1, SharedWebViewEnv.Config.TypewriterSpeedMs);
            int delay = baseMs;
            if (string.IsNullOrWhiteSpace(ch)) delay = 1;
            else if (ch.Length == 1 && "。！？…!?".Contains(ch[0])) delay = (int)Math.Round(baseMs * 2.2);
            else if (ch.Length == 1 && "、，,".Contains(ch[0])) delay = (int)Math.Round(baseMs * 1.4);
            _twTimer.Interval = TimeSpan.FromMilliseconds(delay);
        }

        private static bool[] BuildInsertedMask(int totalLen, int textStart, HashSet<int> inserted)
        {
            if (inserted == null || inserted.Count == 0 || totalLen <= 0) return null;
            var mask = new bool[totalLen];
            foreach (int idx in inserted)
            {
                int pos = textStart + idx;
                if (pos >= 0 && pos < totalLen) mask[pos] = true;
            }
            return mask;
        }

        private void StopTypewriter(bool finishNow)
        {
            _twTimer?.Stop();
            if (!finishNow) return;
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
}