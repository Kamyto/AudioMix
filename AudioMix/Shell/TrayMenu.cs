using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace AudioMix.Shell
{
    internal sealed class TrayMenuItem
    {
        public static readonly TrayMenuItem Separator = new TrayMenuItem(null, null);

        public TrayMenuItem(string text, Action action, bool isChecked = false)
        {
            Text = text;
            Action = action;
            IsChecked = isChecked;
        }

        public string Text { get; }

        /// <summary>Null for an item that cannot be chosen.</summary>
        public Action Action { get; }

        public bool IsChecked { get; }
    }

    /// <summary>The menu of the tray icon: a real Windows menu, light or dark like the taskbar.</summary>
    internal static class TrayMenu
    {
        private const uint Grayed = 0x1;
        private const uint Checked = 0x8;
        private const uint SeparatorLine = 0x800;

        private const uint RightButton = 0x2;
        private const uint BottomAlign = 0x20;
        private const uint NoNotify = 0x80;
        private const uint ReturnCommand = 0x100;

        private const int ForceDark = 2;
        private const int ForceLight = 3;

        /// <summary>Waits until the menu closes. Returns the chosen item, or null.</summary>
        public static TrayMenuItem Show(IntPtr owner, IReadOnlyList<TrayMenuItem> items, NativePoint position, bool isLight)
        {
            SetPreferredAppMode(isLight ? ForceLight : ForceDark);
            FlushMenuThemes();

            IntPtr menu = CreatePopupMenu();
            try
            {
                for (int i = 0; i < items.Count; i++)
                {
                    Append(menu, items[i], id: i + 1);
                }
                uint flags = RightButton | NoNotify | ReturnCommand;
                if (Taskbar.Find().Edge == ScreenEdge.Bottom)
                {
                    flags |= BottomAlign;
                }
                // Without these two calls the menu would not close with a click elsewhere.
                User32.SetForegroundWindow(owner);
                int chosen = TrackPopupMenuEx(menu, flags, position.X, position.Y, owner, IntPtr.Zero);
                PostMessage(owner, 0, IntPtr.Zero, IntPtr.Zero);
                return chosen > 0 ? items[chosen - 1] : null;
            }
            finally
            {
                DestroyMenu(menu);
            }
        }

        private static void Append(IntPtr menu, TrayMenuItem item, int id)
        {
            if (item == TrayMenuItem.Separator)
            {
                AppendMenu(menu, SeparatorLine, IntPtr.Zero, null);
                return;
            }
            uint flags = (item.Action == null ? Grayed : 0) | (item.IsChecked ? Checked : 0);
            AppendMenu(menu, flags, new IntPtr(id), item.Text.Replace("&", "&&"));
        }

        [DllImport("user32.dll")]
        private static extern IntPtr CreatePopupMenu();

        [DllImport("user32.dll")]
        private static extern bool DestroyMenu(IntPtr menu);

        [DllImport("user32.dll", EntryPoint = "AppendMenuW", CharSet = CharSet.Unicode)]
        private static extern bool AppendMenu(IntPtr menu, uint flags, IntPtr id, string text);

        [DllImport("user32.dll")]
        private static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr owner, IntPtr parameters);

        [DllImport("user32.dll", EntryPoint = "PostMessageW")]
        private static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

        // These two have no name, only a number.
        [DllImport("uxtheme.dll", EntryPoint = "#135")]
        private static extern int SetPreferredAppMode(int mode);

        [DllImport("uxtheme.dll", EntryPoint = "#136")]
        private static extern void FlushMenuThemes();
    }
}
