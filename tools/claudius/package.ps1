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
$licenses = Join-Path $destinationPath 'licenses'
New-Item -ItemType Directory -Path $licenses -Force | Out-Null
& "$PSScriptRoot/build.ps1" -Output $destinationPath -Csc $Csc
Copy-Item -LiteralPath "$Build/augustus.exe", "$Sdl/lib/x64/SDL2.dll", "$Mixer/lib/x64/SDL2_mixer.dll" -Destination $destinationPath
Copy-Item -LiteralPath "$PSScriptRoot/START.txt", "$repo/LICENSE.txt" -Destination $destinationPath
Copy-Item -LiteralPath "$repo/res/assets" -Destination $destinationPath -Recurse
Copy-Item -LiteralPath "$Sdl/LICENSE.txt" -Destination "$licenses/SDL2.txt"
Copy-Item -LiteralPath "$Mixer/LICENSE.txt" -Destination "$licenses/SDL2_mixer.txt"
if (!$EasyAV1) { $EasyAV1 = "$repo/ext/easyav1" }
if (Test-Path -LiteralPath "$EasyAV1/LICENSE") {
    Copy-Item -LiteralPath "$EasyAV1/LICENSE" -Destination "$licenses/easyav1.txt"
    Copy-Item -LiteralPath "$EasyAV1/ext/dav1d/COPYING" -Destination "$licenses/dav1d.txt"
}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($destinationPath, "$destinationPath.zip",
    [IO.Compression.CompressionLevel]::Optimal, $true)
