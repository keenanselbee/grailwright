[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\FirstPersonArmsAdjuster.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'AttachedEffectHarness.cs') -Raw

function Get-ProductionBlock([string]$Declaration) {
    $start = $source.IndexOf($Declaration, [StringComparison]::Ordinal)
    if ($start -lt 0) { throw "Missing production declaration: $Declaration" }
    $opening = $source.IndexOf('{', $start)
    $depth = 1
    $end = $opening + 1
    while ($depth -gt 0 -and $end -lt $source.Length) {
        if ($source[$end] -eq '{') { $depth++ }
        if ($source[$end] -eq '}') { $depth-- }
        $end++
    }
    if ($depth -ne 0) { throw "Unbalanced production block: $Declaration" }
    return $source.Substring($start, $end - $start)
}

$harness = $harness.Replace('// PRODUCTION_STATE', (Get-ProductionBlock 'private sealed class PresentationEffectOffsetState'))
$harness = $harness.Replace('// PRODUCTION_UPDATE', (Get-ProductionBlock 'private void Update()'))
$harness = $harness.Replace('// PRODUCTION_LATE_UPDATE', (Get-ProductionBlock 'private void LateUpdate()'))
# Execute the production frame hooks and offset state with a small transform
# model. Unity animation samples the native pose between Update and LateUpdate.
Add-Type -TypeDefinition $harness -Language CSharp
[FirstPersonArmsAdjusterTests.AttachedEffects]::Run()
