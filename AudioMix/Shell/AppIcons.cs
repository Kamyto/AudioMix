using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AudioMix.Audio;

namespace AudioMix.Shell
{
    /// <summary>Loads the icons of the apps.</summary>
    internal static class AppIcons
    {
        private static readonly Dictionary<string, ImageSource> s_packageLogos = new Dictionary<string, ImageSource>();
        private static ImageSource s_systemSounds;

        /// <summary>Returns null when the app has no icon that can be read.</summary>
        public static ImageSource Load(AudioApp app, int pixels)
        {
            if (app.Identity.IsSystemSounds)
            {
                return s_systemSounds = s_systemSounds ?? LoadPicture(new Uri("pack://application:,,,/Assets/SystemSounds.png"));
            }
            if (string.IsNullOrWhiteSpace(app.IconPath))
            {
                return null;
            }
            try
            {
                return app.Identity.IsPackaged
                    ? LoadPackageLogo(app.Identity.Id, pixels) ?? LoadShellIcon(app.IconPath, pixels)
                    : LoadFromFile(app.IconPath, pixels);
            }
            catch (Exception)
            {
                // Whatever is wrong with the file, the row shows a letter instead.
                return null;
            }
        }

        /// <summary>The path can end with the number of an icon inside the file, as in "app.exe,-101".</summary>
        private static ImageSource LoadFromFile(string location, int pixels)
        {
            var path = new StringBuilder(Environment.ExpandEnvironmentVariables(location.TrimStart('@')), 1024);
            int number = PathParseIconLocation(path);
            return (number == 0 ? null : LoadIconResource(path.ToString(), Math.Abs(number), pixels)) ??
                LoadShellIcon(path.ToString(), pixels);
        }

        /// <summary>The icon that File Explorer shows for a file or for a Start menu app.</summary>
        private static ImageSource LoadShellIcon(string path, int pixels)
        {
            IShellItem2 item = ShellItem.FindApp(path) ?? ShellItem.FindFile(ToRealSystemFolder(path));
            if (item == null)
            {
                return null;
            }
            try
            {
                var size = new NativeSize { Width = pixels, Height = pixels };
                if (((IShellItemImageFactory)item).GetImage(size, 0, out IntPtr bitmap) < 0)
                {
                    return null;
                }
                try
                {
                    return Freeze(Imaging.CreateBitmapSourceFromHBitmap(
                        bitmap, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()));
                }
                finally
                {
                    DeleteObject(bitmap);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(item);
            }
        }

        /// <summary>A 32-bit app sees another System32 folder: the real one is called Sysnative.</summary>
        private static string ToRealSystemFolder(string path)
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string system = Path.Combine(windows, @"System32\");
            return path.StartsWith(system, StringComparison.OrdinalIgnoreCase)
                ? Path.Combine(windows, "Sysnative", path.Substring(system.Length))
                : path;
        }

        /// <summary>
        /// Reads an icon at its own size, the nearest one to the size requested: WPF then scales it better
        /// than Windows would.
        /// </summary>
        private static ImageSource LoadIconResource(string path, int number, int pixels)
        {
            const uint asData = 0x2 | 0x20;
            var iconType = new IntPtr(3);
            var iconGroupType = new IntPtr(14);

            IntPtr library = LoadLibraryEx(path, IntPtr.Zero, asData);
            if (library == IntPtr.Zero)
            {
                return null;
            }
            try
            {
                byte[] group = ReadResource(library, new IntPtr(number), iconGroupType);
                int best = group == null ? 0 : LookupIconIdFromDirectoryEx(group, true, pixels, pixels, 0);
                byte[] picture = best == 0 ? null : ReadResource(library, new IntPtr(best), iconType);
                IntPtr icon = picture == null ? IntPtr.Zero : User32.CreateIcon(picture);
                if (icon == IntPtr.Zero)
                {
                    return null;
                }
                try
                {
                    return Freeze(Imaging.CreateBitmapSourceFromHIcon(icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()));
                }
                finally
                {
                    User32.DestroyIcon(icon);
                }
            }
            finally
            {
                FreeLibrary(library);
            }
        }

        private static byte[] ReadResource(IntPtr library, IntPtr name, IntPtr type)
        {
            IntPtr resource = FindResource(library, name, type);
            IntPtr content = resource == IntPtr.Zero ? IntPtr.Zero : LockResource(LoadResource(library, resource));
            if (content == IntPtr.Zero)
            {
                return null;
            }
            var bytes = new byte[SizeofResource(library, resource)];
            Marshal.Copy(content, bytes, 0, bytes.Length);
            return bytes;
        }

        /// <summary>The logo without background, that Windows also shows on the taskbar.</summary>
        private static ImageSource LoadPackageLogo(string folder, int pixels)
        {
            string manifest = Path.Combine(folder, "AppxManifest.xml");
            if (!File.Exists(manifest))
            {
                return null;
            }
            string key = $"{manifest}|{pixels}|{File.GetLastWriteTimeUtc(manifest).Ticks}";
            if (!s_packageLogos.TryGetValue(key, out ImageSource logo))
            {
                string content = File.ReadAllText(manifest);
                Match name = Regex.Match(content, "Square44x44Logo=\"([^\"]+)\"");
                name = name.Success ? name : Regex.Match(content, "<Logo>([^<]+)</Logo>");
                string file = name.Success ? FindBestLogo(Path.Combine(folder, name.Groups[1].Value), pixels) : null;
                logo = file == null ? null : LoadPicture(new Uri(file));
                s_packageLogos[key] = logo;
            }
            return logo;
        }

        /// <summary>A package has each logo in many files, such as Logo.targetsize-48_altform-unplated.png.</summary>
        private static string FindBestLogo(string path, int pixels) => Directory
            .GetFiles(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "*" + Path.GetExtension(path))
            .Where(file => !Path.GetFileName(file).ToLowerInvariant().Contains("contrast-"))
            .OrderBy(file => ScoreLogo(Path.GetFileName(file).ToLowerInvariant(), pixels))
            .FirstOrDefault();

        /// <summary>The lower, the better: first the ones without background, then the right size or a larger one.</summary>
        private static int ScoreLogo(string fileName, int pixels)
        {
            const int logoSize = 44;
            int size = ReadNumber(fileName, "targetsize-") ?? logoSize * (ReadNumber(fileName, "scale-") ?? 100) / 100;
            int score = size >= pixels ? size - pixels : (pixels - size) * 10;
            bool hasNoBackground = fileName.Contains("unplated");
            bool isForLightTheme = fileName.Contains("lightunplated");
            return score + (!hasNoBackground ? 2000 : isForLightTheme ? 1000 : 0);
        }

        private static int? ReadNumber(string text, string prefix)
        {
            Match match = Regex.Match(text, Regex.Escape(prefix) + "([0-9]{1,5})");
            return match.Success ? int.Parse(match.Groups[1].Value) : (int?)null;
        }

        private static ImageSource LoadPicture(Uri address)
        {
            var picture = new BitmapImage();
            picture.BeginInit();
            picture.CacheOption = BitmapCacheOption.OnLoad;
            picture.UriSource = address;
            picture.EndInit();
            return Freeze(picture);
        }

        private static ImageSource Freeze(BitmapSource picture)
        {
            picture.Freeze();
            return picture;
        }

        [DllImport("shlwapi.dll", EntryPoint = "PathParseIconLocationW", CharSet = CharSet.Unicode)]
        private static extern int PathParseIconLocation(StringBuilder path);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr item);

        [DllImport("user32.dll")]
        private static extern int LookupIconIdFromDirectoryEx(byte[] group, bool isIcon, int width, int height, uint flags);

        [DllImport("kernel32.dll", EntryPoint = "LoadLibraryExW", CharSet = CharSet.Unicode)]
        private static extern IntPtr LoadLibraryEx(string path, IntPtr reserved, uint flags);

        [DllImport("kernel32.dll")]
        private static extern bool FreeLibrary(IntPtr library);

        [DllImport("kernel32.dll", EntryPoint = "FindResourceW")]
        private static extern IntPtr FindResource(IntPtr library, IntPtr name, IntPtr type);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LoadResource(IntPtr library, IntPtr resource);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LockResource(IntPtr data);

        [DllImport("kernel32.dll")]
        private static extern int SizeofResource(IntPtr library, IntPtr resource);
    }
}
