using System;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Animation;
using AudioMix.Audio;
using AudioMix.Shell;

namespace AudioMix.UI
{
    /// <summary>
    /// A borderless window with a list of devices. The flyout has two: one for the default device, and one beside it for
    /// the others. Both exist all the time; while hidden they are also cloaked, so that they can be laid out and
    /// drawn before anyone sees them.
    /// </summary>
    internal partial class MixerPanel : Window
    {
        /// <summary>The distance from the edge of the screen, and between the two panels.</summary>
        public const double Gap = 12;

        private readonly bool _saysWhenEmpty;

        /// <param name="saysWhenEmpty">Whether to say that there are no devices when the list is empty.</param>
        public MixerPanel(bool saysWhenEmpty)
        {
            _saysWhenEmpty = saysWhenEmpty;
            InitializeComponent();
            AllowsTransparency = !WindowEffects.HasSystemBackdrop;
            Devices.CollectionChanged += (_, __) => UpdateNoDevicesCard();
            UpdateNoDevicesCard();
            Cards.ItemsSource = Devices;
            Chevron.Click += (_, __) => ChevronClicked?.Invoke();
            Body.SizeChanged += (_, e) =>
            {
                if (e.HeightChanged)
                {
                    BodyHeightChanged?.Invoke();
                }
            };
            CreateHidden();
        }

        public event Action ChevronClicked;

        public event Action BodyHeightChanged;

        public ObservableCollection<AudioDevice> Devices { get; } = new ObservableCollection<AudioDevice>();

        /// <summary>Where the panel belongs on the screen, even while it is moving.</summary>
        public Rect Bounds { get; private set; }

        /// <summary>Physical pixels for each WPF unit.</summary>
        public double Scale => PresentationSource.FromVisual(this)?.CompositionTarget.TransformToDevice.M22 ?? 1;

        /// <summary>
        /// The width that the panel should have, in WPF units. The Width property cannot tell: WPF overwrites it with
        /// the current one each time the window is resized.
        /// </summary>
        public double WantedWidth => (double)FindResource("PanelWidth");

        public void ShowChevron(bool isVisible) => Chevron.Visibility = isVisible ? Visibility.Visible : Visibility.Collapsed;

        public void TurnChevron(bool isExpanded, bool isAnimated)
        {
            double angle = isExpanded ? 180 : 0;
            ChevronRotation.BeginAnimation(RotateTransform.AngleProperty,
                Motion.To(angle, isAnimated ? Motion.Entrance : TimeSpan.Zero, Motion.Decelerate));
            AutomationProperties.SetName(Chevron, isExpanded ? Strings.Collapse : Strings.Expand);
        }

        /// <summary>Shows the window, which stays invisible until it is uncloaked.</summary>
        public void ShowCloaked()
        {
            Show();
            RefreshBackdrop();
        }

        public void Uncloak() => this.SetCloaked(false);

        public void HideAndCloak()
        {
            this.SetCloaked(true);
            if (!WindowEffects.HasSystemBackdrop)
            {
                this.RemoveTintedBlur();
            }
            Hide();
        }

        public void RefreshBackdrop()
        {
            if (WindowEffects.HasSystemBackdrop)
            {
                this.ShowBackdrop();
            }
            else if (IsVisible)
            {
                this.ShowTintedBlur();
            }
        }

        /// <summary>The height, in physical pixels, that shows the whole content.</summary>
        public double MeasureHeight()
        {
            UpdateLayout();
            // WPF skips a measure equal to the previous one: a different width comes first.
            Root.Measure(new Size(WantedWidth + 1, double.PositiveInfinity));
            Root.Measure(new Size(WantedWidth, double.PositiveInfinity));
            return Math.Ceiling(Root.DesiredSize.Height * Scale);
        }

        public void MoveTo(Rect bounds)
        {
            Bounds = bounds;
            User32.SetWindowPos(this.Handle(), IntPtr.Zero,
                (int)bounds.Left, (int)bounds.Top, (int)bounds.Width, (int)bounds.Height,
                User32.PlacementFlags.KeepOrder | User32.PlacementFlags.DontActivate);
        }

        public void PlaceBehind(IntPtr window) => User32.SetWindowPos(this.Handle(), window, 0, 0, 0, 0,
            User32.PlacementFlags.KeepSize | User32.PlacementFlags.KeepPosition | User32.PlacementFlags.DontActivate);

        public void SetOpacity(double opacity)
        {
            Root.BeginAnimation(OpacityProperty, null);
            Root.Opacity = opacity;
        }

        /// <summary>Stops a fade where it is.</summary>
        public void FreezeOpacity() => SetOpacity(Root.Opacity);

        public void FadeTo(double opacity, TimeSpan duration, KeySpline curve) =>
            Root.BeginAnimation(OpacityProperty, Motion.To(opacity, duration, curve));

        public void ScrollToTop() => Scroller.ScrollToTop();

        public void FocusFirstCard()
        {
            if (Devices.Count > 0 && Cards.ItemContainerGenerator.ContainerFromIndex(0) is DependencyObject container &&
                VisualTreeHelper.GetChildrenCount(container) > 0)
            {
                (VisualTreeHelper.GetChild(container, 0) as DeviceCard)?.FocusQuietly();
            }
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            this.SetCloaked(true);
            this.RoundCorners();
            this.HideFromAltTab();
            if (WindowEffects.HasSystemBackdrop)
            {
                this.PrepareBackdrop();
            }
        }

        // The first time a WPF window appears takes the longest: it happens at startup, instead of at the first click.
        private void CreateHidden()
        {
            ShowActivated = false;
            Show();
            Hide();
        }

        private void UpdateNoDevicesCard()
        {
            bool isEmpty = Devices.Count == 0;
            Cards.Visibility = isEmpty ? Visibility.Collapsed : Visibility.Visible;
            NoDevicesCard.Visibility = isEmpty && _saysWhenEmpty ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
