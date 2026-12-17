using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Development.Talents;
using Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Skills;
using Awaken.TG.Main.Skills.Units.Passives;
using Awaken.TG.Main.Utility.Skills;
using Awaken.TG.VisualScripts.Units.Utils;
using HarmonyLib;
using Unity.VisualScripting;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private const string BestOffenseTalentGuid = "400cd277bbcc15b4dbca53e11747ef5c";
        private const string BestOffenseGraphGuid = "e3d919df2c6ac1d43bef2082226d8807";
        private const string RespiteTalentGuid = "eff9b527060186948b916f6c7250c371";
        private const string RespiteGraphGuid = "3eeca72ba85ad934c9d7ec1d1a071926";
        private const string FledgelingGarbGuid = "4066d05b1855e4d4b85c9ea8ebd71281";
        private const string CrowGarbGuid = "a506079ce861234469da8d50c3ff2659";
        private const string GarbReturnGraphGuid = "0ca1671654218694fad03deeb1e5bf11";
        private static readonly Guid GarbAmountUnit = new Guid("9b1016a6-d6ac-4d35-a112-43b68aaf523e");
        private static readonly MethodInfo BestOffenseNativeTrigger = AccessTools.DeclaredMethod(
            typeof(PassiveListenerWithPayloadUnit<ICharacter, Damage>), "Trigger",
            new[] { typeof(GraphReference), typeof(Damage) });
        private static readonly MethodInfo GarbPayloadGetter = AccessTools.Method(typeof(Flow), "GetValue",
            new[] { typeof(ValueOutput) });
        private ConditionalWeakTable<Hero, BestOffenseListener> _bestOffenseListeners
            = new ConditionalWeakTable<Hero, BestOffenseListener>();
        private ConditionalWeakTable<Damage, BestOffensePacket> _bestOffensePackets
            = new ConditionalWeakTable<Damage, BestOffensePacket>();
        private bool _talentBalanceReady;
        [ThreadStatic] private static Damage _talentLateDamage;
        [ThreadStatic] private static GarbInvocation _garbInvocation;

        private sealed class BestOffenseListener
        {
            internal Skill Skill;
            internal PassiveListenerWithPayloadUnit<ICharacter, Damage> Unit;
            internal GraphReference Reference;
        }

        private sealed class BestOffensePacket
        {
            internal bool Processed;
        }

        private sealed class GarbInvocation
        {
            internal Skill Skill;
            internal DamageOutcome Outcome;
        }

        private void PatchTalentBalance()
        {
            if (BestOffenseNativeTrigger == null || GarbPayloadGetter == null)
                throw new InvalidOperationException("Required native talent graph trigger or payload getter is unavailable.");
            _harmony.Patch(AccessTools.Method(typeof(PassiveListenerUnit), "Enable", new[] { typeof(Skill), typeof(Flow) }),
                postfix: new HarmonyMethod(typeof(BestOffenseRegistrationPatch), "Postfix"));
            _harmony.Patch(AccessTools.Method(typeof(PassiveListenerUnit), "Disable", new[] { typeof(Skill), typeof(Flow) }),
                prefix: new HarmonyMethod(typeof(BestOffenseDisablePatch), "Prefix"));
            _harmony.Patch(AccessTools.Method(typeof(HealthElement), "BeforeHealthDecreaseEvents", new[] { typeof(Damage) }),
                prefix: new HarmonyMethod(typeof(TalentLateDamagePatch), "Prefix"),
                finalizer: new HarmonyMethod(typeof(TalentLateDamagePatch), "Finalizer"));
            _harmony.Patch(AccessTools.Method(typeof(HealthElement), "OnDamage", new[] { typeof(Damage) }),
                transpiler: new HarmonyMethod(typeof(BestOffenseEarlyPatch), "Transpiler"));
            _harmony.Patch(AccessTools.Method(typeof(Skill), "GetVariable", new[] { typeof(string), typeof(ICharacter) }),
                postfix: new HarmonyMethod(typeof(BalancedTalentVariablePatch), "Postfix"));
            _harmony.Patch(AccessTools.DeclaredMethod(typeof(PassiveListenerUnit),
                    "Trigger", new[] { typeof(AutoDisposableFlow), typeof(uint) }),
                prefix: new HarmonyMethod(typeof(GarbInvocationPatch), "Prefix"),
                finalizer: new HarmonyMethod(typeof(GarbInvocationPatch), "Finalizer"));
            _harmony.Patch(AccessTools.Method(typeof(GetMember), "Value", new[] { typeof(Flow) }),
                postfix: new HarmonyMethod(typeof(GarbAmountPatch), "Postfix"));
            _harmony.Patch(AccessTools.Method(typeof(Stat), "IncreaseBy", new[] { typeof(float), typeof(ContractContext) }),
                prefix: new HarmonyMethod(typeof(GarbReturnLimitPatch), "Prefix"));
            _harmony.Patch(AccessTools.Method(typeof(TalentTemplate.Level), "Description", new[] { typeof(Talent), typeof(int) }),
                postfix: new HarmonyMethod(typeof(BalancedTalentDescriptionPatch), "Postfix"));
            _harmony.Patch(AccessTools.PropertyGetter(typeof(ExistingItemDescriptor), "ItemDescription"),
                postfix: new HarmonyMethod(typeof(GarbDescriptionPatch), "Postfix"));
            _talentBalanceReady = true;
        }

        private void ShutdownTalentBalance()
        {
            _talentBalanceReady = false;
            _bestOffenseListeners = new ConditionalWeakTable<Hero, BestOffenseListener>();
            _bestOffensePackets = new ConditionalWeakTable<Damage, BestOffensePacket>();
        }

        private bool TalentBalanceIsEnabled()
        {
            return _talentBalanceReady && ItemTweaksAreEnabled();
        }

        private static bool IsTalentSkill(Skill skill, string talentGuid, string graphGuid)
        {
            return skill?.Graph?.GUID == graphGuid && skill.ParentModel is Talent talent
                && talent.Template?.GUID == talentGuid;
        }

        private static bool IsGarbReturnSkill(Skill skill)
        {
            string guid = skill?.SourceItem?.Template?.GUID;
            return (guid == FledgelingGarbGuid || guid == CrowGarbGuid)
                && skill.Graph?.GUID == GarbReturnGraphGuid
                && skill.GetRichEnum("StatEnum") == CharacterStatType.Stamina;
        }

        private static bool IsPrimaryMeleeStrike(Damage damage, Hero hero)
        {
            return damage != null && ReferenceEquals(damage.DamageDealerPure, hero)
                && damage.IsPrimary && !damage.IsDamageOverTime && damage.Item != null && damage.Item.IsMelee;
        }

        private static class BestOffenseRegistrationPatch
        {
            private static void Postfix(PassiveListenerUnit __instance, Skill skill, Flow flow)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !(__instance is BeforeDamageDealtUnit unit) || !(skill.Owner is Hero hero)
                    || !IsTalentSkill(skill, BestOffenseTalentGuid, BestOffenseGraphGuid)) return;
                // Cache only after successful Enable has created its listener data and bitmask.
                // No additional listener is registered; native Enable/Disable owns the graph lifecycle.
                plugin._bestOffenseListeners.Remove(hero);
                plugin._bestOffenseListeners.Add(hero, new BestOffenseListener
                {
                    Skill = skill, Unit = unit, Reference = flow.stack.AsReference()
                });
            }
        }

        private static class BestOffenseDisablePatch
        {
            private static void Prefix(PassiveListenerUnit __instance, Skill skill)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !(skill?.Owner is Hero hero)
                    || !plugin._bestOffenseListeners.TryGetValue(hero, out BestOffenseListener listener)
                    || !ReferenceEquals(listener.Unit, __instance) || !ReferenceEquals(listener.Skill, skill)) return;
                // Trigger itself does not test enabled state; Disable disposes its graph listener data.
                plugin._bestOffenseListeners.Remove(hero);
            }
        }

        private static float CalculateMultiplierWithBestOffense(DamageTypeDataBase data, ref Damage damage, IAlive target)
        {
            SteelAndBonePlugin plugin = Instance;
            Hero hero = Hero.Current;
            if (plugin != null && hero != null && plugin.TalentBalanceIsEnabled()
                && IsPrimaryMeleeStrike(damage, hero)
                && plugin._bestOffenseListeners.TryGetValue(hero, out BestOffenseListener listener)
                && listener.Skill.IsLearned && !listener.Skill.HasBeenDiscarded
                && ReferenceEquals(listener.Skill.Owner, hero))
            {
                BestOffensePacket packet = plugin._bestOffensePackets.GetValue(damage, key => new BestOffensePacket());
                if (!packet.Processed)
                {
                    packet.Processed = true;
                    Damage previousLateDamage = _talentLateDamage;
                    _talentLateDamage = null;
                    try
                    {
                        // Invoke without detouring the closed generic Trigger method: Mono can share its body
                        // with other specializations. A nested hit must not inherit its caller's late-event scope.
                        BestOffenseNativeTrigger.Invoke(listener.Unit, new object[] { listener.Reference, damage });
                    }
                    finally
                    {
                        _talentLateDamage = previousLateDamage;
                    }
                }
            }
            return data.CalculateMultiplier(ref damage, target);
        }

        private static class BestOffenseEarlyPatch
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                MethodInfo original = AccessTools.Method(typeof(DamageTypeDataBase), "CalculateMultiplier",
                    new[] { typeof(Damage).MakeByRefType(), typeof(IAlive) });
                MethodInfo replacement = AccessTools.Method(typeof(SteelAndBonePlugin), nameof(CalculateMultiplierWithBestOffense));
                var result = new List<CodeInstruction>(instructions);
                int count = 0;
                foreach (CodeInstruction instruction in result)
                {
                    if (!instruction.Calls(original)) continue;
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    count++;
                }
                if (count != 1) throw new InvalidOperationException("Expected one native OnDamage type/armor calculation for The Best Offense.");
                return result;
            }
        }

        private static class TalentLateDamagePatch
        {
            private static void Prefix(Damage damage, out Damage __state)
            {
                __state = _talentLateDamage;
                _talentLateDamage = damage;
            }

            private static Exception Finalizer(Exception __exception, Damage __state)
            {
                _talentLateDamage = __state;
                return __exception;
            }
        }

        private static float ClampStaminaReturn(Hero hero, float amount)
        {
            float maximum = hero.CharacterStats.MaxStamina.ModifiedValue;
            float current = hero.CharacterStats.Stamina.ModifiedValue;
            if (float.IsNaN(amount) || amount <= 0.0f || float.IsNaN(maximum) || float.IsInfinity(maximum)
                || float.IsNaN(current) || maximum <= current) return 0.0f;
            return Math.Min(amount, Math.Max(0.0f, maximum - current));
        }

        private static class BalancedTalentVariablePatch
        {
            private static void Postfix(Skill __instance, string __0, ref float? __result)
            {
                SteelAndBonePlugin plugin = Instance;
                if (plugin == null || !plugin._talentBalanceReady || Hero.Current == null
                    || !ReferenceEquals(__instance.Owner, Hero.Current)) return;
                if (__0 == "ValueMultiplier" && _talentLateDamage != null
                    && IsTalentSkill(__instance, BestOffenseTalentGuid, BestOffenseGraphGuid))
                {
                    bool processed = plugin._bestOffensePackets.TryGetValue(_talentLateDamage, out BestOffensePacket packet)
                        && packet.Processed;
                    bool excluded = plugin.TalentBalanceIsEnabled()
                        && ReferenceEquals(_talentLateDamage.DamageDealerPure, Hero.Current)
                        && !IsPrimaryMeleeStrike(_talentLateDamage, Hero.Current);
                    // Zero only this exact graph's late amount; no saved variables or shared assets change.
                    if (processed || excluded) __result = 0.0f;
                }
                else if (__0 == "StatValue" && plugin.TalentBalanceIsEnabled()
                    && IsTalentSkill(__instance, RespiteTalentGuid, RespiteGraphGuid)
                    && __instance.GetRichEnum("Stat") == CharacterStatType.Stamina)
                    __result = ClampStaminaReturn(Hero.Current, Hero.Current.CharacterStats.MaxStamina.ModifiedValue * 0.25f);
            }
        }

        private static class GarbInvocationPatch
        {
            private static void Prefix(PassiveListenerUnit __instance, AutoDisposableFlow flow, out GarbInvocation __state)
            {
                __state = _garbInvocation;
                // Clear an outer invocation while another listener runs, even when it is unrelated.
                _garbInvocation = null;
                Skill skill = (flow.flow.stack.machine as ScriptMachineWithSkill)?.Owner;
                if (__instance is OnDamageDealtUnit && Instance != null && Instance.TalentBalanceIsEnabled()
                    && ReferenceEquals(skill?.Owner, Hero.Current) && IsGarbReturnSkill(skill))
                    _garbInvocation = new GarbInvocation
                    {
                        Skill = skill,
                        Outcome = (DamageOutcome)GarbPayloadGetter.Invoke(flow.flow, new object[] { __instance.valueOutputs["TPayload"] })
                    };
            }

            private static Exception Finalizer(Exception __exception, GarbInvocation __state)
            {
                _garbInvocation = __state;
                return __exception;
            }
        }

        private static class GarbAmountPatch
        {
            private static void Postfix(GetMember __instance, Flow flow, ref object __result)
            {
                if (__instance.guid != GarbAmountUnit || _garbInvocation == null
                    || !ReferenceEquals((flow.stack.machine as ScriptMachineWithSkill)?.Owner, _garbInvocation.Skill)) return;
                float actual = _garbInvocation.Outcome.FinalAmount;
                __result = float.IsNaN(actual) ? 0.0f : Math.Max(0.0f, actual);
            }
        }

        private static class GarbReturnLimitPatch
        {
            private static void Prefix(Stat __instance, ref float __0)
            {
                Hero hero = Hero.Current;
                if (_garbInvocation != null && ReferenceEquals(_garbInvocation.Skill.Owner, hero)
                    && ReferenceEquals(__instance, hero?.CharacterStats?.Stamina))
                    __0 = ClampStaminaReturn(hero, __0);
            }
        }

        private static float? TalentDescriptionVariable(TalentTemplate.Level level, string graph, string variable)
        {
            foreach (SkillReference skill in level.Skills)
            {
                if (skill.skillGraphRef?.GUID != graph) continue;
                foreach (SkillVariable value in skill.variables)
                    if (value.name == variable) return value.value;
            }
            return null;
        }

        private static class BalancedTalentDescriptionPatch
        {
            private static void Postfix(TalentTemplate.Level __instance, Talent talent, ref string __result)
            {
                if (Instance == null || !Instance.TalentBalanceIsEnabled() || talent?.Template == null) return;
                if (talent.Template.GUID == BestOffenseTalentGuid)
                {
                    float? coefficient = TalentDescriptionVariable(__instance, BestOffenseGraphGuid, "ValueMultiplier");
                    if (coefficient.HasValue)
                        __result = "Primary melee strikes gain armor-based damage using the native "
                            + (coefficient.Value * 100.0f).ToString("0.#", CultureInfo.InvariantCulture)
                            + "% armor coefficient and native normalization, applied before target defenses and subsequent damage modifiers. Secondary effects do not gain this damage.";
                }
                else if (talent.Template.GUID == RespiteTalentGuid)
                {
                    float? chance = TalentDescriptionVariable(__instance, RespiteGraphGuid, "Chance");
                    if (chance.HasValue)
                        __result = "Critical hits have a " + (chance.Value * 100.0f).ToString("0.#", CultureInfo.InvariantCulture)
                            + "% chance to restore 25% of your maximum stamina, up to missing stamina.";
                }
            }
        }

        private static class GarbDescriptionPatch
        {
            private static void Postfix(ExistingItemDescriptor __instance, ref string __result)
            {
                if (Instance == null || !Instance.TalentBalanceIsEnabled()) return;
                string guid = __instance.ExistingItem?.Template?.GUID;
                if (guid == CrowGarbGuid || guid == FledgelingGarbGuid)
                    __result += "\nStamina restoration uses actual health lost, excluding overkill, and cannot exceed missing stamina.";
            }
        }
    }
}
