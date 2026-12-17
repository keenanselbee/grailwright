using System;
using System.Collections.Generic;
using System.IO;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Elements;
using Awaken.TG.Main.AI.Combat.Behaviours.MagicBehaviours;
using Awaken.TG.Main.AI.Grid;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Locations;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace EyesInTheDark
{
    internal static class Program
    {
        private static int Main()
        {
            try
            {
                TransientEncounterRuntime.Patch(new Harmony("eitd.encounter.fixture"));
                SoulAndService.TransientServantSaveRuntime.Patch(new Harmony("sas.save.fixture"));
                SoulAndService.EyesEncounterCompatibility.Patch(new Harmony("sas.eyes.fixture"));
                SaveAndDiscard();
                Ownership();
                Departure();
                FailedEngagementDeparture();
                Guards();
                BorrowedHeroLifecycle();
                EncounterInterop();
                Compatibility();
                SourceIntegrationAssertions();
                Console.WriteLine("Encounter runtime executable regressions passed.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        private static Location Location(string id)
        {
            return new Location
            {
                ID = id
            };
        }

        private static Item Item(string id, object owner)
        {
            return new Item
            {
                ID = id,
                Owner = owner
            };
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }

        private static void SaveAndDiscard()
        {
            Location root = Location("root"), child = Location("child"), grandchild = Location("grandchild");
            TransientEncounterRuntime.Mark(root);
            TransientEncounterRuntime.MarkDependent(child, root);
            TransientEncounterRuntime.MarkDependent(grandchild, child);
            Item item = Item("item", root);
            Element nested = new Element
            {
                ID = "nested",
                GenericParentModel = item
            };
            nested.PrepareForSaving();
            item.PrepareForSaving();
            root.PrepareForSaving();
            child.PrepareForSaving();
            Check(!nested.IsBeingSaved && !item.IsBeingSaved && !root.IsBeingSaved && !child.IsBeingSaved, "owned roots/items/nested elements must be excluded in child-first ordering");
            Location servant = Location("servant");
            SoulAndService.TransientServantSaveRuntime.Mark(servant);
            Item servantItem = Item("servant-item", servant);
            servantItem.PrepareForSaving();
            Check(!servantItem.IsBeingSaved, "SAS and EITD save postfixes must coexist");
            Location ordinary = Location("ordinary");
            ordinary.MarkedNotSaved = true;
            Item unrelated = Item("unrelated", ordinary);
            unrelated.PrepareForSaving();
            Check(unrelated.IsBeingSaved, "ordinary unsaved owner must remain admitted");
            Item nativeRejected = Item("native", Location("nativeowner"));
            nativeRejected.NativeSaveAllowed = false;
            nativeRejected.PrepareForSaving();
            Check(!nativeRejected.IsBeingSaved, "native rejection must remain rejected");
            item.Owner = new Model
            {
                ID = "player"
            };
            item.PrepareForSaving();
            Check(item.IsBeingSaved, "transferred item must be saved");
            SummonAllyBehaviour behaviour = new SummonAllyBehaviour
            {
                ParentModel = new Parent
                {
                    NpcElement = Npc(root)
                }
            };
            Location spawned = Location("spawned");
            behaviour.InitializeAlly(spawned);
            Check(TransientEncounterRuntime.IsOwned(spawned), "native summon prefix must mark exact child");
            TransientEncounterRuntime.Discard(root);
            Check(root.HasBeenDiscarded && child.HasBeenDiscarded && grandchild.HasBeenDiscarded && spawned.HasBeenDiscarded, "discard must recurse owned descendants");
            Location failureRoot = Location("failure-root");
            Location branch = Location("failure-branch");
            Location nestedGrandchild = Location("nested-grandchild");
            Location sibling = Location("second-failure");
            TransientEncounterRuntime.Mark(failureRoot);
            TransientEncounterRuntime.MarkDependent(branch, failureRoot);
            TransientEncounterRuntime.MarkDependent(nestedGrandchild, branch);
            TransientEncounterRuntime.MarkDependent(sibling, failureRoot);
            nestedGrandchild.ThrowOnDiscard = true;
            nestedGrandchild.DiscardFailureMessage = "first nested failure";
            sibling.ThrowOnDiscard = true;
            sibling.DiscardFailureMessage = "second sibling failure";
            InvalidOperationException outer = null;
            try
            {
                TransientEncounterRuntime.Discard(failureRoot);
                throw new InvalidOperationException("discard failure must surface");
            }
            catch (InvalidOperationException error) when (error.Message.StartsWith("An Eyes-owned actor"))
            {
                outer = error;
            }

            Check(outer != null && outer.InnerException != null
                && outer.InnerException.Message == "first nested failure",
                "one outer failure must retain the original nested exception");
            Check(branch.HasBeenDiscarded && sibling.DiscardAttempts == 1
                && failureRoot.HasBeenDiscarded && nestedGrandchild.DiscardAttempts == 1,
                "nested and second failures must not stop attempts for remaining actors");
            Location alreadyDiscardedRoot = Location("already-discarded-root");
            Location survivingChild = Location("surviving-child");
            TransientEncounterRuntime.Mark(alreadyDiscardedRoot);
            TransientEncounterRuntime.MarkDependent(survivingChild, alreadyDiscardedRoot);
            alreadyDiscardedRoot.HasBeenDiscarded = true;
            TransientEncounterRuntime.Discard(alreadyDiscardedRoot);
            Check(survivingChild.HasBeenDiscarded, "registered descendants must be visited when native parent is already discarded");
        }

        private static NpcElement Npc(Location location)
        {
            NpcElement npc = new NpcElement();
            location.AddElement(npc);
            return npc;
        }

        private sealed class OtherCharacter : Awaken.TG.Main.Character.ICharacter
        {
        }

        private static Hero DepartureHero()
        {
            return new Hero
            {
                Coords = new UnityEngine.Vector3(0f, 0f, 0f),
                VHeroController = new VHeroController
                {
                    MainCamera = new UnityEngine.Camera()
                }
            };
        }

        private static Location DepartureLocation(string id, float x = 30f,
            bool withView = true, bool withRenderer = true, bool visible = false)
        {
            Location location = Location(id);
            location.Coords = new UnityEngine.Vector3(x, 0f, 0f);
            if (withView)
            {
                location.MainView = new UnityEngine.GameObject();
                if (withRenderer)
                {
                    location.MainView.transform.Renderers = new[]
                    {
                        new UnityEngine.Renderer
                        {
                            bounds = new UnityEngine.Bounds { Visible = visible }
                        }
                    };
                }
            }
            Npc(location);
            return location;
        }

        private static Location OwnedDepartureLocation(string id, float x = 30f,
            bool withView = true, bool withRenderer = true, bool visible = false)
        {
            Location location = DepartureLocation(id, x, withView, withRenderer, visible);
            TransientEncounterRuntime.Mark(location);
            return location;
        }

        private static void FailedEngagementDeparture()
        {
            Hero hero = DepartureHero();
            Location root = OwnedDepartureLocation("failed-engagement");
            Location child = DepartureLocation("failed-engagement-child", 24f);
            TransientEncounterRuntime.MarkDependent(child, root);
            EncounterDepartureRuntime runtime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            runtime.Track(root);
            Check(!runtime.TryCompleteSafeDeparture(root, hero) && runtime.IsBusy,
                "failed engagement cannot remove a nearby descendant");
            child.Coords = new UnityEngine.Vector3(30f, 0f, 0f);
            NpcElement childNpc = child.TryGetElement<NpcElement>();
            childNpc.NpcAI.InCombat = true;
            childNpc.NpcAI.Target = hero;
            Check(!runtime.TryCompleteSafeDeparture(root, hero) && !root.HasBeenDiscarded,
                "failed engagement cannot remove a fighting descendant");
            childNpc.NpcAI.InCombat = false;
            childNpc.NpcAI.Target = null;
            child.MainView.transform.Renderers[0].bounds = new UnityEngine.Bounds { Visible = true };
            hero.VHeroController.MainCamera.SeesRenderers = true;
            Check(!runtime.TryCompleteSafeDeparture(root, hero) && runtime.IsBusy,
                "failed engagement rechecks visibility before cleanup");
            hero.VHeroController.MainCamera.SeesRenderers = false;
            child.ThrowOnDiscard = true;
            Check(!runtime.TryCompleteSafeDeparture(root, hero) && runtime.IsBusy
                && !child.HasBeenDiscarded,
                "failed engagement cleanup retains ownership after a discard failure");
            child.ThrowOnDiscard = false;
            runtime.Tick(hero, 10f);
            Check(!runtime.IsBusy && child.HasBeenDiscarded,
                "failed engagement cleanup can retry through normal departure tracking");

            Location safe = OwnedDepartureLocation("safe-failed-engagement");
            runtime.Track(safe);
            Location unrelated = OwnedDepartureLocation("other-departure");
            runtime.Track(unrelated);
            Check(runtime.TryCompleteSafeDeparture(safe, hero) && safe.HasBeenDiscarded
                && !unrelated.HasBeenDiscarded && runtime.IsBusy,
                "completed failed-engagement wait removes only its exact actor tree");
            runtime.Tick(hero, 9f);
            Check(!unrelated.HasBeenDiscarded,
                "failed-engagement cleanup must not advance another departure's clock");
            runtime.Cancel();
        }

        private static void Departure()
        {
            Hero hero = DepartureHero();
            EncounterDepartureRuntime ignored = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            Location native = DepartureLocation("native-departure");
            Location unowned = DepartureLocation("unowned-departure");
            unowned.MarkedNotSaved = true;
            ignored.Track(native);
            ignored.Track(unowned);
            ignored.Tick(hero, 10f);
            Check(!ignored.IsBusy && !native.HasBeenDiscarded && !unowned.HasBeenDiscarded,
                "departure tracking must reject native and unowned locations");

            Awaken.TG.Main.Character.ICharacter[] targets =
            {
                hero,
                new NpcElement(),
                new NpcElement(),
                new OtherCharacter()
            };
            string[] targetNames = { "hero", "summon", "guard", "other" };
            for (int index = 0; index < targets.Length; index++)
            {
                EncounterDepartureRuntime combatRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
                Location combat = OwnedDepartureLocation("combat-" + targetNames[index]);
                NpcElement combatNpc = combat.TryGetElement<NpcElement>();
                combatNpc.NpcAI.InCombat = true;
                combatNpc.NpcAI.Target = targets[index];
                combatRuntime.Track(combat);
                combatRuntime.Tick(hero, 10f);
                Check(combatRuntime.IsBusy && !combat.HasBeenDiscarded,
                    "active native combat against " + targetNames[index] + " must retain the encounter");
                combatNpc.NpcAI.InCombat = false;
                combatRuntime.Tick(hero, 10f);
                Check(!combat.HasBeenDiscarded,
                    "an existing native target must retain ownership even before its combat flag updates");
                combatRuntime.Cancel();
            }

            Location visible = OwnedDepartureLocation("visible-departure", visible: true);
            EncounterDepartureRuntime visibleRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            visibleRuntime.Track(visible);
            hero.VHeroController.MainCamera.SeesRenderers = true;
            visibleRuntime.Tick(hero, 10f);
            Check(visibleRuntime.IsBusy && !visible.HasBeenDiscarded,
                "a visible owned actor must retain the encounter");
            hero.VHeroController.MainCamera.SeesRenderers = false;
            visibleRuntime.Cancel();

            Location noCamera = OwnedDepartureLocation("no-camera-departure");
            EncounterDepartureRuntime noCameraRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            noCameraRuntime.Track(noCamera);
            hero.VHeroController.MainCamera = null;
            noCameraRuntime.Tick(hero, 10f);
            Check(noCameraRuntime.IsBusy && !noCamera.HasBeenDiscarded,
                "missing native camera must retain the encounter");
            hero.VHeroController.MainCamera = new UnityEngine.Camera();
            noCameraRuntime.Cancel();

            Location noView = OwnedDepartureLocation("no-view-departure", withView: false);
            Location noRenderers = OwnedDepartureLocation("no-renderers-departure", withRenderer: false);
            Location nullRenderer = OwnedDepartureLocation("null-renderer-departure");
            nullRenderer.MainView.transform.Renderers = new UnityEngine.Renderer[] { null };
            EncounterDepartureRuntime incompleteViewRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            incompleteViewRuntime.Track(noView);
            incompleteViewRuntime.Track(noRenderers);
            incompleteViewRuntime.Track(nullRenderer);
            incompleteViewRuntime.Tick(hero, 10f);
            Check(incompleteViewRuntime.IsBusy && !noView.HasBeenDiscarded && !noRenderers.HasBeenDiscarded
                && !nullRenderer.HasBeenDiscarded,
                "missing native view or renderer bounds must retain the encounter");
            incompleteViewRuntime.Cancel();

            Location near = OwnedDepartureLocation("near-departure", 24.99f);
            EncounterDepartureRuntime nearRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            nearRuntime.Track(near);
            nearRuntime.Tick(hero, 10f);
            Check(nearRuntime.IsBusy && !near.HasBeenDiscarded,
                "an owned actor inside the departure distance must remain");
            nearRuntime.Cancel();

            Location timed = OwnedDepartureLocation("timed-departure");
            Location timedChild = DepartureLocation("timed-departure-child");
            TransientEncounterRuntime.MarkDependent(timedChild, timed);
            EncounterDepartureRuntime timedRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            timedRuntime.Track(timed);
            timedRuntime.Tick(hero, 9.9f);
            Check(!timed.HasBeenDiscarded && !timedChild.HasBeenDiscarded,
                "departure must require a continuous ten active seconds");
            timedRuntime.Tick(hero, 0.1f);
            Check(!timedRuntime.IsBusy && timed.HasBeenDiscarded && timedChild.HasBeenDiscarded,
                "distant off-camera disengaged living actors must depart at ten active seconds");

            Location interrupted = OwnedDepartureLocation("interrupted-departure");
            EncounterDepartureRuntime interruptedRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            interruptedRuntime.Track(interrupted);
            interruptedRuntime.Tick(hero, 9f);
            interrupted.Coords = new UnityEngine.Vector3(1f, 0f, 0f);
            interruptedRuntime.Tick(hero, 1f);
            interrupted.Coords = new UnityEngine.Vector3(30f, 0f, 0f);
            interruptedRuntime.Tick(hero, 9.9f);
            Check(!interrupted.HasBeenDiscarded,
                "an unsafe interval must reset the continuous departure clock");
            interruptedRuntime.Tick(hero, 0.1f);
            Check(interrupted.HasBeenDiscarded,
                "departure must resume only after a new ten-second safe interval");

            Location paused = OwnedDepartureLocation("paused-departure");
            EncounterDepartureRuntime pausedRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            pausedRuntime.Track(paused);
            pausedRuntime.Tick(hero, 0f);
            pausedRuntime.Tick(hero, 9.9f);
            Check(!paused.HasBeenDiscarded,
                "paused zero-time ticks must not advance departure");
            pausedRuntime.Tick(hero, 0.1f);
            Check(paused.HasBeenDiscarded, "active time after a pause must still require ten seconds");

            Location corpse = OwnedDepartureLocation("corpse-root");
            corpse.TryGetElement<NpcElement>().IsAlive = false;
            Location livingDescendant = DepartureLocation("corpse-live-child");
            TransientEncounterRuntime.MarkDependent(livingDescendant, corpse);
            EncounterDepartureRuntime corpseRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            corpseRuntime.Track(corpse);
            corpseRuntime.Tick(hero, 10f);
            Check(!corpse.HasBeenDiscarded && livingDescendant.HasBeenDiscarded && !corpseRuntime.IsBusy,
                "dead roots must retain their corpse while live owned descendants remain monitored and depart");

            Location protectedRoot = OwnedDepartureLocation("protected-tree-root");
            Location fightingChild = DepartureLocation("protected-tree-fighting-child");
            TransientEncounterRuntime.MarkDependent(fightingChild, protectedRoot);
            Location visibleRoot = OwnedDepartureLocation("visible-tree-root");
            Location visibleChild = DepartureLocation("visible-tree-child", visible: true);
            TransientEncounterRuntime.MarkDependent(visibleChild, visibleRoot);
            fightingChild.TryGetElement<NpcElement>().NpcAI.InCombat = true;
            fightingChild.TryGetElement<NpcElement>().NpcAI.Target = hero;
            EncounterDepartureRuntime protectedRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            protectedRuntime.Track(protectedRoot);
            protectedRuntime.Track(visibleRoot);
            hero.VHeroController.MainCamera.SeesRenderers = true;
            protectedRuntime.Tick(hero, 10f);
            Check(protectedRuntime.IsBusy && !protectedRoot.HasBeenDiscarded && !visibleRoot.HasBeenDiscarded,
                "a fighting or visible owned descendant must protect its entire tree");
            fightingChild.TryGetElement<NpcElement>().NpcAI.InCombat = false;
            fightingChild.TryGetElement<NpcElement>().NpcAI.Target = null;
            hero.VHeroController.MainCamera.SeesRenderers = false;
            protectedRuntime.Tick(hero, 10f);
            Check(!protectedRuntime.IsBusy && protectedRoot.HasBeenDiscarded && visibleRoot.HasBeenDiscarded,
                "protected trees must depart after every living descendant becomes safe");

            Location orderedRoot = OwnedDepartureLocation("ordered-root");
            Location orderedChild = DepartureLocation("ordered-child");
            Location orderedGrandchild = DepartureLocation("ordered-grandchild");
            TransientEncounterRuntime.MarkDependent(orderedChild, orderedRoot);
            TransientEncounterRuntime.MarkDependent(orderedGrandchild, orderedChild);
            Model.ClearDiscardHistory();
            EncounterDepartureRuntime orderedRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            orderedRuntime.Track(orderedRoot);
            orderedRuntime.Tick(hero, 10f);
            Check(Model.DiscardedIds.IndexOf("ordered-grandchild") < Model.DiscardedIds.IndexOf("ordered-child")
                && Model.DiscardedIds.IndexOf("ordered-child") < Model.DiscardedIds.IndexOf("ordered-root"),
                "departure must discard owned descendants before their root");

            Location failureRoot = OwnedDepartureLocation("departure-failure-root");
            Location failedChild = DepartureLocation("departure-failed-child");
            Location otherChild = DepartureLocation("departure-other-child");
            TransientEncounterRuntime.MarkDependent(failedChild, failureRoot);
            TransientEncounterRuntime.MarkDependent(otherChild, failureRoot);
            failedChild.ThrowOnDiscard = true;
            EncounterDepartureRuntime failureRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            failureRuntime.Track(failureRoot);
            failureRuntime.Tick(hero, 10f);
            Check(failedChild.DiscardAttempts == 1 && otherChild.HasBeenDiscarded && failureRoot.HasBeenDiscarded
                && failureRuntime.IsBusy,
                "a failed departure discard must continue other actors and retain the retry record");
            failedChild.ThrowOnDiscard = false;
            failureRuntime.Tick(hero, 9.9f);
            Check(!failedChild.HasBeenDiscarded && failedChild.DiscardAttempts == 1,
                "failed cleanup waits a new safe interval rather than retrying every poll");
            failureRuntime.Tick(hero, 0.1f);
            Check(failedChild.HasBeenDiscarded && !failureRuntime.IsBusy,
                "a retained descendant can finish departure after its root was already discarded");

            Location duplicate = OwnedDepartureLocation("duplicate-departure");
            EncounterDepartureRuntime duplicateRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            duplicateRuntime.Track(duplicate);
            duplicateRuntime.Track(duplicate);
            duplicateRuntime.Tick(hero, 10f);
            Check(duplicate.DiscardAttempts == 1 && !duplicateRuntime.IsBusy,
                "tracking the same root twice must not duplicate departure cleanup");

            Location cancelled = OwnedDepartureLocation("cancelled-departure");
            cancelled.TryGetElement<NpcElement>().NpcAI.InCombat = true;
            EncounterDepartureRuntime cancelRuntime = new EncounterDepartureRuntime(new BepInEx.Logging.ManualLogSource());
            cancelRuntime.Track(cancelled);
            cancelRuntime.Cancel();
            Check(cancelled.HasBeenDiscarded && !cancelRuntime.IsBusy,
                "cancel must clean up tracked living actors and clear lifecycle state");
        }

        private static void Ownership()
        {
            Hero hero = new Hero();
            NpcElement root = new NpcElement();
            root.AddElement(new NpcHeroSummon { Type = CharacterLimitedLocationType.HeroSummon, Owner = hero });
            NpcElement child = new NpcElement();
            child.AddElement<INpcSummon>(new NpcSummon { Owner = root });
            NpcElement grandchild = new NpcElement();
            grandchild.AddElement<INpcSummon>(new NpcSummon { Owner = child });
            Check(SummonOwnership.IsHeroOwned(grandchild, hero), "grandchild must resolve serving hero root");
            Check(!SummonOwnership.IsHeroOwned(grandchild, new Hero()), "foreign hero must fail");
            ((NpcSummon)grandchild.TryGetElement<INpcSummon>()).Owner = grandchild;
            Check(!SummonOwnership.IsHeroOwned(grandchild, hero), "cyclic ownership must fail boundedly");
        }

        private static Location GuardLocation(string id, string name, float x)
        {
            Location location = Location(id);
            location.Coords = new UnityEngine.Vector3(x, 0f, 0f);
            location.Template = new Template
            {
                name = name
            };
            location.Spec = new UnityEngine.Component();
            location.Template.Put(new Awaken.TG.Main.Locations.Attachments.Attachment.NpcAttachment());
            return location;
        }

        private static void Guards()
        {
            Hero hero = new Hero
            {
                Coords = new UnityEngine.Vector3(0f, 0f, 0f)
            };
            NpcElement hunter = Npc(GuardLocation("h", "Spec_Enemy_Hunter", 1f));
            NpcElement guard = Npc(GuardLocation("g", "Spec_NPC_Guard", 2f));
            NpcElement second = Npc(GuardLocation("g2", "Spec_NPC_Guard", 3f));
            Location protectedLocation = GuardLocation("p", "Spec_NPC_Guard_Quest", 2f);
            protectedLocation.Spec.Put(new Awaken.TG.Main.Locations.Attachments.Attachment.ShopAttachment());
            NpcElement protectedGuard = Npc(protectedLocation);
            NpcGrid grid = new NpcGrid
            {
                Npcs = new[]
                {
                    guard,
                    second,
                    protectedGuard
                }
            };
            ServiceBag services = new ServiceBag();
            services.Put(grid);
            World.Services = services;
            GuardAwarenessCoordinator coordinator = new GuardAwarenessCoordinator(null);
            coordinator.Tick(1f, hero, new List<NpcElement> { hunter }, 10f, 1);
            Check(grid.Calls == 1 && guard.NpcAI.Target == hunter && !second.NpcAI.InCombat && !protectedGuard.NpcAI.InCombat, "grid, exact target, cap and structural guard protection must hold");
            coordinator.Reset("fixture");
            guard.NpcAI.InCombat = false;
            guard.NpcAI.Target = null;
            guard.NpcAI.Acquire = false;
            guard.NpcAI.AcquireOnForce = true;
            Awaken.TG.Main.Fights.Factions.Markers.CharacterAntagonism.Created.Clear();
            coordinator.Tick(1f, hero, new List<NpcElement> { hunter }, 10f, 1);
            var marker = Awaken.TG.Main.Fights.Factions.Markers.CharacterAntagonism.Created[0];
            Check(marker.MarkedNotSaved && coordinator.IsAssistedEngagement(hunter, guard), "forced exact engagement must create an EITD-only unsaved marker");
            var foreign = new Awaken.TG.Main.Fights.Factions.Markers.CharacterAntagonism(Awaken.TG.Main.Fights.Factions.AntagonismLayer.Default, Awaken.TG.Main.Fights.Factions.AntagonismType.To, hunter, Awaken.TG.Main.Fights.Factions.Antagonism.Hostile);
            coordinator.Reset("marker");
            Check(marker.HasBeenDiscarded && !foreign.HasBeenDiscarded, "reset must discard only EITD-owned markers");
            guard.NpcAI.InCombat = false;
            guard.NpcAI.Target = null;
            guard.NpcAI.AcquireOnForce = false;
            Awaken.TG.Main.Fights.Factions.Markers.CharacterAntagonism.Created.Clear();
            coordinator.Tick(1f, hero, new List<NpcElement> { hunter }, 10f, 1);
            Check(!coordinator.IsAssistedEngagement(hunter, guard) && Awaken.TG.Main.Fights.Factions.Markers.CharacterAntagonism.Created[0].HasBeenDiscarded, "failed engagement must roll back marker and not consume pair");
            NpcElement far = Npc(GuardLocation("far", "Spec_NPC_Guard", 99f));
            grid.Npcs = new[]
            {
                far
            };
            new GuardAwarenessCoordinator(null).Tick(1f, hero, new List<NpcElement> { hunter }, 10f, 2);
            Check(!far.NpcAI.InCombat, "guard outside exact assist radius must not engage");
        }

        private static void BorrowedHeroLifecycle()
        {
            EyesInTheDarkPlugin plugin = new EyesInTheDarkPlugin();
            bool invalidatedBeforeCleanup = false;
            plugin._worldTimescale.OnRelease = () => invalidatedBeforeCleanup = !plugin._hasContext && !plugin._wasFeatureEnabled && !plugin._hasKnownProtectionState;
            plugin._meter.Throw = true;
            plugin.TestEnterBorrowed(new Hero());
            Check(!plugin._hasContext && !plugin._wasFeatureEnabled && !plugin._hasKnownProtectionState && !plugin._restAtmosphereReconciliationPending && !plugin._visualLoadContinuityPending, "borrowed entry must invalidate runtime state before cleanup");
            Check(invalidatedBeforeCleanup && plugin.HarnessOrder.IndexOf("threat") < plugin.HarnessOrder.IndexOf("hunt") && plugin._boundary.Releases == 1 && plugin._wyrdVisuals.Releases == 1 && plugin.HarnessOrder.Contains("unbind") && plugin.HarnessOrder.Contains("refresh"), "one borrowed cleanup failure must not prevent remaining cleanup");
            plugin._activeRealTimeClock.Seconds = 91d;
            plugin._pollElapsed = 0f;
            plugin.TestLeaveBorrowed();
            Check(plugin._pollElapsed == 3f && plugin._lastThreatClockSeconds == 91d && plugin.HarnessOrder.Contains("bind"), "same-Hero leave must resample with grace without elapsed-time catchup");
        }

        private static void EncounterInterop()
        {
            Hero hero = new Hero();
            Hero.Current = hero;
            EyesInTheDarkPlugin plugin = new EyesInTheDarkPlugin();
            EyesInTheDarkPlugin.Instance = plugin;
            plugin.FeatureEnabled = true;
            plugin.CanReceiveEvents = true;
            plugin._stalkerRuntime.Passive = true;
            NpcElement root = new NpcElement();
            root.AddElement(new NpcHeroSummon { Type = CharacterLimitedLocationType.HeroSummon, Owner = hero });
            NpcElement child = new NpcElement();
            child.AddElement<INpcSummon>(new NpcSummon { Owner = root });
            DamageOutcome owned = new DamageOutcome
            {
                Damage = new Damage(),
                AttackerPure = child
            };
            plugin.TestSummonDamage(owned);
            plugin.TestSummonKill(owned);
            Check(plugin.DamageRoutes == 1 && plugin.KillRoutes == 1, "owned summon events must call existing routes once");
            plugin.TestSummonDamage(new DamageOutcome { Damage = new Damage(), AttackerPure = hero });
            plugin.TestSummonKill(new DamageOutcome { Damage = new Damage(), AttackerPure = new NpcElement() });
            Check(plugin.DamageRoutes == 1 && plugin.KillRoutes == 1, "direct Hero and foreign events must be excluded");
            Check(EyesInTheDarkEncounterApi.IsPassiveStalker(new NpcElement()), "passive API must use enabled stalker state");
            plugin.FeatureEnabled = false;
            plugin.TestSummonDamage(owned);
            Check(plugin.DamageRoutes == 1 && !EyesInTheDarkEncounterApi.IsPassiveStalker(new NpcElement()), "feature state must gate passive API and summon events");
        }

        private static void Compatibility()
        {
            SoulAndService.SoulAndServicePlugin.Instance = new SoulAndService.SoulAndServicePlugin();
            NpcElement rootNpc = new NpcElement(), childNpc = new NpcElement(), foreignNpc = new NpcElement(), target = new NpcElement();
            NpcHeroSummon root = new NpcHeroSummon();
            SoulAndService.SummonerRuntime.Roots.Clear();
            SoulAndService.SummonerRuntime.Roots[rootNpc] = root;
            SoulAndService.SummonerRuntime.Roots[childNpc] = root;
            SoulAndService.SummonRuntime.Explicit = false;
            Chainloader.PluginInfos.Clear();
            Check(Awaken.TG.Main.Fights.Factions.WithFactionUtils.WantToFight(rootNpc, target), "absent API must preserve native result");
            EyesInTheDarkPlugin eyes = new EyesInTheDarkPlugin();
            EyesInTheDarkPlugin.Instance = eyes;
            eyes.FeatureEnabled = true;
            eyes._stalkerRuntime.Passive = true;
            Chainloader.PluginInfos["ks.tgfoa.eyes-in-the-dark"] = new PluginInfo
            {
                Instance = new FakeEyesProvider()
            };
            Check(!Awaken.TG.Main.Fights.Factions.WithFactionUtils.WantToFight(rootNpc, target) && !Awaken.TG.Main.Fights.Factions.WithFactionUtils.WantToFight(childNpc, target) && Awaken.TG.Main.Fights.Factions.WithFactionUtils.WantToFight(foreignNpc, target), "autonomous root/child only must respect passive encounter boundary");
            SoulAndService.SummonRuntime.Explicit = true;
            Check(Awaken.TG.Main.Fights.Factions.WithFactionUtils.WantToFight(rootNpc, target), "explicit target must remain valid");
        }

        private static void SourceIntegrationAssertions()
        {
            string root = Environment.GetEnvironmentVariable("EITD_HARNESS_REPO");
            Check(!string.IsNullOrWhiteSpace(root), "runner must supply repository root");
            string main = File.ReadAllText(Path.Combine(root, "mods", "EyesInTheDark", "src", "EyesInTheDark.cs"));
            int update = main.IndexOf("BorrowedHeroContext.Update(false)", StringComparison.Ordinal);
            int returned = main.IndexOf("BorrowedHeroContext.IsActive", StringComparison.Ordinal);
            int advance = main.IndexOf("_activeRealTimeClock.Advance", StringComparison.Ordinal);
            Check(update >= 0 && returned > update && advance > returned, "Update must refresh shared context before return/clock advance");
            Check(main.Contains("return !Grailwright.Shared.BorrowedHeroContext.IsActive"), "feature gate must exclude borrowed heroes");
        }
    }
}
