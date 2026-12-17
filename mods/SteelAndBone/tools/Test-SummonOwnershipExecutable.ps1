[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$difficulty = Get-Content -LiteralPath (Join-Path $modRoot 'src\DifficultyOverhaul.cs') -Raw
$main = Get-Content -LiteralPath (Join-Path $modRoot 'src\SteelAndBone.cs') -Raw
$ownership = Get-Content -LiteralPath (Join-Path $modRoot 'src\SummonOwnership.cs') -Raw

function Get-MethodBlock([string]$Source, [string]$Name) {
    $found = [regex]::Matches($Source, ('private (?:static )?[\w<>]+\s+' + $Name + '\s*\('))
    if ($found.Count -ne 1) { throw "Expected exactly one method: $Name" }
    $start = $found[0].Index
    $opening = $Source.IndexOf('{', $start)
    $depth = 1
    $position = $opening + 1
    while ($depth -gt 0 -and $position -lt $Source.Length) {
        if ($Source[$position] -eq '{') { $depth++ }
        if ($Source[$position] -eq '}') { $depth-- }
        $position++
    }
    if ($depth -ne 0) { throw "Unterminated method: $Name" }
    return $Source.Substring($start, $position - $start).Replace('private ', 'public ')
}

# Execute current production methods against minimal native-model doubles.
# No independent reimplementation of ownership, host counting, or its curve.
$methods = @('TenacityClassMaximum', 'HostResolveFactor', 'HostResolveMaximumFactor', 'ApplyHostResolve',
    'RefreshHostResolveSummonSnapshot', 'IsHostResolveEnemyEligible', 'SampleHostResolveCrowdRetention', 'HostResolveCrowdRetention', 'ResetHostResolveState', 'UpdateHostResolveLifecycle', 'IsHostResolveSummonEligible') |
    ForEach-Object { Get-MethodBlock $difficulty $_ }
$methods = $methods | ForEach-Object { if ($_ -match 'UpdateHostResolveLifecycle') { $_.Replace('TenacityEnabled()', 'HarnessTenacityEnabled') } else { $_ } }
$methods += @('IsHeroSummonSource', 'IsHeroDamageSource', 'IsDirectHeroDamageSource',
    'IsSameModelOrOwner') | ForEach-Object { Get-MethodBlock $main $_ }
$constants = [regex]::Matches($difficulty,
    'private const (?:float|int) (?:HostResolve\w+|\w+HostResolveMaximum|TenacityMaximum)\s*=\s*[^;]+;') |
    ForEach-Object { $_.Value }
$fields = [regex]::Matches($difficulty, '(?m)^        private (?:readonly )?[^;\r\n]*_hostResolve[^;]*;') | ForEach-Object { $_.Value }
$stateMatch = [regex]::Match($difficulty, '        private sealed class HostResolveCrowdState\s*\{[\s\S]*?        \}')
if (-not $stateMatch.Success) { throw 'Host Resolve crowd-state type is missing.' }
$hostResolveState = $stateMatch.Value.Replace('private sealed', 'public sealed')
$doubles = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'SummonOwnershipHarness.cs') -Raw
$code = @"
using System.Collections.Generic;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Domains;
using Awaken.TG.Main.Fights.Factions;
using UnityEngine;
$ownership
namespace SteelAndBone {
public partial class SteelAndBonePlugin {
$($constants -join "`n")
$($fields -join "`n")
$hostResolveState
$($methods -join "`n")
private object GetOptionalPropertyValue(object value, string name) {
    if (value == null) return null;
    var property = value.GetType().GetProperty(name);
    return property == null ? null : property.GetValue(value, null);
}
public bool HarnessTenacityEnabled = true;
public int HostResolveTargetCount { get { return _hostResolveTargets.Count; } }
public int HostResolveSnapshotVersion { get { return _hostResolveSnapshotVersion; } }
public int HostResolveSummonCapacity { get { return _hostResolveSummonSnapshot.Capacity; } }
public int HostResolveEnemyCapacity { get { return _hostResolveEnemySnapshot.Capacity; } }
public int HostResolvePruneCapacity { get { return _hostResolvePruneBuffer.Capacity; } }
public long MeasureHostResolveWarmedAllocations(NpcElement target, Hero hero, int iterations) {
    ApplyHostResolve(0.5f, target, hero);
    long before = System.GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < iterations; i++) ApplyHostResolve(0.5f, target, hero);
    return System.GC.GetAllocatedBytesForCurrentThread() - before;
}
}
}
$doubles
"@
Add-Type -TypeDefinition $code
[SteelAndBone.SummonOwnershipTests]::Run()
Write-Output 'Steel and Bone executable ownership, attribution, and Host Resolve regressions passed.'
