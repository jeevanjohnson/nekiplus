param(
    [Parameter(Mandatory)] [string] $Exe,
    [Parameter(Mandatory)] [int] $OwnerToken,
    [Parameter(Mandatory)] [int] $UserFieldToken,
    [Parameter(Mandatory)] [int] $IdFieldToken,
    [Parameter(Mandatory)] [int] $LocalUserFieldToken,
    [Parameter(Mandatory)] [int] $UserNameFieldToken,
    [Parameter(Mandatory)] [int] $ScoreNameFieldToken
)

$ErrorActionPreference = 'Stop'

$assembly = [Reflection.Assembly]::LoadFrom($Exe)
$module = $assembly.ManifestModule
$owner = $module.ResolveMethod($OwnerToken)
$userField = $module.ResolveField($UserFieldToken)
$idField = $module.ResolveField($IdFieldToken)
$localUserField = $module.ResolveField($LocalUserFieldToken)
$userNameField = $module.ResolveField($UserNameFieldToken)
$scoreNameField = $module.ResolveField($ScoreNameFieldToken)
[int] $failures = 0

function New-Blank([Type] $type) {
    return [Runtime.Serialization.FormatterServices]::GetUninitializedObject($type)
}

function New-User([int] $id, [string] $name) {
    $user = New-Blank $userField.FieldType
    $idField.SetValue($user, $id)
    $userNameField.SetValue($user, $name)
    return $user
}

function New-Score($user, [string] $playerName) {
    $score = New-Blank $userField.DeclaringType
    $userField.SetValue($score, $user)
    $scoreNameField.SetValue($score, $playerName)
    return $score
}

function Get-Owner($score, [bool] $isPersonalBest) {
    return $owner.Invoke($null, @($score, $isPersonalBest))
}

function Test-Owner([string] $name, $score, [bool] $isPersonalBest, $expected) {
    $actual = Get-Owner $score $isPersonalBest
    Write-Result $name ([object]::ReferenceEquals($actual, $expected))
}

function Write-Result([string] $name, [bool] $passed) {
    [string] $verdict = if ($passed) { 'PASS' } else { 'FAIL' }
    if (-not $passed) { $script:failures++ }
    Write-Output "$verdict`t$name"
}

$localUser = New-User -1 'jay'
$localUserField.SetValue($null, $localUser)
$onlineUser = New-User 7562902 'EzChock'
$guestUser = New-User -1 ''

Test-Owner 'no score -> no avatar' $null $true $null
Test-Owner 'online row with id -> that user' (New-Score $onlineUser 'EzChock') $false $onlineUser
Test-Owner 'online row with id in PB slot -> that user' (New-Score $onlineUser 'EzChock') $true $onlineUser
Test-Owner 'other player without user -> no avatar' (New-Score $null 'Flyer') $false $null
Test-Owner 'other player with id -1 -> no avatar' (New-Score $guestUser 'Flyer') $false $null
Test-Owner 'PB row without user -> local profile' (New-Score $null 'jay') $true $localUser
Test-Owner 'PB row with id -1 -> local profile' (New-Score $guestUser 'jay') $true $localUser
Test-Owner 'own ranking row without user -> local profile' (New-Score $null 'jay') $false $localUser
Test-Owner 'own ranking row, other case -> local profile' (New-Score $guestUser 'JAY') $false $localUser
Test-Owner 'row with no player name -> no avatar' (New-Score $null $null) $false $null

$userNameField.SetValue($localUser, '')
Test-Owner 'empty profile name -> no avatar' (New-Score $null '') $false $null
$localUserField.SetValue($null, $null)
Test-Owner 'no local profile -> no avatar' (New-Score $null 'jay') $true $null

Write-Output "failures=$failures"
exit $failures
