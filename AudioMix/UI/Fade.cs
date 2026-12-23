using System;
using System.Windows;
using System.Windows.Media.Animation;

namespace AudioMix.UI
{
    /// <summary>
    /// Changes the opacity of an element gradually when a condition becomes true or false:
    /// ui:Fade.When="{Binding IsMuted}" ui:Fade.To="0.4".
    /// </summary>
    internal static class Fade
    {
        /// <summary>The opacity while the condition is true.</summary>
        public static readonly DependencyProperty ToProperty = Register<double>("To", 0);

        /// <summary>The opacity while the condition is false.</summary>
        public static readonly DependencyProperty FromProperty = Register<double>("From", 1);

        public static readonly DependencyProperty IsQuickProperty = Register("IsQuick", false);

        // Without a value at first, so that a condition that is false from the start counts as a change too.
        public static readonly DependencyProperty WhenProperty = DependencyProperty.RegisterAttached(
            "When", typeof(bool?), typeof(Fade), new PropertyMetadata(null, OnConditionChanged));

        public static double GetTo(DependencyObject element) => (double)element.GetValue(ToProperty);

        public static void SetTo(DependencyObject element, double value) => element.SetValue(ToProperty, value);

        public static double GetFrom(DependencyObject element) => (double)element.GetValue(FromProperty);

        public static void SetFrom(DependencyObject element, double value) => element.SetValue(FromProperty, value);

        public static bool GetIsQuick(DependencyObject element) => (bool)element.GetValue(IsQuickProperty);

        public static void SetIsQuick(DependencyObject element, bool value) => element.SetValue(IsQuickProperty, value);

        public static bool? GetWhen(DependencyObject element) => (bool?)element.GetValue(WhenProperty);

        public static void SetWhen(DependencyObject element, bool? value) => element.SetValue(WhenProperty, value);

        private static DependencyProperty Register<T>(string name, T defaultValue) =>
            DependencyProperty.RegisterAttached(name, typeof(T), typeof(Fade), new PropertyMetadata(defaultValue));

        private static void OnConditionChanged(DependencyObject sender, DependencyPropertyChangedEventArgs e)
        {
            var element = (FrameworkElement)sender;
            if (element.IsLoaded)
            {
                Apply(element, isAnimated: true);
            }
            else if (e.OldValue == null)
            {
                // The other properties may still have to be set.
                element.Loaded += (_, __) => Apply(element, isAnimated: false);
            }
        }

        private static void Apply(FrameworkElement element, bool isAnimated)
        {
            double opacity = GetWhen(element) == true ? GetTo(element) : GetFrom(element);
            TimeSpan duration = GetIsQuick(element) ? Motion.Quick : Motion.Exit;
            element.BeginAnimation(UIElement.OpacityProperty, isAnimated ? new DoubleAnimation(opacity, duration) : null);
            if (!isAnimated)
            {
                element.Opacity = opacity;
            }
        }
    }
}
