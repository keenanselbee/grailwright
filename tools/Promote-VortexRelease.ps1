[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Mod,
    [string]$Version = '',
    [Alias('VortexMetadataBridgeRoot')][string]$VortexDevelopmentBridgeRoot = '',
    [ValidateRange(0, 60)][int]$AcknowledgementWaitSeconds = 15
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'NexusReleaseReceipts.ps1')
. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')

$manifestMatches = @(Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'mods') -Recurse -File -Filter 'mod.json' | ForEach-Object {
    $manifest = [System.IO.File]::ReadAllText($_.FullName) | ConvertFrom-Json
    $aliases = @([string]$manifest.id, [string]$manifest.packageName, [string]$manifest.displayName, [string](Split-Path -Leaf $_.DirectoryName))
    if (@($aliases | Where-Object { $_ -eq $Mod }).Count -gt 0) {
        [pscustomobject]@{ Manifest = $manifest; Path = $_.FullName }
    }
})
if ($manifestMatches.Count -ne 1) {
    throw "Mod '$Mod' did not resolve to exactly one authored mod manifest."
}
$manifest = $manifestMatches[0].Manifest
if ([string]::IsNullOrWhiteSpace($Version)) {
    $Version = [string]$manifest.version
}

$store = Read-NexusReleaseReceiptStore -RepoRoot $RepoRoot
$releaseMatches = @($store.receipts | Where-Object {
    [string]$_.packageName -eq [string]$manifest.packageName -and [string]$_.version -eq $Version
})
if ($releaseMatches.Count -ne 1) {
    throw "No unique Nexus release receipt exists for '$($manifest.packageName)' $Version. This command never uploads a missing release."
}
$releaseReceipt = $releaseMatches[0]
$package = Get-VortexDevelopmentBridgePackage -RepoRoot $RepoRoot -Manifest $manifest
$stageReceipt = Find-VortexDevelopmentBridgeStageReceipt `
    -RepoRoot $RepoRoot `
    -PackageId $package.PackageId `
    -Version $Version `
    -ArchiveSha256 ([string]$releaseReceipt.archive.sha256)
if ($null -eq $stageReceipt) {
    throw "No exact VDB stage receipt exists for '$($manifest.packageName)' $Version and the published archive hash."
}
$archivePath = [string]$stageReceipt.archivePath
if ([string]::IsNullOrWhiteSpace($archivePath) -or -not (Test-Path -LiteralPath $archivePath -PathType Leaf)) {
    throw "The exact staged archive is unavailable at '$archivePath'. Recreate those exact bytes before retrying promotion."
}

$queued = Queue-VortexDevelopmentBridgePromotion `
    -RepoRoot $RepoRoot `
    -Manifest $manifest `
    -Receipt $releaseReceipt `
    -ArchivePath $archivePath `
    -BridgeRoot $VortexDevelopmentBridgeRoot `
    -StageAcknowledgementWaitSeconds $AcknowledgementWaitSeconds
if ($queued.Status -ne 'queued') {
    return $queued
}

$waited = Invoke-VortexDevelopmentBridge `
    -RepoRoot $RepoRoot `
    -BridgeRoot $VortexDevelopmentBridgeRoot `
    -AcceptedExitCodes @(0, 2) `
    -Arguments @('wait', '--request', [string]$queued.RequestId, '--seconds', [string]$AcknowledgementWaitSeconds)
if ([string]$waited.Result.status -in @('failed', 'expired', 'interrupted')) {
    throw "Vortex Development Bridge promotion $($waited.Result.status)`: $($waited.Result.error)"
}

[pscustomobject]@{
    PackageName = [string]$manifest.packageName
    Version = $Version
    BuildId = [string]$queued.BuildId
    RequestId = [string]$queued.RequestId
    Status = [string]$waited.Result.status
    Waiting = $(if ($waited.Result.PSObject.Properties.Name -contains 'waiting') { [bool]$waited.Result.waiting } else { $false })
    Published = $false
}
