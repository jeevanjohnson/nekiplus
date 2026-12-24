param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$OsuFolder,
    [string]$Config,
    [string]$Cases
)

# With -Config (a neki config that holds an osu! API key) and -Cases (scores whose real place is known),
# it also asks the real osu! API through the patched neki's own client.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '../../backup-global-rank/checks/osu-folder.ps1')
[OsuFolderResolver]::Use($OsuFolder)
$runtime = [Reflection.Assembly]::LoadFrom((Join-Path (Split-Path $Exe) 'NekiPlus.Runtime.dll'))
$assembly = [Reflection.Assembly]::LoadFrom($Exe)
$all = [Reflection.BindingFlags]'Public, NonPublic, Instance, Static, DeclaredOnly'
$failures = 0

function Write-Result([string]$name, [bool]$passed, [string]$detail) {
    $mark = if ($passed) { 'PASS' } else { 'FAIL'; $script:failures++ }
    "$mark $name $detail"
}

function Test-Calls($method, [string]$wanted) {
    $body = $method.GetMethodBody()
    if (-not $body) { return $false }
    $il = $body.GetILAsByteArray()
    for ($i = 0; $i -lt $il.Length - 4; $i++) {
        if ($il[$i] -ne 0x28) { continue }
        try { $called = $method.Module.ResolveMethod([BitConverter]::ToInt32($il, $i + 1)) } catch { continue }
        if ("$($called.DeclaringType.Name).$($called.Name)" -eq $wanted) { return $true }
    }
    return $false
}

$rows = @($assembly.GetTypes() | ForEach-Object { $_.GetMethods($all) } | Where-Object { Test-Calls $_ 'MapPlace.Label' })
Write-Result 'neki asks for a place in one row' ($rows.Count -eq 1) ''
try {
    [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($rows[0].MethodHandle)
    Write-Result 'jit leaderboard row' $true ''
} catch { Write-Result 'jit leaderboard row' $false $_.Exception.Message }

if ($Config -and $Cases) {
    Add-Type -AssemblyName System.Security
    $settings = @{}
    Get-Content $Config | ForEach-Object { $name, $value = $_ -split ' = ', 2; if ($value) { $settings[$name] = $value.Trim() } }
    $sealed = [Convert]::FromBase64String($settings['OsuApiClientSecret'].Substring('dpapi:'.Length))
    $secret = [Text.Encoding]::UTF8.GetString([Security.Cryptography.ProtectedData]::Unprotect($sealed, $null, 'CurrentUser'))
    $get = $assembly.GetTypes() | ForEach-Object { $_.GetMethod('NekiPlusGet', $all) } | Where-Object { $_ } | Select-Object -First 1
    $setKey = @($get.DeclaringType.GetMethods($all) | Where-Object {
        $_.ReturnType -eq [void] -and (($_.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ' ') -eq 'String String' })[0]
    [void]$setKey.Invoke($null, @($settings['OsuApiClientId'], $secret))
    $script:asked = 0
    $ask = [Func[string, string]] { param($url) $script:asked++; Start-Sleep -Milliseconds 1100; $get.Invoke($null, @([string]$url)) }
    $search = New-Object NekiPlus.Runtime.Places.PlaceSearch($ask)
    $list = Get-Content $Cases -Raw | ConvertFrom-Json
    $near = 0
    $modes = 'osu', 'taiko', 'fruits', 'mania'
    foreach ($case in $list) {
        $last = New-Object NekiPlus.Runtime.Places.KnownPlace([long]$case.last, 100)
        $question = New-Object NekiPlus.Runtime.Places.PlaceQuestion([int]$case.map, [Array]::IndexOf($modes, [string]$case.mode), [long]$case.points, [int]$case.total, $last)
        $guess = $search.Find($question)
        $times = [Math]::Max($guess / $case.place, $case.place / $guess)
        if ($times -le 1.5) { $near++ }
        "  map $($case.map): real #$($case.place), shown $([NekiPlus.Runtime.Places.PlaceGuess]::Text($guess, $case.total)) (x{0:0.00})" -f $times
    }
    Write-Result 'at least 80% within 1.5x of the real place' ($near -ge 0.8 * $list.Count) "($near of $($list.Count), $([Math]::Round($script:asked / $list.Count, 1)) requests each)"
}
"failures=$failures"
if ($failures -gt 0) { exit 1 }
