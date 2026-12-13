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
ACTIVITY="${PKG}/.MainActivity"
APK="${1:-}"

mkdir -p "${SCREEN_DIR}"
: > "${LOG}"

# Keep the console output as well, so a failure is visible in the job log.
exec > >(tee -a "${LOG}") 2>&1

log() {
  echo "=== $* ==="
}

run() {
  echo "\$ $*"
  "$@" 2>&1 || echo "(exit $?)"
}

log "script started"
run adb version
echo "ANDROID_SERIAL=${ANDROID_SERIAL:-unset}"

# The device shows up before the boot is finished, so wait for the package
# manager before touching anything else.
log "waiting for the device"
run adb wait-for-device

booted=0
for _ in $(seq 1 100); do
  state="$(adb shell getprop sys.boot_completed 2>/dev/null | tr -d '\r' || true)"
  if [ "${state}" = "1" ]; then
    booted=1
    break
  fi
  sleep 3
done
log "boot_completed=${booted}"
if [ "${booted}" != "1" ]; then
  echo "::error::the emulator did not finish booting"
  run adb shell getprop
  exit 1
fi

log "unlocking the screen"
run adb shell input keyevent KEYCODE_WAKEUP
run adb shell input keyevent KEYCODE_MENU
run adb shell settings put global window_animation_scale 0
run adb shell settings put global transition_animation_scale 0
run adb shell settings put global animator_duration_scale 0

log "setting the screen geometry"
run adb shell wm size 1080x2316
run adb shell wm density 420
run adb shell wm size
run adb shell wm density

if [ -n "${APK}" ]; then
  log "installing ${APK}"
  run adb install -r -t "${APK}"
fi

log "checking the installation"
run adb shell pm list packages
if ! adb shell pm list packages 2>/dev/null | grep -q "${PKG}"; then
  echo "::error::${PKG} is not installed"
  exit 1
fi

# The setup wizard covers the whole window on the very first start.  The
# reference screenshots show the shell itself, so the wizard is marked as
# done before the app is started.  The file lives in the private storage of
# the app; the emulator image is a user build, so "adb root" reaches it.
log "seeding the settings"
cat > "${SCREEN_DIR}/settings.json" <<'JSON'
{
  "XboxConnection": {
    "Address": "",
    "Username": "",
    "EncryptedPassword": "",
    "UseHttps": true,
    "Port": 11443
  },
  "LastSelectedTab": "Browse",
  "WizardCompleted": true
}
JSON
b64="$(base64 -w0 "${SCREEN_DIR}/settings.json")"
run adb root
sleep 3
run adb wait-for-device
run adb shell "mkdir -p /data/data/${PKG}/files"
run adb shell "echo ${b64} | base64 -d > /data/data/${PKG}/files/settings.json"
# The app has to own the file, otherwise it cannot write its settings back.
uid="$(adb shell "stat -c %u /data/data/${PKG}" 2>/dev/null | tr -d '\r' || true)"
if [ -n "${uid}" ]; then
  run adb shell "chown -R ${uid}:${uid} /data/data/${PKG}/files"
fi
run adb shell "cat /data/data/${PKG}/files/settings.json"

log "launching the app"
adb logcat -c 2>/dev/null || true

# The activity is resolved through the package manager, because the name
# that .NET for Android generates is not obvious.
component="$(adb shell cmd package resolve-activity --brief \
  -a android.intent.action.MAIN \
  -c android.intent.category.LAUNCHER \
  "${PKG}" 2>/dev/null | tr -d '\r' | grep -i "${PKG}" | tail -n 1 || true)"
if [ -z "${component}" ]; then
  component="$(adb shell pm dump "${PKG}" 2>/dev/null \
    | grep -A3 'android.intent.action.MAIN' \
    | grep -o "${PKG}/[A-Za-z0-9._$]*" \
    | head -n 1 || true)"
fi
log "component=${component:-none}"

if [ -n "${component}" ]; then
  run adb shell am start -W -n "${component}"
else
  run adb shell monkey -p "${PKG}" -c android.intent.category.LAUNCHER 1
fi

# Wait until the app owns the foreground, otherwise the screenshot would
# show the launcher.
foreground=""
for _ in $(seq 1 30); do
  foreground="$(adb shell dumpsys window 2>/dev/null \
    | grep -E 'mCurrentFocus|mFocusedApp' \
    | grep -i 'xbvault' \
    | head -n 1 || true)"
  if [ -n "${foreground}" ]; then
    break
  fi
  sleep 2
done
log "foreground=${foreground:-none}"
log "pid=$(adb shell pidof "${PKG}" 2>/dev/null | tr -d '\r' || true)"

if [ -z "${foreground}" ]; then
  echo "::error::the app did not come to the foreground"
  # The whole log is dumped, not just the tail: the crash happens right
  # after the start and would be pushed out of the buffer.
  adb logcat -d > "${SCREEN_DIR}/logcat-failed.txt" 2>/dev/null || true
  adb logcat -b crash -d > "${SCREEN_DIR}/logcat-crash.txt" 2>/dev/null || true
  adb shell dumpsys activity activities > "${SCREEN_DIR}/activities.txt" 2>/dev/null || true
  adb shell dumpsys activity exit-info "${PKG}" > "${SCREEN_DIR}/exit-info.txt" 2>/dev/null || true
  echo "--- the crash buffer ---"
  cat "${SCREEN_DIR}/logcat-crash.txt" 2>/dev/null || true
  echo "--- the exit info ---"
  head -n 60 "${SCREEN_DIR}/exit-info.txt" 2>/dev/null || true
  echo "--- the log of the app itself ---"
  adb shell "cat /data/data/${PKG}/files/logs/* 2>/dev/null" \
    > "${SCREEN_DIR}/app-log.txt" 2>/dev/null || true
  tail -n 60 "${SCREEN_DIR}/app-log.txt" 2>/dev/null || true
  echo "--- the lines that mention the app ---"
  grep -i -E "xbvault|AndroidRuntime|FATAL|Avalonia|monodroid" \
    "${SCREEN_DIR}/logcat-failed.txt" 2>/dev/null | head -n 120 || true
  exit 1
fi

# The splash screen is on screen for a moment before the shell appears.
sleep 12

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
  echo "tapping '${needle}' at $(( (x1 + x2) / 2 ))x$(( (y1 + y2) / 2 ))"
  adb shell input tap $(( (x1 + x2) / 2 )) $(( (y1 + y2) / 2 )) || true
}

# Checks that a screen really shows what it should.  A tap that misses ends
# up on the previous screen, and the screenshot would silently document the
# wrong state.
expect() {
  local name="$1"
  local needle="$2"
  adb shell uiautomator dump /sdcard/ui.xml >/dev/null 2>&1 || true
  local tree
  tree="$(adb shell cat /sdcard/ui.xml 2>/dev/null | tr -d '\r' || true)"
  if echo "${tree}" | grep -qi "${needle}"; then
    echo "${name}: ok ('${needle}' is on screen)"
    return 0
  fi
  echo "::warning::${name} does not show '${needle}'"
  echo "${tree}" | tr '>' '\n' | grep -o 'text="[^"]*"' | head -n 40 || true
  return 1
}

# The setup wizard is the first thing the app shows.  If the seeded settings
# did not take effect, the wizard is closed with its own cancel button so
# the shell underneath becomes visible.
dismiss_wizard() {
  if ! tap_text "Cancel"; then
    echo "no wizard to dismiss"
    return 0
  fi
  sleep 3
}

# The four bottom-navigation columns sit at a quarter of the width each.
tap_nav() {
  local column="$1"   # 0..3
  local label="$2"
  if tap_text "${label}"; then
    return 0
  fi
  adb shell input tap $(( (column * 2 + 1) * 1080 / 8 )) 2200 || true
}

log "capturing the screens"

# The wizard covers the shell on the very first start.
dismiss_wizard

failed=0

# 1. Browse, the landing screen.
capture 01-browse
expect 01-browse "BROWSE" || failed=$(( failed + 1 ))

# 2. The overflow menu of the app bar.
adb shell input tap 1040 175 || true
sleep 4
capture 02-overflow-menu
expect 02-overflow-menu "Settings" || failed=$(( failed + 1 ))
adb shell input keyevent KEYCODE_BACK || true
sleep 3

# 3. The Installed tab, which shows the disconnected state.
tap_nav 1 "Installed"
sleep 5
capture 03-installed
expect 03-installed "Not connected" || failed=$(( failed + 1 ))

# 4. The Explorer tab.
tap_nav 2 "Explorer"
sleep 5
capture 04-explorer
expect 04-explorer "EXPLORER" || failed=$(( failed + 1 ))

# 5. The Tools tab.
tap_nav 3 "Tools"
sleep 5
capture 05-tools
expect 05-tools "TOOLS" || failed=$(( failed + 1 ))

# 6. Back to Browse.
tap_nav 0 "Browse"
sleep 5
capture 06-browse-again
expect 06-browse-again "BROWSE" || failed=$(( failed + 1 ))

# Logcat helps to spot rendering problems that the screenshots alone would
# not explain.
log "collecting the diagnostics"
adb logcat -d > "${SCREEN_DIR}/logcat.txt" 2>/dev/null || true
adb shell dumpsys window > "${SCREEN_DIR}/window.txt" 2>/dev/null || true
adb shell dumpsys package "${PKG}" > "${SCREEN_DIR}/package.txt" 2>/dev/null || true

captured="$(find "${SCREEN_DIR}" -name '*.png' -size +1k | wc -l)"
log "captured ${captured} screenshots"
if [ "${captured}" -lt 2 ]; then
  echo "::error::the emulator did not produce the expected screenshots"
  exit 1
fi
if [ "${failed}" -gt 0 ]; then
  echo "::error::${failed} screens do not show what they should"
  exit 1
fi
exit 0
