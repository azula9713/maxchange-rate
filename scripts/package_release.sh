#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
DIST_DIR="${ROOT_DIR}/dist"
APP_NAME="maxchange-rate"
DISPLAY_NAME="maxchange-rate"
EXECUTABLE_NAME="maxchange-rate"
BUNDLE_ID="${BUNDLE_ID:-com.maxchange.rate}"
VERSION="${VERSION:-0.1.0}"
BUILD_NUMBER="${BUILD_NUMBER:-${GITHUB_RUN_NUMBER:-1}}"
APP_DIR="${DIST_DIR}/${APP_NAME}.app"
CONTENTS_DIR="${APP_DIR}/Contents"
MACOS_DIR="${CONTENTS_DIR}/MacOS"
RESOURCES_DIR="${CONTENTS_DIR}/Resources"
ICONSET_DIR="${DIST_DIR}/AppIcon.iconset"
ICON_PNG="${DIST_DIR}/AppIcon.png"
ICON_ICNS="${RESOURCES_DIR}/AppIcon.icns"
ZIP_PATH="${DIST_DIR}/${APP_NAME}-macos.zip"

rm -rf "${DIST_DIR}"
mkdir -p "${MACOS_DIR}" "${RESOURCES_DIR}" "${ICONSET_DIR}"

swift build -c release -Xswiftc -Xfrontend -Xswiftc -disable-round-trip-debug-types
BIN_DIR="$(swift build -c release --show-bin-path)"

cp "${BIN_DIR}/${EXECUTABLE_NAME}" "${MACOS_DIR}/${EXECUTABLE_NAME}"
chmod +x "${MACOS_DIR}/${EXECUTABLE_NAME}"

swift "${ROOT_DIR}/scripts/generate_app_icon.swift" "${ICON_PNG}"

for size in 16 32 64 128 256 512; do
  sips -z "${size}" "${size}" "${ICON_PNG}" --out "${ICONSET_DIR}/icon_${size}x${size}.png" >/dev/null
done

cp "${ICONSET_DIR}/icon_32x32.png" "${ICONSET_DIR}/icon_16x16@2x.png"
cp "${ICONSET_DIR}/icon_64x64.png" "${ICONSET_DIR}/icon_32x32@2x.png"
cp "${ICONSET_DIR}/icon_256x256.png" "${ICONSET_DIR}/icon_128x128@2x.png"
cp "${ICONSET_DIR}/icon_512x512.png" "${ICONSET_DIR}/icon_256x256@2x.png"
cp "${ICON_PNG}" "${ICONSET_DIR}/icon_512x512@2x.png"

iconutil -c icns "${ICONSET_DIR}" -o "${ICON_ICNS}"

cat > "${CONTENTS_DIR}/Info.plist" <<PLIST
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleDevelopmentRegion</key>
  <string>en</string>
  <key>CFBundleDisplayName</key>
  <string>${DISPLAY_NAME}</string>
  <key>CFBundleExecutable</key>
  <string>${EXECUTABLE_NAME}</string>
  <key>CFBundleIconFile</key>
  <string>AppIcon</string>
  <key>CFBundleIdentifier</key>
  <string>${BUNDLE_ID}</string>
  <key>CFBundleInfoDictionaryVersion</key>
  <string>6.0</string>
  <key>CFBundleName</key>
  <string>${DISPLAY_NAME}</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleShortVersionString</key>
  <string>${VERSION}</string>
  <key>CFBundleVersion</key>
  <string>${BUILD_NUMBER}</string>
  <key>LSApplicationCategoryType</key>
  <string>public.app-category.finance</string>
  <key>LSMinimumSystemVersion</key>
  <string>13.0</string>
  <key>LSUIElement</key>
  <true/>
  <key>NSHighResolutionCapable</key>
  <true/>
</dict>
</plist>
PLIST

printf 'APPL????' > "${CONTENTS_DIR}/PkgInfo"
plutil -lint "${CONTENTS_DIR}/Info.plist"

# Clear extended attributes before signing so the release artifact is reproducible.
xattr -cr "${APP_DIR}" || true

# Ad-hoc sign the assembled app bundle so Gatekeeper sees a structurally valid app.
codesign --force --deep --sign - "${APP_DIR}"
codesign --verify --deep --strict --verbose=2 "${APP_DIR}"

ditto -c -k --sequesterRsrc --keepParent "${APP_DIR}" "${ZIP_PATH}"

shasum -a 256 "${ZIP_PATH}" > "${DIST_DIR}/SHA256SUMS.txt"

echo "Created:"
echo "  ${APP_DIR}"
echo "  ${ZIP_PATH}"
echo "  ${DIST_DIR}/SHA256SUMS.txt"
