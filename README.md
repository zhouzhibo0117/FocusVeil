# FocusVeil

English · [简体中文](README.zh-CN.md)

A window dimmer for Windows.

## Features

- Highlight the active window or all windows of the active app.
- Adjustable dimming, multiple displays and fullscreen pause.
- System tray controls and global shortcuts.
- English and Simplified Chinese; light, dark and system themes.

## Usage

Requires Windows 10 or 11 with .NET Framework 4.8.

Extract the portable ZIP and run `FocusVeil.exe`. Keep `FocusVeil.exe.config` alongside it.

Click the tray icon to open settings, or right-click for controls. Closing settings keeps the app running in the tray.

| Shortcut | Action |
| --- | --- |
| `Ctrl + Alt + D` | Enable / pause |
| `Ctrl + Alt + ↑` | Increase dimming by 5% |
| `Ctrl + Alt + ↓` | Decrease dimming by 5% |

Settings are stored in `%LOCALAPPDATA%\FocusVeil\`.

## Build

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build.ps1
```

Output: `dist/FocusVeil.exe`. See [CONTRIBUTING.md](CONTRIBUTING.md) for tests and packaging.

## License

[MIT](LICENSE)
