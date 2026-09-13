[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][object[]]$Items,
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

$prepared = @()
$locks = @()
try {
    foreach ($batchItem in @($Items | Sort-Object ModRoot)) {
        $modRoot = [IO.Path]::GetFullPath([string]$batchItem.ModRoot)
        $archive = [IO.Path]::GetFullPath([string]$batchItem.PackageArchive)
        $manifest = [IO.File]::ReadAllText((Join-Path $modRoot 'mod.json')) | ConvertFrom-Json
        $package = Get-VortexDevelopmentBridgePackage -RepoRoot $RepoRoot -Manifest $manifest
        $safeName = ([string]$manifest.displayName -replace '[\\/:*?"<>|]', '-' -replace '\s+', ' ').Trim('.- ')
        if ((Split-Path -Leaf $archive) -ine "$safeName $($manifest.version).zip") { throw "Package archive does not match '$safeName $($manifest.version).zip'." }
        $locks += Enter-GrailwrightLock -Name "stage-$($package.PackageId)" -Action 'reserve-stage-version' -Mod $package.PackageId -RepoRoot $RepoRoot
        $reserved = Resolve-VortexStageArchive -RepoRoot $RepoRoot -PackageId $package.PackageId -Version ([string]$manifest.version) -ArchivePath $archive -PackageName ([string]$manifest.packageName)
        $scratch = Join-Path $RepoRoot ('.codex-temp\\vdb-prepared\\' + [guid]::NewGuid().ToString('N'))
        $prepared += [pscustomobject]@{ Package = $package; Version = [string]$manifest.version; ArtifactPath = $scratch; ArchivePath = $reserved; ArchiveSha256 = (Get-FileHash -LiteralPath $reserved -Algorithm SHA256).Hash.ToLowerInvariant(); BuildId = ''; StageReceiptPath = '' }
        New-Item -ItemType Directory -Path $scratch -Force | Out-Null
        Expand-Archive -LiteralPath $reserved -DestinationPath $scratch
        $contents = @(Get-ChildItem -LiteralPath $scratch -Force)
        if ($contents.Count -ne 1 -or -not $contents[0].PSIsContainer -or $contents[0].Name -ne [string]$manifest.packageName) { throw "Package archive must contain exactly one '$($manifest.packageName)' top-level folder." }
    }
    $finish = Invoke-VortexFinishQueue -RepoRoot $RepoRoot -Items $prepared -VortexProfileId $VortexProfileId -StageOnly:$StageOnly -BridgeRoot $VortexDevelopmentBridgeRoot -AcknowledgementWaitSeconds $AcknowledgementWaitSeconds
    $buildResults = @($prepared | ForEach-Object {
        [pscustomobject]@{ PackageId = $_.Package.PackageId; BuildId = $_.BuildId; Version = $_.Version; StageReceiptPath = $_.StageReceiptPath }
    })
    [pscustomobject]@{
        RequestId = [string]$finish.Queued.Result.id; Status = $finish.Status
        ProtocolVersion = [int]$finish.Queued.Result.protocolVersion; Builds = $buildResults
        ProfileScope = $finish.ProfileScope; Profiles = @(Get-VortexFinishProfiles -Result $finish.Result)
        ActivationStatus = $(if ($null -ne $finish.Result) { [string]$finish.Result.activation } else { 'pending' })
        DeploymentStatus = $(if ($null -ne $finish.Result) { [string]$finish.Result.deployment } elseif ($StageOnly) { 'not-requested' } else { 'pending' })
    }
}
finally {
    for ($index = $locks.Count - 1; $index -ge 0; $index--) { Exit-GrailwrightLock -Lock $locks[$index] }
    if (-not $KeepScratch) { foreach ($item in $prepared) { if (Test-Path -LiteralPath $item.ArtifactPath) { $prefix = [IO.Path]::GetFullPath((Join-Path $RepoRoot '.codex-temp\vdb-prepared')).TrimEnd('\') + '\'; if ([IO.Path]::GetFullPath($item.ArtifactPath).StartsWith($prefix, [StringComparison]::OrdinalIgnoreCase)) { Remove-Item -LiteralPath $item.ArtifactPath -Recurse -Force } } } }
}
