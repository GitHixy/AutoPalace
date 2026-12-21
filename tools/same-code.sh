#!/usr/bin/env bash
# Proves a change touched only comments and whitespace: builds the plugin at a git ref and as it is now, with no
# debug info and a deterministic build, and compares the two dlls byte for byte.
#
#   tools/same-code.sh [ref]      (ref defaults to HEAD)
#
# "same code" means the compiled plugin is identical. Any code change, even one character in a string, shows up.
set -euo pipefail
ref="${1:-HEAD}"
root="$(cd "$(dirname "$0")/.." && pwd)"
work="$(mktemp -d)"
trap 'git -C "$root" worktree remove --force "$work/base" >/dev/null 2>&1 || true; rm -rf "$work"' EXIT
git -C "$root" worktree add --detach "$work/base" "$ref" >/dev/null 2>&1
build() {
  local src="$1" out="$2"
  dotnet build "$src/AutoPalace.csproj" -c Release -p:DebugType=none -p:Deterministic=true \
    -p:PathMap="$(cd "$src" && pwd -W 2>/dev/null || pwd)=/src" -o "$out" >"$out.log" 2>&1 \
    || { echo "build failed in $src (see $out.log)"; tail -20 "$out.log"; exit 2; }
}
build "$work/base" "$work/a"
build "$root" "$work/b"
if cmp -s "$work/a/AutoPalace.dll" "$work/b/AutoPalace.dll"; then
  echo "same code as $ref"
else
  echo "CODE CHANGED compared to $ref"
  exit 1
fi
