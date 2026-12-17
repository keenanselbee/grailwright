using System;
using System.Collections.Generic;
using System.IO;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Domains;
using Awaken.TG.MVC.Elements;
using Awaken.TG.MVC.Serialization;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Shops;
using Awaken.TG.Main.Saving;
using Unity.Collections;
using UnityEngine;

namespace SoulAndService
{
    // Native model snapshots preserve inventory, statuses, timers, and IDs. The
    // encounter owner separately preserves S&S runtime records and save blocking.
    internal sealed class EncounterHostStash
    {
        private const int MaximumModels = 16384;
        private const int MaximumSnapshotBytes = 33554432;
        private readonly byte[] _snapshot;
        private readonly Model[] _originalRoots;
        private readonly Location[] _originalLocations;
        private readonly Dictionary<string, Type> _admittedTypes;
        private readonly HashSet<string> _capturedIds;
        private readonly HashSet<string> _originalMarkedNotSavedIds;
        private readonly Dictionary<string, Domain> _originalDomains =
            new Dictionary<string, Domain>(StringComparer.Ordinal);
        private readonly Dictionary<string, Model> _restoredModels =
            new Dictionary<string, Model>(StringComparer.Ordinal);
        private bool _restored;
        private static EncounterHostStash _restoring;

        internal IReadOnlyList<Model> OriginalRoots => Array.AsReadOnly(_originalRoots);
        internal IReadOnlyList<Location> OriginalLocations => Array.AsReadOnly(_originalLocations);
        internal IReadOnlyCollection<string> CapturedIds => new List<string>(_capturedIds).AsReadOnly();
        internal IReadOnlyCollection<string> AdmittedIds => new List<string>(_admittedTypes.Keys).AsReadOnly();
        internal IReadOnlyCollection<string> OriginalMarkedNotSavedIds =>
            new List<string>(_originalMarkedNotSavedIds).AsReadOnly();
        internal static EncounterHostStash Restoring => _restoring;
        internal static bool IsRestoring => _restoring != null;

        internal static bool ContainsRestoringId(string id)
        {
            return _restoring != null && id != null && _restoring._admittedTypes.ContainsKey(id);
        }

        private EncounterHostStash(byte[] snapshot, Model[] roots, Location[] locations,
            Dictionary<string, Type> admittedTypes, HashSet<string> capturedIds,
            HashSet<string> originalMarkedNotSavedIds, Dictionary<Model, Domain> originalDomains)
        {
            _snapshot = snapshot;
            _originalRoots = roots;
            _originalLocations = locations;
            _admittedTypes = admittedTypes;
            _capturedIds = capturedIds;
            _originalMarkedNotSavedIds = originalMarkedNotSavedIds;
            foreach (KeyValuePair<Model, Domain> original in originalDomains)
                _originalDomains.Add(original.Key.ID, original.Value);
        }

        internal bool ContainsCapturedId(string id)
        {
            return id != null && _capturedIds.Contains(id);
        }

        internal bool WasMarkedNotSaved(string id)
        {
            return id != null && _originalMarkedNotSavedIds.Contains(id);
        }

        internal Domain GetOriginalDomain(string id)
        {
            Domain domain;
            if (id == null || !_originalDomains.TryGetValue(id, out domain))
                throw new InvalidOperationException("An encounter host model has no captured domain: " + id);
            return domain;
        }

        internal static EncounterHostStash Capture(IEnumerable<Location> locations)
        {
            if (locations == null)
                throw new ArgumentNullException(nameof(locations));
            HashSet<Location> selectedLocations = new HashSet<Location>();
            foreach (Location location in locations)
            {
                if (location == null || location.HasBeenDiscarded
                    || location.CurrentDomain.Modal || !location.CurrentDomain.IsChildOf(Domain.SaveSlot))
                    throw new InvalidOperationException("An encounter host location is unavailable or outside gameplay.");
                selectedLocations.Add(location);
            }

            List<Model> models = new List<Model>();
            List<Model> roots = new List<Model>();
            List<Location> orderedLocations = new List<Location>();
            HashSet<string> capturedIds = new HashSet<string>(StringComparer.Ordinal);
            HashSet<string> markedIds = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<Model, Domain> originalDomains = new Dictionary<Model, Domain>();
            foreach (Model model in World.AllInOrderReadonlyNotValidated())
            {
                if (model == null || model.HasBeenDiscarded)
                    continue;
                Model root = FindRoot(model);
                Location rootLocation = root as Location;
                Item rootItem = root as Item;
                Model itemOwner = rootItem == null ? null : FindRoot(rootItem.Owner as Model);
                Shop shop = itemOwner as Shop;
                Location itemLocation = itemOwner as Location;
                if (itemLocation == null && shop != null)
                    itemLocation = shop.ParentModel;
                if (!selectedLocations.Contains(rootLocation) && !selectedLocations.Contains(itemLocation))
                    continue;
                if (model.IsBeingSaved || string.IsNullOrEmpty(model.ID) || !capturedIds.Add(model.ID))
                    throw new InvalidOperationException("Encounter host models are already being saved or have invalid identities.");
                if (model.CurrentDomain.Modal || !model.CurrentDomain.IsChildOf(Domain.SaveSlot))
                    throw new InvalidOperationException("An owned encounter host model is outside gameplay.");
                models.Add(model);
                originalDomains.Add(model, model.CurrentDomain);
                if (models.Count > MaximumModels)
                    throw new InvalidOperationException("The encounter host snapshot exceeds its model limit.");
                if (ReferenceEquals(model, root))
                {
                    roots.Add(model);
                    if (rootLocation != null)
                        orderedLocations.Add(rootLocation);
                    if (model.MarkedNotSaved)
                        markedIds.Add(model.ID);
                }
            }
            if (orderedLocations.Count != selectedLocations.Count)
                throw new InvalidOperationException("An encounter host location is missing from the native world.");

            Dictionary<string, Type> admittedTypes = new Dictionary<string, Type>(StringComparer.Ordinal);
            try
            {
                // Clearing only root flags also disables S&S's copy-item admission
                // exclusion for this synchronous in-memory operation. Native unsaved
                // elements (including runtime StatTweaks) keep their own exclusions.
                foreach (Model root in roots)
                    root.MarkedNotSaved = false;
                // NPC-owned descendants normally live in a scene domain. Align
                // only this proven closure with the native writer context without
                // invoking live MoveToDomain callbacks; undo it even on failure.
                foreach (Model model in models)
                    model.SetDomain(Domain.Gameplay);
                foreach (Model model in models)
                {
                    model.PrepareForSaving();
                    if (!model.IsBeingSaved)
                        continue;
                    if (model.TypeForSerialization == 0)
                        throw new InvalidOperationException("An admitted encounter host model has no native serialization type.");
                    admittedTypes.Add(model.ID, model.GetType());
                }
                foreach (Model root in roots)
                {
                    if (!admittedTypes.ContainsKey(root.ID))
                        throw new InvalidOperationException("A required encounter host root was excluded from its snapshot.");
                }
                using (NativeMemoryStream stream = new NativeMemoryStream(1024, Allocator.Temp))
                {
                    SaveWriterContext context = new SaveWriterContext { domain = Domain.Gameplay };
                    using (SaveWriter writer = new SaveWriter(stream, in context))
                    {
                        // Use the native NPC-stash format directly so serialization
                        // exceptions propagate instead of being logged and swallowed.
                        writer.WriteAscii(Application.version);
                        foreach (Model model in models)
                        {
                            if (!model.IsBeingSaved)
                                continue;
                            writer.WriteType(model.TypeForSerialization);
                            writer.WriteAscii(model.ID);
                        }
                        writer.WriteType(0);
                        writer.WriteType(0); // No serialized world services.
                        foreach (Model model in models)
                        {
                            if (!model.IsBeingSaved)
                                continue;
                            writer.WriteStart();
                            model.Serialize(writer);
                            writer.WriteEnd();
                        }
                    }
                    if (stream.Length > MaximumSnapshotBytes)
                        throw new InvalidOperationException("The encounter host snapshot exceeds its byte limit.");
                    return new EncounterHostStash(stream.ToArray(), roots.ToArray(), orderedLocations.ToArray(),
                        admittedTypes, capturedIds, markedIds, originalDomains);
                }
            }
            finally
            {
                foreach (Model model in models)
                    model.SerializationEnded();
                foreach (Model root in roots)
                    root.MarkedNotSaved = markedIds.Contains(root.ID);
                foreach (KeyValuePair<Model, Domain> original in originalDomains)
                    original.Key.SetDomain(original.Value);
            }
        }

        internal void RemoveOriginals()
        {
            if (_restored)
                throw new InvalidOperationException("An encounter host already restored cannot be removed again.");
            List<Exception> failures = new List<Exception>();
            for (int index = _originalRoots.Length - 1; index >= 0; index--)
            {
                Model root = _originalRoots[index];
                if (root.HasBeenDiscarded)
                    continue;
                if (!ReferenceEquals(World.ByID(root.ID), root))
                    throw new InvalidOperationException("An encounter host root identity changed before suspension.");
                try
                {
                    root.DiscardFromDomainDrop();
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
            if (failures.Count != 0)
                throw new AggregateException("Encounter host suspension did not finish.", failures);
        }

        internal List<Model> Restore()
        {
            if (_restored || _restoring != null)
                throw new InvalidOperationException("Encounter host restoration is already active or complete.");
            foreach (string id in _capturedIds)
            {
                if (World.ByID(id) != null)
                    throw new InvalidOperationException("An encounter host identity is still present before restoration: " + id);
            }
            _restoring = this;
            try
            {
                List<Model> restored;
                using (MemoryStream stream = new MemoryStream(_snapshot, false))
                    LoadSave.Get.LoadSystem.Deserialize(Domain.Gameplay, stream, out restored);
                TrackRestoredModels();
                foreach (KeyValuePair<string, Type> expected in _admittedTypes)
                {
                    Model model = World.ByID(expected.Key);
                    if (model == null || model.HasBeenDiscarded || model.GetType() != expected.Value)
                        throw new InvalidOperationException("An encounter host model failed native restoration: " + expected.Key);
                }
                _restored = true;
                return restored;
            }
            catch (Exception restoreFailure)
            {
                try
                {
                    TrackRestoredModels();
                    RemoveRestored();
                }
                catch (Exception rollbackFailure)
                {
                    throw new AggregateException("Encounter host restoration and rollback failed.", restoreFailure, rollbackFailure);
                }
                throw;
            }
            finally
            {
                _restoring = null;
            }
        }

        internal void RemoveRestored()
        {
            List<Exception> failures = new List<Exception>();
            for (int index = _originalRoots.Length - 1; index >= 0; index--)
            {
                Model original = _originalRoots[index];
                Model restored;
                if (!_restoredModels.TryGetValue(original.ID, out restored) || restored.HasBeenDiscarded)
                    continue;
                try
                {
                    if (!ReferenceEquals(World.ByID(original.ID), restored))
                        throw new InvalidOperationException("A restored encounter root identity changed before rollback: " + original.ID);
                    restored.DiscardFromDomainDrop();
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
            // A failed native registration can leave a child registered without
            // its root. Remove only exact instances created by this restore.
            foreach (Model model in _restoredModels.Values)
            {
                if (model.HasBeenDiscarded)
                    continue;
                try
                {
                    if (!ReferenceEquals(World.ByID(model.ID), model))
                        throw new InvalidOperationException("An encounter model identity changed before rollback: " + model.ID);
                    model.DiscardFromDomainDrop();
                }
                catch (Exception exception)
                {
                    failures.Add(exception);
                }
            }
            if (failures.Count != 0)
                throw new AggregateException("Partial encounter host restoration could not be removed.", failures);
            _restored = false;
            _restoredModels.Clear();
        }

        private void TrackRestoredModels()
        {
            foreach (KeyValuePair<string, Type> expected in _admittedTypes)
            {
                Model model = World.ByID(expected.Key);
                if (model != null && !_restoredModels.ContainsKey(expected.Key))
                    _restoredModels.Add(expected.Key, model);
            }
        }

        private static Model FindRoot(Model model)
        {
            for (int depth = 0; depth < 64; depth++)
            {
                Element element = model as Element;
                if (element == null)
                    return model;
                model = element.GenericParentModel as Model;
            }
            throw new InvalidOperationException("Encounter host model ancestry exceeds its safety limit.");
        }
    }
}
