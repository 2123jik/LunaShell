using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace LunaShell
{
    public partial class WorkbenchWindow
    {
        private GameRecord _resizingGame;
        private Point _resizeStartPos;
        private double _resizeStartW;
        private double _resizeStartH;
        private double _resizeAspect = 0.72;

        private void CoverHeightSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready) return;
            SharedWebViewEnv.Config.GameCardHeight = (int)CoverHeightSlider.Value;
            SharedWebViewEnv.SaveConfig();
            foreach (var g in _games) g.NotifyCardSizeChanged();
        }

        private void CardResizeThumb_DragStarted(object sender, DragStartedEventArgs e)
        {
            if (sender is not Thumb t || t.DataContext is not GameRecord g) return;
            _resizingGame = g;
            GamesList.SelectedItem = g;
            _resizeStartPos = Mouse.GetPosition(this);
            _resizeStartW = g.EffectiveCoverWidth;
            _resizeStartH = g.EffectiveCoverHeight;
            _resizeAspect = _resizeStartH > 0 ? _resizeStartW / _resizeStartH : 0.72;
        }

        private void CardResizeThumb_DragDelta(object sender, DragDeltaEventArgs e)
        {
            var g = _resizingGame;
            if (g == null) return;
            var cur = Mouse.GetPosition(this);
            double dx = cur.X - _resizeStartPos.X;
            double dy = cur.Y - _resizeStartPos.Y;

            int nextW, nextH;
            if ((Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            {
                nextW = (int)Math.Clamp(Math.Round(_resizeStartW + dx), 100, 640);
                nextH = (int)Math.Clamp(Math.Round(_resizeStartH + dy), 110, 560);
            }
            else
            {
                double scale = Math.Abs(dy) >= Math.Abs(dx)
                    ? (_resizeStartH + dy) / Math.Max(1.0, _resizeStartH)
                    : (_resizeStartW + dx) / Math.Max(1.0, _resizeStartW);
                nextH = (int)Math.Clamp(Math.Round(_resizeStartH * scale), 110, 560);
                nextW = (int)Math.Clamp(Math.Round(nextH * _resizeAspect), 100, 640);
            }

            if (g.CustomWidth == nextW && g.CustomHeight == nextH) return;
            g.CustomWidth = nextW;
            g.CustomHeight = nextH;
            g.NotifyCardSizeChanged();
            if (ReferenceEquals(_selectedGame, g))
            {
                DetailCardWidthBox.Text = g.CustomWidth.ToString();
                DetailCardHeightBox.Text = g.CustomHeight.ToString();
            }
        }

        private void CardResizeThumb_DragCompleted(object sender, DragCompletedEventArgs e)
        {
            if (_resizingGame != null)
            {
                GameDb.UpsertGame(_resizingGame);
                _resizingGame = null;
            }
        }

        private void GameResetCardSize_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame == null) return;
            _selectedGame.CustomWidth = 0;
            _selectedGame.CustomHeight = 0;
            _selectedGame.NotifyCardSizeChanged();
            DetailCardWidthBox.Text = "0";
            DetailCardHeightBox.Text = "0";
            GameDb.UpsertGame(_selectedGame);
        }
    }
}