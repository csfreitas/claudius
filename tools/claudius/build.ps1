param(
    [Parameter(Mandatory=$true)][string]$Output,
    [string]$Csc = 'csc.exe',
    [string]$Inventory,
    [switch]$Tests
)
$ErrorActionPreference = 'Stop'
$files = @((Get-ChildItem -LiteralPath $PSScriptRoot -Filter '*.cs').FullName)
$target = @('/target:winexe', "/out:$Output/Claudius.exe")
if ($Tests) {
    $files += "$PSScriptRoot/../../tests/claudius/PackTests.cs"
    $target = @('/target:exe', '/main:PackTests', "/out:$Output/PackTests.exe")
}
if ($Inventory) { $target += "/resource:$Inventory,Claudius.Package" }
& $Csc /nologo /platform:x64 /optimize+ /utf8output /codepage:65001 /warnaserror+ @target `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll `
    /r:System.IO.Compression.FileSystem.dll /r:System.Xml.Linq.dll /r:Microsoft.CSharp.dll `
    "/resource:$PSScriptRoot/../../res/claudius_48.png,Claudius.Coin" `
    "/win32icon:$PSScriptRoot/../../res/claudius.ico" @files
if ($LASTEXITCODE) { throw "Compilation failed ($LASTEXITCODE)" }
