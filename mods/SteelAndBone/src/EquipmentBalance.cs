using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors;
using Awaken.TG.Main.Skills;
using Awaken.TG.Main.Skills.Passives;
using Awaken.TG.Main.Skills.Units.Passives;
using Awaken.TG.Main.Utility.Skills;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Events;
using HarmonyLib;
using Unity.VisualScripting;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private const string DrastusSpearGuid = "083b1a542d1d1b04e9a5c4c27191b5a3";
        private const string WitchglassGuid = "af663e6eb04a6784d97e0c2163c6bdfa";
        private const string GreataxeGuid = "37ff164808e8a1f498fac58db24720ab";
        private const string StormbringerGuid = "d57bd10710dfcc74793f4e8f53468250";
        private const string CatalystMantleGuid = "cba2c1e94f17e2246b5e2955e2bd244f";
        private const string IncreaseStatGraphGuid = "e699a32c4d76b8b48aa933b6586a5bca";
        private const string GreataxeBurnGraphGuid = "47ded88f9b86cbb4494d75c8d2ffa268";
        private const string GreataxeBuildupGraphGuid = "a4472ca1ed562d74086eff6cfed95bcb";
        private const string StormbringerGraphGuid = "ea79cf5e379844f4ca8cce746fa8aa94";
        private const float GreataxeDetonationMultiplier = 1.5f;
        private static readonly Guid GreataxeBurnFractionUnit = new Guid("0cdb7728-f7f3-45fb-8a68-39259a15b653");
        private static readonly Guid GreataxeBuildupFractionUnit = new Guid("ae0a6125-0233-460a-90ff-aaf9eee06280");
        private readonly ConditionalWeakTable<Skill, StormAttackState> _stormAttacks = new ConditionalWeakTable<Skill, StormAttackState>();
        private Hero _equipmentBalanceHero;
        private bool _equipmentBalanceEnabled;

        private void PatchEquipmentBalance()
        {
            _harmony.Patch(AccessTools.Method(typeof(Skill), "GetVariable", new[] { typeof(string), typeof(ICharacter) }),
                postfix: new HarmonyMethod(typeof(EquipmentVariablePatch), "Postfix"));
            Type listener = typeof(PassiveListenerWithPayloadUnit<ICharacter, DamageOutcome>);
            _harmony.Patch(AccessTools.DeclaredMethod(listener, "Listeners"),
                postfix: new HarmonyMethod(typeof(StormListenersPatch), "Postfix"));
            _harmony.Patch(AccessTools.DeclaredMethod(listener, "Trigger", new[] { typeof(GraphReference), typeof(DamageOutcome) }),
                prefix: new HarmonyMethod(typeof(StormTriggerPatch), "Prefix"));
            _harmony.Patch(AccessTools.PropertyGetter(typeof(ExistingItemDescriptor), "ItemDescription"),
                postfix: new HarmonyMethod(typeof(EquipmentDescriptionPatch), "Postfix"));
            _harmony.Patch(AccessTools.Method(typeof(PassiveStatModifier), "TweakFn"),
                prefix: new HarmonyMethod(typeof(WitchglassTweakPatch), "Prefix"));
            _harmony.Patch(AccessTools.Method(typeof(Divide<float>), "Operation", new[] { typeof(Flow) }),
                postfix: new HarmonyMethod(typeof(GreataxeBurnFractionPatch), "Postfix"));
            _harmony.Patch(AccessTools.Method(typeof(GetMember), "Value", new[] { typeof(Flow) }),
                postfix: new HarmonyMethod(typeof(GreataxeBuildupFractionPatch), "Postfix"));
        }

        private void RefreshEquipmentBalance()
        {
            Hero hero = Hero.Current;
            bool active = DifficultyModifiersAreEnabled();
            if (ReferenceEquals(hero, _equipmentBalanceHero) && active == _equipmentBalanceEnabled) return;
            _equipmentBalanceHero = hero;
            _equipmentBalanceEnabled = active;
            hero?.CharacterStats?.DebuffStrength.RecalculateTweaks();
        }

        private static class WitchglassTweakPatch
        {
            private static bool Prefix(PassiveStatModifier __instance, float original, ref float __result)
            {
                Skill skill = __instance.ParentModel;
                if (!IsEquipmentSkill(skill, WitchglassGuid, IncreaseStatGraphGuid)
                    || skill.GetRichEnum("StatEnum") != CharacterStatType.DebuffStrength) return true;
                // Re-evaluate both enabled and native values; the passive's constructor
                // captured its value at equip time, before later config/hero changes.
                float? value = skill.GetVariable("ValueCalculated", skill.Owner);
                if (!value.HasValue) return true;
                __result = __instance.OperationType.Calculate(original, value.Value);
                return false;
            }
        }

        private static bool IsEquipmentSkill(Skill skill, string itemGuid, string graphGuid)
        {
            return skill?.SourceItem?.Template?.GUID == itemGuid && skill.Graph?.GUID == graphGuid;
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
                    || !Instance.DifficultyModifiersAreEnabled()) return;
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
                    || !Instance.DifficultyModifiersAreEnabled() || !(__result is float)) return;
                Skill skill = (flow.stack.machine as ScriptMachineWithSkill)?.Owner;
                if (IsEquipmentSkill(skill, GreataxeGuid, GreataxeBuildupGraphGuid))
                    __result = ClampStatusFraction((float)__result);
            }
        }

        private static class EquipmentVariablePatch
        {
            private static void Postfix(Skill __instance, string __0, ref float? __result)
            {
                if (Instance == null || !Instance.DifficultyModifiersAreEnabled()) return;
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
                else if (IsEquipmentSkill(__instance, StormbringerGuid, StormbringerGraphGuid))
                {
                    if (__0 == "GainDamageMultiplier") __result = 0.0f;
                    else if (__0 == "DamageMultiplier" || __0 == "CalculatedDamageMultiplier") __result = 4.0f;
                }
            }
        }

        private sealed class StormAttackState
        {
            private bool _available;

            public void Begin(bool heavy)
            {
                _available = heavy;
            }

            public bool TryRoll()
            {
                bool available = _available;
                // Consume before entering the native graph: a failed roll counts too.
                _available = false;
                return available;
            }
        }

        private static class StormListenersPatch
        {
            private static void Postfix(PassiveListenerWithPayloadUnit<ICharacter, DamageOutcome> __instance,
                Skill skill, ref IEnumerable<IEventListener> __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !(__instance is OnDamageDealtUnit)
                    || !IsEquipmentSkill(skill, StormbringerGuid, StormbringerGraphGuid)) return;
                var state = new StormAttackState();
                plugin._stormAttacks.Remove(skill);
                plugin._stormAttacks.Add(skill, state);
                __result = WithAttackListener(__result, skill, state);
            }

            private static IEnumerable<IEventListener> WithAttackListener(IEnumerable<IEventListener> native, Skill skill, StormAttackState state)
            {
                foreach (IEventListener listener in native) yield return listener;
                // Return this listener through the native owner so Disable removes it
                // alongside the damage listener. Re-equipping starts with fresh state.
                yield return ModelExtensions.ListenTo(skill.Owner, ICharacter.Events.OnAttackStart,
                    delegate(AttackParameters attack)
                    {
                        if (ReferenceEquals(attack.Item, skill.SourceItem)) state.Begin(attack.IsHeavyAttack);
                    }, skill);
            }
        }

        private static class StormTriggerPatch
        {
            private static bool Prefix(PassiveListenerWithPayloadUnit<ICharacter, DamageOutcome> __instance,
                GraphReference reference, DamageOutcome payload)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !plugin.DifficultyModifiersAreEnabled() || !(__instance is OnDamageDealtUnit)) return true;
                Skill skill = (reference.machine as ScriptMachineWithSkill)?.Owner;
                if (!IsEquipmentSkill(skill, StormbringerGuid, StormbringerGraphGuid)) return true;
                Damage damage = payload.Damage;
                // Match the native eligibility gates before spending the attack's roll.
                if (damage == null || !damage.IsPrimary || !damage.IsHeavyAttack
                    || !ReferenceEquals(damage.Item, skill.SourceItem)) return true;
                StormAttackState state;
                return plugin._stormAttacks.TryGetValue(skill, out state) && state.TryRoll();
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
                else if (item.Template.GUID == GreataxeGuid)
                    __result += "\nHeavy detonation: up to " + (GreataxeDetonationMultiplier * 100.0f).ToString("0.#", CultureInfo.InvariantCulture)
                        + "% weapon damage per consumed status (1 m radius).";
                else if (item.Template.GUID == StormbringerGuid)
                    __result += "\nLightning rolls once per heavy attack, with at most one burst.";
            }
        }
    }
}
