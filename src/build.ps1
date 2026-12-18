$root = Split-Path $PSScriptRoot -Parent
$runtime = if ($env:PROCESSOR_ARCHITECTURE -eq "ARM64") { "win-arm64" } else { "win-x64" }
dotnet publish "$PSScriptRoot\NekiTailored" -c Release -r $runtime --self-contained false `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=none -o $root
