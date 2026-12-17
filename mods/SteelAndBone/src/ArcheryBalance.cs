using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Items.Attachments;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Heroes.Stats.Tweaks;
using Awaken.TG.Main.Heroes.Statuses;
using Awaken.TG.Main.Skills;
using HarmonyLib;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private const string CorpsebinderChestGuid = "ae6d68df02ce1b24da9eba1491e456b6";
        private const string CorpsebinderHelmGuid = "e0286ed67fc39354aa85569ee19418db";
        private const string LegacyCorpsebinderHelmGuid = "ef03f16f2b3adfc4480d04372ba255fa";
        private const string CorpsebinderGlovesGuid = "6183f97a43165bc48928356fcc396ffc";
        private const string LegacyCorpsebinderGlovesGuid = "a32bbd9e2d6cd924b852d060f442dc43";
        private const string FleetshotBootsGuid = "22f041d36b6291043a07a4d25d304c86";
        private const string FleetshotVambracesGuid = "54b9413df5c599c4d957765c422db8b3";
        private const string StrongArrowGuid = "c54ab99fc4fc76c45b576f66249bd9ec";
        private const string LegacyMarksmanGuid = "963d1aac721d5ee4aa33aaa0ecb54fc0";
        private const string DecreaseStatGraphGuid = "eb8447bbf43f4c54395094171e14688a";
        private const string FleetshotDashGraphGuid = "1c6e187d4a5025048a1908cbfc20198c";
        private const string UnendingVolleyGraphGuid = "dec02fb63e594bb47a81b0b913191ea2";
        private const string FlatIncreaseStatusGuid = "84b0670251297b04c9d9ca95c6f19902";
        private const string FlatIncreaseStatusGraphGuid = "7d8079bcfdb8a654eaa1793a4e10fde6";
        private const string DeadeyeBowGuid = "1dc7bc889c583e44faec4fbbcb06eb32";
        private static readonly ConditionalWeakTable<ItemStat, ArcheryDamageState> ArcheryDamageStates
            = new ConditionalWeakTable<ItemStat, ArcheryDamageState>();

        private sealed class ArcheryDamageState
        {
            internal float Reduction;
            internal float AppliedReduction = float.NaN;
            internal bool Refreshing;
        }

        private void PatchArcheryBalance()
        {
            _harmony.Patch(AccessTools.Method(typeof(TweakSystem), "Recalculate", new[] { typeof(Stat) }),
                transpiler: new HarmonyMethod(typeof(ArcheryDamageBasePatch), "Transpiler"));
            _harmony.Patch(AccessTools.PropertyGetter(typeof(ItemStat), "ModifiedValue"),
                prefix: new HarmonyMethod(typeof(ArcheryDamageRefreshPatch), "Prefix"));
        }

        private static ArcheryDamageState CreateArcheryDamageState(ItemStat stat)
        {
            var state = new ArcheryDamageState();
            Item item = stat.Owner as Item;
            if (item?.Template == null || (!item.IsShortBow && !item.IsMediumBow && !item.IsHeavyBow && !item.IsArrow)) return state;
            ItemStatsAttachment data = item.Template.GetAttachment<ItemStatsAttachment>();
            if (data == null) return state;
            float native = stat.Type == ItemStatType.BaseMinDmg ? data.minDamage : data.maxDamage;
            float minimum, maximum;
            if (!item.IsArrow && TryGetBowDamage(item.Template.GUID, out minimum, out maximum))
                state.Reduction = Math.Max(0.0f, native - (stat.Type == ItemStatType.BaseMinDmg ? minimum : maximum));
            else if (item.IsArrow && IsBalancedArrow(item.Template.GUID))
                state.Reduction = Math.Max(0.0f, native - 10.0f) * 0.5f;
            return state;
        }

        private static bool TryGetBowDamage(string guid, out float minimum, out float maximum)
        {
            // Verified player templates only. Ordinary bows, NPC variants and scripted items stay native.
            switch (guid)
            {
                case "53cf65fe1fbdc354090dd107d5b7c8e3": minimum = 40; maximum = 44; return true; // Dolorous Shot
                case "c9ce8b8969d06e54b90b2877f9bdcdf1": minimum = 40; maximum = 44; return true; // Perilous Dawn
                case "76372a185772bae4e94ffbfd6d35b4bc": minimum = 40; maximum = 44; return true; // Gilded Adder
                case "dbce58b9e5ee5fb4f9dec87b5ccce2ae": minimum = 44; maximum = 48; return true; // Assassin's Bow
                case DeadeyeBowGuid: minimum = 48; maximum = 54; return true;
                case "e4c326b82696aeb48b6a1f97efe6068b": minimum = 50; maximum = 56; return true; // Rime Bow
                case "03d044d2841bf634598cfe4f1700bd55": minimum = 53; maximum = 59; return true; // Superior Bow (medium)
                case "da5613d050226134db3ac0f3ca06f432": minimum = 78; maximum = 84; return true; // Harrowbend
                case "312e62d0f4d277c4ebe04660a5b99a7a": minimum = 84; maximum = 90; return true; // Siege Bow
                case "46c9f52ad82ed3b45b276fb9ebaaf05e": minimum = 70; maximum = 80; return true; // Unraveling
                case "1c0533f0af15ad44b86c9b3475f85cdc": minimum = 70; maximum = 80; return true; // The Pursuer
                case "69b22b0abb79d364cb76abfc2c7e8c6c": minimum = 40; maximum = 44; return true; // Coralsting
                case "91f6636d04858b3468fdf8f52b245299": minimum = 41; maximum = 45; return true; // Tidebreaker
                case "4ff7450637a9c3647b6fc5babf05af9f": minimum = 50; maximum = 56; return true; // Slack Tide
                case "9a8561cc0d35cef42b0f2ea08be1147c": minimum = 78; maximum = 84; return true; // Anchor's Mark
                case "e30c2b1f6f4c5544aa36729578700dfc": minimum = 74; maximum = 80; return true; // Burial at Sea
                default: minimum = maximum = 0; return false;
            }
        }

        private static bool IsBalancedArrow(string guid)
        {
            switch (guid)
            {
                case "0fd240ecd615a884c97a0bff38f4377a": // Coral
                case "b147dcceffdd1aa449c6f09f3af97281": // Titanium
                case "8c477c87860eedb48bf99c3e2a95cff9": // Fire
                case "0935a5d1dc25386418baddfb6d7b833f": // Frost
                case "56b26439640e2694aba697d96b92fde5": // Poison
                case "c1ea0d4aaaac1ef469a58a09bad3513e": // Sharpened
                case "e42d61fb3c394a74d9d1b40869124b23": // Dousing
                case "6b9da43ba6ec6454e835e7fe6d431bf2": // Frailty
                case "25cefc71b74bc5e4abbcd24aafab68a1": // Wyrdbone
                    return true;
                default: return false;
            }
        }

        private static float GetArcheryDamageReduction(Stat stat)
        {
            if (!(stat is ItemStat itemStat)
                || (stat.Type != ItemStatType.BaseMinDmg && stat.Type != ItemStatType.BaseMaxDmg)) return 0.0f;
            Item item = stat.Owner as Item;
            // Unowned/shop previews use the same numbers as player equipment; NPC attacks remain native.
            if (Instance == null || !Instance.ItemTweaksAreEnabled() || item == null
                || (item.Character != null && !(item.Character is Hero))) return 0.0f;
            return ArcheryDamageStates.GetValue(itemStat, CreateArcheryDamageState).Reduction;
        }

        private static float GetArcheryDamageBase(Stat stat)
        {
            // Change only the recalculation input. Saved base values and ordinary level gains stay native,
            // and the game's additive/multiplicative buffs still run in their original order afterward.
            return stat.BaseValue - GetArcheryDamageReduction(stat);
        }

        private static class ArcheryDamageBasePatch
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                var getter = AccessTools.PropertyGetter(typeof(Stat), "BaseValue");
                var replacement = AccessTools.Method(typeof(SteelAndBonePlugin), "GetArcheryDamageBase");
                int replaced = 0;
                foreach (CodeInstruction instruction in instructions)
                {
                    if (instruction.Calls(getter))
                    {
                        instruction.opcode = OpCodes.Call;
                        instruction.operand = replacement;
                        replaced++;
                    }
                    yield return instruction;
                }
                if (replaced != 1) throw new InvalidOperationException("Expected one native stat recalculation base read.");
            }
        }

        private static class ArcheryDamageRefreshPatch
        {
            private static void Prefix(ItemStat __instance)
            {
                if (__instance.Type != ItemStatType.BaseMinDmg && __instance.Type != ItemStatType.BaseMaxDmg) return;
                ArcheryDamageState state = ArcheryDamageStates.GetValue(__instance, CreateArcheryDamageState);
                if (state.Reduction <= 0.0f || state.Refreshing) return;
                float reduction = GetArcheryDamageReduction(__instance);
                if (state.AppliedReduction == reduction) return;
                state.Refreshing = true;
                try
                {
                    __instance.RecalculateTweaks(false);
                    state.AppliedReduction = reduction;
                }
                finally { state.Refreshing = false; }
            }
        }

        private static bool TryGetArcheryEquipmentBonus(Skill skill, out float value, out float gain)
        {
            value = gain = 0.0f;
            if (skill?.SourceItem?.Template == null || skill.Graph?.GUID != IncreaseStatGraphGuid) return false;
            string item = skill.SourceItem.Template.GUID;
            var stat = skill.GetRichEnum("StatEnum");
            if (stat == CharacterStatType.RangedDamageMultiplier)
            {
                if (item == CorpsebinderChestGuid) { value = 0.15f; gain = 0.01f; }
                else if (item == CorpsebinderHelmGuid || item == LegacyCorpsebinderHelmGuid) { value = 0.10f; gain = 0.005f; }
                else if (item == FleetshotBootsGuid) { value = 0.10f; gain = 0.01f; }
                else if (item == StrongArrowGuid) { value = 0.15f; gain = 0.005f; }
                else return false;
            }
            else if (stat == HeroStatType.BowDrawSpeed && (item == CorpsebinderGlovesGuid || item == LegacyCorpsebinderGlovesGuid))
            { value = 0.25f; gain = 0.005f; }
            else if (stat == HeroStatType.RangedCriticalChance)
            {
                if (item == CorpsebinderHelmGuid || item == LegacyCorpsebinderHelmGuid) value = 0.05f;
                else if (item == LegacyCorpsebinderGlovesGuid || item == LegacyMarksmanGuid) value = 0.10f;
                else return false;
            }
            else if (stat == HeroStatType.WeakSpotDamageMultiplier && item == DeadeyeBowGuid)
            { value = 0.50f; gain = 0.02f; }
            else return false;
            return true;
        }

        private static bool IsCorpsebinderStaminaSkill(Skill skill)
        {
            return IsEquipmentSkill(skill, CorpsebinderChestGuid, DecreaseStatGraphGuid)
                && skill.GetRichEnum("StatEnum") == CharacterStatType.StaminaUsageMultiplier;
        }

        private static bool IsFleetshotDrawStatus(Skill skill)
        {
            Status status = skill?.ParentModel as Status;
            return status?.Template?.GUID == FlatIncreaseStatusGuid
                && status.SourceInfo?.GetSourceItemSafe?.Template?.GUID == FleetshotVambracesGuid
                && skill.Graph?.GUID == FlatIncreaseStatusGraphGuid
                && skill.GetRichEnum("StatEnum") == HeroStatType.BowDrawSpeed;
        }

        private static void ApplyArcheryVariable(Skill skill, string variable, ref float? result)
        {
            float value, gain;
            if (TryGetArcheryEquipmentBonus(skill, out value, out gain))
            {
                if (variable == "ModifyValue") result = value;
                else if (variable == "GainValue") result = gain;
                // Cap this item's computed contribution, before other weak-spot bonuses.
                // Native evaluation supplies the actual item level to both passive and tooltip.
                else if (variable == "ValueCalculated" && skill.SourceItem.Template.GUID == DeadeyeBowGuid
                    && result.HasValue) result = Math.Min(result.Value, 1.0f);
            }
            else if (IsCorpsebinderStaminaSkill(skill) && variable == "ModifyValue") result = 0.15f;
            else if (IsEquipmentSkill(skill, FleetshotVambracesGuid, FleetshotDashGraphGuid)
                && variable == "StatusVariableOverride1") result = 0.40f;
            else if (skill?.Graph?.GUID == UnendingVolleyGraphGuid && variable == "RegenAmount"
                && result.HasValue && (skill.Owner == null || skill.Owner is Hero)) result *= 0.5f;
        }
    }
}
