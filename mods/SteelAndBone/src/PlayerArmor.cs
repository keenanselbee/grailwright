using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Awaken.TG.MVC;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.CharacterSheet.Items.Equipment;
using Awaken.TG.Main.Heroes.Items;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace SteelAndBone
{
    internal static class PlayerArmorCurve
    {
        internal static float Reduction(float effectiveArmor)
        {
            if (float.IsNaN(effectiveArmor) || effectiveArmor <= 0.0f)
            {
                return 0.0f;
            }
            if (effectiveArmor >= 950.0f)
            {
                return 0.95f;
            }
            return effectiveArmor / (effectiveArmor + 50.0f);
        }
    }

    public partial class SteelAndBonePlugin
    {
        private ConfigEntry<bool> _modifyPlayerArmorCurve;
        private Harmony _playerArmorHarmony;
        private bool _playerArmorReady;
        private bool _lastArmorDisplayEnabled;
        private float _lastDisplayedArmor = float.NaN;
        private Hero _armorDisplayHero;
        private static readonly MethodInfo ArmorDisplayMethod =
            AccessTools.Method(typeof(VEquipmentUI), "SetArmorWeightBar", new[] { typeof(float) });

        private bool PlayerArmorCurveIsEnabled
        {
            get { return enabled && _playerArmorReady && DifficultyModifierIsEnabled(_modifyPlayerArmorCurve); }
        }

        private void PatchPlayerArmor()
        {
            _playerArmorReady = false;
            _playerArmorHarmony = new Harmony(PluginGuid + ".player-armor");
            try
            {
                MethodInfo combat = AccessTools.Method(typeof(DamageTypeDataBase), "CalculateMultiplier",
                    new[] { typeof(Damage).MakeByRefType(), typeof(IAlive) });
                MethodInfo prediction = AccessTools.Method(typeof(Damage), "PreCalculateTakenDamage",
                    new[] { typeof(ICharacter), typeof(float), typeof(bool), typeof(DamageSubType) });
                if (combat == null || prediction == null || ArmorDisplayMethod == null
                    || AccessTools.Field(typeof(VEquipmentUI), "armorTitle") == null)
                {
                    throw new MissingMethodException("Player armor combat, prediction, or equipment display hook is missing.");
                }

                _playerArmorHarmony.Patch(combat, transpiler: new HarmonyMethod(
                    typeof(PlayerArmorCombatPatch), nameof(PlayerArmorCombatPatch.Transpiler)));
                _playerArmorHarmony.Patch(prediction, transpiler: new HarmonyMethod(
                    typeof(PlayerArmorPredictionPatch), nameof(PlayerArmorPredictionPatch.Transpiler)));
                _playerArmorHarmony.Patch(ArmorDisplayMethod, transpiler: new HarmonyMethod(
                    typeof(PlayerArmorDisplayPatch), nameof(PlayerArmorDisplayPatch.Transpiler)));
                _playerArmorReady = true;
                Log.LogInfo("Player armor curve hooks ready: combat, prediction, and equipment protection display.");
            }
            catch (Exception ex)
            {
                _playerArmorHarmony.UnpatchSelf();
                Log.LogError("Player armor curve is unavailable; native armor remains active. " + ex);
                Grailwright.Shared.GrailFloatingTextLoadErrorNotifier.TryShowLoadTimeError(
                    PluginGuid, PluginName, "Player armor curve unavailable; native armor remains active. Check BepInEx log.");
            }
        }

        private void ShutdownPlayerArmor()
        {
            _playerArmorReady = false;
            RefreshPlayerArmorDisplay();
            if (_playerArmorHarmony != null)
            {
                _playerArmorHarmony.UnpatchSelf();
                _playerArmorHarmony = null;
            }
        }

        private void RefreshPlayerArmorDisplay()
        {
            Hero hero = Hero.Current;
            if (hero == null || hero.HasBeenDiscarded || ArmorDisplayMethod == null)
            {
                _armorDisplayHero = null;
                return;
            }
            ArmorWeight weight = hero.TryGetElement<ArmorWeight>();
            if (weight == null || hero.Inventory == null || hero.AliveStats == null)
            {
                return;
            }
            bool active = PlayerArmorCurveIsEnabled;
            float armor = hero.ArmorValue();
            if (ReferenceEquals(hero, _armorDisplayHero)
                && armor.Equals(_lastDisplayedArmor) && active == _lastArmorDisplayEnabled)
            {
                return;
            }
            _armorDisplayHero = hero;
            _lastDisplayedArmor = armor;
            _lastArmorDisplayEnabled = active;
            foreach (VEquipmentUI view in UnityEngine.Object.FindObjectsByType<VEquipmentUI>(FindObjectsSortMode.None))
            {
                if (view != null && view.gameObject.activeInHierarchy)
                {
                    try
                    {
                        ArmorDisplayMethod.Invoke(view, new object[] { weight.ArmorWeightScore });
                    }
                    catch (Exception ex)
                    {
                        LogDiagnostic("Armor display refresh could not update a closing view: " + ex.GetBaseException().Message);
                    }
                }
            }
        }

        internal static float PlayerArmorRemaining(float effectiveArmor, IAlive target)
        {
            SteelAndBonePlugin plugin = Instance;
            if (target is Hero && plugin != null && plugin.PlayerArmorCurveIsEnabled)
            {
                return 1.0f - PlayerArmorCurve.Reduction(effectiveArmor);
            }
            return Damage.GetArmorMitigatedMultiplier(effectiveArmor);
        }

        internal static IEnumerable<CodeInstruction> ReplaceArmorConversion(
            IEnumerable<CodeInstruction> instructions, OpCode targetArgument)
        {
            List<CodeInstruction> result = new List<CodeInstruction>();
            foreach (CodeInstruction instruction in instructions)
            {
                result.Add(new CodeInstruction(instruction));
            }
            MethodInfo native = AccessTools.Method(typeof(Damage), nameof(Damage.GetArmorMitigatedMultiplier),
                new[] { typeof(float) });
            MethodInfo replacement = AccessTools.Method(typeof(SteelAndBonePlugin), nameof(PlayerArmorRemaining));
            int matches = 0;
            for (int i = 0; i < result.Count; i++)
            {
                CodeInstruction instruction = result[i];
                if (instruction.Calls(native))
                {
                    // Branches and exception boundaries must enter before loading the new argument.
                    CodeInstruction loadTarget = new CodeInstruction(targetArgument);
                    loadTarget.labels.AddRange(instruction.labels);
                    instruction.labels.Clear();
                    foreach (ExceptionBlock block in instruction.blocks)
                    {
                        if (block.blockType != ExceptionBlockType.EndExceptionBlock)
                        {
                            loadTarget.blocks.Add(block);
                        }
                    }
                    instruction.blocks.RemoveAll(block => block.blockType != ExceptionBlockType.EndExceptionBlock);
                    result.Insert(i++, loadTarget);
                    instruction.opcode = OpCodes.Call;
                    instruction.operand = replacement;
                    matches++;
                }
            }
            if (matches != 1)
            {
                throw new InvalidOperationException("Expected one native armor conversion; found " + matches + ".");
            }
            return result;
        }

        internal static float ArmorValueForDisplay(Hero hero)
        {
            float armor = hero.ArmorValue();
            SteelAndBonePlugin plugin = Instance;
            // The native label converts this value to percent using * 0.01.
            // Only this UI call receives percentage points; Hero.ArmorValue remains untouched.
            return plugin != null && plugin.PlayerArmorCurveIsEnabled
                ? PlayerArmorCurve.Reduction(armor) * 100.0f
                : armor;
        }

        private static class PlayerArmorCombatPatch
        {
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                return ReplaceArmorConversion(instructions, OpCodes.Ldarg_2);
            }
        }

        private static class PlayerArmorPredictionPatch
        {
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                return ReplaceArmorConversion(instructions, OpCodes.Ldarg_0);
            }
        }

        private static class PlayerArmorDisplayPatch
        {
            public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
            {
                List<CodeInstruction> result = new List<CodeInstruction>();
                foreach (CodeInstruction instruction in instructions)
                {
                    result.Add(new CodeInstruction(instruction));
                }
                MethodInfo native = AccessTools.Method(typeof(Hero), nameof(Hero.ArmorValue), Type.EmptyTypes);
                int matches = 0;
                for (int i = 0; i + 2 < result.Count; i++)
                {
                    if (result[i].Calls(native) && result[i + 1].opcode == OpCodes.Ldc_R4
                        && Equals(result[i + 1].operand, 0.01f) && result[i + 2].opcode == OpCodes.Mul)
                    {
                        result[i].opcode = OpCodes.Call;
                        result[i].operand = AccessTools.Method(typeof(SteelAndBonePlugin), nameof(ArmorValueForDisplay));
                        matches++;
                    }
                }
                if (matches != 1)
                {
                    throw new InvalidOperationException("Expected one native armor percentage display; found " + matches + ".");
                }
                return result;
            }
        }
    }
}
