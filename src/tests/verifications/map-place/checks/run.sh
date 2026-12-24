#!/usr/bin/env bash
set -u

here="$(cd "$(dirname "$0")" && pwd)"
root="$here/../../../.."
original="${ORIGINAL_EXE:-$(cygpath -m "$LOCALAPPDATA")/Programs/neki/neki.exe}"
osu_folder="${OSU_FOLDER:-$(cygpath -m "$LOCALAPPDATA")/osu!}"
evidence="$1"
config="${2:-}"
cases="${3:-}"
work="$(mktemp -d)"
powershell="$WINDIR/SysWOW64/WindowsPowerShell/v1.0/powershell.exe"
mkdir -p "$evidence"

dotnet build -c Release "$root/NekiAvatarPatch.Cli" > "$evidence/build.txt" 2>&1
dotnet run -c Release --no-build --project "$root/NekiAvatarPatch.Cli" -- \
  patch "$original" "$work/neki.exe" > "$evidence/patch.txt" 2>&1
cp "$root/NekiPlus.Runtime/bin/Release/net48/NekiPlus.Runtime.dll" "$work/"

options=(-Exe "$(cygpath -w "$work/neki.exe")" -OsuFolder "$(cygpath -w "$osu_folder")")
if [ -n "$cases" ]; then
  options+=(-Config "$(cygpath -w "$config")" -Cases "$(cygpath -w "$cases")")
fi
"$powershell" -NoProfile -ExecutionPolicy Bypass \
  -File "$(cygpath -w "$here/place-check.ps1")" "${options[@]}" 2>&1 | tee "$evidence/place-check.txt"
status="${PIPESTATUS[0]}"
rm -rf "$work"
exit "$status"
