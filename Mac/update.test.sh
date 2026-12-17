#!/bin/bash
set -euo pipefail
source "$(cd "$(dirname "$0")" && pwd)/update-lib.sh"
test_root="$(mktemp -d "${TMPDIR:-/tmp/}starfm-update-test.XXXXXX")"
echo "Test files: $test_root"
mkdir -p "$test_root/fresh/new.app" "$test_root/update/new.app" "$test_root/update/live.app"
echo new > "$test_root/fresh/new.app/version"
starfm_swap_app "$test_root/fresh/new.app" "$test_root/fresh/live.app" "$test_root/fresh/backup.app"
[[ "$(cat "$test_root/fresh/live.app/version")" == new && ! -e "$test_root/fresh/backup.app" ]]
echo new > "$test_root/update/new.app/version"
echo old > "$test_root/update/live.app/version"
starfm_swap_app "$test_root/update/new.app" "$test_root/update/live.app" "$test_root/update/backup.app"
[[ "$(cat "$test_root/update/live.app/version")" == new && "$(cat "$test_root/update/backup.app/version")" == old ]]
starfm_restore_app "$test_root/update/live.app" "$test_root/update/backup.app" "$test_root/update/failed.app"
[[ "$(cat "$test_root/update/live.app/version")" == old && "$(cat "$test_root/update/failed.app/version")" == new ]]
# A simulated rename failure must put the old app back.
mkdir -p "$test_root/failure/new.app" "$test_root/failure/live.app"
echo old > "$test_root/failure/live.app/version"
mv() { if [[ "$1" == "$test_root/failure/new.app" ]]; then return 1; fi; command mv "$@"; }
if starfm_swap_app "$test_root/failure/new.app" "$test_root/failure/live.app" "$test_root/failure/backup.app"; then
  echo 'FAIL: simulated rename failure was accepted'; exit 1
fi
unset -f mv
[[ "$(cat "$test_root/failure/live.app/version")" == old && ! -e "$test_root/failure/backup.app" ]]
# A previously existing backup must never be overwritten.
mkdir -p "$test_root/collision/new.app" "$test_root/collision/live.app" "$test_root/collision/backup.app"
echo original > "$test_root/collision/live.app/version"
if starfm_swap_app "$test_root/collision/new.app" "$test_root/collision/live.app" "$test_root/collision/backup.app"; then
  echo 'FAIL: existing backup was accepted'; exit 1
fi
[[ "$(cat "$test_root/collision/live.app/version")" == original ]]
echo 'PASS: fresh install, upgrade, rollback, failed swap recovery, and backup collision protection.'
