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
