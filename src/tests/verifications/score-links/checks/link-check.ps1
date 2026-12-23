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
Add-Type -Path (Join-Path $PSScriptRoot 'DialogButtons.cs') -ReferencedAssemblies System.Core
$assembly = [Reflection.Assembly]::LoadFrom($Exe)
$all = [Reflection.BindingFlags]'Public, NonPublic, Instance, Static, DeclaredOnly'
$failures = 0

function Write-Result([string]$name, [bool]$passed, [string]$detail) {
    $mark = if ($passed) { 'PASS' } else { 'FAIL'; $script:failures++ }
    "$mark $name $detail"
}

function Get-Texts([Reflection.MethodBase]$method) {
    $il = $method.GetMethodBody().GetILAsByteArray()
    for ($i = 0; $i -lt $il.Length - 4; $i++) {
        if ($il[$i] -eq 0x72) {
            try { $method.Module.ResolveString([BitConverter]::ToInt32($il, $i + 1)) } catch { }
        }
    }
}

$types = $assembly.GetTypes()
$map = @($types | Where-Object { $_.GetNestedTypes($all) | Where-Object { $_.GetField('best', $all) } })[0]
$score = @($map.GetNestedTypes($all) | ForEach-Object { $_.GetField('best', $all) } | Where-Object { $_ })[0].FieldType
$dialog = @($types | ForEach-Object { $_.GetConstructors($all) } | Where-Object {
    $_.GetParameters().Count -eq 1 -and $_.GetParameters()[0].ParameterType -eq $score -and
    (Get-Texts $_) -contains 'Use these mods'
})[0]
$texts = @(Get-Texts $dialog)
Write-Result 'buttons come last, score then profile' `
    (($texts | Select-Object -Last 2) -join ',' -eq 'View score,View profile') ($texts -join ', ')

$broken = 0
$members = @($dialog) + @($dialog.DeclaringType.GetMethods($all))
foreach ($member in $members) {
    try { [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($member.MethodHandle) } catch { $broken++ }
}
Write-Result 'jit every score dialog method' ($broken -eq 0) "($($members.Count) methods, $broken failed)"

# neki's own reader turns one online answer line into a score of the right mode.
$read = @($types | ForEach-Object { $_.GetMethods($all) } | Where-Object {
    $wanted = $_.GetParameters()
    $_.IsStatic -and $_.ReturnType -eq $score -and $wanted.Count -eq 3 -and
    $wanted[0].ParameterType.IsEnum -and $wanted[1].ParameterType -eq [string] -and
    $wanted[2].ParameterType -eq $map
})[0]

function Read-Score([int]$mode, [long]$id, [int]$user) {
    $line = "$id|someone|1000|100|0|0|300|0|0|0|1|0|$user|1|1700000000|1"
    $chosen = [Enum]::ToObject($read.GetParameters()[0].ParameterType, $mode)
    return $read.Invoke($null, [object[]]($chosen, $line, $null))
}

function Test-Buttons([string]$name, $made, [string[]]$wanted) {
    try {
        $shown = [DialogButtons]::Of($dialog, $made) -join ' | '
        Write-Result $name ($shown -eq ($wanted -join ' | ')) "[$shown]"
    } catch { Write-Result $name $false $_.Exception.Message }
}

$site = 'https://osu.ppy.sh'
$names = 'osu', 'taiko', 'fruits', 'mania'
foreach ($mode in 0..3) {
    $name = $names[$mode]
    $wanted = "View score > $site/scores/$name/4429758207", "View profile > $site/users/124493/$name"
    Test-Buttons "online $name row" (Read-Score $mode 4429758207 124493) $wanted
}
$copyMethod = $score.GetMethod('CopyAtRank')
if ($copyMethod) {
    $copy = $copyMethod.Invoke((Read-Score 1 4429758207 124493), [object[]](, 7))
    Test-Buttons 'pp board copy' $copy `
        "View score > $site/scores/taiko/4429758207", "View profile > $site/users/124493/taiko"
}
Test-Buttons 'no score id' (Read-Score 0 0 124493) "View profile > $site/users/124493/osu"
Test-Buttons 'no user id' (Read-Score 0 5 0) "View score > $site/scores/osu/5"
Test-Buttons 'negative ids' (Read-Score 0 -1 -1) @()
$local = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($score)
Test-Buttons 'play made in neki (no user at all)' $local @()

"failures=$failures"
exit $failures
