# Mac to PC Cast (working name)

A Windows 10/11 app that lets you mirror a Mac's screen to a PC over Wi-Fi.
It is a simple window over the open-source [UxPlay](https://github.com/FDH2/UxPlay)
engine. The app is Windows-only; the Mac uses its built-in Screen Mirroring.

Not made or approved by Apple.

## Status

- Start/Stop button, live status, and the PC name shown on the Mac.
- The UxPlay engine is included. GitHub builds it from the unmodified UxPlay
  source and packs it into the `engine` folder next to the app.
- Not done yet: connection check, more settings, an installer.

## Layout

| Folder | What it is |
| --- | --- |
| `src/MacToPcCast.Core` | Starts/stops the engine, builds its options, reads its output. No Windows-only code. |
| `src/MacToPcCast.App` | The WPF window. Windows only. |
| `tests/MacToPcCast.Core.Tests` | Unit tests for the core. Run on Windows and macOS. |
| `scripts/` | Packs the engine with the files it needs, and tests that pack on its own. |
| `.github/workflows/build.yml` | Builds the engine and the app on Windows, tests both, and uploads the result. |

## Run the tests

```bash
dotnet test tests/MacToPcCast.Core.Tests
```

## Licence

GPL-3.0-or-later, because the engine is GPLv3. See `THIRD_PARTY.md`.
