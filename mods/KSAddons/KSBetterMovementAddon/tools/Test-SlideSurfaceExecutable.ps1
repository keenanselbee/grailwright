[CmdletBinding()]
param(
    [switch]$LegacyShaderOwnership
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $modRoot 'src\SlideSurfaceDetector.cs'
$harnessPath = Join-Path $PSScriptRoot 'SlideSurfaceHarness.cs'
$source = Get-Content -LiteralPath $sourcePath -Raw
$harness = Get-Content -LiteralPath $harnessPath -Raw

# The fixture already provides the aliases and imports needed by the detector.
# Remove only the detector's file-level imports so its namespace can follow the
# fixture declarations in one compilable source unit.
$namespaceIndex = $source.IndexOf('namespace Keenan.TGFoA.BetterMovementAddon', [StringComparison]::Ordinal)
if ($namespaceIndex -lt 0) {
    throw 'SlideSurfaceDetector.cs is missing its production namespace.'
}
$source = $source.Substring($namespaceIndex)

if ($LegacyShaderOwnership) {
    $ownedClone = '_samplingShader = UnityEngine.Object.Instantiate(shader);'
    if (!$source.Contains($ownedClone)) {
        throw 'The production clone assignment was not found for the in-memory legacy regression mutation.'
    }

    # This models the previous shared-native-shader ownership without writing
    # either production or harness source. The executable assertion must fail.
    $source = $source.Replace($ownedClone, '_samplingShader = shader;')
}

Add-Type -TypeDefinition ($harness + [Environment]::NewLine + $source) -Language CSharp
$null = [Keenan.TGFoA.BetterMovementAddon.SlideSurfaceExecutableHarness]::RunAsync().GetAwaiter().GetResult()
