[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $modRoot 'src\VersatileWeapons.cs'
$harnessPath = Join-Path $PSScriptRoot 'WeaponAlignmentHarness.cs'
foreach ($path in @($sourcePath, $harnessPath)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Missing executable test input: $path"
    }
}

$source = Get-Content -LiteralPath $sourcePath -Raw
$harness = Get-Content -LiteralPath $harnessPath -Raw
$methods = foreach ($name in @('UpdateWeaponPosition', 'RestoreWeaponPosition')) {
    $pattern = '(?ms)^        private void\s+' + [regex]::Escape($name) + '\s*\(.*?^        \}'
    $match = [regex]::Match($source, $pattern)
    if (-not $match.Success) {
        throw "Missing production method: $name"
    }

    $match.Value
}

# Exercise the actual production alignment methods with deterministic game and
# transform doubles, without loading Unity or touching an installed game.
$harness = $harness.Replace('// PRODUCTION_ALIGNMENT_METHODS', ($methods -join "`n"))
Add-Type -TypeDefinition $harness -Language CSharp
[VersatileWeaponsWeaponAlignmentTests.Plugin]::Run()
