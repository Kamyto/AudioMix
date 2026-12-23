using System;
using System.Windows.Interop;

namespace AudioMix.Shell
{
    /// <summary>
    /// An invisible window that receives the messages of Windows: clicks on the tray icon, the keyboard shortcut,
    /// and changes of theme, display or settings.
    /// </summary>
    internal sealed class MessageWindow
    {
        public delegate void MessageHandler(int message, IntPtr wParam, IntPtr lParam);

        private readonly HwndSource _source;

        public MessageWindow()
        {
            // Not a "message-only" window: those do not receive what Windows sends to everyone.
            _source = new HwndSource(new HwndSourceParameters(Strings.AppName) { WindowStyle = 0, Width = 0, Height = 0 });
            _source.AddHook(OnMessage);
        }

        public event MessageHandler MessageReceived;

        public IntPtr Handle => _source.Handle;

        private IntPtr OnMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            MessageReceived?.Invoke(message, wParam, lParam);
            return IntPtr.Zero;
        }
    }
}
