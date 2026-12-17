using System;
using System.Collections.Generic;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Saving;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Domains;
using Awaken.TG.MVC.Serialization;
using Awaken.Utility.Collections;
using HarmonyLib;

namespace SoulAndService
{
    internal static class OrdinarySummonSaveRuntime
    {
        // Native save admission and writing are synchronous. Keep the override
        // within that operation, including reference serialization, and restore
        // it on failure. Encounter stashes are a separate in-memory operation.
        [ThreadStatic]
        private static SaveScope _current;

        private sealed class SaveScope
        {
            internal SaveScope Previous;
            internal readonly Dictionary<Location, bool> OriginalFlags =
                new Dictionary<Location, bool>();
            internal readonly HashSet<Location> Excluded = new HashSet<Location>();
        }

        internal static void Patch(Harmony harmony)
        {
            var serialize = AccessTools.Method(typeof(SaveSystem), "Serialize",
                new[] { typeof(StructList<Model>), typeof(Domain), typeof(IARStream) });
            if (serialize == null)
                throw new MissingMethodException("Native ordinary summon serialization changed.");
            harmony.Patch(serialize,
                prefix: new HarmonyMethod(typeof(OrdinarySummonSaveRuntime), nameof(BeforeSerialize)),
                finalizer: new HarmonyMethod(typeof(OrdinarySummonSaveRuntime), nameof(FinalizeSerialize)));
        }

        private static void BeforeSerialize(
            StructList<Model> allModels, Domain domain, out SaveScope __state)
        {
            __state = new SaveScope { Previous = _current };
            _current = __state;
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (plugin == null || !plugin.IsEnabled || Hero.Current == null)
                return;
            bool persistent = plugin.PersistentServants != null && plugin.PersistentServants.Value;
            // All supported ordinary spells already use the native savable
            // summon graph. On needs no override of native or other-mod flags.
            if (persistent)
                return;
            for (int i = 0; i < allModels.Count; i++)
            {
                NpcHeroSummon summon = allModels[i] as NpcHeroSummon;
                if (summon == null || summon is NpcHeroPetAlly || summon.HasBeenDiscarded
                    || !ReferenceEquals(summon.Ally, Hero.Current)
                    || summon.ParentModel == null || summon.ParentModel.HasBeenDiscarded
                    || !summon.ParentModel.IsAlive)
                    continue;
                Location location = summon.Location;
                if (location == null || location.HasBeenDiscarded || location.CurrentDomain != domain
                    || TransientServantSaveRuntime.IsRaisedCopy(location)
                    || SoulSalvageRuntime.HasRaisedProvenance(summon))
                    continue;
                if (!__state.OriginalFlags.ContainsKey(location))
                {
                    __state.OriginalFlags.Add(location, location.MarkedNotSaved);
                    location.MarkedNotSaved = true;
                }
                __state.Excluded.Add(location);
            }
        }

        internal static bool ShouldExclude(Location location)
        {
            return location != null && _current != null && _current.Excluded.Contains(location);
        }

        private static Exception FinalizeSerialize(Exception __exception, SaveScope __state)
        {
            if (__state != null)
            {
                foreach (KeyValuePair<Location, bool> original in __state.OriginalFlags)
                    original.Key.MarkedNotSaved = original.Value;
                _current = __state.Previous;
            }
            return __exception;
        }
    }
}
