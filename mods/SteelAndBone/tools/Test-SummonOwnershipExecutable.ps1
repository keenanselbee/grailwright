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
$methods = @('HostResolveFactor', 'HostResolveMaximumFactor', 'ApplyHostResolve',
    'RefreshHostResolveSummonSnapshot', 'IsHostResolveSummonEligible') |
    ForEach-Object { Get-MethodBlock $difficulty $_ }
$methods += @('IsHeroSummonSource', 'IsHeroDamageSource', 'IsDirectHeroDamageSource',
    'IsSameModelOrOwner') | ForEach-Object { Get-MethodBlock $main $_ }
$constants = [regex]::Matches($difficulty,
    'private const (?:float|int) (?:HostResolve\w+|\w+HostResolveMaximum|TenacityMaximum)\s*=\s*[^;]+;') |
    ForEach-Object { $_.Value }
$fields = [regex]::Matches($difficulty, '(?m)^        private (?:readonly )?[^;\r\n]*_hostResolve[^;]*;') |
    ForEach-Object { $_.Value }
$doubles = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'SummonOwnershipHarness.cs') -Raw
$code = @"
using System.Collections.Generic;
using Awaken.TG.MVC;
using UnityEngine;
$ownership
namespace SteelAndBone {
public partial class SteelAndBonePlugin {
$($constants -join "`n")
$($fields -join "`n")
$($methods -join "`n")
private object GetOptionalPropertyValue(object value, string name) {
    if (value == null) return null;
    var property = value.GetType().GetProperty(name);
    return property == null ? null : property.GetValue(value, null);
}
}
}
$doubles
"@
Add-Type -TypeDefinition $code
[SteelAndBone.SummonOwnershipTests]::Run()
Write-Output 'Steel and Bone executable ownership, attribution, and Host Resolve regressions passed.'
