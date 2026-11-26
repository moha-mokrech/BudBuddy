# BudBuddy

Lightweight, zero-dependency Windows 11 companion app for **Apple AirPods** (and Beats audio devices), living cleanly in your system tray with a native WPF control flyout.

## Features

- **Live BLE Battery & Placement Telemetry** ([`BleAirPodsWatcher.cs`](src/Services/BleAirPodsWatcher.cs))
  - Listens for Apple Continuity `0x07` BLE Proximity Pairing packets (`0x004C`) using `Windows.Devices.Bluetooth.Advertisement.BluetoothLEAdvertisementWatcher`.
  - Displays Left earbud, Right earbud, and Charging Case battery levels, charging indicators, lid-open state, in-ear detection, and live RSSI signal strength.
  - Supports AirPods 1 / 2 / 3 / 4 / 4 ANC, AirPods Pro / Pro 2 (Lightning & USB-C), AirPods Max, and Beats models (`src/Models/AirPodsModels.cs`).
- **Dynamic System Tray Badge** ([`StartupManager.cs`](src/Services/StartupManager.cs))
  - Live tray icon displaying the lowest active earbud battery percentage or connection status ring.
  - Hover tooltip with `L / R / Case` percentages and quick right-click context menu.
- **One-Click Connect / Disconnect & Anti-HFP Stereo Lock** ([`AudioController.cs`](src/Services/AudioController.cs))
  - Connects or disconnects paired AirPods audio endpoints **without administrator privileges** via Windows Kernel Streaming (`KSPROPSETID_BtAudio` on `IKsControl`).
  - **Stereo HQ**: Sets AirPods A2DP Headphones as default playback and locks recording to your PC microphone so voice apps/browsers never force AirPods into muffled mono Hands-Free SCO mode.
  - **Call Mic**: Switches output and mic to AirPods Hands-Free when needed, plus 1-click fallback to PC speakers.
- **Core Audio Volume, Mute & L/R Balance**
  - Master volume slider, mute toggle, and Left/Right channel balance via `IAudioEndpointVolume`.
- **Media Transport & Smart Automation** ([`MediaController.cs`](src/Services/MediaController.cs))
  - Reads active media title/artist/source app via Windows SMTC (`GlobalSystemMediaTransportControlsSessionManager`) with Play/Pause, Next, and Previous controls.
  - Optional toggles for **Auto-Popup on Case Open**, **Auto-Stereo HQ on Connect**, **Auto-Pause on Ear Removal**, **Pin Window**, and **Launch at Windows Startup**.

## Quick Start & Build

No Visual Studio or NuGet restore is required—BudBuddy compiles directly using the built-in .NET Framework 4.x C# compiler (`csc.exe`) and Windows WinMetadata (`.winmd`) APIs on Windows 10/11:

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

This generates `assets\BudBuddy.ico`, compiles `BudBuddy.exe`, and builds + runs the test suite `tests\BudBuddyTests.exe`.

### CLI Arguments
- `--minimized` — Start hidden in the system tray (used automatically when "Launch BudBuddy at Windows startup" is enabled).

## Project Structure

```text
BudBuddy/
├── build.ps1                  # Self-contained build & test runner
├── docs/
│   └── PROTOCOL.md            # Apple BLE 0x07 & Windows KS/CoreAudio notes
├── src/
│   ├── Program.cs             # Single-instance mutex, tray icon, refresh loop
│   ├── Models/
│   │   └── AirPodsModels.cs   # Catalog, telemetry, audio/media snapshots, settings
│   ├── Services/
│   │   ├── BleAirPodsWatcher.cs  # WinRT BLE watcher & Continuity 0x07 parser
│   │   ├── AudioController.cs    # CoreAudio COM, IKsControl, IPolicyConfig
│   │   ├── MediaController.cs    # Windows SMTC playback controls
│   │   └── StartupManager.cs     # Startup registry toggle & dynamic tray icon
│   └── UI/
│       ├── AirPodsArtwork.cs  # WPF vector pods, case LED & battery rings
│       └── ControlWindow.cs   # Dark glassmorphic flyout UI
└── tests/
    └── BudBuddyTests.cs       # BLE packet parser & Windows hardware smoke tests
```

## Windows Limitations

- **Active Noise Cancellation (ANC) / Transparency**: Switching noise control modes from software requires Apple's proprietary AAP protocol over Bluetooth Classic L2CAP (PSM `0x1001`). Windows blocks user-mode `BTHPROTO_L2CAP` connections (`WSAENETDOWN / 10050`) without a custom kernel-mode Bluetooth profile driver, so use the AirPod stem squeeze (press & hold) to cycle ANC / Transparency.

## Roadmap Ideas

- Global keyboard shortcuts for Connect/Disconnect and Stereo/Call switching
- Multi-AirPods profile switcher if multiple Apple audio devices are paired
- Optional installer / `winget` packaging

## License

[MIT](LICENSE) © 2026 moha-mokrech
