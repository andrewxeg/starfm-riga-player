#!/bin/bash
set -euo pipefail
backup=''; stage_dir=''; lock_dir=''; lock_owned=0
finish() { if [[ "$lock_owned" == 1 ]]; then rmdir "$lock_dir" 2>/dev/null || true; fi; }
failed() {
  local exit_code=$? line="$1"
  trap - ERR
  set +e
  echo "Setup stopped at line $line."
  if [[ -n "$backup" && -d "$backup" ]]; then
    if starfm_restore_app "$destination" "$backup" "$stage_dir/StarFM Riga-failed-v1.8.app"; then
      echo 'The previous app was restored. Its settings were not changed.'
      /usr/bin/open "$destination" || true
    else
      echo "The previous app is safe at: $backup"
      echo 'Restore that app manually before retrying.'
    fi
  fi
  echo 'Keep this window open and include its error if you report an issue.'
  read -r -p 'Press Return to close… ' || true
  exit "$exit_code"
}
trap 'failed "$LINENO"' ERR
trap finish EXIT

source_dir="$(cd "$(dirname "$0")" && pwd)"
if [[ "$(uname -s)" != "Darwin" ]]; then
  echo 'This setup file runs on a Mac.'
  exit 1
fi
major="$(/usr/bin/sw_vers -productVersion | /usr/bin/cut -d. -f1)"
if (( major < 13 )); then
  echo 'This version requires macOS 13 Ventura or later.'
  read -r -p 'Press Return to close… '
  exit 1
fi
version='45.2.1'
arch="$(uname -m)"
if [[ "$(/usr/sbin/sysctl -n hw.optional.arm64 2>/dev/null || true)" == '1' ]]; then arch='arm64'; fi
case "$arch" in
  arm64) expected='a9a1a0a5b64df714957f83467c84823cb34792205922c6f136550b2403605922' ;;
  x86_64) arch='x64'; expected='308578d938129666a165f2a3b5c9e0fc866d553e6d53a38ca114bc5209b765f0' ;;
  *) echo "Unsupported Mac architecture: $arch"; exit 1 ;;
esac
destination="$HOME/Applications/StarFM Riga.app"
source "$source_dir/update-lib.sh"
[[ -f "$source_dir/app/main.js" && -f "$source_dir/app/tray.png" && -f "$source_dir/stop-installed.js" ]]
/bin/mkdir -p "$HOME/Applications"
lock_dir="$HOME/Applications/.starfm-update.lock"
if ! mkdir "$lock_dir" 2>/dev/null; then
  echo 'Another StarFM setup may be running. Wait for it to finish and try again.'
  echo "If a previous setup crashed, check that it stopped before removing this empty lock folder: $lock_dir"
  read -r -p 'Press Return to close… '
  exit 1
fi
lock_owned=1
updating=0
if [[ -e "$destination" || -L "$destination" ]]; then
  [[ -d "$destination" && ! -L "$destination" ]]
  installed_id="$(/usr/libexec/PlistBuddy -c 'Print :CFBundleIdentifier' "$destination/Contents/Info.plist")"
  if [[ "$installed_id" != 'local.starfm.riga.notifier' ]]; then
    echo 'The existing app has an unexpected identity. It will not be replaced.'
    exit 1
  fi
  updating=1
fi
work_dir="$(/usr/bin/mktemp -d "${TMPDIR:-/tmp/}starfm.XXXXXX")"
asset="electron-v${version}-darwin-${arch}.zip"
archive="$work_dir/$asset"
echo "StarFM Riga setup v1.8 for $arch."
if [[ "$updating" == 1 ]]; then echo 'An existing installation was found. Preparing its update; your settings and caches will be kept.'; fi
echo 'Downloading the official Electron runtime; this can take a few minutes.'
echo "Temporary files: $work_dir"
/usr/bin/curl --fail --location --retry 2 --proto '=https' --tlsv1.2 \
  --output "$archive" "https://github.com/electron/electron/releases/download/v${version}/${asset}"
actual="$(/usr/bin/shasum -a 256 "$archive")"
actual="${actual%% *}"
if [[ "$actual" != "$expected" ]]; then
  echo 'Runtime checksum mismatch. Setup will not run this download.'
  exit 1
fi
echo 'Download checksum verified. Creating the app…'
/usr/bin/ditto -x -k "$archive" "$work_dir/runtime"
bundle="$work_dir/runtime/Electron.app"
[[ -d "$bundle/Contents/Resources" ]]
/usr/bin/ditto "$source_dir/app" "$bundle/Contents/Resources/app"
/bin/cp "$source_dir/app/icon.icns" "$bundle/Contents/Resources/starfm.icns"
/usr/libexec/PlistBuddy -c 'Set :CFBundleIconFile starfm.icns' "$bundle/Contents/Info.plist" 2>/dev/null || \
  /usr/libexec/PlistBuddy -c 'Add :CFBundleIconFile string starfm.icns' "$bundle/Contents/Info.plist"
/usr/libexec/PlistBuddy -c 'Set :CFBundleName StarFM Riga' "$bundle/Contents/Info.plist"
/usr/libexec/PlistBuddy -c 'Set :CFBundleDisplayName StarFM Riga' "$bundle/Contents/Info.plist" 2>/dev/null || \
  /usr/libexec/PlistBuddy -c 'Add :CFBundleDisplayName string StarFM Riga' "$bundle/Contents/Info.plist"
/usr/libexec/PlistBuddy -c 'Set :CFBundleIdentifier local.starfm.riga.notifier' "$bundle/Contents/Info.plist"
/usr/libexec/PlistBuddy -c 'Set :CFBundleShortVersionString 1.8' "$bundle/Contents/Info.plist"
/usr/libexec/PlistBuddy -c 'Set :CFBundleVersion 1.8.0' "$bundle/Contents/Info.plist"
# Local ad-hoc signing makes this modified app internally consistent. This is
# not an Apple Developer ID signature or notarization and changes no OS policy.
/usr/bin/codesign --force --deep --sign - "$bundle"
/usr/bin/codesign --verify --deep --strict "$bundle"
# Stage beside the destination so replacing the bundle is a same-volume rename.
stage_dir="$(/usr/bin/mktemp -d "$HOME/Applications/.starfm-stage.XXXXXX")"
candidate="$stage_dir/StarFM Riga.app"
/usr/bin/ditto "$bundle" "$candidate"
/usr/bin/codesign --verify --deep --strict "$candidate"
if [[ "$updating" == 1 ]]; then
  echo 'The update is ready. Asking the installed StarFM app to quit…'
  /usr/bin/osascript -l JavaScript "$source_dir/stop-installed.js" "$destination"
fi
backup_root="$HOME/Applications/StarFM Riga Backups"
/bin/mkdir -p "$backup_root"
backup="$backup_root/StarFM Riga-before-v1.8-$(/bin/date +%Y%m%d-%H%M%S)-$$.app"
starfm_swap_app "$candidate" "$destination" "$backup"
/usr/bin/codesign --verify --deep --strict "$destination"
/usr/bin/open "$destination"
if [[ "$updating" == 1 ]]; then
  echo "Updated to v1.8. Previous app backup: $backup"
else
  echo 'Installed v1.8.'
fi
# Installation completed. Retain the backup; later failures must not roll back.
backup=''
echo "Done: $destination"
echo 'Look for the star icon in the menu bar. The connection window hides after song data arrives.'
echo 'You can close this Terminal window. Nothing was added to login items.'
echo 'Temporary downloads are left in the macOS temporary directory for normal system cleanup.'
