#!/bin/bash
# Builds "StarFM Riga.app" and a drag-to-Applications .dmg for one architecture.
# Usage: Mac/build-dmg.sh arm64|x64 [version]   (runs on macOS; used by the release workflow)
# Uses the same pinned, checksum-verified Electron runtime as "Set up StarFM.command".
# The result is ad-hoc signed, not Developer ID signed or notarized.
set -euo pipefail
arch="${1:?arch: arm64 or x64}"
app_version="${2:-1.8.0}"
electron='45.2.1'
case "$arch" in
  arm64) expected='a9a1a0a5b64df714957f83467c84823cb34792205922c6f136550b2403605922' ;;
  x64)   expected='308578d938129666a165f2a3b5c9e0fc866d553e6d53a38ca114bc5209b765f0' ;;
  *) echo "Unknown arch: $arch"; exit 1 ;;
esac
here="$(cd "$(dirname "$0")" && pwd)"
out="$(cd "$here/.." && pwd)/dist"
work="$(mktemp -d)"
mkdir -p "$out"
asset="electron-v${electron}-darwin-${arch}.zip"
curl --fail --location --retry 2 --proto '=https' --tlsv1.2 -o "$work/$asset" \
  "https://github.com/electron/electron/releases/download/v${electron}/${asset}"
actual="$(shasum -a 256 "$work/$asset" | cut -d' ' -f1)"
[[ "$actual" == "$expected" ]] || { echo "Electron checksum mismatch: $actual"; exit 1; }
ditto -x -k "$work/$asset" "$work/runtime"
bundle="$work/StarFM Riga.app"
mv "$work/runtime/Electron.app" "$bundle"
# Ship the app without its test files.
rsync -a --exclude '*.test.js' "$here/app/" "$bundle/Contents/Resources/app/"
cp "$here/app/icon.icns" "$bundle/Contents/Resources/starfm.icns"
plist="$bundle/Contents/Info.plist"
pb() { /usr/libexec/PlistBuddy -c "Set :$1 $2" "$plist" 2>/dev/null || /usr/libexec/PlistBuddy -c "Add :$1 string $2" "$plist"; }
pb CFBundleIconFile starfm.icns
pb CFBundleName 'StarFM Riga'
pb CFBundleDisplayName 'StarFM Riga'
pb CFBundleIdentifier local.starfm.riga.notifier
pb CFBundleShortVersionString "${app_version%.0}"
pb CFBundleVersion "$app_version"
codesign --force --deep --sign - "$bundle"
codesign --verify --deep --strict "$bundle"
stage="$work/dmg"
mkdir -p "$stage"
ditto "$bundle" "$stage/StarFM Riga.app"
ln -s /Applications "$stage/Applications"
cp "$here/../docs/USER-GUIDE.md" "$stage/User Guide.md"
dmg="$out/StarFM-Riga-${app_version}-mac-${arch}.dmg"
rm -f "$dmg"
hdiutil create -volname 'StarFM Riga' -srcfolder "$stage" -fs HFS+ -format UDZO -ov "$dmg"
echo "Built $dmg"
