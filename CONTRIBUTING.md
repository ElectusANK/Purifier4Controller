# Contributing

Issues and pull requests are welcome in English or Turkish. Describe the problem, what you tested and what still needs a device check. [Report security issues privately](SECURITY.md#report-a-vulnerability).

## Before submitting

- Run `.\build.cmd test` in the project folder on Windows 11. The offline tests use a temporary folder for profile migration.
- Check the diff for local data, credentials, logs and binaries.
- For translations, follow the language order in `src/Lang.cs`, fill every column in `src/Strings.txt` and check both layouts.

Contributions use the [MIT license](LICENSE). The Windows workflow builds and tests the app.

## Manual release checks

Record the purifier’s settings before testing and restore them afterward.

- Try first launch, tray actions and clicking outside the panel. Check both layouts, light and dark themes and display scaling.
- Check power, Auto, all three levels and ♡. Verify the saved speed stays unchanged. Select the active mode again and compare with Xiaomi Home.
- Toggle negative ions from the phone and refresh the panel. Compare readings and test °C and °F.
- Open Settings from the gear and tray during refresh. Check that all three readings arrive and returning to the panel works.
- Test a four-digit taskbar margin, restart, then change resolution and scaling. Test taskbar auto-hide, Show Desktop and full-screen apps. Turning off the indicator should stop its timer.
- Use a temporary Windows profile to test startup, forgetting the token and uninstalling.
