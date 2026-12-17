$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$runtimePath = Join-Path $modRoot 'src\ServantHostilityRuntime.cs'
$harnessPath = Join-Path $PSScriptRoot 'ServantHostilityHarness.cs'
$summonRuntimePath = Join-Path $modRoot 'src\SummonRuntime.cs'

$runtime = Get-Content -LiteralPath $runtimePath -Raw
$harness = Get-Content -LiteralPath $harnessPath -Raw
$summonRuntime = Get-Content -LiteralPath $summonRuntimePath -Raw

$commandMatch = [regex]::Match(
    $summonRuntime,
    '(?s)private static int CommandSummons\(.*?\n        \}')
if (!$commandMatch.Success) {
    throw 'Could not locate SummonRuntime.CommandSummons for servant-hostility integration validation.'
}
$commandBody = $commandMatch.Value
$revalidation = $commandBody.IndexOf('CanCommandSummons(hero, target)', [StringComparison]::Ordinal)
$target = $commandBody.IndexOf('SetExplicitCommandTarget(summon, target)', [StringComparison]::Ordinal)
if ($revalidation -lt 0 -or $target -lt 0 -or $revalidation -ge $target) {
    throw 'Summon command must revalidate target eligibility before setting an explicit target.'
}

$hoverMatch = [regex]::Match(
    $summonRuntime,
    '(?s)private static bool IsAttackCommandTarget\(.*?\n        \}')
if (!$hoverMatch.Success -or $hoverMatch.Value -notmatch 'ServantHostilityRuntime\.CanOrderAttack\(hero, target\)') {
    throw 'Attack-command hover validation must use ServantHostilityRuntime.CanOrderAttack.'
}

if ($runtime -match 'TryProvokeAttack|ApplyCombatHostility|HealthElement|OnDamageDealt|DamagePreventedByHitbox' -or
    $summonRuntime -match 'TryProvokeAttack|ApplyCombatHostility') {
    throw 'Final hostile-only commands must not contain provocation or hit-hook behavior.'
}

$runtimeBody = [regex]::Replace(
    $runtime,
    '(?s)^.*?(?=namespace SoulAndService)',
    '')
$runtimeBody = $runtimeBody.Replace(
    'nameof(AfterWantToFight)',
    '"AfterWantToFight"').Replace(
        'nameof(AfterGetOverrideTarget)',
        '"AfterGetOverrideTarget"')
$source = @"
using System;
using System.Reflection;
using Awaken.TG.Main.AI;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using HarmonyLib;
$harness
$runtimeBody
"@

Add-Type -TypeDefinition $source
[ServantHostilityHarness.Program]::Run()
Write-Output 'Servant hostility executable regressions passed.'
