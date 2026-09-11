$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$runtime = Get-Content -LiteralPath (Join-Path $modRoot 'src/SoulSalvageRuntime.cs') -Raw
$visual = Get-Content -LiteralPath (Join-Path $modRoot 'src/MinibossCorpseRuntime.cs') -Raw
$plugin = Get-Content -LiteralPath (Join-Path $modRoot 'src/SoulAndService.cs') -Raw
$manifest = Get-Content -LiteralPath (Join-Path $modRoot 'mod.json') -Raw
if ($plugin -notmatch '(?s)PersistentMinibossCorpses = BindOrdered\(\s*"Persistence",\s*"PersistentMinibossCorpses",\s*true,') {
    throw 'Independent miniboss corpse retention must default on.'
}
foreach ($required in @(
    'RequireMethod(typeof(NpcDummy), "TryCreateReplacementDeadBody")',
    'RequireMethod(typeof(NpcDummy), "TryReplaceWithSimplifiedLocation")',
    'MinibossCorpseRuntime.Install(harmony);',
    'internal static void TraceMinibossSourceDiscard(Location location, bool fromDomainDrop)',
    'MINIBOSS_SOURCE_DISCARD | source=',
    'ReanimatableMinibossTemplateGuids.Contains(dummy.Template.GUID)',
    'internal static void EnsureMinibossCorpseSaved(NpcDummy dummy)',
    '!highSoul.CanReanimate || IsDiagnosticReanimationTarget(source)',
    '((Model)source).MarkedNotSaved = false;')) {
    if (!$runtime.Contains($required)) { throw "Missing corpse lifecycle guard: $required" }
}
$retention = [regex]::Match($runtime, '(?s)private static bool BeforeReplaceHighSoulCorpse\(.*?(?=private static void AfterCorpseConstructed)').Value
$loadingGuard = [regex]::Match($runtime, '(?s)private static bool IsPotentialSavedHighSoulCorpse\(.*?(?=internal static void Update)').Value
if (!$loadingGuard.Contains('IsManagedRuntimeMinibossSourceFamily(candidate, npcTemplate)') -or
    !$loadingGuard.Contains('!((Model)candidate).IsNotSaved')) {
    throw 'The early-load cleanup guard must include saved managed-runtime families without relying on initialized entitlement facts.'
}
if ($retention.IndexOf('if (activeRecord != null)') -gt $retention.IndexOf('!plugin.PersistentMinibossCorpses.Value')) {
    throw 'Disabling optional retention must not release an active servant source.'
}
foreach ($required in @(
    'priority = Priority.Last',
    'Keenan.TGFoA.PersistentCorpsesAddon.CorpseSettleController',
    'dummy.OnCompletelyInitialized(OnInitialized)',
    '_physicsSeconds += Time.fixedDeltaTime;',
    '_physicsSeconds >= 10f',
    '_physicsSeconds >= 2f',
    'rig.ragdollSetup != null && rig.rootBone != null',
    '!hasDynamicBody && !hasAnimation',
    'entry.Key.forceRenderingOff = entry.Value;',
    'entry.Key.enabled = entry.Value;')) {
    if (!$visual.Contains($required)) { throw "Missing bounded corpse visual contract: $required" }
}
if ($visual -match 'World\.All|TriggerVisualScriptingEvent|new SearchAction|BepInDependency') {
    throw 'Visual recovery must not scan the world, replay stories, duplicate loot, or require another mod.'
}
if ($visual -notmatch '_physicsSeconds = 0f;\s*_initialized = true;') {
    throw 'Native initialization time must not consume the ragdoll settling window.'
}
if (!$manifest.Contains('src/MinibossCorpseRuntime.cs')) { throw 'Corpse runtime missing from build manifest.' }
Write-Host 'Miniboss corpse persistence and bounded visual source contracts passed.'
