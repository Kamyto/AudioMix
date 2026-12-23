using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AudioMix.UI
{
    /// <summary>An app that is using a device.</summary>
    internal partial class AppRow : UserControl
    {
        private bool _hasKeys;

        public AppRow()
        {
            InitializeComponent();
            Loaded += (_, __) => EnableKeys();
        }

        // The keyboard focus is on the list item that contains the row.
        private void EnableKeys()
        {
            DependencyObject parent = this;
            while (parent != null && !(parent is ListViewItem))
            {
                parent = VisualTreeHelper.GetParent(parent);
            }
            if (!_hasKeys && parent is ListViewItem item)
            {
                _hasKeys = true;
                VolumeKeys.Enable(item);
            }
        }
    }
}
