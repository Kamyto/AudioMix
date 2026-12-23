using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using AudioMix.Audio;
using AudioMix.Shell;

namespace AudioMix.UI
{
    /// <summary>The icon of the app in its data context.</summary>
    internal sealed class AppIcon : Image
    {
        private static readonly DependencyPropertyKey s_isMissingKey = DependencyProperty.RegisterReadOnly(
            nameof(IsMissing), typeof(bool), typeof(AppIcon), new PropertyMetadata(false));

        public static readonly DependencyProperty IsMissingProperty = s_isMissingKey.DependencyProperty;

        public AppIcon()
        {
            Loaded += (_, __) => Load();
            DataContextChanged += (_, __) => Load();
        }

        /// <summary>The app has no icon: a letter takes its place.</summary>
        public bool IsMissing => (bool)GetValue(IsMissingProperty);

        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            Load();
        }

        private void Load()
        {
            if (IsLoaded && DataContext is AudioApp app)
            {
                // Twice the pixels needed: scaled down, the edges come out cleaner.
                int pixels = (int)(Width * 2 * VisualTreeHelper.GetDpi(this).DpiScaleX);
                Source = AppIcons.Load(app, pixels);
                SetValue(s_isMissingKey, Source == null);
            }
        }
    }
}
