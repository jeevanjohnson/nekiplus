#!/usr/bin/env bash
set -u

here="$(cd "$(dirname "$0")" && pwd)"
root="$here/../../../.."
neki="${NEKI_FOLDER:-C:/Users/jeeva/AppData/Local/Programs/neki}"
osu_folder="${OSU_FOLDER:-C:/Users/jeeva/AppData/Local/osu!}"
ffmpeg="${FFMPEG:-$(cygpath -m "$(command -v ffmpeg)")}"
evidence="$1"
replay="$2"
speed="${3:-1}"
work="$(mktemp -d)"
mkdir -p "$evidence"

dotnet build -c Release "$root/NekiAvatarPatch.Cli" > "$evidence/build.txt" 2>&1
dotnet run -c Release --no-build --project "$root/NekiAvatarPatch.Cli" -- \
  patch "$neki/neki.exe" "$work/neki-render.exe" > "$evidence/patch.txt" 2>&1
cp "$root/NekiPlus.Runtime/bin/Release/net48/NekiPlus.Runtime.dll" "$work/"

jit() {
  "$WINDIR/SysWOW64/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -ExecutionPolicy Bypass \
    -File "$(cygpath -w "$here/jit-check.ps1")" -Exe "$(cygpath -w "$1")" \
    -OsuFolder "$(cygpath -w "$osu_folder")"
}
jit "$neki/neki.exe" > "$evidence/jit-original.txt" 2>&1
jit "$work/neki-render.exe" > "$evidence/jit-patched.txt" 2>&1
echo "original: $(tail -1 "$evidence/jit-original.txt")"
echo "patched:  $(tail -1 "$evidence/jit-patched.txt")"

python -X utf8 -I "$here/render_check.py" "$neki" "$(cygpath -w "$osu_folder")" \
  "$(cygpath -w "$work")" "$replay" "$ffmpeg" "$speed" > "$evidence/render-check.txt" 2>&1
echo "exit=$?" >> "$evidence/render-check.txt"
cat "$evidence/render-check.txt"

preview="$(mktemp -d)"
cp "$work/neki-render.exe" "$work/NekiPlus.Runtime.dll" "$preview/"
python -X utf8 -B "$here/preview_check.py" "$neki" "$(cygpath -w "$osu_folder")" \
  "$(cygpath -w "$preview")" "$replay" "$ffmpeg" > "$evidence/preview-check.txt" 2>&1
echo "exit=$?" >> "$evidence/preview-check.txt"
cat "$evidence/preview-check.txt"

dotnet build -c Release "$here/screen-check" > "$evidence/screen-build.txt" 2>&1
screen="$(mktemp -d)"
cp "$work/neki-render.exe" "$work/NekiPlus.Runtime.dll" "$screen/"
python -X utf8 -B "$here/screen_check.py" "$neki" "$(cygpath -m "$osu_folder")" \
  "$(cygpath -m "$screen")" "$replay" "$(cygpath -m "$evidence")/pictures" "$ffmpeg" \
  > "$evidence/screen-check.txt" 2>&1
echo "exit=$?" >> "$evidence/screen-check.txt"
cat "$evidence/screen-check.txt"
rm -rf "$work" "$preview" "$screen"
