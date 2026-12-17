$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
. (Join-Path $PSScriptRoot 'VortexDevelopmentBridge.ps1')
$patcher = Get-Content -LiteralPath (Join-Path $repoRoot 'mods\GrailwrightLightingCompatibility\mod.json') -Raw | ConvertFrom-Json
$plugin = Get-Content -LiteralPath (Join-Path $repoRoot 'mods\KillingBlowMastery\mod.json') -Raw | ConvertFrom-Json
if ((Get-VortexDevelopmentBridgePackage -RepoRoot $repoRoot -Manifest $patcher).Package.modType -ne 'bepinex-patcher') { throw 'Wrong patcher deployment target.' }
if ((Get-VortexDevelopmentBridgePackage -RepoRoot $repoRoot -Manifest $plugin).Package.modType -ne '') { throw 'Normal plugin target changed.' }
function Assert-Rejected($manifest) {
    try { Get-VortexDevelopmentBridgePackage -RepoRoot $repoRoot -Manifest $manifest | Out-Null }
    catch { if ($_.Exception.Message -match 'deploymentType|modType') { return }; throw }
    throw 'Mismatched deployment declaration admitted.'
}
$patcher.PSObject.Properties.Remove('deploymentType')
Assert-Rejected $patcher
$plugin | Add-Member deploymentType 'bepinex-patcher'
Assert-Rejected $plugin
$plugin.deploymentType = 'arbitrary-game-root'
Assert-Rejected $plugin
Write-Host 'VDB deployment types passed: explicit patcher target, normal plugin preservation, mismatched and unknown type rejection.'
