[CmdletBinding()]
param()

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$source = Get-Content -LiteralPath (Join-Path $modRoot 'src\VersatileWeapons.cs') -Raw
$harness = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'HandOwnershipHarness.cs') -Raw

function Get-ProductionMethod([string]$Name, [string]$ClassName = '') {
    $scope = $source
    if ($ClassName) {
        $start = $source.IndexOf('internal static class ' + $ClassName, [StringComparison]::Ordinal)
        if ($start -lt 0) { throw "Missing production class: $ClassName" }
        $scope = $source.Substring($start)
    }
    $pattern = '(?ms)^        (?:private|internal) (?:static )?[^\r\n]+\b' + [regex]::Escape($Name) + '\s*\(.*?^        \}'
    $match = [regex]::Match($scope, $pattern)
    if (-not $match.Success) { throw "Missing production method: $Name" }
    return $match.Value
}

$methods = @(
    'IsOffHandGripWeapon', 'GetGripOwnerHand', 'GetActiveOffHandTwoHandedGripWeapon',
    'IsMainHandSuppressed', 'IsOffHandSuppressed', 'UsesNativeDualWieldingMode',
    'UsesParallelOffHandMeleeMode', 'GetGripCombatMode', 'GetOneHandedLayers',
    'CreateOneHandedWeaponController', 'IsEmptyHandPlaceholder', 'GetGripMemoryItemId',
    'GripMemoryRecordMatchesCurrentEquipment', 'GetPairedItem', 'GetRawPairedItem'
) | ForEach-Object { Get-ProductionMethod $_ }
$harness = $harness.Replace('// PRODUCTION_METHODS', ($methods -join "`n"))
$harness = $harness.Replace('// PRODUCTION_MATCHER', (Get-ProductionMethod 'Postfix' 'OffHandTwoHandedRestrictionPatch'))
if ($source -match 'class OffHandTwoHandedAnimationSpeedPatch' -or
    $source -match 'weaponRestriction = WeaponRestriction\.OffHand') {
    throw 'Speed processing and attack release must retain the same native restriction.'
}

# Compile the current production decisions verbatim; Unity objects, native slot
# matching and active-grip discovery are narrowly modeled in the fixture.
Add-Type -TypeDefinition $harness -Language CSharp
[VersatileWeaponsOwnershipTests.Plugin]::Run()
