using System;
using System.Reflection;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Templates;
using Awaken.TG.Main.Wyrdnessing;
using Awaken.TG.MVC;
using BepInEx.Logging;
using EyesInTheDark;
using UnityEngine;

internal static class Program
{
    private static int _checks;

    private static void Main()
    {
        AmbientKillAndStateContracts();
        IntimidationDecisionContracts();
        WatcherGameplayContracts();
        TransferContracts();
        Console.WriteLine("Watcher runtime executable contracts passed: " + _checks + " checks.");
    }

    private static void TransferContracts()
    {
        AmbientStalkerRuntime watcher;
        Hero hero;
        LocationAndNpc(out watcher, out hero);
        Awaken.TG.Main.Locations.Location sourceLocation;
        Awaken.TG.Main.Fights.NPCs.NpcElement sourceNpc;
        Check(watcher.TryGetHuntCandidate(out sourceLocation, out sourceNpc),
            "passive watcher supplies the exact source actor before transfer");
        Awaken.TG.Main.Locations.Location sourceChild =
            new Awaken.TG.Main.Locations.Location();
        TransientEncounterRuntime.MarkDependent(sourceChild, sourceLocation);
        Check(TransientEncounterRuntime.IsOwned(sourceChild),
            "the watcher's pre-existing owned descendant is retained for transfer");
        Check(watcher.WantsToLeadHunt(50f) && !watcher.WantsToLeadHunt(49.9f),
            "only the passive watcher at its exact aggression threshold volunteers to lead");

        LocationTemplate.SpawnCount = 0;
        FirstHunterRuntime hunt = new FirstHunterRuntime(
            new ManualLogSource(),
            21,
            new EncounterDepartureRuntime(new ManualLogSource()));
        HuntEncounterPlan plan = new HuntEncounterPlan(Profile("watcher-primary",
            "843643575fa01ba4292e60afb9291fea"));
        plan.AddSidecar(Profile("watcher-sidecar",
            "1a41678c288c2264c8bcfad7a6eb3ba3"));
        string reason;
        Check(hunt.TryStart(hero, plan, 30f, out reason, watcher, delegate { return true; })
            && hunt.IsActive && hunt.HasPromotedWatcher
            && !watcher.IsActive && hunt.IsOfficialHunter(sourceNpc)
            && !sourceLocation.HasBeenDiscarded && !sourceNpc.HasBeenDiscarded
            && LocationTemplate.SpawnCount == 1,
            "promotion keeps the exact watcher once, starts its mixed companion plan, and creates no duplicate primary: reason="
            + reason + "; hunt=" + hunt.IsActive + "; promoted=" + hunt.HasPromotedWatcher
            + "; watcher=" + watcher.IsActive + "; official=" + hunt.IsOfficialHunter(sourceNpc)
            + "; spawns=" + LocationTemplate.SpawnCount);
        hunt.Cancel("fixture cleanup", true);
        Check(sourceLocation.HasBeenDiscarded && sourceChild.HasBeenDiscarded,
            "committed official ownership cleans the promoted watcher and its owned descendant");

        AmbientStalkerRuntime failedAdmission;
        Hero failedHero;
        LocationAndNpc(out failedAdmission, out failedHero);
        Awaken.TG.Main.Locations.Location failedLocation;
        Awaken.TG.Main.Fights.NPCs.NpcElement failedNpc;
        failedAdmission.TryGetHuntCandidate(out failedLocation, out failedNpc);
        Awaken.TG.Main.Locations.Location failedChild =
            new Awaken.TG.Main.Locations.Location();
        TransientEncounterRuntime.MarkDependent(failedChild, failedLocation);
        hunt = new FirstHunterRuntime(new ManualLogSource(), 22,
            new EncounterDepartureRuntime(new ManualLogSource()));
        Check(!hunt.TryStart(failedHero, new HuntEncounterPlan(Profile(
                    "watcher-primary", "843643575fa01ba4292e60afb9291fea")),
                25f, out reason, failedAdmission, delegate { return false; })
            && failedAdmission.IsPassive && !failedLocation.HasBeenDiscarded
            && !failedNpc.HasBeenDiscarded && !failedChild.HasBeenDiscarded
            && TransientEncounterRuntime.IsOwned(failedChild),
            "admission failure before commit leaves the passive source, primary, and owned descendant intact");

        AmbientStalkerRuntime failedCombat;
        Hero combatHero;
        LocationAndNpc(out failedCombat, out combatHero);
        Awaken.TG.Main.Locations.Location combatLocation;
        Awaken.TG.Main.Fights.NPCs.NpcElement combatNpc;
        failedCombat.TryGetHuntCandidate(out combatLocation, out combatNpc);
        combatNpc.NpcAI.Acquire = false;
        hunt = new FirstHunterRuntime(new ManualLogSource(), 23,
            new EncounterDepartureRuntime(new ManualLogSource()));
        Check(!hunt.TryStart(combatHero, new HuntEncounterPlan(Profile(
                    "watcher-primary", "843643575fa01ba4292e60afb9291fea")),
                25f, out reason, failedCombat, delegate { return true; })
            && failedCombat.IsActive && failedCombat.IsHostile
            && !combatLocation.HasBeenDiscarded && !combatNpc.HasBeenDiscarded
            && !failedCombat.TryGetHuntCandidate(out combatLocation, out combatNpc)
            && !hunt.IsActive && !hunt.HasPromotedWatcher,
            "native combat failure keeps the original hostile watcher owner and grants no official confirmation");

        AmbientStalkerRuntime cancelled;
        Hero cancelledHero;
        LocationAndNpc(out cancelled, out cancelledHero);
        Awaken.TG.Main.Locations.Location cancelledLocation;
        Awaken.TG.Main.Fights.NPCs.NpcElement cancelledNpc;
        cancelled.TryGetHuntCandidate(out cancelledLocation, out cancelledNpc);
        cancelled.Cancel("fixture source cancellation", false);
        hunt = new FirstHunterRuntime(new ManualLogSource(), 24,
            new EncounterDepartureRuntime(new ManualLogSource()));
        Check(!hunt.TryStart(cancelledHero, new HuntEncounterPlan(Profile(
                    "watcher-primary", "843643575fa01ba4292e60afb9291fea")),
                25f, out reason, cancelled, delegate { return true; })
            && !cancelledLocation.HasBeenDiscarded && !cancelledNpc.HasBeenDiscarded,
            "a cancelled watcher cannot transfer its retained source primary");

        AmbientStalkerRuntime yielded;
        Hero yieldedHero;
        LocationAndNpc(out yielded, out yieldedHero);
        yielded.RequestHuntHandoff();
        hunt = new FirstHunterRuntime(new ManualLogSource(), 25,
            new EncounterDepartureRuntime(new ManualLogSource()));
        Check(!hunt.TryStart(yieldedHero, new HuntEncounterPlan(Profile(
                    "watcher-primary", "843643575fa01ba4292e60afb9291fea")),
                25f, out reason, yielded, delegate { return true; })
            && yielded.IsPassive,
            "a watcher already yielding its lane is rejected without changing source ownership");

        AmbientStalkerRuntime dead;
        Hero deadHero;
        LocationAndNpc(out dead, out deadHero);
        Awaken.TG.Main.Locations.Location deadLocation;
        Awaken.TG.Main.Fights.NPCs.NpcElement deadNpc;
        dead.TryGetHuntCandidate(out deadLocation, out deadNpc);
        deadNpc.IsAlive = false;
        hunt = new FirstHunterRuntime(new ManualLogSource(), 26,
            new EncounterDepartureRuntime(new ManualLogSource()));
        Check(!hunt.TryStart(deadHero, new HuntEncounterPlan(Profile(
                    "watcher-primary", "843643575fa01ba4292e60afb9291fea")),
                25f, out reason, dead, delegate { return true; })
            && !deadLocation.HasBeenDiscarded,
            "dead watcher primary is rejected before official ownership or cleanup");

        AmbientStalkerRuntime dawn;
        Hero dawnHero;
        LocationAndNpc(out dawn, out dawnHero);
        Awaken.TG.Main.Locations.Location dawnLocation;
        Awaken.TG.Main.Fights.NPCs.NpcElement dawnNpc;
        dawn.TryGetHuntCandidate(out dawnLocation, out dawnNpc);
        Awaken.TG.Main.Locations.Location dawnChild =
            new Awaken.TG.Main.Locations.Location();
        TransientEncounterRuntime.MarkDependent(dawnChild, dawnLocation);
        dawn.RetireAtDawn();
        hunt = new FirstHunterRuntime(new ManualLogSource(), 27,
            new EncounterDepartureRuntime(new ManualLogSource()));
        Check(!hunt.TryStart(dawnHero, new HuntEncounterPlan(Profile(
                    "watcher-primary", "843643575fa01ba4292e60afb9291fea")),
                25f, out reason, dawn, delegate { return true; })
            && dawn.IsPassive,
            "dawn-yielding watcher rejects promotion without source cleanup");
        dawn.Cancel("fixture dawn cleanup", false);
        Check(!dawnLocation.HasBeenDiscarded && !dawnChild.HasBeenDiscarded
            && TransientEncounterRuntime.IsOwned(dawnChild),
            "dawn cleanup preserves the retained watcher's existing owned descendant");
    }

    private static HunterProfile Profile(string id, string guid)
    {
        return new HunterProfile(
            id,
            guid,
            id,
            id,
            HunterFamily.Wyrdspirit,
            HuntRegion.Unknown,
            1,
            1,
            8f,
            1f,
            0f,
            1,
            HunterSafetyFlags.ReviewedUniversal);
    }

    private static void AmbientKillAndStateContracts()
    {
        AmbientStalkerRuntime watcher;
        Hero hero;
        LocationAndNpc(out watcher, out hero);
        Awaken.TG.Main.Locations.Location location;
        Awaken.TG.Main.Fights.NPCs.NpcElement npc;
        Check(watcher.TryGetHuntCandidate(out location, out npc)
            && watcher.IsPassive && !watcher.IsHostile,
            "newly initialized ambient watcher is passive and exposes its exact candidate");

        bool applyThreat;
        string reason;
        Check(watcher.TryProvoke(npc, hero, out applyThreat, out reason)
            && applyThreat && watcher.IsHostile && !watcher.IsPassive,
            "exact watcher provocation changes only that watcher to hostile once");
        Check(!watcher.TryProvoke(npc, hero, out applyThreat, out reason)
            && !applyThreat && watcher.IsHostile,
            "repeated exact watcher provocation does not add threat twice");

        watcher.ConfirmKilled(npc);
        AmbientStalkerRuntimeEvent runtimeEvent;
        Check(watcher.TryConsumeEvent(out runtimeEvent)
            && runtimeEvent.Kind == AmbientStalkerRuntimeEventKind.PlacementConfirmed,
            "placement confirmation remains first in the ambient event queue");
        Check(watcher.TryConsumeEvent(out runtimeEvent)
            && runtimeEvent.Kind == AmbientStalkerRuntimeEventKind.Escalated,
            "provocation queues one escalation event");
        Check(watcher.TryConsumeEvent(out runtimeEvent)
            && runtimeEvent.Kind == AmbientStalkerRuntimeEventKind.HostileKilled
            && !watcher.IsActive && !location.HasBeenDiscarded,
            "exact ambient kill resolves once and preserves the owned location for normal departure");
        Check(!watcher.TryConsumeEvent(out runtimeEvent),
            "ambient kill cannot queue a duplicate event after ownership clears");
    }

    private static void IntimidationDecisionContracts()
    {
        AmbientStalkerRuntime success;
        Hero successHero;
        LocationAndNpc(out success, out successHero);
        Awaken.TG.Main.Locations.Location successLocation;
        Awaken.TG.Main.Fights.NPCs.NpcElement ignored;
        success.TryGetHuntCandidate(out successLocation, out ignored);
        ConfigureDeliberatePursuit(success, successHero, successLocation);
        success.SetIntimidationChance(100f);
        AdvancePassiveMovement(success, successHero, 17f);
        Check(ReadPrivate<bool>(success, "_intimidationDecided")
            && ReadPrivate<bool>(success, "_huntHandoffRequested"),
            "a deliberate pursuit with certain intimidation records one departing decision");
        success.SetIntimidationChance(0f);
        ConfigureDeliberatePursuit(success, successHero, successLocation);
        AdvancePassiveMovement(success, successHero, 17f);
        Check(ReadPrivate<bool>(success, "_intimidationDecided")
            && ReadPrivate<bool>(success, "_huntHandoffRequested"),
            "a successful intimidation decision is cached and cannot be rerolled by later pursuit");

        AmbientStalkerRuntime failure;
        Hero failureHero;
        LocationAndNpc(out failure, out failureHero);
        Awaken.TG.Main.Locations.Location failureLocation;
        failure.TryGetHuntCandidate(out failureLocation, out ignored);
        ConfigureDeliberatePursuit(failure, failureHero, failureLocation);
        failure.SetIntimidationChance(0f);
        AdvancePassiveMovement(failure, failureHero, 17f);
        Check(ReadPrivate<bool>(failure, "_intimidationDecided")
            && !ReadPrivate<bool>(failure, "_huntHandoffRequested"),
            "a deliberate pursuit with zero intimidation records one non-departing decision");
        failure.SetIntimidationChance(100f);
        ConfigureDeliberatePursuit(failure, failureHero, failureLocation);
        AdvancePassiveMovement(failure, failureHero, 17f);
        Check(!ReadPrivate<bool>(failure, "_huntHandoffRequested"),
            "a failed intimidation decision is cached and cannot be rerolled by later pursuit");
    }

    private static void WatcherGameplayContracts()
    {
        AmbientStalkerRuntime passive;
        Hero hero;
        LocationAndNpc(out passive, out hero);
        ThreatState threat = ThreatAt(30f);
        EyesInTheDarkPlugin plugin = new EyesInTheDarkPlugin();
        plugin.HarnessConfigureWatcher(passive, threat, hero, true, true, 2.5f, 5f, 5f);
        Check(Approximately(plugin.HarnessWatchingThreatMultiplier(), 2.5f),
            "the configured threat multiplier applies only while the exact watcher is passive");

        Awaken.TG.Main.Locations.Location location;
        Awaken.TG.Main.Fights.NPCs.NpcElement npc;
        passive.TryGetHuntCandidate(out location, out npc);
        bool applyThreat;
        string reason;
        passive.TryProvoke(npc, hero, out applyThreat, out reason);
        Check(Approximately(plugin.HarnessWatchingThreatMultiplier(), 1f),
            "hostile watchers no longer multiply normal threat gains");

        AmbientStalkerRuntime departed;
        Hero departedHero;
        LocationAndNpc(out departed, out departedHero);
        departed.Cancel("fixture departed", false);
        plugin.HarnessConfigureWatcher(departed, threat, departedHero, true, true, 2.5f, 5f, 5f);
        Check(Approximately(plugin.HarnessWatchingThreatMultiplier(), 1f),
            "a departed watcher cannot leave a doubled threat multiplier behind");

        AmbientStalkerRuntime dawnRetired;
        Hero dawnHero;
        LocationAndNpc(out dawnRetired, out dawnHero);
        dawnRetired.RetireAtDawn();
        plugin.HarnessConfigureWatcher(dawnRetired, threat, dawnHero, true, true, 2.5f, 5f, 5f);
        Check(Approximately(plugin.HarnessWatchingThreatMultiplier(), 1f),
            "a dawn-retired passive watcher cannot carry its multiplier into a later night");

        AmbientStalkerRuntime dead;
        Hero deadHero;
        LocationAndNpc(out dead, out deadHero);
        dead.TryGetHuntCandidate(out location, out npc);
        npc.IsAlive = false;
        plugin.HarnessConfigureWatcher(dead, threat, deadHero, true, true, 2.5f, 5f, 5f);
        Check(Approximately(plugin.HarnessWatchingThreatMultiplier(), 1f),
            "a dead exact watcher cannot leave a doubled threat multiplier behind");

        ThreatState reliefThreat = ThreatAt(30f);
        plugin.HarnessConfigureWatcher(null, reliefThreat, hero, true, true, 2f, 5f, 5f);
        plugin.HarnessApplyEarlyWatcherKillRelief();
        Check(Approximately(reliefThreat.Value, 25f)
            && plugin.LastThreatUpdate.Cause == ThreatChangeCause.StalkerKilled,
            "early watcher-kill relief reduces the real threat state once with its dedicated cause");

        AmbientStalkerRuntime promotable;
        Hero promotableHero;
        LocationAndNpc(out promotable, out promotableHero);
        ThreatState thresholdThreat = ThreatAt(50f);
        plugin = new EyesInTheDarkPlugin();
        plugin.HarnessConfigureWatcher(promotable, thresholdThreat, promotableHero,
            true, true, 2f, 5f, 5f);
        plugin.HarnessTryPromoteWatcher();
        Check(plugin.HarnessHunterIsActive && !promotable.IsActive
            && plugin.HandledHunterEvents == 1,
            "the full aggression threshold selects and promotes the existing watcher before normal hunter ticking"
            + "; active=" + plugin.HarnessHunterIsActive
            + "; watcher=" + promotable.IsActive
            + "; admissions=" + plugin.AdmissionCalls
            + "; handled=" + plugin.HandledHunterEvents
            + "; pending=" + plugin.HarnessPendingPlan);

        AmbientStalkerRuntime budgetChanged;
        Hero budgetHero;
        LocationAndNpc(out budgetChanged, out budgetHero);
        Awaken.TG.Main.Locations.Location budgetLocation;
        Awaken.TG.Main.Fights.NPCs.NpcElement budgetNpc;
        budgetChanged.TryGetHuntCandidate(out budgetLocation, out budgetNpc);
        plugin = new EyesInTheDarkPlugin();
        plugin.HarnessConfigureWatcher(budgetChanged, ThreatAt(50f), budgetHero,
            true, true, 2f, 5f, 5f);
        plugin.DropBudgetOnSecondAdmission = true;
        plugin.HarnessTryPromoteWatcher();
        Check(!plugin.HarnessHunterIsActive && budgetChanged.IsPassive
            && !budgetLocation.HasBeenDiscarded && !budgetNpc.HasBeenDiscarded
            && !plugin.HarnessPendingPlan && plugin.HandledHunterEvents == 0,
            "the activation callback rejects a budget change without transferring or spending the watcher");
    }

    private static ThreatState ThreatAt(float value)
    {
        ThreatState state = new ThreatState();
        state.Advance(new ThreatFrame
        {
            IsValidWyrdNight = true,
            IsOutdoor = true,
            CanAdvanceActiveTime = true,
            NightProgress = 1f,
            ActiveSeconds = 0f,
            PassiveGainMultiplier = 1f
        }, new ThreatTuning
        {
            LoadReconstructionAtDawn = value,
            GraceSeconds = 0f
        });
        return state;
    }

    private static void ConfigureDeliberatePursuit(
        AmbientStalkerRuntime watcher,
        Hero hero,
        Awaken.TG.Main.Locations.Location location)
    {
        location.Coords = new Vector3(0f, 0f, 20f);
        hero.Coords = new Vector3(0f, 0f, 3f);
        hero.VHeroController.LookDirection = Vector3.forward;
        WritePrivate(watcher, "_approachStartDistance", 20f);
        WritePrivate(watcher, "_approachStartHeroPosition", Vector3.zero);
        WritePrivate(watcher, "_approachSampleSeconds", 0.75f);
        WritePrivate(watcher, "_currentThreat", 0f);
    }

    private static void AdvancePassiveMovement(
        AmbientStalkerRuntime watcher,
        Hero hero,
        float distance)
    {
        MethodInfo method = typeof(AmbientStalkerRuntime).GetMethod(
            "AdvancePassiveMovement",
            BindingFlags.Instance | BindingFlags.NonPublic);
        method.Invoke(watcher, new object[] { 0.01f, hero, distance });
    }

    private static T ReadPrivate<T>(object instance, string fieldName)
    {
        FieldInfo field = instance.GetType().GetField(
            fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        return (T)field.GetValue(instance);
    }

    private static void WritePrivate(object instance, string fieldName, object value)
    {
        FieldInfo field = instance.GetType().GetField(
            fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
        field.SetValue(instance, value);
    }

    private static bool Approximately(float left, float right)
    {
        return Math.Abs(left - right) < 0.001f;
    }

    private static void LocationAndNpc(
        out AmbientStalkerRuntime watcher,
        out Hero hero)
    {
        World.Services = new ServiceBag();
        World.Services.Put(new WyrdnessService());
        hero = new Hero
        {
            Coords = new Vector3(0f, 0f, 0f),
            VHeroController = new VHeroController
            {
                MainCamera = new Camera()
            }
        };
        Hero.Current = hero;
        watcher = new AmbientStalkerRuntime(
            new ManualLogSource(),
            17,
            new EncounterDepartureRuntime(new ManualLogSource()));
        AmbientStalkerProfile profile = new AmbientStalkerProfile(
            "watcher-fixture",
            "843643575fa01ba4292e60afb9291fea",
            "Spec_EnemyMonster_T1_Wyrdspirit",
            "Watcher fixture",
            HunterFamily.Wyrdspirit,
            HuntRegion.Unknown,
            1,
            1f,
            AmbientStalkerBand.Ordinary,
            true);
        AmbientStalkerSelection selection = new AmbientStalkerSelection(
            profile,
            50f,
            string.Empty,
            string.Empty,
            string.Empty);
        string reason;
        Check(watcher.TryStart(hero, selection, 25f, 30f, out reason),
            "ambient runtime starts an exact native-shaped watcher: " + reason);
    }

    private static void Check(bool condition, string description)
    {
        _checks++;
        if (!condition)
            throw new InvalidOperationException("Contract failed: " + description);
    }
}
