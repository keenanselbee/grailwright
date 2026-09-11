[CmdletBinding()]
param(
    [string]$Mod = '',
    [string]$VortexModsRoot = '',
    [Alias('VortexMetadataBridgeRoot')][string]$VortexDevelopmentBridgeRoot = '',
    [switch]$Repair,
    [ValidateRange(0, 60)][int]$AcknowledgementWaitSeconds = 15
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')

if ($Repair -and [string]::IsNullOrWhiteSpace($Mod)) {
    throw 'Guarded VDB grouping repair requires one explicit -Mod. It never adopts or rewrites legacy staging folders.'
}
if (-not $Repair -and -not [string]::IsNullOrWhiteSpace($Mod)) {
    Write-Warning "The VDB project is registered as one catalog; -Mod '$Mod' is only used with -Repair."
}
if (-not [string]::IsNullOrWhiteSpace($VortexModsRoot)) {
    Write-Warning "VDB resolves the live staging root through Vortex; -VortexModsRoot is retained only for command compatibility."
}

$configPath = Join-Path $RepoRoot 'vdb.json'
$registered = Invoke-VortexDevelopmentBridge `
    -RepoRoot $RepoRoot `
    -BridgeRoot $VortexDevelopmentBridgeRoot `
    -Arguments @('register', '--config', $configPath)

$repairStatus = 'not-requested'
$repairRequestId = ''
$repairResult = $null
if ($Repair) {
    $config = [System.IO.File]::ReadAllText($configPath) | ConvertFrom-Json
    $matches = @($config.packages | Where-Object {
        [string]::Equals([string]$_.id, $Mod, [System.StringComparison]::OrdinalIgnoreCase) -or
        [string]::Equals([string]$_.displayName, $Mod, [System.StringComparison]::OrdinalIgnoreCase)
    })
    if ($matches.Count -ne 1) {
        throw "Mod '$Mod' did not resolve to exactly one VDB package ID or display name."
    }
    $queued = Invoke-VortexDevelopmentBridge `
        -RepoRoot $RepoRoot `
        -BridgeRoot $VortexDevelopmentBridgeRoot `
        -Arguments @('reconcile', '--project', 'grailwright', '--package', [string]$matches[0].id)
    $repairRequestId = [string]$queued.Result.id
    $waited = Invoke-VortexDevelopmentBridge `
        -RepoRoot $RepoRoot `
        -BridgeRoot $VortexDevelopmentBridgeRoot `
        -AcceptedExitCodes @(0, 2) `
        -Arguments @('wait', '--request', $repairRequestId, '--seconds', [string]$AcknowledgementWaitSeconds)
    $repairStatus = [string]$waited.Result.status
    if ($repairStatus -in @('failed', 'expired', 'interrupted')) {
        throw "Vortex Development Bridge reconcile $repairStatus`: $($waited.Result.error)"
    }
    if ($waited.Result.PSObject.Properties.Name -contains 'result') {
        $repairResult = $waited.Result.result
    }
}

[pscustomobject]@{
    Status = 'registered'
    Project = [string]$registered.Result.project
    Packages = @($registered.Result.packages).Count
    ConfigHash = [string]$registered.Result.configHash
    LegacyStages = 'retained-not-adopted'
    RepairStatus = $repairStatus
    RepairRequestId = $repairRequestId
    RepairResult = $repairResult
}
