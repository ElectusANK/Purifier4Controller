# Purifier 4 Controller

Control a **Xiaomi Smart Air Purifier 4** from the Windows 11 system tray. Switch from Auto to a fan level, recall the purifier's saved manual speed or check the room temperature without reaching for your phone.

**[Download for Windows](https://github.com/ElectusANK/Purifier4Controller/releases/download/v1.0.1/Purifier4Controller-v1.0.1.exe)** · [Setup & device token](docs/SETUP.md) · [Türkçe](docs/README.tr.md) · [Releases](https://github.com/ElectusANK/Purifier4Controller/releases)

<p align="center">
  <img src="docs/images/modern-dark.png" width="32%" alt="Modern dark panel with air quality, power and fan controls">
  <img src="docs/images/minimal-light.png" width="32%" alt="Minimal light panel with temperature and humidity">
  <img src="docs/images/settings-dark.png" width="32%" alt="Settings with taskbar temperature position and units">
</p>

*Modern, Minimal and Settings with simulated readings. The panels follow the Windows color theme.*

## Get connected

1. Check the model. This version supports **`zhimi.airp.mb5`** only. Lite, Pro and Compact variants are outside its scope.
2. Save `Purifier4Controller-v1.0.1.exe` in a folder you can write to and run it. Windows 11 includes the required .NET Framework 4.8 or 4.8.1. No installation is needed.
3. Enter the purifier's private IPv4 address and its 32-character hexadecimal miIO device token. [Find both safely](docs/SETUP.md). Select **Connect**. Use the same local network for both devices.
4. Left-click the tray icon for the panel or right-click for quick controls and **Exit**. If the icon is hidden, check the tray overflow.

The controller talks directly to the configured device over UDP 54321 and checks its model. There is no account login, cloud relay, network scan, telemetry or update service in the controller. Getting a token with the optional third-party tool involves a separate Xiaomi account sign-in.

## Controls and readings

| Control | What happens |
| --- | --- |
| Power and negative ions | Turn the purifier on or off. While it is on, you can also switch negative ions on or off. |
| Auto, ♡, levels 1–3 | The heart recalls the manual speed stored on the purifier. It leaves the saved speed unchanged. Level 3 is a separate setting. |
| PM2.5, temperature, humidity | Opening the panel refreshes controls first and sensors next. The panel refreshes every 30 seconds while open. Readings clear when power is off. |
| Taskbar temperature | Optional. While the panel is hidden, the indicator requests temperature every five minutes. Choose °C or °F. |
| Settings | Choose Minimal or Modern, one of 12 languages, optional startup with Windows, device connection or the English session log. |

The taskbar indicator is a transparent, click-through window on the primary bottom taskbar. Windows does not reserve space for it. Adjust **Left margin** (0–800 logical pixels) and press **Save**. It follows auto-hide and hides for detected full-screen apps, with possible brief delays during transitions.

A selected mode appears immediately. If communication fails, the panel can revert to the last confirmed state. A yellow indicator means the reading may be stale. Use **Refresh** to check. The app does not automatically resend a write if the response is lost. PM2.5 colors are a visual guide, not a medical assessment.

## Privacy and removal

Saving the connection is optional. Windows DPAPI protects the saved IP and token for the current Windows user. Keep that account secure. **Device connection → Forget saved token** removes the saved connection. The [setup guide](docs/SETUP.md) lists local files, startup behavior and removal steps.

Never publish a token, login QR code, raw terminal output, configuration file or unreviewed log. See [SECURITY.md](SECURITY.md).

## Build from source

To compile on Windows 11, open PowerShell at the repository root with the .NET Framework C# compiler available. No NuGet restore is required.

```powershell
.\build.cmd test
```

This builds `bin\Purifier4Controller-v1.0.1.exe` and runs offline checks for profile migration, device responses, the embedded MIT license, localization, temperature conversion, the icon, private address boundaries and taskbar placement. Use `.\build.cmd` for the app alone. Different compilers can produce different hashes. See [Contributing](CONTRIBUTING.md) for the hardware test checklist.

## License and credits

[MIT](LICENSE) © 2026 ElectusANK. In PowerShell, run `.\Purifier4Controller-v1.0.1.exe --license` to view the license offline.

Independent project, unaffiliated with Xiaomi. Product names belong to their respective owners. Thanks to [Piotr Machowski](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor) for the optional, separately maintained token utility. It is not included here.
