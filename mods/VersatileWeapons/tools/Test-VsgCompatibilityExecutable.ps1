[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$modRoot = Split-Path -Parent $PSScriptRoot
$sourcePath = Join-Path $modRoot 'src\VisibleSheathedGearCompatibility.cs'
$harnessPath = Join-Path $PSScriptRoot 'VsgCompatibilityHarness.cs'
foreach ($path in @($sourcePath, $harnessPath)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Missing executable test input: $path"
    }
}

$source = Get-Content -LiteralPath $sourcePath -Raw
$harness = Get-Content -LiteralPath $harnessPath -Raw

# The harness imports the same namespaces before injecting the production file,
# so stripping only its using directives preserves the compiled implementation.
$source = [regex]::Replace($source, '(?m)^using .+;\r?\n', '')
$harness = $harness.Replace('// PRODUCTION_VSG_COMPATIBILITY_SOURCE', $source)

Add-Type -TypeDefinition $harness -Language CSharp
[VersatileWeaponsVsgCompatibilityTests.Contract]::Run()
