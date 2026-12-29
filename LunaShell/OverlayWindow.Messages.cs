using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace LunaShell
{
    public partial class OverlayWindow
    {
        private const int WM_NCLBUTTONDOWN = 0x00A1;
        private const int HTCAPTION = 2;
        private const int VK_LBUTTON = 0x01;

        private DateTime _lastCopyLookupAt = DateTime.MinValue;
        private DateTime _subtitleActivatedWhileMagpieAt = DateTime.MinValue;
        private bool _mouseDownInSubtitle;
        private bool _mouseDownInRuby;
        private Point _mouseDownPoint;
        private bool _mouseDownWasStoppingTypewriter;

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessageW(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private void PushTextToOverlay(string speaker, string text, string badge = "")
        {
            _currentSpeaker = speaker ?? "";
            _currentText = text ?? "";

            bool isHist = !string.IsNullOrEmpty(badge);
            if (isHist)
            {
                HistBadgeText.Text = badge;
                HistBadgeBorder.Visibility = Visibility.Visible;
            }
            else
            {
                HistBadgeBorder.Visibility = Visibility.Collapsed;
            }

            RenderSubtitle(_currentSpeaker, _currentText, allowTypewriter: !isHist);
            SyncMagpieZOrderTick();
        }

        private async Task DoLookupAsync(string word, bool skipClipboard = false, string displayBadgeHint = null)
        {
            word = (word ?? "").Trim();
            bool recentMagpieSelect = (DateTime.UtcNow - _subtitleActivatedWhileMagpieAt).TotalSeconds < 10;
            _subtitleActivatedWhileMagpieAt = DateTime.MinValue;
            if (!_dictWin.IsVisible)
                _wasMagpieScalingBeforeLookup = MagpieInterop.IsMagpieScaling() || recentMagpieSelect;
            else
                _wasMagpieScalingBeforeLookup |= MagpieInterop.IsMagpieScaling() || recentMagpieSelect;
            bool isUrl = word.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                         word.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(word) && !isUrl)
            {
                if (!skipClipboard)
                {
                    try { Clipboard.SetText(word); } catch { }
                }
                if (SharedWebViewEnv.Config.AutoMinimizeOnLookup && !_wasMagpieScalingBeforeLookup)
                    Win32.Minimize(_gameHwnd);
            }
            try
            {
                await _dictWin.LookupAsync(word, _gameHwnd, displayBadgeHint);
            }
            catch (Exception ex)
            {
                AppLog.Write($"[LookupError] {ex}");
                MessageBox.Show(ex.Message, "LunaShell Dict Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void StartNativeDrag()
        {
            if ((GetAsyncKeyState(VK_LBUTTON) & 0x8000) == 0) return;
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero) return;
            ReleaseCapture();
            SendMessageW(hwnd, WM_NCLBUTTONDOWN, new IntPtr(HTCAPTION), IntPtr.Zero);
            SharedWebViewEnv.Config.OverlayLeft = Left;
            SharedWebViewEnv.Config.OverlayTop = Top;
            SharedWebViewEnv.SaveConfig();
        }

        private void DragBtn_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            StartNativeDrag();
        }

        private void Bar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (ReferenceEquals(e.OriginalSource, BarBorder))
            {
                e.Handled = true;
                StartNativeDrag();
            }
        }

        private void PaletteBtn_Click(object sender, RoutedEventArgs e) => _palette.Open();
        private void WorkbenchBtn_Click(object sender, RoutedEventArgs e) { _wbWin.Show(); _wbWin.Activate(); }
        private void MagpieBtn_Click(object sender, RoutedEventArgs e) => ToggleMagpieScaling();
        private void ShotBtn_Click(object sender, RoutedEventArgs e) => SendScreenshotSafe();
        private void DictBtn_Click(object sender, RoutedEventArgs e) => _ = DoLookupAsync("");
        private void CopyBtn_Click(object sender, RoutedEventArgs e) => CopyCurrentLine();
        private void HideBtn_Click(object sender, RoutedEventArgs e) => ToggleOverlay();

        private void RootStack_MouseEnter(object sender, MouseEventArgs e)
        {
            _pointerInOverlay = true;
            UpdateToolbarOpacity();
        }

        private void RootStack_MouseLeave(object sender, MouseEventArgs e)
        {
            _pointerInOverlay = false;
            UpdateToolbarOpacity();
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

        private void Overlay_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (e.Delta == 0) return;
            e.Handled = true;
            StepBacklog(e.Delta > 0 ? 1 : -1);
        }

        private void Overlay_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            bool hasSel = !string.IsNullOrWhiteSpace(SubtitleBox.SelectedText);
            if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                _palette.Open();
            }
            else if (e.Key == Key.PageUp || (e.Key == Key.Up && !hasSel))
            {
                e.Handled = true;
                StepBacklog(1);
            }
            else if (e.Key == Key.PageDown || (e.Key == Key.Down && !hasSel))
            {
                e.Handled = true;
                StepBacklog(-1);
            }
            else if (e.Key == Key.End)
            {
                e.Handled = true;
                JumpToLatestLine();
            }
            else if (e.Key == Key.Space)
            {
                e.Handled = true;
                SkipAnimation();
            }
        }
    }
}