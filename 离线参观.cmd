@echo off
setlocal DisableDelayedExpansion
set "SSEU_PLAY_ROOT=%~dp0"
set "SSEU_LIVE_DIALOGUE=0"

powershell.exe -NoLogo -NoProfile -Command ^
    "$ErrorActionPreference = 'Stop';" ^
    "$root = $env:SSEU_PLAY_ROOT;" ^
    "$builds = [IO.Path]::GetFullPath((Join-Path $root 'Builds'));" ^
    "$install = Join-Path $builds 'Offline-v18.3';" ^
    "$exe = Join-Path $install 'ShadowSEU.exe';" ^
    "if (!(Test-Path -LiteralPath $exe -PathType Leaf)) {" ^
    "    $archive = Join-Path $root 'Windows\ShadowSEU-v18.3-Windows.zip';" ^
    "    if (!(Test-Path -LiteralPath $archive -PathType Leaf)) { throw 'Missing Windows\ShadowSEU-v18.3-Windows.zip. Extract the complete GitHub download first.' }" ^
    "    $sha = [Security.Cryptography.SHA256]::Create();" ^
    "    $archiveStream = [IO.File]::OpenRead($archive);" ^
    "    try { $archiveHash = [BitConverter]::ToString($sha.ComputeHash($archiveStream)).Replace('-', '') } finally { $archiveStream.Dispose(); $sha.Dispose() }" ^
    "    if ($archiveHash -ne 'C0851FEE69B402985B8457CD1BF689B0975F52DA1CB426A78CD60002CE71A39D') { throw 'The Windows download is incomplete or damaged. Download the repository again.' }" ^
    "    Write-Host 'Preparing ShadowSEU v18.3 for the first launch...';" ^
    "    [void][IO.Directory]::CreateDirectory($builds);" ^
    "    $stage = [IO.Path]::GetFullPath((Join-Path $builds ('Offline-v18.3-' + [Guid]::NewGuid().ToString('N'))));" ^
    "    if ([IO.Path]::GetDirectoryName($stage) -ne $builds) { throw 'Unexpected extraction path.' }" ^
    "    [void][IO.Directory]::CreateDirectory($stage);" ^
    "    try {" ^
    "        Add-Type -AssemblyName System.IO.Compression.FileSystem;" ^
    "        [IO.Compression.ZipFile]::ExtractToDirectory($archive, $stage);" ^
    "        $players = @(Get-ChildItem -LiteralPath $stage -Directory);" ^
    "        if ($players.Count -ne 1 -or !(Test-Path -LiteralPath (Join-Path $players[0].FullName 'ShadowSEU.exe') -PathType Leaf)) { throw 'The Windows package has an unexpected file layout.' }" ^
    "        try { [IO.Directory]::Move($players[0].FullName, $install) }" ^
    "        catch [IO.IOException] { if (!(Test-Path -LiteralPath $exe -PathType Leaf)) { throw } }" ^
    "    } finally { Remove-Item -LiteralPath $stage -Recurse -Force }" ^
    "}" ^
    "Start-Process -FilePath $exe -WorkingDirectory $install"

if errorlevel 1 (
    echo Could not start ShadowSEU.
    pause
    exit /b 1
)
exit /b 0

