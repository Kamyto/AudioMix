using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AudioMix.Shell;

namespace AudioMix.UI
{
    internal enum TrayShape
    {
        Muted,
        NoWaves,
        OneWave,
        TwoWaves
    }

    /// <summary>Draws the speaker of the tray icon.</summary>
    internal static class TrayPicture
    {
        private const double GridSize = 48;
        private const double LineThickness = 4.6;
        private const int SmallIconWidth = 49;

        private static readonly Geometry s_speaker = Parse(
            "M4 18.5A2.5 2.5 0 0 1 6.5 16h6.8l10-9.3a2.3 2.3 0 0 1 3.9 1.7v31.2a2.3 2.3 0 0 1-3.9 1.7l-10-9.3H6.5A2.5 2.5 0 0 1 4 29.5z");
        private static readonly Geometry s_innerWave = Parse("M33 16a11.5 11.5 0 0 1 0 16");
        private static readonly Geometry s_outerWave = Parse("M39.5 9.5a20.5 20.5 0 0 1 0 29");
        private static readonly Geometry s_cross = Parse("M32 18L44 30M44 18L32 30");

        /// <summary>Returns the handle of an icon as large as the taskbar wants it.</summary>
        /// <param name="contrastColor">The only color to use, when a contrast theme is on.</param>
        public static IntPtr Create(TrayShape shape, bool isLightTaskbar, Color? contrastColor, uint dpi)
        {
            Brush speaker = contrastColor != null ? new SolidColorBrush(contrastColor.Value) : CreateSpeakerBrush(isLightTaskbar);
            Color line = contrastColor ?? (isLightTaskbar ? Color.FromRgb(10, 120, 220) : Color.FromRgb(96, 205, 255));
            var pen = new Pen(new SolidColorBrush(line), LineThickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };

            int pixels = GetSystemMetricsForDpi(SmallIconWidth, dpi);
            var visual = new DrawingVisual();
            using (DrawingContext drawing = visual.RenderOpen())
            {
                drawing.PushTransform(new ScaleTransform(pixels / GridSize, pixels / GridSize));
                drawing.DrawGeometry(speaker, null, s_speaker);
                if (shape == TrayShape.Muted)
                {
                    drawing.DrawGeometry(null, pen, s_cross);
                }
                if (shape >= TrayShape.OneWave)
                {
                    drawing.DrawGeometry(null, pen, s_innerWave);
                }
                if (shape == TrayShape.TwoWaves)
                {
                    drawing.DrawGeometry(null, pen, s_outerWave);
                }
            }
            var bitmap = new RenderTargetBitmap(pixels, pixels, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            return ToIcon(bitmap);
        }

        private static Brush CreateSpeakerBrush(bool isLightTaskbar)
        {
            Color top = isLightTaskbar ? Color.FromRgb(62, 73, 87) : Color.FromRgb(213, 217, 222);
            Color bottom = isLightTaskbar ? Color.FromRgb(26, 32, 41) : Color.FromRgb(169, 174, 181);
            return new LinearGradientBrush(top, bottom, new Point(0.2, 0), new Point(0.8, 1));
        }

        private static IntPtr ToIcon(BitmapSource bitmap)
        {
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = new MemoryStream())
            {
                encoder.Save(stream);
                return User32.CreateIcon(stream.ToArray());
            }
        }

        private static Geometry Parse(string path)
        {
            Geometry geometry = Geometry.Parse(path);
            geometry.Freeze();
            return geometry;
        }

        [DllImport("user32.dll")]
        private static extern int GetSystemMetricsForDpi(int metric, uint dpi);
    }
}
