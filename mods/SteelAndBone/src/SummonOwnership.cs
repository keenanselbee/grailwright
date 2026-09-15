using System;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.AI.Utils;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;

namespace SteelAndBone
{
    internal static class SummonOwnership
    {
        internal static bool IsHeroOwned(NpcElement npc, Hero hero)
        {
            if (hero == null)
            {
                return false;
            }

            // A bounded native owner chain rejects cycles without allocating a
            // visited set for each hit. Ally/faction membership is not ownership.
            for (int depth = 0; depth < 16 && npc != null; depth++)
            {
                if (npc.HasBeenDiscarded || !npc.IsAlive)
                {
                    return false;
                }
                NpcHeroSummon root = npc.TryGetElement<NpcHeroSummon>();
                if (root != null)
                {
                    return !root.HasBeenDiscarded
                        && root.Type == CharacterLimitedLocationType.HeroSummon
                        && ReferenceEquals(root.Owner, hero);
                }
                INpcSummon summon = npc.TryGetElement<INpcSummon>();
                if (summon == null || summon.HasBeenDiscarded)
                {
                    return false;
                }
                npc = summon.Owner as NpcElement;
            }
            return false;
        }
    }
}
