using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace AudioMix.Shell
{
    /// <summary>
    /// Reads the keys pressed while a window is in front, before Windows can use them: otherwise a combination
    /// such as Win + E would open File Explorer.
    /// </summary>
    internal sealed class KeyboardHook : IDisposable
    {
        private const int LowLevelKeyboard = 13;
        private const int KeyDown = 0x100;
        private const int SystemKeyDown = 0x104;

        private static readonly Dictionary<uint, HotkeyModifiers> s_modifierKeys = new Dictionary<uint, HotkeyModifiers>
        {
            { 0x5B, HotkeyModifiers.Win }, { 0x5C, HotkeyModifiers.Win },
            { 0xA0, HotkeyModifiers.Shift }, { 0xA1, HotkeyModifiers.Shift },
            { 0xA2, HotkeyModifiers.Control }, { 0xA3, HotkeyModifiers.Control },
            { 0xA4, HotkeyModifiers.Alt }, { 0xA5, HotkeyModifiers.Alt }
        };

        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
        private readonly HashSet<uint> _heldKeys = new HashSet<uint>();
        private readonly IntPtr _window;
        private readonly HookProcedure _procedure;
        private readonly IntPtr _hook;

        public KeyboardHook(IntPtr window)
        {
            _window = window;
            // Kept in a field: Windows calls it for as long as the hook is there.
            _procedure = OnKeyboardEvent;
            _hook = SetWindowsHookEx(LowLevelKeyboard, _procedure, GetModuleHandle(null), 0);
        }

        /// <summary>The keys held now. The key is 0 when only modifiers are held.</summary>
        public event Action<Hotkey> Pressed;

        public event Action AllReleased;

        public void Dispose() => UnhookWindowsHookEx(_hook);

        private IntPtr OnKeyboardEvent(int code, IntPtr message, IntPtr data)
        {
            if (code >= 0)
            {
                uint key = (uint)Marshal.ReadInt32(data);
                bool isDown = (int)message == KeyDown || (int)message == SystemKeyDown;
                if (isDown && User32.GetForegroundWindow() == _window)
                {
                    if (_heldKeys.Add(key))
                    {
                        // Windows waits for this method: everything else happens later.
                        var hotkey = new Hotkey(HeldModifiers, s_modifierKeys.ContainsKey(key) ? 0 : key);
                        _dispatcher.BeginInvoke((Action)(() => Pressed?.Invoke(hotkey)));
                    }
                    return new IntPtr(1);
                }
                if (!isDown && _heldKeys.Remove(key))
                {
                    if (_heldKeys.Count == 0)
                    {
                        _dispatcher.BeginInvoke((Action)(() => AllReleased?.Invoke()));
                    }
                    return new IntPtr(1);
                }
            }
            return CallNextHookEx(_hook, code, message, data);
        }

        private HotkeyModifiers HeldModifiers => _heldKeys
            .Where(s_modifierKeys.ContainsKey)
            .Aggregate(HotkeyModifiers.None, (all, key) => all | s_modifierKeys[key]);

        private delegate IntPtr HookProcedure(int code, IntPtr message, IntPtr data);

        [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")]
        private static extern IntPtr SetWindowsHookEx(int hookType, HookProcedure procedure, IntPtr module, uint threadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hook);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);

        [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string name);
    }
}
