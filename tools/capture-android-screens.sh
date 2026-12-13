#!/usr/bin/env bash
# Capture the runtime screens of the Android app on an emulator.
#
# The android-emulator-runner action runs each line of its "script" input
# separately with "sh -c", so the real work lives here in a normal shell
# script that the workflow calls with a single line.
#
# The reference design was captured on a 1080x2316 screen with a density of
# 420, which is a 411 DIP wide viewport.  The emulator is resized to exactly
# that so the screenshots can be compared with the reference pixel by pixel.

set -uo pipefail

SCREEN_DIR="screenshots"
LOG="${SCREEN_DIR}/emulator.log"
PKG="io.github.marcelofrau.xbvault"
APK="${1:-}"

mkdir -p "${SCREEN_DIR}"
: > "${LOG}"

# Keep the console output as well, so a failure is visible in the job log.
exec > >(tee -a "${LOG}") 2>&1

log() {
  echo "--- $* ---"
}

log "script started"
adb version || true
echo "ANDROID_SERIAL=${ANDROID_SERIAL:-unset}"

# The device shows up before the boot is finished, so wait for the package
# manager before touching anything else.
log "waiting for the device"
adb wait-for-device || true

booted=0
for _ in $(seq 1 120); do
  state="$(adb shell getprop sys.boot_completed 2>/dev/null | tr -d '\r' || true)"
  if [ "${state}" = "1" ]; then
    booted=1
    break
  fi
  sleep 3
done
log "boot_completed=${booted}"

adb shell input keyevent KEYCODE_WAKEUP || true
adb shell settings put global window_animation_scale 0 || true
adb shell settings put global transition_animation_scale 0 || true
adb shell settings put global animator_duration_scale 0 || true

log "setting the screen geometry"
adb shell wm size 1080x2316 || true
adb shell wm density 420 || true
adb shell wm size || true
adb shell wm density || true

if [ -n "${APK}" ]; then
  log "installing ${APK}"
  adb install -r -t "${APK}" || true
fi
adb shell pm list packages 2>/dev/null | grep -i xbvault || echo "the package is not installed"

log "launching the app"
adb shell monkey -p "${PKG}" -c android.intent.category.LAUNCHER 1 || true
sleep 25

capture() {
  local name="$1"
  adb exec-out screencap -p > "${SCREEN_DIR}/${name}.png" || true
  local bytes
  bytes="$(wc -c < "${SCREEN_DIR}/${name}.png" 2>/dev/null || echo 0)"
  echo "captured ${name}.png (${bytes} bytes)"
}

# The taps use the accessibility tree, so they keep working when the layout
# shifts.  The physical coordinates are the fallback.
tap_text() {
  local needle="$1"
  adb shell uiautomator dump /sdcard/ui.xml >/dev/null 2>&1 || true
  local bounds
  bounds="$(adb shell cat /sdcard/ui.xml 2>/dev/null \
    | tr '>' '\n' \
    | grep -i "text=\"${needle}\"" \
    | grep -o 'bounds="\[[0-9]*,[0-9]*\]\[[0-9]*,[0-9]*\]"' \
    | head -n 1 \
    | grep -o '[0-9]*' || true)"
  if [ -z "${bounds}" ]; then
    echo "could not find '${needle}' in the UI tree"
    return 1
  fi
  local x1 y1 x2 y2
  x1="$(echo "${bounds}" | sed -n 1p)"
  y1="$(echo "${bounds}" | sed -n 2p)"
  x2="$(echo "${bounds}" | sed -n 3p)"
  y2="$(echo "${bounds}" | sed -n 4p)"
  adb shell input tap $(( (x1 + x2) / 2 )) $(( (y1 + y2) / 2 )) || true
}

# The four bottom-navigation columns sit at a quarter of the width each.
tap_nav() {
  local column="$1"   # 0..3
  local label="$2"
  if tap_text "${label}"; then
    return 0
  fi
  adb shell input tap $(( (column * 2 + 1) * 1080 / 8 )) 2210 || true
}

log "capturing the screens"

# 1. Browse, the landing screen.
capture 01-browse

# 2. The overflow menu of the app bar.
adb shell input tap 1040 175 || true
sleep 4
capture 02-overflow-menu
adb shell input keyevent KEYCODE_BACK || true
sleep 3

# 3. The Installed tab, which shows the disconnected state.
tap_nav 1 "Installed"
sleep 5
capture 03-installed

# 4. The Explorer tab.
tap_nav 2 "Explorer"
sleep 5
capture 04-explorer

# 5. The Tools tab.
tap_nav 3 "Tools"
sleep 5
capture 05-tools

# 6. Back to Browse.
tap_nav 0 "Browse"
sleep 5
capture 06-browse-again

# Logcat helps to spot rendering problems that the screenshots alone would
# not explain.
log "collecting the logcat"
adb logcat -d -t 800 > "${SCREEN_DIR}/logcat.txt" 2>/dev/null || true
adb shell dumpsys window > "${SCREEN_DIR}/window.txt" 2>/dev/null || true

captured="$(find "${SCREEN_DIR}" -name '*.png' -size +1k | wc -l)"
log "captured ${captured} screenshots"
if [ "${captured}" -lt 2 ]; then
  echo "::error::the emulator did not produce the expected screenshots"
  exit 1
fi
exit 0
