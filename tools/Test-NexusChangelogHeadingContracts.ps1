[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$testsRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $repoRoot ".codex-temp\tests")
).TrimEnd("\") + "\"
$scratchRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $testsRoot "nexus-changelog-heading")
)

if (-not $scratchRoot.StartsWith(
    $testsRoot,
    [System.StringComparison]::OrdinalIgnoreCase
)) {
    throw "Scratch path escaped the repository test root: $scratchRoot"
}

function Assert-Contract {
    param(
        [bool]$Condition,
        [string]$Message
    )

    if (-not $Condition) {
        throw "Nexus changelog heading contract failed: $Message"
    }
}

function Invoke-PublishDryRun {
    param(
        [string]$PublishScript,
        [string]$ModRoot,
        [string]$ArchivePath,
        [string]$BaselineVersion
    )

    $outputs = @(& $PublishScript `
        -ModRoot $ModRoot `
        -ArchivePath $ArchivePath `
        -SkipBuild `
        -NexusUrl "https://www.nexusmods.com/taintedgrailthefallofavalon/mods/225" `
        -ModId "1" `
        -GroupId "1" `
        -AddChangelog `
        -DryRun `
        -DryRunChangelogBaselineVersion $BaselineVersion)
    return @($outputs | Where-Object {
        $_ -ne $null -and
        $_.PSObject.Properties.Name -contains "ChangelogEntries"
    } | Select-Object -First 1)
}

try {
    if (Test-Path -LiteralPath $scratchRoot) {
        Remove-Item -LiteralPath $scratchRoot -Recurse -Force
    }
    New-Item -ItemType Directory -Path $scratchRoot -Force | Out-Null
    $fixtureRepoRoot = Join-Path $scratchRoot "fixture-repository"
    $fixtureToolsRoot = Join-Path $fixtureRepoRoot "tools"
    $ksModRoot = Join-Path $fixtureRepoRoot "mods\KSAddons\HeadingFixtureAddon"
    $ordinaryModRoot = Join-Path $fixtureRepoRoot "mods\OrdinaryHeadingFixture"
    New-Item -ItemType Directory -Path $fixtureToolsRoot -Force | Out-Null
    New-Item -ItemType Directory -Path $ksModRoot -Force | Out-Null
    New-Item -ItemType Directory -Path $ordinaryModRoot -Force | Out-Null

    foreach ($file in @(
        "Publish-NexusMod.ps1",
        "Lock-Operation.ps1",
        "NexusAutomation.ps1",
        "NexusLiveState.ps1",
        "NexusReleaseReceipts.ps1",
        "VortexDevelopmentBridge.ps1"
    )) {
        Copy-Item -LiteralPath (Join-Path $PSScriptRoot $file) -Destination (Join-Path $fixtureToolsRoot $file)
    }

    @'
{
  "id": "HeadingFixtureAddon",
  "displayName": "KS Heading Fixture Addon",
  "packageName": "KSHeadingFixtureAddon",
  "version": "1.1.0"
}
'@ | Set-Content -LiteralPath (Join-Path $ksModRoot "mod.json") -Encoding UTF8
    @'
Version 1.1.0
Adds the isolated KS addon changelog fixture.

Version 1.0.0
Initial fixture baseline.
'@ | Set-Content -LiteralPath (Join-Path $ksModRoot "CHANGELOG.txt") -Encoding UTF8
    "Fixture file description" | Set-Content -LiteralPath (Join-Path $ksModRoot "nexus-file-desc.txt") -Encoding UTF8

    @'
{
  "id": "OrdinaryHeadingFixture",
  "displayName": "Ordinary Heading Fixture",
  "packageName": "OrdinaryHeadingFixture",
  "version": "2.0.0"
}
'@ | Set-Content -LiteralPath (Join-Path $ordinaryModRoot "mod.json") -Encoding UTF8
    @'
Version 2.0.0
Adds the isolated ordinary changelog fixture.

Version 1.9.0
Initial fixture baseline.
'@ | Set-Content -LiteralPath (Join-Path $ordinaryModRoot "CHANGELOG.txt") -Encoding UTF8
    "Fixture file description" | Set-Content -LiteralPath (Join-Path $ordinaryModRoot "nexus-file-desc.txt") -Encoding UTF8

    $fixturePublishScript = Join-Path $fixtureToolsRoot "Publish-NexusMod.ps1"
    $archivePath = Join-Path $fixtureRepoRoot "fixture.zip"
    [System.IO.File]::WriteAllBytes($archivePath, [byte[]]@())

    $ksPlan = @(Invoke-PublishDryRun `
        -PublishScript $fixturePublishScript `
        -ModRoot $ksModRoot `
        -ArchivePath $archivePath `
        -BaselineVersion "1.0.0")
    Assert-Contract ($ksPlan.Count -eq 1) "KS Addons dry run returned no publish plan."
    $ksEntries = @($ksPlan[0].ChangelogEntries)
    Assert-Contract (
        $ksEntries[0] -eq "KS Heading Fixture Addon"
    ) "KS Addons payload did not use the manifest display name."
    Assert-Contract (
        @($ksEntries | Where-Object {
            $_ -eq "KS Heading Fixture Addon"
        }).Count -eq 1
    ) "KS Addons payload did not add exactly one heading line."

    $ordinaryPlan = @(Invoke-PublishDryRun `
        -PublishScript $fixturePublishScript `
        -ModRoot $ordinaryModRoot `
        -ArchivePath $archivePath `
        -BaselineVersion "1.9.0")
    Assert-Contract ($ordinaryPlan.Count -eq 1) "Ordinary mod dry run returned no publish plan."
    $ordinaryEntries = @($ordinaryPlan[0].ChangelogEntries)
    Assert-Contract (
        $ordinaryEntries.Count -eq $ordinaryPlan[0].RawChangelogEntryCount
    ) "Ordinary mod payload received an unexpected heading line."
    Assert-Contract (
        $ordinaryEntries[0] -ne [string]$ordinaryPlan[0].Package
    ) "Ordinary mod payload was prefixed with a package heading."

    Write-Host "Nexus changelog heading contracts passed: KS Addons prefixed; ordinary mods unchanged."
}
finally {
    if (Test-Path -LiteralPath $scratchRoot) {
        Remove-Item -LiteralPath $scratchRoot -Recurse -Force
    }
}
