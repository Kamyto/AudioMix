using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace AudioMix.UI
{
    /// <summary>
    /// The sizes that grow with Settings > Accessibility > Text size. As for the colors, each one is a resource.
    /// </summary>
    internal static class TextScale
    {
        private static double s_applied;

        public static void Apply(ResourceDictionary resources)
        {
            double scale = Read();
            if (scale == s_applied)
            {
                return;
            }
            s_applied = scale;
            // The first and the last column of a row grow; the sliders between them keep their length.
            double growth = 40 * scale - 40;

            resources["CaptionSize"] = 12 * scale;
            resources["BodySize"] = 14 * scale;
            resources["NumberSize"] = 16 * scale;
            resources["GlyphSize"] = 16 * scale;
            resources["BubbleHeight"] = 30 * scale;
            resources["IconScale"] = Frozen(new ScaleTransform(scale, scale));

            resources["PanelWidth"] = 360 + 2 * growth;
            resources["IconColumn"] = new GridLength(72 + growth);
            resources["NumberColumn"] = new GridLength(40 + growth);
            resources["LineHeight"] = 32 * scale;
            resources["AppRowHeight"] = 52 * scale;
            resources["AppIconSize"] = 32 * scale;
            resources["IconButtonSize"] = 40 * scale;
            resources["StarWidth"] = 26 * scale;
            resources["StarMargin"] = new Thickness(-6 * scale, 0, 0, 0);
            resources["TitleMargin"] = new Thickness(0, 0, 28 * scale, 0);
        }

        private static double Read()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Accessibility"))
            {
                return key?.GetValue("TextScaleFactor") is int percent && percent >= 100 && percent <= 225 ? percent / 100.0 : 1;
            }
        }

        private static Freezable Frozen(Freezable value)
        {
            value.Freeze();
            return value;
        }
    }
}
