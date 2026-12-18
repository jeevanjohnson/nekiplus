param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$OsuFolder
)

$ErrorActionPreference = 'Stop'

# neki loads OpenTK and the osu! libraries from the osu! folder, so this check does the same.
Add-Type -TypeDefinition @"
using System;
using System.IO;
using System.Reflection;
public static class OsuFolderResolver
{
    public static void Use(string folder)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (sender, request) =>
        {
            string path = Path.Combine(folder, new AssemblyName(request.Name).Name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
    }
}
"@
[OsuFolderResolver]::Use($OsuFolder)
$assembly = [Reflection.Assembly]::LoadFrom($Exe)
$runtime = [Reflection.Assembly]::LoadFrom((Join-Path (Split-Path $Exe) 'NekiPlus.Runtime.dll'))
$all = [Reflection.BindingFlags]'Public, NonPublic, Instance, Static, DeclaredOnly'
$failures = 0

function Write-Result([string]$name, [bool]$passed, [string]$detail) {
    $mark = if ($passed) { 'PASS' } else { 'FAIL'; $script:failures++ }
    "$mark $name $detail"
}

function Test-Jit([Reflection.MethodBase]$method, [string]$label) {
    try {
        [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($method.MethodHandle)
        Write-Result "jit $label" $true ''
    } catch {
        Write-Result "jit $label" $false $_.Exception.InnerException.Message
    }
}

function Test-WholeType([Type]$type, [string]$label) {
    $methods = $type.GetMethods($all) | Where-Object { $_.GetMethodBody() -ne $null -and -not $_.IsGenericMethodDefinition }
    $broken = 0
    foreach ($method in $methods) {
        try { [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($method.MethodHandle) } catch { $broken++ }
    }
    Write-Result "jit every $label method" ($broken -eq 0) "($($methods.Count) methods, $broken failed)"
}

$types = $assembly.GetTypes()
$rowContract = $runtime.GetType('NekiPlus.Runtime.IScoreboardRow')
$scoreContract = $runtime.GetType('NekiPlus.Runtime.INekiScore')
$row = $types | Where-Object { $rowContract.IsAssignableFrom($_) -and -not $rowContract.IsAssignableFrom($_.BaseType) } | Select-Object -First 1
Write-Result 'scoreboard row implements IScoreboardRow' ($null -ne $row) "$($row.Name)"
$score = $types | Where-Object { $scoreContract.IsAssignableFrom($_) -and -not $scoreContract.IsAssignableFrom($_.BaseType) } | Select-Object -First 1

foreach ($name in 'get_Score', 'get_IsPersonalBest', 'ShowPp', 'ShowScore', 'ShowRank') {
    $method = $row.GetMethod($name, $all)
    if ($null -eq $method) { Write-Result "row has $name" $false ''; continue }
    Test-Jit $method "row.$name"
}
Test-WholeType $row 'scoreboard row'

# The player screen is the one type that keeps the player's own scoreboard row in a field.
$player = $types | Where-Object { $_.GetFields($all) | Where-Object { $_.FieldType -eq $row } } | Select-Object -First 1
Write-Result 'player screen found' ($null -ne $player) "$($player.Name)"
Test-WholeType $player 'player screen'

$showPp = $runtime.GetType('NekiPlus.Runtime.InGameScoreboard').GetMethod('ShowPp').MakeGenericMethod($score)
Test-Jit $showPp 'InGameScoreboard.ShowPp on real scores'

$made = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($row)
$scoreField = $row.GetFields($all) | Where-Object { $_.FieldType -eq $score } | Select-Object -First 1
$realScore = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($score)
$scoreField.SetValue($made, $realScore)
$read = $rowContract.GetProperty('Score').GetValue($made)
Write-Result 'row Score reads the row score' ([object]::ReferenceEquals($read, $realScore)) ''
$isBest = $rowContract.GetProperty('IsPersonalBest').GetValue($made)
Write-Result 'uncounted row is the personal best' ($isBest -eq $true) "$isBest"

"failures=$failures"
exit $failures
