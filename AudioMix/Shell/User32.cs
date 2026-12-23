using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;

namespace AudioMix.Shell
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativePoint
    {
        public int X;
        public int Y;
    }

    /// <summary>A rectangle of the screen, in physical pixels.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width => Right - Left;

        public int Height => Bottom - Top;

        public bool Contains(NativePoint point) =>
            point.X >= Left && point.X <= Right && point.Y >= Top && point.Y <= Bottom;

        public Rect ToRect() => new Rect(Left, Top, Width, Height);
    }

    /// <summary>The functions of user32.dll that more than one class needs.</summary>
    internal static class User32
    {
        public const int WmSettingChange = 0x001A;
        public const int WmDisplayChange = 0x007E;
        public const int WmInput = 0x00FF;
        public const int WmHotkey = 0x0312;

        public static readonly IntPtr TopMost = new IntPtr(-1);

        [Flags]
        public enum PlacementFlags : uint
        {
            KeepSize = 0x01,
            KeepPosition = 0x02,
            KeepOrder = 0x04,
            DontActivate = 0x10
        }

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr window, IntPtr insertAfter, int x, int y, int width, int height, PlacementFlags flags);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr window, out NativeRect bounds);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr FindWindow(string className, string title);

        [DllImport("user32.dll")]
        public static extern uint GetDpiForWindow(IntPtr window);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);

        [DllImport("user32.dll")]
        public static extern bool GetCursorPos(out NativePoint position);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int key);

        [DllImport("user32.dll")]
        public static extern bool DestroyIcon(IntPtr icon);

        /// <summary>Creates an icon from the bytes of an icon resource, or of a PNG picture.</summary>
        public static IntPtr CreateIcon(byte[] picture)
        {
            const uint version = 0x00030000;
            return CreateIconFromResourceEx(picture, picture.Length, true, version, 0, 0, 0);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr CreateIconFromResourceEx(
            byte[] picture, int size, bool isIcon, uint version, int width, int height, uint flags);

        public static NativePoint CursorPosition => GetCursorPos(out NativePoint position) ? position : default;

        /// <summary>Whether a key is down, or has been pressed since the last time this was asked.</summary>
        public static bool WasPressed(int virtualKey) => GetAsyncKeyState(virtualKey) != 0;
    }
}
