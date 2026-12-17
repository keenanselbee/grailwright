using System;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.Factions;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using BepInEx.Configuration;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private ConfigEntry<float> _damageFromWyrdspawnMultiplier;
        private ConfigEntry<float> _damageToWyrdspawnMultiplier;

        private void BindWyrdspawnBalance()
        {
            _damageFromWyrdspawnMultiplier = Config.Bind(
                "Wyrdspawn", "DamageFromWyrdspawnMultiplier", 1.0f,
                ConfigUi("Health damage from ordinary native Wyrdspawn to you and your owned summons. Multiplies other damage settings. Excludes Wyrdstalkers, Wyrdspirits, tutorial, challenge, ice, and charred variants. Independent of presets; 1 preserves normal damage. Requires Difficulty Modifiers.",
                    "Wyrdspawn", "Damage From Wyrdspawn", 16, 10, new AcceptableValueRange<float>(0.25f, 3.0f)));
            _damageToWyrdspawnMultiplier = Config.Bind(
                "Wyrdspawn", "DamageToWyrdspawnMultiplier", 1.0f,
                ConfigUi("Health damage from you and your owned summons to ordinary native Wyrdspawn. Multiplies other damage settings without changing material effectiveness or Tenacity relief. Excludes Wyrdstalkers, Wyrdspirits, tutorial, challenge, ice, and charred variants. Independent of presets; 1 preserves normal damage. Requires Difficulty Modifiers.",
                    "Wyrdspawn", "Damage To Wyrdspawn", 16, 20, new AcceptableValueRange<float>(0.25f, 3.0f)));
        }

        private void RestoreWyrdspawnSettings(
            Grailwright.Shared.ConfigRecoveryCustomizationProfile profile,
            ref int restoredCount,
            ref int clampedCount)
        {
            RestorePreservedSetting(profile, _damageFromWyrdspawnMultiplier, ref restoredCount, ref clampedCount);
            RestorePreservedSetting(profile, _damageToWyrdspawnMultiplier, ref restoredCount, ref clampedCount);
        }

        private static bool IsOrdinaryWyrdspawnTemplate(string guid)
        {
            // Exact NPCTemplate GUIDs from the native Addressables catalog. Names,
            // broad Wyrd classification, and the containing folder are not admission.
            switch (guid)
            {
                case "3c6f13e6f926144419a6756bbdf7f4f8": // T1
                case "15fd9e7cb719e1a4ba5213d81668b25f": // T2
                case "9a5f80c4ecacdfa4498ff46f80d8d9c8": // T2better
                case "624bf72daf3544c4ab16672a60821470": // T3
                case "08fa854dcdd31b5438dc7d10d1df006d": // T3better
                case "f4c58e6f1d112e345bf40bb721695f08": // T4
                case "b3a3e258ca9aeb749bc97fdfac77d5d0": // T4better
                case "d8342f2ca8c101b4a9a40fc222c70367": // T5
                case "6f2218fc1f18aef429f3b0a88bd46bc2": // T5better
                case "898a15dce07bc9143b88c7cd10519579": // T6
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsOrdinaryHostileWyrdspawn(NpcElement npc, Hero hero)
        {
            return npc != null && !npc.HasBeenDiscarded && !npc.IsSummonOrAlly
                && !SummonOwnership.IsHeroOwned(npc, hero)
                && npc.Template != null && IsOrdinaryWyrdspawnTemplate(npc.Template.GUID)
                && WithFactionUtils.IsHostileToHero(npc);
        }

        private void ApplyWyrdspawnDamageOptions(Damage damage, ref float damageModifier)
        {
            if (damage == null || !DifficultyModifiersAreEnabled()
                || (damage.Type != DamageType.PhysicalHitSource
                    && damage.Type != DamageType.MagicalHitSource
                    && !(damage.IsDamageOverTime && damage.Type == DamageType.Status)))
                return;
            Hero hero = Hero.Current;
            if (hero == null) return;

            NpcElement target = damage.TargetPure as NpcElement;
            // Native DoT keeps its attributable dealer; owner fallback covers projectiles
            // without a direct character source. Never infer ownership from template names.
            NpcElement dealer = (damage.DamageDealerPure ?? damage.Projectile?.Owner) as NpcElement;
            if ((ReferenceEquals(damage.TargetPure, hero) || SummonOwnership.IsHeroOwned(target, hero))
                && IsOrdinaryHostileWyrdspawn(dealer, hero))
                damageModifier *= _damageFromWyrdspawnMultiplier.Value;
            else if (IsOrdinaryHostileWyrdspawn(target, hero) && IsHeroDamageSource(damage, hero))
                damageModifier *= _damageToWyrdspawnMultiplier.Value;
        }
    }
}
