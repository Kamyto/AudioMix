using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AudioMix.Audio
{
    /// <summary>Keeps the moving level bars up to date, only while and where they can be seen.</summary>
    internal sealed class PeakMeters
    {
        private static readonly TimeSpan s_interval = TimeSpan.FromMilliseconds(50);

        private readonly Func<IEnumerable<AudioDevice>> _visibleDevices;
        private bool _isRunning;
        private bool _isStopping;

        public PeakMeters(Func<IEnumerable<AudioDevice>> visibleDevices)
        {
            _visibleDevices = visibleDevices;
        }

        public async void Start()
        {
            _isStopping = false;
            if (_isRunning)
            {
                return;
            }
            _isRunning = true;
            try
            {
                while (!_isStopping)
                {
                    Task pause = Task.Delay(s_interval);
                    await UpdateAsync(_visibleDevices().ToList());
                    await pause;
                }
            }
            finally
            {
                _isRunning = false;
            }
        }

        public void Stop() => _isStopping = true;

        private static async Task UpdateAsync(List<AudioDevice> devices)
        {
            List<LiveStream> streams = devices.SelectMany(device => device.Streams).ToList();
            await Task.Run(() => streams.ForEach(stream => stream.ReadPeaks()));
            foreach (AudioDevice device in devices)
            {
                device.AnnouncePeaks();
                foreach (AudioApp app in device.Apps)
                {
                    app.AnnouncePeaks();
                }
            }
        }
    }
}
