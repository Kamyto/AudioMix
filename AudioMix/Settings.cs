using System.Text.RegularExpressions;
using AudioMix.Shell;
using Microsoft.Win32;

namespace AudioMix
{
    /// <summary>
    /// The user's choices, in HKEY_CURRENT_USER\Software\AudioMix. Each value is a small XML text,
    /// such as &lt;boolean&gt;true&lt;/boolean&gt;: the format of the earlier versions, which can still read it.
    /// </summary>
    internal sealed class Settings
    {
        private const string KeyPath = @"Software\AudioMix";

        /// <summary>Whether the flyout also shows the devices that are not the default one.</summary>
        public bool IsExpanded
        {
            get => ReadBoolean("IsExpanded", false);
            set => WriteBoolean("IsExpanded", value);
        }

        /// <summary>Whether the wheel over the tray icon changes the volume. It can only be turned off in the registry.</summary>
        public bool UseScrollWheelInTray => ReadBoolean("UseScrollWheelInTray", true);

        public Hotkey OpenHotkey
        {
            get => int.TryParse(Read("OpenHotkey"), out int value) ? Hotkey.FromInt32(value) : Hotkey.None;
            set => Write("OpenHotkey", "int", value.ToInt32().ToString());
        }

        private static bool ReadBoolean(string name, bool fallback) =>
            bool.TryParse(Read(name), out bool value) ? value : fallback;

        private static void WriteBoolean(string name, bool value) => Write(name, "boolean", value ? "true" : "false");

        private static string Read(string name)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath))
            {
                string stored = key?.GetValue(name) as string ?? "";
                return Regex.Replace(stored, "<[^>]*>", "").Trim('\uFEFF', ' ', '\r', '\n');
            }
        }

        private static void Write(string name, string type, string value)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
            {
                key.SetValue(name, $"<?xml version=\"1.0\" encoding=\"utf-16\"?><{type}>{value}</{type}>");
            }
        }
    }
}
