using System;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace AudioMix.Shell
{
    /// <summary>What Windows tells about a running process.</summary>
    internal sealed class ProcessHandle : SafeHandleZeroOrMinusOneIsInvalid
    {
        private const uint QueryLimitedInformation = 0x1000;
        private const uint Synchronize = 0x100000;
        private const uint StillRunning = 0x102;
        private const int Success = 0;

        private ProcessHandle()
            : base(ownsHandle: true)
        {
        }

        public bool HasExited => WaitForSingleObject(this, 0) != StillRunning;

        /// <summary>The handle is invalid if Windows denies the access.</summary>
        public static ProcessHandle Open(int processId) =>
            OpenProcess(QueryLimitedInformation | Synchronize, false, processId);

        public string GetExePath()
        {
            var path = new StringBuilder(1024);
            int length = path.Capacity;
            return QueryFullProcessImageName(this, 0, path, ref length) ? path.ToString() : null;
        }

        /// <summary>The full name of the package that the process comes from, or null.</summary>
        public string GetPackageName()
        {
            var name = new StringBuilder(256);
            int length = name.Capacity;
            return GetPackageFullName(this, ref length, name) == Success ? name.ToString() : null;
        }

        /// <summary>The id of the app in the Start menu, for a process that comes from a package.</summary>
        public string GetAppId()
        {
            var id = new StringBuilder(512);
            int length = id.Capacity;
            return GetApplicationUserModelId(this, ref length, id) == Success ? id.ToString() : null;
        }

        /// <summary>The id of the first app that a package contains, or null.</summary>
        public static string GetFirstAppId(string packageName)
        {
            if (OpenPackageInfoByFullName(packageName, 0, out IntPtr package) != Success)
            {
                return null;
            }
            int size = 0;
            GetPackageApplicationIds(package, ref size, IntPtr.Zero, out _);
            IntPtr ids = Marshal.AllocHGlobal(Math.Max(size, IntPtr.Size));
            try
            {
                bool hasApps = GetPackageApplicationIds(package, ref size, ids, out int count) == Success && count > 0;
                return hasApps ? Marshal.PtrToStringUni(Marshal.ReadIntPtr(ids)) : null;
            }
            finally
            {
                Marshal.FreeHGlobal(ids);
                ClosePackageInfo(package);
            }
        }

        protected override bool ReleaseHandle() => CloseHandle(handle);

        [DllImport("kernel32.dll")]
        private static extern ProcessHandle OpenProcess(uint access, bool inherit, int processId);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);

        [DllImport("kernel32.dll")]
        private static extern uint WaitForSingleObject(ProcessHandle process, uint milliseconds);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(ProcessHandle process, uint flags, StringBuilder path, ref int length);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetPackageFullName(ProcessHandle process, ref int length, StringBuilder name);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetApplicationUserModelId(ProcessHandle process, ref int length, StringBuilder id);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern int OpenPackageInfoByFullName(string packageName, uint reserved, out IntPtr package);

        [DllImport("kernel32.dll")]
        private static extern int GetPackageApplicationIds(IntPtr package, ref int size, IntPtr ids, out int count);

        [DllImport("kernel32.dll")]
        private static extern int ClosePackageInfo(IntPtr package);
    }
}
