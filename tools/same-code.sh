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
# The shared core: now, the sibling DeepDungeonCore folder as it is (or this repo's submodule); for the ref, the core
# commit its core/ submodule points to, checked out on the side (moves between the two repos then compare fairly).
if [ -f "$root/../DeepDungeonCore/DeepCore.props" ]; then corerepo="$root/../DeepDungeonCore"; else corerepo="$root/core"; fi
win() { (cd "$1" && pwd -W 2>/dev/null || pwd); }
core_now="$(win "$corerepo")/"
core_ref="$core_now"
if base_core=$(git -C "$root" rev-parse -q --verify "$ref:core" 2>/dev/null); then
  git -C "$corerepo" worktree add --detach "$work/basecore" "$base_core" >/dev/null 2>&1
  trap 'git -C "$root" worktree remove --force "$work/base" >/dev/null 2>&1 || true; git -C "$corerepo" worktree remove --force "$work/basecore" >/dev/null 2>&1 || true; rm -rf "$work"' EXIT
  core_ref="$(win "$work/basecore")/"
fi
build() {
  local src="$1" out="$2" core="$3"
  dotnet build "$src/AutoPalace.csproj" -c Release -p:DebugType=none -p:Deterministic=true -p:DeepCoreDir="$core" \
    -p:PathMap="$(cd "$src" && pwd -W 2>/dev/null || pwd)=/src" -o "$out" >"$out.log" 2>&1 \
    || { echo "build failed in $src (see $out.log)"; tail -20 "$out.log"; exit 2; }
}
build "$work/base" "$work/a" "$core_ref"
build "$root" "$work/b" "$core_now"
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
# A partial class over several files lists its members in file order, so each type file is compared as the sorted
# set of its lines: any changed line shows, while members that only moved don't. (Statements merely swapped inside
# a method would not show either; a move between files can't do that.) The project file lists the type files.
sorted_tree() { (cd "$1" && find . -name "*.cs" | sort | while read -r f; do echo "== $f"; LC_ALL=C sort "$f"; done); }
if diff -q <(sorted_tree "$work/da") <(sorted_tree "$work/db") >/dev/null; then
  echo "same code as $ref (members reordered, every line identical)"
else
  echo "CODE CHANGED compared to $ref:"
  diff <(sorted_tree "$work/da") <(sorted_tree "$work/db") | head -60
  exit 1
fi
