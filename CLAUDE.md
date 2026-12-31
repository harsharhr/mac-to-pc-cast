# Mac to PC Cast (working name)

A Windows 10/11 x64 app that turns a PC into an AirPlay receiver, so the owner can
mirror a Mac to it over Wi-Fi. It is a friendly front end over the existing
UxPlay engine. We do NOT write our own AirPlay implementation.

## Version 1 scope
1. A normal window with a large Start/Stop button and a clear status:
   stopped, starting, ready, Mac connected, error.
2. Settings: PC name shown on the Mac, full screen, quality, optional PIN.
3. "Why can't my Mac see this PC?" check: engine present and running, device
   discovery (Bonjour/mDNS) working, Wi-Fi profile Private or Public,
   firewall rule present, VPN active. Each result has a plain-language fix.
4. One x64 installer.

Not in v1: accounts, telemetry, Miracast, Android, extended-display features of
our own, arm64 builds.

## Architecture
- UI: C# / WPF on a supported .NET LTS release.
- Engine: UxPlay as a separate, unmodified process. The UI starts and stops it,
  passes arguments and reads its output. This keeps upstream updates easy.
- Keep process control, argument building, output parsing and network checks in
  a library with no WPF dependency, so its unit tests also run on macOS.
- Never change firewall rules or the network profile silently. Explain first,
  then use a normal Windows admin prompt.

## Sources
- Engine: https://github.com/FDH2/UxPlay (GPLv3)
- Existing Windows packaging: https://github.com/leapbtw/uxplay-windows
Take option names and output strings from the current upstream README and source.
Do not rely on memory for them.

## Findings from the upstream check (2026-12-31)
- The app targets .NET 10 (the current LTS). The Mac has the .NET 11 SDK from
  Homebrew; tests roll forward to it.
- uxplay-windows 2.x is a Qt app with UxPlay compiled in as a library. It has
  no separate `uxplay.exe`. Only the old 1.72.1-3 release is built around one,
  and that one needs Apple's Bonjour Print Services installed.
- So milestone 3 must build `uxplay.exe` itself from UxPlay source (MSYS2 on a
  GitHub Windows runner) instead of taking it from uxplay-windows.
- UxPlay's README says 1.74+ has built-in discovery (no Bonjour). Latest tag
  is still v1.73.7.
- Done 2026-12-31: the workflow builds unmodified UxPlay master (pinned commit,
  reports itself as 1.74) with `-DNO_MARCH_NATIVE=ON`, bundles it into
  `engine/`, and proves on the runner that it starts and listens using only
  its own files. Real casting is still unconfirmed.
- Output strings the status relies on are listed in
  `src/MacToPcCast.Core/EngineOutputTracker.cs`.

## Licence
- UxPlay is GPLv3. Plan to release this project under GPLv3 with source.
- Check the licence of uxplay-windows and every bundled part (GStreamer plugins,
  mDNS/Bonjour) before redistributing. Record results in THIRD_PARTY.md.
- Don't use Apple logos or imply that Apple made or approved the app.

## Build and test
- Development is on an Apple silicon Mac. WPF can't run there.
- Build the app and installer with GitHub Actions on a Windows runner.
- Real casting can only be tested by the owner with a real Mac and Windows PC. Never
  report casting as working until he confirms it.

## Working rules
- Ask before creating a GitHub repo, pushing, or publishing a release.
- Work only inside this folder. Sibling folders are unrelated projects.
- Keep explanations short and in plain language.
