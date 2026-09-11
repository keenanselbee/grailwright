$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$plugin = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulAndService.cs') -Raw
$summons = Get-Content -LiteralPath (Join-Path $modRoot 'src\SummonRuntime.cs') -Raw
$salvage = Get-Content -LiteralPath (Join-Path $modRoot 'src\SoulSalvageRuntime.cs') -Raw
$manifest = Get-Content -LiteralPath (Join-Path $modRoot 'mod.json') -Raw
$readme = Get-Content -LiteralPath (Join-Path $modRoot 'README.txt') -Raw
$nexus = Get-Content -LiteralPath (Join-Path $modRoot 'nexus-full-desc.txt') -Raw
$matrix = Get-Content -LiteralPath (Join-Path $modRoot 'docs\TEST-MATRIX.md') -Raw

foreach ($required in @(
    'AssemblyInformationalVersion("3.6.5")',
    'public const string PluginVersion = "3.6.5"',
    '"version": "3.6.5"')) {
    if (!$plugin.Contains($required) -and !$manifest.Contains($required)) {
        throw "Spirituality integration release metadata is missing: $required"
    }
}

if ([regex]::Matches($salvage, 'SummonUtils\.InitializeSummon\(').Count -lt 2 -or
    $salvage -notmatch '(?s)TryRehydrateRaisedServant\(.*?SummonUtils\.InitializeSummon\(\s*raised,\s*hero,\s*null,' -or
    $salvage -notmatch '(?s)TryRaiseCorpse\(.*?SummonUtils\.InitializeSummon\(\s*raised,\s*hero,\s*sourceItem,') {
    throw 'Fresh and persistently restored servants must enter through native NpcHeroSummon initialization.'
}
if ($summons.Contains('INpcSummon.Events.SummonSpawned') -or
    $salvage.Contains('INpcSummon.Events.SummonSpawned')) {
    throw 'Soul and Service must not replay the native summon-spawned event and double-apply talent effects.'
}

if (($summons -notmatch '(?s)BeforeAddLimitedLocation\(.*?SynchronizeSummonRegistryCapacity\(__instance\);') -or
    ($summons -match 'RepairInvocationScaling\(') -or
    ($summons -notmatch 'InvocationsOfMightTalentGuid\s*=\s*\r?\n?\s*"a3c1f159efbec4647ace8fafcba7da14"') -or
    ($summons -notmatch '(?s)HasLearnedInvocationsOfMight\(Hero hero\).*?HasLearnedTalent\(hero, InvocationsOfMightTalentGuid\)') -or
    ($summons -notmatch '(?s)HasLearnedTalent\(Hero hero, string talentGuid\).*?hero\.Talents\.Elements<TalentTable>\(\).*?talent\.Level > 0.*?talent\.Template\.GUID.*?talentGuid') -or
    ($summons -notmatch '(?s)UpdateSummoningTalentSupport\(.*?_nextSummoningTalentSynchronizationTime.*?SynchronizeSummoningTalentFallbacks\(.*?ApplyRaisedServantHealthRegeneration\(summons, Time\.deltaTime\)') -or
    ($summons -notmatch '(?s)SynchronizeSummoningTalentFallbacks\(.*?HasLearnedInvocationsOfMight\(hero\).*?RepairInvocationScaling\.Value.*?HasLearnedTalent\(.*?ManaInfusedBloodTalentGuid.*?SummoningTalentFallbackDelaySeconds.*?SynchronizeSummoningTalentFallback\(') -or
    ($summons -notmatch '(?s)needsHealthFallback.*?CountStatuses\(npc, InvocationHealthStatusGuid\) == 0.*?needsStrengthFallback.*?CountStatuses\(npc, InvocationDamageStatusGuid\) == 0.*?needsManaFallback.*?CountStatuses\(npc, ManaInfusedBloodStatusGuid\) == 0') -or
    ($summons -notmatch '(?s)SynchronizeInvocationHealthFallback\(.*?MaxHealth\.BaseValue\s*\r?\n?\s*\* spiritualityBonus.*?SynchronizeTalentTweak\(.*?ref tweaks\.Health.*?RestoreHealthPercentage') -or
    ($summons -notmatch '(?s)SynchronizeTalentTweak\(\s*npc\.CharacterStats\.Strength.*?ref tweaks\.Strength.*?1\.0f \+ spiritualityBonus.*?true\)') -or
    ($summons -notmatch '(?s)SynchronizeTalentTweak\(\s*npc\.AliveStats\.HealthRegen.*?ref tweaks\.HealthRegen.*?manaHealthRegen.*?false\)') -or
    ($summons -notmatch '(?s)GetManaInfusedBloodHealthRegen\(.*?ManaRegen\.ModifiedValue.*?MaxMana\.ModifiedValue.*?ManaRegenPercentage\.ModifiedValue.*?\* 0\.10f') -or
    ($summons -notmatch '(?s)ApplyRaisedServantHealthRegeneration\(.*?IsReanimatedServant\(summon\).*?TryGetElement<NpcHealthRegeneration>\(\) != null.*?HealthRegen\.ModifiedValue.*?npc\.Health\.IncreaseBy\(healthRegen \* deltaTime\)') -or
    ($summons -notmatch '(?s)ClearSummoningTalentFallbacks\(\).*?DiscardScalingTweaks\(tweaks, true\).*?SummoningTalentFallbackTweaks\.Clear\(\)') -or
    ($salvage -notmatch '(?s)GetReanimatedHealthMultiplier\(.*?record\.IsMiniboss\s*\? 0\.50f\s*:\s*SoulProgressionRuntime\.GetQualityHealthMultiplier')) {
    throw 'Status-aware Invocations of Might and Mana-Infused Blood reconciliation no longer matches native stat semantics or raised-servant regeneration.'
}

if (($plugin -notmatch 'InspectCurrentSummoningTalents') -or
    ($plugin -notmatch '(?s)OnInspectCurrentSummoningTalentsChanged\(.*?InspectCurrentSummoningTalents\(\).*?Logger\.LogInfo.*?SummoningTalentDiagnosticAction\.None.*?Config\.Save\(\).*?_foaModManagerRefreshPending = true') -or
    ($plugin -notmatch 'new ConfigDefinition\("Diagnostics", "InspectCurrentSummoningTalents"\)') -or
    ($summons -notmatch 'ManaInfusedBloodTalentGuid\s*=\s*\r?\n?\s*"0dc3c0d1a46b412438d2bc2cc2969cd2"') -or
    ($summons -notmatch 'InvocationHealthStatusGuid\s*=\s*\r?\n?\s*"84b0670251297b04c9d9ca95c6f19902"') -or
    ($summons -notmatch 'InvocationDamageStatusGuid\s*=\s*\r?\n?\s*"9ae2291fb167a0b45b3b3a182fb610d7"') -or
    ($summons -notmatch 'ManaInfusedBloodStatusGuid\s*=\s*\r?\n?\s*"47963824b0b5a0543b741ebb96b92cbc"') -or
    ($summons -notmatch '(?s)InspectCurrentSummoningTalents\(\).*?GetFormationHost\(hero\).*?CountStatuses\(.*?InvocationHealthStatusGuid.*?CountStatuses\(.*?InvocationDamageStatusGuid.*?CountStatuses\(.*?ManaInfusedBloodStatusGuid.*?invocationHealthFallback.*?invocationStrengthFallback.*?manaInfusedFallback.*?CharacterStats\.Strength.*?healthRegenDriver=\{native=.*?soulAndService=.*?verdict=') -or
    ($summons -notmatch '(?s)rawManaRegen = flatManaRegen.*?maximumMana \* percentageManaRegen.*?rawManaRegen \* 0\.10f') -or
    ($summons -notmatch '(?s)expectedHealthMultiplier = raisedHealthMultiplier\s*\r?\n?\s*\+ \(invocationLearned \? spirituality \* 0\.05f : 0\.0f\)') -or
    !$readme.Contains('Inspect Current Summoning Talents') -or
    !$matrix.Contains('reports native statuses and owned fallbacks separately')) {
    throw 'Read-only current-summon diagnostics no longer cover the native Invocation and Mana-Infused Blood status, formula, and regeneration-driver paths.'
}

if (($summons -notmatch '(?s)GetEffectiveSummonLimit\(int nativeLimit\).*?Math\.Max\(0, nativeLimit\).*?GetProgressionSummonLimitBonus\(\).*?plugin\.SummonLimitBonus\.Value') -or
    ($summons -notmatch '(?s)GetEffectiveSummonRegistryLimit\(int nativeLimit\).*?GetEffectiveSummonLimit\(nativeLimit\).*?IsReanimatedMiniboss.*?effectiveLimit--') -or
    ($summons -notmatch '(?s)AfterGetSummonLimit\(ref int __result\).*?__result = GetEffectiveSummonRegistryLimit\(__result\)') -or
    ([regex]::Matches($salvage, 'SummonRuntime\.GetEffectiveSummonLimit\(').Count -ne 2)) {
    throw 'Logical and physical summon limits must share the additive Astral Bonds, Summon Capacity, configured bonus, and miniboss accounting paths.'
}
if (($summons -notmatch '(?s)LimitChangedMethod\s*=\s*RequireMethod\(\s*CharacterLocationsType,\s*"LimitChanged",\s*new\[\] \{ typeof\(int\) \}\)') -or
    ($summons -notmatch '(?s)harmony\.Patch\(\s*LimitChangedMethod,\s*prefix:.*?BeforeLimitedLocationLimitChanged') -or
    ($summons -notmatch '(?s)BeforeLimitedLocationLimitChanged\(\s*object __instance,\s*ref int __0\).*?occupiedCount.*?__0 = Math\.Max\(\s*GetEffectiveSummonRegistryLimit\(__0\),\s*occupiedCount\)') -or
    ($summons -notmatch '(?s)SynchronizeSummonRegistryCapacity\(object registry\).*?registryLimit = Math\.Max\(.*?GetEffectiveSummonRegistryLimit\(.*?occupiedCount\).*?LimitChangedMethod\.Invoke\(\s*registry,\s*new object\[\] \{ hero\.HeroStats\.SummonLimit\.ModifiedInt \}\)') -or
    $summons.Contains('LimitedLocationsField.SetValue') -or
    $summons.Contains('OldestIndexField.SetValue') -or
    $summons.Contains('EmptyCountField.SetValue')) {
    throw 'Live summon registry synchronization must grow through the native resize path and preserve occupied overflow across native limit changes.'
}
if (($summons -notmatch '(?s)SummonLimitClosureType\s*=\s*RequireNestedType\(\s*typeof\(SkillHeroSummonsLimit\),\s*"<>c__DisplayClass0_0"\).*?CanSpawnSummonMethod\s*=\s*RequireMethod\(SummonLimitClosureType, "<Definition>b__1"\)') -or
    ($summons -notmatch '(?s)harmony\.Patch\(\s*CanSpawnSummonMethod,\s*postfix:.*?AfterCanSpawnSummon') -or
    ($summons -notmatch '(?s)AfterCanSpawnSummon\(ref bool __result\).*?if \(!__result.*?foreach \(NpcHeroSummon summon in World\.All<NpcHeroSummon>\(\)\).*?summon\.Owner != hero.*?summon\.Type != CharacterLimitedLocationType\.HeroSummon.*?occupiedSlots \+= SoulSalvageRuntime\.IsReanimatedMiniboss\(summon\).*?\? 2\s*: 1.*?occupiedSlots > GetEffectiveSummonLimit\(\s*hero\.HeroStats\.SummonLimit\.ModifiedInt\).*?__result = false;')) {
    throw 'Native ordinary-summon admission must reject only an already-over-cap logical host before spawning while preserving native at-cap replacement.'
}
if (($summons -notmatch '(?s)UpdateServantUpkeep\(.*?npc\.HealthElement\.Kill\(\)') -or
    ($summons -notmatch '(?s)AfterRestTimeSkipped\(.*?npc\.HealthElement\.Kill\(\)') -or
    ($salvage -notmatch '(?s)CompleteLightSummonHarvest\(.*?HealthElement\.Kill\(\)') -or
    ($salvage -notmatch '(?s)RestoreSourceCorpse\(.*?PendingRaisedDiscards\.Add\(record\.RaisedLocation\)') -or
    ($salvage -notmatch '(?s)PendingRaisedDiscards\.ToArray\(\).*?location\.Discard\(\)')) {
    throw 'Real servant deaths and administrative raised-copy cleanup no longer use their distinct native Kill and Discard paths.'
}

$talents = @(
    'Astral Bonds',
    "Summoner's Battery",
    'Feeding Frenzy',
    'Hold The Line',
    'Invocations of Might',
    'Mana-Infused Blood',
    'Power Conduit',
    'Prepared Rituals',
    'Worthy Sacrifice'
)
foreach ($document in @($readme, $nexus, $matrix)) {
    $normalizedDocument = $document -replace '\s+', ' '
    foreach ($talent in $talents) {
        if (!$normalizedDocument.Contains($talent)) {
            throw "Spirituality integration documentation is missing: $talent"
        }
    }
}
foreach ($required in @(
    'ordinary summon',
    'fresh raised servant',
    'persistently restored servant',
    'replacement servant',
    'administrative cleanup',
    'SAS-SMOKE-53',
    'Version under test: 3.6.5')) {
    if (!$matrix.Contains($required)) {
        throw "Spirituality integration smoke coverage is missing: $required"
    }
}

Write-Host 'Soul and Service Spirituality Summoning integration contracts passed.'
