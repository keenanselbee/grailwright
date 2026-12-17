using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.AI.Utils;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Skills.Units.Variables;
using HarmonyLib;
using UnityEngine;

namespace SoulAndService
{
    internal static class VanillaSummonCapacityRuntime
    {
        private sealed class OrdinaryPool
        {
            internal Hero Hero;
            internal int NativeLimit;
            internal readonly List<NpcHeroSummon> Order = new List<NpcHeroSummon>();
        }

        private static readonly Type RegistryType = typeof(CharacterLimitedLocations)
            .GetNestedType("CharacterLocations", BindingFlags.NonPublic)
            ?? throw new MissingMemberException(typeof(CharacterLimitedLocations).FullName,
                "CharacterLocations");
        private static readonly FieldInfo OwnerField = RequireField(RegistryType, "owner");
        private static readonly FieldInfo TypeField = RequireField(RegistryType, "_type");
        private static readonly FieldInfo LocationsField = RequireField(RegistryType, "_locations");
        private static readonly FieldInfo OldestField = RequireField(RegistryType, "_oldestIndex");
        private static readonly FieldInfo EmptyField = RequireField(RegistryType, "_emptyCount");
        private static readonly FieldInfo RegisteredField =
            RequireField(typeof(CharacterLimitedLocations), "_registered");
        private static readonly MethodInfo ResizeMethod = RequireMethod(RegistryType, "LimitChanged");
        private static readonly MethodInfo RemoveMethod = RequireMethod(RegistryType, "RemoveLocation");
        private static readonly Dictionary<object, OrdinaryPool> Pools =
            new Dictionary<object, OrdinaryPool>();
        private static readonly HashSet<NpcHeroSummon> FreshSummons = new HashSet<NpcHeroSummon>();
        private static readonly HashSet<NpcHeroSummon> RejectedSummons = new HashSet<NpcHeroSummon>();
        private static readonly List<NpcHeroSummon> PendingRejections = new List<NpcHeroSummon>();
        private static int _restoringRegistries;
        private static Hero _hero;
        private static float _nextPruneAt;

        internal static void Patch(Harmony harmony)
        {
            PatchPrefix(harmony, typeof(NpcHeroSummon), "OnInitialize", nameof(BeforeSummonInitialize));
            PatchPrefix(harmony, typeof(NpcHeroSummon), "OnRestore", nameof(BeforeSummonRestore));
            harmony.Patch(RequireMethod(typeof(NpcHeroSummon), "LimitForCharacter"),
                postfix: new HarmonyMethod(typeof(VanillaSummonCapacityRuntime), nameof(AfterLimitForCharacter)));
            PatchPrefix(harmony, RegistryType, "AddLocation", nameof(BeforeAddLocation));
            PatchPrefix(harmony, RegistryType, "LimitChanged", nameof(BeforePhysicalLimitChanged));
            PatchPrefix(harmony, typeof(CharacterLimitedLocations), "Unregister", nameof(BeforeUnregister));
            PatchPrefix(harmony, typeof(CharacterLimitedLocations), "HeroSummonLimitChanged",
                nameof(BeforeHeroSummonLimitChanged));
            harmony.Patch(RequireMethod(typeof(CharacterLimitedLocations), "AttachLimitsAfterAllStateChangesAreApplied"),
                prefix: new HarmonyMethod(typeof(VanillaSummonCapacityRuntime), nameof(BeforeAttachLimits)),
                finalizer: new HarmonyMethod(typeof(VanillaSummonCapacityRuntime), nameof(AfterAttachLimits)));
            Type closure = typeof(SkillHeroSummonsLimit)
                .GetNestedType("<>c__DisplayClass0_0", BindingFlags.NonPublic)
                ?? throw new MissingMemberException(typeof(SkillHeroSummonsLimit).FullName,
                    "<>c__DisplayClass0_0");
            harmony.Patch(RequireMethod(closure, "<Definition>b__1"),
                postfix: new HarmonyMethod(typeof(VanillaSummonCapacityRuntime), nameof(AfterCanSpawnSummon)));
        }

        private static bool IsActive
        {
            get
            {
                SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
                // Capacity safety follows the restart-latched mode even if the live feature
                // toggle disables raising. Expanded storage must never become an ungoverned
                // shared pool while existing raised servants are still registered.
                return plugin != null && plugin.KeepVanillaSummonsEffective;
            }
        }

        private static int NativeLimit => Hero.Current == null ? 0
            : Math.Max(0, Hero.Current.HeroStats.SummonLimit.ModifiedInt);

        private static bool IsHeroRegistry(object registry)
        {
            return registry != null && Hero.Current != null
                && ReferenceEquals(OwnerField.GetValue(registry), Hero.Current)
                && (CharacterLimitedLocationType)TypeField.GetValue(registry)
                    == CharacterLimitedLocationType.HeroSummon;
        }

        private static void BeforeSummonInitialize(NpcHeroSummon __instance)
        {
            if (IsActive && __instance != null && !(__instance is NpcHeroPetAlly)
                && __instance.Owner == Hero.Current
                && __instance.Type == CharacterLimitedLocationType.HeroSummon)
            {
                FreshSummons.Add(__instance);
            }
        }

        private static void BeforeSummonRestore(NpcHeroSummon __instance)
        {
            if (__instance != null)
            {
                FreshSummons.Remove(__instance);
            }
        }

        private static void AfterLimitForCharacter(NpcHeroSummon __instance, ref int __result)
        {
            if (!IsActive || __instance == null || __instance is NpcHeroPetAlly
                || __instance.Owner != Hero.Current
                || __instance.Type != CharacterLimitedLocationType.HeroSummon)
            {
                return;
            }
            // This is physical storage only. Keep the hero stat and logical limits native.
            int bodies = 0;
            foreach (NpcHeroSummon summon in World.All<NpcHeroSummon>())
            {
                if (summon != null && !summon.HasBeenDiscarded && summon.Owner == Hero.Current
                    && summon.Type == CharacterLimitedLocationType.HeroSummon)
                {
                    bodies++;
                }
            }
            __result = Math.Max(1, Math.Max(__result, bodies + 1));
        }

        private static bool BeforeAddLocation(object __instance, ICharacterLimitedLocation location)
        {
            if (!IsActive || !IsHeroRegistry(__instance))
            {
                return true;
            }
            OrdinaryPool pool = GetPool(__instance);
            NpcHeroSummon incoming = location as NpcHeroSummon;
            bool fresh = incoming != null && FreshSummons.Remove(incoming);
            if (incoming != null && ServantScopeRuntime.IsVanillaSummon(incoming))
            {
                if (fresh && _restoringRegistries == 0)
                {
                    if (pool.NativeLimit == 0 || pool.Order.Count > pool.NativeLimit)
                    {
                        // Spell admission normally prevents this. A direct external spawn must
                        // not consume a restored overflow host or enter a zero-sized registry.
                        RejectedSummons.Add(incoming);
                        PendingRejections.Add(incoming);
                        SoulAndServicePlugin.Instance.LogWarning(
                            "Rejected a new ordinary summon because native capacity is unavailable; existing summons were preserved.");
                        return false;
                    }
                    if (pool.Order.Count == pool.NativeLimit)
                    {
                        NpcHeroSummon victim = pool.Order[0];
                        pool.Order.RemoveAt(0);
                        DestroyRegisteredVictim(__instance, victim);
                    }
                }
                if (!pool.Order.Contains(incoming))
                {
                    pool.Order.Add(incoming);
                }
            }
            EnsurePhysicalSpace(__instance, 1);
            return true;
        }

        private static void BeforePhysicalLimitChanged(object __instance, ref int __0)
        {
            if (IsActive && IsHeroRegistry(__instance))
            {
                // Shrinking storage must never perform mixed-pool eviction. Logical ordinary
                // shrink is handled before the native stat callback, with normal Destroy calls.
                ICharacterLimitedLocation[] slots = (ICharacterLimitedLocation[])LocationsField.GetValue(__instance);
                int occupied = slots.Length - (int)EmptyField.GetValue(__instance);
                __0 = Math.Max(1, Math.Max(__0, occupied));
            }
        }

        private static void EnsurePhysicalSpace(object registry, int incomingCount)
        {
            ICharacterLimitedLocation[] slots = (ICharacterLimitedLocation[])LocationsField.GetValue(registry);
            int occupied = slots.Length - (int)EmptyField.GetValue(registry);
            int required = Math.Max(1, Math.Max(NativeLimit, occupied + incomingCount));
            if (required > slots.Length)
            {
                ResizeMethod.Invoke(registry, new object[] { required });
            }
        }

        private static OrdinaryPool GetPool(object registry)
        {
            if (!ReferenceEquals(_hero, Hero.Current))
            {
                Pools.Clear();
                _hero = Hero.Current;
            }
            OrdinaryPool pool;
            if (!Pools.TryGetValue(registry, out pool))
            {
                pool = new OrdinaryPool { Hero = Hero.Current, NativeLimit = NativeLimit };
                // Seed from native order when attaching to an already registered host. Further
                // physical growth may reverse that array; it must not reverse this logical pool.
                foreach (ICharacterLimitedLocation location in SnapshotRegistry(registry))
                {
                    NpcHeroSummon summon = location as NpcHeroSummon;
                    if (summon != null && ServantScopeRuntime.IsVanillaSummon(summon))
                    {
                        pool.Order.Add(summon);
                    }
                }
                Pools.Add(registry, pool);
            }
            pool.Order.RemoveAll(summon => summon.HasBeenDiscarded
                || !ServantScopeRuntime.IsVanillaSummon(summon));
            return pool;
        }

        private static List<ICharacterLimitedLocation> SnapshotRegistry(object registry)
        {
            ICharacterLimitedLocation[] slots = (ICharacterLimitedLocation[])LocationsField.GetValue(registry);
            int count = slots.Length - (int)EmptyField.GetValue(registry);
            int oldest = (int)OldestField.GetValue(registry);
            List<ICharacterLimitedLocation> result = new List<ICharacterLimitedLocation>(count);
            for (int index = 0; index < count; index++)
            {
                ICharacterLimitedLocation location = slots[(oldest + index) % slots.Length];
                if (location != null)
                {
                    result.Add(location);
                }
            }
            return result;
        }

        private static bool BeforeUnregister(ICharacterLimitedLocation location)
        {
            NpcHeroSummon summon = location as NpcHeroSummon;
            if (summon != null)
            {
                FreshSummons.Remove(summon);
                foreach (OrdinaryPool pool in Pools.Values)
                {
                    pool.Order.Remove(summon);
                }
                if (RejectedSummons.Remove(summon))
                {
                    return false;
                }
            }
            return true;
        }

        private static void DestroyRegisteredVictim(object registry, NpcHeroSummon victim)
        {
            // Native replacement suppresses the victim's unregister while it overwrites the
            // slot. Do the equivalent through native RemoveLocation, retaining this registry
            // even when it briefly becomes empty. Register then publishes one final count.
            RejectedSummons.Add(victim);
            victim.Destroy();
            RemoveMethod.Invoke(registry, new object[] { victim });
        }

        private static bool BeforeHeroSummonLimitChanged(CharacterLimitedLocations __instance, Stat.StatChange change)
        {
            if (!IsActive || Hero.Current == null
                || !ReferenceEquals(change.stat, Hero.Current.HeroStats.SummonLimit))
            {
                return true;
            }
            IEnumerable registries = (IEnumerable)RegisteredField.GetValue(__instance);
            foreach (object registry in registries)
            {
                if (!IsHeroRegistry(registry))
                {
                    continue;
                }
                OrdinaryPool pool = GetPool(registry);
                int limit = NativeLimit;
                if (_restoringRegistries != 0)
                {
                    // Initial scene registration is reconstruction, not a player limit change.
                    pool.NativeLimit = limit;
                    continue;
                }
                if (limit == pool.NativeLimit)
                {
                    continue;
                }
                pool.NativeLimit = limit;
                List<NpcHeroSummon> victims = new List<NpcHeroSummon>();
                if (change.value < 0.0f && pool.Order.Count > limit)
                {
                    int excess = pool.Order.Count - limit;
                    victims.AddRange(pool.Order.GetRange(0, excess));
                    pool.Order.RemoveRange(0, excess);
                }
                // Native resize keeps newest entries first, including when growing. Mirror
                // that logical order once for the native limit, never for physical growth.
                pool.Order.Reverse();
                victims.Reverse();
                foreach (NpcHeroSummon victim in victims)
                {
                    DestroyRegisteredVictim(registry, victim);
                }
                EnsurePhysicalSpace(registry, 0);
                break;
            }
            // Native's first-owner lookup can accidentally select the pet registry.
            return false;
        }

        private static void BeforeAttachLimits(out bool __state)
        {
            __state = IsActive;
            if (__state)
            {
                // Native rebuilds its registry after domain changes. Do not retain old
                // registry objects or a prior scene's logical ring as a second host.
                Pools.Clear();
                _restoringRegistries++;
            }
        }

        private static Exception AfterAttachLimits(Exception __exception, bool __state)
        {
            if (__state)
            {
                _restoringRegistries--;
            }
            return __exception;
        }

        private static void AfterCanSpawnSummon(ref bool __result)
        {
            if (!__result || !IsActive)
            {
                return;
            }
            int limit = NativeLimit;
            int ordinary = 0;
            foreach (NpcHeroSummon summon in World.All<NpcHeroSummon>())
            {
                if (ServantScopeRuntime.IsVanillaSummon(summon))
                {
                    ordinary++;
                }
            }
            // Preserve native per-item rejection. Full capacity still permits native
            // replacement; restored overflow instead waits for natural attrition.
            if (limit == 0 || ordinary > limit)
            {
                __result = false;
            }
        }

        internal static void Update()
        {
            if (!IsActive && Pools.Count == 0 && FreshSummons.Count == 0
                && RejectedSummons.Count == 0 && PendingRejections.Count == 0)
            {
                return;
            }
            if (!ReferenceEquals(_hero, Hero.Current))
            {
                Pools.Clear();
                _hero = Hero.Current;
            }
            if (PendingRejections.Count != 0)
            {
                NpcHeroSummon[] rejected = PendingRejections.ToArray();
                PendingRejections.Clear();
                foreach (NpcHeroSummon summon in rejected)
                {
                    if (summon != null && !summon.HasBeenDiscarded)
                    {
                        summon.Destroy();
                    }
                }
            }
            if (Time.unscaledTime < _nextPruneAt)
            {
                return;
            }
            _nextPruneAt = Time.unscaledTime + 1.0f;
            FreshSummons.RemoveWhere(summon => summon == null || summon.HasBeenDiscarded);
            RejectedSummons.RemoveWhere(summon => summon == null || summon.HasBeenDiscarded);
            List<object> empty = new List<object>();
            foreach (KeyValuePair<object, OrdinaryPool> entry in Pools)
            {
                if (entry.Value.Hero != Hero.Current || SnapshotRegistry(entry.Key).Count == 0)
                {
                    empty.Add(entry.Key);
                }
            }
            foreach (object registry in empty)
            {
                Pools.Remove(registry);
            }
        }

        internal static void Shutdown()
        {
            Pools.Clear();
            FreshSummons.Clear();
            RejectedSummons.Clear();
            PendingRejections.Clear();
            _hero = null;
            _restoringRegistries = 0;
            _nextPruneAt = 0.0f;
        }

        private static void PatchPrefix(Harmony harmony, Type type, string method, string prefix)
        {
            harmony.Patch(RequireMethod(type, method),
                prefix: new HarmonyMethod(typeof(VanillaSummonCapacityRuntime), prefix));
        }

        private static FieldInfo RequireField(Type type, string name)
        {
            return AccessTools.Field(type, name) ?? throw new MissingFieldException(type.FullName, name);
        }

        private static MethodInfo RequireMethod(Type type, string name)
        {
            return AccessTools.DeclaredMethod(type, name) ?? throw new MissingMethodException(type.FullName, name);
        }
    }
}
