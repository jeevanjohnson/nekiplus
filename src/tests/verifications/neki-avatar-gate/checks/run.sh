#!/usr/bin/env bash
set -u

here="$(cd "$(dirname "$0")" && pwd)"
root="$here/../../../.."
original="${ORIGINAL_EXE:-C:/Users/jeeva/AppData/Local/Programs/neki/neki.exe}"
patched="${PATCHED_EXE:-C:/Users/jeeva/Desktop/Neki Tailored/game/neki.exe}"
evidence="$1"
mkdir -p "$evidence"

patcher() {
  dotnet run -c Release --project "$root/NekiAvatarPatch.Cli" -- "$@"
}

token() {
  grep "^$2=" <<< "$1" | cut -d= -f2 | tr -d '\r'
}

run_gate_check() {
  local exe="$1" build="$2"
  local tokens
  tokens="$(patcher locate "$exe")"
  echo "$tokens" > "$evidence/$build-tokens.txt"
  "$WINDIR/SysWOW64/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -ExecutionPolicy Bypass \
    -File "$(cygpath -w "$here/gate-check.ps1")" \
    -Exe "$exe" \
    -GateToken "$(( $(token "$tokens" gate) ))" \
    -DownloadToken "$(( $(token "$tokens" download) ))" \
    -Build "$build" > "$evidence/$build-gate.txt" 2>&1
  echo "exit=$?" >> "$evidence/$build-gate.txt"
}

run_owner_check() {
  local exe="$1"
  local tokens
  tokens="$(patcher locate "$exe")"
  "$WINDIR/SysWOW64/WindowsPowerShell/v1.0/powershell.exe" -NoProfile -ExecutionPolicy Bypass \
    -File "$(cygpath -w "$here/owner-check.ps1")" \
    -Exe "$exe" \
    -OwnerToken "$(( $(token "$tokens" owner) ))" \
    -UserFieldToken "$(( $(token "$tokens" userField) ))" \
    -IdFieldToken "$(( $(token "$tokens" idField) ))" \
    -LocalUserFieldToken "$(( $(token "$tokens" localUserField) ))" \
    -UserNameFieldToken "$(( $(token "$tokens" userNameField) ))" \
    -ScoreNameFieldToken "$(( $(token "$tokens" scoreNameField) ))" \
    > "$evidence/patched-owner.txt" 2>&1
  echo "exit=$?" >> "$evidence/patched-owner.txt"
}

run_gate_check "$patched" patched
run_gate_check "$original" original
run_owner_check "$patched"

tail -n 2 "$evidence/patched-gate.txt" "$evidence/original-gate.txt" "$evidence/patched-owner.txt"
