using System.Media;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace AudioMix.UI
{
    /// <summary>A device: the card with its volume, and the rows of the apps that are using it.</summary>
    internal partial class DeviceCard : UserControl
    {
        public DeviceCard()
        {
            InitializeComponent();
            VolumeKeys.Enable(Row);
        }

        /// <summary>Focuses the card without drawing the focus rectangle, which only follows the use of the keyboard.</summary>
        public void FocusQuietly()
        {
            Row.Focus();
            AdornerLayer layer = AdornerLayer.GetAdornerLayer(Row);
            foreach (Adorner rectangle in layer?.GetAdorners(Row) ?? new Adorner[0])
            {
                layer.Remove(rectangle);
            }
        }

        // The sound lets the user hear the new volume.
        private void OnSliderMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                SystemSounds.Beep.Play();
            }
        }

        private void OnSliderTouchUp(object sender, TouchEventArgs e) => SystemSounds.Beep.Play();
    }
}
