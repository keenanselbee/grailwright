using System;
using System.Collections.Generic;
using System.Linq;
using Awaken.TG.Assets;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Domains;
using Awaken.TG.Main.AI;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights;
using Awaken.TG.Main.Fights.Duels;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Attachments.Elements;
using Awaken.TG.Main.Saving.Models;
using Awaken.TG.Main.Scenes;
using Awaken.TG.Main.Stories;
using Awaken.TG.Main.Stories.Execution;
using Awaken.TG.Main.Stories.Steps;
using Awaken.TG.Main.UI.TitleScreen.Loading;
using HarmonyLib;
using UnityEngine;

namespace SoulAndService
{
    internal static class EncounterHostRuntime
    {
        private sealed class Host
        {
            internal Hero Hero;
            internal EncounterHostStash Stash;
            internal SaveBlocker Blocker;
            internal bool BorrowedHero;
            internal SceneReference ReturnScene;
            internal DuelController Duel;
            internal StepResult ReturnStep;
            internal bool Returned;
            internal bool Failed;
            internal bool Restoring;
            internal float RestoreStarted;
            internal float NextNotice;
            internal int ReadyFrame;
            internal readonly Dictionary<string, SoulSalvageRuntime.EncounterServantState> Servants =
                new Dictionary<string, SoulSalvageRuntime.EncounterServantState>(StringComparer.Ordinal);
            internal readonly Dictionary<string, SummonerCooldownSnapshot[]> Cooldowns =
                new Dictionary<string, SummonerCooldownSnapshot[]>(StringComparer.Ordinal);
            internal readonly HashSet<string> Copies = new HashSet<string>(StringComparer.Ordinal);
            internal readonly HashSet<string> Completed = new HashSet<string>(StringComparer.Ordinal);
        }

        private static Host _host;
        internal static bool IsRestoringHost => _host != null && _host.Restoring;

        internal static bool IsRecoveringNpc(NpcElement npc)
        {
            return npc != null && _host != null && _host.Restoring
                && _host.Cooldowns.ContainsKey(npc.ID);
        }
        private static readonly HashSet<string> Afterimages = new HashSet<string>(StringComparer.Ordinal)
        {
            "6ea5e0598a3f5284a8794fbc3d788007",
            "7f31ff0d05959da46b16966cb35da0c1",
            "65829c1eee1f53d4ba5e6a6bb171abc5"
        };
        private static readonly HashSet<string> CairnDuels = new HashSet<string>(StringComparer.Ordinal)
        {
            "1ac5acf7255a1874f8fd6d6557ce5069",
            "567ab057b9229ce429bcaab7caa19b3e"
        };
        private static readonly SceneReference Archive =
            SceneReference.ByGuid("fb416a5607561c543837a4bbffbbd147");

        internal static void Patch(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(SSwapHero), "Execute"),
                prefix: new HarmonyMethod(typeof(EncounterHostRuntime), nameof(BeforeSwap)) { priority = Priority.First });
            harmony.Patch(AccessTools.Method(typeof(SRestoreHeroAfterSwap), "Execute"),
                postfix: new HarmonyMethod(typeof(EncounterHostRuntime), nameof(AfterRestoreStep)));
            harmony.Patch(AccessTools.Method(typeof(SDuelCreate), "Execute"),
                prefix: new HarmonyMethod(typeof(EncounterHostRuntime), nameof(BeforeDuel)),
                postfix: new HarmonyMethod(typeof(EncounterHostRuntime), nameof(AfterDuel)));
            harmony.Patch(AccessTools.Method(typeof(DuelController), "EndDuel"),
                postfix: new HarmonyMethod(typeof(EncounterHostRuntime), nameof(AfterDuelEnded)));
            harmony.Patch(AccessTools.Method(typeof(Model), "Restore"),
                prefix: new HarmonyMethod(typeof(EncounterHostRuntime), nameof(BeforeModelRestore)));
            harmony.Patch(AccessTools.DeclaredMethod(typeof(NpcHeroSummon), "Init"),
                prefix: new HarmonyMethod(typeof(EncounterHostRuntime), nameof(BeforeSummonInit)) { priority = Priority.First });
            harmony.Patch(AccessTools.Method(typeof(World), "DropDomain"),
                prefix: new HarmonyMethod(typeof(EncounterHostRuntime), nameof(BeforeDomainDrop)));
        }

        private static bool BeforeSwap(Story story, ref StepResult __result)
        {
            if (story == null || !Afterimages.Contains(story.Guid)
                || World.Any<CachedHeroData>() != null || _host != null)
                return true;
            return TrySuspend(story.Hero, true, ref __result);
        }

        private static bool BeforeDuel(SDuelCreate __instance, Story story, ref StepResult __result)
        {
            if (!__instance.discardHeroSummons || story == null || !CairnDuels.Contains(story.Guid)
                || World.Any<DuelController>() != null || _host != null)
                return true;
            return TrySuspend(story.Hero, false, ref __result);
        }

        private static bool TrySuspend(Hero hero, bool borrowed, ref StepResult result)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (plugin == null || !plugin.IsEnabled || hero == null || hero.HasBeenDiscarded)
                return true;
            NpcHeroSummon[] summons = World.All<NpcHeroSummon>()
                .Where(s => !(s is NpcHeroPetAlly) && s.IsAlive && ReferenceEquals(s.Owner, hero)
                    && ServantScopeRuntime.IsManagedSummon(s)).ToArray();
            if (summons.Length == 0)
                return true;
            Host host = new Host
            {
                Hero = hero,
                BorrowedHero = borrowed,
                ReturnScene = borrowed ? Archive : World.Services.Get<SceneService>().ActiveSceneRef
            };
            try
            {
                HashSet<Location> locations = new HashSet<Location>();
                foreach (NpcHeroSummon summon in summons)
                {
                    if (!summon.ParentModel.HasCompletelyInitialized || SummonerPersistenceRuntime.HasPendingRecovery(summon))
                        throw new InvalidOperationException("A servant is still initializing. Wait for the host before entering this encounter.");
                    locations.Add(summon.Location);
                    host.Servants.Add(summon.ID, SoulSalvageRuntime.CaptureEncounterState(summon));
                    if (SoulSalvageRuntime.IsReanimatedSummon(summon.ID))
                        host.Copies.Add(summon.Location.ID);
                }
                foreach (NpcAISummon child in World.All<NpcAISummon>())
                {
                    NpcHeroSummon root;
                    if (!child.HasBeenDiscarded && child.IsAlive
                        && SummonerRuntime.TryGetOwnedRoot(child.ParentModel, out root)
                        && host.Servants.ContainsKey(root.ID))
                    {
                        if (!child.ParentModel.HasCompletelyInitialized)
                            throw new InvalidOperationException("A dependent summon is still initializing.");
                        locations.Add(child.ParentModel.ParentModel);
                        if (host.Copies.Contains(root.Location.ID))
                            host.Copies.Add(child.ParentModel.ParentModel.ID);
                    }
                }
                foreach (Location location in locations)
                {
                    NpcElement npc = location.Element<NpcElement>();
                    host.Cooldowns.Add(npc.ID, SummonerPersistenceRuntime.CaptureCooldowns(npc));
                }
                host.Stash = EncounterHostStash.Capture(locations);
                host.Blocker = World.Add(new SaveBlocker("SoulAndService.encounter-host"));
                _host = host;
                foreach (SoulSalvageRuntime.EncounterServantState servant in host.Servants.Values)
                    SoulSalvageRuntime.DetachEncounterState(servant);
                host.Stash.RemoveOriginals();
                if (borrowed)
                {
                    ModelExtensions.ListenTo(hero, Hero.Events.ArrivedAtPortal, OnPortalArrival, host.Blocker);
                }
                plugin.LogDiagnostic("Preserved " + summons.Length + " servants for "
                    + (borrowed ? "an Afterimage" : "Cairn's duel") + ".");
                return true;
            }
            catch (Exception exception)
            {
                // Do not let the native cleanup destroy an uncaptured or partly
                // suspended host. Keep the story at this step with clear recovery.
                _host = host;
                if (host.Blocker == null)
                    host.Blocker = World.Add(new SaveBlocker("SoulAndService.encounter-host-failure"));
                Fail(host, exception);
                result = new StepResult();
                return false;
            }
        }

        private static void AfterRestoreStep(Story story, StepResult __result)
        {
            if (_host != null && _host.BorrowedHero && story != null && Afterimages.Contains(story.Guid)
                && ReferenceEquals(story.Hero, _host.Hero))
                _host.ReturnStep = __result;
        }

        private static void OnPortalArrival(Portal portal)
        {
            Host host = _host;
            SceneService scene = World.Services.TryGet<SceneService>();
            if (host != null && host.BorrowedHero && host.ReturnStep != null
                && scene != null && Archive.Equals(scene.ActiveSceneRef))
            {
                host.Returned = true;
                host.ReadyFrame = Time.frameCount + 2;
            }
        }

        private static void AfterDuel(Story story)
        {
            if (_host != null && !_host.BorrowedHero && !_host.Failed
                && story != null && CairnDuels.Contains(story.Guid))
                _host.Duel = World.Any<DuelController>();
        }

        private static void AfterDuelEnded(DuelController __instance)
        {
            if (_host != null && ReferenceEquals(_host.Duel, __instance) && __instance.HasBeenDiscarded)
            {
                _host.Returned = true;
                _host.ReadyFrame = Time.frameCount + 2;
            }
        }

        private static void BeforeModelRestore(Model __instance)
        {
            Host host = _host;
            if (host == null || !EncounterHostStash.ContainsRestoringId(__instance.ID))
                return;
            if (host.Stash.WasMarkedNotSaved(__instance.ID))
                __instance.MarkedNotSaved = true;
            Location location = __instance as Location;
            if (location != null && host.Copies.Contains(location.ID))
                TransientServantSaveRuntime.Mark(location);
        }

        internal static bool IsRestoringSummon(NpcHeroSummon summon)
        {
            return summon != null && _host != null && _host.Restoring
                && _host.Servants.ContainsKey(summon.ID);
        }

        private static void BeforeSummonInit(NpcHeroSummon __instance)
        {
            Host host = _host;
            if (host == null || !IsRestoringSummon(__instance))
                return;
            SoulSalvageRuntime.RestoreEncounterStateBeforeInit(__instance, host.Servants[__instance.ID]);
        }

        internal static void Update()
        {
            Host host = _host;
            if (host == null)
                return;
            if (host.Hero == null || host.Hero.HasBeenDiscarded || !ReferenceEquals(host.Hero, Hero.Current)
                || host.Blocker == null || host.Blocker.HasBeenDiscarded)
            {
                Shutdown();
                return;
            }
            if (host.Failed)
            {
                if (Time.unscaledTime >= host.NextNotice)
                {
                    host.NextNotice = Time.unscaledTime + 15.0f;
                    SoulProgressionRuntime.ShowSummonCommand(
                        "Servant recovery failed. Saving is paused to protect your host. Reload your previous save.");
                }
                return;
            }
            if (!host.Returned || Time.frameCount < host.ReadyFrame || !host.Hero.IsAlive
                || World.Any<LoadingScreenUI>() != null || World.Any<CachedHeroData>() != null
                || Grailwright.Shared.BorrowedHeroContext.IsActive
                || (host.BorrowedHero && (host.ReturnStep == null || !host.ReturnStep.IsDone)))
                return;
            SceneService currentScene = World.Services.TryGet<SceneService>();
            if (currentScene == null || host.ReturnScene == null
                || !host.ReturnScene.Equals(currentScene.ActiveSceneRef))
                return;
            try
            {
                if (!host.Restoring)
                {
                    host.Restoring = true;
                    host.RestoreStarted = Time.unscaledTime;
                    List<Model> restoredModels = host.Stash.Restore();
                    int index = 0;
                    foreach (Location original in host.Stash.OriginalLocations)
                    {
                        Location location = World.ByID(original.ID) as Location;
                        if (location == null)
                            throw new InvalidOperationException("A restored servant location is missing.");
                        Vector3 offset = Quaternion.Euler(0, index++ * 137.5f, 0) * Vector3.forward * 2.5f;
                        Vector3 position = host.Hero.Coords;
                        if (AstarPath.active != null)
                        {
                            Pathfinding.NNInfo nearest = AstarPath.active.GetNearest(
                                host.Hero.Coords + offset, Pathfinding.NNConstraint.Walkable);
                            if (nearest.node != null && Vector3.Distance(nearest.position, host.Hero.Coords) < 8.0f)
                                position = nearest.position;
                        }
                        if (host.Stash.GetOriginalDomain(original.ID) == Domain.Gameplay)
                        {
                            GameplayUniqueLocation unique = GameplayUniqueLocation.InitializeForLocation(location);
                            unique.TeleportIntoCurrentScene(position);
                        }
                        else
                        {
                            location.MoveToDomain(currentScene.ActiveDomain);
                            location.SafelyMoveTo(position);
                        }
                        NpcElement npc = location.Element<NpcElement>();
                        npc.RemoveElementsOfType<HeroSummonTargetOverride>();
                        npc.ForceEndCombat();
                    }
                    foreach (Item item in restoredModels.OfType<Item>())
                    {
                        Model owner = item.Owner as Model;
                        if (owner != null)
                            item.MoveToDomain(owner.CurrentDomain);
                    }
                }
                foreach (KeyValuePair<string, SoulSalvageRuntime.EncounterServantState> pair in host.Servants)
                {
                    if (host.Completed.Contains(pair.Key))
                        continue;
                    NpcHeroSummon summon = World.ByID(pair.Key) as NpcHeroSummon;
                    if (summon == null || !summon.IsAlive)
                        throw new InvalidOperationException("A servant did not survive restoration.");
                    if (!summon.ParentModel.HasCompletelyInitialized)
                        continue;
                    SoulSalvageRuntime.CompleteEncounterStateRestore(summon, pair.Value);
                    host.Completed.Add(pair.Key);
                }
                bool childrenReady = true;
                foreach (KeyValuePair<string, SummonerCooldownSnapshot[]> pair in host.Cooldowns)
                {
                    NpcElement npc = World.ByID(pair.Key) as NpcElement;
                    if (npc == null || !npc.IsAlive)
                        throw new InvalidOperationException("A dependent servant did not survive restoration.");
                    if (!npc.HasCompletelyInitialized)
                        childrenReady = false;
                }
                if (host.Completed.Count == host.Servants.Count && childrenReady)
                {
                    foreach (KeyValuePair<string, SummonerCooldownSnapshot[]> pair in host.Cooldowns)
                        SummonerPersistenceRuntime.RestoreCooldowns((NpcElement)World.ByID(pair.Key), pair.Value);
                    _host = null;
                    host.Blocker.Discard();
                    SoulAndServicePlugin.Instance?.LogDiagnostic("Restored the preserved encounter host; saving resumed.");
                }
                else if (Time.unscaledTime - host.RestoreStarted > 30.0f)
                    throw new TimeoutException("The preserved host did not finish initializing.");
            }
            catch (Exception exception)
            {
                // The immutable snapshot is retained. No automatic retry may spawn
                // a second copy beside partially restored native models.
                foreach (SoulSalvageRuntime.EncounterServantState servant in host.Servants.Values)
                    SoulSalvageRuntime.DetachEncounterState(servant);
                try { host.Stash.RemoveRestored(); }
                catch (Exception rollback) { exception = new AggregateException(exception, rollback); }
                Fail(host, exception);
            }
        }

        private static void Fail(Host host, Exception exception)
        {
            host.Failed = true;
            host.NextNotice = 0;
            SoulAndServicePlugin.Instance?.LogWarning("Encounter host preservation stopped safely: " + exception
                + " Saving remains blocked; reload the previous save to recover the original world.");
        }

        private static void BeforeDomainDrop(Domain domain)
        {
            if (_host != null && Domain.Gameplay.IsChildOf(domain, includeSelf: true))
                Shutdown();
        }

        internal static void Shutdown()
        {
            Host host = _host;
            _host = null;
            if (host != null && host.Blocker != null && !host.Blocker.HasBeenDiscarded)
                host.Blocker.Discard();
        }
    }
}
