using System;
using System.Collections.Generic;
using System.Linq;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Saving;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Domains;
using Awaken.TG.MVC.Elements;
using Awaken.Utility.Collections;
using HarmonyLib;

namespace SoulAndService
{
    internal static class OrdinarySummonSaveTests
    {
        private sealed class Graph
        {
            internal Location Root;
            internal NpcElement Npc;
            internal NpcHeroSummon Summon;
            internal Element Duration;
            internal Element ManaTweak;
            internal Item Equipment;
            internal Element ItemElement;
            internal Model[] Models => new Model[] { Root, Npc, Summon, Duration, ManaTweak, Equipment, ItemElement };
        }

        private static int _checks;
        private static int _ids;

        internal static void Run()
        {
            bool negative = Environment.GetEnvironmentVariable("SAS_SAVE_NEGATIVE_CONTROL") == "1";
            if (!negative)
                OrdinarySummonSaveRuntime.Patch(new Harmony("SoulAndService.OrdinarySummonSaveHarness"));
            foreach (bool vanillaMode in negative ? new[] { true } : new[] { false, true })
            {
                Settings(true, vanillaMode);
                OrdinaryRootSubtreeAndNativeRejections();
                ExplicitNativeExclusionIsNotCleared();
                RepeatedSavesAndToggleApplyAtNextSave();
                ChildFirstInventoryAndTransfers();
                ExcludedKindsRemainUnchanged();
                FailuresRestoreFlagsAndScope();
                NestedSavesRestoreOuterPolicy();
            }
            Console.WriteLine("Ordinary summon save policy: " + _checks
                + " assertions passed across both gameplay modes with real Harmony.");
        }

        private static void Settings(bool persistent, bool vanilla)
        {
            Hero.Current = new Hero { ID = "hero" };
            SoulAndServicePlugin.Instance = new SoulAndServicePlugin
            {
                KeepVanillaSummonsEffective = vanilla,
                PersistentServants = new TestConfig<bool> { Value = persistent }
            };
        }

        private static Graph Ordinary(bool originalFlag = false)
        {
            string id = "ordinary" + (++_ids);
            Graph graph = new Graph();
            graph.Root = new Location { ID = id, MarkedNotSaved = originalFlag };
            graph.Npc = new NpcElement { ID = id + "-npc", GenericParentModel = graph.Root };
            graph.Summon = new NpcHeroSummon { ID = id + "-summon", Ally = Hero.Current, GenericParentModel = graph.Npc };
            graph.Duration = new Element { ID = id + "-duration", GenericParentModel = graph.Summon };
            graph.ManaTweak = new Element { ID = id + "-mana", GenericParentModel = graph.Summon, MarkedNotSaved = true };
            graph.Equipment = new Item { ID = id + "-equipment", Owner = graph.Npc };
            graph.ItemElement = new Element { ID = id + "-item-element", GenericParentModel = graph.Equipment };
            return graph;
        }

        private static FixtureSaveStream Save(IEnumerable<Model> models, FixtureSaveStream stream = null,
            Domain domain = null, bool? expectedResult = null)
        {
            Model[] input = models.ToArray();
            stream = stream ?? new FixtureSaveStream();
            bool result = new SaveSystem().Serialize(new StructList<Model>(input), domain ?? Domain.Gameplay, stream);
            if (expectedResult.HasValue) Check(result == expectedResult.Value, "native save outcome changed");
            Check(input.All(model => !model.IsBeingSaved), "native SerializationEnded did not reset admission");
            return stream;
        }

        private static void Check(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void Included(FixtureSaveStream stream, params Model[] models)
        {
            foreach (Model model in models)
                Check(stream.Definitions.Contains(model.ID), "persistent ordinary graph omitted " + model.ID);
        }

        private static void Excluded(FixtureSaveStream stream, params Model[] models)
        {
            foreach (Model model in models)
            {
                Check(!stream.Definitions.Contains(model.ID), "excluded ordinary graph retained " + model.ID);
                Check(!stream.References.Any(reference => reference.StartsWith(model.ID + "->", StringComparison.Ordinal)),
                    "excluded ordinary graph emitted a dangling reference for " + model.ID);
            }
        }

        private static void OrdinaryRootSubtreeAndNativeRejections()
        {
            Graph graph = Ordinary();
            FixtureSaveStream saved = Save(graph.Models);
            Included(saved, graph.Root, graph.Npc, graph.Summon, graph.Duration, graph.Equipment, graph.ItemElement);
            Excluded(saved, graph.ManaTweak);
            Check(!graph.Root.MarkedNotSaved, "persistent save changed the native savable root flag");
            Check(graph.ManaTweak.MarkedNotSaved, "persistent save must not clear native unsaved Mana tweaks");
            graph.Root.NativeSaveAllowed = false;
            Excluded(Save(graph.Models), graph.Root, graph.Npc, graph.Summon, graph.Duration);
            graph.Root.NativeSaveAllowed = true;
            graph.Npc.NativeSaveAllowed = false;
            FixtureSaveStream rejectedNpc = Save(graph.Models);
            Included(rejectedNpc, graph.Root);
            Excluded(rejectedNpc, graph.Npc, graph.Summon, graph.Duration);
        }

        private static void RepeatedSavesAndToggleApplyAtNextSave()
        {
            Graph graph = Ordinary();
            Included(Save(graph.Models), graph.Root, graph.Duration);
            Included(Save(graph.Models), graph.Root, graph.Duration);
            Check(!graph.Root.MarkedNotSaved, "repeated persistent saves changed the native flag");
            SoulAndServicePlugin.Instance.PersistentServants.Value = false;
            Excluded(Save(graph.Models), graph.Models);
            Check(!graph.Root.MarkedNotSaved, "Off save changed the native flag permanently");
            SoulAndServicePlugin.Instance.PersistentServants.Value = true;
            FixtureSaveStream snapshotSettings = new FixtureSaveStream
            {
                BeforePrepare = () => SoulAndServicePlugin.Instance.PersistentServants.Value = false
            };
            Included(Save(graph.Models, snapshotSettings), graph.Root, graph.Duration);
            Excluded(Save(graph.Models), graph.Models);
            SoulAndServicePlugin.Instance.PersistentServants.Value = true;
            Graph initiallySaved = Ordinary(false);
            Included(Save(initiallySaved.Models), initiallySaved.Root);
            Check(!initiallySaved.Root.MarkedNotSaved, "On save introduced an exclusion on an originally saved root");
            SoulAndServicePlugin.Instance.PersistentServants.Value = false;
            Excluded(Save(initiallySaved.Models), initiallySaved.Models);
            Check(!initiallySaved.Root.MarkedNotSaved, "Off save leaked its temporary root exclusion");
            SoulAndServicePlugin.Instance.PersistentServants.Value = true;
        }

        private static void ChildFirstInventoryAndTransfers()
        {
            Graph graph = Ordinary(false);
            Included(Save(graph.Models), graph.Equipment, graph.ItemElement);
            // Independently saved inventory can be stale-admitted before its owner.
            graph.Equipment.PrepareForSaving();
            graph.Root.PrepareForSaving();
            graph.Npc.PrepareForSaving();
            graph.Summon.PrepareForSaving();
            SoulAndServicePlugin.Instance.PersistentServants.Value = false;
            Model[] unusualOrder = { graph.ItemElement, graph.Equipment, graph.Duration,
                graph.Summon, graph.Npc, graph.Root, graph.ManaTweak };
            Excluded(Save(unusualOrder), graph.Models);
            Check(!graph.Equipment.MarkedNotSaved && !graph.ItemElement.MarkedNotSaved,
                "Off inventory suppression introduced permanent item flags");
            graph.Equipment.Owner = Hero.Current;
            FixtureSaveStream transferred = Save(new Model[] { Hero.Current }.Concat(unusualOrder));
            Included(transferred, graph.Equipment);
            Check(transferred.References.Contains(graph.Equipment.ID + "->" + Hero.Current.ID),
                "transferred equipment did not retain the player's owner reference");
            graph.Equipment.Owner = graph.Npc;
            Excluded(Save(unusualOrder), graph.Equipment, graph.ItemElement);
            SoulAndServicePlugin.Instance.PersistentServants.Value = true;
        }

        private static void ExcludedKindsRemainUnchanged()
        {
            List<Graph> ignored = new List<Graph>();
            Graph pet = Ordinary(true);
            pet.Summon = new NpcHeroPetAlly { ID = pet.Summon.ID, Ally = Hero.Current, GenericParentModel = pet.Npc };
            pet.Duration.GenericParentModel = pet.Summon;
            pet.ManaTweak.GenericParentModel = pet.Summon;
            ignored.Add(pet);
            Graph raised = Ordinary(true);
            raised.Summon.RaisedProvenance = true;
            ignored.Add(raised);
            Graph copy = Ordinary(true);
            TransientServantSaveRuntime.Mark(copy.Root);
            ignored.Add(copy);
            Graph foreign = Ordinary(true);
            foreign.Summon.Ally = new Hero();
            ignored.Add(foreign);
            Graph dead = Ordinary(true);
            dead.Npc.IsAlive = false;
            ignored.Add(dead);
            Graph discarded = Ordinary(true);
            discarded.Summon.HasBeenDiscarded = true;
            ignored.Add(discarded);
            foreach (Graph graph in ignored)
            {
                Excluded(Save(graph.Models), graph.Root, graph.Npc, graph.Summon, graph.Duration);
                Check(graph.Root.MarkedNotSaved, "an excluded kind's native flag changed");
                graph.Root.MarkedNotSaved = false;
                SoulAndServicePlugin.Instance.PersistentServants.Value = false;
                Included(Save(graph.Models), graph.Root);
                Check(!graph.Root.MarkedNotSaved, "Off modified a pet/raised/foreign/dead native root");
                graph.Root.MarkedNotSaved = true;
                SoulAndServicePlugin.Instance.PersistentServants.Value = true;
            }
            Graph otherDomain = Ordinary(true);
            Domain other = new Domain();
            foreach (Model model in otherDomain.Models) model.CurrentDomain = other;
            Save(otherDomain.Models);
            Check(otherDomain.Root.MarkedNotSaved, "saving another domain changed an ordinary root flag");
            Graph disabled = Ordinary(true);
            SoulAndServicePlugin.Instance.ConfiguredEnabled = false;
            Excluded(Save(disabled.Models), disabled.Root);
            SoulAndServicePlugin.Instance.ConfiguredEnabled = true;
            SoulAndServicePlugin.Instance.BorrowedHero = true;
            Excluded(Save(disabled.Models), disabled.Root);
            SoulAndServicePlugin.Instance.BorrowedHero = false;
            disabled.Root.MarkedNotSaved = false;
            SoulAndServicePlugin.Instance.PersistentServants.Value = false;
            SoulAndServicePlugin.Instance.ConfiguredEnabled = false;
            Included(Save(disabled.Models), disabled.Root, disabled.Duration);
            SoulAndServicePlugin.Instance.ConfiguredEnabled = true;
            SoulAndServicePlugin.Instance.BorrowedHero = true;
            Included(Save(disabled.Models), disabled.Root, disabled.Duration);
            SoulAndServicePlugin.Instance.BorrowedHero = false;
            SoulAndServicePlugin.Instance.PersistentServants.Value = true;
        }

        private static void FailuresRestoreFlagsAndScope()
        {
            foreach (bool original in new[] { false, true })
            foreach (bool persistent in new[] { false, true })
            {
                Graph graph = Ordinary(original);
                SoulAndServicePlugin.Instance.PersistentServants.Value = persistent;
                Save(graph.Models, new FixtureSaveStream { ThrowAfterDefinitions = true }, expectedResult: false);
                Check(graph.Root.MarkedNotSaved == original, "native caught failure leaked a root flag");
                try
                {
                    Save(graph.Models, new FixtureSaveStream { ThrowAfterDefinitions = true, PropagateFailure = true });
                    throw new InvalidOperationException("fixture failed to propagate the native error");
                }
                catch (InvalidOperationException error) when (error.Message == "fixture serialization failed")
                {
                }
                Check(graph.Root.MarkedNotSaved == original, "exception finalizer leaked a root flag");
                Check(!OrdinarySummonSaveRuntime.ShouldExclude(graph.Root), "exception finalizer leaked an active save scope");
            }
            SoulAndServicePlugin.Instance.PersistentServants.Value = true;
        }

        private static void NestedSavesRestoreOuterPolicy()
        {
            Graph graph = Ordinary();
            foreach (bool outerPersistent in new[] { false, true })
            {
                SoulAndServicePlugin.Instance.PersistentServants.Value = outerPersistent;
                FixtureSaveStream outer = new FixtureSaveStream();
                outer.BeforePrepare = () =>
                {
                    Check(graph.Root.MarkedNotSaved == !outerPersistent, "outer override was not active before native preparation");
                    SoulAndServicePlugin.Instance.PersistentServants.Value = !outerPersistent;
                    Graph separate = Ordinary();
                    FixtureSaveStream innerTrace = new FixtureSaveStream
                    {
                        BeforePrepare = () => Check(!OrdinarySummonSaveRuntime.ShouldExclude(graph.Root),
                            "inner save inherited an exclusion belonging only to the outer scope")
                    };
                    FixtureSaveStream inner = Save(separate.Models, innerTrace);
                    if (outerPersistent) Excluded(inner, separate.Models);
                    else Included(inner, separate.Root, separate.Duration, separate.Equipment);
                    Check(graph.Root.MarkedNotSaved == !outerPersistent, "inner finalizer lost the outer root override");
                    Check(OrdinarySummonSaveRuntime.ShouldExclude(graph.Root) == !outerPersistent,
                        "inner finalizer lost the outer exclusion scope");
                    SoulAndServicePlugin.Instance.ConfiguredEnabled = false;
                    Graph disabledInner = Ordinary();
                    FixtureSaveStream disabledTrace = new FixtureSaveStream
                    {
                        BeforePrepare = () => Check(!OrdinarySummonSaveRuntime.ShouldExclude(graph.Root),
                            "disabled inner save inherited the outer exclusion")
                    };
                    Included(Save(disabledInner.Models, disabledTrace), disabledInner.Root, disabledInner.Duration);
                    SoulAndServicePlugin.Instance.ConfiguredEnabled = true;
                };
                FixtureSaveStream result = Save(graph.Models, outer);
                if (outerPersistent) Included(result, graph.Root, graph.Duration, graph.Equipment);
                else Excluded(result, graph.Models);
                Check(!graph.Root.MarkedNotSaved && !OrdinarySummonSaveRuntime.ShouldExclude(graph.Root),
                    "outer finalizer failed to restore the original flag and no-save context");
            }
            SoulAndServicePlugin.Instance.PersistentServants.Value = true;
        }

        private static void ExplicitNativeExclusionIsNotCleared()
        {
            Graph excluded = Ordinary(true);
            Excluded(Save(excluded.Models), excluded.Root, excluded.Npc, excluded.Summon, excluded.Duration);
            Check(excluded.Root.MarkedNotSaved, "Persistent On cleared an explicit native or other-mod exclusion");
        }
    }
}
