using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AudioMix.Shell
{
    /// <summary>Names given as "@%SystemRoot%\System32\AudioSrv.Dll,-202": a text inside a library.</summary>
    internal static class IndirectString
    {
        /// <summary>Returns null when the text cannot be found.</summary>
        public static string Resolve(string name)
        {
            if (name == null || !name.StartsWith("@", StringComparison.Ordinal))
            {
                return name;
            }
            // A 32-bit app sees another System32 folder: the real one is called Sysnative.
            return Load(name) ?? Load(ReplaceIgnoringCase(name, @"\System32\", @"\Sysnative\"));
        }

        private static string Load(string name)
        {
            var text = new StringBuilder(512);
            return SHLoadIndirectString(name, text, text.Capacity, IntPtr.Zero) == 0 && text.Length > 0 ? text.ToString() : null;
        }

        private static string ReplaceIgnoringCase(string text, string oldPart, string newPart)
        {
            int index = text.IndexOf(oldPart, StringComparison.OrdinalIgnoreCase);
            return index < 0 ? text : text.Remove(index, oldPart.Length).Insert(index, newPart);
        }

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
        private static extern int SHLoadIndirectString(string source, StringBuilder text, int length, IntPtr reserved);
    }
}
