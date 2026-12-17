[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$stageSource = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'VortexStageVersion.ps1') -Raw
$stageCaller = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Stage-VortexMod.ps1') -Raw
$publishSource = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Publish-NexusMod.ps1') -Raw

function Assert-StageVersion {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) {
        throw "Vortex staged-version contract failed: $Message"
    }
}

foreach ($required in @(
    'function Get-VortexArchivePayloadHash',
    'function Resolve-VortexStageArchive',
    '[switch]$ReadOnly',
    'payloadSha256',
    'archiveSha256',
    '.vdb\release-archives',
    'Bump the mod version')) {
    Assert-StageVersion ($stageSource.Contains($required)) "VortexStageVersion omits $required"
}
Assert-StageVersion ($stageCaller.Contains('Resolve-VortexStageArchive -RepoRoot $RepoRoot') -and -not $stageCaller.Contains('-ReadOnly')) 'ordinary staging does not create or validate a writable reservation.'
Assert-StageVersion ($publishSource.Contains('Resolve-VortexStageArchive -RepoRoot $RepoRoot') -and $publishSource.Contains('-ReadOnly')) 'publisher does not validate retained stage bytes read-only.'

. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')
. (Join-Path $PSScriptRoot 'VortexStageVersion.ps1')
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

function New-FixtureZip {
    param(
        [string] $Path,
        [object[]] $Entries,
        [int] $TimestampOffsetSeconds = 0
    )

    $directory = Split-Path -Parent $Path
    New-Item -ItemType Directory -Path $directory -Force | Out-Null
    if (Test-Path -LiteralPath $Path) {
        Remove-Item -LiteralPath $Path -Force
    }
    $archive = [System.IO.Compression.ZipFile]::Open(
        $Path,
        [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        foreach ($item in $Entries) {
            $entry = $archive.CreateEntry([string] $item.Name)
            $entry.LastWriteTime = [DateTimeOffset]::new(
                [DateTime]::SpecifyKind([DateTime]'2025-01-01T00:00:00', [DateTimeKind]::Utc).AddSeconds($TimestampOffsetSeconds))
            $writer = New-Object System.IO.StreamWriter($entry.Open(), [Text.Encoding]::UTF8)
            try {
                $writer.Write([string] $item.Content)
            }
            finally {
                $writer.Dispose()
            }
        }
    }
    finally {
        $archive.Dispose()
    }
}

function Assert-Throws {
    param(
        [scriptblock] $Action,
        [string] $ExpectedMessage,
        [string] $Message
    )

    try {
        & $Action
    }
    catch {
        if ($_.Exception.Message -like "*$ExpectedMessage*") {
            return
        }
        throw "$Message Actual error: $($_.Exception.Message)"
    }
    throw "$Message No error was raised."
}

$scratchParent = Join-Path $repoRoot '.codex-temp'
New-Item -ItemType Directory -Path $scratchParent -Force | Out-Null
$scratchRoot = Join-Path $scratchParent ('stage-version-contract-' + [guid]::NewGuid().ToString('N'))
$succeeded = $false
try {
    $fixtureRepo = Join-Path $scratchRoot 'repo'
    $archives = Join-Path $scratchRoot 'archives'
    New-Item -ItemType Directory -Path $fixtureRepo -Force | Out-Null

    $initialArchive = Join-Path $archives 'Fixture Mod 1.0.0.zip'
    $samePayloadArchive = Join-Path $archives 'repacked-same-payload.zip'
    $changedArchive = Join-Path $archives 'changed-bytes.zip'
    $addedArchive = Join-Path $archives 'added-file.zip'
    $removedArchive = Join-Path $archives 'removed-file.zip'
    New-FixtureZip -Path $initialArchive -Entries @(
        [pscustomobject]@{ Name = 'FixtureMod/a.txt'; Content = 'alpha' },
        [pscustomobject]@{ Name = 'FixtureMod/b.txt'; Content = 'bravo' }
    )

    $retained = Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $initialArchive
    Assert-StageVersion (Test-Path -LiteralPath $retained -PathType Leaf) 'first reservation did not retain the archive.'
    Assert-StageVersion ($retained -ne $initialArchive) 'first reservation returned the mutable input archive.'
    $retainedHash = (Get-FileHash -LiteralPath $retained -Algorithm SHA256).Hash

    $identicalRetry = Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $initialArchive
    Assert-StageVersion ($identicalRetry -eq $retained) 'an identical retry did not reuse the retained archive.'

    New-FixtureZip -Path $samePayloadArchive -TimestampOffsetSeconds 3600 -Entries @(
        [pscustomobject]@{ Name = 'FixtureMod/b.txt'; Content = 'bravo' },
        [pscustomobject]@{ Name = 'FixtureMod/a.txt'; Content = 'alpha' }
    )
    $repackedRetry = Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $samePayloadArchive
    Assert-StageVersion ($repackedRetry -eq $retained) 'same payload with different ZIP order/timestamp did not reuse the exact retained archive.'
    Assert-StageVersion ((Get-FileHash -LiteralPath $retained -Algorithm SHA256).Hash -eq $retainedHash) 'same-payload retry replaced retained bytes.'

    New-FixtureZip -Path $changedArchive -Entries @(
        [pscustomobject]@{ Name = 'FixtureMod/a.txt'; Content = 'changed' },
        [pscustomobject]@{ Name = 'FixtureMod/b.txt'; Content = 'bravo' }
    )
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $changedArchive } 'Bump the mod version' 'changed bytes must be blocked by the existing reservation.'

    New-FixtureZip -Path $addedArchive -Entries @(
        [pscustomobject]@{ Name = 'FixtureMod/a.txt'; Content = 'alpha' },
        [pscustomobject]@{ Name = 'FixtureMod/b.txt'; Content = 'bravo' },
        [pscustomobject]@{ Name = 'FixtureMod/c.txt'; Content = 'charlie' }
    )
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $addedArchive } 'Bump the mod version' 'added files must be blocked by the existing reservation.'

    New-FixtureZip -Path $removedArchive -Entries @(
        [pscustomobject]@{ Name = 'FixtureMod/a.txt'; Content = 'alpha' }
    )
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $removedArchive } 'Bump the mod version' 'removed files must be blocked by the existing reservation.'

    $newVersion = Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.1' -ArchivePath $changedArchive
    Assert-StageVersion (Test-Path -LiteralPath $newVersion -PathType Leaf) 'a changed package could not reserve a new version.'

    $pendingReceiptPath = Join-Path $fixtureRepo '.vdb\stage-receipts\fixturemod\1.0.1-pending.json'
    Write-VortexDevelopmentBridgeJsonAtomic -Path $pendingReceiptPath -Value ([pscustomobject]@{
        packageId = 'fixturemod'; version = '1.0.1'; buildId = 'pending'; archiveSha256 = (Get-FileHash -LiteralPath $newVersion -Algorithm SHA256).Hash.ToLowerInvariant(); status = 'pending'
    })
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.1' -ArchivePath $addedArchive } 'Bump the mod version' 'pending/reserved stage version must block changed bytes before queueing.'

    $legacyRepo = Join-Path $scratchRoot 'legacy-repo'
    New-Item -ItemType Directory -Path $legacyRepo -Force | Out-Null
    $legacyReceiptPath = Join-Path $legacyRepo '.vdb\stage-receipts\fixturemod\2.0.0-legacy.json'
    $legacyHash = (Get-FileHash -LiteralPath $initialArchive -Algorithm SHA256).Hash.ToLowerInvariant()
    Write-VortexDevelopmentBridgeJsonAtomic -Path $legacyReceiptPath -Value ([pscustomobject]@{
        packageId = 'fixturemod'; version = '2.0.0'; buildId = 'legacy'; archiveSha256 = $legacyHash; archivePath = ''; status = 'completed'
    })
    $legacyAccepted = Resolve-VortexStageArchive -RepoRoot $legacyRepo -PackageId 'fixturemod' -Version '2.0.0' -ArchivePath $initialArchive -ReadOnly
    Assert-StageVersion ($legacyAccepted -eq [IO.Path]::GetFullPath($initialArchive)) 'matching legacy receipt was not accepted read-only.'
    Assert-StageVersion (-not (Test-Path -LiteralPath (Join-Path $legacyRepo '.vdb\staged-versions\fixturemod\2.0.0.json'))) 'read-only legacy publication created a reservation.'
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $legacyRepo -PackageId 'fixturemod' -Version '2.0.0' -ArchivePath $changedArchive -ReadOnly } 'Bump the mod version' 'changed bytes must not match a legacy stage receipt.'

    $invalidLegacyPath = Join-Path $legacyRepo '.vdb\stage-receipts\fixturemod\2.0.2-invalid.json'
    Write-VortexDevelopmentBridgeJsonAtomic -Path $invalidLegacyPath -Value ([pscustomobject]@{
        packageId = 'fixturemod'; version = '2.0.2'; buildId = 'invalid'; archiveSha256 = ''; status = 'completed'
    })
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $legacyRepo -PackageId 'fixturemod' -Version '2.0.2' -ArchivePath $initialArchive -ReadOnly } 'Invalid legacy stage receipt' 'legacy receipts without a hash must fail closed.'

    $readOnlyRepo = Join-Path $scratchRoot 'read-only-repo'
    New-Item -ItemType Directory -Path $readOnlyRepo -Force | Out-Null
    $readOnlyArchive = Resolve-VortexStageArchive -RepoRoot $readOnlyRepo -PackageId 'fixturemod' -Version '3.0.0' -ArchivePath $initialArchive -ReadOnly
    Assert-StageVersion ($readOnlyArchive -eq [IO.Path]::GetFullPath($initialArchive)) 'read-only publication did not retain the supplied archive path when unreserved.'
    Assert-StageVersion (-not (Test-Path -LiteralPath (Join-Path $readOnlyRepo '.vdb\staged-versions\fixturemod\3.0.0.json'))) 'read-only publication created a reservation.'

    $oldRepo = Join-Path $scratchRoot 'before-move'
    $movedRepo = Join-Path $scratchRoot 'after-move'
    $oldArchive = Resolve-VortexStageArchive -RepoRoot $oldRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $initialArchive
    $recordRelative = '.vdb\staged-versions\fixturemod\1.0.0.json'
    $recordHash = (Get-FileHash -LiteralPath (Join-Path $oldRepo $recordRelative) -Algorithm SHA256).Hash
    foreach ($ownedPath in @($oldRepo, $movedRepo)) {
        Assert-StageVersion ([IO.Path]::GetFullPath($ownedPath).StartsWith([IO.Path]::GetFullPath($scratchRoot).TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) 'move fixture escaped its owned directory.'
    }
    Move-Item -LiteralPath $oldRepo -Destination $movedRepo
    $movedArchive = $oldArchive.Replace($oldRepo, $movedRepo)
    $movedRetry = Resolve-VortexStageArchive -RepoRoot $movedRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $samePayloadArchive -ReadOnly
    Assert-StageVersion ($movedRetry -eq $movedArchive) 'moved reservation did not resolve the original archive.'
    Assert-StageVersion ((Get-FileHash -LiteralPath (Join-Path $movedRepo $recordRelative) -Algorithm SHA256).Hash -eq $recordHash) 'relocation rewrote the original reservation.'
    Assert-StageVersion ((Get-FileHash -LiteralPath $movedArchive -Algorithm SHA256).Hash -eq $retainedHash) 'relocation changed the reserved archive bytes.'
    $legacyMovedRepo = Join-Path $scratchRoot 'moved-legacy-repo'
    $legacyMovedArchive = Join-Path $legacyMovedRepo ('.vdb\release-archives\fixturemod\1.0.0\' + [IO.Path]::GetFileName($oldArchive))
    New-Item -ItemType Directory -Path (Split-Path -Parent $legacyMovedArchive) -Force | Out-Null
    Copy-Item -LiteralPath $movedArchive -Destination $legacyMovedArchive
    Write-VortexDevelopmentBridgeJsonAtomic -Path (Join-Path $legacyMovedRepo '.vdb\stage-receipts\fixturemod\1.0.0-a-unavailable.json') -Value @{
        packageId = 'fixturemod'; version = '1.0.0'; buildId = 'unavailable'; archiveSha256 = ('1' * 64); archivePath = (Join-Path $archives 'missing.zip')
    }
    $legacyMovedReceipt = Join-Path $legacyMovedRepo '.vdb\stage-receipts\fixturemod\1.0.0-z-retained.json'
    Write-VortexDevelopmentBridgeJsonAtomic -Path $legacyMovedReceipt -Value @{
        packageId = 'fixturemod'; version = '1.0.0'; buildId = 'retained'; archiveSha256 = $retainedHash; archivePath = $oldArchive
    }
    $legacyMovedHash = (Get-FileHash -LiteralPath $legacyMovedReceipt -Algorithm SHA256).Hash
    $legacyMovedRetry = Resolve-VortexStageArchive -RepoRoot $legacyMovedRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $samePayloadArchive -ReadOnly
    Assert-StageVersion ($legacyMovedRetry -eq $legacyMovedArchive) 'legacy receipt did not resolve moved exact bytes after an unavailable prior archive.'
    Assert-StageVersion ((Get-FileHash -LiteralPath $legacyMovedReceipt -Algorithm SHA256).Hash -eq $legacyMovedHash) 'legacy resolution rewrote its receipt.'
    Assert-Throws { Resolve-VortexRecordedArchive -RepoRoot $movedRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $oldArchive -ArchiveSha256 ('0' * 64) -RequireRetained } 'missing or changed' 'relocation accepted a wrong hash.'
    Assert-Throws { Resolve-VortexRecordedArchive -RepoRoot $movedRepo -PackageId 'othermod' -Version '1.0.0' -ArchivePath $oldArchive -ArchiveSha256 $retainedHash -RequireRetained } 'outside this repository' 'relocation accepted the wrong package.'
    Assert-Throws { Resolve-VortexRecordedArchive -RepoRoot $movedRepo -PackageId 'fixturemod' -Version '1.0.1' -ArchivePath $oldArchive -ArchiveSha256 $retainedHash -RequireRetained } 'outside this repository' 'relocation accepted the wrong version.'
    Assert-Throws { Resolve-VortexRecordedArchive -RepoRoot $movedRepo -PackageId 'othermod' -Version '1.0.0' -ArchivePath $movedArchive -ArchiveSha256 $retainedHash } 'outside this repository' 'receipt resolution accepted an existing retained archive for the wrong package.'
    Assert-Throws { Resolve-VortexRecordedArchive -RepoRoot $movedRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath ($oldArchive.Replace('\.vdb\', '\..\.vdb\')) -ArchiveSha256 $retainedHash -RequireRetained } 'Invalid recorded' 'relocation accepted traversal.'
    Assert-Throws { Resolve-VortexRecordedArchive -RepoRoot $movedRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $initialArchive -ArchiveSha256 $retainedHash -RequireRetained } 'outside this repository' 'reservation accepted a current archive outside its retained root.'

    # Run the actual promotion entrypoint against local adapters; no bridge request
    # or remote publication is available in this fixture.
    $promotionTools = Join-Path $movedRepo 'tools'
    $promotionMod = Join-Path $movedRepo 'mods\FixtureMod'
    New-Item -ItemType Directory -Path $promotionTools, $promotionMod -Force | Out-Null
    foreach ($scriptName in @('Promote-VortexRelease.ps1', 'NexusReleaseReceipts.ps1', 'VortexStageVersion.ps1')) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $scriptName) -Destination $promotionTools
    }
    @'
function Get-VortexDevelopmentBridgePackage { param($RepoRoot, $Manifest) return @{ PackageId = 'fixturemod' } }
function Find-VortexDevelopmentBridgeStageReceipt {
    param($RepoRoot, $PackageId, $Version, $ArchiveSha256)
    return Get-Content -LiteralPath (Join-Path $RepoRoot 'stage.json') -Raw | ConvertFrom-Json
}
function Queue-VortexDevelopmentBridgePromotion {
    param($RepoRoot, $Manifest, $Receipt, $ArchivePath, $BridgeRoot, $StageAcknowledgementWaitSeconds)
    return [pscustomobject]@{ Status = 'fixture-only'; ArchivePath = $ArchivePath }
}
'@ | Set-Content -LiteralPath (Join-Path $promotionTools 'VortexDevelopmentBridge.ps1') -Encoding UTF8
    '{"id":"fixturemod","packageName":"FixtureMod","displayName":"Fixture Mod","version":"1.0.0"}' |
        Set-Content -LiteralPath (Join-Path $promotionMod 'mod.json') -Encoding UTF8
    Write-VortexDevelopmentBridgeJsonAtomic -Path (Join-Path $movedRepo 'nexus-release-receipts.local.json') -Value @{
        schemaVersion = 1; receipts = @(@{ packageName = 'FixtureMod'; version = '1.0.0'; archive = @{ sha256 = $retainedHash } })
    }
    Write-VortexDevelopmentBridgeJsonAtomic -Path (Join-Path $movedRepo 'stage.json') -Value @{
        archivePath = $oldArchive; archiveSha256 = $retainedHash
    }
    $stageHash = (Get-FileHash -LiteralPath (Join-Path $movedRepo 'stage.json') -Algorithm SHA256).Hash
    $promotion = & (Join-Path $promotionTools 'Promote-VortexRelease.ps1') -Mod 'fixturemod'
    Assert-StageVersion ($promotion.Status -eq 'fixture-only' -and $promotion.ArchivePath -eq $movedArchive) 'promotion did not pass the exact moved archive to its adapter.'
    Assert-StageVersion ((Get-FileHash -LiteralPath (Join-Path $movedRepo 'stage.json') -Algorithm SHA256).Hash -eq $stageHash) 'promotion resolution rewrote its stage receipt.'

    $junction = Join-Path $movedRepo '.vdb\release-archives\linkedmod\1.0.0'
    New-Item -ItemType Directory -Path (Split-Path -Parent $junction) -Force | Out-Null
    New-Item -ItemType Junction -Path $junction -Target $archives | Out-Null
    try {
        Assert-Throws { Resolve-VortexRecordedArchive -RepoRoot $movedRepo -PackageId 'linkedmod' -Version '1.0.0' -ArchivePath (Join-Path $junction ([IO.Path]::GetFileName($initialArchive))) -ArchiveSha256 $retainedHash -RequireRetained } 'reparse points' 'retained archive resolution followed a junction.'
    }
    finally { [IO.Directory]::Delete($junction) }

    Set-Content -LiteralPath $movedArchive -Value 'changed moved archive' -Encoding UTF8
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $movedRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $initialArchive -ReadOnly } 'missing or changed' 'moved reservation accepted changed bytes.'
    Remove-Item -LiteralPath $movedArchive -Force
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $movedRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $initialArchive -ReadOnly } 'missing or changed' 'moved reservation accepted a missing archive.'

    Set-Content -LiteralPath $retained -Value 'corrupt retained archive' -Encoding UTF8
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $initialArchive } 'retained staged archive is missing or changed' 'a corrupt retained archive must fail closed.'

    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'Fixture!' -Version '4.0.0' -ArchivePath $initialArchive } 'Invalid staged package/version identity' 'invalid package IDs must be rejected.'
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '4.0' -ArchivePath $initialArchive } 'Invalid staged package/version identity' 'invalid versions must be rejected.'
    $succeeded = $true
}
finally {
    if ($succeeded -and (Test-Path -LiteralPath $scratchRoot)) {
        $scratchPrefix = [IO.Path]::GetFullPath($scratchParent).TrimEnd('\') + '\'
        $resolvedScratchRoot = [IO.Path]::GetFullPath($scratchRoot)
        if (-not $resolvedScratchRoot.StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to remove staged-version fixture outside .codex-temp: $resolvedScratchRoot"
        }
        $scratchItems = @(Get-Item -LiteralPath $scratchRoot -Force) + @(Get-ChildItem -LiteralPath $scratchRoot -Recurse -Force)
        if (@($scratchItems | Where-Object { $_.Attributes -band [IO.FileAttributes]::ReparsePoint }).Count -gt 0) {
            throw "Refusing to remove staged-version fixture containing reparse points: $resolvedScratchRoot"
        }
        Remove-Item -LiteralPath $scratchRoot -Recurse -Force
    }
    elseif (Test-Path -LiteralPath $scratchRoot) {
        Write-Warning "Retained failed staged-version fixture: $scratchRoot"
    }
}

Write-Host 'Vortex staged-version contracts passed.'
