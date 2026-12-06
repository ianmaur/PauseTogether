<#
.SYNOPSIS
  Builds Pause Together and packages a mod zip ready for ModDB or a Mods folder.

.EXAMPLE
  $env:VINTAGE_STORY = 'C:\Games\Vintagestory'
  .\build.ps1

.EXAMPLE
  .\build.ps1 -VintageStoryPath 'D:\vs-server' -Dotnet 'D:\dotnet\dotnet.exe' -InstallTo 'D:\vs-server\data\Mods'
#>
param(
    # Folder containing VintagestoryAPI.dll (a Vintage Story 1.22 client or server install).
    [string]$VintageStoryPath = $env:VINTAGE_STORY,
    # dotnet executable with the .NET 10 SDK.
    [string]$Dotnet = 'dotnet',
    # Optional: copy the finished zip into this Mods folder.
    [string]$InstallTo
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

if (-not $VintageStoryPath -or -not (Test-Path (Join-Path $VintageStoryPath 'VintagestoryAPI.dll'))) {
    throw "Set VINTAGE_STORY or pass -VintageStoryPath: a Vintage Story 1.22 folder containing VintagestoryAPI.dll."
}

& $Dotnet build 'src/PauseTogether.csproj' -c Release "-p:VintageStoryPath=$VintageStoryPath"
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$modinfo = Get-Content 'resources/modinfo.json' -Raw | ConvertFrom-Json
$out = Join-Path $PSScriptRoot 'src/bin/Release'
New-Item -ItemType Directory -Force 'dist' | Out-Null
$zipPath = Join-Path $PSScriptRoot ("dist/PauseTogether_v{0}.zip" -f $modinfo.version)
if (Test-Path $zipPath) { Remove-Item $zipPath }

# Build the zip by hand so entry names use '/' (Compress-Archive in Windows PowerShell uses '\',
# which Vintage Story on Linux/Steam Deck can't read).
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($zipPath, 'Create')
try {
    Get-ChildItem $out -Recurse -File | Where-Object { $_.Extension -ne '.pdb' } | ForEach-Object {
        $entry = $_.FullName.Substring($out.Length).TrimStart('\', '/').Replace('\', '/')
        [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $entry, 'Optimal') | Out-Null
    }
} finally {
    $zip.Dispose()
}

Write-Host "Packaged $zipPath"

if ($InstallTo) {
    Get-ChildItem $InstallTo -Filter 'PauseTogether_v*.zip' | Remove-Item
    Copy-Item $zipPath $InstallTo
    Write-Host "Installed to $InstallTo"
}
