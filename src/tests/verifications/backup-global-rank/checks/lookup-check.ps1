param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$OsuFolder,
    [switch]$Original
)

$ErrorActionPreference = 'Stop'

. (Join-Path $PSScriptRoot 'osu-folder.ps1')
[OsuFolderResolver]::Use($OsuFolder)
$assembly = [Reflection.Assembly]::LoadFrom($Exe)
$all = [Reflection.BindingFlags]'Public, NonPublic, Instance, Static, DeclaredOnly'
$failures = 0
$modes = 'osu', 'taiko', 'fruits', 'mania'

function Write-Result([string]$name, [bool]$passed, [string]$detail) {
    $mark = if ($passed) { 'PASS' } else { 'FAIL'; $script:failures++ }
    "$mark $name $detail"
}

# The lookup is the type that keeps the pattern for "rank" and answers with a closure on a background thread.
function Find-Lookup {
    foreach ($type in $assembly.GetTypes()) {
        $pattern = $type.GetFields($all) | Where-Object { $_.IsStatic -and $_.FieldType -eq [Text.RegularExpressions.Regex] }
        $get = $type.GetMethod('Get', $all)
        if ($pattern -and $get -and $get.ReturnType -eq [Nullable[int]] -and $get.GetParameters().Count -eq 3) {
            [Runtime.CompilerServices.RuntimeHelpers]::RunClassConstructor($type.TypeHandle)
            if ("$(@($pattern)[0].GetValue($null))" -match 'rank') { return $type }
        }
    }
}

# Without a data folder neki would write next to powershell.exe.
$folders = $assembly.GetTypes() | Where-Object { $_.GetProperty('DataDirectory', $all) -and $_.GetProperty('InstallDirectory', $all) }
$data = Join-Path (Split-Path $Exe) 'data'
foreach ($name in 'InstallDirectory', 'DataDirectory') {
    $folder = if ($name -eq 'DataDirectory') { $data } else { Split-Path $Exe }
    @($folders)[0].GetProperty($name, $all).GetSetMethod($true).Invoke($null, [object[]]@([string]$folder))
}

$lookup = Find-Lookup
$closure = $lookup.GetNestedTypes($all) | Where-Object { $_.GetField('key', $all) } | Select-Object -First 1
$work = $closure.GetMethods($all) | Where-Object { $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType -eq [object] }
$answers = $lookup.GetFields($all) | Where-Object {
    $_.FieldType.IsGenericType -and $_.FieldType.GetGenericArguments().Count -eq 2 -and
    $_.FieldType.GetGenericArguments()[1].DeclaringType -eq $lookup }

function Get-Rank([double]$pp, [int]$mode) {
    $key = [long][Math]::Round($pp * 100) * 4 + $mode
    $question = [Activator]::CreateInstance($closure, $true)
    $closure.GetField('key', $all).SetValue($question, $key)
    [void]$work.Invoke($question, @($null))
    $kept = $answers.GetValue($null)
    if (-not $kept.ContainsKey($key)) { return $null }
    $answer = $kept[$key]
    return ($answer.GetType().GetFields($all) | Where-Object { $_.FieldType -eq [int] }).GetValue($answer)
}

try {
    [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($work.MethodHandle)
    Write-Result 'jit rank lookup' $true ''
} catch { Write-Result 'jit rank lookup' $false $_.Exception.Message }

$online = Get-Rank 5000 0
Write-Result 'online rank comes from the server' ($online -gt 50000 -and $online -lt 200000) "(5,000pp -> #$online)"

[Net.WebRequest]::DefaultWebProxy = New-Object Net.WebProxy('http://127.0.0.1:9')
if ($Original) {
    $rank = Get-Rank 5100 0
    Write-Result 'control: the unpatched neki has no rank when blocked' ($null -eq $rank) "(#$rank)"
    "failures=$failures"
    if ($failures -gt 0) { exit 1 }
    exit 0
}

$runtime = [Reflection.Assembly]::LoadFrom((Join-Path (Split-Path $Exe) 'NekiPlus.Runtime.dll'))
$backup = $runtime.GetType('NekiPlus.Runtime.Ranks.BackupRank')
$saved = @(Get-ChildItem (Join-Path $data 'stats') -Filter 'nekiplus.ranks.json')
Write-Result 'the server''s points are saved beside the copy' ($saved.Count -eq 1) "$(if ($saved) { Get-Content $saved[0].FullName -Raw })"
Write-Result 'a server rank may be saved as best rank' ($backup::RankToSave($online, 5000) -eq $online) ''

for ($mode = 0; $mode -lt 4; $mode++) {
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $rank = Get-Rank 5100 $mode
    $detail = "(5,100pp -> #$rank in $($clock.ElapsedMilliseconds) ms)"
    Write-Result "blocked, $($modes[$mode]) still has a rank" ($rank -gt 0) $detail
    Write-Result "$($modes[$mode]) estimate is not saved as best rank" ($rank -gt 0 -and $backup::RankToSave($rank, 5100) -eq 0) ''
    if ($mode -gt 0) {
        Write-Result "$($modes[$mode]) does not wait for the server" ($clock.ElapsedMilliseconds -lt 500) ''
    }
}

$shown = $assembly.GetTypes() | ForEach-Object { $_.GetMethods($all) } | Where-Object {
    $_.IsStatic -and $_.GetParameters().Count -eq 2 -and $_.GetMethodBody() } | Where-Object {
    $il = $_.GetMethodBody().GetILAsByteArray(); $method = $_; $found = $false
    for ($i = 0; $i -lt $il.Length - 4 -and -not $found; $i++) {
        if ($il[$i] -ne 0x28) { continue }
        try { $found = $method.Module.ResolveMethod([BitConverter]::ToInt32($il, $i + 1)).Name -eq 'RankToSave' } catch { }
    }
    $found }
Write-Result 'neki checks the rank where it saves the best one' (@($shown).Count -eq 1) ''
try {
    [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod(@($shown)[0].MethodHandle)
    Write-Result 'jit best rank save' $true ''
} catch { Write-Result 'jit best rank save' $false $_.Exception.Message }

"failures=$failures"
if ($failures -gt 0) { exit 1 }
