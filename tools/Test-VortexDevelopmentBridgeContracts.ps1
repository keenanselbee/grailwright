[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$RepoRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')

function Assert-VdbContract {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw "Vortex Development Bridge contract failed: $Message"
    }
}

$scratchRoot = Join-Path $RepoRoot ('.codex-temp\vdb-contract-' + [guid]::NewGuid().ToString('N'))
$bridgeRoot = Join-Path $scratchRoot 'bridge'
$manifest = [System.IO.File]::ReadAllText((Join-Path $RepoRoot 'mods\BattlecryVoiceTuner\mod.json')) | ConvertFrom-Json
$packageRoot = Join-Path $scratchRoot 'package\BattlecryVoiceTuner'
$archivePath = Join-Path $scratchRoot "Battlecry Voice Tuner $($manifest.version).zip"
$stageReceiptPath = ''
$legacyStageReceiptPath = ''
try {
    $config = [System.IO.File]::ReadAllText((Join-Path $RepoRoot 'vdb.json')) | ConvertFrom-Json
    $manifestFiles = @(Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'mods') -Recurse -File -Filter 'mod.json')
    foreach ($manifestFile in $manifestFiles) {
        $catalogManifest = [System.IO.File]::ReadAllText($manifestFile.FullName) | ConvertFrom-Json
        $catalogMatches = @($config.packages | Where-Object { [string]$_.id -eq ([string]$catalogManifest.id).ToLowerInvariant() })
        Assert-VdbContract ($catalogMatches.Count -eq 1) "vdb.json does not contain exactly one package for '$($catalogManifest.id)'."
        Assert-VdbContract ([string]$catalogMatches[0].displayName -eq [string]$catalogManifest.displayName) "vdb.json display name drifted for '$($catalogManifest.id)'."
        Assert-VdbContract (-not [string]::IsNullOrWhiteSpace([string]$catalogMatches[0].logicalFileName)) "vdb.json has no canonical logical filename for '$($catalogManifest.id)'."
        Assert-VdbContract ([string]$catalogMatches[0].logicalFileName -notlike 'vdb:*') "vdb.json uses a private VDB identity as the logical filename for '$($catalogManifest.id)'."
        Assert-VdbContract ([string]$catalogMatches[0].activation -eq 'stage-only') "'$($catalogManifest.id)' is not explicitly stage-only."
    }
    Assert-VdbContract (@($config.packages).Count -eq $manifestFiles.Count) 'vdb.json contains missing or orphaned packages.'

    $repair = & (Join-Path $PSScriptRoot 'Update-VortexStagedModGrouping.ps1') `
        -Mod BattlecryVoiceTuner `
        -Repair `
        -VortexDevelopmentBridgeRoot $bridgeRoot `
        -AcknowledgementWaitSeconds 0 |
        Select-Object -Last 1
    Assert-VdbContract ($repair.RepairStatus -eq 'pending') 'guarded grouping repair did not remain pending without a Vortex consumer.'
    $repairRequest = [System.IO.File]::ReadAllText((Join-Path $bridgeRoot "requests\$($repair.RepairRequestId).json")) | ConvertFrom-Json
    Assert-VdbContract ($repairRequest.operation -eq 'reconcile') 'grouping repair used the wrong VDB operation.'
    Assert-VdbContract ($repairRequest.projectId -eq 'grailwright' -and $repairRequest.packageId -eq 'battlecryvoicetuner') 'grouping repair lost its exact VDB ownership scope.'

    New-Item -ItemType Directory -Path $packageRoot -Force | Out-Null
    Set-Content -LiteralPath (Join-Path $packageRoot 'BattlecryVoiceTuner.dll') -Value 'fixture' -Encoding UTF8
    Set-Content -LiteralPath (Join-Path $packageRoot 'README.txt') -Value 'fixture' -Encoding UTF8
    Compress-Archive -LiteralPath $packageRoot -DestinationPath $archivePath

    $stage = & (Join-Path $PSScriptRoot 'Stage-VortexMod.ps1') `
        -ModRoot (Join-Path $RepoRoot 'mods\BattlecryVoiceTuner') `
        -PackageArchive $archivePath `
        -VortexDevelopmentBridgeRoot $bridgeRoot `
        -AcknowledgementWaitSeconds 0 |
        Select-Object -Last 1
    Assert-VdbContract ($stage.Status -eq 'pending') 'stage without a consumer must remain pending.'
    Assert-VdbContract ($stage.ActivationStatus -eq 'pending') 'a pending stage must not claim activation.'
    Assert-VdbContract ($stage.DeploymentStatus -eq 'not-requested') 'ordinary stage requested deployment.'
    $stageReceiptPath = [string]$stage.StageReceiptPath
    Assert-VdbContract (Test-Path -LiteralPath $stageReceiptPath -PathType Leaf) 'stage receipt was not retained.'
    Assert-VdbContract ($stageReceiptPath.StartsWith((Join-Path $RepoRoot '.vdb\stage-receipts'), [System.StringComparison]::OrdinalIgnoreCase)) 'stage receipt was not written to durable local state.'

    $requestPath = Join-Path $bridgeRoot "requests\$($stage.RequestId).json"
    $request = [System.IO.File]::ReadAllText($requestPath) | ConvertFrom-Json
    Assert-VdbContract ($request.operation -eq 'stage') 'stage request used the wrong operation.'
    Assert-VdbContract ($request.projectId -eq 'grailwright' -and $request.packageId -eq 'battlecryvoicetuner') 'stage request lost stable package identity.'
    $battlecryPackage = @($config.packages | Where-Object { [string]$_.id -eq 'battlecryvoicetuner' })[0]
    Assert-VdbContract ([string]$battlecryPackage.logicalFileName -eq 'Battlecry Voice Tuner') 'Battlecry lost its canonical Vortex grouping identity.'
    Assert-VdbContract ($null -eq $request.payload.profileId) 'stage-only request unexpectedly selected a profile.'
    Assert-VdbContract (-not (Test-Path -LiteralPath (Join-Path $bridgeRoot 'grouping-requests'))) 'legacy grouping queue was written.'

    $archive = Get-Item -LiteralPath $archivePath
    $sha256 = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant()
    $md5 = (Get-FileHash -LiteralPath $archivePath -Algorithm MD5).Hash.ToLowerInvariant()
    $releaseReceipt = [pscustomobject]@{
        packageName = 'BattlecryVoiceTuner'
        version = [string]$manifest.version
        nexus = [pscustomobject]@{
            gameDomain = 'taintedgrailthefallofavalon'
            gameScopedModId = '252'
            fileGroupId = '7733376'
            v3VersionId = '25280177505854'
            vortexFileId = '1598'
        }
        archive = [pscustomobject]@{
            md5 = $md5
            sha256 = $sha256
            sizeBytes = [int64]$archive.Length
        }
    }
    $promotion = Queue-VortexDevelopmentBridgePromotion `
        -RepoRoot $RepoRoot `
        -Manifest $manifest `
        -Receipt $releaseReceipt `
        -ArchivePath $archivePath `
        -BridgeRoot $bridgeRoot
    Assert-VdbContract ($promotion.Status -eq 'pending-stage') 'an incomplete stage was allowed to race promotion.'
    Assert-VdbContract ([string]::IsNullOrWhiteSpace($promotion.RequestPath)) 'an incomplete stage wrote a promotion payload.'

    $completedStageReceipt = [System.IO.File]::ReadAllText($stageReceiptPath) | ConvertFrom-Json
    $completedStageReceipt.status = 'completed'
    Write-VortexDevelopmentBridgeJsonAtomic -Path $stageReceiptPath -Value $completedStageReceipt
    $promotion = Queue-VortexDevelopmentBridgePromotion `
        -RepoRoot $RepoRoot `
        -Manifest $manifest `
        -Receipt $releaseReceipt `
        -ArchivePath $archivePath `
        -BridgeRoot $bridgeRoot
    Assert-VdbContract ($promotion.Status -eq 'queued') 'completed exact stage was not queued for VDB promotion.'
    Assert-VdbContract ($promotion.BuildId -eq $stage.BuildId) 'promotion did not retain the exact staged build identity.'
    $promotionRequest = [System.IO.File]::ReadAllText((Join-Path $bridgeRoot "requests\$($promotion.RequestId).json")) | ConvertFrom-Json
    Assert-VdbContract ($promotionRequest.operation -eq 'promote') 'promotion request used the wrong operation.'
    Assert-VdbContract ($promotionRequest.payload.release.gameScopedFileId -eq '1598') 'promotion lost the immutable Vortex file ID.'
    Assert-VdbContract ($promotionRequest.payload.release.groupId -eq '7733376') 'promotion confused the file group identity.'

    $releaseReceipt.nexus.vortexFileId = ''
    $pending = Queue-VortexDevelopmentBridgePromotion `
        -RepoRoot $RepoRoot `
        -Manifest $manifest `
        -Receipt $releaseReceipt `
        -ArchivePath $archivePath `
        -BridgeRoot (Join-Path $scratchRoot 'pending-bridge')
    Assert-VdbContract ($pending.Status -eq 'pending-vortex-file-id') 'unresolved Vortex file identity did not fail closed.'

    $legacyStageReceiptPath = Join-Path $RepoRoot ".codex-temp\vdb-stage-receipts\battlecryvoicetuner\$($manifest.version)-$($stage.BuildId).json"
    New-Item -ItemType Directory -Path (Split-Path -Parent $legacyStageReceiptPath) -Force | Out-Null
    Copy-Item -LiteralPath $stageReceiptPath -Destination $legacyStageReceiptPath -Force
    Remove-Item -LiteralPath $stageReceiptPath -Force
    $legacyReceipt = Find-VortexDevelopmentBridgeStageReceipt -RepoRoot $RepoRoot -PackageId 'battlecryvoicetuner' -Version ([string]$manifest.version) -ArchiveSha256 $sha256
    Assert-VdbContract ($null -ne $legacyReceipt -and [string]$legacyReceipt.buildId -eq [string]$stage.BuildId) 'legacy scratch receipt fallback was lost.'

    Write-Host 'Vortex Development Bridge contracts passed.'
}
finally {
    if (-not [string]::IsNullOrWhiteSpace($stageReceiptPath) -and (Test-Path -LiteralPath $stageReceiptPath)) {
        Remove-Item -LiteralPath $stageReceiptPath -Force
    }
    if (-not [string]::IsNullOrWhiteSpace($legacyStageReceiptPath) -and (Test-Path -LiteralPath $legacyStageReceiptPath)) {
        Remove-Item -LiteralPath $legacyStageReceiptPath -Force
    }
    if (Test-Path -LiteralPath $scratchRoot) {
        Remove-Item -LiteralPath $scratchRoot -Recurse -Force
    }
}
