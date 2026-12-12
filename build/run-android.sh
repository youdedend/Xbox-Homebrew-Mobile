#!/usr/bin/env bash
#
# run-android.sh — build the APK, install it on a connected device or
# emulator and start it.
#
# Usage:
#   ./build/run-android.sh [--arch arm64|x64] [--config Debug|Release]
#
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$ROOT/XBVault.Android"
TARGET_FRAMEWORK="net10.0-android36.0"

ARCH="arm64"
CONFIG="Debug"
PACKAGE="io.github.marcelofrau.xbvault"

while [[ $# -gt 0 ]]; do
    case "$1" in
        --arch)   ARCH="$2"; shift 2 ;;
        --config) CONFIG="$2"; shift 2 ;;
        -h|--help) sed -n '2,12p' "$0"; exit 0 ;;
        *) echo "Unknown argument: $1" >&2; exit 1 ;;
    esac
done

# ── JDK / SDK ───────────────────────────────────────────────────────────────
if [[ -z "${JAVA_HOME:-}" ]]; then
    for candidate in "$HOME/.jdks/temurin-21" "${ANDROID_HOME:-}/jdk-21" "/usr/lib/jvm/temurin-21-jdk-amd64"; do
        if [[ -n "$candidate" && -d "$candidate" ]]; then export JAVA_HOME="$candidate"; break; fi
    done
fi
if [[ -z "${ANDROID_HOME:-}" ]]; then
    for candidate in "$HOME/Android/Sdk" "$HOME/Library/Android/sdk" "/usr/lib/android-sdk"; do
        if [[ -d "$candidate" ]]; then export ANDROID_HOME="$candidate"; break; fi
    done
fi

ADB="${ANDROID_HOME:-$HOME/Android/Sdk}/platform-tools/adb"
if [[ ! -x "$ADB" ]]; then
    ADB="$(command -v adb || true)"
fi
if [[ -z "$ADB" ]]; then
    echo "ERROR: adb was not found. Install the Android platform tools." >&2
    exit 1
fi

RID="android-$ARCH"
echo "▶ Building $RID ($CONFIG)…"
dotnet build "$PROJECT" -c "$CONFIG" -r "$RID" -f "$TARGET_FRAMEWORK"

OUT_DIR="$PROJECT/bin/$CONFIG/$TARGET_FRAMEWORK/$RID/publish"
if [[ ! -d "$OUT_DIR" ]]; then
    OUT_DIR="$PROJECT/bin/$CONFIG/$TARGET_FRAMEWORK/$RID"
fi
APK="$(find "$OUT_DIR" -maxdepth 1 -name "*.apk" | head -n 1 || true)"
if [[ -z "$APK" ]]; then
    echo "ERROR: no APK produced in $OUT_DIR" >&2
    exit 1
fi

echo "▶ Waiting for a device…"
"$ADB" wait-for-device

echo "▶ Installing $APK"
"$ADB" install -r -d "$APK" || "$ADB" install -r "$APK"

echo "▶ Launching $PACKAGE"
"$ADB" shell monkey -p "$PACKAGE" -c android.intent.category.LAUNCHER 1 >/dev/null 2>&1 || \
    "$ADB" shell am start -n "$PACKAGE/.MainActivity"

echo ""
echo "Logs:  $ADB logcat --regex=XBVault"
echo "Stop:  $ADB shell am force-stop $PACKAGE"
