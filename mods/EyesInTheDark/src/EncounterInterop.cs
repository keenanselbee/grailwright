using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;

namespace EyesInTheDark
{
    public static class EyesInTheDarkEncounterApi
    {
        public static int ContractVersion { get { return 1; } }

        public static bool IsPassiveStalker(object candidate)
        {
            EyesInTheDarkPlugin plugin = EyesInTheDarkPlugin.Instance;
            return plugin != null && plugin.CanReceiveEvents
                && plugin.IsPassiveStalker(candidate as NpcElement);
        }
    }

    public sealed partial class EyesInTheDarkPlugin
    {
        internal bool IsPassiveStalker(NpcElement npc)
        {
            return IsFeatureEnabled() && _stalkerRuntime != null
                && _stalkerRuntime.IsPassiveStalker(npc);
        }

        private void OnSummonDamageDealt(DamageOutcome outcome)
        {
            if (IsFeatureEnabled() && outcome.Damage != null
                && SummonOwnership.IsHeroOwned(outcome.AttackerPure as NpcElement, Hero.Current))
                OnDamageDealt(outcome);
        }

        private void OnSummonKill(DamageOutcome outcome)
        {
            if (IsFeatureEnabled() && outcome.Damage != null
                && SummonOwnership.IsHeroOwned(outcome.AttackerPure as NpcElement, Hero.Current))
                OnKill(outcome);
        }
    }
}
