# Mac to PC Cast (working name)

A Windows 10/11 app that lets you mirror a Mac's screen to a PC over Wi-Fi.
It is a simple window over the open-source [UxPlay](https://github.com/FDH2/UxPlay)
engine. The app is Windows-only; the Mac uses its built-in Screen Mirroring.

Not made or approved by Apple.

## Status: milestone 1

- Start/Stop button, live status, and the PC name shown on the Mac.
- You point the app at a `uxplay.exe` that is already on the PC. A bundled
  engine and an installer come in milestone 3.

## Layout

| Folder | What it is |
| --- | --- |
| `src/MacToPcCast.Core` | Starts/stops the engine, builds its options, reads its output. No Windows-only code. |
| `src/MacToPcCast.App` | The WPF window. Windows only. |
| `tests/MacToPcCast.Core.Tests` | Unit tests for the core. Run on Windows and macOS. |
| `.github/workflows/build.yml` | Builds and tests on Windows and uploads the app. |

## Run the tests

```bash
dotnet test tests/MacToPcCast.Core.Tests
```

## Licence

GPL-3.0-or-later, because the engine is GPLv3. See `THIRD_PARTY.md`.
