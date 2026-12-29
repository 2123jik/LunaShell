using System;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private DateTime _lastCopyLookupAt = DateTime.MinValue;
        private bool _mouseDownInSubtitle;
        private bool _mouseDownInRuby;
        private bool _mouseDownHadSelection;
        private bool _suppressClickLookup;
        private bool _autoSelectedFromClick;
        private int _mouseDownCharIndex = -1;
        private Point _mouseDownPoint;
        private bool _mouseDownWasStoppingTypewriter;
        private DispatcherTimer _clickLookupTimer;
        private Action _pendingClickLookup;

        private static string ClickMode => SharedWebViewEnv.Config.OverlayClickLookupMode ?? "left";

        private void CancelPendingClickLookup()
        {
            _clickLookupTimer?.Stop();
            _pendingClickLookup = null;
        }

        private void ScheduleOrRunClickLookup(Action action, bool immediate)
        {
            if (immediate)
            {
                CancelPendingClickLookup();
                action();
                return;
            }
            _clickLookupTimer ??= new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
            _clickLookupTimer.Stop();
            _clickLookupTimer.Tick -= ClickLookupTimer_Tick;
            _clickLookupTimer.Tick += ClickLookupTimer_Tick;
            _pendingClickLookup = action;
            _clickLookupTimer.Start();
        }

        private void ClickLookupTimer_Tick(object sender, EventArgs e)
        {
            _clickLookupTimer.Stop();
            var act = _pendingClickLookup;
            _pendingClickLookup = null;
            if (_exiting) return;
            act?.Invoke();
        }

        private void TriggerSelectionLookup(string sel, bool skipClipboard)
        {
            sel = (sel ?? "").Trim();
            if (string.IsNullOrEmpty(sel)) return;
            var now = DateTime.UtcNow;
            if ((now - _lastCopyLookupAt).TotalMilliseconds < 180) return;
            _lastCopyLookupAt = now;
            Dispatcher.BeginInvoke(() => _ = DoLookupAsync(sel, skipClipboard));
        }

        private void SubtitleBox_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle) return;
            if (!SharedWebViewEnv.Config.SudachiEnabled || !SharedWebViewEnv.Config.OverlayClickLookup || ClickMode != "middle") return;
            CancelPendingClickLookup();
            _mouseDownPoint = e.GetPosition(SubtitleBox);
            _mouseDownWasStoppingTypewriter = _twTimer.IsEnabled;
            StopTypewriter(true);
            e.Handled = true;
        }

        private void SubtitleBox_PreviewMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle) return;
            if (!SharedWebViewEnv.Config.SudachiEnabled || !SharedWebViewEnv.Config.OverlayClickLookup || ClickMode != "middle") return;
            e.Handled = true;
            if (_mouseDownWasStoppingTypewriter) return;
            var upPoint = e.GetPosition(SubtitleBox);
            if (!IsWithinClickTolerance(_mouseDownPoint, upPoint)) return;
            LookupAtSubtitlePoint(upPoint);
        }

        private void SubtitleBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            CancelPendingClickLookup();
            if ((Keyboard.Modifiers & ModifierKeys.Alt) != 0)
            {
                e.Handled = true;
                _mouseDownInSubtitle = false;
                StartNativeDrag();
                return;
            }
            _autoSelectedFromClick = false;
            if (e.ClickCount >= 2)
            {
                _suppressClickLookup = true;
                _mouseDownInSubtitle = false;
                return;
            }
            _suppressClickLookup = false;
            _mouseDownWasStoppingTypewriter = _twTimer.IsEnabled;
            _mouseDownHadSelection = !string.IsNullOrEmpty(SubtitleBox.SelectedText);
            _mouseDownInSubtitle = true;
            _mouseDownPoint = e.GetPosition(SubtitleBox);
            _mouseDownCharIndex = SubtitleBox.GetCharacterIndexFromPoint(_mouseDownPoint, snapToText: true);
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
                    {
                        _autoSelectedFromClick = true;
                        SubtitleBox.Select(selStart, selLen);
                    }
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

            if (_suppressClickLookup || _mouseDownWasStoppingTypewriter || e.ClickCount > 1) return;
            if (!SharedWebViewEnv.Config.SudachiEnabled || !SharedWebViewEnv.Config.OverlayClickLookup) return;

            string mode = ClickMode;
            if (mode == "middle") return;
            if (mode == "ctrl_left")
            {
                if ((Keyboard.Modifiers & ModifierKeys.Control) == 0) return;
                var pt = e.GetPosition(SubtitleBox);
                if (!IsWithinClickTolerance(_mouseDownPoint, pt)) return;
                e.Handled = true;
                LookupAtSubtitlePoint(pt);
                return;
            }

            if (Keyboard.Modifiers != ModifierKeys.None || _mouseDownHadSelection) return;
            if (!string.IsNullOrEmpty(SubtitleBox.SelectedText)) return;

            var upPoint = e.GetPosition(SubtitleBox);
            if (!IsWithinClickTolerance(_mouseDownPoint, upPoint)) return;
            int upCharIdx = SubtitleBox.GetCharacterIndexFromPoint(upPoint, snapToText: true);
            if (_mouseDownCharIndex >= 0 && upCharIdx >= 0 && upCharIdx != _mouseDownCharIndex) return;

            string expectedLine = _twFullText;
            ScheduleOrRunClickLookup(() =>
            {
                if (!string.Equals(_twFullText, expectedLine, StringComparison.Ordinal)) return;
                if (!string.IsNullOrEmpty(SubtitleBox.SelectedText)) return;
                LookupAtSubtitlePoint(upPoint);
            }, immediate: false);
        }

        private void LookupAtSubtitlePoint(Point pt)
        {
            string displayText = SubtitleBox.Text ?? "";
            if (string.IsNullOrEmpty(displayText)) return;

            int charIdx = SubtitleBox.GetCharacterIndexFromPoint(pt, snapToText: false);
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

        private static bool IsWithinClickTolerance(Point a, Point b) =>
            Math.Abs(b.X - a.X) <= SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(b.Y - a.Y) <= SystemParameters.MinimumVerticalDragDistance;

        private void RubySubtitleBlock_PreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle) return;
            if (!SharedWebViewEnv.Config.SudachiEnabled || !SharedWebViewEnv.Config.OverlayClickLookup || ClickMode != "middle") return;
            _mouseDownInRuby = true;
            _mouseDownWasStoppingTypewriter = _twTimer.IsEnabled;
            _mouseDownPoint = e.GetPosition(RubySubtitleBlock);
            StopTypewriter(true);
            e.Handled = true;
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

            string mode = ClickMode;
            if (mode == "middle" && e.ChangedButton != MouseButton.Middle) return false;
            if (mode == "ctrl_left" && (e.ChangedButton != MouseButton.Left || (Keyboard.Modifiers & ModifierKeys.Control) == 0)) return false;
            if (mode == "left" && (e.ChangedButton != MouseButton.Left || Keyboard.Modifiers != ModifierKeys.None)) return false;

            return IsWithinClickTolerance(_mouseDownPoint, e.GetPosition(RubySubtitleBlock));
        }

        private void RubySubtitleBlock_MouseLeftButtonUp(object sender, MouseButtonEventArgs e) => _mouseDownInRuby = false;
        private void SubtitleLookupCurrent_Click(object sender, RoutedEventArgs e) => _ = DoLookupAsync(_currentText);

        private string GetCleanSelectedText()
        {
            string sel = SubtitleBox.SelectedText ?? "";
            if (string.IsNullOrEmpty(sel) || _insertedSpaceMask == null) return sel;
            int start = SubtitleBox.SelectionStart;
            int len = SubtitleBox.SelectionLength;
            if (start < 0 || len <= 0 || start >= _insertedSpaceMask.Length) return sel;

            string full = SubtitleBox.Text ?? "";
            int end = Math.Min(start + len, Math.Min(full.Length, _insertedSpaceMask.Length));
            var sb = new StringBuilder(len);
            for (int i = start; i < end; i++)
                if (!_insertedSpaceMask[i]) sb.Append(full[i]);
            return sb.ToString();
        }

        private void SubtitleBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (Keyboard.Modifiers == ModifierKeys.Control && e.Key == Key.C)
            {
                if (_autoSelectedFromClick) return;
                string sel = GetCleanSelectedText().Trim();
                if (!string.IsNullOrEmpty(sel))
                    TriggerSelectionLookup(sel, skipClipboard: true);
            }
            else if (e.Key != Key.LeftCtrl && e.Key != Key.RightCtrl)
            {
                _autoSelectedFromClick = false;
            }
        }

        private void SubtitleBox_Copying(object sender, DataObjectCopyingEventArgs e)
        {
            string cleanSel = GetCleanSelectedText();
            if (_insertedSpaceMask != null && cleanSel != SubtitleBox.SelectedText)
            {
                e.DataObject.SetData(DataFormats.UnicodeText, cleanSel);
                e.DataObject.SetData(DataFormats.Text, cleanSel);
                e.DataObject.SetData(DataFormats.StringFormat, cleanSel);
            }
            if (!_autoSelectedFromClick)
                TriggerSelectionLookup(cleanSel, skipClipboard: true);
        }

        private void SubtitleLookup_Click(object sender, RoutedEventArgs e)
        {
            string sel = GetCleanSelectedText().Trim();
            _ = DoLookupAsync(string.IsNullOrEmpty(sel) ? _currentText : sel);
        }
    }
}