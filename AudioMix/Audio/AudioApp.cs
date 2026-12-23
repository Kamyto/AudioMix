using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using AudioMix.Shell;

namespace AudioMix.Audio
{
    /// <summary>One row under a device: all the sessions of the same app, with a single slider.</summary>
    internal sealed class AudioApp : VolumeStream
    {
        private readonly List<AudioSession> _sessions = new List<AudioSession>();

        public AudioApp(AudioSession session)
        {
            Identity = session.App;
            Add(session);
        }

        public AppIdentity Identity { get; }

        public IReadOnlyList<AudioSession> Sessions => _sessions;

        public string DisplayName => _sessions[0].DisplayName;

        public string IconPath => _sessions[0].IconPath;

        /// <summary>Shown in place of an icon that cannot be loaded.</summary>
        public char Initial => (DisplayName ?? "").ToUpperInvariant().FirstOrDefault(char.IsLetterOrDigit) is char c && c != 0 ? c : '?';

        public override float Level
        {
            get => _sessions[0].Level;
            set => _sessions.ForEach(session => session.Level = value);
        }

        public override bool IsMuted
        {
            get => _sessions[0].IsMuted;
            set => _sessions.ForEach(session => session.IsMuted = value);
        }

        public override float PeakLeft => _sessions.Max(session => session.PeakLeft);

        public override float PeakRight => _sessions.Max(session => session.PeakRight);

        public void Add(AudioSession session)
        {
            _sessions.Add(session);
            session.PropertyChanged += OnSessionChanged;
            // A muted app stays silent when it opens another session.
            session.IsMuted |= IsMuted;
        }

        /// <summary>Returns false when it was the last session, and so the whole row has to go.</summary>
        public bool Remove(AudioSession session)
        {
            session.PropertyChanged -= OnSessionChanged;
            if (_sessions.Count == 1)
            {
                return false;
            }
            _sessions.Remove(session);
            Raise(nameof(DisplayName));
            Raise(nameof(Volume));
            Raise(nameof(IsMuted));
            return true;
        }

        private void OnSessionChanged(object sender, PropertyChangedEventArgs e) => Raise(e.PropertyName);

        // The name that screen readers give to the row.
        public override string ToString() => Strings.Describe(DisplayName, Volume, IsMuted);

        public static int CompareByExeName(AudioApp one, AudioApp two) =>
            string.CompareOrdinal(one.Identity.ExeName, two.Identity.ExeName);
    }
}
