using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace AudioMix.Audio
{
    /// <summary>
    /// All the playback devices. Whatever Windows announces (a device plugged in, removed, renamed, or made the
    /// default one) the list is compared again with the real one, in the background.
    /// </summary>
    internal sealed class Mixer : IMMNotificationClient
    {
        private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;
        private readonly Func<IMMDeviceEnumerator> _createEnumerator;
        private readonly ConcurrentQueue<string> _interruptedDevices = new ConcurrentQueue<string>();
        private readonly Dictionary<string, AudioDevice> _known = new Dictionary<string, AudioDevice>();
        private volatile HashSet<string> _activeIds = new HashSet<string>();
        private IMMDeviceEnumerator _enumerator;
        private int _pendingUpdates;

        public Mixer()
            : this(() => (IMMDeviceEnumerator)new MMDeviceEnumerator())
        {
        }

        public Mixer(Func<IMMDeviceEnumerator> createEnumerator)
        {
            _createEnumerator = createEnumerator;
        }

        /// <summary>Sorted by name.</summary>
        public ObservableCollection<AudioDevice> Devices { get; } = new ObservableCollection<AudioDevice>();

        public AudioDevice Default { get; private set; }

        /// <summary>The list of the devices, or the default one, has changed.</summary>
        public event Action DevicesChanged;

        /// <summary>Something that the tray icon shows has changed: the default device, its name or its volume.</summary>
        public event Action DefaultChanged;

        /// <summary>Lists the devices. The task ends when they are ready, or if Windows has no audio service.</summary>
        public Task LoadAsync() => Task.Run(() =>
        {
            try
            {
                _enumerator = _createEnumerator();
                _enumerator.RegisterEndpointNotificationCallback(this);
                Update();
            }
            catch (Exception)
            {
                // Without the audio service the app still starts, and says that there are no devices.
            }
        });

        void IMMNotificationClient.OnDeviceStateChanged(string deviceId, DeviceState state)
        {
            // Even if the device comes back at once, its old connections no longer work.
            if (state != DeviceState.Active)
            {
                _interruptedDevices.Enqueue(deviceId);
            }
            RequestUpdate();
        }

        void IMMNotificationClient.OnDeviceAdded(string deviceId) => RequestUpdate();

        void IMMNotificationClient.OnDeviceRemoved(string deviceId)
        {
            _interruptedDevices.Enqueue(deviceId);
            RequestUpdate();
        }

        void IMMNotificationClient.OnDefaultDeviceChanged(DataFlow flow, Role role, string deviceId)
        {
            if (flow == DataFlow.Render)
            {
                RequestUpdate();
            }
        }

        void IMMNotificationClient.OnPropertyValueChanged(string deviceId, PropertyKey key)
        {
            if (AudioDevice.IsNameKey(key))
            {
                RequestUpdate();
            }
        }

        /// <summary>One update runs at a time; the requests that arrive meanwhile are answered by one more.</summary>
        private void RequestUpdate()
        {
            if (Interlocked.Increment(ref _pendingUpdates) > 1)
            {
                return;
            }
            Task.Run(() =>
            {
                int answered;
                do
                {
                    answered = Volatile.Read(ref _pendingUpdates);
                    try
                    {
                        Update();
                    }
                    catch (COMException)
                    {
                        // The devices are changing right now: Windows will announce it again.
                    }
                }
                while (Interlocked.CompareExchange(ref _pendingUpdates, 0, answered) != answered);
            });
        }

        private void Update()
        {
            lock (_known)
            {
                var removed = new List<AudioDevice>();
                var added = new List<AudioDevice>();
                while (_interruptedDevices.TryDequeue(out string id))
                {
                    Forget(id, removed);
                }

                Dictionary<string, IMMDevice> active = ListActiveDevices();
                _activeIds = new HashSet<string>(active.Keys);
                foreach (string id in _known.Keys.Where(id => !active.ContainsKey(id)).ToList())
                {
                    Forget(id, removed);
                }
                foreach (KeyValuePair<string, IMMDevice> entry in active)
                {
                    try
                    {
                        if (_known.TryGetValue(entry.Key, out AudioDevice device))
                        {
                            device.ReadNames();
                        }
                        else
                        {
                            device = new AudioDevice(entry.Value, id => _activeIds.Contains(id), _dispatcher);
                            _known.Add(entry.Key, device);
                            added.Add(device);
                        }
                    }
                    catch (Exception)
                    {
                        // The device was unplugged in the meantime, or its driver does not answer.
                    }
                }

                string defaultId = ReadDefaultId();
                _dispatcher.Invoke(() => Apply(added, removed, defaultId));
                removed.ForEach(device => device.Dispose());
            }
        }

        private void Forget(string id, List<AudioDevice> removed)
        {
            if (_known.TryGetValue(id, out AudioDevice device))
            {
                _known.Remove(id);
                removed.Add(device);
            }
        }

        private Dictionary<string, IMMDevice> ListActiveDevices()
        {
            IMMDeviceCollection devices = _enumerator.EnumAudioEndpoints(DataFlow.Render, DeviceState.Active);
            var result = new Dictionary<string, IMMDevice>();
            uint count = devices.GetCount();
            for (uint i = 0; i < count; i++)
            {
                IMMDevice device = devices.Item(i);
                result[device.GetId()] = device;
            }
            return result;
        }

        private string ReadDefaultId()
        {
            try
            {
                return _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia).GetId();
            }
            catch (COMException)
            {
                // There is no playback device.
                return null;
            }
        }

        private void Apply(List<AudioDevice> added, List<AudioDevice> removed, string defaultId)
        {
            removed.ForEach(device => Devices.Remove(device));
            added.ForEach(device => Devices.InsertSorted(device, AudioDevice.CompareByName));
            foreach (AudioDevice device in Devices)
            {
                device.ChooseShortName(Devices);
                device.IsDefault = device.Id == defaultId;
            }

            AudioDevice newDefault = Devices.FirstOrDefault(device => device.IsDefault);
            if (newDefault != Default)
            {
                if (Default != null)
                {
                    Default.PropertyChanged -= OnDefaultDeviceChanged;
                }
                Default = newDefault;
                if (Default != null)
                {
                    Default.PropertyChanged += OnDefaultDeviceChanged;
                }
                DefaultChanged?.Invoke();
            }
            DevicesChanged?.Invoke();
        }

        private void OnDefaultDeviceChanged(object sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(AudioDevice.Volume):
                case nameof(AudioDevice.IsMuted):
                case nameof(AudioDevice.ShortName):
                    DefaultChanged?.Invoke();
                    break;
            }
        }
    }
}
