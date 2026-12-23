using System.Windows;
using System.Windows.Input;
using AudioMix.Audio;

namespace AudioMix.UI
{
    /// <summary>The keys that work on the focused row: M or . to mute, the side arrows or + and - for the volume.</summary>
    internal static class VolumeKeys
    {
        public static void Enable(FrameworkElement row) => row.PreviewKeyDown += OnKeyDown;

        private static void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (!(((FrameworkElement)sender).DataContext is VolumeStream stream))
            {
                return;
            }
            switch (e.Key)
            {
                case Key.M:
                case Key.OemPeriod:
                    stream.IsMuted = !stream.IsMuted;
                    break;
                case Key.Right:
                case Key.OemPlus:
                    stream.Volume++;
                    break;
                case Key.Left:
                case Key.OemMinus:
                    stream.Volume--;
                    break;
                default:
                    return;
            }
            e.Handled = true;
        }
    }
}
