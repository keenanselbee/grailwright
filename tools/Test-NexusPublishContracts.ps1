[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$publishScript = Join-Path $PSScriptRoot "Publish-NexusMod.ps1"
$testsRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $repoRoot ".codex-temp\tests")
).TrimEnd("\") + "\"
$scratchRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $testsRoot "nexus-publish")
)
$candidateRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $repoRoot ".codex-temp\nexus-changelog-candidates")
)
$candidatePath = Join-Path $candidateRoot "NexusPublishFixture-1.2.0-from-1.0.0.txt"
$receiptPath = Join-Path $repoRoot "nexus-release-receipts.local.json"
$receiptExistedBefore = Test-Path -LiteralPath $receiptPath -PathType Leaf
$receiptHashBefore = if ($receiptExistedBefore) { (Get-FileHash -LiteralPath $receiptPath -Algorithm SHA256).Hash } else { '' }
$promotionBridgeRoot = Join-Path $scratchRoot 'vortex-metadata-bridge'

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
        throw "Nexus publish contract failed: $Message"
    }
}

function Test-JsonProperty {
    param(
        [object]$Object,
        [string]$Name
    )

    return $Object -ne $null -and $Object.PSObject.Properties.Name -contains $Name
}

function Import-PublishFunctionForContract {
    param([string]$Name)

    $tokens = $null
    $parseErrors = $null
    $ast = [System.Management.Automation.Language.Parser]::ParseFile(
        $publishScript,
        [ref]$tokens,
        [ref]$parseErrors
    )
    Assert-Contract ($parseErrors.Count -eq 0) "publisher script does not parse."

    $definitions = @($ast.FindAll({
                param($node)
                $node -is [System.Management.Automation.Language.FunctionDefinitionAst] -and $node.Name -eq $Name
            }, $true))
    Assert-Contract ($definitions.Count -eq 1) "could not find exactly one publisher function named $Name."

    $bodyParts = @()
    if ($definitions[0].Body.ParamBlock -ne $null) {
        $bodyParts += $definitions[0].Body.ParamBlock.Extent.Text
    }
    $bodyParts += @($definitions[0].Body.EndBlock.Statements | ForEach-Object { $_.Extent.Text })
    Set-Item -Path ("Function:global:{0}" -f $Name) -Value ([scriptblock]::Create($bodyParts -join [Environment]::NewLine))
}

function Invoke-PublishDryRun {
    param(
        [string]$ModRoot,
        [string]$ArchivePath
    )

    $arguments = @{
        ModRoot = $ModRoot
        NexusUrl = "https://www.nexusmods.com/taintedgrailthefallofavalon/mods/1"
        ModId = "1"
        GroupId = "1"
        AddChangelog = $true
        DryRun = $true
        DryRunChangelogBaselineVersion = "1.0.0"
        VortexMetadataBridgeRoot = $promotionBridgeRoot
    }
    if (-not [string]::IsNullOrWhiteSpace($ArchivePath)) {
        $arguments.ArchivePath = $ArchivePath
        $arguments.SkipBuild = $true
    }

    return @(& $publishScript @arguments | Where-Object {
        $_ -ne $null -and
        $_.PSObject.Properties.Name -contains "ChangelogEntries"
    } | Select-Object -First 1)
}

try {
    if (Test-Path -LiteralPath $scratchRoot) {
        Remove-Item -LiteralPath $scratchRoot -Recurse -Force
    }
    if (Test-Path -LiteralPath $candidatePath) {
        Remove-Item -LiteralPath $candidatePath -Force
    }

    New-Item -ItemType Directory -Path $scratchRoot -Force | Out-Null
    $archivePath = Join-Path $scratchRoot "fixture.zip"
    [System.IO.File]::WriteAllBytes($archivePath, [byte[]]@())

    foreach ($functionName in @(
            'Get-NexusVersionPosition',
            'Get-NexusVersionUploadedAt',
            'Select-CurrentRemoteFileVersion'
        )) {
        Import-PublishFunctionForContract -Name $functionName
    }

    # Multipart byte counts/ETags/completion are now exercised by Nexus Automation tests/api.test.mjs.
    $archivedCompetition = @(Select-CurrentRemoteFileVersion -Versions @(
        [pscustomobject]@{ id='40'; version='1.0.0'; category='main'; is_primary=$true; position=1 },
        [pscustomobject]@{ id='41'; version='0.9.0'; category='archived'; is_primary=$false; position=2 },
        [pscustomobject]@{ id='42'; version='1.1.0'; category='optional'; is_primary=$false; position=3 }
    ))[0]
    Assert-Contract ($archivedCompetition.id -eq '40') 'archived/newer optional upload displaced the active primary.'
    $archivedOnly = @(Select-CurrentRemoteFileVersion -Versions @([pscustomobject]@{id='41';version='0.9.0';category='archived';position=2}))
    Assert-Contract ($archivedOnly.Count -eq 0) 'archived-only group produced an active baseline.'

    $optionalBaseline = @(Select-CurrentRemoteFileVersion -Versions @(
            [pscustomobject]@{ id = '11'; version = '1.0.0'; category = 'optional'; is_primary = $false; position = '1.0'; uploaded_at = '2026-01-02T00:00:00Z' },
            [pscustomobject]@{ id = '12'; version = '1.1.0'; category = 'optional'; is_primary = $false; position = '2.0'; uploaded_at = '2026-01-01T00:00:00Z' }
        ))[0]
    Assert-Contract ($optionalBaseline.version -eq '1.1.0') "non-primary optional baseline did not select the newest API position."

    $miscellaneousBaseline = @(Select-CurrentRemoteFileVersion -Versions @(
            [pscustomobject]@{ id = '21'; version = '2.0.0'; category = 'miscellaneous'; is_primary = $false; position = 'invalid'; uploaded_at = '2026-02-01T00:00:00Z' },
            [pscustomobject]@{ id = '22'; version = '2.1.0'; category = 'miscellaneous'; is_primary = $false; uploaded_at = '2026-02-02T00:00:00Z' }
        ))[0]
    Assert-Contract ($miscellaneousBaseline.version -eq '2.1.0') "non-primary miscellaneous baseline did not fall back to newest upload time."

    $mainPrimaryBaseline = @(Select-CurrentRemoteFileVersion -Versions @(
            [pscustomobject]@{ id = '31'; version = '3.0.0'; category = 'main'; is_primary = $false; position = 3; uploaded_at = '2026-03-01T00:00:00Z' },
            [pscustomobject]@{ id = '32'; version = '3.1.0'; category = 'main'; is_primary = $true; position = 4; uploaded_at = '2026-03-02T00:00:00Z' }
        ))[0]
    Assert-Contract ($mainPrimaryBaseline.version -eq '3.1.0') "main primary baseline did not select the newest group version."

    Set-Content -LiteralPath (Join-Path $scratchRoot "mod.json") -Encoding UTF8 -Value @'
{
  "id": "NexusPublishFixture",
  "displayName": "Nexus Publish Fixture",
  "packageName": "NexusPublishFixture",
  "version": "1.2.0"
}
'@
    Set-Content -LiteralPath (Join-Path $scratchRoot "CHANGELOG.txt") -Encoding UTF8 -Value @'
Version 1.2.0
Finalized the fixture behavior.

Version 1.1.0
Added the fixture behavior.

Version 1.0.0
Established the published baseline.
'@

    $reviewedPath = Join-Path $scratchRoot "nexus-changelog.txt"
    Set-Content -LiteralPath $reviewedPath -Encoding UTF8 -Value @'
TargetVersion=1.2.0
BaselineVersion=1.0.0
Finalized the fixture behavior.
'@

    $plan = @(Invoke-PublishDryRun -ModRoot $scratchRoot -ArchivePath $archivePath)
    Assert-Contract ($plan.Count -eq 1) "valid reviewed changelog returned no publish plan."
    Assert-Contract ($plan[0].ChangelogSource -eq "reviewed-consolidation") "valid reviewed changelog was not selected."
    Assert-Contract ([string]::IsNullOrWhiteSpace([string]$plan[0].ChangelogCandidatePath)) "valid reviewed changelog still reported a raw candidate."
    Assert-Contract (-not (Test-Path -LiteralPath $candidatePath)) "valid reviewed changelog still created a raw candidate."
    Assert-Contract ($plan[0].Archive -eq [System.IO.Path]::GetFullPath($archivePath)) "explicit validated archive was not reused."

    Set-Content -LiteralPath $reviewedPath -Encoding UTF8 -Value @'
TargetVersion=1.2.0
BaselineVersion=0.9.0
Stale reviewed fixture entry.
'@
    $staleError = ""
    try {
        Invoke-PublishDryRun -ModRoot $scratchRoot -ArchivePath $archivePath | Out-Null
    } catch {
        $staleError = $_.Exception.Message
    }
    Assert-Contract (-not [string]::IsNullOrWhiteSpace($staleError)) "stale reviewed changelog did not stop publication."
    Assert-Contract ($staleError.Contains("Fresh raw candidate")) "stale reviewed changelog did not report its refreshed candidate."
    Assert-Contract (Test-Path -LiteralPath $candidatePath -PathType Leaf) "stale reviewed changelog did not create a fresh candidate."
    Remove-Item -LiteralPath $candidatePath -Force

    Remove-Item -LiteralPath $reviewedPath -Force
    $missingError = ""
    try {
        Invoke-PublishDryRun -ModRoot $scratchRoot -ArchivePath $archivePath | Out-Null
    } catch {
        $missingError = $_.Exception.Message
    }
    Assert-Contract (-not [string]::IsNullOrWhiteSpace($missingError)) "missing reviewed changelog did not stop publication."
    Assert-Contract ($missingError.Contains("Review and lightly consolidate")) "missing reviewed changelog did not request review."
    Assert-Contract (Test-Path -LiteralPath $candidatePath -PathType Leaf) "missing reviewed changelog did not create a fresh candidate."

    $skipBuildError = ""
    try {
        & $publishScript `
            -ModRoot $scratchRoot `
            -SkipBuild `
            -NexusUrl "https://www.nexusmods.com/taintedgrailthefallofavalon/mods/1" `
            -ModId "1" `
            -GroupId "1" `
            -DryRun | Out-Null
    } catch {
        $skipBuildError = $_.Exception.Message
    }
    Assert-Contract ($skipBuildError.Contains("Pass -ArchivePath when using -SkipBuild.")) "SkipBuild without ArchivePath was not rejected."

    $receiptExistsAfter = Test-Path -LiteralPath $receiptPath -PathType Leaf
    Assert-Contract ($receiptExistsAfter -eq $receiptExistedBefore) "dry-run changed release receipt store existence."
    if ($receiptExistedBefore) {
        $receiptHashAfter = (Get-FileHash -LiteralPath $receiptPath -Algorithm SHA256).Hash
        Assert-Contract ($receiptHashAfter -eq $receiptHashBefore) "dry-run changed the release receipt store."
    }
    Assert-Contract (-not (Test-Path -LiteralPath $promotionBridgeRoot)) "dry-run created a Vortex metadata promotion queue."

    Write-Host "Nexus publish contracts passed: active-only group-version baselines, validated archive reuse, lazy candidates, SkipBuild guard, and no dry-run receipts or Vortex promotion requests."
}
finally {
    if (Test-Path -LiteralPath $scratchRoot) {
        Remove-Item -LiteralPath $scratchRoot -Recurse -Force
    }
    if (Test-Path -LiteralPath $candidatePath) {
        Remove-Item -LiteralPath $candidatePath -Force
    }
}
