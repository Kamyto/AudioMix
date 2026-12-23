using System;
using System.Runtime.InteropServices;

namespace AudioMix.Audio
{
    /// <summary>
    /// Chooses the default device, for the whole system or for one app. Windows has no public API for this:
    /// these are the interfaces that its own Settings app uses.
    /// </summary>
    internal static class PolicyConfig
    {
        // Windows wraps the device id in this prefix and suffix when it stores the device chosen for an app.
        private const string Prefix = @"\\?\SWD#MMDEVAPI#";
        private const string Suffix = "#{e6327cad-dcec-4949-ae8a-991e976a79d2}";

        private static IPolicyConfig s_policyConfig;
        private static IAudioPolicyConfigFactory s_appPolicy;

        public static void SetDefaultDevice(string deviceId)
        {
            s_policyConfig = s_policyConfig ?? (IPolicyConfig)new PolicyConfigClient();
            s_policyConfig.SetDefaultEndpoint(deviceId, Role.Multimedia);
        }

        /// <summary>The device that the user chose for an app in Windows Settings, or null.</summary>
        public static string GetDeviceForApp(int processId)
        {
            if (AppPolicy.GetPersistedDefaultAudioEndpoint(processId, DataFlow.Render, Role.Multimedia, out string id) != HResult.Ok ||
                string.IsNullOrEmpty(id))
            {
                return null;
            }
            id = id.StartsWith(Prefix, StringComparison.Ordinal) ? id.Substring(Prefix.Length) : id;
            return id.EndsWith(Suffix, StringComparison.Ordinal) ? id.Substring(0, id.Length - Suffix.Length) : id;
        }

        public static void SetDeviceForApp(int processId, string deviceId)
        {
            string id = Prefix + deviceId + Suffix;
            WindowsCreateString(id, id.Length, out IntPtr text);
            try
            {
                AppPolicy.SetPersistedDefaultAudioEndpoint(processId, DataFlow.Render, Role.Multimedia, text);
                AppPolicy.SetPersistedDefaultAudioEndpoint(processId, DataFlow.Render, Role.Console, text);
            }
            finally
            {
                WindowsDeleteString(text);
            }
        }

        private static IAudioPolicyConfigFactory AppPolicy
        {
            get
            {
                if (s_appPolicy == null)
                {
                    Guid id = typeof(IAudioPolicyConfigFactory).GUID;
                    RoGetActivationFactory("Windows.Media.Internal.AudioPolicyConfig", ref id, out object factory);
                    s_appPolicy = (IAudioPolicyConfigFactory)factory;
                }
                return s_appPolicy;
            }
        }

        [DllImport("combase.dll", PreserveSig = false)]
        private static extern void RoGetActivationFactory(
            [MarshalAs(UnmanagedType.HString)] string className, [In] ref Guid interfaceId,
            [MarshalAs(UnmanagedType.IInspectable)] out object factory);

        [DllImport("combase.dll", PreserveSig = false)]
        private static extern void WindowsCreateString(
            [MarshalAs(UnmanagedType.LPWStr)] string text, int length, out IntPtr result);

        [DllImport("combase.dll")]
        private static extern int WindowsDeleteString(IntPtr text);

        [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
        private class PolicyConfigClient
        {
        }

        [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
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
            void SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string deviceId, Role role);
        }

        [ComImport, Guid("AB3D4648-E242-459F-B02F-541C70306324"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)]
        private interface IAudioPolicyConfigFactory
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
            void Unused15();
            void Unused16();
            void Unused17();
            void Unused18();
            void Unused19();
            [PreserveSig]
            int SetPersistedDefaultAudioEndpoint(int processId, DataFlow flow, Role role, IntPtr deviceId);
            [PreserveSig]
            int GetPersistedDefaultAudioEndpoint(int processId, DataFlow flow, Role role,
                [MarshalAs(UnmanagedType.HString)] out string deviceId);
        }
    }
}
