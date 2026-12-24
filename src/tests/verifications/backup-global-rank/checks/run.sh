#!/usr/bin/env bash
set -u

here="$(cd "$(dirname "$0")" && pwd)"
root="$here/../../../.."
original="${ORIGINAL_EXE:-$(cygpath -m "$LOCALAPPDATA")/Programs/neki/neki.exe}"
osu_folder="${OSU_FOLDER:-$(cygpath -m "$LOCALAPPDATA")/osu!}"
evidence="$1"
work="$(mktemp -d)"
powershell="$WINDIR/SysWOW64/WindowsPowerShell/v1.0/powershell.exe"
mkdir -p "$evidence" "$work/patched" "$work/original"

run_check() {
  local script="$1"
  shift
  "$powershell" -NoProfile -ExecutionPolicy Bypass \
    -File "$(cygpath -w "$here/$script.ps1")" "$@" > "$evidence/$script$suffix.txt" 2>&1
  echo "exit=$?" >> "$evidence/$script$suffix.txt"
  cat "$evidence/$script$suffix.txt"
}

dotnet build -c Release "$root/NekiAvatarPatch.Cli" > "$evidence/build.txt" 2>&1
dotnet run -c Release --no-build --project "$root/NekiAvatarPatch.Cli" -- \
  patch "$original" "$work/patched/neki.exe" > "$evidence/patch.txt" 2>&1
cp "$root/NekiPlus.Runtime/bin/Release/net48/NekiPlus.Runtime.dll" "$work/patched/"
cp "$original" "$work/original/neki.exe"

suffix="-patched"
run_check lookup-check -Exe "$(cygpath -w "$work/patched/neki.exe")" -OsuFolder "$(cygpath -w "$osu_folder")"
suffix="-original"
run_check lookup-check -Exe "$(cygpath -w "$work/original/neki.exe")" -OsuFolder "$(cygpath -w "$osu_folder")" -Original
rm -rf "$work"
