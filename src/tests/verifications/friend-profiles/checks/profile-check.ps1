param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [Parameter(Mandatory = $true)][string]$OsuFolder
)

$ErrorActionPreference = 'Stop'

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
Add-Type -Path (Join-Path $PSScriptRoot 'ProfileTail.cs')
$assembly = [Reflection.Assembly]::LoadFrom($Exe)
$all = [Reflection.BindingFlags]'Public, NonPublic, Instance, Static, DeclaredOnly'
$failures = 0

function Write-Result([string]$name, [bool]$passed, [string]$detail) {
    $mark = if ($passed) { 'PASS' } else { 'FAIL'; $script:failures++ }
    "$mark $name $detail"
}

function Get-CalledNames([Reflection.MethodBase]$method) {
    $il = $method.GetMethodBody().GetILAsByteArray()
    $names = @()
    for ($i = 0; $i -lt $il.Length - 4; $i++) {
        if ($il[$i] -eq 0x28 -or $il[$i] -eq 0x6F) {
            try {
                $called = $method.Module.ResolveMethod([BitConverter]::ToInt32($il, $i + 1))
                $names += "$($called.DeclaringType.Name).$($called.Name)"
            } catch { }
        }
    }
    return $names
}

$types = $assembly.GetTypes()
$withBodies = @($types | ForEach-Object { $_.GetMethods($all) } | Where-Object { $_.GetMethodBody() })
$switch = @($withBodies | Where-Object {
    $names = (Get-CalledNames $_) -join ' '
    $_.IsStatic -and $_.ReturnType -eq [void] -and $_.GetParameters().Count -eq 1 -and
    $_.GetParameters()[0].ParameterType -eq [string] -and
    $names -match '\.SetValue' -and $names -match '\.NekiPlusReloadLeaderboard'
})
Write-Result 'profile switch reloads the leaderboard' ($switch.Count -eq 1) ''
foreach ($method in $switch) {
    try {
        [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($method.MethodHandle)
        Write-Result 'profile switch JIT' $true ''
    } catch { Write-Result 'profile switch JIT' $false $_.Exception.Message }
}
$playDelete = @($withBodies | Where-Object {
    $_.IsStatic -and $_.GetParameters().Count -eq 1 -and
    $_.GetParameters()[0].ParameterType.GetInterface('NekiPlus.Runtime.INekiScore') -and
    (Get-CalledNames $_) -match '\.NekiPlusReloadLeaderboard$'
})
Write-Result 'profile play delete reloads the leaderboard' ($playDelete.Count -eq 1) ''
$tagged = @($withBodies | Where-Object { (Get-CalledNames $_) -contains 'ProfileBoards.Tag' })
Write-Result 'kept online lists are tagged by profile' ($tagged.Count -eq 3) "($($tagged.Count))"
foreach ($operation in 'Rename', 'Clone', 'Merge', 'Delete') {
    $methods = @($types | ForEach-Object { $_.GetMethods($all) } |
        Where-Object { $_.GetMethodBody() -and
            (Get-CalledNames $_) -contains "FriendBook.$operation" })
    Write-Result "$operation native hook exists" ($methods.Count -eq 1) ''
    $reloads = @($methods | Where-Object { (Get-CalledNames $_) -match '\.NekiPlusReloadLeaderboard$' })
    Write-Result "$operation reloads the leaderboard" ($reloads.Count -eq 1) ''
    foreach ($method in $methods) {
        try {
            [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($method.MethodHandle)
            Write-Result "$operation native method JIT" $true ''
        } catch {
            Write-Result "$operation native method JIT" $false $_.Exception.Message
        }
        $il = $method.GetMethodBody().GetILAsByteArray()
        $guards = 0
        $calls = 0
        for ($i = 0; $i -lt $il.Length - 4; $i++) {
            if ($il[$i] -ne 0x28) { continue }
            try {
                $called = $method.Module.ResolveMethod([BitConverter]::ToInt32($il, $i + 1))
            } catch { continue }
            if ($called.Name -ne 'NekiPlusProfileStore') { continue }
            $calls++
            $start = if ($operation -eq 'Rename' -or $operation -eq 'Clone') { $i - 4 } else { $i - 3 }
            foreach ($success in $true, $false) {
                try {
                    $passed = [ProfileTail]::Check($method, $start, $success)
                    Write-Result "$operation tail success=$success" $passed ''
                } catch {
                    Write-Result "$operation tail success=$success" $false $_.Exception.Message
                }
            }
            if ($operation -eq 'Rename' -or $operation -eq 'Clone') {
                if ($il[$i - 4] -eq 0x25 -and $il[$i - 3] -eq 0x16 -and $il[$i - 2] -eq 0x32) { $guards++ }
            } else {
                $branch = if ($operation -eq 'Merge') { 0x2c } else { 0x2d }
                if ($il[$i - 3] -eq 0x25 -and $il[$i - 2] -eq $branch) { $guards++ }
            }
        }
        Write-Result "$operation return guards" ($guards -eq $calls -and $calls -gt 0) "$guards / $calls"
    }
}
"failures=$failures"
if ($failures -gt 0) { exit 1 }

