[CmdletBinding()]
param(
    [Alias('VortexMetadataBridgeRoot')][string]$VortexDevelopmentBridgeRoot = '',
    [switch]$ReportOnly
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')

$configPath = Join-Path $RepoRoot 'vdb.json'
$config = [System.IO.File]::ReadAllText($configPath) | ConvertFrom-Json
Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $VortexDevelopmentBridgeRoot -Arguments @(
    'register', '--config', $configPath) | Out-Null
$observed = Invoke-VortexDevelopmentBridge `
    -RepoRoot $RepoRoot `
    -BridgeRoot $VortexDevelopmentBridgeRoot `
    -Arguments @('status', '--project', 'grailwright')
$snapshot = $observed.Result
if ([string]$snapshot.status -eq 'unavailable') {
    throw "Vortex Development Bridge is unavailable: $($snapshot.reason)"
}
if ([bool]$snapshot.stale) {
    throw 'Vortex Development Bridge status is stale. Open Vortex with Tainted Grail active and retry.'
}
if ([string]$snapshot.activeGameId -ne [string]$config.gameId) {
    throw "Tainted Grail must be the active Vortex game for collection readiness. Active: '$($snapshot.activeGameId)'."
}

$legacyLogicalNames = New-Object 'System.Collections.Generic.HashSet[string]' ([System.StringComparer]::OrdinalIgnoreCase)
foreach ($package in $config.packages) {
    [void]$legacyLogicalNames.Add([string]$package.displayName)
}
Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'mods') -Recurse -File -Filter 'API.txt' | ForEach-Object {
    foreach ($line in Get-Content -LiteralPath $_.FullName) {
        if ($line -match '^FileName=(.+)$') {
            [void]$legacyLogicalNames.Add($matches[1].Trim())
        }
    }
}

$activeMods = @($snapshot.activeMods)
$authored = @($activeMods | Where-Object {
    [string]$_.vdbProjectId -eq 'grailwright' -or
    [string]$_.source -eq 'grailwright-local' -or
    $legacyLogicalNames.Contains([string]$_.logicalFileName)
})
$rows = @($authored | ForEach-Object {
    $nexusFileId = [string]$_.fileId
    $isVdb = [string]$_.vdbProjectId -eq 'grailwright'
    $ready = [string]$_.source -eq 'nexus' -and $nexusFileId -match '^[1-9][0-9]*$' -and
        (-not $isVdb -or [string]$_.vdbPublication -eq 'verified')
    [pscustomobject]@{
        Mod = [string]$_.name
        Version = [string]$_.version
        Source = [string]$_.source
        NexusModId = [string]$_.modId
        NexusFileId = $nexusFileId
        Workflow = if ($isVdb) { 'VDB' } else { 'Legacy' }
        Publication = [string]$_.vdbPublication
        Ready = $ready
    }
})
$rows

$blockingReasons = New-Object 'System.Collections.Generic.List[string]'
if ($rows.Count -eq 0) {
    $blockingReasons.Add('No enabled Grailwright mods were recognized, so collection readiness cannot be certified.')
}
$localBuilds = @($rows | Where-Object { -not $_.Ready })
if ($localBuilds.Count -gt 0) {
    $blockingReasons.Add("$($localBuilds.Count) enabled Grailwright mod(s) are not exact Nexus-backed releases. Publish and promote those exact builds before updating the collection.")
}
if ($blockingReasons.Count -gt 0) {
    if (-not $ReportOnly) {
        throw ($blockingReasons -join ' ')
    }
    foreach ($reason in $blockingReasons) {
        Write-Warning $reason
    }
}

Write-Host "Collection readiness: $($rows.Count - $localBuilds.Count)/$($rows.Count) enabled Grailwright mods are exact Nexus-backed releases."
