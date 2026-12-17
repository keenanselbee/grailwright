using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Elements;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Locations;
using HarmonyLib;

namespace SoulAndService
{
    internal static class TransientServantSaveRuntime
    {
        // Instance provenance must survive NPC death and record cleanup. Weak keys
        // do not retain discarded copies, and items never acquire permanent flags.
        private static readonly ConditionalWeakTable<Location, object> Copies =
            new ConditionalWeakTable<Location, object>();
        private static Action<Model, bool> _setBeingSaved;

        internal static void Patch(Harmony harmony)
        {
            MethodInfo setter = AccessTools.PropertySetter(typeof(Model), "IsBeingSaved");
            MethodInfo prepare = AccessTools.Method(typeof(Model), "PrepareForSaving");
            if (setter == null || prepare == null)
                throw new MissingMethodException("Native model save admission changed.");
            _setBeingSaved = (Action<Model, bool>)Delegate.CreateDelegate(
                typeof(Action<Model, bool>), setter);
            harmony.Patch(prepare, postfix: new HarmonyMethod(
                typeof(TransientServantSaveRuntime), nameof(AfterPrepareForSaving))
                { priority = Priority.Last });
        }

        internal static void Mark(Location location)
        {
            if (location == null)
                return;
            Copies.GetValue(location, _ => new object());
            location.MarkedNotSaved = true;
        }

        internal static void MarkDependent(Location location, Location owner)
        {
            if (location == null)
                return;
            // Preserve the pre-existing native exclusion for other unsaved
            // summons; extend item admission only for our own copy ancestry.
            location.MarkedNotSaved = true;
            if (IsCopy(owner))
                Mark(location);
        }

        private static bool IsCopy(Location location)
        {
            object marker;
            return location != null && location.IsNotSaved
                && Copies.TryGetValue(location, out marker);
        }

        internal static bool IsRaisedCopy(Location location)
        {
            object marker;
            return location != null && Copies.TryGetValue(location, out marker);
        }

        internal static bool ShouldExclude(Model model)
        {
            // Item elements may be prepared before their parent in an unusual
            // world ordering. Classify them explicitly instead of inheriting a
            // stale IsBeingSaved value from the preceding serialization.
            Model root = GetRoot(model);
            if (OrdinarySummonSaveRuntime.ShouldExclude(root as Location))
                return true;
            Item item = root as Item;
            if (item == null)
                return false;
            Location owner = GetRoot(item.Owner as Model) as Location;
            return IsCopy(owner) || OrdinarySummonSaveRuntime.ShouldExclude(owner);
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
            // Do not guess ownership for malformed or cyclic element ancestry.
            return null;
        }

        private static void AfterPrepareForSaving(Model __instance)
        {
            if (__instance.IsBeingSaved && ShouldExclude(__instance))
                _setBeingSaved(__instance, false);
        }
    }
}
