param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.Drawing.Common
Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
public static class Win
{
    public delegate bool Visit(IntPtr window, IntPtr extra);
    [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr parent, Visit visit, IntPtr extra);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr SendMessageTimeout(IntPtr w, int m, IntPtr a, StringBuilder b, int flags, int ms, out IntPtr r);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr w, int m, IntPtr a, IntPtr b);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr w, IntPtr dc, uint flags);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr w, out Box box);
    public struct Box { public int Left, Top, Right, Bottom; }
    public static string Text(IntPtr window)
    {
        StringBuilder text = new StringBuilder(512);
        SendMessageTimeout(window, 0x000D, (IntPtr)512, text, 2, 500, out _);
        return text.ToString();
    }
    public static Dictionary<IntPtr, string> Children(IntPtr parent)
    {
        Dictionary<IntPtr, string> found = new Dictionary<IntPtr, string>();
        EnumChildWindows(parent, (w, _) => { found[w] = Text(w); return true; }, IntPtr.Zero);
        return found;
    }
}
'@

$script:failures = 0
$script:menuSignal = [Threading.EventWaitHandle]::new($false, 'ManualReset', 'nekiplus-menu-open')
$repo = Resolve-Path "$PSScriptRoot/../../../../.."
$neki = $env:ORIGINAL_EXE ?? "$env:LOCALAPPDATA\Programs\neki\neki.exe"
$Folder = (New-Item -ItemType Directory -Force $Folder).FullName
$game = Join-Path $Folder 'game'

function Assert-Claim([string]$claim, [bool]$ok, [string]$seen) {
    if (-not $ok) { $script:failures++ }
    "$($ok ? 'PASS' : 'FAIL') $claim | $seen"
}

function Get-Game {
    Get-Process neki -ErrorAction SilentlyContinue | Where-Object Path -eq "$game\neki.exe"
}

function Stop-Game {
    Get-Game | Stop-Process -Force
    while (Get-Game) { Start-Sleep -Milliseconds 100 }
}

function Save-Picture([IntPtr]$window, [string]$name) {
    $box = [Win+Box]::new()
    [void][Win]::GetWindowRect($window, [ref]$box)
    $image = [System.Drawing.Bitmap]::new($box.Right - $box.Left, $box.Bottom - $box.Top)
    $graphics = [System.Drawing.Graphics]::FromImage($image)
    $dc = $graphics.GetHdc()
    [void][Win]::PrintWindow($window, $dc, 2)
    $graphics.ReleaseHdc($dc)
    $image.Save("$Folder\$name.png")
    $graphics.Dispose(); $image.Dispose()
}

function Open-Launcher {
    $process = Start-Process "$Folder\nekiplus.exe" -PassThru
    while ($process.MainWindowHandle -eq 0) { Start-Sleep -Milliseconds 50; $process.Refresh() }
    Start-Sleep -Milliseconds 900
    $window = $process.MainWindowHandle
    $button = [Win]::Children($window).GetEnumerator() | Where-Object Value -eq 'launch'
    @{ Process = $process; Window = $window; Button = $button.Key }
}

function Start-Launch($launcher) {
    [void][Win]::PostMessage($launcher.Button, 0x0101, [IntPtr]13, [IntPtr]0)
}

function Watch-Launch($launcher, [string]$name, [int]$seconds, [scriptblock]$until = { $false }) {
    $texts = [System.Collections.Generic.List[string]]::new()
    $windowAt = $null
    $script:menuAt = $null
    [void]$script:menuSignal.Reset()
    $clock = [Diagnostics.Stopwatch]::StartNew()
    $pictures = @{}
    while ($clock.Elapsed.TotalSeconds -lt $seconds) {
        $launcher.Process.Refresh()
        if ($launcher.Process.HasExited) { break }
        $text = [Win]::Text($launcher.Button)
        if ($text -and ($texts.Count -eq 0 -or $texts[-1] -ne $text)) { $texts.Add($text) }
        $step = ($text -split ' · ')[0]
        if ($text -match '· (\d+)%' -and [int]$Matches[1] -gt 8 -and -not $pictures[$step]) {
            $pictures[$step] = $true
            Save-Picture $launcher.Window "$name-$($step -replace ' ', '-')"
        }
        if ($null -eq $windowAt -and (Get-Game | Where-Object MainWindowHandle -ne 0)) {
            $windowAt = $clock.Elapsed.TotalSeconds
        }
        if ($null -eq $script:menuAt -and $script:menuSignal.WaitOne(0)) {
            $script:menuAt = $clock.Elapsed.TotalSeconds
        }
        if (& $until $texts) { break }
        Start-Sleep -Milliseconds 15
    }
    $texts | Set-Content "$Folder\$name.txt"
    $percents = @($texts | Where-Object { $_ -match '(\d+)%' } | ForEach-Object { [int]($_ -replace '.*· (\d+)%', '$1') })
    $steps = @($texts | Where-Object { $_ -match '%' } | ForEach-Object { ($_ -split ' · ')[0] } | Select-Object -Unique)
    @{
        Texts = $texts; Percents = $percents; Steps = $steps -join ' > '
        Rising = -not (Compare-Object $percents @($percents | Sort-Object) -SyncWindow 0)
        Seconds = $clock.Elapsed.TotalSeconds; WindowAt = $windowAt
        Closed = $launcher.Process.HasExited
    }
}

# The launcher copies neki's settings along, so a silent neki needs a silent original.
function Copy-SilentNeki([string]$exe) {
    $copy = Join-Path $Folder 'original'
    Copy-Item (Split-Path $exe) $copy -Recurse
    foreach ($config in Get-ChildItem "$copy\data\config\neki.*.cfg") {
        $kept = Get-Content $config | Where-Object { $_ -notmatch '^VolumeUniversal\s*=' }
        Set-Content $config (@($kept) + 'VolumeUniversal = 0')
    }
    Join-Path $copy (Split-Path $exe -Leaf)
}

function Test-RealLaunch([string]$name, [string]$claim, [string]$wantedSteps, [string]$goal) {
    $launcher = Open-Launcher
    Start-Launch $launcher
    $seen = Watch-Launch $launcher $name 120
    Start-Sleep 1
    $alive = [bool](Get-Game)
    $about = "$($seen.Steps); $($seen.Percents.Count) values, last $($seen.Percents[-1])%"
    Assert-Claim "$claim $name steps" ($seen.Steps -eq $wantedSteps -and $seen.Rising) $about
    $openAt = $goal -eq 'menu' ? $script:menuAt : $seen.WindowAt
    $times = 'first window at {0:n1}s, menu at {1:n1}s, launcher closed at {2:n1}s' -f $seen.WindowAt, $script:menuAt, $seen.Seconds
    $good = $seen.Closed -and $alive -and $null -ne $openAt -and $seen.Seconds -ge $openAt -and $seen.Percents[-1] -eq 100
    Assert-Claim "P3 $name waits for neki" $good "$times, neki running=$alive"
    "INFO $name open-seconds=$(Get-Content "$game\$goal-open-seconds.txt")"
    Stop-Game
}

if (Get-Process neki -ErrorAction SilentlyContinue) { throw 'Close neki first.' }
if (Test-Path "$Folder\*") { throw 'The folder must be empty.' }

$neki = Copy-SilentNeki $neki
dotnet build "$repo\src\NekiPlus" -c Release -o $Folder | Select-Object -Last 4
@{ NekiExePath = $neki } | ConvertTo-Json | Set-Content "$Folder\settings.json"
New-Item -ItemType Directory $game | Out-Null
$ini = (Get-Content "$(Split-Path $neki)\neki.ini" -Raw) -replace 'FullyOffline = false', 'FullyOffline = true'
Set-Content "$game\neki.ini" ($ini -replace 'SkipLauncher = \w+', 'SkipLauncher = false') -NoNewline

try {
    Test-RealLaunch 'first' 'P1' 'starting > copying files > patching neki > opening neki' 'window'
    Test-RealLaunch 'second' 'P2' 'starting > opening neki' 'window'
    (Get-Content "$game\neki.ini" -Raw) -replace 'SkipLauncher = false', 'SkipLauncher = true' |
        Set-Content "$game\neki.ini" -NoNewline
    Test-RealLaunch 'straight' 'P2' 'starting > opening neki' 'menu'
    $first = Open-Launcher
    Start-Launch $first
    [void](Watch-Launch $first 'already-open-first' 60)
    $launcher = Open-Launcher
    Start-Launch $launcher
    $seen = Watch-Launch $launcher 'already-open' 15 { param($texts) $texts.Count -gt 2 -and $texts[-1] -eq 'launch' }
    $hint = [Win]::Children($launcher.Window).Values | Where-Object { $_ -like "Couldn't launch*" }
    Assert-Claim 'P5 neki is already open' (-not $seen.Closed -and [bool]$hint) "closed=$($seen.Closed) | $hint"
    if (-not $seen.Closed) { [void]$launcher.Process.CloseMainWindow() }
    Stop-Game
    Test-RealLaunch 'straight-again' 'P2' 'starting > opening neki' 'menu'
    (Get-Content "$game\neki.ini" -Raw) -replace 'SkipLauncher = true', 'SkipLauncher = false' |
        Set-Content "$game\neki.ini" -NoNewline

    $compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
    & $compiler /nologo /target:winexe "/out:$game\neki.exe" "$PSScriptRoot\stand-in.cs"

    Set-Content "$game\window-open-seconds.txt" '1'
    Set-Content "$game\stand-in.txt" '4000'
    $launcher = Open-Launcher
    Start-Launch $launcher
    $seen = Watch-Launch $launcher 'slow' 30
    $end = $seen.Percents[-2..-1] -join ','
    $waited = $seen.Closed -and $seen.WindowAt -ge 3.5 -and $end -eq '99,100'
    Assert-Claim 'P4 slow neki waits at 99' $waited "last $end, window at $($seen.WindowAt)s"
    Stop-Game

    Set-Content "$game\stand-in.txt" 'close'
    $launcher = Open-Launcher
    Start-Launch $launcher
    $seen = Watch-Launch $launcher 'closes' 10 { param($texts) $texts.Count -gt 2 -and $texts[-1] -eq 'launch' }
    $hint = [Win]::Children($launcher.Window).Values | Where-Object { $_ -like "Couldn't launch*" }
    Save-Picture $launcher.Window 'closes-error'
    $good = -not $seen.Closed -and $seen.Texts[-1] -eq 'launch' -and [bool]$hint
    Assert-Claim 'P5 neki closes early' $good "$($seen.Texts[-1]) | $hint"
    [void]$launcher.Process.CloseMainWindow()

    Set-Content "$game\stand-in.txt" '4000'
    $launcher = Open-Launcher
    Start-Launch $launcher
    [void](Watch-Launch $launcher 'left' 10 { param($texts) $texts[-1] -like 'opening*' -and (Get-Game) })
    [void]$launcher.Process.CloseMainWindow()
    $exited = $launcher.Process.WaitForExit(3000)
    Start-Sleep 5
    $alive = [bool](Get-Game)
    $good = $exited -and $alive -and $launcher.Process.ExitCode -eq 0
    Assert-Claim 'P6 closing the launcher keeps neki' $good "launcher closed=$exited, neki running=$alive"
    Stop-Game

    Set-Content "$game\stand-in.txt" '1000'
    $closing = Start-Process pwsh '-NoProfile -Command Start-Sleep 4' -WindowStyle Hidden -PassThru
    $launcher = Start-Process "$Folder\nekiplus.exe" "--restart-after $($closing.Id)" -PassThru
    Start-Sleep 2
    $early = -not $closing.HasExited -and [bool](Get-Game)
    $closed = $launcher.WaitForExit(30000)
    $alive = [bool](Get-Game)
    $told = Get-Content "$game\updated-to.txt"
    $good = -not $early -and $closed -and $alive -and $told -match '^v\d'
    Assert-Claim 'P8 a restart waits and launches by itself' $good "early=$early, launcher closed=$closed, neki running=$alive, told $told"
}
finally {
    Stop-Game
    Get-Process nekiplus -ErrorAction SilentlyContinue |
        Where-Object Path -eq "$Folder\nekiplus.exe" | Stop-Process -Force
}
"failures=$script:failures"
exit $script:failures
