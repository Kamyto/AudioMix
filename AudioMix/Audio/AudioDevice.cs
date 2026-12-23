using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;

namespace AudioMix.Audio
{
    internal enum DeviceKind
    {
        Speakers,
        Headphones,
        Monitor
    }

    /// <summary>A playback device, with the apps that are using it.</summary>
    internal sealed class AudioDevice : LiveStream, IAudioEndpointVolumeCallback, IAudioSessionNotification, IDisposable
    {
        private const uint InProcess = 1;
        private const uint ReadOnly = 0;

        private static readonly PropertyKey s_nameKey = new PropertyKey("a45c254e-df1c-4efd-8020-67d146a850e0", 14);
        private static readonly PropertyKey s_descriptionKey = new PropertyKey("a45c254e-df1c-4efd-8020-67d146a850e0", 2);
        private static readonly PropertyKey s_formFactorKey = new PropertyKey("1da5d803-d492-4edd-8c23-e0c0ffee7f0e", 0);

        private static readonly string[] s_headphoneWords =
            { "headphone", "headset", "earphone", "earbud", "airpods", "cuffie", "cuffia", "auricolar" };
        private static readonly string[] s_monitorWords = { "hdmi", "displayport" };

        private readonly IMMDevice _device;
        private readonly Func<string, bool> _isDeviceActive;
        private readonly Dispatcher _dispatcher;
        private readonly IAudioEndpointVolume _volume;
        private readonly HashSet<string> _knownSessions = new HashSet<string>();
        private IAudioSessionManager2 _sessionManager;
        private Guid _context = Guid.Empty;
        private string _shortName;
        private bool _isDefault;

        /// <summary>To be called on a background thread: finding out about the apps takes a while.</summary>
        public AudioDevice(IMMDevice device, Func<string, bool> isDeviceActive, Dispatcher dispatcher)
            : base(dispatcher)
        {
            _device = device;
            _isDeviceActive = isDeviceActive;
            _dispatcher = dispatcher;
            Id = device.GetId();
            MakeDefault = new Command(() => IfAlive(() => PolicyConfig.SetDefaultDevice(Id)));
            ReadNames();

            _volume = Activate<IAudioEndpointVolume>();
            _volume.RegisterControlChangeNotify(this);
            Load(Activate<IAudioMeterInformation>());

            ListSessions();
        }

        public string Id { get; }

        /// <summary>The full name, such as "Speakers (USB Audio)".</summary>
        public string Name { get; private set; }

        /// <summary>The part before the brackets, such as "Speakers".</summary>
        public string Description { get; private set; }

        /// <summary>The name to show: the description, or the full name when two devices have the same description.</summary>
        public string ShortName
        {
            get => _shortName;
            private set => Set(ref _shortName, value);
        }

        public DeviceKind Kind { get; private set; }

        public ObservableCollection<AudioApp> Apps { get; } = new ObservableCollection<AudioApp>();

        public bool IsDefault
        {
            get => _isDefault;
            set => Set(ref _isDefault, value);
        }

        public ICommand MakeDefault { get; }

        /// <summary>The device and every session on it.</summary>
        public IEnumerable<LiveStream> Streams => new LiveStream[] { this }.Concat(Apps.SelectMany(app => app.Sessions));

        public void ReadNames()
        {
            IPropertyStore properties = _device.OpenPropertyStore(ReadOnly);
            Name = ReadText(properties, s_nameKey);
            Description = ReadText(properties, s_descriptionKey);
            Kind = ChooseKind(ReadNumber(properties, s_formFactorKey), Name ?? "");
        }

        /// <summary>Called on the UI thread after this device or another one has changed.</summary>
        public void ChooseShortName(IEnumerable<AudioDevice> allDevices)
        {
            bool isAmbiguous = allDevices.Any(other => other != this &&
                string.Equals(other.Description, Description, StringComparison.CurrentCultureIgnoreCase));
            ShortName = isAmbiguous || string.IsNullOrWhiteSpace(Description) ? Name : Description;
            Raise(nameof(Kind));
        }

        /// <summary>To be called on a background thread, once the device is gone.</summary>
        public void Dispose()
        {
            IfAlive(() => _volume.UnregisterControlChangeNotify(this));
            IfAlive(() => _sessionManager?.UnregisterSessionNotification(this));
            OnUIThread(() =>
            {
                foreach (AudioSession session in Apps.SelectMany(app => app.Sessions).ToList())
                {
                    session.PlacementChanged -= Place;
                    session.Dispose();
                }
            });
        }

        protected override float ReadLevel() => _volume.GetMasterVolumeLevelScalar();

        protected override void WriteLevel(float level) => _volume.SetMasterVolumeLevelScalar(level, ref _context);

        protected override bool ReadMute() => _volume.GetMute();

        protected override void WriteMute(bool isMuted) => _volume.SetMute(isMuted, ref _context);

        void IAudioEndpointVolumeCallback.OnNotify(IntPtr data) => OnChangedInWindows();

        void IAudioSessionNotification.OnSessionCreated(IAudioSessionControl control) => Task.Run(() => AddSession(control));

        private void ListSessions()
        {
            try
            {
                _sessionManager = Activate<IAudioSessionManager2>();
                _sessionManager.RegisterSessionNotification(this);
                // Windows announces the new sessions only after the existing ones have been listed.
                IAudioSessionEnumerator sessions = _sessionManager.GetSessionEnumerator();
                int count = sessions.GetCount();
                for (int i = 0; i < count; i++)
                {
                    AddSession(sessions.GetSession(i));
                }
            }
            catch (Exception)
            {
                // The driver does not tell which apps are playing: the device still has its own volume.
            }
        }

        private void AddSession(IAudioSessionControl control)
        {
            AudioSession session;
            try
            {
                session = new AudioSession(control, Id, _isDeviceActive, _dispatcher);
            }
            catch (Exception)
            {
                // The process ended in the meantime.
                return;
            }
            OnUIThread(() =>
            {
                // A session that starts while the list is being read arrives twice.
                if (_knownSessions.Add(session.Id))
                {
                    session.PlacementChanged += Place;
                    Place(session);
                }
                else
                {
                    session.Dispose();
                }
            });
        }

        /// <summary>Puts a session in the row of its app, or takes it out.</summary>
        private void Place(AudioSession session)
        {
            AudioApp row = Apps.FirstOrDefault(app => app.Sessions.Contains(session));
            if (session.IsHere && row == null)
            {
                row = Apps.FirstOrDefault(app => app.Identity.Id == session.App.Id);
                if (row != null)
                {
                    row.Add(session);
                }
                else
                {
                    Apps.InsertSorted(new AudioApp(session), AudioApp.CompareByExeName);
                }
            }
            else if (!session.IsHere && row != null && !row.Remove(session))
            {
                Apps.Remove(row);
            }

            if (session.IsGone && _knownSessions.Remove(session.Id))
            {
                session.PlacementChanged -= Place;
                session.Dispose();
            }
        }

        private T Activate<T>()
        {
            Guid id = typeof(T).GUID;
            return (T)_device.Activate(ref id, InProcess, IntPtr.Zero);
        }

        private static string ReadText(IPropertyStore properties, PropertyKey key)
        {
            PropVariant value = properties.GetValue(ref key);
            string text = value.Type == PropVariant.StringType ? Marshal.PtrToStringUni(value.Pointer) : null;
            PropVariant.PropVariantClear(ref value);
            return text;
        }

        private static uint? ReadNumber(IPropertyStore properties, PropertyKey key)
        {
            PropVariant value = properties.GetValue(ref key);
            uint? number = value.Type == PropVariant.UInt32Type ? value.UInt32 : (uint?)null;
            PropVariant.PropVariantClear(ref value);
            return number;
        }

        private static DeviceKind ChooseKind(uint? formFactor, string name)
        {
            switch (formFactor)
            {
                case 3: // Headphones
                case 5: // Headset
                case 6: // Handset
                    return DeviceKind.Headphones;
                case 9: // HDMI or DisplayPort
                    return DeviceKind.Monitor;
            }
            name = name.ToLowerInvariant();
            return s_headphoneWords.Any(name.Contains) ? DeviceKind.Headphones
                : s_monitorWords.Any(name.Contains) ? DeviceKind.Monitor
                : DeviceKind.Speakers;
        }

        /// <summary>What screen readers say for the card.</summary>
        public string SpokenName => Strings.Describe(Name, Volume, IsMuted);

        protected override void Raise(string property)
        {
            base.Raise(property);
            if (property == nameof(Volume) || property == nameof(IsMuted) || property == nameof(ShortName))
            {
                base.Raise(nameof(SpokenName));
            }
        }

        /// <summary>Whether a change of this property calls for reading the names again.</summary>
        public static bool IsNameKey(PropertyKey key) => key.Equals(s_nameKey) || key.Equals(s_descriptionKey);

        public static int CompareByName(AudioDevice one, AudioDevice two) =>
            string.Compare(one.Name, two.Name, StringComparison.CurrentCultureIgnoreCase);
    }
}
