using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace AudioMix.Shell
{
    /// <summary>The icon near the clock: it shows a picture and a tooltip, and tells how it is used.</summary>
    internal sealed class TrayIcon : IDisposable
    {
        private const int CallbackMessage = 0x0800;
        private const int EscapeKey = 0x1B;

        private const int MouseMove = 0x0200;
        private const int LeftButtonUp = 0x0202;
        private const int RightButtonUp = 0x0205;
        private const int MiddleButtonUp = 0x0208;
        private const int ContextMenu = 0x007B;
        private const int SelectedWithMouse = 0x0400;
        private const int SelectedWithKeyboard = 0x0401;

        private readonly int _taskbarCreated = RegisterWindowMessage("TaskbarCreated");
        private readonly MessageWindow _window;
        private readonly MouseWheel _wheel;
        private IntPtr _picture;
        private string _tooltip = "";
        private bool _isVisible;
        private bool _isMenuOpen;
        private int _expectedTwin;

        public TrayIcon(MessageWindow window)
        {
            _window = window;
            _window.MessageReceived += OnMessage;
            _wheel = new MouseWheel(window, delta => Scrolled?.Invoke(delta));
            _wheel.IsPointerInsideChanged += () => PointerMoved?.Invoke();
        }

        /// <summary>A left click. The parameter is true when the icon was chosen with the keyboard.</summary>
        public event Action<bool> Selected;

        public event Action MiddleClicked;

        /// <summary>Positive when the wheel turns away from the user.</summary>
        public event Action<int> Scrolled;

        public event Action<NativePoint> MenuRequested;

        /// <summary>The pointer is over the icon, or has just left it.</summary>
        public event Action PointerMoved;

        /// <summary>The taskbar has restarted.</summary>
        public event Action TaskbarRestarted;

        public bool IsPointerOver => _wheel.IsPointerInside;

        /// <summary>Takes ownership of the picture.</summary>
        public void SetPicture(IntPtr picture)
        {
            IntPtr previous = _picture;
            _picture = picture;
            Update();
            if (previous != IntPtr.Zero)
            {
                User32.DestroyIcon(previous);
            }
        }

        public void SetTooltip(string text)
        {
            _tooltip = text;
            Update();
        }

        public void Show()
        {
            _isVisible = true;
            Update();
        }

        public void Dispose()
        {
            _isVisible = false;
            Send(Request.Delete);
            SetPicture(IntPtr.Zero);
        }

        /// <summary>Gives the keyboard focus back to the taskbar.</summary>
        public void Focus() => Send(Request.SetFocus);

        /// <summary>Changes the icon, or adds it again if the taskbar has lost it.</summary>
        public void Update()
        {
            if (_isVisible && !Send(Request.Modify) && Send(Request.Add))
            {
                Send(Request.SetVersion);
            }
        }

        public void ShowMenu(Func<IReadOnlyList<TrayMenuItem>> createItems, NativePoint position, bool isLight)
        {
            // A right click arrives as two messages.
            if (_isMenuOpen)
            {
                return;
            }
            _isMenuOpen = true;
            Dispatcher.CurrentDispatcher.BeginInvoke((Action)(() =>
            {
                TrayMenuItem chosen;
                User32.WasPressed(EscapeKey);
                try
                {
                    chosen = TrayMenu.Show(_window.Handle, createItems(), position, isLight);
                }
                finally
                {
                    _isMenuOpen = false;
                }
                if (chosen != null)
                {
                    chosen.Action();
                }
                else if (User32.WasPressed(EscapeKey))
                {
                    Focus();
                }
            }));
        }

        private void OnMessage(int message, IntPtr wParam, IntPtr lParam)
        {
            if (message == CallbackMessage)
            {
                OnUsed((short)(int)lParam, wParam);
            }
            else if (message == _taskbarCreated)
            {
                TaskbarRestarted?.Invoke();
            }
        }

        private void OnUsed(int notification, IntPtr wParam)
        {
            switch (notification)
            {
                case LeftButtonUp:
                case SelectedWithMouse:
                    // One click arrives as both messages, in either order: the second one is skipped.
                    if (_expectedTwin == notification)
                    {
                        _expectedTwin = 0;
                    }
                    else
                    {
                        _expectedTwin = notification == LeftButtonUp ? SelectedWithMouse : LeftButtonUp;
                        Selected?.Invoke(false);
                    }
                    break;
                case SelectedWithKeyboard:
                    Selected?.Invoke(true);
                    break;
                case MiddleButtonUp:
                    MiddleClicked?.Invoke();
                    break;
                case RightButtonUp:
                case ContextMenu:
                    int packed = (int)wParam;
                    MenuRequested?.Invoke(packed == 0
                        ? User32.CursorPosition
                        : new NativePoint { X = (short)packed, Y = packed >> 16 });
                    break;
                case MouseMove:
                    _wheel.Watch(FindBounds());
                    PointerMoved?.Invoke();
                    break;
            }
        }

        private NativeRect FindBounds()
        {
            var id = new IconId { Size = Marshal.SizeOf(typeof(IconId)), Window = _window.Handle };
            return Shell_NotifyIconGetRect(ref id, out NativeRect bounds) == 0 ? bounds : default;
        }

        private bool Send(Request request)
        {
            const uint version4 = 4;
            const uint hasMessage = 0x1, hasIcon = 0x2, hasTooltip = 0x4, showTooltip = 0x80;
            var data = new IconData
            {
                Size = Marshal.SizeOf(typeof(IconData)),
                Window = _window.Handle,
                Flags = hasMessage | hasIcon | hasTooltip | showTooltip,
                CallbackMessage = CallbackMessage,
                Icon = _picture,
                Tooltip = _tooltip,
                Version = version4
            };
            return Shell_NotifyIcon(request, ref data);
        }

        private enum Request : uint
        {
            Add = 0,
            Modify = 1,
            Delete = 2,
            SetFocus = 3,
            SetVersion = 4
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct IconData
        {
            public int Size;
            public IntPtr Window;
            public uint Id;
            public uint Flags;
            public uint CallbackMessage;
            public IntPtr Icon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string Tooltip;
            public uint State;
            public uint StateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)]
            public string Info;
            public uint Version;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string InfoTitle;
            public uint InfoFlags;
            public Guid Item;
            public IntPtr BalloonIcon;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct IconId
        {
            public int Size;
            public IntPtr Window;
            public uint Id;
            public Guid Item;
        }

        [DllImport("shell32.dll", EntryPoint = "Shell_NotifyIconW", CharSet = CharSet.Unicode)]
        private static extern bool Shell_NotifyIcon(Request request, ref IconData data);

        [DllImport("shell32.dll")]
        private static extern int Shell_NotifyIconGetRect(ref IconId id, out NativeRect bounds);

        [DllImport("user32.dll", EntryPoint = "RegisterWindowMessageW", CharSet = CharSet.Unicode)]
        private static extern int RegisterWindowMessage(string name);
    }
}
