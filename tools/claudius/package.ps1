param(
    [Parameter(Mandatory=$true)][string]$Build,
    [Parameter(Mandatory=$true)][string]$Sdl,
    [Parameter(Mandatory=$true)][string]$Mixer,
    [Parameter(Mandatory=$true)][string]$Destination,
    [string]$Csc = 'csc.exe',
    [string]$EasyAV1
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot/../..").Path
$destinationPath = [IO.Path]::GetFullPath($Destination)
if ((Test-Path -LiteralPath $destinationPath) -or (Test-Path -LiteralPath "$destinationPath.zip")) {
    throw 'Use a new destination for the Windows package.'
}
if ((Get-Item -LiteralPath "$Build/augustus.exe").VersionInfo.Comments -ne 'Claudius package 1') {
    throw 'Build the x64 SDL2 engine with -DCLAUDIUS_WINDOWS_PACKAGE=ON before packaging.'
}
$licenses = Join-Path $destinationPath 'licenses'
New-Item -ItemType Directory -Path $licenses -Force | Out-Null
Copy-Item -LiteralPath "$Build/augustus.exe", "$Sdl/lib/x64/SDL2.dll", "$Mixer/lib/x64/SDL2_mixer.dll" -Destination $destinationPath
# Embed the exact engine and SDL fingerprints in the launcher. A stale engine must
# never be invoked for diagnostics, even when copied together with its own artwork.
$inventory = Join-Path $destinationPath 'binaries.sha256'
$hashes = foreach ($file in 'augustus.exe', 'SDL2.dll', 'SDL2_mixer.dll') {
    (Get-FileHash -Algorithm SHA256 -LiteralPath (Join-Path $destinationPath $file)).Hash.ToLowerInvariant()
}
[IO.File]::WriteAllLines($inventory, [string[]]$hashes)
& "$PSScriptRoot/build.ps1" -Output $destinationPath -Csc $Csc -Inventory $inventory
Remove-Item -LiteralPath $inventory
Copy-Item -LiteralPath "$PSScriptRoot/START.txt", "$repo/LICENSE.txt" -Destination $destinationPath
Copy-Item -LiteralPath "$repo/res/assets" -Destination $destinationPath -Recurse
Copy-Item -LiteralPath "$Sdl/LICENSE.txt" -Destination "$licenses/SDL2.txt"
Copy-Item -LiteralPath "$Mixer/LICENSE.txt" -Destination "$licenses/SDL2_mixer.txt"
foreach ($lib in 'spng', 'miniz') {
    Copy-Item -LiteralPath "$repo/ext/$lib/LICENSE" -Destination "$licenses/$lib.txt"
}
foreach ($lib in 'sxml', 'zip') {
    Copy-Item -LiteralPath "$repo/ext/$lib/UNLICENSE" -Destination "$licenses/$lib.txt"
}
$notices = @(
    Get-Content -LiteralPath "$repo/ext/dirent/dirent.h" -TotalCount 8
    Get-Content -LiteralPath "$repo/ext/pl_mpeg/pl_mpeg.h" -TotalCount 30
    Get-Content -LiteralPath "$repo/ext/tinyfiledialogs/tinyfiledialogs.h" -TotalCount 31
    'miniz (see miniz.txt)'
    Get-Content -LiteralPath "$repo/ext/miniz/miniz.h" | Select-String 'Copyright 2016 Martin Raiber' | ForEach-Object { $_.Line }
)
if (!$EasyAV1) { $EasyAV1 = "$repo/ext/easyav1" }
if (Test-Path -LiteralPath "$EasyAV1/LICENSE") {
    Copy-Item -LiteralPath "$EasyAV1/ext/nestegg/LICENSE.txt" -Destination "$licenses/nestegg.txt"
    $notices += 'minivorbis'
    $notices += Get-Content -LiteralPath "$EasyAV1/ext/minivorbis/minivorbis.h" -Tail 30
    Copy-Item -LiteralPath "$EasyAV1/LICENSE" -Destination "$licenses/easyav1.txt"
    Copy-Item -LiteralPath "$EasyAV1/ext/dav1d/COPYING" -Destination "$licenses/dav1d.txt"
}
[IO.File]::WriteAllLines("$licenses/notices.txt", [string[]]$notices)
# Fail before creating a ZIP if the engine is from a different checkout or data is missing.
$check = Start-Process -FilePath "$destinationPath/Claudius.exe" -ArgumentList '--check-installation' -WindowStyle Hidden -PassThru -Wait
if ($check.ExitCode -ne 0) { throw "Windows package verification failed ($($check.ExitCode))" }
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($destinationPath, "$destinationPath.zip",
    [IO.Compression.CompressionLevel]::Optimal, $true)
