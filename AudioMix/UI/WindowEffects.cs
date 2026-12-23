using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace AudioMix.UI
{
    /// <summary>What Windows does for the look of a window: rounded corners, blur, and hiding it without closing it.</summary>
    internal static class WindowEffects
    {
        private const int Cloak = 13;
        private const int DarkMode = 20;
        private const int CornerPreference = 33;
        private const int BackdropType = 38;

        private const int NcActivate = 0x86;

        /// <summary>From version 22H2 Windows itself paints the blur behind the flyouts.</summary>
        public static readonly bool HasSystemBackdrop = Environment.OSVersion.Version.Build >= 22621;

        public static IntPtr Handle(this Window window) => new WindowInteropHelper(window).Handle;

        /// <summary>A cloaked window is there, and is drawn, but cannot be seen.</summary>
        public static void SetCloaked(this Window window, bool isCloaked) => SetAttribute(window.Handle(), Cloak, isCloaked ? 1 : 0);

        public static void RoundCorners(this Window window)
        {
            const int round = 2;
            SetAttribute(window.Handle(), CornerPreference, round);
        }

        public static void HideFromAltTab(this Window window)
        {
            const int extendedStyle = -20;
            const int toolWindow = 0x80;
            SetWindowLong(window.Handle(), extendedStyle, GetWindowLong(window.Handle(), extendedStyle) | toolWindow);
        }

        /// <summary>Lets the backdrop of Windows show through a window. To be called once, before showing it.</summary>
        public static void PrepareBackdrop(this Window window)
        {
            HwndSource source = HwndSource.FromHwnd(window.Handle());
            source.CompositionTarget.BackgroundColor = Colors.Transparent;
            var everywhere = new Margins { Left = -1, Right = -1, Top = -1, Bottom = -1 };
            DwmExtendFrameIntoClientArea(source.Handle, ref everywhere);
            // Windows takes the blur away from inactive windows: this one always claims to be active.
            source.AddHook((IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled) =>
            {
                if (message != NcActivate)
                {
                    return IntPtr.Zero;
                }
                handled = true;
                return DefWindowProc(handle, message, new IntPtr(1), lParam);
            });
        }

        /// <summary>Paints the blur, with the colors of the current theme.</summary>
        public static void ShowBackdrop(this Window window)
        {
            const int transientWindow = 3;
            SetAttribute(window.Handle(), DarkMode, Theme.IsLight ? 0 : 1);
            SetAttribute(window.Handle(), BackdropType, transientWindow);
            SendMessage(window.Handle(), NcActivate, new IntPtr(1), IntPtr.Zero);
        }

        /// <summary>The blur of the earlier versions of Windows, with the tint of the theme and a thin border.</summary>
        public static void ShowTintedBlur(this Window window)
        {
            const int acrylic = 4;
            const int allBorders = 0x1E0;
            Color tint = Theme.BlurTint;
            SetAccent(window.Handle(), new AccentPolicy
            {
                State = acrylic,
                Flags = allBorders,
                Color = (uint)(tint.A << 24 | tint.B << 16 | tint.G << 8 | tint.R)
            });
        }

        public static void RemoveTintedBlur(this Window window) => SetAccent(window.Handle(), new AccentPolicy());

        private static void SetAttribute(IntPtr window, int attribute, int value) =>
            DwmSetWindowAttribute(window, attribute, ref value, sizeof(int));

        private static void SetAccent(IntPtr window, AccentPolicy policy)
        {
            const int accentPolicy = 19;
            int size = Marshal.SizeOf(typeof(AccentPolicy));
            IntPtr memory = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.StructureToPtr(policy, memory, false);
                var data = new CompositionAttribute { Attribute = accentPolicy, Data = memory, Size = size };
                SetWindowCompositionAttribute(window, ref data);
            }
            finally
            {
                Marshal.FreeHGlobal(memory);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Margins
        {
            public int Left;
            public int Right;
            public int Top;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AccentPolicy
        {
            public int State;
            public int Flags;
            public uint Color;
            public uint AnimationId;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct CompositionAttribute
        {
            public int Attribute;
            public IntPtr Data;
            public int Size;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("dwmapi.dll")]
        private static extern int DwmExtendFrameIntoClientArea(IntPtr window, ref Margins margins);

        [DllImport("user32.dll")]
        private static extern int SetWindowCompositionAttribute(IntPtr window, ref CompositionAttribute data);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
        private static extern int GetWindowLong(IntPtr window, int index);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
        private static extern int SetWindowLong(IntPtr window, int index, int value);

        [DllImport("user32.dll", EntryPoint = "DefWindowProcW")]
        private static extern IntPtr DefWindowProc(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "SendMessageW")]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
    }
}
