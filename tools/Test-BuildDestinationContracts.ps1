[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$buildMod = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Build-Mod.ps1') -Raw
$buildAll = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Build-All.ps1') -Raw
$exportScript = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Export-VortexPackage.ps1') -Raw
$publishScript = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'Publish-NexusMod.ps1') -Raw
$repoRoot = Split-Path -Parent $PSScriptRoot

function Assert-BuildDestinationContract {
    param([bool] $Condition, [string] $Message)
    if (-not $Condition) {
        throw "Build destination contract failed: $Message"
    }
}

foreach ($required in @(
    '[switch]$StageToVortex',
    '[switch]$DesktopOnly',
    '[switch]$PackageOnly',
    '$shouldStageToVortex = $StageToVortex.IsPresent',
    '$shouldExport = $shouldStageToVortex -or $DesktopOnly -or $PackageOnly',
    'Ordinary builds compile locally only.',
    '"/deterministic+"',
    'Test-ModVersionConsistency.ps1',
    '-RequireBuiltDll')) {
    Assert-BuildDestinationContract ($buildMod.Contains($required)) "Build-Mod omits $required"
}

Assert-BuildDestinationContract ($buildMod.Contains('Use only one output mode: -StageToVortex, -DesktopOnly, or -PackageOnly.')) 'Build-Mod permits conflicting output modes.'
Assert-BuildDestinationContract ($buildMod.Contains('-PackageOnly requires an explicit -DestinationDirectory')) 'Build-Mod permits an implicit package-only destination.'
Assert-BuildDestinationContract ($buildMod.Contains('-DesktopOnly cannot be combined with -DestinationDirectory')) 'Build-Mod permits a custom Desktop-only destination.'

$localReturnStart = $buildMod.IndexOf('if (-not $shouldExport) {', [StringComparison]::Ordinal)
$exportStart = $buildMod.IndexOf('$exportScript = Join-Path $PSScriptRoot "Export-VortexPackage.ps1"', [StringComparison]::Ordinal)
Assert-BuildDestinationContract ($localReturnStart -ge 0 -and $exportStart -gt $localReturnStart) 'Build-Mod has no ordinary compile-only return before export.'
$localReturnBlock = $buildMod.Substring($localReturnStart, $exportStart - $localReturnStart)
foreach ($required in @("Status = 'built-local'", 'Staged = $false', "DeploymentStatus = 'not-requested'", 'return')) {
    Assert-BuildDestinationContract ($localReturnBlock.Contains($required)) "compile-only return omits $required"
}
Assert-BuildDestinationContract (-not $localReturnBlock.Contains('Export-VortexPackage.ps1')) 'compile-only return reaches the package exporter.'

$stageBlockStart = $buildMod.IndexOf('if ($shouldStageToVortex) {', $exportStart, [StringComparison]::Ordinal)
Assert-BuildDestinationContract ($stageBlockStart -gt $exportStart) 'Vortex staging is not explicitly gated after export.'
$stageBlock = $buildMod.Substring($stageBlockStart)
Assert-BuildDestinationContract ($stageBlock.Contains('Stage-VortexMod.ps1')) 'explicit Vortex staging does not use the staging boundary.'

foreach ($required in @(
    '[switch]$StageToVortex',
    '[switch]$DesktopOnly',
    '[switch]$PackageOnly',
    'if ($DesktopOnly) {',
    '} elseif ($PackageOnly) {',
    '} elseif ($StageToVortex) {',
    '$args.DesktopOnly = $true',
    '$args.PackageOnly = $true',
    'Stage-VortexBatch.ps1')) {
    Assert-BuildDestinationContract ($buildAll.Contains($required)) "Build-All omits $required"
}
Assert-BuildDestinationContract ($buildAll.Contains('never let per-mod builds deploy')) 'Build-All may deploy before every package succeeds.'

Assert-BuildDestinationContract ($exportScript.Contains('package export never defaults to the Desktop')) 'package exporter permits an implicit Desktop destination.'
Assert-BuildDestinationContract (-not $exportScript.Contains('Remove-PreviousPackageArchives')) 'package exporter still removes earlier archives.'
Assert-BuildDestinationContract (-not $exportScript.Contains('RemovedArchives')) 'package exporter still reports removed archives.'

$publishBuildStart = $publishScript.IndexOf('function Build-Archive', [StringComparison]::Ordinal)
$publishBuildEnd = $publishScript.IndexOf('function Write-PublishPlan', $publishBuildStart, [StringComparison]::Ordinal)
Assert-BuildDestinationContract ($publishBuildStart -ge 0 -and $publishBuildEnd -gt $publishBuildStart) 'publisher build block was not found.'
$publishBuildBlock = $publishScript.Substring($publishBuildStart, $publishBuildEnd - $publishBuildStart)
foreach ($required in @(
    'if (-not [string]::IsNullOrWhiteSpace($script:ArchivePath))',
    'Join-Path $RepoRoot ".codex-temp\builds"',
    '$buildArgs.DestinationDirectory = $Destination',
    '$buildArgs.PackageOnly = $true')) {
    Assert-BuildDestinationContract ($publishBuildBlock.Contains($required)) "publisher build block omits $required"
}
Assert-BuildDestinationContract (-not $publishBuildBlock.Contains('Get-DesktopDirectory')) 'publisher build block defaults to Desktop.'
Assert-BuildDestinationContract ($publishScript.Contains('Resolve-VortexStageArchive -RepoRoot $RepoRoot') -and $publishScript.Contains('-ReadOnly')) 'publisher does not validate an existing retained stage archive read-only.'

$fixtureParent = Join-Path $repoRoot '.codex-temp'
New-Item -ItemType Directory -Path $fixtureParent -Force | Out-Null
$fixtureRoot = Join-Path $fixtureParent ('build-destination-contract-' + [guid]::NewGuid().ToString('N'))
try {
    $fixtureTools = Join-Path $fixtureRoot 'tools'
    $fixtureMod = Join-Path $fixtureRoot 'mods\FixtureMod'
    $fixtureGame = Join-Path $fixtureRoot 'game'
    $fixtureBepInEx = Join-Path $fixtureRoot 'bepinex'
    $fixtureVortex = Join-Path $fixtureRoot 'vortex'
    New-Item -ItemType Directory -Path $fixtureTools, $fixtureMod, $fixtureVortex -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $fixtureGame 'Fall of Avalon_Data\Managed'), (Join-Path $fixtureBepInEx 'BepInEx\core') -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Build-Mod.ps1'), (Join-Path $PSScriptRoot 'Lock-Operation.ps1') -Destination $fixtureTools
    Set-Content -LiteralPath (Join-Path $fixtureGame 'Fall of Avalon_Data\Managed\UnityEngine.dll') -Value 'fixture' -Encoding UTF8
    Set-Content -LiteralPath (Join-Path $fixtureBepInEx 'BepInEx\core\BepInEx.dll') -Value 'fixture' -Encoding UTF8
    Set-Content -LiteralPath (Join-Path $fixtureMod 'FixtureMod.dll') -Value 'fixture' -Encoding UTF8
    @'
{
  "id": "FixtureMod",
  "displayName": "Fixture Mod",
  "packageName": "FixtureMod",
  "version": "1.0.0",
  "dll": "FixtureMod.dll",
  "sourceFiles": [ "src/FixtureMod.cs" ],
  "references": []
}
'@ | Set-Content -LiteralPath (Join-Path $fixtureMod 'mod.json') -Encoding UTF8
    New-Item -ItemType Directory -Path (Join-Path $fixtureMod 'src') -Force | Out-Null
    Set-Content -LiteralPath (Join-Path $fixtureMod 'src\FixtureMod.cs') -Value 'public sealed class FixtureMod { }' -Encoding UTF8
    @'
[CmdletBinding()]
param(
    [string]$Mod,
    [string]$RepositoryRoot,
    [switch]$RequireBuiltDll
)
'@ | Set-Content -LiteralPath (Join-Path $fixtureTools 'Test-ModVersionConsistency.ps1') -Encoding UTF8
    @'
throw 'The package exporter must not run for a default compile-only build fixture.'
'@ | Set-Content -LiteralPath (Join-Path $fixtureTools 'Export-VortexPackage.ps1') -Encoding UTF8
    @'
throw 'Vortex staging must not run for a default compile-only build fixture.'
'@ | Set-Content -LiteralPath (Join-Path $fixtureTools 'Stage-VortexMod.ps1') -Encoding UTF8

    $result = & (Join-Path $fixtureTools 'Build-Mod.ps1') `
        -ModRoot $fixtureMod `
        -GameRoot $fixtureGame `
        -BepInExRoot $fixtureBepInEx `
        -VortexModsRoot $fixtureVortex `
        -SkipCompile |
        Select-Object -Last 1
    Assert-BuildDestinationContract ($result.Status -eq 'built-local') 'default Build-Mod fixture did not return compile-only status.'
    Assert-BuildDestinationContract (-not [bool]$result.Staged -and $result.DeploymentStatus -eq 'not-requested') 'default Build-Mod fixture reported staging or deployment.'
}
finally {
    if (Test-Path -LiteralPath $fixtureRoot) {
        $fixturePrefix = [IO.Path]::GetFullPath($fixtureParent).TrimEnd('\') + '\'
        $resolvedFixtureRoot = [IO.Path]::GetFullPath($fixtureRoot)
        if (-not $resolvedFixtureRoot.StartsWith($fixturePrefix, [StringComparison]::OrdinalIgnoreCase)) {
            throw "Refusing to remove build fixture outside .codex-temp: $resolvedFixtureRoot"
        }
        Remove-Item -LiteralPath $fixtureRoot -Recurse -Force
    }
}

Write-Host 'Build destination contracts passed.'
