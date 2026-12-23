param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$OsuFolder
)

$ErrorActionPreference = 'Stop'

# neki loads OpenTK and the osu! libraries from the osu! folder, so this check does the same.
# The handler is C#: a PowerShell handler re-enters itself while it loads.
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
Add-Type -TypeDefinition @"
public static class PpFallback
{
    public static double? None<T>(T score) { return null; }
}
"@
$assembly = [Reflection.Assembly]::LoadFrom($Exe)
$all = [Reflection.BindingFlags]'Public, NonPublic, Instance, Static, DeclaredOnly'
$failures = 0

function Write-Result([string]$name, [bool]$passed, [string]$detail) {
    $mark = if ($passed) { 'PASS' } else { 'FAIL'; $script:failures++ }
    "$mark $name $detail"
}

function Read-FieldToken([Reflection.MethodInfo]$method, [byte]$opcode) {
    $il = $method.GetMethodBody().GetILAsByteArray()
    for ($i = 0; $i -lt $il.Length - 4; $i++) {
        if ($il[$i] -eq $opcode) { return $method.Module.ResolveField([BitConverter]::ToInt32($il, $i + 1)) }
    }
    throw "no field opcode $opcode in $($method.Name)"
}

$types = $assembly.GetTypes()
$contract = $types | ForEach-Object { $_.GetInterfaces() } | Where-Object { $_.FullName -eq 'NekiPlus.Runtime.INekiScore' } | Select-Object -First 1
$score = $types | Where-Object { $_.GetInterfaces() -contains $contract -and $_.BaseType.GetInterfaces() -notcontains $contract } | Select-Object -First 1
Write-Result 'score implements INekiScore' ($null -ne $score) "$($score.Name)"

$scoreMethods = 'get_OnlineId', 'get_Points', 'get_Combo', 'get_Player', 'get_PlayerId', 'get_Mode', 'CopyAtRank'
$added = @($types | ForEach-Object { $_.GetMethods($all) } | Where-Object {
    $_.Name -like 'NekiPlus*' -or ($_.DeclaringType -eq $score -and $scoreMethods -contains $_.Name)
})
Write-Result 'added methods found' ($added.Count -eq 34) "($($added.Count))"
foreach ($method in $added) {
    try {
        [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($method.MethodHandle)
        Write-Result "jit $($method.DeclaringType.Name).$($method.Name)" $true ''
    } catch {
        Write-Result "jit $($method.DeclaringType.Name).$($method.Name)" $false $_.Exception.InnerException.Message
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

$byName = @{}
foreach ($method in $added) { $byName[$method.Name] = $method }
Test-WholeType $byName['NekiPlusSyncRankingMenus'].DeclaringType 'song select'
Test-WholeType $byName['NekiPlusAddSettingsSection'].DeclaringType 'options'

foreach ($key in 'NekiPlusRankingByPp', 'NekiPlusShowScoreOnPpBoards') {
    $field = $types | ForEach-Object { $_.GetField($key, $all) } | Where-Object { $_ } | Select-Object -First 1
    Write-Result "setting $key exists" ($null -ne $field) ''
}

$idField = Read-FieldToken $score.GetMethod('get_OnlineId') 0x7B
$rankField = Read-FieldToken $score.GetMethod('CopyAtRank') 0x7D
function New-Score([long]$id, [int]$rank) {
    $made = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($score)
    $idField.SetValue($made, $id)
    $rankField.SetValue($made, $rank)
    return $made
}

$listType = [Collections.Generic.List`1].MakeGenericType($score)
$shownType = [Collections.Generic.Dictionary`2].MakeGenericType($score, [double])
$scores = [Activator]::CreateInstance($listType)
foreach ($pair in @(@(10, 1), @(20, 2), @(30, 3))) { $scores.Add((New-Score $pair[0] $pair[1])) }
$shown = [Activator]::CreateInstance($shownType)
$ppById = [Activator]::CreateInstance([Collections.Generic.Dictionary[long, double]])
$ppById.Add(10, 100.0); $ppById.Add(20, 300.0); $ppById.Add(30, 200.0)

$runtime = [Reflection.Assembly]::LoadFrom((Join-Path (Split-Path $Exe) 'NekiPlus.Runtime.dll'))
$arrange = $runtime.GetType('NekiPlus.Runtime.PpOrder').GetMethod('Arrange').MakeGenericMethod($score)
$ranked = 4
[object[]]$arguments = $scores, $shown, $ppById, $true, 1, $ranked
$result = $arrange.Invoke($null, $arguments)
$order = ($result | ForEach-Object { $idField.GetValue($_) }) -join ','
$ranks = ($result | ForEach-Object { $rankField.GetValue($_) }) -join ','
$kept = ($scores | ForEach-Object { "$($idField.GetValue($_))/$($rankField.GetValue($_))" }) -join ','
Write-Result 'real scores sort by pp' ($order -eq '20,30,10') "order $order"
Write-Result 'copies are renumbered' ($ranks -eq '1,2,3') "ranks $ranks"
Write-Result 'neki list keeps score order and ranks' ($kept -eq '10/1,20/2,30/3') "kept $kept"
Write-Result 'pp shown for every copy' ($shown.Count -eq 3) "count $($shown.Count)"

$comboField = Read-FieldToken $score.GetMethod('get_Combo') 0x7B
$rowScore = $result[0]
$comboField.SetValue($rowScore, 2147)
$rowText = $runtime.GetType('NekiPlus.Runtime.RowText')
[object[]]$arguments = 'Score: 1 (2,147x)', $shown, $rowScore, $false
$line = $rowText.GetMethod('ScoreLine').MakeGenericMethod($score).Invoke($null, $arguments)
Write-Result 'hidden score puts pp on the score line' ($line -eq 'pp: 300 (2,147x)') "line $line"
[object[]]$arguments = "HD`n99.00%`n300pp", $shown, $rowScore, $false
$side = $rowText.GetMethod('SideText').MakeGenericMethod($score).Invoke($null, $arguments)
Write-Result 'hidden score takes pp off the side' ($side -eq "HD`n99.00%") ''

$loved = 7
[object[]]$arguments = $scores, $shown, $ppById, $true, 1, $loved
$same = $arrange.Invoke($null, $arguments)
Write-Result 'loved map keeps neki list' ([object]::ReferenceEquals($same, $scores)) ''

$map = $types | Where-Object { $_.GetNestedTypes($all) | Where-Object { $_.GetField('best', $all).FieldType -eq $score } } | Select-Object -First 1
Test-WholeType $map 'beatmap'

$playerField = Read-FieldToken $score.GetMethod('get_Player') 0x7B
foreach ($row in $result) { $playerField.SetValue($row, "p$($idField.GetValue($row))") }
$playerField.SetValue($result[2], 'me')
$mine = New-Score 99 0
$playerField.SetValue($mine, 'me')
$local = [Activator]::CreateInstance($listType)
$local.Add($mine)
$ppById.Add(99, 250.0)
$funcType = [Func`2].MakeGenericType($score, [Nullable[double]])
$noLocalPp = [Delegate]::CreateDelegate($funcType, [PpFallback].GetMethod('None').MakeGenericMethod($score))
$show = $runtime.GetType('NekiPlus.Runtime.PersonalBest').GetMethod('Show').MakeGenericMethod($score)
[object[]]$arguments = $null, $local, $result, $shown, $ppById, $noLocalPp, $true, 1, $ranked
$best = $show.Invoke($null, $arguments)
$order = ($result | ForEach-Object { $playerField.GetValue($_) }) -join ','
Write-Result 'pp personal best takes its pp place' ($order -eq 'p20,me,p30') "order $order"
Write-Result 'pp personal best is ranked by pp' ($rankField.GetValue($best) -eq 2) "rank $($rankField.GetValue($best))"

$store = $byName['NekiPlusForgetFetchedScores'].DeclaringType
Test-WholeType $store 'score store'
$deleteOne = $store.GetMethods($all) | Where-Object {
    (($_.GetParameters() | ForEach-Object { $_.ParameterType.Name }) -join ',') -eq 'String,String,Boolean'
}
$fetchedScores = $map.GetFields($all) | Where-Object { $_.FieldType -eq $listType }
$mapsType = [Collections.Generic.Dictionary`2].MakeGenericType([string], $map)
$mapsByHash = $types | ForEach-Object { $_.GetFields($all) } | Where-Object { $_.IsStatic -and $_.FieldType -eq $mapsType }
$storeType = [Collections.Generic.Dictionary`2].MakeGenericType([string], $listType)
foreach ($field in $store.GetFields($all) | Where-Object { $_.FieldType -eq $storeType -and -not $_.IsInitOnly }) {
    $field.SetValue($null, [Activator]::CreateInstance($storeType))
}
$maps = [Activator]::CreateInstance($mapsType)
foreach ($hash in 'played', 'other') {
    $made = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($map)
    $fetchedScores.SetValue($made, $scores)
    $maps.Add($hash, $made)
}
@($mapsByHash)[0].SetValue($null, $maps)
[void]$deleteOne.Invoke($null, [object[]]('played', 'score', $false))
[void]$deleteOne.Invoke($null, [object[]]('unknown', 'score', $false))
Write-Result 'delete drops the map''s kept online scores' ($fetchedScores.GetValue($maps['played']).Count -eq 0) ''
Write-Result 'delete keeps other maps'' online scores' ($fetchedScores.GetValue($maps['other']).Count -eq 3) ''
Write-Result 'delete leaves the list on show alone' ($scores.Count -eq 3) "count $($scores.Count)"

"failures=$failures"
exit $failures
