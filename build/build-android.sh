#!/usr/bin/env bash
#
# build-android.sh — build the XB Homebrew Vault Android APK.
#
# Usage:
#   ./build/build-android.sh [--arch arm64|x64|both] [--config Debug|Release]
#                           [--sign] [--output DIR]
#
# Requirements:
#   * .NET SDK 10.0 (with the android workload)
#   * JDK 21          (JAVA_HOME, or auto-detected)
#   * Android SDK     (ANDROID_HOME / ANDROID_SDK_ROOT, API 36 + build-tools 36)
#
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$ROOT/XBVault.Android"
TARGET_FRAMEWORK="net10.0-android36.0"

ARCH="arm64"
CONFIG="Release"
SIGN="false"
OUTPUT="$ROOT/build/dist"

while [[ $# -gt 0 ]]; do
    case "$1" in
        --arch)    ARCH="$2"; shift 2 ;;
        --config)  CONFIG="$2"; shift 2 ;;
        --output)  OUTPUT="$2"; shift 2 ;;
        --sign)    SIGN="true"; shift ;;
        -h|--help) sed -n '2,20p' "$0"; exit 0 ;;
        *) echo "Unknown argument: $1" >&2; exit 1 ;;
    esac
done

# ── JDK ──────────────────────────────────────────────────────────────────────
if [[ -z "${JAVA_HOME:-}" ]]; then
    for candidate in \
        "$HOME/.jdks/temurin-21" \
        "$HOME/.jdks/jdk-21" \
        "${ANDROID_HOME:-}/jdk-21" \
        "${ANDROID_SDK_ROOT:-}/jdk-21" \
        "/usr/lib/jvm/temurin-21-jdk-amd64" \
        "/usr/lib/jvm/java-21-openjdk-amd64"
    do
        if [[ -n "$candidate" && -d "$candidate" ]]; then
            export JAVA_HOME="$candidate"
            break
        fi
    done
fi

if [[ -z "${JAVA_HOME:-}" ]]; then
    echo "ERROR: JAVA_HOME is not set and no JDK 21 was found." >&2
    echo "       Install a JDK 21 or export JAVA_HOME=/path/to/jdk-21" >&2
    exit 1
fi
export PATH="$JAVA_HOME/bin:$PATH"
echo "JAVA_HOME = $JAVA_HOME"

# ── Android SDK ──────────────────────────────────────────────────────────────
if [[ -z "${ANDROID_HOME:-}" && -n "${ANDROID_SDK_ROOT:-}" ]]; then
    export ANDROID_HOME="$ANDROID_SDK_ROOT"
fi
if [[ -z "${ANDROID_HOME:-}" ]]; then
    for candidate in "$HOME/Android/Sdk" "$HOME/Library/Android/sdk" "/usr/lib/android-sdk"; do
        if [[ -d "$candidate" ]]; then
            export ANDROID_HOME="$candidate"
            break
        fi
    done
fi
echo "ANDROID_HOME = ${ANDROID_HOME:-<not set>}"

# ── signing ──────────────────────────────────────────────────────────────────
# Every APK must be signed to be installable. Without an explicit release
# keystore we generate a throwaway debug key so the result can be sideloaded
# right away (it just cannot upgrade an already installed build).
SIGN_ARGS=()
if [[ "$SIGN" == "true" ]]; then
    KEYSTORE="${XBVAULT_KEYSTORE:-}"
    if [[ -z "$KEYSTORE" || ! -f "$KEYSTORE" ]]; then
        echo "ERROR: signing requested but XBVault_KEYSTORE does not point to a keystore." >&2
        exit 1
    fi
    SIGN_ARGS=(
        "-p:AndroidKeyStore=true"
        "-p:AndroidSigningKeyStore=$KEYSTORE"
        "-p:AndroidSigningStorePassword=${XBVAULT_KEYSTORE_PASSWORD:-}"
        "-p:AndroidSigningKeyAlias=${XBVAULT_KEY_ALIAS:-}"
        "-p:AndroidSigningKeyPassword=${XBVAULT_KEY_PASSWORD:-}"
    )
else
    DEBUG_KEYSTORE="$ROOT/build/.debug.keystore"
    if [[ ! -f "$DEBUG_KEYSTORE" ]]; then
        mkdir -p "$(dirname "$DEBUG_KEYSTORE")"
        keytool -genkeypair -v \
            -keystore "$DEBUG_KEYSTORE" \
            -storepass android -keypass android \
            -alias androiddebugkey \
            -keyalg RSA -keysize 2048 -validity 10000 \
            -dname "CN=XBVault Debug,O=XBVault,C=US" > /dev/null 2>&1
        echo "Generated a debug keystore at $DEBUG_KEYSTORE"
    fi
    SIGN_ARGS=(
        "-p:AndroidKeyStore=true"
        "-p:AndroidSigningKeyStore=$DEBUG_KEYSTORE"
        "-p:AndroidSigningStorePassword=android"
        "-p:AndroidSigningKeyAlias=androiddebugkey"
        "-p:AndroidSigningKeyPassword=android"
    )
fi

build_one() {
    local rid="android-$1"
    echo ""
    echo "▶ Building $rid ($CONFIG)…"

    dotnet publish "$PROJECT" \
        -c "$CONFIG" \
        -r "$rid" \
        -f "$TARGET_FRAMEWORK" \
        -p:AndroidPackageFormat=apk \
        "${SIGN_ARGS[@]+"${SIGN_ARGS[@]}"}"

    local out_dir="$PROJECT/bin/$CONFIG/$TARGET_FRAMEWORK/$rid/publish"
    if [[ ! -d "$out_dir" ]]; then
        out_dir="$PROJECT/bin/$CONFIG/$TARGET_FRAMEWORK/$rid"
    fi

    mkdir -p "$OUTPUT"
    local apk
    apk="$(find "$out_dir" -maxdepth 1 -name "*-Signed.apk" | head -n 1 || true)"
    if [[ -z "$apk" ]]; then
        apk="$(find "$out_dir" -maxdepth 1 -name "*.apk" | head -n 1 || true)"
    fi
    if [[ -z "$apk" ]]; then
        echo "ERROR: no APK produced in $out_dir" >&2
        return 1
    fi

    local target="$OUTPUT/XBVault-$CONFIG-$rid.apk"
    cp "$apk" "$target"
    echo "✅ APK: $target"
}

case "$ARCH" in
    both)
        build_one arm64
        build_one x64
        ;;
    arm64|x64)
        build_one "$ARCH"
        ;;
    *)
        echo "ERROR: unknown architecture '$ARCH' (expected arm64, x64 or both)" >&2
        exit 1
        ;;
esac

echo ""
echo "Done. Artifacts are in $OUTPUT"
