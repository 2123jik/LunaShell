using System;
using System.Windows;
using System.Windows.Input;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private DateTime _lastCopyLookupAt = DateTime.MinValue;
        private bool _mouseDownInSubtitle;
        private bool _mouseDownInRuby;
        private Point _mouseDownPoint;
        private bool _mouseDownWasStoppingTypewriter;

        private void TriggerSelectionLookup(string sel, bool skipClipboard)
        {
            sel = (sel ?? "").Trim();
            if (string.IsNullOrEmpty(sel)) return;
            var now = DateTime.UtcNow;
            if ((now - _lastCopyLookupAt).TotalMilliseconds < 180) return;
            _lastCopyLookupAt = now;
            Dispatcher.BeginInvoke(() => _ = DoLookupAsync(sel, skipClipboard));
        }

        private void SubtitleBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
            {
                e.Handled = true;
                _mouseDownInSubtitle = false;
                StartNativeDrag();
                return;
            }
            _mouseDownWasStoppingTypewriter = _twTimer.IsEnabled;
            _mouseDownInSubtitle = true;
            _mouseDownPoint = e.GetPosition(SubtitleBox);
            StopTypewriter(true);
            if (!IsActive) Activate();
            Keyboard.Focus(SubtitleBox);
        }

        private void LookupToken(JapaneseToken token, int? displaySelStart = null, int? displaySelLen = null)
        {
            if (token == null || token.IsSkippable) return;

            if (displaySelStart.HasValue && displaySelLen.HasValue && SubtitleBox.Visibility == Visibility.Visible)
            {
                int selStart = displaySelStart.Value;
                int selLen = displaySelLen.Value;
                _ = Dispatcher.BeginInvoke(() =>
                {
                    if (selStart >= 0 && selStart + selLen <= (SubtitleBox.Text?.Length ?? 0))
                        SubtitleBox.Select(selStart, selLen);
                });
            }

            string lookupWord = token.BestLookupForm;
            string badgeHint = string.Equals(token.Surface, lookupWord, StringComparison.Ordinal)
                ? null
                : $"{token.Surface} → {lookupWord}";
            _ = DoLookupAsync(lookupWord, skipClipboard: false, displayBadgeHint: badgeHint);
        }

        private void SubtitleBox_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_mouseDownInSubtitle) return;
            _mouseDownInSubtitle = false;

            if (_mouseDownWasStoppingTypewriter || e.ClickCount > 1) return;
            if (!SharedWebViewEnv.Config.SudachiEnabled || !SharedWebViewEnv.Config.OverlayClickLookup) return;
            if (!string.IsNullOrEmpty(SubtitleBox.SelectedText)) return;

            var upPoint = e.GetPosition(SubtitleBox);
            if (Math.Abs(upPoint.X - _mouseDownPoint.X) > SystemParameters.MinimumHorizontalDragDistance ||
                Math.Abs(upPoint.Y - _mouseDownPoint.Y) > SystemParameters.MinimumVerticalDragDistance)
                return;

            string displayText = SubtitleBox.Text ?? "";
            if (string.IsNullOrEmpty(displayText)) return;

            int charIdx = SubtitleBox.GetCharacterIndexFromPoint(upPoint, snapToText: false);
            if (charIdx < 0 || charIdx >= displayText.Length) return;

            int textIdx = charIdx - _currentTextStartInDisplay;
            if (textIdx < 0) return;

            if (!JapaneseTokenizerService.IsAvailable)
            {
                ShowToast(JapaneseTokenizerService.StatusMessage);
                return;
            }

            if (_displayTokenSpans.Count > 0)
            {
                var span = JapaneseTokenizerService.FindDisplayTokenAt(_displayTokenSpans, textIdx);
                if (span == null || span.Token.IsSkippable) return;
                LookupToken(span.Token, _currentTextStartInDisplay + span.DisplayStart, span.DisplayLength);
                return;
            }

            if (textIdx >= _currentText.Length) return;
            var tokens = (_tokenizedForText == _currentText && _currentTokens.Count > 0)
                ? _currentTokens
                : JapaneseTokenizerService.Tokenize(_currentText);
            _currentTokens = tokens;
            _tokenizedForText = _currentText;

            var token = JapaneseTokenizerService.FindTokenAt(tokens, textIdx);
            if (token == null || token.IsSkippable) return;
            LookupToken(token, _currentTextStartInDisplay + token.Start, token.Length);
        }

        private void RubySubtitleBlock_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
            {
                e.Handled = true;
                _mouseDownInRuby = false;
                StartNativeDrag();
                return;
            }
            _mouseDownWasStoppingTypewriter = _twTimer.IsEnabled;
            _mouseDownInRuby = true;
            _mouseDownPoint = e.GetPosition(RubySubtitleBlock);
            StopTypewriter(true);
            if (!IsActive) Activate();
        }

        private bool TryConsumeRubyTokenClick(MouseButtonEventArgs e)
        {
            if (!_mouseDownInRuby) return false;
            _mouseDownInRuby = false;
            if (_mouseDownWasStoppingTypewriter || e.ClickCount > 1) return false;
            if (!SharedWebViewEnv.Config.SudachiEnabled || !SharedWebViewEnv.Config.OverlayClickLookup) return false;

            var upPoint = e.GetPosition(RubySubtitleBlock);
            return Math.Abs(upPoint.X - _mouseDownPoint.X) <= SystemParameters.MinimumHorizontalDragDistance &&
                   Math.Abs(upPoint.Y - _mouseDownPoint.Y) <= SystemParameters.MinimumVerticalDragDistance;
        }

        private void RubySubtitleBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            _mouseDownInRuby = false;
        }

        private void SubtitleLookupCurrent_Click(object sender, RoutedEventArgs e)
        {
            _ = DoLookupAsync(_currentText);
        }

        private void SubtitleBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C)
            {
                string sel = (SubtitleBox.SelectedText ?? "").Trim();
                if (!string.IsNullOrEmpty(sel))
                    TriggerSelectionLookup(sel, skipClipboard: true);
            }
        }

        private void SubtitleBox_Copying(object sender, DataObjectCopyingEventArgs e)
        {
            TriggerSelectionLookup(SubtitleBox.SelectedText, skipClipboard: true);
        }

        private void SubtitleLookup_Click(object sender, RoutedEventArgs e)
        {
            string sel = (SubtitleBox.SelectedText ?? "").Trim();
            _ = DoLookupAsync(string.IsNullOrEmpty(sel) ? _currentText : sel);
        }
    }
}