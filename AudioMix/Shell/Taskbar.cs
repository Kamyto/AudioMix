using System;
using System.Runtime.InteropServices;
using System.Windows;

namespace AudioMix.Shell
{
    internal enum ScreenEdge
    {
        Left = 0,
        Top = 1,
        Right = 2,
        Bottom = 3
    }

    /// <summary>Where the main taskbar is, and the room that it leaves on its screen.</summary>
    internal sealed class Taskbar
    {
        private const uint GetState = 4;
        private const uint GetPosition = 5;
        private const int AutoHide = 1;
        private const uint NearestMonitor = 2;

        private Taskbar(IntPtr handle, ScreenEdge edge, Rect screen, Rect freeArea)
        {
            Handle = handle;
            Edge = edge;
            Screen = screen;
            FreeArea = freeArea;
        }

        public IntPtr Handle { get; }

        public ScreenEdge Edge { get; }

        public Rect Screen { get; }

        /// <summary>The screen without the taskbar, even when the taskbar hides by itself.</summary>
        public Rect FreeArea { get; }

        private static IntPtr FindHandle() => User32.FindWindow("Shell_TrayWnd", null);

        public static uint Dpi => User32.GetDpiForWindow(FindHandle()) is uint dpi && dpi != 0 ? dpi : 96;

        public static Taskbar Find()
        {
            IntPtr handle = FindHandle();
            var data = new AppBarData { Size = Marshal.SizeOf(typeof(AppBarData)), Window = handle };
            bool isFound = SHAppBarMessage(GetPosition, ref data) != IntPtr.Zero;
            bool hidesItself = ((int)SHAppBarMessage(GetState, ref data) & AutoHide) != 0;

            var monitor = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
            GetMonitorInfo(MonitorFromWindow(handle, NearestMonitor), ref monitor);

            ScreenEdge edge = isFound ? (ScreenEdge)data.Edge : ScreenEdge.Bottom;
            NativeRect free = monitor.WorkArea;
            if (hidesItself && isFound)
            {
                switch (edge)
                {
                    case ScreenEdge.Left:
                        free.Left = Math.Max(free.Left, data.Bounds.Right);
                        break;
                    case ScreenEdge.Top:
                        free.Top = Math.Max(free.Top, data.Bounds.Bottom);
                        break;
                    case ScreenEdge.Right:
                        free.Right = Math.Min(free.Right, data.Bounds.Left);
                        break;
                    case ScreenEdge.Bottom:
                        free.Bottom = Math.Min(free.Bottom, data.Bounds.Top);
                        break;
                }
            }
            return new Taskbar(handle, edge, monitor.Bounds.ToRect(), free.ToRect());
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AppBarData
        {
            public int Size;
            public IntPtr Window;
            public uint CallbackMessage;
            public uint Edge;
            public NativeRect Bounds;
            public IntPtr Parameter;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public int Size;
            public NativeRect Bounds;
            public NativeRect WorkArea;
            public uint Flags;
        }

        [DllImport("shell32.dll")]
        private static extern IntPtr SHAppBarMessage(uint message, ref AppBarData data);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);

        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
        private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    }
}
