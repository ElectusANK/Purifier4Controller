# Security and privacy

Purifier 4 Controller communicates directly with your purifier on the local network over UDP 54321. No port forwarding is needed.

The device token allows local control. Keep tokens, login QR codes and token extractor output private. The extractor signs in to Xiaomi Cloud and may list other devices on your account.

If you save a connection, Windows DPAPI encrypts it for your account. Other software running under that account may still access it. [Manage saved data](docs/SETUP.md#4-manage-local-data).

## Verify a download

The [release executable](https://github.com/ElectusANK/Purifier4Controller/releases) is unsigned, so Windows may show an unknown publisher. Run this command in PowerShell from the download folder to verify the file.

```powershell
Get-FileHash .\Purifier4Controller-v1.0.2.exe -Algorithm SHA256
```

Compare the result with the SHA-256 in the release notes for that version. If they differ, discard the file and download it again or [build from source](README.md#build-from-source).

## Report a vulnerability

Select **Report a vulnerability** under [Security](https://github.com/ElectusANK/Purifier4Controller/security). If unavailable, open an issue asking for a private contact channel and save the details for that channel.

Include the version, impact and steps to reproduce with sample data.

## If you exposed a secret

Remove public copies, including any in commit history. Follow Xiaomi’s instructions to revoke access or pair the device again, then confirm the old token no longer works. **Forget saved token** deletes only the local copy. If login details were exposed, review your Xiaomi account sessions.
