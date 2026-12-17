#!/bin/bash
# File operations only; sourced by setup and exercised by update.test.sh.
starfm_swap_app() {
  local candidate="$1" destination="$2" backup="$3"
  [[ -d "$candidate" && ! -L "$candidate" && ! -e "$backup" && ! -L "$backup" ]] || return 1
  if [[ -e "$destination" || -L "$destination" ]]; then
    [[ -d "$destination" && ! -L "$destination" ]] || return 1
    mv "$destination" "$backup" || return 1
  fi
  if mv "$candidate" "$destination"; then return 0; fi
  # Restore the original immediately if replacing the bundle failed.
  if [[ -d "$backup" && ! -e "$destination" && ! -L "$destination" ]]; then
    mv "$backup" "$destination" || return 1
  fi
  return 1
}
starfm_restore_app() {
  local destination="$1" backup="$2" failed="$3"
  [[ -d "$backup" && ! -L "$backup" && ! -e "$failed" && ! -L "$failed" ]] || return 1
  if [[ -e "$destination" || -L "$destination" ]]; then
    [[ -d "$destination" && ! -L "$destination" ]] || return 1
    mv "$destination" "$failed" || return 1
  fi
  mv "$backup" "$destination"
}
