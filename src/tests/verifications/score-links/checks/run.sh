#!/usr/bin/env bash
set -u

here="$(cd "$(dirname "$0")" && pwd)"
root="$here/../../../.."
original="${ORIGINAL_EXE:-C:/Users/jeeva/AppData/Local/Programs/neki/neki.exe}"
osu_folder="${OSU_FOLDER:-C:/Users/jeeva/AppData/Local/osu!}"
evidence="$1"
work="$(mktemp -d)"
mkdir -p "$evidence"

dotnet build -c Release "$root/NekiAvatarPatch.Cli" > "$evidence/build.txt" 2>&1
dotnet run -c Release --no-build --project "$root/NekiAvatarPatch.Cli" -- patch "$original" "$work/neki.exe" > "$evidence/patch.txt" 2>&1
cp "$root/NekiPlus.Runtime/bin/Release/net48/NekiPlus.Runtime.dll" "$work/"

check() {
  "$WINDIR/SysWOW64/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -ExecutionPolicy Bypass \
    -File "$(cygpath -w "$here/link-check.ps1")" -Exe "$(cygpath -w "$1")" \
    -OsuFolder "$(cygpath -w "$osu_folder")" > "$2" 2>&1
  echo "exit=$?" >> "$2"
}
check "$original" "$evidence/control-original.txt"
check "$work/neki.exe" "$evidence/patched.txt"
echo "control: $(grep failures= "$evidence/control-original.txt")"
cat "$evidence/patched.txt"
rm -rf "$work"
