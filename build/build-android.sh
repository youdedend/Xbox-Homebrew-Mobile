#!/usr/bin/env bash
#
# build-android.sh — build the XB Homebrew Vault Android APK.
#
# Usage:
#   ./build/build-android.sh [--arch arm64|x64|both] [--config Debug|Release]
#                           [--sign] [--output DIR]
#
# The APK is always signed with the fixed key of the repository
# (signing/xbvault-release.p12), so it can be installed over the published
# release. Set XBVault_KEYSTORE (plus the matching password variables) to use a
# different key.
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
OUTPUT="$ROOT/build/dist"

while [[ $# -gt 0 ]]; do
    case "$1" in
        --arch)    ARCH="$2"; shift 2 ;;
        --config)  CONFIG="$2"; shift 2 ;;
        --output)  OUTPUT="$2"; shift 2 ;;
        --sign)    shift ;;   # signing is the default, the flag is kept for compatibility
        -h|--help) sed -n '2,25p' "$0"; exit 0 ;;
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
# Every APK must be signed to be installable. The fixed key of the repository
# (signing/xbvault-release.p12) is used by default, so a local build can be
# installed over the published release. A different keystore can be supplied
# through the environment.
SIGN_ARGS=()
KEYSTORE="${XBVAULT_KEYSTORE:-$ROOT/signing/xbvault-release.p12}"
if [[ ! -f "$KEYSTORE" ]]; then
    echo "ERROR: the keystore '$KEYSTORE' was not found." >&2
    exit 1
fi

# The password, the alias and the key are read from signing/keystore.properties.
KEY_PROPERTIES="$ROOT/signing/keystore.properties"
if [[ ! -f "$KEY_PROPERTIES" ]]; then
    echo "ERROR: $KEY_PROPERTIES was not found." >&2
    exit 1
fi
prop() {
    grep -E "^$1=" "$KEY_PROPERTIES" | head -n 1 | cut -d= -f2- | tr -d '\r'
}

STORE_PASSWORD="${XBVAULT_KEYSTORE_PASSWORD:-$(prop AndroidSigningStorePass)}"
KEY_ALIAS="${XBVAULT_KEY_ALIAS:-$(prop AndroidSigningKeyAlias)}"
KEY_PASSWORD="${XBVAULT_KEY_PASSWORD:-$(prop AndroidSigningKeyPass)}"

if [[ -z "$STORE_PASSWORD" || -z "$KEY_ALIAS" || -z "$KEY_PASSWORD" ]]; then
    echo "ERROR: the signing information is incomplete." >&2
    exit 1
fi

SIGN_ARGS=(
    "-p:AndroidKeyStore=true"
    "-p:AndroidSigningKeyStore=$KEYSTORE"
    "-p:AndroidSigningStorePass=$STORE_PASSWORD"
    "-p:AndroidSigningKeyAlias=$KEY_ALIAS"
    "-p:AndroidSigningKeyPass=$KEY_PASSWORD"
    "-p:AndroidApkSignerAdditionalArguments=--ks-type PKCS12"
)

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
