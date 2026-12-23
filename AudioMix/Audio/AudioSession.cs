using System;
using System.Threading.Tasks;
using System.Windows.Threading;
using AudioMix.Shell;

namespace AudioMix.Audio
{
    /// <summary>One sound source of a process on a device. An app can have several.</summary>
    internal sealed class AudioSession : LiveStream, IAudioSessionEvents, IDisposable
    {
        private static readonly TimeSpan s_timeToMove = TimeSpan.FromMilliseconds(200);

        private readonly IAudioSessionControl _control;
        private readonly ISimpleAudioVolume _volume;
        private readonly int _processId;
        private readonly IDisposable _exitWatch;
        private volatile SessionState _state;
        private volatile bool _isGone;
        private volatile bool _isElsewhere;
        private volatile bool _leavesWhenSilent;
        private Guid _context = Guid.Empty;

        /// <summary>Raised on the UI thread when the session has to appear or disappear.</summary>
        public event Action<AudioSession> PlacementChanged;

        /// <summary>Throws when the process has already ended. To be called on a background thread.</summary>
        public AudioSession(IAudioSessionControl control, string deviceId, Func<string, bool> isDeviceActive, Dispatcher dispatcher)
            : base(dispatcher)
        {
            _control = control;
            _volume = (ISimpleAudioVolume)control;
            var control2 = (IAudioSessionControl2)control;
            Id = control2.GetSessionInstanceIdentifier();
            _processId = ReadProcessId(control2);
            App = AppIdentity.Of(_processId);

            _control.RegisterAudioSessionNotification(this);
            Load((IAudioMeterInformation)control);
            _state = _control.GetState();
            IconPath = ChooseIcon(_control.GetIconPath());
            DisplayName = ChooseName(_control.GetDisplayName());
            _exitWatch = ProcessExit.Watch(_processId, Leave);
            FollowChosenDevice(deviceId, isDeviceActive);
        }

        public string Id { get; }

        public AppIdentity App { get; }

        public string DisplayName { get; private set; }

        public string IconPath { get; }

        /// <summary>The session has ended: it will not come back.</summary>
        public bool IsGone => _isGone || _state == SessionState.Expired;

        /// <summary>The session belongs to this device, instead of having moved to the one chosen for the app.</summary>
        public bool IsHere => !IsGone && !_isElsewhere;

        public void Dispose()
        {
            _exitWatch?.Dispose();
            IfAlive(() => _control.UnregisterAudioSessionNotification(this));
        }

        protected override float ReadLevel() => _volume.GetMasterVolume();

        protected override void WriteLevel(float level) => _volume.SetMasterVolume(level, ref _context);

        protected override bool ReadMute() => _volume.GetMute();

        protected override void WriteMute(bool isMuted) => _volume.SetMute(isMuted, ref _context);

        void IAudioSessionEvents.OnSimpleVolumeChanged(float level, int isMuted, ref Guid context) => OnChangedInWindows();

        void IAudioSessionEvents.OnDisplayNameChanged(string name, ref Guid context)
        {
            DisplayName = ChooseName(name);
            OnUIThread(() => Raise(nameof(DisplayName)));
        }

        void IAudioSessionEvents.OnStateChanged(SessionState state)
        {
            _state = state;
            if (state == SessionState.Active)
            {
                _isElsewhere = false;
            }
            else if (state == SessionState.Inactive && _leavesWhenSilent)
            {
                _leavesWhenSilent = false;
                _isElsewhere = true;
            }
            AnnouncePlacement();
        }

        void IAudioSessionEvents.OnSessionDisconnected(int reason) => Leave();

        void IAudioSessionEvents.OnIconPathChanged(string path, ref Guid context)
        {
        }

        void IAudioSessionEvents.OnChannelVolumeChanged(uint count, IntPtr levels, uint changedChannel, ref Guid context)
        {
        }

        void IAudioSessionEvents.OnGroupingParamChanged(ref Guid group, ref Guid context)
        {
        }

        private void Leave()
        {
            _isGone = true;
            AnnouncePlacement();
        }

        private void AnnouncePlacement() => OnUIThread(() => PlacementChanged?.Invoke(this));

        // Windows sometimes gives the system sounds the id of the process that hosts them (taskhostw.exe).
        private static int ReadProcessId(IAudioSessionControl2 control)
        {
            if (control.IsSystemSoundsSession() == HResult.Ok)
            {
                return AppIdentity.SystemSoundsProcess;
            }
            int result = control.GetProcessId(out uint processId);
            if (result != HResult.Ok && result != HResult.NoSingleProcess)
            {
                throw new InvalidOperationException("The session has no process.");
            }
            return (int)processId;
        }

        private string ChooseIcon(string sessionIcon)
        {
            bool canUseSessionIcon = !App.IsSystemSounds && !App.IsPackaged && !string.IsNullOrWhiteSpace(sessionIcon) &&
                sessionIcon.IndexOf(@"\WindowsApps\", StringComparison.OrdinalIgnoreCase) < 0;
            return canUseSessionIcon ? sessionIcon : App.IconPath;
        }

        private string ChooseName(string sessionName)
        {
            string name = IndirectString.Resolve(sessionName);
            if (!string.IsNullOrWhiteSpace(name))
            {
                return name;
            }
            return string.IsNullOrWhiteSpace(App.DisplayName) ? App.ExeName : App.DisplayName;
        }

        /// <summary>
        /// Some apps open their session on the default device even if the user chose another one for them in Windows
        /// Settings. Repeating the choice makes Windows move the sound; here the session stays hidden unless it plays.
        /// </summary>
        private void FollowChosenDevice(string deviceId, Func<string, bool> isDeviceActive)
        {
            try
            {
                string chosen = PolicyConfig.GetDeviceForApp(_processId);
                if (chosen == null || chosen == deviceId || !isDeviceActive(chosen))
                {
                    return;
                }
                PolicyConfig.SetDeviceForApp(_processId, chosen);
            }
            catch (Exception)
            {
                // An undocumented interface: if it is missing, the session simply stays where it is.
                return;
            }
            Task.Delay(s_timeToMove).ContinueWith(_ =>
            {
                if (_state == SessionState.Active)
                {
                    _leavesWhenSilent = true;
                }
                else
                {
                    _isElsewhere = true;
                    AnnouncePlacement();
                }
            });
        }
    }
}
