#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
VERSION="${1:?Usage: $0 <version> [arch]}"
ARCH="${2:-arm64}"
OUTPUT_DIR="${3:-dist}"

# Strip leading v prefix if present
VERSION="${VERSION#v}"

# Set JAVA_HOME if not set
if [ -z "${JAVA_HOME:-}" ]; then
    if [ -d "$HOME/.jdks/temurin-21" ]; then
        export JAVA_HOME="$HOME/.jdks/temurin-21"
        echo "Set JAVA_HOME to $JAVA_HOME"
    elif [ -d "$ANDROID_HOME/jdk-21" ]; then
        export JAVA_HOME="$ANDROID_HOME/jdk-21"
        echo "Set JAVA_HOME to $JAVA_HOME"
    fi
fi

RID="android-$ARCH"
DIST_DIR="$ROOT/$OUTPUT_DIR"
PROJ_DIR="$ROOT/XBVault.Android"
ZIP_NAME="XBVault-v$VERSION-$RID.zip"
ZIP_PATH="$DIST_DIR/$ZIP_NAME"
PUBLISH_DIR="$DIST_DIR/publish-android"

# The fixed key of the repository keeps the signing identity stable, so the
# published APK can update the copy that is already installed.
KEY_PROPERTIES="$ROOT/signing/keystore.properties"
KEYSTORE="$ROOT/signing/xbvault-release.p12"
if [ ! -f "$KEY_PROPERTIES" ] || [ ! -f "$KEYSTORE" ]; then
    echo "ERROR: the signing key of the repository is missing." >&2
    exit 1
fi
prop() {
    grep -E "^$1=" "$KEY_PROPERTIES" | head -n 1 | cut -d= -f2- | tr -d '\r'
}
STORE_PASSWORD="$(prop AndroidSigningStorePass)"
KEY_ALIAS="$(prop AndroidSigningKeyAlias)"
KEY_PASSWORD="$(prop AndroidSigningKeyPass)"

echo "Building XBVault v$VERSION for $RID..."
mkdir -p "$PUBLISH_DIR"

dotnet clean "$PROJ_DIR" -c Release -r "$RID" || true

dotnet publish "$PROJ_DIR" \
    -c Release \
    -r "$RID" \
    --self-contained true \
    -p:Version="$VERSION" \
    -p:AndroidKeyStore=true \
    -p:AndroidSigningKeyStore="$KEYSTORE" \
    -p:AndroidSigningStorePass="$STORE_PASSWORD" \
    -p:AndroidSigningKeyAlias="$KEY_ALIAS" \
    -p:AndroidSigningKeyPass="$KEY_PASSWORD" \
    -p:AndroidApkSignerAdditionalArguments="--ks-type PKCS12" \
    -o "$PUBLISH_DIR"

# Copy standalone APK to dist/
APK_SOURCE="$PUBLISH_DIR/XBVault.Android-Signed.apk"
APK_NAME="XBVault-v$VERSION-$RID.apk"
APK_PATH="$DIST_DIR/$APK_NAME"

if [ -f "$APK_SOURCE" ]; then
    cp "$APK_SOURCE" "$APK_PATH"
    echo "Standalone APK: $APK_PATH"
else
    echo "Warning: APK not found at $APK_SOURCE"
fi

echo "Packaging $ZIP_NAME..."
cd "$PUBLISH_DIR" && zip -r "$ZIP_PATH" . && cd "$ROOT"

echo "Release created: $ZIP_PATH"
rm -rf "$PUBLISH_DIR"
