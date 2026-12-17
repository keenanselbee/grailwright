using System;
using Awaken.TG.Assets;
using Awaken.TG.Graphics.Scene;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.General.Configs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items.Attachments;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Actions;
using Awaken.TG.Main.Locations.Attachments.Elements;
using Awaken.TG.Main.Scenes;
using Awaken.TG.Main.Timing;
using Awaken.TG.MVC;
using EyesInTheDark;
using Pathfinding;
using UnityEngine;

internal static class Program
{
    private const string IndoorGuid = "63861924a328e6e41a6013202c91de87";
    private const string IndoorName = "ArchspireInterior";
    private const string OutdoorGuid = "ef5ed804b2393314cad3ee1703f610e7";
    private const string OutdoorName = "CampaignMap_Cuanacht";
    private const string PortableCampItemGuid = "7ac0674f2987ae84ba88b5895d7fc11a";
    private const long StartMinute = 100;
    private static int _checks;

    private sealed class Fixture
    {
        internal EyesInTheDarkPlugin Plugin;
        internal Hero Hero;
        internal NpcElement Npc;
        internal SceneService Scenes;
        internal SceneReference Indoor;
        internal SceneReference Outdoor;
        internal AstarPath Path;
    }

    private sealed class SpecialPortalOverride : IPortalOverride
    {
    }

    private static void Main()
    {
        QueryAndFinalizerContracts();
        LiveWakeCancellationContracts();
        WaitAndEnemyEligibilityContracts();
        PrepareShelterRestContracts();
        PlacementAndDoorContracts();
        PatchInstallationContract();
        Console.WriteLine("Shelter runtime executable contracts passed: " + _checks + " checks.");
    }

    private static void QueryAndFinalizerContracts()
    {
        Fixture fixture = CreateFixture();
        fixture.Plugin.HarnessSetWake(fixture.Hero, fixture.Npc, IndoorGuid, StartMinute, 1.5f, false, true);
        float skipHours = 8f;
        fixture.Plugin.HarnessBeforeInterruption(ref skipHours);
        Check(Near(skipHours, 1.5f), "custom interruption caps the native query horizon");

        float nativeDeadline = 0.5f;
        bool nativeInterrupted = true;
        fixture.Plugin.HarnessAfterInterruption(ref nativeDeadline, ref nativeInterrupted);
        Check(nativeInterrupted && Near(nativeDeadline, 0.5f) && !fixture.Plugin.HarnessWakeCommitted,
            "native interruption wins without committing the custom wake");
        fixture.Plugin.HarnessFinishRest(null);
        Check(!fixture.Plugin.HarnessWakeExists,
            "uncommitted wake is cleared when the native rest finalizer completes");

        fixture = CreateFixture();
        fixture.Plugin.HarnessSetWake(fixture.Hero, fixture.Npc, IndoorGuid, StartMinute, 1.25f, false, true);
        skipHours = 8f;
        fixture.Plugin.HarnessBeforeInterruption(ref skipHours);
        nativeDeadline = 0f;
        nativeInterrupted = false;
        fixture.Plugin.HarnessAfterInterruption(ref nativeDeadline, ref nativeInterrupted);
        Check(nativeInterrupted && Near(nativeDeadline, 1.25f) && fixture.Plugin.HarnessWakeCommitted,
            "absence of a native interruption commits the capped custom deadline");
        fixture.Plugin.HarnessFinishRest(null);
        Check(fixture.Plugin.HarnessWakeExists && fixture.Plugin.HarnessWakeCommitted,
            "committed wake survives a successful rest finalizer");
        fixture.Plugin.HarnessFinishRest(new InvalidOperationException("native rest failed"));
        Check(!fixture.Plugin.HarnessWakeExists,
            "failed rest finalizer clears a committed wake");

        fixture = CreateFixture();
        fixture.Plugin.HarnessSetWake(fixture.Hero, fixture.Npc, IndoorGuid, StartMinute, 1f, false, true);
        fixture.Plugin.HarnessFinishRest(null);
        Check(!fixture.Plugin.HarnessWakeExists,
            "successful finalizer also clears an uncommitted wake");
    }

    private static void LiveWakeCancellationContracts()
    {
        Fixture fixture = CreateCommittedFixture();
        fixture.Plugin.HarnessSetFeatureEnabled(false);
        fixture.Plugin.HarnessTickShelterRest();
        Check(!fixture.Plugin.HarnessWakeExists, "feature disable cancels a queued wake");

        fixture = CreateCommittedFixture();
        fixture.Hero.IsAlive = false;
        fixture.Plugin.HarnessTickShelterRest();
        Check(!fixture.Plugin.HarnessWakeExists, "hero death cancels a queued wake");

        fixture = CreateCommittedFixture();
        Hero.Current = new Hero { Coords = fixture.Hero.Coords };
        fixture.Plugin.HarnessTickShelterRest();
        Check(!fixture.Plugin.HarnessWakeExists, "hero replacement cancels a queued wake");

        fixture = CreateCommittedFixture();
        fixture.Scenes.ActiveSceneRef = fixture.Outdoor;
        fixture.Plugin.HarnessTickShelterRest();
        Check(!fixture.Plugin.HarnessWakeExists, "scene transfer cancels a queued wake");

        fixture = CreateCommittedFixture();
        fixture.Plugin.HarnessContext.Observation.IsLoading = true;
        fixture.Plugin.HarnessTickShelterRest();
        Check(!fixture.Plugin.HarnessWakeExists, "loading cancels a queued wake");
    }

    private static void WaitAndEnemyEligibilityContracts()
    {
        Fixture fixture = CreateCommittedFixture();
        Time.timeScale = 0f;
        fixture.Plugin.HarnessTickShelterRest();
        Check(fixture.Plugin.HarnessWakeExists && Near(fixture.Plugin.HarnessWakeStableSeconds, 0f),
            "paused time waits without advancing or cancelling the wake");
        Time.timeScale = 1f;

        fixture = CreateCommittedFixture();
        fixture.Plugin.HarnessContext.Observation.IsTransitioning = true;
        fixture.Plugin.HarnessTickShelterRest();
        Check(fixture.Plugin.HarnessWakeExists && Near(fixture.Plugin.HarnessWakeStableSeconds, 0f),
            "scene transition waits without advancing or cancelling the wake");

        fixture = CreateCommittedFixture();
        World.Fireplace = new Awaken.TG.MVC.UI.Universal.FireplaceUI();
        fixture.Plugin.HarnessTickShelterRest();
        Check(fixture.Plugin.HarnessWakeExists && Near(fixture.Plugin.HarnessWakeStableSeconds, 0f),
            "fireplace UI waits before the wake can engage");

        fixture = CreateCommittedFixture();
        World.Blocker = new MapInteractabilityBlocker();
        fixture.Plugin.HarnessTickShelterRest();
        Check(fixture.Plugin.HarnessWakeExists && Near(fixture.Plugin.HarnessWakeStableSeconds, 0f),
            "interactability blocker waits before the wake can engage");

        fixture = CreateCommittedFixture();
        SetCurrentMinute(fixture, StartMinute + 59);
        fixture.Plugin.HarnessTickShelterRest();
        Check(fixture.Plugin.HarnessWakeExists && Near(fixture.Plugin.HarnessWakeStableSeconds, 0f)
            && fixture.Npc.NpcAI.EnterCombatCalls == 0,
            "partial rest clock waits until the selected wake deadline");
        SetCurrentMinute(fixture, StartMinute + 60);
        AdvanceWake(fixture);
        Check(!fixture.Plugin.HarnessWakeExists && fixture.Npc.NpcAI.EnterCombatCalls == 1,
            "the selected wake engages after its full promised duration");

        AssertEnemyCancels(delegate(NpcElement npc) { npc.IsAlive = false; },
            "dead original enemy cancels the wake");
        AssertEnemyCancels(delegate(NpcElement npc) { npc.Hostile = false; },
            "friendly original enemy cancels the wake");
        AssertEnemyCancels(delegate(NpcElement npc) { npc.IsUnique = true; },
            "unique original enemy cancels the wake");

        fixture = CreateCommittedFixture();
        ((TestGraph)fixture.Path.data.graphs[0]).Blocked = true;
        AdvanceWake(fixture);
        Check(!fixture.Plugin.HarnessWakeExists && fixture.Npc.NpcAI.EnterCombatCalls == 0,
            "a closed or unreachable route cancels without entering combat");

        fixture = CreateCommittedFixture();
        fixture.Npc.NpcPresence = null;
        AdvanceWake(fixture);
        Check(!fixture.Plugin.HarnessWakeExists && fixture.Npc.NpcAI.EnterCombatCalls == 1,
            "an ordinary spawned NPC without a presence remains eligible");

        fixture = CreateCommittedFixture();
        fixture.Npc.NpcPresence.Available = false;
        AdvanceWake(fixture);
        Check(!fixture.Plugin.HarnessWakeExists && fixture.Npc.NpcAI.EnterCombatCalls == 0,
            "an unavailable presence excludes its NPC from a wake");

        fixture = CreateCommittedFixture();
        NpcElement original = fixture.Npc;
        AdvanceWake(fixture);
        Check(!fixture.Plugin.HarnessWakeExists
            && original.NpcAI.EnterCombatCalls == 1
            && original.NpcAI.LastTarget == fixture.Hero
            && !original.NpcAI.LastForce
            && World.Npcs.Count == 1,
            "the selected existing inhabitant enters combat once without force or spawning");
    }

    private static void PrepareShelterRestContracts()
    {
        Fixture fixture = CreateFixture();
        World.Npcs.Clear();
        NpcElement selected = new NpcElement { Coords = new Vector3(1f, 0f, 0f) };
        World.Npcs.Add(selected);
        World.Npcs.Add(new NpcElement { Coords = new Vector3(2f, 0f, 0f) });
        World.Npcs.Add(new NpcElement { Coords = new Vector3(3f, 0f, 0f) });
        World.Npcs.Add(new NpcElement { Coords = new Vector3(4f, 0f, 0f) });
        World.Npcs.Add(new NpcElement { Coords = new Vector3(5f, 0f, 0f) });
        fixture.Plugin.HarnessPrepareShelterRest(new Awaken.TG.Main.Heroes.Resting.RestPopupUI
        {
            HourValueChange = 2
        });
        Check(fixture.Plugin.HarnessWakeExists
            && fixture.Plugin.HarnessWakeEnemy == selected
            && fixture.Plugin.HarnessWakeHours > 0f
            && fixture.Plugin.HarnessWakeHours <= 2f
            && fixture.Plugin.Diagnostics[fixture.Plugin.Diagnostics.Count - 1].Contains(
                "eligible nearby enemies=4"),
            "planning scans existing actors, caps contributors, and selects the closest reachable enemy");

        fixture = CreateFixture();
        World.Npcs.Clear();
        fixture.Plugin.HarnessPrepareShelterRest(new Awaken.TG.Main.Heroes.Resting.RestPopupUI
        {
            HourValueChange = 2
        });
        Check(!fixture.Plugin.HarnessWakeExists,
            "planning creates no wake when the indoor scene has no eligible actors");

        fixture = CreateFixture();
        fixture.Npc.IsUnique = true;
        fixture.Plugin.HarnessPrepareShelterRest(new Awaken.TG.Main.Heroes.Resting.RestPopupUI
        {
            HourValueChange = 2
        });
        Check(!fixture.Plugin.HarnessWakeExists,
            "planning excludes unique actors");

        fixture = CreateFixture();
        fixture.Npc.StoryOnDeath = new object();
        fixture.Plugin.HarnessPrepareShelterRest(new Awaken.TG.Main.Heroes.Resting.RestPopupUI
        {
            HourValueChange = 2
        });
        Check(!fixture.Plugin.HarnessWakeExists,
            "planning excludes story-on-death actors");

        fixture = CreateFixture();
        fixture.Npc.NpcAI.Visibility = VisibleState.Covered;
        fixture.Plugin.HarnessPrepareShelterRest(new Awaken.TG.Main.Heroes.Resting.RestPopupUI
        {
            HourValueChange = 2
        });
        Check(!fixture.Plugin.HarnessWakeExists,
            "planning requires direct physical sight before scheduling a wake");
    }

    private static void PlacementAndDoorContracts()
    {
        Fixture fixture = CreateFixture();
        bool allowed = false;
        fixture.Plugin.HarnessPlacement(PortableCampPlacement(fixture.Hero, PortableCampItemGuid), ref allowed);
        Check(allowed, "exact portable camp item is allowed in an exact reviewed indoor scene");

        allowed = false;
        fixture.Plugin.HarnessPlacement(PortableCampPlacement(fixture.Hero, "different-item"), ref allowed);
        Check(!allowed, "other items keep native indoor placement restrictions");

        fixture.Scenes.ActiveSceneRef = fixture.Outdoor;
        allowed = false;
        fixture.Plugin.HarnessPlacement(PortableCampPlacement(fixture.Hero, PortableCampItemGuid), ref allowed);
        Check(!allowed, "portable camp does not gain the indoor override outdoors");

        fixture.Scenes.ActiveSceneRef = new SceneReference("unknown");
        allowed = false;
        fixture.Plugin.HarnessPlacement(PortableCampPlacement(fixture.Hero, PortableCampItemGuid), ref allowed);
        Check(!allowed, "portable camp does not gain the indoor override in an unknown scene");

        fixture = CreateFixture();
        bool disabledInCombat = true;
        fixture.Plugin.HarnessCombatDoor(DoorTo(fixture.Outdoor), ref disabledInCombat);
        Check(!disabledInCombat, "ordinary reviewed outgoing indoor-to-outdoor door is usable in combat");

        disabledInCombat = true;
        TravelAction incomingOnly = DoorTo(fixture.Outdoor);
        incomingOnly.ParentModel.IsFrom = false;
        incomingOnly.ParentModel.IsTo = true;
        fixture.Plugin.HarnessCombatDoor(incomingOnly, ref disabledInCombat);
        Check(disabledInCombat, "incoming-only portal retains native combat restriction");

        disabledInCombat = true;
        fixture.Plugin.HarnessCombatDoor(DoorTo(fixture.Indoor), ref disabledInCombat);
        Check(disabledInCombat, "same-class indoor door retains native combat restriction");

        disabledInCombat = true;
        fixture.Plugin.HarnessCombatDoor(DoorTo(new SceneReference("unknown")), ref disabledInCombat);
        Check(disabledInCombat, "unknown door target retains native combat restriction");

        disabledInCombat = true;
        TravelAction special = DoorTo(fixture.Outdoor);
        special.ParentModel.AddOverride(new SpecialPortalOverride());
        fixture.Plugin.HarnessCombatDoor(special, ref disabledInCombat);
        Check(disabledInCombat, "story portal override retains native combat restriction");

        fixture.Scenes.ActiveSceneRef = fixture.Outdoor;
        disabledInCombat = true;
        fixture.Plugin.HarnessCombatDoor(DoorTo(fixture.Indoor), ref disabledInCombat);
        Check(!disabledInCombat, "ordinary reviewed outdoor-to-indoor door is usable in combat");
    }

    private static void AssertEnemyCancels(Action<NpcElement> configure, string description)
    {
        Fixture fixture = CreateCommittedFixture();
        configure(fixture.Npc);
        AdvanceWake(fixture);
        Check(!fixture.Plugin.HarnessWakeExists && fixture.Npc.NpcAI.EnterCombatCalls == 0, description);
    }

    private static void AdvanceWake(Fixture fixture)
    {
        SetCurrentMinute(fixture, StartMinute + 60);
        fixture.Path.ResetCalls();
        fixture.Plugin.HarnessTickShelterRest();
        fixture.Path.ResetCalls();
        fixture.Plugin.HarnessTickShelterRest();
    }

    private static void SetCurrentMinute(Fixture fixture, long minute)
    {
        World.Time.WeatherTime.Date = new DateTime(minute * TimeSpan.TicksPerMinute);
    }

    private static ItemPlaceLocation PortableCampPlacement(Hero owner, string itemGuid)
    {
        return new ItemPlaceLocation
        {
            ParentModel = new Item
            {
                Owner = owner,
                Template = new ItemTemplate { GUID = itemGuid }
            }
        };
    }

    private static TravelAction DoorTo(SceneReference target)
    {
        Portal portal = new Portal();
        portal.SetTarget(target);
        return new TravelAction { ParentModel = portal };
    }

    private static Fixture CreateCommittedFixture()
    {
        Fixture fixture = CreateFixture();
        fixture.Plugin.HarnessSetWake(fixture.Hero, fixture.Npc, IndoorGuid, StartMinute, 1f, true, false);
        return fixture;
    }

    private static Fixture CreateFixture()
    {
        World.Reset();
        Time.timeScale = 1f;
        Time.unscaledDeltaTime = 0.2f;
        Grailwright.Shared.BorrowedHeroContext.IsActive = false;

        SceneReference indoor = new SceneReference("indoor");
        SceneReference outdoor = new SceneReference("outdoor");
        CommonReferences.Get = new CommonReferences();
        CommonReferences.Get.SceneConfigs.Set(indoor, new SceneConfig
        {
            GUID = IndoorGuid,
            sceneName = IndoorName,
            openWorld = false,
            allowWyrdNight = false,
            additive = false,
            prologue = false
        });
        CommonReferences.Get.SceneConfigs.Set(outdoor, new SceneConfig
        {
            GUID = OutdoorGuid,
            sceneName = OutdoorName,
            openWorld = true,
            allowWyrdNight = true,
            additive = false,
            prologue = false
        });
        SceneService scenes = new SceneService { ActiveSceneRef = indoor };
        World.Services.Set(scenes);
        World.Time = new GameRealTime
        {
            WeatherTime = new WeatherTime
            {
                Date = new DateTime((StartMinute + 1) * TimeSpan.TicksPerMinute)
            }
        };

        Hero hero = new Hero { Coords = new Vector3(0f, 0f, 0f) };
        Hero.Current = hero;
        NpcElement npc = new NpcElement { Coords = new Vector3(2f, 0f, 0f) };
        World.Npcs.Add(npc);
        AstarPath.active = new AstarPath
        {
            data = new AstarData { graphs = new object[] { new TestGraph() } }
        };

        EyesInTheDarkPlugin plugin = new EyesInTheDarkPlugin();
        plugin.HarnessInitialize();
        return new Fixture
        {
            Plugin = plugin,
            Hero = hero,
            Npc = npc,
            Scenes = scenes,
            Indoor = indoor,
            Outdoor = outdoor,
            Path = AstarPath.active
        };
    }

    private static void PatchInstallationContract()
    {
        Fixture fixture = CreateFixture();
        fixture.Plugin.HarnessPatchShelter();
        Check(fixture.Plugin.HarnessShelterReady,
            "real Harmony installs shelter hooks against the native-shaped target methods: "
            + string.Join(" | ", fixture.Plugin.Logger.Errors.ToArray()));
    }

    private static bool Near(float actual, float expected)
    {
        return Math.Abs(actual - expected) < 0.001f;
    }

    private static void Check(bool condition, string description)
    {
        _checks++;
        if (!condition)
            throw new InvalidOperationException("Contract failed: " + description);
    }
}
