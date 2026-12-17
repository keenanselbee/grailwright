using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.AI.Utils;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using HarmonyLib;

namespace SoulAndService
{
    internal static class SummonerRuntime
    {
        private static readonly FieldInfo StoryOnDeathField =
            AccessTools.Field(typeof(NpcElement), "<StoryOnDeath>k__BackingField");

        internal static void Patch(Harmony harmony)
        {
            if (StoryOnDeathField == null)
            {
                throw new MissingFieldException(typeof(NpcElement).FullName, "StoryOnDeath");
            }
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(NpcAISummon), "OnFullyInitialized")
                    ?? throw new MissingMethodException(typeof(NpcAISummon).FullName, "OnFullyInitialized"),
                prefix: new HarmonyMethod(typeof(SummonerRuntime), nameof(BeforeChildInitialized)));
            harmony.Patch(
                AccessTools.DeclaredMethod(typeof(NpcHeroSummon), "OnDiscard"),
                prefix: new HarmonyMethod(typeof(SummonerRuntime), nameof(BeforeRootDiscarded)));
        }

        private static bool BeforeChildInitialized(NpcAISummon __instance)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            NpcHeroSummon root;
            if (plugin == null || !plugin.IsEnabled || __instance == null
                || !TryGetRoot(__instance.Owner as NpcElement, false, out root)
                || !ServantScopeRuntime.IsManagedSummon(root))
            {
                return true;
            }
            NpcElement child = __instance.ParentModel;
            if (child == null || child.ParentModel == null)
            {
                return true;
            }
            // Isolate the exact encounter callback before native initialization
            // or any cleanup can cause this child to die.
            if (child.Template != null
                && child.Template.GUID == "58ac84ea5f44a154ebb486723693f8ed"
                && child.StoryOnDeath != null
                && child.StoryOnDeath.GUID == "fee6b0bd3118a5e41a22a84b93a0f308"
                && root.ParentModel.Template != null
                && (root.ParentModel.Template.GUID == "8a709501a390f4141baa2bc4dcfef4ab"
                    || root.ParentModel.Template.GUID == "afe81c0ae17b3f2488f11872c71722cc"))
            {
                StoryOnDeathField.SetValue(child, null);
                if (child.StoryOnDeath != null)
                {
                    child.ParentModel.Discard();
                    plugin.LogWarning("Discarded a dependent summon whose encounter callback could not be isolated.");
                    return false;
                }
            }
            if (!root.IsAlive || root.HasBeenDiscarded)
            {
                child.ParentModel.Discard();
                return false;
            }
            if (!child.HasElement<NpcAlly>())
            {
                // Native ally movement follows the immediate summoner. Keep the
                // existing NpcAISummon owner and NPC summon registry unchanged.
                child.AddElement(new NpcAlly(__instance.Owner));
            }
            return true;
        }

        internal static void OnRootInitialized(NpcHeroSummon summon)
        {
            if (IsRegisteredServant(summon, Hero.Current) && summon.ParentModel != null
                && ServantScopeRuntime.IsManagedSummon(summon))
            {
                ModelExtensions.ListenTo(summon.ParentModel, IAlive.Events.BeforeDeath,
                    () => EndDescendants(summon), summon);
            }
        }

        private static void BeforeRootDiscarded(NpcHeroSummon __instance, bool fromDomainDrop)
        {
            if (!fromDomainDrop && ServantScopeRuntime.IsManagedSummon(__instance))
            {
                EndDescendants(__instance);
            }
        }

        private static void EndDescendants(NpcHeroSummon root)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (plugin == null || root == null
                || (!plugin.IsEnabled && !Grailwright.Shared.BorrowedHeroContext.IsActive))
            {
                return;
            }
            // Snapshot first: native destruction cascades and mutates World.
            List<NpcAISummon> descendants = new List<NpcAISummon>();
            foreach (NpcAISummon child in World.All<NpcAISummon>())
            {
                NpcHeroSummon owner;
                if (child != null && !child.HasBeenDiscarded
                    && TryGetRoot(child.Owner as NpcElement, false, out owner)
                    && ReferenceEquals(owner, root))
                {
                    descendants.Add(child);
                }
            }
            foreach (NpcAISummon child in descendants)
            {
                if (!child.HasBeenDiscarded && child.IsAlive)
                {
                    child.Destroy();
                }
            }
        }
        // Intrinsic combat capability, including alternate weapon mappings. Never
        // infer the price from currently living children or a localized NPC name.
        private static readonly HashSet<string> SummonerTemplates =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "af1ac6847ab7db742bbf7a45f2e3b27c", // Wolf Dryad
                "4449b06bc34b95c48a329caeb9e9ac2a", // Gawain Dryad
                "26cd6f9800dfba240b348211b862039a", // Ice Weaver
                "2295bffda1277d74fa5633143cce3d23", // Banshee
                "b96fece76ca1ec345b6f2fc0695c3cce", // Skeleton Mage
                "b0933c463c64c58409c7fdb8ca73706f", // Tidewraith
                "8c9f2039c1cdcb341b288e67631a8b1b", // Dark Priestess
                "8e0622644ed62f542856d76a0e49284a", // Nivera
                "9c11e5fefd143df498ca8a630541b0e7", // Fallow
                "d7245fe80db33d54fa766b2dd36b27d7", // Ylvren
                "8a709501a390f4141baa2bc4dcfef4ab", // Blood Abomination
                "afe81c0ae17b3f2488f11872c71722cc", // Archspire Blood Abomination
                "7f2a43cfb3a24424386e9f5e4ec951de"  // Torc; eligibility is checked separately
            };

        internal static int GetSlotCost(NpcTemplate template)
        {
            return template != null
                && (template.NpcType == NpcType.MiniBoss
                    || SummonerTemplates.Contains(template.GUID)) ? 2 : 1;
        }

        internal static int GetSlotCost(NpcHeroSummon summon)
        {
            return SoulSalvageRuntime.IsReanimatedMiniboss(summon)
                ? 2
                : GetSlotCost(summon == null || summon.ParentModel == null
                    ? null : summon.ParentModel.Template);
        }

        internal static int GetOccupiedSlots(Hero hero)
        {
            int slots = 0;
            foreach (NpcHeroSummon summon in World.All<NpcHeroSummon>())
            {
                if (IsRegisteredServant(summon, hero)
                    && ServantScopeRuntime.IsManagedSummon(summon))
                {
                    slots += GetSlotCost(summon);
                }
            }
            return slots;
        }

        internal static bool IsRegisteredServant(NpcHeroSummon summon, Hero hero)
        {
            return hero != null && summon != null && !summon.HasBeenDiscarded
                && summon.Owner == hero
                && summon.Type == CharacterLimitedLocationType.HeroSummon;
        }

        internal static bool HasMiniboss(Hero hero)
        {
            foreach (NpcHeroSummon summon in World.All<NpcHeroSummon>())
            {
                if (IsRegisteredServant(summon, hero)
                    && SoulSalvageRuntime.IsReanimatedMiniboss(summon))
                {
                    return true;
                }
            }
            return false;
        }

        internal static string GetCapacityMessage(NpcTemplate template, Hero hero)
        {
            if (template != null && template.NpcType == NpcType.MiniBoss
                && HasMiniboss(hero))
            {
                return "Only one miniboss may serve at a time.";
            }
            int cost = GetSlotCost(template);
            int available = hero == null ? 0 : Math.Max(0,
                SummonRuntime.GetEffectiveSummonLimit(hero.HeroStats.SummonLimit.ModifiedInt)
                    - GetOccupiedSlots(hero));
            return cost.ToString(CultureInfo.InvariantCulture)
                + (cost == 1 ? " summon slot required; " : " summon slots required; ")
                + available.ToString(CultureInfo.InvariantCulture) + " available.";
        }

        internal static string GetSlotHint(NpcTemplate template)
        {
            return GetSlotCost(template) == 2 ? " | Requires 2 summon slots" : string.Empty;
        }

        internal static bool TryGetServingRoot(NpcElement npc, out NpcHeroSummon root)
        {
            return TryGetRoot(npc, true, out root);
        }

        internal static bool TryGetOwnedRoot(NpcElement npc, out NpcHeroSummon root)
        {
            return TryGetRoot(npc, false, out root);
        }

        private static bool TryGetRoot(NpcElement npc, bool requireAlive, out NpcHeroSummon root)
        {
            root = null;
            if (Hero.Current == null)
            {
                return false;
            }
            // Native owners form a short ancestry chain. Bound malformed/cyclic
            // chains without trusting faction membership as proof of ownership.
            for (int depth = 0; depth < 16 && npc != null; depth++)
            {
                if (requireAlive && (npc.HasBeenDiscarded || !npc.IsAlive))
                {
                    return false;
                }
                NpcHeroSummon heroSummon = npc.TryGetElement<NpcHeroSummon>();
                if (heroSummon != null)
                {
                    if (heroSummon.Owner != Hero.Current
                        || heroSummon.Type != CharacterLimitedLocationType.HeroSummon
                        || (requireAlive && heroSummon.HasBeenDiscarded))
                    {
                        return false;
                    }
                    root = heroSummon;
                    return true;
                }
                INpcSummon child = npc.TryGetElement<INpcSummon>();
                npc = child == null ? null : child.Owner as NpcElement;
            }
            return false;
        }
    }
}
