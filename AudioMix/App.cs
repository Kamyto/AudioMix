using System;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AudioMix.Audio;
using AudioMix.Shell;
using AudioMix.UI;

namespace AudioMix
{
    /// <summary>Creates the parts of the app and connects them to each other and to the messages of Windows.</summary>
    internal sealed class App : Application
    {
        private const int WmThemeChanged = 0x031A;
        private const int WmCompositionChanged = 0x031E;
        private const int WmAccentColorChanged = 0x0320;

        // One change of theme arrives as many messages.
        private readonly DispatcherTimer _appearanceTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        private Flyout _flyout;
        private Tray _tray;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            CrashLog.Start(this);
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            // Drawing on the processor is quick enough for such a small window, and keeps the graphics driver out of memory.
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            Theme.Apply(Resources);
            TextScale.Apply(Resources);
            Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("/AudioMix;component/UI/Styles.xaml", UriKind.Relative)
            });

            var settings = new Settings();
            var messages = new MessageWindow();
            var mixer = new Mixer();
            var icon = new TrayIcon(messages);
            var hotkey = new GlobalHotkey(settings, messages);
            _flyout = new Flyout(mixer, settings, icon.Focus);
            _tray = new Tray(icon, mixer, settings, hotkey);

            messages.MessageReceived += OnMessage;
            _appearanceTimer.Tick += (_, __) => UpdateAppearance();
            Exit += (_, __) => _tray.Dispose();

            await mixer.LoadAsync();
            icon.Selected += _flyout.Toggle;
            hotkey.Pressed += _flyout.ToggleFromHotkey;
            _tray.Show();
        }

        private void OnMessage(int message, IntPtr wParam, IntPtr lParam)
        {
            switch (message)
            {
                case User32.WmDisplayChange:
                    _flyout.Close(returnFocus: false);
                    _tray.UpdateForAWhile();
                    break;
                case User32.WmSettingChange:
                case WmThemeChanged:
                case WmCompositionChanged:
                case WmAccentColorChanged:
                    _appearanceTimer.Stop();
                    _appearanceTimer.Start();
                    break;
            }
        }

        private void UpdateAppearance()
        {
            _appearanceTimer.Stop();
            Theme.Apply(Resources);
            TextScale.Apply(Resources);
            _flyout.RefreshBackdrop();
            _tray.UpdateForAWhile();
        }
    }
}
