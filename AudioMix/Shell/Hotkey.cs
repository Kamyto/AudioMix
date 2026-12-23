using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Input;

namespace AudioMix.Shell
{
    [Flags]
    internal enum HotkeyModifiers : uint
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Win = 8
    }

    /// <summary>A combination of keys.</summary>
    internal readonly struct Hotkey : IEquatable<Hotkey>
    {
        private const uint F1 = 0x70;
        private const uint F24 = 0x87;

        public static readonly Hotkey None = default;

        public Hotkey(HotkeyModifiers modifiers, uint key)
        {
            Modifiers = modifiers;
            Key = key;
        }

        public HotkeyModifiers Modifiers { get; }

        /// <summary>The virtual key code, or 0 when only modifiers are held.</summary>
        public uint Key { get; }

        public bool IsEmpty => Key == 0;

        /// <summary>Without a modifier only F1–F24 are accepted: any other key is needed for typing.</summary>
        public bool IsAllowed =>
            (Modifiers & ~HotkeyModifiers.Shift) != 0 || (Key >= F1 && Key <= F24);

        public IEnumerable<string> KeyNames
        {
            get
            {
                if ((Modifiers & HotkeyModifiers.Win) != 0) yield return "Win";
                if ((Modifiers & HotkeyModifiers.Control) != 0) yield return "Ctrl";
                if ((Modifiers & HotkeyModifiers.Alt) != 0) yield return "Alt";
                if ((Modifiers & HotkeyModifiers.Shift) != 0) yield return "Shift";
                if (!IsEmpty) yield return GetKeyName(Key);
            }
        }

        public static Hotkey FromInt32(int value) => new Hotkey((HotkeyModifiers)((uint)value >> 16), (uint)value & 0xFFFF);

        public int ToInt32() => (int)((uint)Modifiers << 16 | Key);

        public bool Equals(Hotkey other) => other.ToInt32() == ToInt32();

        public override bool Equals(object other) => other is Hotkey hotkey && Equals(hotkey);

        public override int GetHashCode() => ToInt32();

        public override string ToString() => string.Join(" + ", KeyNames);

        /// <summary>The name printed on the user's keyboard.</summary>
        private static string GetKeyName(uint key)
        {
            const uint extendedKey = 1 << 24;
            uint scanCode = MapVirtualKey(key, 0) << 16;
            bool isNavigationKey = key >= 0x21 && key <= 0x2E;
            bool isDivideOrNumLock = key == 0x6F || key == 0x90;
            if (isNavigationKey || isDivideOrNumLock)
            {
                scanCode |= extendedKey;
            }
            var name = new StringBuilder(64);
            return GetKeyNameText((int)scanCode, name, name.Capacity) > 0
                ? name.ToString()
                : KeyInterop.KeyFromVirtualKey((int)key).ToString();
        }

        [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
        private static extern uint MapVirtualKey(uint code, uint mapType);

        [DllImport("user32.dll", EntryPoint = "GetKeyNameTextW", CharSet = CharSet.Unicode)]
        private static extern int GetKeyNameText(int scanCode, StringBuilder name, int length);
    }
}
