# Security and privacy

Use the latest release on a trusted private LAN. Keep UDP 54321 off the public internet. The purifier token authorizes local control. Windows DPAPI protects a saved connection at rest for the current user. Software running as that same user may still be able to access it.

## Verify a download

The Windows executable is not digitally signed, so Windows may show an unknown publisher. Download it from the [project releases](https://github.com/ElectusANK/Purifier4Controller/releases) and keep Windows security protections enabled.

To check file integrity, run this command in the download folder and compare the result with the SHA-256 in the release notes for that version.

```powershell
Get-FileHash .\Purifier4Controller-v1.0.1.exe -Algorithm SHA256
```

If the values differ, do not run the file. You can also [build from source](README.md#build-from-source).

## Report a vulnerability

Use **Security → Report a vulnerability** on the [GitHub repository](https://github.com/ElectusANK/Purifier4Controller/security). If private reporting is unavailable, open a public issue asking only for a private reporting channel. Do not publish sensitive details.

Include the version, impact, expected behavior and a minimal reproduction using dummy data. Never send real tokens, passwords, cloud cookies, login QR codes, IP or MAC addresses, device IDs, Wi-Fi names, connection files, screenshots of the token utility or raw logs.

## If you exposed a secret

Remove public copies promptly. A deletion commit alone leaves history and caches. Treat a disclosed token as compromised. Follow Xiaomi's current instructions for revoking access or re-pairing, then confirm the old token is invalid. Forgetting a saved token only removes the local copy. Review Xiaomi account sessions if sign-in details were exposed.
