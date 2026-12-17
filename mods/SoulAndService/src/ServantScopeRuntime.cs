using System;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Heroes;

namespace SoulAndService
{
    internal static class ServantScopeRuntime
    {
        // Lifecycle identity deliberately does not require a living, fully
        // initialized NPC. Native Init and discard callbacks need it too.
        internal static bool IsManagedSummon(NpcHeroSummon summon)
        {
            if (summon == null || summon is NpcHeroPetAlly
                || Hero.Current == null || !ReferenceEquals(summon.Ally, Hero.Current))
                return false;
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (plugin == null || !plugin.KeepVanillaSummonsEffective)
                return true;
            return (summon.ParentModel != null
                    && TransientServantSaveRuntime.IsRaisedCopy(summon.Location))
                || SoulSalvageRuntime.HasRaisedProvenance(summon);
        }

        internal static bool IsVanillaSummon(NpcHeroSummon summon)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            return plugin != null && plugin.KeepVanillaSummonsEffective
                && summon != null && !(summon is NpcHeroPetAlly)
                && Hero.Current != null && ReferenceEquals(summon.Ally, Hero.Current)
                && !IsManagedSummon(summon);
        }
    }
}
