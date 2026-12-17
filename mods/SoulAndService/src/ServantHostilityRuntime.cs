using System;
using Awaken.TG.Main.AI;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using HarmonyLib;

namespace SoulAndService
{
    internal static class ServantHostilityRuntime
    {
        internal static void Patch(Harmony harmony)
        {
            var targeting = AccessTools.Method(typeof(WithFactionUtils), "WantToFight",
                new[] { typeof(NpcElement), typeof(NpcElement) });
            var overrides = AccessTools.Method(typeof(TargetOverrideElement), "GetTarget",
                new[] { typeof(ICharacter) });
            if (targeting == null || overrides == null)
            {
                throw new MissingMethodException("Native servant hostility boundaries changed.");
            }
            harmony.Patch(targeting, postfix: new HarmonyMethod(
                typeof(ServantHostilityRuntime), nameof(AfterWantToFight)));
            harmony.Patch(overrides, postfix: new HarmonyMethod(
                typeof(ServantHostilityRuntime), nameof(AfterGetOverrideTarget)));
        }

        private static bool IsProtectedPair(NpcElement actor, NpcElement target)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (plugin == null || !plugin.IsEnabled || actor == null || target == null)
            {
                return false;
            }
            NpcHeroSummon root;
            bool actorOwned = SummonerRuntime.TryGetServingRoot(actor, out root);
            bool targetOwned = SummonerRuntime.TryGetServingRoot(target, out root);
            return (actorOwned && targetOwned)
                || (actorOwned && !target.IsHostileToHero())
                || (targetOwned && !actor.IsHostileToHero());
        }

        private static void AfterWantToFight(
            NpcElement __0, NpcElement __1, ref bool __result)
        {
            if (__result && IsProtectedPair(__0, __1))
            {
                __result = false;
            }
        }

        private static void AfterGetOverrideTarget(ICharacter __0, ref ICharacter __result)
        {
            // Native overrides bypass ordinary selection and otherwise only check
            // life/discard state. Filter the result without discarding story statuses.
            if (IsProtectedPair(__0 as NpcElement, __result as NpcElement))
            {
                __result = null;
            }
        }

        internal static bool CanOrderAttack(Hero hero, NpcElement target)
        {
            NpcHeroSummon root;
            return hero != null && ReferenceEquals(hero, Hero.Current)
                && target != null && !target.HasBeenDiscarded && target.IsAlive
                && !target.IsUnconscious && target.HasCompletelyInitialized
                && target.HasPerception && target.NpcAI != null && target.NpcAI.Working
                && target.IsHostileToHero() && !target.IsHeroSummon
                && !SummonerRuntime.TryGetServingRoot(target, out root);
        }
    }
}
