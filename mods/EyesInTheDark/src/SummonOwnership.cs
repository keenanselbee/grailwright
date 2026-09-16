using System;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.AI.Utils;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;

namespace EyesInTheDark
{
    internal static class SummonOwnership
    {
        internal static bool IsHeroOwned(NpcElement npc, Hero hero)
        {
            if (hero == null || hero.HasBeenDiscarded)
                return false;
            for (int depth = 0; depth < 16 && npc != null; depth++)
            {
                if (npc.HasBeenDiscarded || !npc.IsAlive)
                    return false;
                NpcHeroSummon root = npc.TryGetElement<NpcHeroSummon>();
                if (root != null)
                    return !root.HasBeenDiscarded
                        && root.Type == CharacterLimitedLocationType.HeroSummon
                        && ReferenceEquals(root.Owner, hero);
                INpcSummon child = npc.TryGetElement<INpcSummon>();
                if (child == null || child.HasBeenDiscarded)
                    return false;
                npc = child.Owner as NpcElement;
            }
            return false;
        }
    }
}
