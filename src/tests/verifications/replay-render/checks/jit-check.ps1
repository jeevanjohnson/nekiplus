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
$all = [Reflection.BindingFlags]'Public, NonPublic, Instance, Static, DeclaredOnly'
$callCode = 0x28
$ready = 0
$broken = 0

# True when the method's IL has a call into the rendering part of the nekiplus runtime.
function Test-CallsRendering([Reflection.MethodBase]$method) {
    $code = $method.GetMethodBody().GetILAsByteArray()
    for ($at = 0; $at -lt $code.Length - 4; $at++) {
        if ($code[$at] -ne $callCode) { continue }
        $token = [BitConverter]::ToInt32($code, $at + 1)
        if ($rendering.ContainsKey($token)) { return $true }
    }
    return $false
}

# Calls to other assemblies sit in one numbered list, so it is read once.
$rendering = @{}
$memberList = 0x0A000000
$specList = 0x2B000000
foreach ($list in $memberList, $specList) {
    for ($row = 1; $row -lt 65536; $row++) {
        try { $member = $assembly.ManifestModule.ResolveMember($list + $row) }
        catch [ArgumentOutOfRangeException] { break }
        catch { continue }
        if ("$($member.DeclaringType.Namespace)" -like 'NekiPlus.Runtime.Rendering*') { $rendering[$list + $row] = $member }
    }
}

foreach ($type in $assembly.GetTypes()) {
    foreach ($method in @($type.GetMethods($all)) + @($type.GetConstructors($all))) {
        if ($null -eq $method.GetMethodBody() -or -not (Test-CallsRendering $method)) { continue }
        try {
            [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($method.MethodHandle)
            $ready++
        } catch {
            $broken++
            "broken $($type.Name).$($method.Name) $($_.Exception.InnerException.Message)"
        }
    }
}
"hooks=$($rendering.Count) ready=$ready broken=$broken"
