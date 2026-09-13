[CmdletBinding()]
param(
    [string]$GameRoot = "",
    [string]$BepInExRoot = "",
    [string]$VortexModsRoot = "",
    [Alias("VortexMetadataBridgeRoot")][string]$VortexDevelopmentBridgeRoot = "",
    [string]$DestinationDirectory = "",
    [switch]$SkipCompile,
    [switch]$StageToVortex,
    [switch]$StageOnly,
    [string]$VortexProfileId = '',
    [switch]$DesktopOnly,
    [switch]$PackageOnly,
    [int]$LockWaitSeconds = 0,
    [int]$LockStaleAfterMinutes = 720,
    [switch]$ForceStaleLock
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$outputModes = @($StageToVortex.IsPresent, $DesktopOnly.IsPresent, $PackageOnly.IsPresent)
$outputModeCount = @($outputModes | Where-Object { $_ }).Count
if ($outputModeCount -gt 1) {
    throw "Use only one output mode: -StageToVortex, -DesktopOnly, or -PackageOnly."
}
if ($StageOnly -and -not $StageToVortex) {
    throw '-StageOnly is valid only with -StageToVortex.'
}
if ($DesktopOnly -and -not [string]::IsNullOrWhiteSpace($DestinationDirectory)) {
    throw "-DesktopOnly cannot be combined with -DestinationDirectory; it always exports to the Windows Desktop."
}
if ($PackageOnly -and [string]::IsNullOrWhiteSpace($DestinationDirectory)) {
    throw "-PackageOnly requires an explicit -DestinationDirectory."
}
if ($outputModeCount -eq 0 -and -not [string]::IsNullOrWhiteSpace($DestinationDirectory)) {
    throw 'Choose -PackageOnly or -StageToVortex when supplying -DestinationDirectory. Ordinary builds compile locally only.'
}

$RepoRoot = Split-Path -Parent $PSScriptRoot
$buildScript = Join-Path $PSScriptRoot "Build-Mod.ps1"

$manifests = Get-ChildItem -LiteralPath (Join-Path $RepoRoot "mods") -Recurse -File -Filter "mod.json" |
    Sort-Object FullName

$failures = New-Object "System.Collections.Generic.List[string]"
$finishItems = New-Object "System.Collections.Generic.List[object]"

foreach ($manifest in $manifests) {
    $modRoot = Split-Path -Parent $manifest.FullName
    Write-Host "Building $modRoot"

    $args = @{
        ModRoot = $modRoot
    }

    if (-not [string]::IsNullOrWhiteSpace($GameRoot)) {
        $args.GameRoot = $GameRoot
    }

    if (-not [string]::IsNullOrWhiteSpace($BepInExRoot)) {
        $args.BepInExRoot = $BepInExRoot
    }

    if (-not [string]::IsNullOrWhiteSpace($VortexModsRoot)) {
        $args.VortexModsRoot = $VortexModsRoot
    }

    if (-not [string]::IsNullOrWhiteSpace($VortexDevelopmentBridgeRoot)) {
        $args.VortexDevelopmentBridgeRoot = $VortexDevelopmentBridgeRoot
    }

    if (-not [string]::IsNullOrWhiteSpace($DestinationDirectory)) {
        $args.DestinationDirectory = $DestinationDirectory
    }

    if ($SkipCompile) {
        $args.SkipCompile = $true
    }

    if ($DesktopOnly) {
        $args.DesktopOnly = $true
    } elseif ($PackageOnly) {
        $args.PackageOnly = $true
    } elseif ($StageToVortex) {
        # Finish-batch must receive every checked package together; never let per-mod builds deploy.
        $args.PackageOnly = $true
        if ([string]::IsNullOrWhiteSpace($DestinationDirectory)) {
            $args.DestinationDirectory = Join-Path $RepoRoot '.codex-temp\packages'
        }
    }

    $args.LockWaitSeconds = $LockWaitSeconds
    $args.LockStaleAfterMinutes = $LockStaleAfterMinutes
    if ($ForceStaleLock) {
        $args.ForceStaleLock = $true
    }

    try {
        $buildOutput = @(& $buildScript @args)
        if ($StageToVortex) {
            $export = @($buildOutput | Where-Object { $_.PSObject.Properties.Name -contains 'ZipPath' } | Select-Object -Last 1)
            if ($export.Count -ne 1 -or [string]::IsNullOrWhiteSpace([string]$export[0].ZipPath)) {
                throw 'Package export did not return one ZIP path.'
            }
            $finishItems.Add([pscustomobject]@{ ModRoot = $modRoot; PackageArchive = [string]$export[0].ZipPath })
        } else {
            $buildOutput
        }
    } catch {
        $failures.Add($modRoot + ": " + $_.Exception.GetBaseException().Message)
    }
}

if ($failures.Count -gt 0) {
    Write-Host ""
    Write-Host "Build failures:"
    foreach ($failure in $failures) {
        Write-Host " - $failure"
    }

    exit 1
}

if ($StageToVortex) {
    $batchScript = Join-Path $PSScriptRoot 'Stage-VortexBatch.ps1'
    if (-not (Test-Path -LiteralPath $batchScript -PathType Leaf)) { throw "Missing Vortex batch finish script: $batchScript" }
    $batchArgs = @{ Items = @($finishItems) }
    if (-not [string]::IsNullOrWhiteSpace($VortexDevelopmentBridgeRoot)) { $batchArgs.VortexDevelopmentBridgeRoot = $VortexDevelopmentBridgeRoot }
    if (-not [string]::IsNullOrWhiteSpace($VortexProfileId)) { $batchArgs.VortexProfileId = $VortexProfileId }
    if ($StageOnly) { $batchArgs.StageOnly = $true }
    & $batchScript @batchArgs
}

Write-Host "Built $($manifests.Count) mods."
