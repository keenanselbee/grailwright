$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $PSScriptRoot 'RestoringOrderRuntimeHarness/RestoringOrderRuntimeHarness.csproj'
& dotnet run --project $project --configuration Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Restoring Order executable regressions failed.' }
$runtime = Get-Content -LiteralPath (Join-Path $modRoot 'src/RestoringOrderRuntime.cs') -Raw
$credit = Get-Content -LiteralPath (Join-Path $modRoot 'src/QuestKillCreditRuntime.cs') -Raw
$plugin = Get-Content -LiteralPath (Join-Path $modRoot 'src/SoulAndService.cs') -Raw
$salvage = Get-Content -LiteralPath (Join-Path $modRoot 'src/SoulSalvageRuntime.cs') -Raw
$command = Get-Content -LiteralPath (Join-Path $modRoot 'src/SummonRuntime.cs') -Raw
foreach ($needle in @('RestoringOrderRuntime.CreateServantLocation(spawnTemplate, position, hero.Rotation)', 'RestoringOrderRuntime.CreateServantLocation(spawnTemplate, source.Coords, source.Rotation)', 'RestoringOrderRuntime.ObserveServant(summon, record.SourceId)', 'RestoringOrderRuntime.ObserveServant(summon, ((Model)source).ID)', 'RestoringOrderRuntime.Update()', 'RestoringOrderRuntime.Shutdown()')) {
    if (!$salvage.Contains($needle)) { throw "SoulSalvage integration missing: $needle" }
}
if (!$command.Contains('RestoringOrderRuntime.OnDiscard(__instance, fromDomainDrop)')) { throw 'Summon discard integration missing.' }
foreach ($needle in @('RuntimeLocationData data', 'StripEnemyTags(location)', 'PendingCopies.Add(location)', 'PendingCopies.Remove(location)', 'return World.Add(location)', 'EnsureSceneListeners()', 'AfterSceneStoriesExecuted', '_mainSceneStoriesExecuted', 'SceneLifetimeEvents.Get.EverythingInitialized', 'RemoveLocation.Invoke', 'CheckCompleted.Invoke', 'Ulfr:ForgeTarget', 'Vidar:AmbushTeam', 'seacoastMansion:bandit', 'Wither:Summons', 'ForgeObjective', 'IceWeaverLocation', 'TryDisposeListener', '_nextListenerRetry', '_listenerFailureLogged')) {
    if (!$runtime.Contains($needle)) { throw "Restoring Order runtime safety integration missing: $needle" }
}
foreach ($needle in @('OnHeroKilledSomething', 'HealthElement), "OnDeathEvents"', 'TryGetServingRoot', '3497cc087a79de74691247bc5ae58797', 'c4375b7f-317b-4330-a164-40d9f8da80d7', 'fe79e1e8-3291-431e-b4c3-e39fb659c699', 'World.All<KillTracker>()')) {
    if (!$credit.Contains($needle)) { throw "Quest kill credit integration missing: $needle" }
}
foreach ($needle in @('RestoringOrderRuntime.Patch(_harmony)', 'QuestKillCreditRuntime.Patch(_harmony)')) {
    if (!$plugin.Contains($needle)) { throw "Plugin patch binding missing: $needle" }
}
Write-Host 'Restoring Order source integration contracts passed.'
