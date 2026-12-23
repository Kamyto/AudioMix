namespace AudioMix
{
    /// <summary>Every text the app shows.</summary>
    internal static class Strings
    {
        public const string AppName = "AudioMix";

        public const string NoDevices = "No audio devices";
        public const string NoDevicesInMenu = "No playback devices found";
        public const string NoDevicesInTray = "AudioMix: No playback devices";

        public const string Muted = "Muted";
        public const string ToggleMute = "Toggle mute";
        public const string SetDefaultDevice = "Set as default device";
        public const string SystemSounds = "System sounds";

        public const string Settings = "Settings";
        public const string Exit = "Exit";

        public const string HotkeyTitle = "Keyboard shortcut";
        public const string HotkeyPrompt = "Press the keys you want to use to open AudioMix.";
        public const string HotkeyNeedsModifier = "Include Win, Ctrl or Alt in the combination.";
        public const string HotkeyInUse = "This combination is already in use. Try another one.";
        public const string HotkeySave = "Save";
        public const string HotkeyTurnOff = "Turn off";

        // Read aloud by screen readers.
        public const string Apps = "Apps";
        public const string Expand = "Expand to show all playback devices";
        public const string Collapse = "Collapse to show only the default playback device";

        public static string Describe(string name, int volume, bool isMuted) =>
            isMuted ? $"Muted - {name}" : $"{volume}% volume - {name}";
    }
}
