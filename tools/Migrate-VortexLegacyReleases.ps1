[CmdletBinding()]
param(
    [string]$Mod = '',
    [string]$Version = '',
    [switch]$Apply,
    [switch]$AllVerified,
    [Alias('VortexMetadataBridgeRoot')][string]$VortexDevelopmentBridgeRoot = '',
    [ValidateRange(0, 60)][int]$AcknowledgementWaitSeconds = 30
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$RepoRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'NexusReleaseReceipts.ps1')
. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')

if ($AllVerified -and -not $Apply) {
    throw '-AllVerified is available only with -Apply.'
}
if ($Apply -and -not $AllVerified -and [string]::IsNullOrWhiteSpace($Mod)) {
    throw 'Apply requires one explicit -Mod or -AllVerified.'
}
if ($AllVerified -and (-not [string]::IsNullOrWhiteSpace($Mod) -or -not [string]::IsNullOrWhiteSpace($Version))) {
    throw '-AllVerified cannot be combined with -Mod or -Version.'
}

function Assert-ContainedMigrationPath {
    param([string]$Root, [string]$Path, [string]$Message)

    $fullRoot = [System.IO.Path]::GetFullPath($Root).TrimEnd('\')
    $fullPath = [System.IO.Path]::GetFullPath($Path)
    if (-not $fullPath.StartsWith($fullRoot + '\', [System.StringComparison]::OrdinalIgnoreCase)) {
        throw $Message
    }
    return $fullPath
}

function Test-MigrationAlias {
    param([string]$Value, [string[]]$Aliases)

    return @($Aliases | Where-Object {
        [string]::Equals($_, $Value, [System.StringComparison]::OrdinalIgnoreCase)
    }).Count -gt 0
}

function Invoke-LegacyMigrationRequest {
    param([string]$Command, [object]$Candidate)

    $queued = Invoke-VortexDevelopmentBridge `
        -RepoRoot $RepoRoot `
        -BridgeRoot $VortexDevelopmentBridgeRoot `
        -Arguments @(
            $Command,
            '--project', 'grailwright',
            '--package', [string]$Candidate.PackageId,
            '--staged-id', [string]$Candidate.StagedId,
            '--migration', [string]$Candidate.MigrationPath
        )
    $waited = Invoke-VortexDevelopmentBridge `
        -RepoRoot $RepoRoot `
        -BridgeRoot $VortexDevelopmentBridgeRoot `
        -AcceptedExitCodes @(0, 2) `
        -Arguments @('wait', '--request', [string]$queued.Result.id, '--seconds', [string]$AcknowledgementWaitSeconds)
    $status = [string]$waited.Result.status
    if ($status -in @('failed', 'expired', 'interrupted')) {
        throw "VDB $Command failed for '$($Candidate.PackageName)' $($Candidate.Version): $($waited.Result.error)"
    }
    if ($status -ne 'completed') {
        throw "VDB $Command remains '$status' for '$($Candidate.PackageName)' $($Candidate.Version)."
    }
    return [pscustomobject]@{
        RequestId = [string]$queued.Result.id
        Status = $status
        Result = $waited.Result.result
    }
}

$legacyRoot = Join-Path $env:APPDATA 'Vortex\grailwright-nexus-metadata'
$requestRoot = Join-Path $legacyRoot 'requests'
$ackRoot = Join-Path $legacyRoot 'acknowledgements'
$archiveRoot = Join-Path $legacyRoot 'archives'
foreach ($requiredPath in @($requestRoot, $ackRoot, $archiveRoot)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Container)) {
        throw "Legacy Grailwright metadata state is missing: $requiredPath"
    }
}

$groupingAcknowledgements = @(Get-ChildItem -LiteralPath $ackRoot -File -Filter '*.json' | ForEach-Object {
    $acknowledgement = [System.IO.File]::ReadAllText($_.FullName) | ConvertFrom-Json
    if (($acknowledgement.PSObject.Properties.Name -contains 'status') -and
        [string]$acknowledgement.status -eq 'local-grouped' -and
        ($acknowledgement.PSObject.Properties.Name -contains 'stagedModId') -and
        ($acknowledgement.PSObject.Properties.Name -contains 'gameId') -and
        ($acknowledgement.PSObject.Properties.Name -contains 'grouping') -and
        $null -ne $acknowledgement.grouping -and
        ($acknowledgement.grouping.PSObject.Properties.Name -contains 'source') -and
        ($acknowledgement.grouping.PSObject.Properties.Name -contains 'modId') -and
        ($acknowledgement.grouping.PSObject.Properties.Name -contains 'logicalFileName') -and
        -not [string]::IsNullOrWhiteSpace([string]$acknowledgement.grouping.logicalFileName)) {
        $acknowledgement
    }
})

$configPath = Join-Path $RepoRoot 'vdb.json'
$config = [System.IO.File]::ReadAllText($configPath) | ConvertFrom-Json
$receipts = @((Read-NexusReleaseReceiptStore -RepoRoot $RepoRoot).receipts)
$manifests = @(Get-ChildItem -LiteralPath (Join-Path $RepoRoot 'mods') -Recurse -File -Filter 'mod.json' | ForEach-Object {
    $manifest = [System.IO.File]::ReadAllText($_.FullName) | ConvertFrom-Json
    [pscustomobject]@{ Manifest = $manifest; Path = $_.FullName }
})
$scratchRoot = Join-Path $RepoRoot '.codex-temp\vdb-legacy-migrations'
New-Item -ItemType Directory -Path $scratchRoot -Force | Out-Null

$candidates = New-Object 'System.Collections.Generic.List[object]'
foreach ($requestFile in @(Get-ChildItem -LiteralPath $requestRoot -File -Filter '*.json' | Sort-Object Name)) {
    $request = [System.IO.File]::ReadAllText($requestFile.FullName) | ConvertFrom-Json
    if ([string]$request.requestType -ne 'nexus-promotion') {
        continue
    }
    if (Test-Path -LiteralPath (Join-Path $ackRoot "$($request.requestId).json") -PathType Leaf) {
        continue
    }

    $manifestMatches = @($manifests | Where-Object {
        [string]::Equals([string]$_.Manifest.packageName, [string]$request.packageName, [System.StringComparison]::OrdinalIgnoreCase)
    })
    if ($manifestMatches.Count -ne 1) {
        throw "Legacy request '$($request.requestId)' does not resolve to one authored packageName '$($request.packageName)'."
    }
    $manifest = $manifestMatches[0].Manifest
    $aliases = @([string]$manifest.id, [string]$manifest.packageName, [string]$manifest.displayName, [string](Split-Path -Leaf (Split-Path -Parent $manifestMatches[0].Path)))
    if (-not [string]::IsNullOrWhiteSpace($Mod) -and -not (Test-MigrationAlias -Value $Mod -Aliases $aliases)) {
        continue
    }
    if (-not [string]::IsNullOrWhiteSpace($Version) -and [string]$request.version -ne $Version) {
        continue
    }

    $packageId = ([string]$manifest.id).ToLowerInvariant()
    $packageMatches = @($config.packages | Where-Object { [string]$_.id -eq $packageId })
    if ($packageMatches.Count -ne 1 -or $null -eq $packageMatches[0].nexus) {
        throw "Legacy request '$($request.requestId)' has no unique published VDB package '$packageId'."
    }
    $package = $packageMatches[0]
    if ([string]$request.gameId -ne [string]$config.gameId -or
        [string]$request.nexus.modId -ne [string]$package.nexus.gameScopedModId) {
        throw "Legacy request '$($request.requestId)' does not match the current VDB game and Nexus page identity."
    }

    $exactGroupingAcknowledgements = @($groupingAcknowledgements | Where-Object {
        [string]::Equals([string]$_.stagedModId, [string]$request.stagedModId, [System.StringComparison]::OrdinalIgnoreCase) -and
        [string]$_.gameId -eq [string]$request.gameId -and
        [string]$_.grouping.source -eq 'grailwright-local' -and
        [string]$_.grouping.modId -eq [string]$request.nexus.modId
    })
    $groupingIdentityTuples = @($exactGroupingAcknowledgements | ForEach-Object {
        "$($_.grouping.source)|$($_.grouping.modId)|$($_.grouping.logicalFileName)"
    } | Sort-Object -Unique)
    if ($groupingIdentityTuples.Count -gt 1) {
        throw "Legacy request '$($request.requestId)' has conflicting exact grouping acknowledgements."
    }
    $legacyLogicalFileName = [string]$request.nexus.logicalFileName
    $identityEvidence = 'unacknowledged-staged-folder'
    $allowUnattributed = $true
    if ($groupingIdentityTuples.Count -eq 1) {
        $legacyLogicalFileName = [string]$exactGroupingAcknowledgements[0].grouping.logicalFileName
        $identityEvidence = 'local-grouping-acknowledgement'
        $allowUnattributed = $false
    }

    $receiptMatches = @($receipts | Where-Object {
        [string]::Equals([string]$_.packageName, [string]$request.packageName, [System.StringComparison]::OrdinalIgnoreCase) -and
        [string]$_.version -eq [string]$request.version -and
        [string]$_.archive.sha256 -eq [string]$request.archive.sha256 -and
        [string]$_.archive.md5 -eq [string]$request.archive.md5 -and
        [string]$_.archive.sizeBytes -eq [string]$request.archive.sizeBytes -and
        [string]$_.nexus.gameScopedModId -eq [string]$request.nexus.modId -and
        [string]$_.nexus.vortexFileId -eq [string]$request.nexus.fileId -and
        [string]$_.nexus.v3VersionId -eq [string]$request.nexus.v3VersionId
    })
    if ($receiptMatches.Count -ne 1) {
        throw "Legacy request '$($request.requestId)' has no unique immutable Nexus release receipt."
    }
    $receipt = $receiptMatches[0]
    if ([string]$receipt.nexus.fileGroupId -ne [string]$package.nexus.groupId -or
        [string]$receipt.nexus.gameDomain -ne [string]$package.nexus.gameDomain) {
        throw "Legacy request '$($request.requestId)' receipt does not match the configured Nexus file group."
    }

    $archivePath = Assert-ContainedMigrationPath -Root $archiveRoot -Path ([string]$request.archivePath) -Message "Legacy request '$($request.requestId)' archive escapes retained legacy storage."
    if (-not (Test-Path -LiteralPath $archivePath -PathType Leaf)) {
        throw "Legacy request '$($request.requestId)' archive is missing: $archivePath"
    }
    if (-not [string]::Equals((Split-Path -Leaf $archivePath), [string]$request.archive.fileName, [System.StringComparison]::OrdinalIgnoreCase)) {
        throw "Legacy request '$($request.requestId)' archive filename no longer matches its retained path."
    }
    $archive = Get-Item -LiteralPath $archivePath
    if ([string]$archive.Length -ne [string]$request.archive.sizeBytes -or
        (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant() -ne [string]$request.archive.sha256 -or
        (Get-FileHash -LiteralPath $archivePath -Algorithm MD5).Hash.ToLowerInvariant() -ne [string]$request.archive.md5) {
        throw "Legacy request '$($request.requestId)' archive fingerprints changed."
    }

    $stagingRoot = Join-Path $env:APPDATA "Vortex\$($config.gameId)\mods"
    $stagingPath = Assert-ContainedMigrationPath -Root $stagingRoot -Path ([string]$request.stagingPath) -Message "Legacy request '$($request.requestId)' staging path escapes the expected Vortex staging root."
    if ((Split-Path -Leaf $stagingPath) -ne [string]$request.stagedModId -or
        -not (Test-Path -LiteralPath $stagingPath -PathType Container)) {
        throw "Legacy request '$($request.requestId)' staged folder is missing or has a different identity."
    }

    $migrationPath = Join-Path $scratchRoot "$($request.requestId).json"
    Write-VortexDevelopmentBridgeJsonAtomic -Path $migrationPath -Value ([pscustomobject]@{
        schemaVersion = 1
        type = 'vdb-legacy-publication-migration'
        projectId = 'grailwright'
        packageId = $packageId
        gameId = [string]$config.gameId
        stagedId = [string]$request.stagedModId
        expected = [pscustomobject]@{
            source = 'grailwright-local'
            logicalFileName = $legacyLogicalFileName
            modId = [string]$request.nexus.modId
            version = [string]$request.version
            # Legacy staging could create the folder before its grouping request was consumed.
            # The bridge accepts this only when all four live identity fields are absent and
            # the exact staged ID, folder inventory, and immutable release receipt still match.
            allowUnattributed = $allowUnattributed
        }
        nexus = [pscustomobject]@{
            gameDomain = [string]$receipt.nexus.gameDomain
            gameScopedModId = [string]$receipt.nexus.gameScopedModId
            groupId = [string]$receipt.nexus.fileGroupId
            gameScopedFileId = [string]$receipt.nexus.vortexFileId
            versionId = [string]$receipt.nexus.v3VersionId
            # Old download records may retain only the exact archive fingerprint.
            # The signed receipt supplies attribution only when Vortex returns one
            # wholly unattributed MD5-and-size match and no ambiguous alternative.
            allowUnattributedArchive = $true
        }
        archive = [pscustomobject]@{
            path = $archivePath
            sha256 = [string]$receipt.archive.sha256
            md5 = [string]$receipt.archive.md5
            size = [int64]$receipt.archive.sizeBytes
            fileName = [string]$request.archive.fileName
        }
    })
    $candidates.Add([pscustomobject]@{
        RequestId = [string]$request.requestId
        PackageId = $packageId
        PackageName = [string]$request.packageName
        DisplayName = [string]$manifest.displayName
        Version = [string]$request.version
        StagedId = [string]$request.stagedModId
        LegacyLogicalFileName = $legacyLogicalFileName
        CanonicalLogicalFileName = [string]$package.logicalFileName
        IdentityEvidence = $identityEvidence
        GroupingAcknowledgementIds = @($exactGroupingAcknowledgements | ForEach-Object { [string]$_.requestId })
        MigrationPath = $migrationPath
        DryRun = $null
        Apply = $null
    })
}

if ($candidates.Count -eq 0) {
    throw 'No unacknowledged receipt-backed legacy Nexus promotion request matches the requested scope.'
}
if ($Apply -and -not $AllVerified -and $candidates.Count -ne 1) {
    throw "Apply scope resolved to $($candidates.Count) candidates. Specify -Version or use -AllVerified after reviewing the full dry run."
}

Invoke-VortexDevelopmentBridge -RepoRoot $RepoRoot -BridgeRoot $VortexDevelopmentBridgeRoot -Arguments @('register', '--config', $configPath) | Out-Null
foreach ($candidate in $candidates) {
    $candidate.DryRun = Invoke-LegacyMigrationRequest -Command 'legacy-publication-dry-run' -Candidate $candidate
}
if ($Apply) {
    foreach ($candidate in $candidates) {
        $candidate.Apply = Invoke-LegacyMigrationRequest -Command 'legacy-publication-apply' -Candidate $candidate
    }
}

$candidates | ForEach-Object {
    [pscustomobject]@{
        PackageName = $_.PackageName
        Version = $_.Version
        StagedId = $_.StagedId
        LegacyLogicalFileName = $_.LegacyLogicalFileName
        CanonicalLogicalFileName = $_.CanonicalLogicalFileName
        IdentityEvidence = $_.IdentityEvidence
        GroupingAcknowledgementIds = $_.GroupingAcknowledgementIds
        DryRunRequestId = $_.DryRun.RequestId
        DryRunStatus = $_.DryRun.Status
        DryRunResult = $_.DryRun.Result
        ApplyRequestId = $(if ($null -ne $_.Apply) { $_.Apply.RequestId } else { '' })
        ApplyStatus = $(if ($null -ne $_.Apply) { $_.Apply.Status } else { 'not-requested' })
        ApplyResult = $(if ($null -ne $_.Apply) { $_.Apply.Result } else { $null })
    }
}
