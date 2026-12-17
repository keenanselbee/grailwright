using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Elements;
using Awaken.TG.Main.AI.Combat.Behaviours.MagicBehaviours;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Locations;
using HarmonyLib;

namespace EyesInTheDark
{
    internal static class TransientEncounterRuntime
    {
        private sealed class Ownership
        {
            internal readonly List<WeakReference> Children = new List<WeakReference>();
        }

        // Provenance survives encounter resolution and death without retaining
        // discarded actors. Save admission follows current ownership, not names.
        private static readonly ConditionalWeakTable<Location, Ownership> Actors =
            new ConditionalWeakTable<Location, Ownership>();
        private static Action<Model, bool> _setBeingSaved;

        internal static void Patch(Harmony harmony)
        {
            MethodInfo setter = AccessTools.PropertySetter(typeof(Model), "IsBeingSaved");
            MethodInfo prepare = AccessTools.Method(typeof(Model), "PrepareForSaving");
            MethodInfo initialize = AccessTools.DeclaredMethod(typeof(SummonAllyBehaviour), "InitializeAlly");
            if (setter == null || prepare == null || initialize == null)
                throw new MissingMethodException("Native transient encounter save boundary changed.");
            _setBeingSaved = (Action<Model, bool>)Delegate.CreateDelegate(typeof(Action<Model, bool>), setter);
            harmony.Patch(prepare, postfix: new HarmonyMethod(
                typeof(TransientEncounterRuntime), nameof(AfterPrepareForSaving)) { priority = Priority.Last });
            harmony.Patch(initialize, prefix: new HarmonyMethod(
                typeof(TransientEncounterRuntime), nameof(BeforeInitializeAlly)));
        }

        internal static void Mark(Location location)
        {
            if (location == null)
                return;
            Actors.GetValue(location, _ => new Ownership());
            location.MarkedNotSaved = true;
        }

        internal static void MarkDependent(Location child, Location owner)
        {
            Ownership ownership;
            if (child == null || ReferenceEquals(child, owner) || !IsOwned(owner)
                || !Actors.TryGetValue(owner, out ownership))
                return;
            Mark(child);
            for (int index = ownership.Children.Count - 1; index >= 0; index--)
            {
                object target = ownership.Children[index].Target;
                if (ReferenceEquals(target, child))
                    return;
                if (target == null)
                    ownership.Children.RemoveAt(index);
            }
            ownership.Children.Add(new WeakReference(child));
        }

        private static void BeforeInitializeAlly(SummonAllyBehaviour __instance, Location ally)
        {
            if (__instance.ParentModel != null && __instance.ParentModel.NpcElement != null)
                MarkDependent(ally, __instance.ParentModel.NpcElement.ParentModel);
        }

        internal static bool IsOwned(Location location)
        {
            Ownership ignored;
            return location != null && location.IsNotSaved && Actors.TryGetValue(location, out ignored);
        }

        internal static bool ShouldExclude(Model model)
        {
            Item item = GetRoot(model) as Item;
            return item != null && IsOwned(GetRoot(item.Owner as Model) as Location);
        }

        private static Model GetRoot(Model model)
        {
            for (int depth = 0; depth < 64; depth++)
            {
                Element element = model as Element;
                if (element == null)
                    return model;
                model = element.GenericParentModel as Model;
            }
            return null;
        }

        private static void AfterPrepareForSaving(Model __instance)
        {
            if (__instance.IsBeingSaved && ShouldExclude(__instance))
                _setBeingSaved(__instance, false);
        }

        internal static void Discard(Location location)
        {
            Exception failure = null;
            Discard(location, new HashSet<Location>(), 0, ref failure);
            if (failure != null)
                throw new InvalidOperationException("An Eyes-owned actor could not be discarded; cleanup was attempted for the remaining actors.", failure);
        }

        internal static bool VisitOwnedTree(Location location, Func<Location, bool> visitor)
        {
            return VisitOwnedTree(location, visitor, new HashSet<Location>(), 0);
        }

        private static bool VisitOwnedTree(Location location, Func<Location, bool> visitor,
            HashSet<Location> visited, int depth)
        {
            if (location == null || !visited.Add(location))
                return true;
            if (depth >= 64 || visited.Count > 256)
                return false;
            Ownership ownership;
            if (!Actors.TryGetValue(location, out ownership))
                return false;
            if (!visitor(location))
                return false;
            foreach (WeakReference child in ownership.Children.ToArray())
            {
                Location dependent = child.Target as Location;
                if (dependent != null && !VisitOwnedTree(dependent, visitor, visited, depth + 1))
                    return false;
            }
            return true;
        }

        private static void Discard(Location location, HashSet<Location> visited, int depth, ref Exception failure)
        {
            if (location == null || depth >= 64 || !visited.Add(location))
                return;
            Ownership ownership;
            if (Actors.TryGetValue(location, out ownership))
            {
                foreach (WeakReference child in ownership.Children.ToArray())
                {
                    Location dependent = child.Target as Location;
                    if (IsOwned(dependent))
                        Discard(dependent, visited, depth + 1, ref failure);
                }
            }
            if (!location.HasBeenDiscarded)
            {
                try { location.Discard(); }
                catch (Exception exception) { failure = failure ?? exception; }
            }
        }
    }
}
