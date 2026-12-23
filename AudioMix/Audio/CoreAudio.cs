using System;
using System.Runtime.InteropServices;

// The parts of the Windows Core Audio API that the app calls. In each interface the order of the methods is
// the contract with Windows: the ones never called are declared only to keep the others in their place, and
// the unused ones at the end are left out.
namespace AudioMix.Audio
{
    internal enum DataFlow
    {
        Render = 0
    }

    internal enum Role
    {
        Console = 0,
        Multimedia = 1
    }

    [Flags]
    internal enum DeviceState : uint
    {
        Active = 1
    }

    internal enum SessionState
    {
        Inactive = 0,
        Active = 1,
        Expired = 2
    }

    internal static class HResult
    {
        public const int Ok = 0;
        public const int NoSingleProcess = 0x0889000D;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct PropertyKey
    {
        public Guid Category;
        public int Id;

        public PropertyKey(string category, int id)
        {
            Category = new Guid(category);
            Id = id;
        }
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    internal struct PropVariant
    {
        [FieldOffset(0)] public ushort Type;
        [FieldOffset(8)] public uint UInt32;
        [FieldOffset(8)] public IntPtr Pointer;

        public const ushort UInt32Type = 19;
        public const ushort StringType = 31;

        [DllImport("ole32.dll")]
        public static extern int PropVariantClear(ref PropVariant value);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IPropertyStore
    {
        uint GetCount();
        PropertyKey GetAt(uint index);
        PropVariant GetValue([In] ref PropertyKey key);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumerator
    {
    }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceEnumerator
    {
        IMMDeviceCollection EnumAudioEndpoints(DataFlow flow, DeviceState states);
        IMMDevice GetDefaultAudioEndpoint(DataFlow flow, Role role);
        IMMDevice GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id);
        void RegisterEndpointNotificationCallback(IMMNotificationClient client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDeviceCollection
    {
        uint GetCount();
        IMMDevice Item(uint index);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMDevice
    {
        [return: MarshalAs(UnmanagedType.Interface)]
        object Activate([In] ref Guid interfaceId, uint context, IntPtr parameters);
        IPropertyStore OpenPropertyStore(uint access);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetId();
    }

    [ComImport, Guid("7991EEC9-7E89-4D85-8390-6C703CEC60C0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IMMNotificationClient
    {
        void OnDeviceStateChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, DeviceState state);
        void OnDeviceAdded([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        void OnDeviceRemoved([MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        void OnDefaultDeviceChanged(DataFlow flow, Role role, [MarshalAs(UnmanagedType.LPWStr)] string deviceId);
        void OnPropertyValueChanged([MarshalAs(UnmanagedType.LPWStr)] string deviceId, PropertyKey key);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify(IAudioEndpointVolumeCallback callback);
        void UnregisterControlChangeNotify(IAudioEndpointVolumeCallback callback);
        uint GetChannelCount();
        void SetMasterVolumeLevel(float decibels, [In] ref Guid context);
        void SetMasterVolumeLevelScalar(float level, [In] ref Guid context);
        float GetMasterVolumeLevel();
        float GetMasterVolumeLevelScalar();
        void SetChannelVolumeLevel(uint channel, float decibels, [In] ref Guid context);
        void SetChannelVolumeLevelScalar(uint channel, float level, [In] ref Guid context);
        float GetChannelVolumeLevel(uint channel);
        float GetChannelVolumeLevelScalar(uint channel);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool isMuted, [In] ref Guid context);
        [return: MarshalAs(UnmanagedType.Bool)]
        bool GetMute();
    }

    [ComImport, Guid("657804FA-D6AD-4496-8A60-352752AF4F89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioEndpointVolumeCallback
    {
        void OnNotify(IntPtr data);
    }

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioMeterInformation
    {
        float GetPeakValue();
        uint GetMeteringChannelCount();
        [PreserveSig]
        int GetChannelsPeakValues(uint count, [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] peaks);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionManager2
    {
        IAudioSessionControl GetAudioSessionControl([In] ref Guid session, uint flags);
        ISimpleAudioVolume GetSimpleAudioVolume([In] ref Guid session, uint flags);
        IAudioSessionEnumerator GetSessionEnumerator();
        void RegisterSessionNotification(IAudioSessionNotification client);
        void UnregisterSessionNotification(IAudioSessionNotification client);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionEnumerator
    {
        int GetCount();
        IAudioSessionControl GetSession(int index);
    }

    [ComImport, Guid("641DD20B-4D41-49CC-ABA3-174B9477BB08"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionNotification
    {
        void OnSessionCreated(IAudioSessionControl session);
    }

    [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionControl
    {
        SessionState GetState();
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetDisplayName();
        void SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, [In] ref Guid context);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetIconPath();
        void SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, [In] ref Guid context);
        Guid GetGroupingParam();
        void SetGroupingParam([In] ref Guid group, [In] ref Guid context);
        void RegisterAudioSessionNotification(IAudioSessionEvents client);
        void UnregisterAudioSessionNotification(IAudioSessionEvents client);
    }

    // In COM it extends IAudioSessionControl, whose nine methods must be repeated.
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionControl2
    {
        SessionState GetState();
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetDisplayName();
        void SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, [In] ref Guid context);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetIconPath();
        void SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, [In] ref Guid context);
        Guid GetGroupingParam();
        void SetGroupingParam([In] ref Guid group, [In] ref Guid context);
        void RegisterAudioSessionNotification(IAudioSessionEvents client);
        void UnregisterAudioSessionNotification(IAudioSessionEvents client);

        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetSessionIdentifier();
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetSessionInstanceIdentifier();
        [PreserveSig]
        int GetProcessId(out uint processId);
        [PreserveSig]
        int IsSystemSoundsSession();
    }

    [ComImport, Guid("24918ACC-64B3-37C1-8CA9-74A66E9957A8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface IAudioSessionEvents
    {
        void OnDisplayNameChanged([MarshalAs(UnmanagedType.LPWStr)] string name, [In] ref Guid context);
        void OnIconPathChanged([MarshalAs(UnmanagedType.LPWStr)] string path, [In] ref Guid context);
        void OnSimpleVolumeChanged(float level, int isMuted, [In] ref Guid context);
        void OnChannelVolumeChanged(uint count, IntPtr levels, uint changedChannel, [In] ref Guid context);
        void OnGroupingParamChanged([In] ref Guid group, [In] ref Guid context);
        void OnStateChanged(SessionState state);
        void OnSessionDisconnected(int reason);
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    internal interface ISimpleAudioVolume
    {
        void SetMasterVolume(float level, [In] ref Guid context);
        float GetMasterVolume();
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool isMuted, [In] ref Guid context);
        [return: MarshalAs(UnmanagedType.Bool)]
        bool GetMute();
    }
}
