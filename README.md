<p align="center">
  <img src="docs/icon.png" width="128" height="128" alt="AudioMix icon">
</p>

<h1 align="center">AudioMix</h1>

A small volume mixer for the Windows 11 taskbar. It sits next to the clock and gives every app its own volume slider.

AudioMix grew out of [EarTrumpet](https://github.com/File-New-Project/EarTrumpet). Version 3.0.0 is a full rewrite.

## Features

- A slider and a mute button for each playback device and for each app that is playing
- Live level bars on the sliders, and a tray icon that shows how loud the sound is
- A star button that sets the default device
- A second panel with the other devices, shown or hidden with the arrow button
- An optional keyboard shortcut that opens the mixer from any app
- Colors, text size and animations that follow the Windows settings, including contrast themes

## Tray icons

| State | Dark taskbar | Light taskbar |
|---|---|---|
| Loud sound | <img src="docs/tray-high-dark.png" width="48" height="48" alt="Two waves, dark taskbar"> | <img src="docs/tray-high-light.png" width="48" height="48" alt="Two waves, light taskbar"> |
| Quiet sound | <img src="docs/tray-low-dark.png" width="48" height="48" alt="One wave, dark taskbar"> | <img src="docs/tray-low-light.png" width="48" height="48" alt="One wave, light taskbar"> |
| No sound playing | <img src="docs/tray-silent-dark.png" width="48" height="48" alt="No waves, dark taskbar"> | <img src="docs/tray-silent-light.png" width="48" height="48" alt="No waves, light taskbar"> |
| Muted, or no playback device | <img src="docs/tray-muted-dark.png" width="48" height="48" alt="Cross, dark taskbar"> | <img src="docs/tray-muted-light.png" width="48" height="48" alt="Cross, light taskbar"> |

## Requirements

Windows 11. The interface is in English only.

## Usage

Run `AudioMix.exe`. There is nothing to install. To quit, right-click the tray icon and choose **Exit**.

| On the tray icon | Result |
|---|---|
| Left click | Open or close the mixer |
| Middle click | Mute or unmute the default device |
| Mouse wheel | Change the volume of the default device |
| Right click | Choose the default device, open the Windows sound settings, set the keyboard shortcut, or exit |

| In the mixer | Result |
|---|---|
| Click an icon | Mute or unmute that device or app |
| Drag, click or scroll on a slider | Change the volume |
| <kbd>←</kbd> <kbd>→</kbd> or <kbd>-</kbd> <kbd>+</kbd> | Change the volume of the selected row by 1 |
| <kbd>M</kbd> or <kbd>.</kbd> | Mute or unmute the selected row |
| <kbd>Esc</kbd> | Close the mixer |

## Build

You need the [.NET SDK](https://dotnet.microsoft.com/download) 8 or later. The first build also needs an internet connection, to download the .NET Framework reference assemblies from NuGet.

```
dotnet build AudioMix/AudioMix.csproj -c Release
```

The result is a single file, `AudioMix/bin/Release/AudioMix.exe`. It can be built on Linux too, but it only runs on Windows.

Exit AudioMix before starting a new build of it: only one copy runs at a time.

## Settings and logs

- Settings are stored in the registry, under `HKEY_CURRENT_USER\Software\AudioMix`.
- To stop the mouse wheel from changing the volume over the tray icon, create a string value there named `UseScrollWheelInTray` and set it to `false`.
- Unexpected errors are written to `%LocalAppData%\AudioMix\crash.txt`.

## Project structure

Everything is inside the `AudioMix` folder.

| Path | Contents |
|---|---|
| `App.cs` | Startup: creates the parts of the app and connects them |
| `Settings.cs` | The user's choices |
| `Strings.cs` | Every text the app shows |
| `Audio/` | Devices, apps that are playing, volumes and levels |
| `Shell/` | Windows integration: tray icon, menu, keyboard shortcut, app icons |
| `UI/` | Windows, colors, sizes, styles and animations |
| `Assets/` | The program icon and the system sounds icon |

## Author

Created and maintained by [Kamyto](https://github.com/Kamyto).

## License

AudioMix is distributed under the license of EarTrumpet. See [LICENSE](LICENSE), which must stay with the code.
