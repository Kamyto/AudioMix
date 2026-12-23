using System;
using System.Windows.Input;

namespace AudioMix.Audio
{
    /// <summary>Anything with a slider: a device, or an app that is playing.</summary>
    internal abstract class VolumeStream : Observable
    {
        protected VolumeStream()
        {
            ToggleMute = new Command(() => IsMuted = !IsMuted);
        }

        /// <summary>From 0 to 1, as Windows counts it.</summary>
        public abstract float Level { get; set; }

        public abstract bool IsMuted { get; set; }

        /// <summary>From 0 to 100, as the user sees it.</summary>
        public int Volume
        {
            get => ToPercent(Level);
            set => Level = value / 100f;
        }

        /// <summary>How loud the left and right channels are right now, from 0 to 1.</summary>
        public abstract float PeakLeft { get; }

        public abstract float PeakRight { get; }

        public ICommand ToggleMute { get; }

        public void AnnouncePeaks()
        {
            Raise(nameof(PeakLeft));
            Raise(nameof(PeakRight));
        }

        protected static int ToPercent(float level) => (int)Math.Round(level * 100, MidpointRounding.AwayFromZero);
    }
}
