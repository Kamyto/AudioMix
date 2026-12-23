using System;
using System.Runtime.InteropServices;

namespace AudioMix.Shell
{
    /// <summary>
    /// Tells when the wheel turns over a rectangle of the screen. The taskbar does not pass the wheel on to the tray
    /// icons, so the mouse is read directly, only while the pointer is there.
    /// </summary>
    internal sealed class MouseWheel
    {
        private readonly MessageWindow _window;
        private readonly Action<int> _onTurned;
        private NativeRect _area;

        public MouseWheel(MessageWindow window, Action<int> onTurned)
        {
            _window = window;
            _onTurned = onTurned;
            _window.MessageReceived += (message, _, lParam) =>
            {
                if (message == User32.WmInput)
                {
                    OnMouseInput(lParam);
                }
            };
        }

        public event Action IsPointerInsideChanged;

        public bool IsPointerInside { get; private set; }

        /// <summary>Starts, if the pointer is inside the area. It stops by itself when the pointer leaves.</summary>
        public void Watch(NativeRect area)
        {
            _area = area;
            CheckPointer();
        }

        private void CheckPointer()
        {
            bool isInside = _area.Contains(User32.CursorPosition);
            if (isInside != IsPointerInside)
            {
                IsPointerInside = isInside;
                Listen(isInside);
                IsPointerInsideChanged?.Invoke();
            }
        }

        private void OnMouseInput(IntPtr handle)
        {
            CheckPointer();
            const uint readInput = 0x10000003;
            const uint mouse = 0;
            const ushort wheel = 0x0400;
            int size = Marshal.SizeOf(typeof(MouseInput));
            int headerSize = Marshal.SizeOf(typeof(InputHeader));
            if (IsPointerInside && GetRawInputData(handle, readInput, out MouseInput input, ref size, headerSize) > 0 &&
                input.Header.Type == mouse && (input.ButtonFlags & wheel) != 0 && input.ButtonData != 0)
            {
                _onTurned(input.ButtonData);
            }
        }

        private void Listen(bool isOn)
        {
            const ushort genericDesktop = 1, mouse = 2;
            const uint remove = 0x1, evenInBackground = 0x100;
            var device = new InputDevice
            {
                UsagePage = genericDesktop,
                Usage = mouse,
                Flags = isOn ? evenInBackground : remove,
                Target = isOn ? _window.Handle : IntPtr.Zero
            };
            RegisterRawInputDevices(ref device, 1, Marshal.SizeOf(typeof(InputDevice)));
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct InputDevice
        {
            public ushort UsagePage;
            public ushort Usage;
            public uint Flags;
            public IntPtr Target;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct InputHeader
        {
            public uint Type;
            public uint Size;
            public IntPtr Device;
            public IntPtr Parameter;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MouseInput
        {
            public InputHeader Header;
            public uint MoveFlags;
            public ushort ButtonFlags;
            public short ButtonData;
            public uint RawButtons;
            public int X;
            public int Y;
            public uint ExtraInformation;
        }

        [DllImport("user32.dll")]
        private static extern bool RegisterRawInputDevices(ref InputDevice device, uint count, int size);

        [DllImport("user32.dll")]
        private static extern int GetRawInputData(IntPtr handle, uint command, out MouseInput input, ref int size, int headerSize);
    }
}
