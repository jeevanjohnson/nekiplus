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

function Test-WholeType([Type]$type, [string]$label) {
    $methods = $type.GetMethods($all) | Where-Object { $_.GetMethodBody() -ne $null -and -not $_.IsGenericMethodDefinition }
    $broken = 0
    foreach ($method in $methods) {
        try { [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($method.MethodHandle) } catch { $broken++ }
    }
    Write-Result "jit every $label method" ($broken -eq 0) "($($methods.Count) methods, $broken failed)"
}

$types = $assembly.GetTypes()
$byName = @{}
foreach ($method in ($types | ForEach-Object { $_.GetMethods($all) } | Where-Object { $_.Name -like 'NekiPlus*' })) {
    $byName[$method.Name] = $method
}
$helpers = 'NekiPlusGet', 'NekiPlusReadAnswer', 'NekiPlusModNames', 'NekiPlusOnGameThread',
    'NekiPlusProfile', 'NekiPlusProfileStore', 'NekiPlusCalls', 'NekiPlusRedrawLeaderboard', 'NekiPlusAddEmptyNote'
foreach ($name in $helpers) { Write-Result "helper $name exists" ($byName.ContainsKey($name)) '' }

$fetchType = $byName['NekiPlusReadAnswer'].DeclaringType
$songSelect = $byName['NekiPlusRedrawLeaderboard'].DeclaringType
Test-WholeType $fetchType 'online fetch'
Test-WholeType $byName['NekiPlusGet'].DeclaringType 'osu! API client'
Test-WholeType $songSelect 'song select'

$menuField = $songSelect.GetField('NekiPlusSortMenu', $all)
$setup = @($songSelect.GetMethods($all)) + @($songSelect.GetConstructors($all)) | Where-Object { $_.GetMethodBody() -and (Get-CalledNames $_) -contains "$($songSelect.Name).NekiPlusStartRankingMenus" }
Write-Result 'song select makes a second ranking menu' ($null -ne $menuField -and @($setup).Count -ge 1) "$($menuField.FieldType.Name)"
$setting = $types | ForEach-Object { $_.GetField('NekiPlusRankingFriends', $all) } | Where-Object { $_ } | Select-Object -First 1
Write-Result 'setting NekiPlusRankingFriends exists' ($null -ne $setting) ''

$fetch = $fetchType.GetMethods($all) | Where-Object { (Get-CalledNames $_) -contains 'FriendRanking.AskShared' }
Write-Result 'online fetch hands friend rankings to the runtime' (@($fetch).Count -eq 1) "$($fetch.Name)"
$colour = $songSelect.GetMethods($all) | Where-Object { $_.GetMethodBody() -and (Get-CalledNames $_) -contains 'FriendColour.Shows' }
Write-Result 'row drawing asks for the friend colour' (@($colour).Count -eq 1) "$($colour.Name)"
$tagged = @($types | ForEach-Object { $_.GetMethods($all) } | Where-Object {
    $_.GetMethodBody() -and (Get-CalledNames $_) -contains 'RankingChoice.FetchedAs' })
$taggedIn = ($tagged | ForEach-Object { $_.DeclaringType.Name } | Sort-Object -Unique) -join ','
Write-Result 'friend boards are tagged when fetched and when reused' (
    $tagged.Count -ge 2 -and ($tagged.DeclaringType -contains $songSelect)) "($($tagged.Count) in $taggedIn)"
$api = $byName['NekiPlusGet'].DeclaringType
$skip = $api.GetField('NekiPlusSkipGate', $all)
$perThread = $null -ne $skip -and $skip.GetCustomAttributes([ThreadStaticAttribute], $false).Count -eq 1
$apiGet = $api.GetMethod('Get', $all)
$il = $apiGet.GetMethodBody().GetILAsByteArray()
$readsSkip = $false
for ($i = 0; $i -lt $il.Length - 4; $i++) {
    if ($il[$i] -eq 0x7E) {
        try { if ($api.Module.ResolveField([BitConverter]::ToInt32($il, $i + 1)) -eq $skip) { $readsSkip = $true } } catch { }
    }
}
Write-Result 'friend requests skip the gate on their own thread only' ($perThread -and $readsSkip) ''
$calls = Get-CalledNames $byName['NekiPlusGet']
Write-Result 'friend requests use the API client Get' ($calls -contains "$($byName['NekiPlusGet'].DeclaringType.Name).Get") ''

$answer = '{"scores":[{"accuracy":0.98,"created_at":"2020-01-01T00:00:00+00:00","id":4567,"max_combo":500,' +
    '"mode":"osu","mods":["HD"],"passed":true,"perfect":false,"pp":250.5,"replay":true,"score":1234567,' +
    '"statistics":{"count_100":10,"count_300":400,"count_50":1,"count_geki":0,"count_katu":2,"count_miss":3},' +
    '"user_id":2,"current_user_attributes":{"pin":null}}]}'
$request = $runtime.GetType('NekiPlus.Runtime.FriendRequest')
$named = $request.GetMethod('WithUsername').Invoke($null, @($answer, 'peppy'))
$lines = $byName['NekiPlusReadAnswer'].Invoke($null, @($named))
$fields = if ($lines.Count -gt 0) { $lines[0].Split('|') } else { @() }
Write-Result 'neki reads a named friend answer' ($lines.Count -eq 1) "($($lines.Count) line) $($lines -join ';')"
Write-Result 'line has the friend name, score, mods and user id' (
    $fields[1] -eq 'peppy' -and $fields[2] -eq '1234567' -and $fields[11] -eq '8' -and $fields[12] -eq '2') ''
$plain = $byName['NekiPlusReadAnswer'].Invoke($null, @($answer))
Write-Result 'control: unnamed answer gives no line' ($plain.Count -eq 0) "($($plain.Count))"

$ppField = $fetchType.GetFields($all) | Where-Object { $_.FieldType -eq [Collections.Generic.Dictionary[long, double]] }
$pp = $null
$known = $ppField.GetValue($null).TryGetValue(4567, [ref]$pp)
Write-Result 'neki keeps the friend score pp by score id' ($known -and $pp -eq 250.5) "pp $pp"

$hidden = ($byName['NekiPlusModNames'].Invoke($null, @(8))) -join ','
$none = ($byName['NekiPlusModNames'].Invoke($null, @(0))) -join ','
Write-Result 'mod names match neki Selected Mods' ($hidden -eq 'HD' -and $none -eq 'NM') "$hidden / $none"

$store = $byName['NekiPlusProfileStore'].Invoke($null, @())
Write-Result 'profile store path ends in neki.profile' ($store -like '*neki.profile') "$store"

$contract = $runtime.GetType('NekiPlus.Runtime.INekiScore')
$score = $types | Where-Object { $_.GetInterfaces() -contains $contract -and $_.BaseType.GetInterfaces() -notcontains $contract } | Select-Object -First 1
$playerIdGetter = $score.GetMethod('get_PlayerId')
$made = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($score)
Write-Result 'score without a user has player id 0' ($playerIdGetter.Invoke($made, @()) -eq 0) ''
$il = $playerIdGetter.GetMethodBody().GetILAsByteArray()
$userField = $score.Module.ResolveField([BitConverter]::ToInt32($il, 2))
$idIndex = [Array]::IndexOf($il, [byte]0x7B, 7)
$idField = $score.Module.ResolveField([BitConverter]::ToInt32($il, $idIndex + 1))
$user = [Runtime.Serialization.FormatterServices]::GetUninitializedObject($userField.FieldType)
$idField.SetValue($user, 2)
$userField.SetValue($made, $user)
Write-Result 'score player id reads the row user id' ($playerIdGetter.Invoke($made, @()) -eq 2) ''


$panelNames = 'NekiPlusFriendPanelNames', 'NekiPlusLookupFriend',
    'NekiPlusOpenFriends', 'NekiPlusEmptyFriendsClick', 'NekiPlusLinkFriends'
foreach ($name in $panelNames) {
    Write-Result "panel helper $name exists" ($byName.ContainsKey($name)) ''
}
$panel = $byName['NekiPlusFriendPanelNames'].DeclaringType
Test-WholeType $panel 'profile screen'
foreach ($constructor in $panel.GetConstructors($all)) {
    try {
        [Runtime.CompilerServices.RuntimeHelpers]::PrepareMethod($constructor.MethodHandle)
        Write-Result 'jit profile constructor' $true ''
    } catch {
        Write-Result 'jit profile constructor' $false $_.Exception.InnerException.Message
    }
}
$names = $byName['NekiPlusFriendPanelNames'].Invoke($null, @())
Write-Result 'panel maps all native members' ($names.Count -eq 26) "($($names.Count))"
$text = $assembly.GetType($names[0], $true)
$vector = $assembly.GetType($names[1], $true)
$color = $assembly.GetType($names[2], $true)
$textConstructor = @($text.GetConstructors($all) | Where-Object {
    $_.GetParameters().Count -eq 6 -and $_.GetParameters()[0].ParameterType -eq [string]
})
Write-Result 'panel native text constructor exists' ($textConstructor.Count -eq 1) ''
$vectorConstructor = @($vector.GetConstructors() | Where-Object {
    $_.GetParameters().Count -eq 2 -and
    $_.GetParameters()[0].ParameterType -eq [single] -and
    $_.GetParameters()[1].ParameterType -eq [single]
})
$colorConstructor = @($color.GetConstructors() | Where-Object {
    $_.GetParameters().Count -eq 3 -and
    $_.GetParameters()[0].ParameterType -eq [byte]
})
Write-Result 'panel native vector and color constructors are public' (
    $vectorConstructor.Count -eq 1 -and $colorConstructor.Count -eq 1) ''
$events = @($text.GetMethods([Reflection.BindingFlags]'Public,NonPublic,Instance') |
    Where-Object { $_.Name -eq $names[16] -and $_.GetParameters().Count -eq 1 -and
        $_.GetParameters()[0].ParameterType -eq [EventHandler] })
Write-Result 'panel native click event binding exists' ($events.Count -eq 1) ''
foreach ($index in @(5,6,7,8,9,10,11,12,13,14,22)) {
    $field = $panel.GetField($names[$index], $all)
    Write-Result "panel field mapping $index" ($null -ne $field) "$($names[$index])"
}
foreach ($index in @(17,18,20)) {
    $field = $text.GetField($names[$index], [Reflection.BindingFlags]'Public,NonPublic,Instance')
    Write-Result "sprite field mapping $index" ($null -ne $field) "$($names[$index])"
}
$row = @($panel.GetMethods($all) | Where-Object {
    $_.Name -eq $names[3] -and $_.GetParameters().Count -eq 1
})
Write-Result 'panel adds rows through native list' ($row.Count -eq 1) ''
$input = $panel.GetField($names[5], $all).FieldType
Test-WholeType $input 'profile input'
$inputKey = $input.GetMethod('HandleKey', $all)
Write-Result 'input handles Enter before native unfocus' (
    (Get-CalledNames $inputKey) -contains 'FriendPanelView.HandleInputKey') ''
$scroll = $panel.GetField($names[12], $all).FieldType
$resize = @($scroll.GetMethods($all) | Where-Object {
    $_.Name -eq $names[21] -and $_.GetParameters().Count -eq 1 -and
    $_.GetParameters()[0].ParameterType -eq $vector
})
Write-Result 'panel resizes native scroll list' ($resize.Count -eq 1) ''
$user = $assembly.GetType($names[23], $true)
$avatar = $assembly.GetType($names[25], $true)
$userConstructor = @($user.GetConstructors($all) | Where-Object {
    $_.GetParameters().Count -eq 2 -and
    $_.GetParameters()[0].ParameterType -eq [int] -and
    $_.GetParameters()[1].ParameterType -eq [string]
})
$avatarConstructor = @($avatar.GetConstructors($all) | Where-Object {
    $_.GetParameters().Count -eq 5
})
$drawAvatar = @($user.GetMethods($all) | Where-Object {
    $_.Name -eq $names[24] -and $_.GetParameters().Count -eq 2 -and
    $_.GetParameters()[0].ParameterType -eq $avatar -and
    $_.GetParameters()[1].ParameterType -eq [single]
})
Write-Result 'panel native avatar binding exists' (
    $userConstructor.Count -eq 1 -and $avatarConstructor.Count -eq 1 -and
    $drawAvatar.Count -eq 1) ''
$panelCalls = @($panel.GetMethods($all)) + @($panel.GetConstructors($all)) |
    Where-Object { $_.GetMethodBody() }
foreach ($hook in @('Attach','Draw','Hint','Focus','Filter','HandleKey','Leave','Open','RegisterInput')) {
    $found = @($panelCalls | Where-Object {
        (Get-CalledNames $_) -contains "FriendPanelView.$hook"
    })
    Write-Result "profile hooks panel $hook" ($found.Count -ge 1) "($($found.Count))"
}
foreach ($noteName in @('NekiPlusAddNote','NekiPlusAddEmptyNote')) {
    $linked = (Get-CalledNames $byName[$noteName]) -contains "$($panel.Name).NekiPlusLinkFriends"
    Write-Result "empty friend link in $noteName" $linked ''
}

function Test-PanelFallback([Reflection.MethodBase]$method, [string]$hook) {
    $il = $method.GetMethodBody().GetILAsByteArray()
    $forward = $false
    for ($index = 0; $index -lt $il.Length - 6; $index++) {
        if ($il[$index] -ne 0x28) { continue }
        try {
            $called = $method.Module.ResolveMethod([BitConverter]::ToInt32($il, $index + 1))
            if ($called.DeclaringType.Name -ne 'FriendPanelView' -or
                $called.Name -ne $hook) { continue }
            $branch = $index + 5
            if ($il[$branch] -eq 0x25) { $branch++ }
            if ($il[$branch] -eq 0x39 -or $il[$branch] -eq 0x3A) {
                $forward = [BitConverter]::ToInt32($il, $branch + 1) -gt 0
            } elseif ($il[$branch] -eq 0x2C -or $il[$branch] -eq 0x2D) {
                $forward = $il[$branch + 1] -gt 0 -and $il[$branch + 1] -lt 128
            }
        } catch { }
    }
    Write-Result "panel $hook fallback reaches native code without looping" $forward ''
}
foreach ($hook in @('Draw','Hint','Focus','Filter','HandleKey')) {
    $method = $panel.GetMethods($all) | Where-Object {
        $_.GetMethodBody() -and (Get-CalledNames $_) -contains "FriendPanelView.$hook"
    } | Select-Object -First 1
    Test-PanelFallback $method $hook
}
Test-PanelFallback $inputKey 'HandleInputKey'

"failures=$failures"
exit $failures
