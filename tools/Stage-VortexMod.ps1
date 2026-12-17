[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$ModRoot,
    [Parameter(Mandatory = $true)][string]$PackageArchive,
    [Alias('VortexMetadataBridgeRoot')][string]$VortexDevelopmentBridgeRoot = '',
    [switch]$StageOnly,
    [string]$VortexProfileId = '',
    [ValidateRange(0, 60)][int]$AcknowledgementWaitSeconds = 15,
    [switch]$KeepScratch
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')
. (Join-Path $PSScriptRoot 'VortexStageVersion.ps1')
. (Join-Path $PSScriptRoot 'Lock-Operation.ps1')
. (Join-Path $PSScriptRoot 'VortexFinish.ps1')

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
$stageLock = Enter-GrailwrightLock -Name "stage-$($package.PackageId)" -Action 'reserve-stage-version' -Mod $package.PackageId -RepoRoot $RepoRoot
try {
    $PackageArchive = Resolve-VortexStageArchive -RepoRoot $RepoRoot -PackageId $package.PackageId -Version ([string]$manifest.version) -ArchivePath $PackageArchive -PackageName ([string]$manifest.packageName)
    New-Item -ItemType Directory -Path $scratch -Force | Out-Null
    Expand-Archive -LiteralPath $PackageArchive -DestinationPath $scratch
    $topLevelItems = @(Get-ChildItem -LiteralPath $scratch -Force)
    if ($topLevelItems.Count -ne 1 -or -not $topLevelItems[0].PSIsContainer -or
        $topLevelItems[0].Name -ne [string]$manifest.packageName) {
        throw "Package archive must contain exactly one '$($manifest.packageName)' top-level folder."
    }

    $archiveSha256 = (Get-FileHash -LiteralPath $PackageArchive -Algorithm SHA256).Hash.ToLowerInvariant()
    $item = [pscustomobject]@{ Package = $package; Version = [string]$manifest.version; ArtifactPath = $scratch; ArchivePath = $PackageArchive; ArchiveSha256 = $archiveSha256; BuildId = ''; StageReceiptPath = '' }
    $finish = Invoke-VortexFinishQueue -RepoRoot $RepoRoot -Items @($item) -VortexProfileId $VortexProfileId -StageOnly:$StageOnly -BridgeRoot $VortexDevelopmentBridgeRoot -AcknowledgementWaitSeconds $AcknowledgementWaitSeconds
    if ($finish.Status -eq 'pending' -or (($finish.Waited.Result.PSObject.Properties.Name -contains 'waiting') -and [bool]$finish.Waited.Result.waiting)) {
        Write-Host "VDB accepted finish request $($finish.Queued.Result.id). Queued for processing when Vortex is available; Nexus publishing can continue with the retained archive."
    }
    $finishResult = $finish.Result
    $packageResult = @((Get-VortexFinishValue $finishResult 'builds') | Where-Object { $null -ne $_ -and $_.PSObject.Properties.Name -contains 'packageId' -and [string]$_.packageId -eq $package.PackageId }) | Select-Object -First 1
    [pscustomobject]@{
        PackageName = [string]$manifest.packageName
        Version = [string]$manifest.version
        ZipPath = $PackageArchive
        VdbPackageId = $package.PackageId
        VdbClientVersion = [string]$finish.Queued.ClientVersion
        BuildId = $item.BuildId
        RequestId = [string]$finish.Queued.Result.id
        Status = $finish.Status
        ProfileScope = $finish.ProfileScope
        Profiles = @(Get-VortexFinishProfiles -Result $finishResult)
        StagedId = $(if ($null -ne $packageResult) { [string]$packageResult.stagedId } else { '' })
        ActivationStatus = $(if ($null -ne $packageResult) { [string]$packageResult.activation } elseif ($null -ne $finishResult) { [string](Get-VortexFinishValue $finishResult 'activation') } else { 'pending' })
        DeploymentStatus = $(if ($null -ne $finishResult) { [string](Get-VortexFinishValue $finishResult 'deployment') } elseif ($StageOnly) { 'not-requested' } else { 'pending' })
        StageReceiptPath = $item.StageReceiptPath
        ScratchPath = $(if ($KeepScratch) { $scratch } else { '' })
    }
}
finally {
    Exit-GrailwrightLock -Lock $stageLock
    if (-not $KeepScratch -and (Test-Path -LiteralPath $scratch)) {
        $scratchPrefix = [IO.Path]::GetFullPath((Join-Path $RepoRoot '.codex-temp\vdb-prepared')).TrimEnd('\') + '\'
        if (-not [IO.Path]::GetFullPath($scratch).StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw 'Refusing to remove staging scratch outside the prepared workspace.'
        }
        Remove-Item -LiteralPath $scratch -Recurse -Force
    }
}
