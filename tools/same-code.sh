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
# Both builds take the shared core from the same place: the sibling DeepDungeonCore folder, or this repo's submodule.
if [ -f "$root/../DeepDungeonCore/DeepCore.props" ]; then core="$root/../DeepDungeonCore/"; else core="$root/core/"; fi
core="$(cd "$core" && pwd -W 2>/dev/null || pwd)/"
build() {
  local src="$1" out="$2"
  dotnet build "$src/AutoPalace.csproj" -c Release -p:DebugType=none -p:Deterministic=true -p:DeepCoreDir="$core" \
    -p:PathMap="$(cd "$src" && pwd -W 2>/dev/null || pwd)=/src" -o "$out" >"$out.log" 2>&1 \
    || { echo "build failed in $src (see $out.log)"; tail -20 "$out.log"; exit 2; }
}
build "$work/base" "$work/a"
build "$root" "$work/b"
if cmp -s "$work/a/AutoPalace.dll" "$work/b/AutoPalace.dll"; then
  echo "same code as $ref"
  exit 0
fi
# Moving files between the plugin and the shared core changes the order types are emitted in, not the code: compare
# the decompiled code type by type (ilspycmd, from ILSPYCMD or the PATH), which doesn't depend on that order.
ilspy="${ILSPYCMD:-$(command -v ilspycmd || true)}"
if [ -z "$ilspy" ]; then
  echo "CODE CHANGED compared to $ref (byte compare; set ILSPYCMD to compare the code type by type)"
  exit 1
fi
"$ilspy" -p -o "$work/da" "$work/a/AutoPalace.dll" >/dev/null 2>&1
"$ilspy" -p -o "$work/db" "$work/b/AutoPalace.dll" >/dev/null 2>&1
# The project file lists the type files, so it differs when they're reordered: compare the code only.
if diff -r -q -x "*.csproj" "$work/da" "$work/db" >/dev/null; then
  echo "same code as $ref (types reordered, every type identical)"
else
  echo "CODE CHANGED compared to $ref:"
  diff -r -x "*.csproj" "$work/da" "$work/db" | head -60
  exit 1
fi
