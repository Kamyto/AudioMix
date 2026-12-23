using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using AudioMix.Audio;
using AudioMix.Shell;

namespace AudioMix.UI
{
    /// <summary>What the tray icon shows and what it does.</summary>
    internal sealed class Tray : IDisposable
    {
        private const int WheelStep = 2;
        private const int LongestTooltip = 63;

        // After a change of theme or of screen the taskbar takes a few seconds to settle.
        private const int ChecksAfterChange = 10;
        private static readonly TimeSpan s_checkInterval = TimeSpan.FromMilliseconds(500);

        private readonly TrayIcon _icon;
        private readonly Mixer _mixer;
        private readonly Settings _settings;
        private readonly GlobalHotkey _hotkey;
        private readonly DispatcherTimer _checkTimer = new DispatcherTimer { Interval = s_checkInterval };
        private string _shownPicture;
        private int _checksLeft;
        private HotkeyWindow _hotkeyWindow;

        public Tray(TrayIcon icon, Mixer mixer, Settings settings, GlobalHotkey hotkey)
        {
            _icon = icon;
            _mixer = mixer;
            _settings = settings;
            _hotkey = hotkey;

            _mixer.DefaultChanged += Update;
            _icon.MiddleClicked += () => _mixer.Default?.ToggleMute.Execute(null);
            _icon.Scrolled += OnScrolled;
            _icon.MenuRequested += position => _icon.ShowMenu(CreateMenu, position, Theme.IsLight);
            _icon.PointerMoved += UpdatePicture;
            _icon.TaskbarRestarted += () =>
            {
                _icon.Update();
                UpdateForAWhile();
            };
            _checkTimer.Tick += (_, __) => Check();
        }

        public void Show()
        {
            Update();
            _icon.Show();
        }

        public void Dispose() => _icon.Dispose();

        /// <summary>After a change of theme or of screen.</summary>
        public void UpdateForAWhile()
        {
            _checksLeft = ChecksAfterChange;
            _checkTimer.Start();
            UpdatePicture();
        }

        private void Check()
        {
            if (--_checksLeft <= 0)
            {
                _checkTimer.Stop();
                _icon.Update();
            }
            UpdatePicture();
        }

        private void Update()
        {
            UpdatePicture();
            _icon.SetTooltip(DescribeDefault());
        }

        private string DescribeDefault()
        {
            AudioDevice device = _mixer.Default;
            if (device == null)
            {
                return Strings.NoDevicesInTray;
            }
            string volume = device.IsMuted ? Strings.Muted : $"{device.Volume}%";
            string text = $"{Strings.AppName}: {volume} - {device.ShortName}";
            return text.Length > LongestTooltip ? text.Substring(0, LongestTooltip) : text;
        }

        private void UpdatePicture()
        {
            Color? contrastColor = !SystemParameters.HighContrast ? (Color?)null
                : _icon.IsPointerOver ? SystemColors.HighlightTextColor : SystemColors.WindowTextColor;
            TrayShape shape = ChooseShape();
            bool isLight = Theme.IsLight;
            uint dpi = Taskbar.Dpi;
            string picture = $"{shape} {isLight} {contrastColor} {dpi}";
            if (picture != _shownPicture)
            {
                _shownPicture = picture;
                _icon.SetPicture(TrayPicture.Create(shape, isLight, contrastColor, dpi));
            }
        }

        private TrayShape ChooseShape()
        {
            AudioDevice device = _mixer.Default;
            return device == null || device.IsMuted ? TrayShape.Muted
                : device.Level > 0.33f ? TrayShape.TwoWaves
                : device.Level > 0 ? TrayShape.OneWave
                : TrayShape.NoWaves;
        }

        private void OnScrolled(int delta)
        {
            if (_mixer.Default != null && _settings.UseScrollWheelInTray)
            {
                _mixer.Default.Volume += Math.Sign(delta) * WheelStep;
            }
        }

        private IReadOnlyList<TrayMenuItem> CreateMenu()
        {
            List<TrayMenuItem> items = _mixer.Devices
                .Select(device => new TrayMenuItem(device.ShortName, () => device.MakeDefault.Execute(null), device.IsDefault))
                .ToList();
            if (items.Count == 0)
            {
                items.Add(new TrayMenuItem(Strings.NoDevicesInMenu, null));
            }
            items.Add(TrayMenuItem.Separator);
            items.Add(new TrayMenuItem(Strings.Settings, SoundSettings.Open));
            // After the tab goes the text that Windows aligns to the right.
            string shortcut = _hotkey.IsActive ? $"\t{_hotkey.Current}" : "";
            items.Add(new TrayMenuItem($"{Strings.HotkeyTitle}…{shortcut}", ShowHotkeyWindow));
            items.Add(new TrayMenuItem(Strings.Exit, Application.Current.Shutdown));
            return items;
        }

        private void ShowHotkeyWindow()
        {
            if (_hotkeyWindow == null)
            {
                _hotkeyWindow = new HotkeyWindow(_hotkey);
                _hotkeyWindow.Closed += (_, __) => _hotkeyWindow = null;
                _hotkeyWindow.Show();
            }
            _hotkeyWindow.Activate();
        }
    }
}
