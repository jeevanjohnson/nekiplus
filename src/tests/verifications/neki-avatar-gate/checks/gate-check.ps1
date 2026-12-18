param(
    [Parameter(Mandatory)] [string] $Exe,
    [Parameter(Mandatory)] [int] $GateToken,
    [Parameter(Mandatory)] [int] $DownloadToken,
    [Parameter(Mandatory)] [ValidateSet('patched', 'original')] [string] $Build
)

$ErrorActionPreference = 'Stop'

[string[]] $avatarUrls = @(
    'https://a.ppy.sh/2',
    'https://a.ppy.sh/124493',
    'https://A.PPY.SH/7562902'
)

[string[]] $refusedUrls = @(
    'https://osu.ppy.sh/home',
    'https://osu.ppy.sh/api/v2/me',
    'https://b.ppy.sh/thumb/1l.jpg',
    'https://assets.ppy.sh/x.png',
    'https://ppy.sh/',
    'https://a.ppy.sh/',
    'https://a.ppy.sh/avatar-guest.png',
    'https://a.ppy.sh/2/extra',
    'https://a.ppy.sh/2?size=128',
    'https://a.ppy.sh/2#frag',
    'https://a.ppy.sh:8443/2',
    'https://user@a.ppy.sh/2',
    'http://a.ppy.sh/2',
    'https://a.ppy.sh.evil.example/2',
    'https://a.ppy.sh/1234567890123',
    'https://a.ppy.sh/-2'
)

$assembly = [Reflection.Assembly]::LoadFrom($Exe)
$gate = $assembly.ManifestModule.ResolveMethod($GateToken)
$download = $assembly.ManifestModule.ResolveMethod($DownloadToken)
[int] $failures = 0

function Write-Result([string] $name, [string] $expected, [string] $actual) {
    [string] $verdict = if ($expected -eq $actual) { 'PASS' } else { 'FAIL' }
    if ($verdict -eq 'FAIL') { $script:failures++ }
    Write-Output "$verdict`t$name`texpected=$expected`tactual=$actual"
}

function Test-Gate([string] $url) {
    return [string] $gate.Invoke($null, @($url))
}

function Get-Download([string] $url) {
    try {
        $response = $download.Invoke($null, @($url, 15000, $null))
        [string] $summary = "$([int] $response.StatusCode) $($response.ContentType)"
        $response.Close()
        return $summary
    }
    catch {
        return 'refused: ' + $_.Exception.InnerException.Message
    }
}

[string] $avatarExpected = if ($Build -eq 'patched') { 'True' } else { 'False' }
foreach ($url in $avatarUrls) {
    Write-Result "gate $url" $avatarExpected (Test-Gate $url)
}
foreach ($url in $refusedUrls) {
    Write-Result "gate $url" 'False' (Test-Gate $url)
}

[string] $avatarDownload = Get-Download 'https://a.ppy.sh/2'
[bool] $isImage = $avatarDownload -match '^200 image/'
[string] $downloadExpected = if ($Build -eq 'patched') { 'True' } else { 'False' }
Write-Result "download https://a.ppy.sh/2 ($avatarDownload)" $downloadExpected ([string] $isImage)

[string] $apiDownload = Get-Download 'https://osu.ppy.sh/home'
[bool] $isBlocked = $apiDownload -like '*ppy.sh hosts are permanently blocked*'
Write-Result "download https://osu.ppy.sh/home ($apiDownload)" 'True' ([string] $isBlocked)

Write-Output "failures=$failures"
exit $failures
