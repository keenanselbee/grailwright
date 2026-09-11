[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$ModRoot,
    [Parameter(Mandatory = $true)][string]$PackageArchive,
    [Alias('VortexMetadataBridgeRoot')][string]$VortexDevelopmentBridgeRoot = '',
    [ValidateRange(0, 60)][int]$AcknowledgementWaitSeconds = 15,
    [switch]$KeepScratch
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')

$ModRoot = [System.IO.Path]::GetFullPath($ModRoot)
$PackageArchive = [System.IO.Path]::GetFullPath($PackageArchive)
if (-not (Test-Path -LiteralPath $ModRoot -PathType Container)) {
    throw "Mod root does not exist: $ModRoot"
}
if (-not (Test-Path -LiteralPath $PackageArchive -PathType Leaf)) {
    throw "Package archive does not exist: $PackageArchive"
}

$manifestPath = Join-Path $ModRoot 'mod.json'
if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
    throw "Missing mod manifest: $manifestPath"
}
$manifest = [System.IO.File]::ReadAllText($manifestPath) | ConvertFrom-Json
$package = Get-VortexDevelopmentBridgePackage -RepoRoot $RepoRoot -Manifest $manifest

$safeArchiveName = ([string]$manifest.displayName -replace '[\/:*?"<>|]', '-' -replace '\s+', ' ').Trim('.- ')
$expectedArchiveLeaf = "$safeArchiveName $($manifest.version).zip"
if (-not [string]::Equals((Split-Path -Leaf $PackageArchive), $expectedArchiveLeaf, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Package archive does not match the required readable name '$expectedArchiveLeaf'."
}

$scratch = Join-Path $RepoRoot ('.codex-temp\vdb-prepared\' + [guid]::NewGuid().ToString('N'))
try {
    New-Item -ItemType Directory -Path $scratch -Force | Out-Null
    Expand-Archive -LiteralPath $PackageArchive -DestinationPath $scratch
    $topLevelItems = @(Get-ChildItem -LiteralPath $scratch -Force)
    if ($topLevelItems.Count -ne 1 -or -not $topLevelItems[0].PSIsContainer -or
        $topLevelItems[0].Name -ne [string]$manifest.packageName) {
        throw "Package archive must contain exactly one '$($manifest.packageName)' top-level folder."
    }

    Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $VortexDevelopmentBridgeRoot -Arguments @(
        'register', '--config', $package.ConfigPath) | Out-Null
    $queued = Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $VortexDevelopmentBridgeRoot -Arguments @(
        'stage', '--project', 'grailwright', '--package', $package.PackageId,
        '--artifact', $scratch, '--version', [string]$manifest.version)
    $requestId = [string]$queued.Result.id
    $buildId = [string]$queued.Result.buildId
    if ([string]::IsNullOrWhiteSpace($requestId) -or [string]::IsNullOrWhiteSpace($buildId)) {
        throw 'Vortex Development Bridge did not return a stage request and build identity.'
    }

    $waited = Invoke-VortexDevelopmentBridge `
        -RepoRoot $RepoRoot `
        -BridgeRoot $VortexDevelopmentBridgeRoot `
        -AcceptedExitCodes @(0, 2) `
        -Arguments @('wait', '--request', $requestId, '--seconds', [string]$AcknowledgementWaitSeconds)
    $status = [string]$waited.Result.status
    if ($status -in @('failed', 'expired', 'interrupted')) {
        throw "Vortex Development Bridge stage $status`: $($waited.Result.error)"
    }

    $archiveSha256 = (Get-FileHash -LiteralPath $PackageArchive -Algorithm SHA256).Hash.ToLowerInvariant()
    $stageReceiptPath = Get-VortexDevelopmentBridgeStageReceiptPath `
        -RepoRoot $RepoRoot `
        -PackageId $package.PackageId `
        -Version ([string]$manifest.version) `
        -BuildId $buildId
    Write-VortexDevelopmentBridgeJsonAtomic -Path $stageReceiptPath -Value ([pscustomobject]@{
        schemaVersion = 1
        projectId = 'grailwright'
        packageId = $package.PackageId
        version = [string]$manifest.version
        buildId = $buildId
        requestId = $requestId
        archivePath = $PackageArchive
        archiveSha256 = $archiveSha256
        clientVersion = [string]$queued.ClientVersion
        status = $status
        recordedAt = (Get-Date).ToUniversalTime().ToString('o')
    })

    $isWaiting = ($waited.Result.PSObject.Properties.Name -contains 'waiting') -and [bool]$waited.Result.waiting
    if ($status -eq 'pending' -or $isWaiting) {
        Write-Warning "VDB accepted stage request $requestId, but Vortex has not completed it yet. The request remains queued."
    }

    $stageResult = if ($waited.Result.PSObject.Properties.Name -contains 'result') { $waited.Result.result } else { $null }
    [pscustomobject]@{
        PackageName = [string]$manifest.packageName
        Version = [string]$manifest.version
        ZipPath = $PackageArchive
        VdbPackageId = $package.PackageId
        VdbClientVersion = [string]$queued.ClientVersion
        BuildId = $buildId
        RequestId = $requestId
        Status = $status
        StagedId = $(if ($null -ne $stageResult) { [string]$stageResult.stagedId } else { '' })
        ActivationStatus = $(if ($null -ne $stageResult) { [string]$stageResult.activation } else { 'pending' })
        DeploymentStatus = 'not-requested'
        StageReceiptPath = $stageReceiptPath
        ScratchPath = $(if ($KeepScratch) { $scratch } else { '' })
    }
}
finally {
    if (-not $KeepScratch -and (Test-Path -LiteralPath $scratch)) {
        Remove-Item -LiteralPath $scratch -Recurse -Force
    }
}
