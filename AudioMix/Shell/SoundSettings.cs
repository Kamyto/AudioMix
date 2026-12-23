using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace AudioMix.Shell
{
    internal static class SoundSettings
    {
        /// <summary>Opens the classic Sound window on its Playback tab.</summary>
        public static void Open()
        {
            // The 64-bit rundll32, which a 32-bit app finds under this name.
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string rundll = Path.Combine(windows, "Sysnative", "rundll32.exe");
            try
            {
                Process.Start(rundll, "shell32.dll,Control_RunDLL mmsys.cpl,,playback")?.Dispose();
            }
            catch (Win32Exception)
            {
                // Blocked by a policy of the PC.
            }
        }
    }
}
