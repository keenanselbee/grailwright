using System;
using System.Collections.Generic;
using System.Linq;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Elements;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Locations;
using HarmonyLib;

namespace SoulAndService
{
    internal static class Program
    {
        private sealed class ThrowingItem : Item
        {
            internal bool OnSaveCalled;

            protected override bool OnSave()
            {
                OnSaveCalled = true;
                throw new InvalidOperationException("interrupted native preparation");
            }
        }

        private sealed class SaveSnapshot
        {
            internal readonly HashSet<string> Definitions = new HashSet<string>(StringComparer.Ordinal);
            internal readonly HashSet<string> References = new HashSet<string>(StringComparer.Ordinal);
        }

        private static int Main()
        {
            try
            {
                // This is the installed 0Harmony assembly, not a harness stub.
                TransientServantSaveRuntime.Patch(new Harmony("SoulAndService.TransientServantSaveHarness"));
                InitialAndReconstructedCopiesAreExcluded();
                OrdinaryUnsavedOwnersAndNativeRejectionsRemainUntouched();
                SourceCorpseAndPlayerInventoryArePreserved();
                TransferAndLaterItemCyclesDoNotRetainFlags();
                StaleParentAndNestedElementRemainExcludedAfterTransfer();
                DependentsGrandchildrenAndDeadCopiesAreExcluded();
                InterruptedPreparationLeavesNoPermanentItemState();
                DeliberatelySavedKnownCopyIsPreserved();
                OrdinarySummonSaveTests.Run();
                Console.WriteLine("Transient servant save executable regressions passed.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        private static void InitialAndReconstructedCopiesAreExcluded()
        {
            Location initial = Location("initial-copy");
            Location reconstructed = Location("reconstructed-copy");
            Item initialItem = Item("initial-item", initial);
            Item reconstructedItem = Item("reconstructed-item", reconstructed);
            TransientServantSaveRuntime.Mark(initial);
            TransientServantSaveRuntime.Mark(reconstructed);
            Check(initial.MarkedNotSaved && reconstructed.MarkedNotSaved, "Mark must retain copy provenance on both construction paths");

            SaveSnapshot snapshot = Serialize(initialItem, reconstructedItem, initial, reconstructed);
            Excluded(snapshot, "initial-copy", null);
            Excluded(snapshot, "initial-item", "initial-copy");
            Excluded(snapshot, "reconstructed-copy", null);
            Excluded(snapshot, "reconstructed-item", "reconstructed-copy");
        }

        private static void OrdinaryUnsavedOwnersAndNativeRejectionsRemainUntouched()
        {
            Location ordinarySummon = Location("ordinary-unsaved");
            ordinarySummon.MarkedNotSaved = true;
            Item ordinaryItem = Item("ordinary-item", ordinarySummon);
            Item nativeRejected = Item("native-rejected", Location("native-source"));
            nativeRejected.NativeSaveAllowed = false;

            SaveSnapshot snapshot = Serialize(ordinaryItem, nativeRejected, ordinarySummon);
            Included(snapshot, "ordinary-item");
            Referenced(snapshot, "ordinary-item->ordinary-unsaved");
            Excluded(snapshot, "native-rejected", null);
            Check(!nativeRejected.IsBeingSaved, "postfix must not override an unrelated native IsBeingSaved=false admission");
        }

        private static void SourceCorpseAndPlayerInventoryArePreserved()
        {
            Location source = Location("source");
            NpcDummy sourceDummy = new NpcDummy { ID = "source-dummy", GenericParentModel = source };
            Item sourceItem = Item("source-item", sourceDummy);
            Location corpse = Location("corpse");
            Item corpseItem = Item("corpse-item", corpse);
            Model playerInventory = new Model { ID = "player" };
            Item playerItem = Item("player-item", playerInventory);

            SaveSnapshot snapshot = Serialize(source, sourceDummy, sourceItem, corpse, corpseItem, playerInventory, playerItem);
            foreach (string id in new[] { "source", "source-dummy", "source-item", "corpse", "corpse-item", "player", "player-item" })
                Included(snapshot, id);
            Referenced(snapshot, "source-item->source-dummy");
            Referenced(snapshot, "source-dummy->source");
            Referenced(snapshot, "corpse-item->corpse");
            Referenced(snapshot, "player-item->player");
        }

        private static void TransferAndLaterItemCyclesDoNotRetainFlags()
        {
            Location copy = Location("transfer-copy");
            Location source = Location("transfer-source");
            Item transferred = Item("transferred", copy);
            TransientServantSaveRuntime.Mark(copy);

            Excluded(Serialize(transferred, copy, source), "transferred", "transfer-copy");
            transferred.Owner = source;
            SaveSnapshot movedToSource = Serialize(transferred, source, copy);
            Included(movedToSource, "transferred");
            Referenced(movedToSource, "transferred->transfer-source");
            Check(!transferred.MarkedNotSaved, "item exclusion must not write a permanent item flag");

            transferred.Owner = copy;
            Excluded(Serialize(copy, transferred, source), "transferred", "transfer-copy");
            Item later = Item("later-copy-item", copy);
            Excluded(Serialize(later, copy), "later-copy-item", "transfer-copy");
        }

        private static void StaleParentAndNestedElementRemainExcludedAfterTransfer()
        {
            Location source = Location("nested-transfer-source");
            Location copy = Location("nested-transfer-copy");
            Item parent = Item("nested-transfer-item", source);
            Element nested = new Element { ID = "nested-transfer-element", GenericParentModel = parent };

            SaveSnapshot initial = Serialize(source, parent, nested);
            Included(initial, "nested-transfer-item");
            Included(initial, "nested-transfer-element");
            Check(parent.IsBeingSaved, "first cycle must leave the parent admitted for the stale-order regression");

            TransientServantSaveRuntime.Mark(copy);
            parent.Owner = copy;
            // The stale saved parent is deliberately prepared after its nested
            // element. The real postfix must still reject the element by its
            // root item ownership, then reject the item later in the cycle.
            SaveSnapshot transferred = Serialize(nested, parent, copy, source);
            Excluded(transferred, "nested-transfer-element", "nested-transfer-item");
            Excluded(transferred, "nested-transfer-item", "nested-transfer-copy");
        }

        private static void DependentsGrandchildrenAndDeadCopiesAreExcluded()
        {
            Location root = Location("root-copy");
            Location dependent = Location("dependent-copy");
            Location grandchild = Location("grandchild-copy");
            TransientServantSaveRuntime.Mark(root);
            TransientServantSaveRuntime.MarkDependent(dependent, root);
            TransientServantSaveRuntime.MarkDependent(grandchild, dependent);
            Item dependentItem = Item("dependent-item", dependent);
            Element nested = new Element { ID = "dependent-nested", GenericParentModel = dependentItem };
            Item grandchildItem = Item("grandchild-item", grandchild);
            Item rootItem = Item("root-item", root);
            root.HasBeenDiscarded = true;

            // Deliberately prepare children before parent locations to mirror the
            // native ordering that originally left independent item records.
            SaveSnapshot snapshot = Serialize(nested, dependentItem, grandchildItem, rootItem, grandchild, dependent, root);
            Excluded(snapshot, "dependent-copy", null);
            Excluded(snapshot, "dependent-item", "dependent-copy");
            Excluded(snapshot, "dependent-nested", "dependent-item");
            Excluded(snapshot, "grandchild-copy", null);
            Excluded(snapshot, "grandchild-item", "grandchild-copy");
            Excluded(snapshot, "root-copy", null);
            Excluded(snapshot, "root-item", "root-copy");

            Model player = new Model { ID = "actual-player-owner" };
            grandchildItem.Owner = player;
            SaveSnapshot movedToPlayer = Serialize(grandchildItem, player, grandchild);
            Included(movedToPlayer, "grandchild-item");
            Referenced(movedToPlayer, "grandchild-item->actual-player-owner");

            Location ordinaryOwner = Location("ordinary-dependent-owner");
            Location ordinaryDependent = Location("ordinary-dependent");
            TransientServantSaveRuntime.MarkDependent(ordinaryDependent, ordinaryOwner);
            Item ordinaryDependentItem = Item("ordinary-dependent-item", ordinaryDependent);
            Included(Serialize(ordinaryDependentItem, ordinaryDependent), "ordinary-dependent-item");
        }

        private static void InterruptedPreparationLeavesNoPermanentItemState()
        {
            Location copy = Location("interrupted-copy");
            ThrowingItem item = new ThrowingItem { ID = "interrupted-item", Owner = copy };
            TransientServantSaveRuntime.Mark(copy);
            try
            {
                item.PrepareForSaving();
                throw new InvalidOperationException("fixture must interrupt preparation");
            }
            catch (InvalidOperationException exception) when (exception.Message == "interrupted native preparation")
            {
            }
            Check(item.OnSaveCalled && !item.MarkedNotSaved && !item.IsBeingSaved,
                "interrupted preparation must not leave a permanent item exclusion state");
        }

        private static void DeliberatelySavedKnownCopyIsPreserved()
        {
            Location copy = Location("deliberately-saved-copy");
            Item item = Item("deliberately-saved-item", copy);
            TransientServantSaveRuntime.Mark(copy);
            copy.MarkedNotSaved = false;

            SaveSnapshot snapshot = Serialize(item, copy);
            Included(snapshot, "deliberately-saved-copy");
            Included(snapshot, "deliberately-saved-item");
            Referenced(snapshot, "deliberately-saved-item->deliberately-saved-copy");
        }

        private static Location Location(string id)
        {
            return new Location { ID = id };
        }

        private static Item Item(string id, object owner)
        {
            return new Item { ID = id, Owner = owner };
        }

        // This models the native ordering: all models prepare first, then
        // definitions and relation IDs are emitted from the admitted graph.
        private static SaveSnapshot Serialize(params Model[] models)
        {
            foreach (Model model in models)
                model.PrepareForSaving();
            SaveSnapshot snapshot = new SaveSnapshot();
            foreach (Model model in models.Where(model => model.IsBeingSaved))
            {
                snapshot.Definitions.Add(model.ID);
                Element element = model as Element;
                if (element != null)
                    snapshot.References.Add(element.ID + "->" + element.GenericParentModel.ID);
                Item item = model as Item;
                if (item != null)
                {
                    Model owner = item.Owner as Model;
                    snapshot.References.Add(item.ID + "->" + (owner == null ? "<null>" : owner.ID));
                }
            }
            return snapshot;
        }

        private static void Included(SaveSnapshot snapshot, string id)
        {
            Check(snapshot.Definitions.Contains(id), "serialized definitions must include " + id);
        }

        private static void Excluded(SaveSnapshot snapshot, string definition, string referenceOwner)
        {
            Check(!snapshot.Definitions.Contains(definition), "serialized definitions must exclude " + definition);
            if (referenceOwner != null)
                Check(!snapshot.References.Contains(definition + "->" + referenceOwner), "serialized references must exclude " + definition);
        }

        private static void Referenced(SaveSnapshot snapshot, string reference)
        {
            Check(snapshot.References.Contains(reference), "serialized references must include " + reference);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
