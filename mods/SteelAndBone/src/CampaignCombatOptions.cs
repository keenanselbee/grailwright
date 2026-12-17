using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Stats;
using BepInEx.Configuration;
using HarmonyLib;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private ConfigEntry<float> _ownedSummonIncomingMultiplier;
        private ConfigEntry<float> _ownedSummonOutgoingMultiplier;
        private ConfigEntry<float> _enemyStaminaRegenerationMultiplier;

        private void BindCampaignCombatOptions()
        {
            _ownedSummonIncomingMultiplier = Config.Bind(
                "Preset Values", "OwnedSummonIncomingMultiplier", 1.0f,
                ConfigUi("Additional health damage multiplier for hero-owned summons hit by hostile NPCs. Unrelated allies and non-hostile damage remain unchanged. Changing this value manually selects Custom.", "Preset - Advanced Combat", "Owned Summon Incoming Damage", 15, 60, new AcceptableValueRange<float>(0.25f, 3.0f)));

            _ownedSummonOutgoingMultiplier = Config.Bind(
                "Preset Values", "OwnedSummonOutgoingMultiplier", 1.0f,
                ConfigUi("Additional health damage multiplier for hero-owned summons against hostile NPCs, applied once alongside normal player-owned damage rules. Changing this value manually selects Custom.", "Preset - Advanced Combat", "Owned Summon Outgoing Damage", 15, 70, new AcceptableValueRange<float>(0.25f, 3.0f)));

            _enemyStaminaRegenerationMultiplier = Config.Bind(
                "Preset Values", "EnemyStaminaRegenerationMultiplier", 1.0f,
                ConfigUi("Multiply existing positive hostile NPC stamina regeneration; does not create regeneration where the native rate is zero. Changing this value manually selects Custom.", "Preset - Advanced Combat", "Enemy Stamina Regeneration", 15, 80, new AcceptableValueRange<float>(0.25f, 3.0f)));

        }

        private void PatchCampaignCombatOptions()
        {
            PatchOptionalPostfix(AccessTools.PropertyGetter(typeof(Stat), nameof(Stat.ModifiedValue)),
                typeof(CampaignEnemyRegenerationPatch), nameof(CampaignEnemyRegenerationPatch.Postfix),
                "Stat.ModifiedValue", "Custom hostile stamina regeneration");
        }

        private static bool IsCampaignHostile(NpcElement npc)
        {
            return npc != null && !npc.HasBeenDiscarded && npc.IsAlive && Hero.Current != null
                && !SummonOwnership.IsHeroOwned(npc, Hero.Current)
                && WithFactionUtils.IsHostileToHero(npc);
        }

        private void ApplyOwnedSummonDamageOptions(Damage damage, ref float damageModifier)
        {
            if (damage == null || !DifficultyModifiersAreEnabled()) return;
            NpcElement target = damage.TargetPure as NpcElement;
            NpcElement dealer = damage.DamageDealerPure as NpcElement;
            NpcElement projectileOwner = damage.Projectile?.Owner as NpcElement;
            if (SummonOwnership.IsHeroOwned(target, Hero.Current)
                && (IsCampaignHostile(dealer) || IsCampaignHostile(projectileOwner)))
                damageModifier *= _ownedSummonIncomingMultiplier.Value;
            else if (IsCampaignHostile(target)
                && (SummonOwnership.IsHeroOwned(dealer, Hero.Current)
                    || SummonOwnership.IsHeroOwned(projectileOwner, Hero.Current)))
                damageModifier *= _ownedSummonOutgoingMultiplier.Value;
        }

        private static class CampaignEnemyRegenerationPatch
        {
            public static void Postfix(Stat __instance, ref float __result)
            {
                if (__result <= 0.0f || !(__instance.Owner is NpcElement)) return;
                if (__instance.Type != CharacterStatType.StaminaRegen) return;
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !plugin.DifficultyModifiersAreEnabled()
                    || !IsCampaignHostile((NpcElement)__instance.Owner)) return;
                __result *= plugin._enemyStaminaRegenerationMultiplier.Value;
            }
        }
    }
}
