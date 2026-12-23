using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace AudioMix.Audio
{
    /// <summary>
    /// A stream that exists in Windows. It keeps a copy of the volume for the UI thread. When Windows announces a
    /// change the copy is read again, rather than taken from the announcement: announcements arrive late and
    /// would make a slider jump back while it is being dragged.
    /// </summary>
    internal abstract class LiveStream : VolumeStream
    {
        private readonly Dispatcher _dispatcher;
        private IAudioMeterInformation _meter;
        private float[] _peaks = new float[2];
        private float _level;
        private bool _isMuted;
        private int _isRefreshQueued;

        protected LiveStream(Dispatcher dispatcher)
        {
            _dispatcher = dispatcher;
        }

        public override float Level
        {
            get => _level;
            set
            {
                value = Math.Max(0, Math.Min(1, value));
                if (value == _level)
                {
                    return;
                }
                _level = value;
                IfAlive(() => WriteLevel(value));
                Raise(nameof(Volume));
                IsMuted = Volume == 0;
            }
        }

        public override bool IsMuted
        {
            get => _isMuted;
            set
            {
                if (value == _isMuted)
                {
                    return;
                }
                _isMuted = value;
                IfAlive(() => WriteMute(value));
                Raise();
            }
        }

        public override float PeakLeft => _peaks[0];

        public override float PeakRight => _peaks.Length > 1 ? _peaks[1] : _peaks[0];

        protected abstract float ReadLevel();

        protected abstract void WriteLevel(float level);

        protected abstract bool ReadMute();

        protected abstract void WriteMute(bool isMuted);

        /// <summary>Reads the first values. To be called once, before the UI sees the stream.</summary>
        protected void Load(IAudioMeterInformation meter)
        {
            _meter = meter;
            _level = ReadLevel();
            _isMuted = ReadMute();
        }

        /// <summary>Called on any thread when Windows announces a change.</summary>
        protected void OnChangedInWindows()
        {
            if (Interlocked.Exchange(ref _isRefreshQueued, 1) == 0)
            {
                OnUIThread(Refresh);
            }
        }

        protected void OnUIThread(Action action) => _dispatcher.BeginInvoke(action);

        private void Refresh()
        {
            Volatile.Write(ref _isRefreshQueued, 0);
            IfAlive(() =>
            {
                float level = ReadLevel();
                bool isMuted = ReadMute();
                if (level != _level)
                {
                    _level = level;
                    Raise(nameof(Volume));
                }
                Set(ref _isMuted, isMuted, nameof(IsMuted));
            });
        }

        /// <summary>Called on a background thread.</summary>
        public void ReadPeaks()
        {
            IfAlive(() =>
            {
                uint count = _meter.GetMeteringChannelCount();
                float[] peaks = new float[Math.Max(1, count)];
                if (count > 0)
                {
                    _meter.GetChannelsPeakValues(count, peaks);
                }
                _peaks = peaks;
            });
        }

        /// <summary>Calls Windows, ignoring the failure of a device that has just been unplugged.</summary>
        protected static void IfAlive(Action call)
        {
            try
            {
                call();
            }
            catch (COMException)
            {
            }
        }
    }
}
