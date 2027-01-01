# Connect your purifier

[Back to the project](../README.md) · [Türkçe kurulum](README.tr.md)

For the **Xiaomi Smart Air Purifier 4** (`zhimi.airp.mb5`), you’ll need its local IP address and a 32-character miIO token. If you have both, [skip to step 3](#3-connect-locally).

## 1. Find the IP address

Connect your PC and purifier to the same home network. Your PC can use Ethernet or Wi-Fi.

In Xiaomi Home, open the purifier and select **⋯ → More device information → Device network**. You can also find its IPv4 address in your router’s device list.

## 2. Get your device token

You can use [Xiaomi Cloud Tokens Extractor](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor) by Piotr Machowski to find your token.

1. Download `token_extractor.exe` from the tool’s [Releases page](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest) and run it.
2. Choose `q` for QR login and press Enter. Scan the code on your PC with your phone and confirm the Xiaomi sign-in.
3. Enter your Xiaomi Home region or press Enter to check all available regions.
4. Find **MODEL** `zhimi.airp.mb5` and match its **IP** with Xiaomi Home. If you have several purifiers, compare the device **ID** too.
5. Copy the 32 hexadecimal characters from **TOKEN** into **Device token** in Purifier 4 Controller.

## 3. Connect locally

1. Open **Device connection** and fill in the IP address and token.
2. To reuse these details, select **Save encrypted for this Windows account**.
3. Select **Connect**. The app verifies the model before saving the connection.

Turn on the purifier to see all three sensor readings in the panel.

### Troubleshooting

| Symptom | What to try |
| --- | --- |
| Timeout | Check the current IP and make sure the router lets both devices communicate. Select **Refresh**. |
| Invalid token or model | Match the model and IP again. Pairing the device again can change its token. |
| Readings differ from the purifier display | The display and app may round readings or refresh at different times. |

### Occasional connection issues

The purifier may occasionally return errors such as `-4004` or `-9999`. The controller automatically attempts to recover from these errors.

If the purifier loses its Wi-Fi connection, allow around five minutes for it to reconnect, then select **Refresh**. Recovery times may vary.

If the issue persists, check whether the purifier responds in Xiaomi Home.

## 4. Manage local data

- **Device connection → Forget saved token** deletes the saved IP and token from this PC.
- **Settings → Session log** lets you save a text copy before the next launch replaces the log.
- **Settings → Uninstall app** removes the running copy, saved settings and startup entry after confirmation. Exported logs, other copies of the app and settings on the purifier stay intact.

<details>
<summary>Files and startup</summary>

Windows stores the app’s files in `%LOCALAPPDATA%\Purifier4Controller`.

| File | Contents |
| --- | --- |
| `connection.dat` | Saved IP and token, encrypted for your Windows account |
| `appearance.ini` | Language, layout and temperature unit |
| `taskbar.ini` | Indicator position, removed when you turn the indicator off |
| `session.log` | Current session in English, with temperatures in °C |

**Start with Windows** adds or removes the `Purifier4Controller` entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`.

During removal, a temporary PowerShell process waits for the app to exit, checks the EXE’s SHA-256 hash and deletes the matching file. If Windows blocks this step, close the app and delete the remaining EXE manually.

</details>
