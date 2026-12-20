#!/usr/bin/env bash
# Nizal emulator smoke test - runs inside GitHub Actions with the emulator booted.
#
#
# v1 scope (honest): install, launch, main menu screenshot, tap Versus,
# match-settings screenshot, tap Confirm, input-select screenshot,
# back, logcat, crash check. Deeper match flow gets added after we see
# the first screenshots and confirm the tap coordinates on the emulator.
#
# Tap coordinates are fractions of the 1280x720 design viewport, taken from
# Scenes/MainMenu.tscn:
#   Versus button: menu column x 128..628, third button, centre ~(378, 361)
#   Confirm button: centre ~(550, 658)

set -uo pipefail

APK="${APK:-build/nizal-x86_64.apk}"
PKG="${PACKAGE_ID:-com.bilalabdelnasser.nizal}"
OUT="smoke-results"
mkdir -p "$OUT"

shot() {
  adb exec-out screencap -p > "$OUT/$1.png" || echo "screenshot $1 failed"
  echo "screenshot: $OUT/$1.png"
}

# tap_frac <x_fraction> <y_fraction>  (of current display size)
tap_frac() {
  local size w h x y
  size=$(adb shell wm size | sed -n 's/.*: \([0-9]*\)x\([0-9]*\).*/\1 \2/p' | tail -1)
  w=${size% *}; h=${size#* }
  # The game is landscape; if the display reports portrait, swap axes.
  if [ "$h" -gt "$w" ]; then local t=$w; w=$h; h=$t; fi
  x=$(awk -v w="$w" -v f="$1" 'BEGIN{printf "%d", w*f}')
  y=$(awk -v h="$h" -v f="$2" 'BEGIN{printf "%d", h*f}')
  echo "tap ($1, $2) -> ($x, $y) on ${w}x${h}"
  adb shell input tap "$x" "$y"
}

echo "== device =="
adb devices
adb shell getprop ro.build.version.release
adb shell wm size

echo "== install =="
adb install -r "$APK" | tee "$OUT/install.log"

echo "== launch =="
# Pre-confirm the immersive full-screen hint, otherwise its "Got it"
# dialog covers the game and eats every tap (seen in run #1).
adb shell settings put secure immersive_mode_confirmations confirmed || true
adb logcat -c
adb shell monkey -p "$PKG" -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1
sleep 15
shot 01-launch
# Dismiss the full-screen hint if it still appeared ("Got it" button).
tap_frac 0.640 0.480
sleep 3
shot 01b-after-hint

echo "== main menu =="
sleep 5
shot 02-main-menu

echo "== tap Versus =="
tap_frac 0.295 0.500
sleep 4
shot 03-match-settings

echo "== tap Confirm =="
tap_frac 0.430 0.914
sleep 4
shot 04-input-select

echo "== crash / liveness check (before back, which exits the game) =="
PID=$(adb shell pidof "$PKG" | tr -d '\r')
echo "pid: ${PID:-<not running>}" | tee "$OUT/liveness.txt"
adb logcat -d > "$OUT/logcat-full.txt"
grep -i -E "FATAL EXCEPTION|AndroidRuntime|godot.*error|SCRIPT ERROR" "$OUT/logcat-full.txt" \
  > "$OUT/logcat-errors.txt" || echo "no matching error lines" > "$OUT/logcat-errors.txt"
cat "$OUT/logcat-errors.txt"

echo "== back =="
adb shell input keyevent 4
sleep 3
shot 05-after-back

if [ -z "${PID:-}" ]; then
  echo "FAIL: game process is not running at the end of the smoke test"
  exit 1
fi
echo "OK: game still running, screenshots in $OUT/"
