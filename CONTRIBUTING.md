# Contributing

Start with a focused issue or pull request describing the user-visible problem. Use English or Turkish. For a security issue follow [SECURITY.md](SECURITY.md).

1. On Windows 11, run `.\build.cmd test` from the repository root. The offline checks use a temporary folder for migration tests. They never contact a purifier or change your saved connection.
2. Keep local data, logs, binaries and device-specific values out of commits. Review the staged diff, including screenshots and metadata.
3. For language changes, keep the language order in `src/Lang.cs` and one non-empty column per language in `src/Strings.txt`. Check the panel in both layouts.
4. Explain what you tested and what still needs hardware verification. Contributions are accepted under the [MIT license](LICENSE).

## Manual release checks

Use your own supported device. Keep a record of its original settings and restore them after the test.

- Check first launch, tray actions, closing on outside click, both layouts and light/dark themes at common scaling levels.
- Check power, Auto, each fan level and the heart. Verify that selecting the heart leaves the saved manual speed intact. Repeat the active mode and compare the final state with Xiaomi Home.
- Toggle negative ions, refresh after changing the setting on the phone, and compare sensor readings. Check °C and °F.
- Check the taskbar with auto-hide, Show Desktop and a full-screen window. Check that disabling the option stops the temperature timer.
- Use a disposable Windows profile to check startup, forgetting credentials and uninstall. Do not run uninstall against a profile containing settings you need.

The Windows workflow builds and tests only. It does not create releases or contact a device.
