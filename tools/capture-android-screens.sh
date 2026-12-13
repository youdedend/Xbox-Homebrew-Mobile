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

# The emulator image ships with a messaging app that regularly throws an
# "isn't responding" dialog while the machine boots.  That dialog is a system
# window: it takes the focus, steals the accessibility tree and swallows
# every tap, so the run would document the launcher instead of the app.
# The package is disabled before anything else happens.
log "disabling the bundled messaging app"
for spam in com.google.android.apps.messaging com.android.mms com.android.mms.service; do
  if adb shell pm list packages 2>/dev/null | grep -q "^package:${spam}$"; then
    echo "disabling ${spam}"
    run adb shell pm disable-user --user 0 "${spam}"
  fi
done
run adb shell pm list packages -d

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

# The package that currently owns the focus.  A system dialog reports its own
# package here, which is how an "isn't responding" window is detected.
cur_pkg() {
  adb shell dumpsys window 2>/dev/null \
    | grep -E 'mCurrentFocus|mFocusedApp' \
    | head -n 1 \
    | grep -o '[a-zA-Z0-9._]\+/[a-zA-Z0-9._$]\+' \
    | head -n 1 \
    | cut -d/ -f1 \
    | tr -d '\r' || true
}

relaunch_app() {
  echo "bringing ${PKG} back to the front"
  if [ -n "${component:-}" ]; then
    adb shell am start -W -n "${component}" >/dev/null 2>&1 || true
  else
    adb shell monkey -p "${PKG}" -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1 || true
  fi
  sleep 4
}

# Makes sure the app is the window in front.  Anything else - a system error
# dialog, the launcher, the recents switcher - is dismissed and the app is
# brought back to the front.
ensure_foreground() {
  local attempts="${1:-8}"
  local pkg=""
  local i
  for i in $(seq 1 "${attempts}"); do
    pkg="$(cur_pkg)"
    if [ "${pkg}" = "${PKG}" ]; then
      return 0
    fi
    echo "the focus belongs to '${pkg:-nothing}', not to ${PKG}"
    case "${pkg}" in
      ""|com.android.launcher*|com.android.systemui*|com.android.shell*|android*)
        # the launcher or the system shell is in front: the app is simply
        # started again
        ;;
      *)
        # closing the app that owns the dialog removes the dialog with it
        adb shell am force-stop "${pkg}" >/dev/null 2>&1 || true
        ;;
    esac
    adb shell input keyevent KEYCODE_BACK >/dev/null 2>&1 || true
    sleep 2
    relaunch_app
  done
  return 1
}

# The text of the accessibility tree of the focused window.
dump_tree() {
  adb shell uiautomator dump /sdcard/ui.xml >/dev/null 2>&1 || true
  adb shell cat /sdcard/ui.xml 2>/dev/null | tr -d '\r' || true
}

# A tree that belongs to a system dialog is worthless for the checks below.
tree_is_ours() {
  local tree="$1"
  echo "${tree}" | grep -q "package=\"${PKG}\""
}

# An "isn't responding" dialog is a system window that steals the tree.
tree_has_anr() {
  local tree="$1"
  echo "${tree}" \
    | grep -qiE "isn't responding|is not responding|Application Not Responding|Clear data|Wait"
}

capture() {
  local name="$1"
  ensure_foreground || {
    echo "::error::${name} was captured while a foreign window owned the focus"
  }
  adb exec-out screencap -p > "${SCREEN_DIR}/${name}.png" || true
  local bytes
  bytes="$(wc -c < "${SCREEN_DIR}/${name}.png" 2>/dev/null || echo 0)"
  echo "captured ${name}.png (${bytes} bytes)"
}

# The taps use the accessibility tree, so they keep working when the layout
# shifts.  The physical coordinates are the fallback.
tap_text() {
  local needle="$1"
  # A dialog that owns the focus would hide the text that is searched for,
  # so the app is brought back to the front before the tree is read.
  ensure_foreground || true
  local tree
  tree="$(dump_tree)"
  if tree_has_anr "${tree}"; then
    echo "a system dialog owns the focus, the app is restored"
    ensure_foreground || true
    tree="$(dump_tree)"
  fi
  local bounds
  bounds="$(echo "${tree}" \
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
  ensure_foreground || true
  local tree
  tree="$(dump_tree)"

  # A system dialog is never a valid answer: it has to be dismissed and
  # the check is repeated, otherwise the run would document the dialog.
  if tree_has_anr "${tree}" || ! tree_is_ours "${tree}"; then
    echo "${name}: a foreign window owns the focus, the app is restored"
    ensure_foreground || true
    tree="$(dump_tree)"
  fi

  if ! tree_is_ours "${tree}"; then
    echo "::error::${name} was not captured from the app window"
    echo "${tree}" | tr '>' '\n' | grep -o 'package="[^"]*"' | sort -u | head -n 10 || true
    return 1
  fi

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

# 2. The overflow menu of the app bar.  The hamburger carries no text, so it
# is addressed by its position in the app bar.  A few heights are tried
# because the bar sits below the system status bar, whose height depends on
# the system image.
open_overflow() {
  local y
  for y in 175 136 200 110 160; do
    adb shell input tap 1040 "${y}" || true
    sleep 3
    if dump_tree | grep -qi "Connect to Xbox"; then
      echo "the overflow menu opened (tap at y=${y})"
      return 0
    fi
  done
  echo "::error::the overflow menu did not open"
  return 1
}

close_overflow() {
  adb shell input keyevent KEYCODE_BACK || true
  sleep 3
  if dump_tree | grep -qi "Connect to Xbox"; then
    echo "::warning::the overflow menu is still open"
    return 1
  fi
  return 0
}

open_overflow || failed=$(( failed + 1 ))
capture 02-overflow-menu
expect 02-overflow-menu "Settings" || failed=$(( failed + 1 ))
close_overflow || failed=$(( failed + 1 ))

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
