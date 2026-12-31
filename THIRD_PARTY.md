# Third-party software

Checked on 2026-12-31. Re-check before any public release.

## Used by this project today (milestone 1)

Milestone 1 bundles nothing. The app starts a `uxplay.exe` that is already on
the PC, so nothing below is redistributed yet.

| Part | Licence | How it is used |
| --- | --- | --- |
| [UxPlay](https://github.com/FDH2/UxPlay) (v1.73.7 is the latest tag) | GPL-3.0 | Run as a separate, unmodified process. Option names and output messages were read from its source. |
| .NET runtime and WPF | MIT | Included in the self-contained app file built by GitHub Actions. |
| xunit, Microsoft.NET.Test.Sdk | Apache-2.0 / MIT | Tests only. Not shipped. |

## To settle before bundling an engine (milestone 3)

| Part | Licence found | Note |
| --- | --- | --- |
| UxPlay | GPL-3.0 | Our app must be GPLv3 with source offered. Planned. |
| [uxplay-windows](https://github.com/leapbtw/uxplay-windows) | GPL-3.0 per its `docs/LICENSE.rtf`. GitHub shows no licence file at the repo root. | Since v2.0 it is a Qt app with UxPlay compiled in as a library ([leapbtw/libuxplay](https://github.com/leapbtw/libuxplay), GPL-3.0). It no longer contains a separate `uxplay.exe`, so we can't take the engine from its current releases. Its build scripts are a useful reference. |
| GStreamer and plugins (base, good, bad, libav) | LGPL for the framework. Individual plugins and the codecs behind gst-libav (FFmpeg) vary. | List every plugin DLL we ship and its licence. Avoid GPL-incompatible or patent-encumbered extras we don't need. |
| mDNSResponder (Apple) | Apache-2.0, with parts under BSD 3-Clause | Only needed if we use Bonjour. UxPlay 1.74 and later says it has its own built-in discovery, which would avoid this. Confirm when 1.74 is tagged. |
| Bonjour SDK / Bonjour Print Services for Windows | Apple licence, not freely redistributable | Do not bundle. |
| MSYS2 / MinGW runtime DLLs | Mixed (mostly permissive, some LGPL) | List what the engine build pulls in. |

## Names and logos

"AirPlay", "Mac" and "Bonjour" are Apple trademarks. This project is not made
or approved by Apple and uses no Apple logos.
