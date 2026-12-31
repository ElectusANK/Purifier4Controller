# Connect your purifier

[Back to the project](../README.md) · [Türkçe kurulum](README.tr.md)

Use only a device you own or are authorized to administer. Treat its token as a password. If you already have the miIO token, skip the optional tool.

## 1. Find the right device

In Xiaomi Home, open your **Xiaomi Smart Air Purifier 4** and select **⋯ → More device information → Device network**. Labels vary by app version. Note the local IPv4 address privately. Your router's connected devices list can also show it.

Your computer and purifier must be connected to the same local network. Both Ethernet and Wi-Fi connections are supported. No port forwarding is required.

## 2. Obtain a token if needed

[Piotr Machowski's Xiaomi Cloud Tokens Extractor](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor) is an independent tool. It signs into Xiaomi Cloud and can display sensitive data for **all devices** on the account. Review the original project and decide whether you trust it. Do this in private, without screen sharing or recording. Never use a token collection website.

1. On Windows, use the author's [Releases page](https://github.com/PiotrMachowski/Xiaomi-cloud-tokens-extractor/releases/latest) and check the instructions for that version. The Windows asset is `token_extractor.exe`.
2. Run the tool locally. At the login method prompt, select `q` for QR login and press Enter. Scan only the QR code from the session you just started. Check the Xiaomi sign-in request on your phone. Cancel if anything is unfamiliar or unexpected.
3. At the server prompt, enter the known region if available. In the documented CLI, leaving this blank checks available servers. This lists cloud records for the signed-in account. It does not scan nearby Wi-Fi devices.
4. Locate **MODEL** `zhimi.airp.mb5`. Compare its name and **IP** with Xiaomi Home. With multiple matching devices or regions, compare the **ID** privately with the device ID in Xiaomi Home. If unsure, stop. Do not try random entries.
5. Use only the matching **TOKEN** value (32 hexadecimal characters). The ID, MAC, BLE key and Xiaomi password are different. Paste the token directly into the controller. Close the tool. Clear any copied value from the clipboard, including pinned or synced history if used. Avoid cloud clipboard sync and third-party clipboard managers during setup.

If sign-in or retrieval fails, consult the author's current documentation. Never send anyone a QR code, a screenshot of the results or the token.

## 3. Connect locally

Enter the IP and token under **Device connection**. Choose whether to save the connection, then select **Connect**. The app checks the model before property requests. Saving happens after successful validation. Turn on the purifier to see sensor readings.

- **Timeout** — Check whether Xiaomi Home can reach the purifier, wait for Wi-Fi to stabilize, confirm the current IP and try **Refresh**. Check whether the router isolates guest devices.
- **Wrong device or invalid token** — Check the exact model and account record again. Pairing changes can invalidate a token. Do not reset a working device just to diagnose a timeout.
- **Different values** — The panel shows reported sensor values. The purifier display and app can refresh or round differently.
- **Moving the EXE** — Exit any older copy first. If startup is enabled, switch it off and on after moving to refresh the path.

## 4. Manage local data

The app stores its files in `%LOCALAPPDATA%\Purifier4Controller`. If you used an earlier build, close it before starting this one. Your saved connection and taskbar position carry over automatically for the same Windows account.

| File | Contents |
| --- | --- |
| `connection.dat` | Optional saved IP and token, protected with DPAPI for this Windows account |
| `appearance.ini` | Language, layout and unit preferences |
| `taskbar.ini` | Left margin for the optional temperature display. Turning the display off removes this file. |
| `session.log` | Current session diagnostics in English, replaced at the next launch. Temperature is logged in °C. |

**Device connection → Forget saved token** removes the saved IP and token from this PC. It does not change the token on your purifier.

**Start with Windows** controls the `Purifier4Controller` value in `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Turning it off removes the value. **Settings → Session log** lets you save a separate text copy. Review it locally before sharing even a small excerpt.

**Settings → Uninstall app** asks for confirmation. It removes the startup entry and known app data. A one-time Windows PowerShell helper waits for the app to exit, checks the executable's SHA-256 hash and removes the matching executable. Unrelated files, exported logs, other EXE copies and settings on the purifier remain. If system policy blocks removal, exit and remove the remaining app files manually. Keep security controls enabled.
