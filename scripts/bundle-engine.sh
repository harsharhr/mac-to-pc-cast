#!/usr/bin/env bash
# Collects uxplay.exe and everything it needs into one folder that works on a
# PC with nothing else installed. Runs in the MSYS2 UCRT64 shell on GitHub.
#
#   bundle-engine.sh <path to built uxplay.exe> <output folder>
#
# Output layout (mirrors MSYS2, which GStreamer expects):
#   bin/                      uxplay.exe, gst-inspect-1.0.exe and all DLLs
#   lib/gstreamer-1.0/        only the GStreamer plugins UxPlay uses
#   libexec/gstreamer-1.0/    gst-plugin-scanner.exe
#   licenses/                 licence files of every MSYS2 package we took files from
#   PACKAGES.txt              those packages with exact versions
set -euo pipefail

UXPLAY_EXE="$1"
OUT="$2"
PREFIX=/ucrt64
PKG_PREFIX=mingw-w64-ucrt-x86_64-

# GStreamer elements UxPlay uses on Windows for mirroring and audio.
# HLS (YouTube app video) and RTP forwarding are left out on purpose.
ELEMENTS=(
  appsrc queue filesink fakesink typefind
  avdec_aac avdec_alac audioconvert audioresample volume level
  autoaudiosink wasapisink wasapi2sink directsoundsink
  avdec_h264 avdec_h265 h264parse h265parse decodebin
  videoconvert videoscale autovideosink d3d11videosink d3d12videosink
  jpegdec imagefreeze textoverlay videoflip mp4mux aacparse
)
# Plugins needed that have no element to look up by name.
EXTRA_PLUGINS=(libgsttypefindfunctions.dll)

rm -rf "$OUT"
mkdir -p "$OUT/bin" "$OUT/lib/gstreamer-1.0" "$OUT/libexec/gstreamer-1.0" "$OUT/licenses"

SOURCES="$(mktemp)"   # original path of every MSYS2 file we copy, for the licence list

take() {  # take <source> <destination folder>
  local name
  name="$(basename "$1")"
  if [ ! -e "$2/$name" ]; then
    cp "$1" "$2/$name"
    echo "$1" >> "$SOURCES"
  fi
}

cp "$UXPLAY_EXE" "$OUT/bin/uxplay.exe"
take "$PREFIX/bin/gst-inspect-1.0.exe" "$OUT/bin"
take "$PREFIX/libexec/gstreamer-1.0/gst-plugin-scanner.exe" "$OUT/libexec/gstreamer-1.0"

echo "== Finding plugins"
for element in "${ELEMENTS[@]}"; do
  info="$(gst-inspect-1.0 "$element" 2>/dev/null || true)"
  file="$(printf '%s\n' "$info" | tr -d '\r' | sed -n 's/^ *Filename *//p' | sed -n '1p')"
  if [ -z "$file" ]; then
    echo "ERROR: GStreamer element '$element' was not found" >&2
    exit 1
  fi
  take "$(cygpath -u "$file")" "$OUT/lib/gstreamer-1.0"
done
for plugin in "${EXTRA_PLUGINS[@]}"; do
  take "$PREFIX/lib/gstreamer-1.0/$plugin" "$OUT/lib/gstreamer-1.0"
done

echo "== Finding DLLs"
DEPS="$(mktemp)"
for binary in "$OUT"/bin/*.exe "$OUT"/libexec/gstreamer-1.0/*.exe "$OUT"/lib/gstreamer-1.0/*.dll; do
  # Lines look like:   libfoo.dll => C:\msys64\ucrt64\bin\libfoo.dll (0x...)
  { ntldd -R "$binary" || true; } | tr -d '\r' \
    | sed -n 's/.*=> \(.*\) (0x[0-9a-fA-F]*)$/\1/p' >> "$DEPS"
done
sort -u "$DEPS" | cygpath -u -f - | while IFS= read -r dll; do
  case "$dll" in
    "$PREFIX"/*) take "$dll" "$OUT/bin" ;;   # Windows' own DLLs are skipped
  esac
done

echo "== Recording packages and licences"
: > "$OUT/PACKAGES.txt"
sort -u "$SOURCES" | while IFS= read -r file; do pacman -Qqo "$file"; done | sort -u | while IFS= read -r pkg; do
  pacman -Q "$pkg" >> "$OUT/PACKAGES.txt"
  short="${pkg#"$PKG_PREFIX"}"
  if [ -d "$PREFIX/share/licenses/$short" ]; then
    cp -r "$PREFIX/share/licenses/$short" "$OUT/licenses/$short"
  fi
done

echo "== Done"
echo "Plugins: $(ls "$OUT/lib/gstreamer-1.0" | wc -l)   DLLs: $(ls "$OUT/bin" | grep -c -i '\.dll$')   Packages: $(wc -l < "$OUT/PACKAGES.txt")"
du -sh "$OUT"
