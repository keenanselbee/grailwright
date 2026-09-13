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

    Set-Content -LiteralPath $retained -Value 'corrupt retained archive' -Encoding UTF8
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '1.0.0' -ArchivePath $initialArchive } 'retained staged archive is missing or changed' 'a corrupt retained archive must fail closed.'

    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'Fixture!' -Version '4.0.0' -ArchivePath $initialArchive } 'Invalid staged package/version identity' 'invalid package IDs must be rejected.'
    Assert-Throws { Resolve-VortexStageArchive -RepoRoot $fixtureRepo -PackageId 'fixturemod' -Version '4.0' -ArchivePath $initialArchive } 'Invalid staged package/version identity' 'invalid versions must be rejected.'
}
finally {
    if (Test-Path -LiteralPath $scratchRoot) {
        $scratchPrefix = [IO.Path]::GetFullPath($scratchParent).TrimEnd('\') + '\'
        $resolvedScratchRoot = [IO.Path]::GetFullPath($scratchRoot)
        if (-not $resolvedScratchRoot.StartsWith($scratchPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to remove staged-version fixture outside .codex-temp: $resolvedScratchRoot"
        }
        Remove-Item -LiteralPath $scratchRoot -Recurse -Force
    }
}

Write-Host 'Vortex staged-version contracts passed.'
