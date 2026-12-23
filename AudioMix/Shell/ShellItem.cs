using System;
using System.Runtime.InteropServices;
using AudioMix.Audio;

namespace AudioMix.Shell
{
    /// <summary>Finds files and Start menu apps the way File Explorer does.</summary>
    internal static class ShellItem
    {
        private const uint DontVerify = 0x4000;

        private static readonly Guid s_appsFolder = new Guid("1E87508D-89C2-42F0-8A7E-645A0F50CA58");

        public static readonly PropertyKey DisplayName = new PropertyKey("B725F130-47EF-101A-A5F1-02608C9EEBAC", 10);
        public static readonly PropertyKey PackageInstallPath = new PropertyKey("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3", 15);

        /// <summary>The Start menu app with this id, or null.</summary>
        public static IShellItem2 FindApp(string appId)
        {
            if (string.IsNullOrEmpty(appId))
            {
                return null;
            }
            return SHCreateItemInKnownFolder(s_appsFolder, DontVerify, appId, typeof(IShellItem2).GUID, out IShellItem2 item) >= 0
                ? item
                : null;
        }

        public static IShellItem2 FindFile(string path) =>
            SHCreateItemFromParsingName(path, IntPtr.Zero, typeof(IShellItem2).GUID, out IShellItem2 item) >= 0 ? item : null;

        public static string Read(IShellItem2 item, PropertyKey property)
        {
            if (item == null || item.GetString(ref property, out IntPtr text) < 0)
            {
                return null;
            }
            string result = Marshal.PtrToStringUni(text);
            Marshal.FreeCoTaskMem(text);
            return result;
        }

        /// <summary>The id of the app that a process belongs to, as the taskbar sees it, or null.</summary>
        public static string FindAppId(int processId)
        {
            object resolver = null;
            try
            {
                resolver = new ApplicationResolver();
                ((IApplicationResolver)resolver).GetAppIDForProcess(processId, out string appId, out _, out _, out _);
                return appId;
            }
            catch (Exception)
            {
                // An undocumented interface: without it, only the friendly name is missing.
                return null;
            }
            finally
            {
                if (resolver != null)
                {
                    Marshal.ReleaseComObject(resolver);
                }
            }
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemInKnownFolder(
            [MarshalAs(UnmanagedType.LPStruct)] Guid folder, uint flags, string name,
            [MarshalAs(UnmanagedType.LPStruct)] Guid interfaceId, out IShellItem2 item);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHCreateItemFromParsingName(
            string path, IntPtr context, [MarshalAs(UnmanagedType.LPStruct)] Guid interfaceId, out IShellItem2 item);

        [ComImport, Guid("660B90C8-73A9-4B58-8CAE-355B7F55341B")]
        private class ApplicationResolver
        {
        }

        [ComImport, Guid("DE25675A-72DE-44B4-9373-05170450C140"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IApplicationResolver
        {
            void Unused1();
            void Unused2();
            void Unused3();
            void GetAppIDForProcess(int processId, [MarshalAs(UnmanagedType.LPWStr)] out string appId,
                out int pinningPrevented, out int isExplicit, out int hasEmbeddedShortcut);
        }
    }

    // Before GetString come the five methods of IShellItem and nine of IShellItem2.
    [ComImport, Guid("7E9FB0D3-919F-4307-AB2E-9B1860310C93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellItem2
    {
        void Unused1();
        void Unused2();
        void Unused3();
        void Unused4();
        void Unused5();
        void Unused6();
        void Unused7();
        void Unused8();
        void Unused9();
        void Unused10();
        void Unused11();
        void Unused12();
        void Unused13();
        void Unused14();
        [PreserveSig]
        int GetString([In] ref PropertyKey property, out IntPtr text);
    }

    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(NativeSize size, int flags, out IntPtr bitmap);
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeSize
    {
        public int Width;
        public int Height;
    }
}
