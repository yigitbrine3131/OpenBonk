#!/usr/bin/env bash
set -euo pipefail

# Build an unsigned iOS IPA for later signing with SideStore/AltStore.
XCODE_PROJ="${OPENBONK_XCODE_PROJ:-}"
DERIVED="${OPENBONK_DERIVED_DATA:-}"
OUTPUT="${OPENBONK_OUTPUT_IPA:-$PWD/OpenBonk.ipa}"

usage() {
  cat <<EOF
Usage:
  OPENBONK_XCODE_PROJ=/path/to/Unity-iPhone.xcodeproj $0

Optional environment variables:
  OPENBONK_DERIVED_DATA   Xcode DerivedData directory
  OPENBONK_OUTPUT_IPA     Destination .ipa path (must not already exist)

The result is unsigned. Sign it with SideStore/AltStore using your Apple ID.
EOF
  exit 1
}

[ -n "$XCODE_PROJ" ] || usage
[ -d "$XCODE_PROJ" ] || { echo "ERROR: Xcode project not found: $XCODE_PROJ" >&2; exit 1; }
command -v xcodebuild >/dev/null 2>&1 || { echo "ERROR: xcodebuild is required (macOS + Xcode)." >&2; exit 1; }
command -v zip >/dev/null 2>&1 || { echo "ERROR: zip is required." >&2; exit 1; }
command -v unzip >/dev/null 2>&1 || { echo "ERROR: unzip is required." >&2; exit 1; }
command -v lipo >/dev/null 2>&1 || { echo "ERROR: lipo is required (Xcode command line tools)." >&2; exit 1; }

XCODE_PROJ="$(cd "$(dirname "$XCODE_PROJ")" && pwd)/$(basename "$XCODE_PROJ")"
OUTPUT="$(mkdir -p "$(dirname "$OUTPUT")" && cd "$(dirname "$OUTPUT")" && pwd)/$(basename "$OUTPUT")"
[ ! -e "$OUTPUT" ] || { echo "ERROR: refusing to overwrite existing IPA: $OUTPUT" >&2; exit 1; }

if [ -z "$DERIVED" ]; then
  DERIVED="$(dirname "$XCODE_PROJ")/DerivedData-IPA"
fi
mkdir -p "$DERIVED"
DERIVED="$(cd "$DERIVED" && pwd)"

WORK="$(mktemp -d "${TMPDIR:-/tmp}/openbonk-ipa.XXXXXX")"
trap 'rm -rf "$WORK"' EXIT

echo "=== Building unsigned iOS app ==="
xcodebuild \
  -project "$XCODE_PROJ" \
  -scheme Unity-iPhone \
  -configuration Release \
  -destination "generic/platform=iOS" \
  -derivedDataPath "$DERIVED" \
  CODE_SIGNING_ALLOWED=NO \
  CODE_SIGNING_REQUIRED=NO \
  CODE_SIGN_IDENTITY="" \
  DEVELOPMENT_TEAM="" \
  build 2>&1 | tee "$DERIVED/xcodebuild.log"

APP_PATH="$DERIVED/Build/Products/Release-iphoneos/Megabonk.app"
if [ ! -d "$APP_PATH" ]; then
  APP_PATH="$(find "$DERIVED/Build/Products/Release-iphoneos" -maxdepth 1 -type d -name '*.app' -print -quit || true)"
fi
[ -n "$APP_PATH" ] && [ -d "$APP_PATH" ] || { echo "ERROR: expected app bundle not found under $DERIVED/Build/Products/Release-iphoneos" >&2; exit 1; }
PLIST="$APP_PATH/Info.plist"
[ -f "$PLIST" ] || { echo "ERROR: Info.plist missing from app bundle." >&2; exit 1; }
EXECUTABLE="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleExecutable' "$PLIST")"
[ -n "$EXECUTABLE" ] && [ -f "$APP_PATH/$EXECUTABLE" ] || { echo "ERROR: app executable missing." >&2; exit 1; }
PACKAGE_TYPE="$(/usr/libexec/PlistBuddy -c 'Print :CFBundlePackageType' "$PLIST")"
[ "$PACKAGE_TYPE" = "APPL" ] || { echo "ERROR: bundle is not an iOS application (CFBundlePackageType=$PACKAGE_TYPE)." >&2; exit 1; }
BUNDLE_ID="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$PLIST")"
[ -n "$BUNDLE_ID" ] || { echo "ERROR: app bundle identifier is empty." >&2; exit 1; }
lipo "$APP_PATH/$EXECUTABLE" -verify_arch arm64 >/dev/null || { echo "ERROR: app executable is not an arm64 iOS device binary." >&2; exit 1; }

mkdir "$WORK/Payload"
ditto "$APP_PATH" "$WORK/Payload/$(basename "$APP_PATH")"
(
  cd "$WORK"
  zip -qry "$WORK/OpenBonk.ipa" Payload
)
unzip -tq "$WORK/OpenBonk.ipa"
mv "$WORK/OpenBonk.ipa" "$OUTPUT"
echo "SUCCESS: unsigned IPA created: $OUTPUT"
echo "Next: import this IPA into SideStore/AltStore and sign it with your Apple ID."
