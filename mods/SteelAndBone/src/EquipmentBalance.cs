using System;
using System.Globalization;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Skills;
using Awaken.TG.Main.Skills.Passives;
using Awaken.TG.Main.Utility.Skills;
using BepInEx.Configuration;
using HarmonyLib;
using Unity.VisualScripting;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private const string DrastusSpearGuid = "083b1a542d1d1b04e9a5c4c27191b5a3";
        private const string WitchglassGuid = "af663e6eb04a6784d97e0c2163c6bdfa";
        private const string GreataxeGuid = "37ff164808e8a1f498fac58db24720ab";
        private const string CatalystMantleGuid = "cba2c1e94f17e2246b5e2955e2bd244f";
        private const string UndertowGuid = "d914fc53933f8634f86bc518b6d279e1";
        private const string LegacyUndertowGuid = "ad9884e67e0e27a46ba79b67502f74dd";
        private const string AnchorGuid = "26f781968b8edda48994fd38f5b28882";
        private const string LightningGuid = "c16d865e5109cdd49a185d81393421cf";
        private const string StatConversionGraphGuid = "5b62d967456f0e040aace9179c247ca2";
        private const string LightningGraphGuid = "ea79cf5e379844f4ca8cce746fa8aa94";
        private const string IncreaseStatGraphGuid = "e699a32c4d76b8b48aa933b6586a5bca";
        private const string DualWieldStatGraphGuid = "94249f937e6730c469fd6b60928bbcb5";
        private const string PercevalGauntletsGuid = "4323309a65bea5641b0ffe6ab7a53c24";
        private const string PercevalTunicGuid = "2ce633449acda5a48a11bc079ae9c855";
        private const string PercevalBootsGuid = "e120c9ca30eda334791a7b0fbed33afc";
        private const string PercevalHeadpieceGuid = "21fe317dd037a0645ba91f3e67966cc5";
        private const string PercevalDressGuid = "c02c53d0ad5e91a47a6daf0eb50e853b";
        private const string GreataxeBurnGraphGuid = "47ded88f9b86cbb4494d75c8d2ffa268";
        private const string GreataxeBuildupGraphGuid = "a4472ca1ed562d74086eff6cfed95bcb";
        private const float GreataxeDetonationMultiplier = 1.5f;
        private static readonly Guid GreataxeBurnFractionUnit = new Guid("0cdb7728-f7f3-45fb-8a68-39259a15b653");
        private static readonly Guid GreataxeBuildupFractionUnit = new Guid("ae0a6125-0233-460a-90ff-aaf9eee06280");
        private Hero _equipmentBalanceHero;
        private bool _equipmentBalanceEnabled;
        private float _equipmentSneakValue;
        private ConfigEntry<bool> _enableItemTweaks;

        private bool ItemTweaksAreEnabled()
        {
            return DifficultyModifiersAreEnabled() && _enableItemTweaks != null && _enableItemTweaks.Value;
        }

        private void PatchEquipmentBalance()
        {
            PatchArcheryBalance();
            PatchTalentBalance();
            _harmony.Patch(AccessTools.Method(typeof(Skill), "GetVariable", new[] { typeof(string), typeof(ICharacter) }),
                postfix: new HarmonyMethod(typeof(EquipmentVariablePatch), "Postfix"));
            _harmony.Patch(AccessTools.PropertyGetter(typeof(ExistingItemDescriptor), "ItemDescription"),
                postfix: new HarmonyMethod(typeof(EquipmentDescriptionPatch), "Postfix"));
            _harmony.Patch(AccessTools.Method(typeof(PassiveStatModifier), "TweakFn"),
                prefix: new HarmonyMethod(typeof(WitchglassTweakPatch), "Prefix"));
            _harmony.Patch(AccessTools.PropertyGetter(typeof(ItemStat), "ModifiedValue"),
                postfix: new HarmonyMethod(typeof(AnchorCriticalPatch), "Postfix"));
            _harmony.Patch(AccessTools.Method(typeof(Divide<float>), "Operation", new[] { typeof(Flow) }),
                postfix: new HarmonyMethod(typeof(GreataxeBurnFractionPatch), "Postfix"));
            _harmony.Patch(AccessTools.Method(typeof(GetMember), "Value", new[] { typeof(Flow) }),
                postfix: new HarmonyMethod(typeof(GreataxeBuildupFractionPatch), "Postfix"));
        }

        private void RefreshEquipmentBalance()
        {
            Hero hero = Hero.Current;
            bool active = ItemTweaksAreEnabled();
            float sneakValue = hero?.HeroStats?.SneakDamageMultiplier.ModifiedValue ?? 0.0f;
            bool stateChanged = !ReferenceEquals(hero, _equipmentBalanceHero) || active != _equipmentBalanceEnabled;
            if (!stateChanged && sneakValue == _equipmentSneakValue) return;
            _equipmentBalanceHero = hero;
            _equipmentBalanceEnabled = active;
            _equipmentSneakValue = sneakValue;
            if (stateChanged)
            {
                hero?.CharacterStats?.DebuffStrength.RecalculateTweaks();
                hero?.CharacterStats?.RangedDamageMultiplier.RecalculateTweaks();
                hero?.CharacterStats?.StaminaUsageMultiplier.RecalculateTweaks();
                hero?.CharacterStats?.ManaShield.RecalculateTweaks();
                hero?.CharacterStats?.MeleeDamageMultiplier.RecalculateTweaks();
                hero?.HeroStats?.BowDrawSpeed.RecalculateTweaks();
                hero?.HeroStats?.RangedCriticalChance.RecalculateTweaks();
                hero?.HeroStats?.WeakSpotDamageMultiplier.RecalculateTweaks();
            }
            // The native stat-conversion refresh can replace its listening passive.
            // Keep an equipped vest current after later changes to sneak damage too.
            hero?.HeroStats?.CriticalDamageMultiplier.RecalculateTweaks();
        }

        private void ShutdownEquipmentBalance()
        {
            ShutdownTalentBalance();
        }

        private static class WitchglassTweakPatch
        {
            private static bool Prefix(PassiveStatModifier __instance, float original, ref float __result)
            {
                Skill skill = __instance.ParentModel;
                string variable;
                if (IsEquipmentSkill(skill, WitchglassGuid, IncreaseStatGraphGuid)
                    && skill.GetRichEnum("StatEnum") == CharacterStatType.DebuffStrength)
                    variable = "ValueCalculated";
                else if (IsUndertowConversion(skill)) variable = "StatCalculated";
                else if (TryGetArcheryEquipmentBonus(skill, out _, out _)) variable = "ValueCalculated";
                else if (TryGetPercevalEquipmentBonus(skill, out _, out _)) variable = "ValueCalculated";
                else if (IsCorpsebinderStaminaSkill(skill)) variable = "ValueCalculated";
                else if (IsFleetshotDrawStatus(skill)) variable = "AddValue";
                else return true;
                // Re-evaluate both enabled and native values; the passive's constructor
                // captured its value at equip time, before later config/hero changes.
                float? value = skill.GetVariable(variable, skill.Owner);
                if (!value.HasValue) return true;
                // The native decrease-stat graph negates this computed amount before adding its passive.
                if (IsCorpsebinderStaminaSkill(skill)) value = -value;
                __result = __instance.OperationType.Calculate(original, value.Value);
                return false;
            }
        }

        private static bool IsEquipmentSkill(Skill skill, string itemGuid, string graphGuid)
        {
            return skill?.SourceItem?.Template?.GUID == itemGuid && skill.Graph?.GUID == graphGuid;
        }

        private static bool TryGetPercevalEquipmentBonus(Skill skill, out float value, out float gain)
        {
            value = gain = 0.0f;
            string item = skill?.SourceItem?.Template?.GUID;
            if (item != PercevalGauntletsGuid && item != PercevalTunicGuid
                && item != PercevalBootsGuid && item != PercevalHeadpieceGuid
                && item != PercevalDressGuid) return false;
            if (skill.Graph?.GUID == IncreaseStatGraphGuid
                && skill.GetRichEnum("StatEnum") == CharacterStatType.ManaShield)
            {
                value = item == PercevalTunicGuid ? 0.15f
                    : item == PercevalGauntletsGuid || item == PercevalBootsGuid ? 0.075f : 0.10f;
                return true;
            }
            if (skill.Graph?.GUID == DualWieldStatGraphGuid
                && skill.GetRichEnum("StatEnum") == CharacterStatType.MeleeDamageMultiplier)
            {
                value = item == PercevalTunicGuid ? 0.20f : 0.10f;
                gain = item == PercevalTunicGuid ? 0.01f : 0.005f;
                return true;
            }
            return false;
        }

        private static bool IsUndertowConversion(Skill skill)
        {
            return (IsEquipmentSkill(skill, UndertowGuid, StatConversionGraphGuid)
                || IsEquipmentSkill(skill, LegacyUndertowGuid, StatConversionGraphGuid))
                && skill.GetRichEnum("ModifiedStat") == HeroStatType.CriticalDamageMultiplier
                && skill.GetRichEnum("ReferencedStat") == HeroStatType.SneakDamageMultiplier;
        }

        private static class AnchorCriticalPatch
        {
            private static void Postfix(ItemStat __instance, ref float __result)
            {
                if (Instance == null || !Instance.ItemTweaksAreEnabled()
                    || __instance.Type != ItemStatType.CriticalDamageMultiplier) return;
                Item item = __instance.Owner as Item;
                if (item?.Template?.GUID == AnchorGuid) __result -= 1.0f;
            }
        }

        private static float ClampStatusFraction(float value)
        {
            if (float.IsNaN(value) || value <= 0.0f) return 0.0f;
            return value >= 1.0f ? 1.0f : value;
        }

        private static class GreataxeBurnFractionPatch
        {
            private static void Postfix(Divide<float> __instance, Flow flow, ref float __result)
            {
                if (__instance.guid != GreataxeBurnFractionUnit || Instance == null
                    || !Instance.ItemTweaksAreEnabled()) return;
                Skill skill = (flow.stack.machine as ScriptMachineWithSkill)?.Owner;
                if (IsEquipmentSkill(skill, GreataxeGuid, GreataxeBurnGraphGuid))
                    __result = ClampStatusFraction(__result);
            }
        }

        private static class GreataxeBuildupFractionPatch
        {
            private static void Postfix(GetMember __instance, Flow flow, ref object __result)
            {
                if (__instance.guid != GreataxeBuildupFractionUnit || Instance == null
                    || !Instance.ItemTweaksAreEnabled() || !(__result is float)) return;
                Skill skill = (flow.stack.machine as ScriptMachineWithSkill)?.Owner;
                if (IsEquipmentSkill(skill, GreataxeGuid, GreataxeBuildupGraphGuid))
                    __result = ClampStatusFraction((float)__result);
            }
        }

        private static class EquipmentVariablePatch
        {
            private static void Postfix(Skill __instance, string __0, ref float? __result)
            {
                // Status overrides are captured when dashing. Resolve both states so an existing buff
                // restores immediately when disabled, without restarting or extending its duration.
                if (__0 == "AddValue" && IsFleetshotDrawStatus(__instance))
                    __result = Instance != null && Instance.ItemTweaksAreEnabled() ? 0.40f : 0.75f;
                if (Instance == null || !Instance.ItemTweaksAreEnabled()) return;
                ApplyArcheryVariable(__instance, __0, ref __result);
                float percevalValue, percevalGain;
                if (TryGetPercevalEquipmentBonus(__instance, out percevalValue, out percevalGain))
                {
                    if (__0 == "ModifyValue") __result = percevalValue;
                    else if (__0 == "GainValue" || __0 == "ValueGain") __result = percevalGain;
                }
                if (IsEquipmentSkill(__instance, DrastusSpearGuid, PoisonRingGraphGuid))
                {
                    if (__0 == "BonusDamageGain") __result = 0.0f;
                    else if (__0 == "BonusDamageMultiplier" || __0 == "BonusDamageCalculated") __result = 0.5f;
                }
                else if (IsEquipmentSkill(__instance, WitchglassGuid, IncreaseStatGraphGuid)
                    && __instance.GetRichEnum("StatEnum") == CharacterStatType.DebuffStrength)
                {
                    // The same item and graph also carry the wearer's duration penalty.
                    if (__0 == "GainValue") __result = 0.0f;
                    else if (__0 == "ModifyValue" || __0 == "ValuePreCalculated" || __0 == "ValueCalculated") __result = 0.25f;
                }
                else if (IsEquipmentSkill(__instance, GreataxeGuid, GreataxeBurnGraphGuid)
                    || IsEquipmentSkill(__instance, GreataxeGuid, GreataxeBuildupGraphGuid))
                {
                    if (__0 == "MaxDamageGain") __result = 0.0f;
                    else if (__0 == "MaxDamageMultiplier" || __0 == "MaxDamageCalculated") __result = GreataxeDetonationMultiplier;
                }
                else if (IsEquipmentSkill(__instance, LightningGuid, LightningGraphGuid))
                {
                    if (__0 == "GainDamageMultiplier") __result = 0.0f;
                    else if (__0 == "DamageMultiplier" || __0 == "CalculatedDamageMultiplier") __result = 1.2f;
                }
                else if (IsUndertowConversion(__instance))
                {
                    if (__0 == "StatMultiplierGain") __result = 0.0f;
                    else if (__0 == "StatMultiplier" || __0 == "StatPreCalculated") __result = 0.5f;
                    else if (__0 == "StatForDescription") __result = 50.0f;
                    else if (__0 == "StatCalculated" && __result.HasValue)
                        __result = Math.Min(__result.Value, 2.0f);
                }
            }
        }

        private static class EquipmentDescriptionPatch
        {
            private static void Postfix(ExistingItemDescriptor __instance, ref string __result)
            {
                SteelAndBonePlugin plugin = Instance;
                Item item = __instance.ExistingItem;
                if (plugin == null || !plugin.DifficultyModifiersAreEnabled() || item?.Template == null) return;
                if (item.Template.GUID == CatalystMantleGuid)
                {
                    foreach (Skill skill in item.ItemEffectsSkills)
                    {
                        if (!IsEquipmentSkill(skill, CatalystMantleGuid, IncreaseStatGraphGuid)
                            || skill.GetRichEnum("StatEnum") != HeroStatType.OutgoingBuildupMultiplier) continue;
                        float? value = skill.GetVariable("ValueCalculated", Hero.Current);
                        if (value.HasValue)
                            __result += "\n" + HeroStatType.OutgoingBuildupMultiplier.DisplayName.ToString() + ": +"
                                + (value.Value * 100.0f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
                        break;
                    }
                }
                else if (!plugin.ItemTweaksAreEnabled()) return;
                else if (item.Template.GUID == GreataxeGuid)
                    __result += "\nHeavy detonation: up to " + (GreataxeDetonationMultiplier * 100.0f).ToString("0.#", CultureInfo.InvariantCulture)
                        + "% weapon damage per consumed status (1 m radius).";
                else if (item.Template.GUID == UndertowGuid || item.Template.GUID == LegacyUndertowGuid)
                    __result += "\nSneak-to-critical conversion supplies at most +200% critical damage before other stat multipliers.";
                else if (item.Template.GUID == AnchorGuid)
                    __result += "\nItem Tweaks reduces this weapon's intrinsic critical damage bonus from +200% to +100%.";
            }
        }
    }
}
