# Third-party software

Checked on 2026-12-31. Re-check before any public release.

## What the download contains

| Part | Licence | How it is used |
| --- | --- | --- |
| [UxPlay](https://github.com/FDH2/UxPlay) | GPL-3.0 | Compiled unmodified by our GitHub workflow and run as a separate process (`engine/bin/uxplay.exe`). The exact source commit is in `.github/workflows/build.yml` and in `engine/ENGINE-SOURCE.txt`. It is the 1.74 development version, because built-in discovery (no Apple Bonjour) is not in a tagged release yet. |
| GStreamer 1.28 and the plugins UxPlay needs (from base, good, bad, libav) | LGPL-2.1-or-later | Unmodified MSYS2 builds, in `engine/bin` and `engine/lib/gstreamer-1.0`. Only 23 plugins are included, chosen in `scripts/bundle-engine.sh`. |
| FFmpeg (behind gst-libav) and its codec libraries, e.g. x264, x265 | GPL (MSYS2 builds FFmpeg with GPL parts) | Unmodified MSYS2 builds. Compatible with this project being GPLv3. |
| Other MSYS2 libraries (glib, OpenSSL, libplist, cairo, pango and more; 96 packages in total) | Mostly LGPL, MIT, BSD, Apache-2.0 | Unmodified MSYS2 builds. |
| .NET runtime and WPF | MIT | Inside `MacToPcCast.exe`. |
| xunit, Microsoft.NET.Test.Sdk | Apache-2.0 / MIT | Tests only. Not shipped. |

Every download lists the exact packages and versions in `engine/PACKAGES.txt`
and carries their licence files in `engine/licenses/`. Source for each MSYS2
package is published by MSYS2 at <https://packages.msys2.org> and
<https://github.com/msys2/MINGW-packages>.

What was checked: the package list contains no fdk-aac (the usual
GPL-incompatible codec) and nothing from Apple. This is a careful reading, not
a legal review. Do one before promoting the app widely.

## Not used

| Part | Why |
| --- | --- |
| [uxplay-windows](https://github.com/leapbtw/uxplay-windows) (GPL-3.0 per its `docs/LICENSE.rtf`) | Since v2.0 it has no separate `uxplay.exe`. Nothing is taken from it; its element list was a reference for which GStreamer plugins UxPlay needs. |
| Apple Bonjour SDK / Bonjour Print Services, mDNSResponder | Not needed: this UxPlay version has its own discovery code. |

## Names and logos

"AirPlay", "Mac" and "Bonjour" are Apple trademarks. This project is not made
or approved by Apple and uses no Apple logos.
