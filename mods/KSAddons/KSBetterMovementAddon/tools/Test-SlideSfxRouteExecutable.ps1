[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $modRoot 'src\SlideSfxRoute.cs'
$harnessPath = Join-Path $PSScriptRoot 'SlideSfxRouteHarness.cs'
$source = Get-Content -LiteralPath $sourcePath -Raw
$harness = Get-Content -LiteralPath $harnessPath -Raw

# The fixture supplies the imports and FMOD types. Remove file-level usings so
# the production namespace can safely follow the fixture declarations.
$namespaceIndex = $source.IndexOf('namespace Keenan.TGFoA.BetterMovementAddon', [StringComparison]::Ordinal)
if ($namespaceIndex -lt 0) {
    throw 'SlideSfxRoute.cs is missing its production namespace.'
}
$source = $source.Substring($namespaceIndex)

Add-Type -TypeDefinition ($harness + [Environment]::NewLine + $source) -Language CSharp
[Keenan.TGFoA.BetterMovementAddon.SlideSfxRouteExecutableHarness]::Run()
