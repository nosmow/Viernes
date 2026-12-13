<#
.SYNOPSIS
    Builds the VIERNES installer with Velopack.

.DESCRIPTION
    1. Publishes Viernes.App self-contained for win-x64 (no .NET install needed on the target computer).
    2. Packs it with vpk (Velopack): Setup.exe, a portable zip and the update packages.
    3. Writes SHA256SUMS.txt next to the packages so users can verify their download.

    Output goes to artifacts\ (ignored by git). Previous packages in artifacts\releases are kept,
    so vpk can build delta updates against them. Nothing is uploaded anywhere.

.PARAMETER Version
    Package version (SemVer). Defaults to <Version> in Directory.Build.props.

.EXAMPLE
    ./build/publish.ps1
#>
[CmdletBinding()]
param(
    [string] $Version
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root 'artifacts\publish'
$releasesDir = Join-Path $root 'artifacts\releases'
$project = Join-Path $root 'src\Viernes.App\Viernes.App.csproj'

if (-not $Version) {
    [xml] $props = Get-Content (Join-Path $root 'Directory.Build.props')
    $Version = ($props.Project.PropertyGroup | Where-Object { $_['Version'] } | Select-Object -First 1).Version
}

Write-Host "VIERNES $Version"

if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}

dotnet publish $project -c Release -r win-x64 --self-contained true -p:Version=$Version -o $publishDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

dotnet tool restore
if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

dotnet vpk pack `
    --packId Viernes.Assistant `
    --packVersion $Version `
    --packTitle VIERNES `
    --packDir $publishDir `
    --mainExe Viernes.App.exe `
    --icon (Join-Path $root 'src\Viernes.App\Assets\viernes.ico') `
    --shortcuts StartMenuRoot,Desktop `
    --outputDir $releasesDir
if ($LASTEXITCODE -ne 0) { throw 'vpk pack failed.' }

$sums = Get-ChildItem $releasesDir -File |
    Where-Object { $_.Name -ne 'SHA256SUMS.txt' } |
    Sort-Object Name |
    ForEach-Object { '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name }
Set-Content -Path (Join-Path $releasesDir 'SHA256SUMS.txt') -Value $sums -Encoding utf8

$publishSize = (Get-ChildItem $publishDir -Recurse -File | Measure-Object Length -Sum).Sum / 1MB
Write-Host ('Published app: {0:N0} MB' -f $publishSize)
Get-ChildItem $releasesDir -File | Format-Table Name, @{ Name = 'MB'; Expression = { '{0:N1}' -f ($_.Length / 1MB) } }
