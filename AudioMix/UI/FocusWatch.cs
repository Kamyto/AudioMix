using System;
using System.Windows;
using System.Windows.Threading;
using AudioMix.Shell;

namespace AudioMix.UI
{
    /// <summary>
    /// Closes the flyout when the user goes elsewhere. Windows does not always give the focus to a window that opens by
    /// itself: in that case the flyout never loses it either, and it closes with a click outside, or when the
    /// pointer has been away for a while.
    /// </summary>
    internal sealed class FocusWatch
    {
        private static readonly TimeSpan s_timeAway = TimeSpan.FromSeconds(3);

        private const int LeftButton = 1;
        private const int RightButton = 2;
        private const int MiddleButton = 4;

        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        private readonly Func<Point, bool> _isOverFlyout;
        private readonly Action _onLeft;
        private IntPtr _firstWindow;
        private bool _hasHadFocus;
        private DateTime _lastTimeOver;

        public FocusWatch(Func<Point, bool> isOverFlyout, Action onLeft)
        {
            _isOverFlyout = isOverFlyout;
            _onLeft = onLeft;
            _timer.Tick += (_, __) =>
            {
                if (HasUserLeft())
                {
                    _onLeft();
                }
            };
        }

        public void Start()
        {
            _firstWindow = User32.GetForegroundWindow();
            _hasHadFocus = Flyout.IsOwnWindow(_firstWindow);
            _lastTimeOver = DateTime.UtcNow;
            // Forgets the click that opened the flyout.
            HasClicked();
            _timer.Start();
        }

        public void Stop() => _timer.Stop();

        private bool HasUserLeft()
        {
            IntPtr window = User32.GetForegroundWindow();
            if (window == IntPtr.Zero)
            {
                // The focus is moving from one window to another.
                return false;
            }
            if (Flyout.IsOwnWindow(window))
            {
                _hasHadFocus = true;
                return false;
            }
            if (_hasHadFocus || window != _firstWindow)
            {
                return true;
            }
            NativePoint pointer = User32.CursorPosition;
            if (_isOverFlyout(new Point(pointer.X, pointer.Y)))
            {
                _lastTimeOver = DateTime.UtcNow;
                return false;
            }
            return HasClicked() || DateTime.UtcNow - _lastTimeOver > s_timeAway;
        }

        // All three are asked, because asking also forgets.
        private static bool HasClicked() =>
            User32.WasPressed(LeftButton) | User32.WasPressed(RightButton) | User32.WasPressed(MiddleButton);
    }
}
