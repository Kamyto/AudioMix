using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AudioMix.Audio;
using AudioMix.Shell;

namespace AudioMix.UI
{
    /// <summary>
    /// The window that opens from the tray icon: when it opens and closes, where it goes, and how it moves.
    /// It is made of two panels, which slide in and out together.
    /// </summary>
    internal sealed class Flyout
    {
        private enum State
        {
            Hidden,
            Opening,
            Open,
            Closing
        }

        // After closing: a click on the tray icon first closes the flyout, because it takes the focus away,
        // and must not open it again.
        private static readonly TimeSpan s_pauseAfterClosing = TimeSpan.FromMilliseconds(150);

        private static readonly int s_processId = Process.GetCurrentProcess().Id;

        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
        private readonly Mixer _mixer;
        private readonly Settings _settings;
        private readonly Action _focusTray;
        private readonly PeakMeters _meters;
        private readonly FocusWatch _focusWatch;
        private readonly MixerPanel _main = new MixerPanel(saysWhenEmpty: true);
        private readonly MixerPanel _others = new MixerPanel(saysWhenEmpty: false) { Topmost = true };

        private State _state;
        private bool _isSliding;
        private bool _hasToClose;
        private bool _isExpanded;
        private bool _areOthersShown;
        private volatile int _othersMove;
        private IntPtr _windowBeforeHotkey;

        public Flyout(Mixer mixer, Settings settings, Action focusTray)
        {
            _mixer = mixer;
            _settings = settings;
            _focusTray = focusTray;
            _isExpanded = settings.IsExpanded;
            _meters = new PeakMeters(() => _areOthersShown ? _main.Devices.Concat(_others.Devices) : _main.Devices);
            _focusWatch = new FocusWatch(IsPointOverPanels, () => Close(returnFocus: false));

            _main.ChevronClicked += ToggleExpanded;
            _main.TurnChevron(_isExpanded, isAnimated: false);
            foreach (MixerPanel panel in new[] { _main, _others })
            {
                // Later, when the new height is known.
                panel.BodyHeightChanged += () => _dispatcher.BeginInvoke((Action)Place, DispatcherPriority.Loaded);
                panel.Deactivated += OnDeactivated;
                panel.PreviewKeyDown += OnKeyDown;
                panel.Closing += (_, e) =>
                {
                    // Alt + F4.
                    e.Cancel = true;
                    Close(returnFocus: true);
                };
            }
            _mixer.DevicesChanged += UpdateDevices;
            UpdateDevices();
        }

        private bool ShouldShowOthers => _isExpanded && _others.Devices.Count > 0;

        /// <param name="isFromKeyboard">When it closes, the keyboard focus goes back to where it was.</param>
        public void Toggle(bool isFromKeyboard)
        {
            if (_state == State.Hidden)
            {
                Open();
            }
            else if (_state == State.Open)
            {
                Close(isFromKeyboard);
            }
        }

        public void ToggleFromHotkey()
        {
            if (_state == State.Hidden)
            {
                _windowBeforeHotkey = User32.GetForegroundWindow();
            }
            Toggle(isFromKeyboard: true);
        }

        public void Close(bool returnFocus)
        {
            if (_state == State.Opening)
            {
                _hasToClose = true;
            }
            if (_state != State.Open)
            {
                return;
            }
            _state = State.Closing;
            _focusWatch.Stop();
            _meters.Stop();
            _main.FocusFirstCard();
            if (returnFocus && _windowBeforeHotkey != IntPtr.Zero)
            {
                User32.SetForegroundWindow(_windowBeforeHotkey);
            }
            else if (returnFocus)
            {
                _focusTray();
            }
            _windowBeforeHotkey = IntPtr.Zero;

            _areOthersShown = false;
            _othersMove++;
            _others.FreezeOpacity();
            SlideOut();
        }

        /// <summary>After a change of theme.</summary>
        public void RefreshBackdrop()
        {
            _main.RefreshBackdrop();
            _others.RefreshBackdrop();
        }

        private void Open()
        {
            _state = State.Opening;
            _main.ShowActivated = true;
            _main.ShowCloaked();
            _main.ScrollToTop();
            if (ShouldShowOthers)
            {
                _areOthersShown = true;
                _othersMove++;
                _others.SetOpacity(1);
                _others.ShowCloaked();
                _others.ScrollToTop();
            }
            Place();
            _main.FocusFirstCard();
            // WPF removes the focus rectangles when it has nothing else to do: only then the picture is ready.
            _dispatcher.BeginInvoke((Action)SlideIn, DispatcherPriority.ApplicationIdle);
        }

        private void SlideIn()
        {
            _main.Topmost = true;
            _main.Activate();
            MixerPanel[] panels = VisiblePanels();
            if (!Motion.IsEnabled)
            {
                Array.ForEach(panels, panel => panel.Uncloak());
                OnOpened();
                return;
            }
            Taskbar taskbar = Taskbar.Find();
            Array.ForEach(panels, panel => panel.PlaceBehind(taskbar.Handle));
            _isSliding = true;
            Motion.Slide(Handles(panels), from: WayOut(panels, taskbar), to: default, isEntrance: true,
                started: () => Array.ForEach(panels, panel => panel.Uncloak()),
                isCancelled: () => false,
                completed: () => _dispatcher.BeginInvoke((Action)OnOpened));
        }

        private void OnOpened()
        {
            _isSliding = false;
            Array.ForEach(VisiblePanels(), panel => panel.PlaceBehind(User32.TopMost));
            _main.Focus();
            User32.SetForegroundWindow(_main.Handle());
            _state = State.Open;
            _meters.Start();
            _focusWatch.Start();
            if (_hasToClose)
            {
                _hasToClose = false;
                Close(returnFocus: false);
                return;
            }
            // Something may have changed during the animation.
            Place();
            UpdateOthers();
        }

        private void SlideOut()
        {
            MixerPanel[] panels = VisiblePanels();
            Taskbar taskbar = Taskbar.Find();
            if (!Motion.IsEnabled)
            {
                OnClosed();
                return;
            }
            Array.ForEach(panels, panel => panel.PlaceBehind(taskbar.Handle));
            Motion.Slide(Handles(panels), from: default, to: WayOut(panels, taskbar), isEntrance: false,
                started: null,
                isCancelled: () => false,
                completed: () => _dispatcher.BeginInvoke((Action)OnClosed));
        }

        private async void OnClosed()
        {
            _others.HideAndCloak();
            _others.SetOpacity(1);
            _main.HideAndCloak();
            await System.Threading.Tasks.Task.Delay(s_pauseAfterClosing);
            _state = State.Hidden;
        }

        private void ToggleExpanded()
        {
            if (_state != State.Open)
            {
                return;
            }
            _isExpanded = !_isExpanded;
            _settings.IsExpanded = _isExpanded;
            _main.TurnChevron(_isExpanded, Motion.IsEnabled);
            UpdateOthers();
        }

        /// <summary>Shows or hides the second panel, while the flyout is open.</summary>
        private void UpdateOthers()
        {
            if (_state == State.Open && ShouldShowOthers != _areOthersShown)
            {
                if (_areOthersShown)
                {
                    HideOthers();
                }
                else
                {
                    ShowOthers();
                }
            }
        }

        private void ShowOthers()
        {
            _areOthersShown = true;
            int move = ++_othersMove;
            // It may still be on its way out.
            bool wasVisible = _others.IsVisible;
            User32.GetWindowRect(_others.Handle(), out NativeRect previous);
            _others.ShowCloaked();
            Place();
            if (!Motion.IsEnabled)
            {
                _others.SetOpacity(1);
                _others.Uncloak();
                return;
            }
            if (!wasVisible)
            {
                _others.SetOpacity(0);
                _others.ScrollToTop();
            }
            Motion.Slide(Handles(_others),
                from: wasVisible ? previous.ToRect().TopLeft - _others.Bounds.TopLeft : TowardsMain(),
                to: default,
                isEntrance: true,
                started: _others.Uncloak,
                isCancelled: () => move != _othersMove,
                completed: () => _dispatcher.BeginInvoke((Action)Place));
            _others.FadeTo(1, Motion.Entrance, Motion.Decelerate);
        }

        private void HideOthers()
        {
            _areOthersShown = false;
            int move = ++_othersMove;
            if (!Motion.IsEnabled)
            {
                _others.HideAndCloak();
                return;
            }
            User32.GetWindowRect(_others.Handle(), out NativeRect current);
            _others.FadeTo(0, Motion.Exit, Motion.Accelerate);
            Motion.Slide(Handles(_others),
                from: default,
                to: _others.Bounds.TopLeft + TowardsMain() - current.ToRect().TopLeft,
                isEntrance: false,
                started: null,
                isCancelled: () => move != _othersMove,
                completed: () => _dispatcher.BeginInvoke((Action)(() =>
                {
                    if (move == _othersMove)
                    {
                        _others.HideAndCloak();
                    }
                })));
        }

        /// <summary>Sends the default device to the first panel, and all the others to the second one.</summary>
        private void UpdateDevices()
        {
            // Without a default device the first panel keeps the one that it has.
            AudioDevice main = _mixer.Default ?? _main.Devices.Intersect(_mixer.Devices).Concat(_mixer.Devices).FirstOrDefault();
            Synchronize(_main.Devices, _mixer.Devices.Where(device => device == main).ToList());
            Synchronize(_others.Devices, _mixer.Devices.Where(device => device != main).ToList());
            _main.ShowChevron(_others.Devices.Count > 0);
            UpdateOthers();
        }

        /// <summary>Keeps the cards that do not change, instead of creating all of them again.</summary>
        private static void Synchronize(ObservableCollection<AudioDevice> shown, List<AudioDevice> wanted)
        {
            foreach (AudioDevice device in shown.Except(wanted).ToList())
            {
                shown.Remove(device);
            }
            for (int i = 0; i < wanted.Count; i++)
            {
                int index = shown.IndexOf(wanted[i]);
                if (index < 0)
                {
                    shown.Insert(i, wanted[i]);
                }
                else if (index != i)
                {
                    shown.Move(index, i);
                }
            }
        }

        /// <summary>Puts the first panel next to the taskbar, in the corner of the tray, and the second one beside it.</summary>
        private void Place()
        {
            if (_isSliding || (_state != State.Opening && _state != State.Open))
            {
                return;
            }
            Taskbar taskbar = Taskbar.Find();
            Rect free = taskbar.FreeArea;
            bool isOnTop = taskbar.Edge == ScreenEdge.Top;

            PlaceTwiceIfScaleChanges(_main, scale =>
            {
                double gap = MixerPanel.Gap * scale;
                double width = _main.WantedWidth * scale;
                double height = Math.Min(_main.MeasureHeight(), free.Height - 2 * gap);
                double left = taskbar.Edge == ScreenEdge.Left ? free.Left + gap : free.Right - gap - width;
                double top = isOnTop ? free.Top + gap : free.Bottom - gap - height;
                return new Rect(left, top, width, Math.Max(0, height));
            });
            if (!_areOthersShown)
            {
                return;
            }
            PlaceTwiceIfScaleChanges(_others, scale =>
            {
                Rect main = _main.Bounds;
                double gap = MixerPanel.Gap * scale;
                double room = isOnTop ? free.Bottom - main.Bottom - 2 * gap : main.Top - free.Top - 2 * gap;
                double height = Math.Max(0, Math.Min(_others.MeasureHeight(), room));
                return new Rect(main.Left, isOnTop ? main.Bottom + gap : main.Top - gap - height, main.Width, height);
            });
        }

        /// <summary>The first move can take the window to a screen with another scale, and so change its size.</summary>
        private static void PlaceTwiceIfScaleChanges(MixerPanel panel, Func<double, Rect> choosePlace)
        {
            double scale = panel.Scale;
            panel.MoveTo(choosePlace(scale));
            if (panel.Scale != scale)
            {
                panel.MoveTo(choosePlace(panel.Scale));
            }
        }

        /// <summary>The short way that the second panel makes when it appears by itself.</summary>
        private Vector TowardsMain()
        {
            double distance = MixerPanel.Gap * _main.Scale;
            return new Vector(0, _others.Bounds.Top < _main.Bounds.Top ? distance : -distance);
        }

        /// <summary>The way from the place of the panels to beyond the edge of the screen, behind the taskbar.</summary>
        private static Vector WayOut(MixerPanel[] panels, Taskbar taskbar)
        {
            Rect all = panels.Select(panel => panel.Bounds).Aggregate(Rect.Union);
            switch (taskbar.Edge)
            {
                case ScreenEdge.Left:
                    return new Vector(taskbar.Screen.Left - all.Right, 0);
                case ScreenEdge.Top:
                    return new Vector(0, taskbar.Screen.Top - all.Bottom);
                case ScreenEdge.Right:
                    return new Vector(taskbar.Screen.Right - all.Left, 0);
                default:
                    return new Vector(0, taskbar.Screen.Bottom - all.Top);
            }
        }

        private MixerPanel[] VisiblePanels() => new[] { _main, _others }.Where(panel => panel.IsVisible).ToArray();

        private static IntPtr[] Handles(params MixerPanel[] panels) => panels.Select(panel => panel.Handle()).ToArray();

        private bool IsPointOverPanels(Point point) => VisiblePanels().Any(panel => panel.Bounds.Contains(point));

        private void OnDeactivated(object sender, EventArgs e)
        {
            // Later, when it is known which window has the focus now.
            _dispatcher.BeginInvoke((Action)(() =>
            {
                IntPtr window = User32.GetForegroundWindow();
                if (_state == State.Open && window != _main.Handle() && window != _others.Handle())
                {
                    Close(returnFocus: false);
                }
            }), DispatcherPriority.Background);
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Close(returnFocus: true);
            }
            else if (e.SystemKey == Key.Space && Keyboard.Modifiers == ModifierKeys.Alt)
            {
                // The menu to move and close the window.
                e.Handled = true;
            }
        }

        public static bool IsOwnWindow(IntPtr window)
        {
            User32.GetWindowThreadProcessId(window, out int processId);
            return processId == s_processId;
        }
    }
}
