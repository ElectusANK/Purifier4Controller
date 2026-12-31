# Purifier 4 Controller

Control a **Xiaomi Smart Air Purifier 4** from the Windows 11 system tray. Switch from Auto to a fan level, recall the purifier's saved manual speed or check the room temperature without reaching for your phone.

**[Download for Windows](https://github.com/ElectusANK/Purifier4Controller/releases/download/v1.0.2/Purifier4Controller-v1.0.2.exe)** · [Setup & device token](docs/SETUP.md) · [Türkçe](docs/README.tr.md) · [Releases](https://github.com/ElectusANK/Purifier4Controller/releases)

<p align="center">
  <img src="docs/images/modern-dark.png" width="32%" alt="Modern dark panel with air quality, power and fan controls">
  <img src="docs/images/minimal-light.png" width="32%" alt="Minimal light panel with temperature and humidity">
  <img src="docs/images/settings-dark.png" width="32%" alt="Settings with taskbar temperature position and units">
</p>

*Modern, Minimal and Settings with simulated readings. The panels follow the Windows color theme.*

<p align="center">
  <img src="docs/images/taskbar-temperature.png" width="97%" alt="Windows 11 taskbar mockup showing the room temperature at 20.1 °C">
</p>

*Taskbar preview. The optional indicator shows room temperature in °C or °F.*

## Get connected

This release supports the **Xiaomi Smart Air Purifier 4** (`zhimi.airp.mb5`) only.

1. Download and run `Purifier4Controller-v1.0.2.exe`. No installation is required.
2. Connect your PC and purifier to the same local network.
3. Open **Device connection**, enter the [IP address and device token](docs/SETUP.md), then select **Connect**.

Click the tray icon to open the panel. Right-click for quick controls or **Exit**.

## Controls and readings

| Control | What it does |
| --- | --- |
| Power and negative ions | Switch the purifier on or off. Adjust negative ions while it runs. |
| Auto, ♡, levels 1–3 | Choose Auto, recall the saved manual speed with ♡ or select a fan level. |
| PM2.5, temperature and humidity | The panel refreshes when you open it and every 30 seconds while open. |
| Taskbar temperature | Show room temperature in °C or °F. With the panel hidden, it checks every five minutes, even in standby if the purifier still reports temperature. |
| Settings | Choose Modern or Minimal, switch between 12 languages or start the app with Windows. |

Turn on **Settings → Temperature → Show on taskbar**. Drag the slider or type a **Left margin** and select **Save**. The range adapts to your primary display’s width and scaling. You can place the indicator just left of the system tray. It follows the primary taskbar’s auto-hide setting and hides when it detects a full-screen app.

You can open Settings while the panel refreshes. A yellow indicator means the panel is showing the last known state. Select **Refresh** to check the device again.

## Privacy and removal

The app controls your purifier directly over your local network. If you save the connection, Windows encrypts the IP address and token for your account.

[Manage saved data and uninstall](docs/SETUP.md#4-manage-local-data) · [Security](SECURITY.md)

## Build from source

Open PowerShell in the project folder on Windows 11. The build uses the .NET Framework C# compiler.

```powershell
.\build.cmd test
```

This builds `bin\Purifier4Controller-v1.0.2.exe` and runs the offline tests. Use `.\build.cmd` to build only. See [Contributing](CONTRIBUTING.md) for manual checks.

## License and credits

[MIT](LICENSE) © 2026 ElectusANK. Run `.\Purifier4Controller-v1.0.2.exe --license` to view the license offline.

Independent project, unaffiliated with Xiaomi. Thanks to Piotr Machowski for [Xiaomi Cloud Tokens Extractor](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor).
