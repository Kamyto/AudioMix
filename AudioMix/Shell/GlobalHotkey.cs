using System;
using System.Runtime.InteropServices;

namespace AudioMix.Shell
{
    /// <summary>The keyboard shortcut that opens the flyout from any app.</summary>
    internal sealed class GlobalHotkey
    {
        private const int HotkeyId = 1;
        private const uint NoRepeat = 0x4000;

        private readonly Settings _settings;
        private readonly MessageWindow _window;

        public GlobalHotkey(Settings settings, MessageWindow window)
        {
            _settings = settings;
            _window = window;
            _window.MessageReceived += (message, _, __) =>
            {
                if (message == User32.WmHotkey)
                {
                    Pressed?.Invoke();
                }
            };
            Current = settings.OpenHotkey;
            IsActive = Register(Current);
        }

        public event Action Pressed;

        public Hotkey Current { get; private set; }

        /// <summary>False when no combination is set, or when another app has taken it.</summary>
        public bool IsActive { get; private set; }

        /// <summary>Returns false, and keeps the previous combination, if another app already uses the new one.</summary>
        public bool TrySet(Hotkey hotkey)
        {
            UnregisterHotKey(_window.Handle, HotkeyId);
            if (!hotkey.IsEmpty && !Register(hotkey))
            {
                IsActive = Register(Current);
                return false;
            }
            Current = hotkey;
            IsActive = !hotkey.IsEmpty;
            _settings.OpenHotkey = hotkey;
            return true;
        }

        private bool Register(Hotkey hotkey) =>
            !hotkey.IsEmpty && RegisterHotKey(_window.Handle, HotkeyId, (uint)hotkey.Modifiers | NoRepeat, hotkey.Key);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr window, int id);
    }
}
