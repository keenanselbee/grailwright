[CmdletBinding()]
param(
    [string]$VortexPluginsRoot = '',
    [switch]$UpdateExisting
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$sourceRoot = Join-Path $PSScriptRoot 'vortex-extension\grailwright-unelevated-launcher'
$info = Get-Content -LiteralPath (Join-Path $sourceRoot 'info.json') -Raw | ConvertFrom-Json
$usesDefaultPluginsRoot = [string]::IsNullOrWhiteSpace($VortexPluginsRoot)
if ([string]::IsNullOrWhiteSpace($VortexPluginsRoot)) {
    if ([string]::IsNullOrWhiteSpace($env:APPDATA)) {
        throw 'APPDATA is not available, so the Vortex plugins directory cannot be resolved.'
    }
    $VortexPluginsRoot = Join-Path $env:APPDATA 'Vortex\plugins'
}
if ($usesDefaultPluginsRoot) {
    & (Join-Path $sourceRoot 'launch-foa-unelevated.ps1') -PrepareOnly | Out-Null
}
$VortexPluginsRoot = [System.IO.Path]::GetFullPath($VortexPluginsRoot)
$folderName = "$($info.name) $($info.version)"
$destination = [System.IO.Path]::GetFullPath((Join-Path $VortexPluginsRoot $folderName))
$pluginsPrefix = $VortexPluginsRoot.TrimEnd('\') + '\'
if (-not $destination.StartsWith($pluginsPrefix, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to install outside the Vortex plugins directory: $destination"
}

New-Item -ItemType Directory -Path $VortexPluginsRoot -Force | Out-Null
$existing = @(Get-ChildItem -LiteralPath $VortexPluginsRoot -Directory -Force | Where-Object {
    $_.Name -match ('^' + [regex]::Escape([string]$info.name) + ' [0-9]+\.[0-9]+\.[0-9]+$')
})
if ($existing.Count -gt 0 -and -not $UpdateExisting) {
    throw "Vortex extension already exists: $($existing.FullName -join ', '). Pass -UpdateExisting to replace it."
}

$temporary = [IO.Path]::GetFullPath((Join-Path $VortexPluginsRoot ('.grailwright-launcher-extension-' + [guid]::NewGuid().ToString('N'))))
if (-not $temporary.StartsWith($pluginsPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to prepare extension outside the Vortex plugins directory: $temporary"
}
$backups = New-Object 'System.Collections.Generic.List[object]'
try {
    New-Item -ItemType Directory -Path $temporary | Out-Null
    Copy-Item -LiteralPath (Join-Path $sourceRoot 'info.json') -Destination $temporary
    Copy-Item -LiteralPath (Join-Path $sourceRoot 'index.js') -Destination $temporary
    Copy-Item -LiteralPath (Join-Path $sourceRoot 'launch-foa-unelevated.ps1') -Destination $temporary

    foreach ($item in $existing) {
        $originalPath = [IO.Path]::GetFullPath($item.FullName)
        $backupPath = [IO.Path]::GetFullPath((Join-Path $VortexPluginsRoot ('.grailwright-launcher-extension-backup-' + [guid]::NewGuid().ToString('N'))))
        if (-not $originalPath.StartsWith($pluginsPrefix, [StringComparison]::OrdinalIgnoreCase) -or
            -not $backupPath.StartsWith($pluginsPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Refusing to move an extension outside the Vortex plugins directory.'
        }
        Move-Item -LiteralPath $item.FullName -Destination $backupPath
        $backups.Add([pscustomobject]@{ Original = $item.FullName; Backup = $backupPath })
    }
    Move-Item -LiteralPath $temporary -Destination $destination

    foreach ($backup in $backups) {
        Remove-Item -LiteralPath $backup.Backup -Recurse -Force
    }
}
catch {
    foreach ($backup in $backups) {
        if ((Test-Path -LiteralPath $backup.Backup) -and -not (Test-Path -LiteralPath $backup.Original)) {
            Move-Item -LiteralPath $backup.Backup -Destination $backup.Original
        }
    }
    throw
}
finally {
    if (Test-Path -LiteralPath $temporary) {
        Remove-Item -LiteralPath $temporary -Recurse -Force
    }
}

[pscustomobject]@{
    Name = [string]$info.name
    Version = [string]$info.version
    InstalledPath = $destination
    RestartVortex = $true
    ReplacedVersions = @($existing | ForEach-Object Name)
}
