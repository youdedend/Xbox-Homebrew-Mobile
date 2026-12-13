#!/usr/bin/env bash
# Prepare the AVD before the emulator is started.
#
# The reference design was captured on a 1080x2316 screen with a density of
# 420, which is a 411 DIP wide viewport.  The AVD is created with the default
# skin, so the geometry is written into its configuration here.  A "wm size"
# override at runtime is not enough: the emulator keeps its frame buffer at
# the size of the skin and the screenshots would come out at the wrong
# resolution.

set -euo pipefail

avd_name="${1:-test}"
avd_dir="${ANDROID_AVD_HOME:-${HOME}/.android/avd}/${avd_name}.avd"
config="${avd_dir}/config.ini"

if [ ! -f "${config}" ]; then
  echo "::error::the AVD configuration was not found at ${config}"
  exit 1
fi

echo "--- the AVD configuration before the change ---"
cat "${config}"

set_config() {
  local key="$1"
  local value="$2"
  # Remove an existing entry, because the last one wins in the AVD config.
  sed -i "/^${key}=/d" "${config}"
  printf '%s=%s\n' "${key}" "${value}" >> "${config}"
}

set_config hw.lcd.width 1080
set_config hw.lcd.height 2316
set_config hw.lcd.density 420
set_config hw.keyboard yes
set_config hw.initialOrientation portrait

echo "--- the AVD configuration after the change ---"
cat "${config}"
