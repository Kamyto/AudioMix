using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;

namespace AudioMix.UI
{
    /// <summary>
    /// The colors of the app. They follow the taskbar's light or dark mode, the accent color and the contrast themes.
    /// Each one is a brush in the resources of the app; XAML refers to it with DynamicResource, so when
    /// Windows changes theme it is enough to create them again.
    /// </summary>
    internal static class Theme
    {
        private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        public static bool IsLight => ReadSwitch(PersonalizeKey, "SystemUsesLightTheme", false);

        /// <summary>The "Always show scrollbars" option of Windows.</summary>
        public static bool AlwaysShowsScrollBars => !ReadSwitch(@"Control Panel\Accessibility", "DynamicScrollbars", true);

        /// <summary>The color that tints the blur behind a window.</summary>
        public static Color BlurTint { get; private set; }

        public static void Apply(ResourceDictionary resources)
        {
            Color light = Colors.White, dark = Colors.Black;
            bool isLight = IsLight;
            bool isContrast = SystemParameters.HighContrast;
            bool isTransparent = ReadSwitch(PersonalizeKey, "EnableTransparency", false) && !isContrast;
            // "Show accent color on Start and taskbar", which Windows only allows in dark mode.
            bool isAccented = ReadSwitch(PersonalizeKey, "ColorPrevalence", false) && !isLight && !isContrast;

            Color accent = SystemColor("SystemAccent", Color.FromRgb(0, 120, 212));
            Color accentBackground = SystemColor("SystemAccentDark1", Color.FromRgb(0, 95, 184));
            Color accentFill = isLight ? accentBackground : SystemColor("SystemAccentLight2", Color.FromRgb(96, 205, 255));
            Color glyph = isLight ? dark : light;
            Color gap = isLight ? light : dark;

            // Adds a brush: the first two colors are for the light and the dark mode, the last for the contrast themes.
            void Add(string name, Color lightColor, Color darkColor, Color contrastColor)
            {
                var brush = new SolidColorBrush(isContrast ? contrastColor : isLight ? lightColor : darkColor);
                brush.Freeze();
                resources[name] = brush;
            }

            Color window = SystemColors.WindowColor, windowText = SystemColors.WindowTextColor;
            Color control = SystemColors.ControlTextColor;
            Color highlight = SystemColors.HighlightColor, highlightText = SystemColors.HighlightTextColor;

            Color panel =
                isAccented ? (isTransparent ? Hex(0x01000000) : accentBackground)
                : !isTransparent ? (isLight ? Hex(0xFFF3F3F3) : Hex(0xFF2C2C2C))
                : !WindowEffects.HasSystemBackdrop ? Hex(0x01000000)
                : isLight ? Hex(0xA6F3F3F3) : Hex(0xA6202020);
            Add("PanelBrush", panel, panel, window);
            BlurTint = isAccented ? WithOpacity(accentBackground, 0.8)
                : isLight ? WithOpacity(Hex(0xFFF3F3F3), 0.82) : WithOpacity(Hex(0xFF343434), 0.55);

            Add("TextBrush", Hex(0xE4000000), Hex(0xFFFFFFFF), windowText);
            Add("TitleBrush", Hex(0xE4000000), Hex(0xFFFFFFFF), control);
            Add("HintBrush", Hex(0x9E000000), Hex(0xC5FFFFFF), windowText);
            Add("ErrorBrush", Hex(0xFFC42B1C), Hex(0xFFFF99A4), windowText);
            Add("GlyphBrush", glyph, glyph, windowText);
            Add("FocusGapBrush", gap, gap, window);
            Add("HoverBrush", Hex(0x09000000), Hex(0x0FFFFFFF), highlight);

            Add("IconBrush", WithOpacity(glyph, 0.9), WithOpacity(glyph, 0.9), windowText);
            Add("IconHoverBrush", WithOpacity(glyph, 0.95), WithOpacity(glyph, 0.95), highlightText);
            Add("IconPressedBrush", glyph, glyph, highlightText);
            Add("LetterTileBrush", accent, accent, accent);

            Add("AccentBrush", accentFill, accentFill, highlight);
            Add("OnAccentBrush", light, dark, highlightText);

            Add("CardBrush", Hex(0xB3FFFFFF), Hex(0x0DFFFFFF), window);
            Add("CardBorderBrush", Hex(0x0F000000), Hex(0x19000000), windowText);
            Add("PopupBrush", Hex(0xFFF9F9F9), Hex(0xFF2C2C2C), window);
            Add("PopupBorderBrush", Hex(0x0F000000), Hex(0x33000000), windowText);

            Add("ButtonBrush", Hex(0xB3FFFFFF), Hex(0x0FFFFFFF), window);
            Add("ButtonHoverBrush", Hex(0x80F9F9F9), Hex(0x15FFFFFF), window);
            Add("ButtonPressedBrush", Hex(0x4DF9F9F9), Hex(0x08FFFFFF), window);
            Add("ButtonBorderBrush", Hex(0x0F000000), Hex(0x12FFFFFF), control);

            Color emptyTrack = isAccented
                ? WithOpacity(SystemColor("ControlLightBackgroundRest", Hex(0xFF9E9E9E)), 0.5)
                : Hex(0x4DFFFFFF);
            Add("ThumbBrush", Hex(0xFFFFFFFF), Hex(0xFF454545), window);
            Add("ThumbBorderBrush", Hex(0x0F000000), Hex(0x19000000), control);
            Add("ThumbDotBrush", accentFill, accentFill, control);
            Add("ThumbDotActiveBrush", accentFill, accentFill, highlight);
            Add("FilledTrackBrush", WithOpacity(accentFill, 0.35), WithOpacity(accentFill, 0.35), highlight);
            Add("EmptyTrackBrush", Hex(0x42000000), emptyTrack, control);
            Add("PeakBrush", accentFill, accentFill, SystemColors.HotTrackColor);

            Add("ScrollTrackBrush", Hex(0xE6F9F9F9), Hex(0xB32C2C2C), window);
            Add("ScrollThumbBrush", Hex(0x66000000), Hex(0x66FFFFFF), windowText);
            Add("ScrollHoverBrush", Hex(0xFFCCCCCC), Hex(0xFF767676), highlight);
            Add("ScrollPressedBrush", Hex(0xFF7A7A7A), Hex(0xFF858585), highlight);
            Add("ScrollArrowBrush", glyph, glyph, control);
            Add("ScrollArrowPressedBrush", gap, gap, control);
        }

        private static Color Hex(uint argb) =>
            Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

        private static Color WithOpacity(Color color, double opacity) =>
            Color.FromArgb((byte)(opacity * 255), color.R, color.G, color.B);

        private static bool ReadSwitch(string path, string name, bool fallback)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(path))
            {
                return key?.GetValue(name) is int value ? value > 0 : fallback;
            }
        }

        /// <summary>A color of the Windows interface. These functions have no name, only a number.</summary>
        private static Color SystemColor(string name, Color fallback)
        {
            const uint unknown = 0xFFFF00FF;
            uint type = GetImmersiveColorTypeFromName("Immersive" + name);
            uint abgr = GetImmersiveColorFromColorSetEx(GetImmersiveUserColorSetPreference(false, false), type, false, 0);
            return abgr == unknown
                ? fallback
                : Color.FromArgb((byte)(abgr >> 24), (byte)abgr, (byte)(abgr >> 8), (byte)(abgr >> 16));
        }

        [DllImport("uxtheme.dll", EntryPoint = "#95")]
        private static extern uint GetImmersiveColorFromColorSetEx(uint colorSet, uint type, bool ignoreContrast, uint cacheMode);

        [DllImport("uxtheme.dll", EntryPoint = "#96", CharSet = CharSet.Unicode)]
        private static extern uint GetImmersiveColorTypeFromName(string name);

        [DllImport("uxtheme.dll", EntryPoint = "#98")]
        private static extern uint GetImmersiveUserColorSetPreference(bool forceCheck, bool skipCheckOnFail);
    }
}
