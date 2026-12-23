using System.Linq;
using System.Windows;
using AudioMix.Shell;

namespace AudioMix.UI
{
    /// <summary>Where the user chooses the keyboard shortcut, by pressing it.</summary>
    internal partial class HotkeyWindow : Window
    {
        private const uint Enter = 0x0D;
        private const uint Escape = 0x1B;

        private readonly GlobalHotkey _hotkey;
        private KeyboardHook _keyboard;
        private Hotkey _chosen;

        public HotkeyWindow(GlobalHotkey hotkey)
        {
            _hotkey = hotkey;
            InitializeComponent();
            SaveButton.Click += (_, __) => Save();
            TurnOffButton.Click += (_, __) => Choose(Hotkey.None);
            CloseButton.Click += (_, __) => Close();
            Loaded += OnLoaded;
            Closed += (_, __) => _keyboard?.Dispose();

            Choose(_hotkey.Current);
            if (!_hotkey.IsActive && !_hotkey.Current.IsEmpty)
            {
                ShowProblem(Strings.HotkeyInUse);
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            this.RoundCorners();
            this.ShowTintedBlur();
            _keyboard = new KeyboardHook(this.Handle());
            _keyboard.Pressed += OnKeysPressed;
            _keyboard.AllReleased += () => ShowKeys(_chosen);
            Activate();
            User32.SetForegroundWindow(this.Handle());
        }

        private void OnKeysPressed(Hotkey hotkey)
        {
            bool hasNoModifiers = hotkey.Modifiers == HotkeyModifiers.None;
            if (hotkey.IsEmpty)
            {
                ShowProblem(null);
                ShowKeys(hotkey);
            }
            else if (hasNoModifiers && hotkey.Key == Escape)
            {
                Close();
            }
            else if (hasNoModifiers && hotkey.Key == Enter)
            {
                if (SaveButton.IsEnabled)
                {
                    Save();
                }
            }
            else if (hotkey.IsAllowed)
            {
                Choose(hotkey);
            }
            else
            {
                ShowKeys(hotkey);
                ShowProblem(Strings.HotkeyNeedsModifier);
            }
        }

        private void Choose(Hotkey hotkey)
        {
            _chosen = hotkey;
            bool isRetry = !_hotkey.IsActive && !hotkey.IsEmpty;
            SaveButton.IsEnabled = !hotkey.Equals(_hotkey.Current) || isRetry;
            ShowProblem(null);
            ShowKeys(hotkey);
        }

        private void Save()
        {
            if (_hotkey.TrySet(_chosen))
            {
                Close();
            }
            else
            {
                ShowProblem(Strings.HotkeyInUse);
            }
        }

        private void ShowKeys(Hotkey hotkey) => Keys.ItemsSource = hotkey.KeyNames.DefaultIfEmpty("—").ToList();

        /// <summary>The problem takes the place of the instructions. Null brings them back.</summary>
        private void ShowProblem(string problem)
        {
            Problem.Text = problem;
            Problem.Visibility = problem == null ? Visibility.Collapsed : Visibility.Visible;
            Prompt.Visibility = problem == null ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
