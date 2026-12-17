using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;

namespace SteelAndBone
{
    // Native/Unity test doubles used only while compiling the authored PlayerArmor.cs.
    public sealed class TestLog
    {
        public void LogInfo(string message) { }
        public void LogError(string message) { }
    }

    public partial class SteelAndBonePlugin
    {
        public static SteelAndBonePlugin Instance { get; set; }
        public const string PluginGuid = "test.steel-and-bone";
        public const string PluginName = "Steel and Bone test";
        public bool enabled = true;
        public static readonly TestLog Log = new TestLog();

        private ConfigEntry<bool> _enabled = new ConfigEntry<bool>(true);
        private ConfigEntry<bool> _difficultyModifiersEnabled = new ConfigEntry<bool>(true);
        private ConfigEntry<float> _playerArmorCurveConstant = new ConfigEntry<float>(50f);
        private ConfigEntry<float> _playerArmorProtectionCap = new ConfigEntry<float>(0.95f);

        // PRODUCTION_GATE_METHODS

        private void LogDiagnostic(string message) { }
    }

    public static class PlayerArmorHarness
    {
        public static void Run()
        {
            TestCurve();
            TestConfiguredCurveAndRefresh();
            TestRemainingAndDisplayGates();
            TestPhysicalArmorTiers();
            TestCombatAndPredictionTranspilers();
            TestDisplayTranspiler();
        }

        private static void TestCurve()
        {
            Equal(0f, PlayerArmorCurve.Reduction(-10f), "negative armor has no reduction");
            Equal(0f, PlayerArmorCurve.Reduction(0f), "zero armor has no reduction");
            Equal(0f, PlayerArmorCurve.Reduction(float.NaN), "NaN armor has no reduction");
            Equal(0.5f, PlayerArmorCurve.Reduction(50f), "50 armor reduction");
            Equal(2f, EffectiveHealthMultiplier(50f), "50 armor EHP");
            Equal(2f / 3f, PlayerArmorCurve.Reduction(100f), "100 armor reduction");
            Equal(3f, EffectiveHealthMultiplier(100f), "100 armor EHP");
            Equal(0.95f, PlayerArmorCurve.Reduction(950f), "950 armor reduction cap");
            Equal(0.95f, PlayerArmorCurve.Reduction(999999f), "armor cap above threshold");
            Equal(0.95f, PlayerArmorCurve.Reduction(float.PositiveInfinity), "infinity armor cap");
            Equal(20f, EffectiveHealthMultiplier(950f), "capped armor EHP");

            float[] armor = { -1f, 0f, 1f, 50f, 100f, 949f, 950f, 1000f, float.PositiveInfinity };
            for (int i = 1; i < armor.Length; i++)
            {
                True(PlayerArmorCurve.Reduction(armor[i]) >= PlayerArmorCurve.Reduction(armor[i - 1]),
                    "reduction is monotonic at " + armor[i]);
            }
        }

        private static void TestRemainingAndDisplayGates()
        {
            Hero hero = new Hero { Armor = 100f };
            IAlive npc = new Npc();
            SteelAndBonePlugin plugin = NewPlugin(true, true, true);
            SteelAndBonePlugin.Instance = plugin;

            Equal(1f / 3f, SteelAndBonePlugin.PlayerArmorRemaining(100f, hero), "active hero uses player curve");
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(100f, npc), "NPC retains native multiplier");
            Equal(200f / 3f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "active display receives curve percentage points");

            SetPrivate(plugin, "_enabled", new ConfigEntry<bool>(false));
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(100f, hero), "master switch restores native damage");
            Equal(100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "master switch restores native display");
            SetPrivate(plugin, "_enabled", new ConfigEntry<bool>(true));
            SetPrivate(plugin, "_difficultyModifiersEnabled", new ConfigEntry<bool>(false));
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(100f, hero), "difficulty switch restores native damage");
            Equal(100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "difficulty switch restores native display");
            SetPrivate(plugin, "_difficultyModifiersEnabled", new ConfigEntry<bool>(true));

            SetPrivate(plugin, "_playerArmorReady", false);
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(100f, hero), "unready hook retains native multiplier");
            Equal(100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "unready display retains native armor");

            SetPrivate(plugin, "_playerArmorReady", true);
            plugin.enabled = false;
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(100f, hero), "disabled plugin retains native multiplier");
            Equal(100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "disabled display retains native armor");

            plugin.enabled = true;
            SetConfig(plugin, false);
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(100f, hero), "disabled setting retains native multiplier");
            Equal(100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "disabled setting retains native armor");

            SteelAndBonePlugin.Instance = null;
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(100f, hero), "missing plugin retains native multiplier");
            Equal(100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "missing plugin display retains native armor");
        }

        private static void TestConfiguredCurveAndRefresh()
        {
            Equal(0.6f, PlayerArmorCurve.Reduction(99f, 66f), "K=66 gives 60 percent at 99 armor");
            Equal(0.6f, PlayerArmorCurve.Reduction(99f, 66f, 0.8f), "cap does not scale sub-cap protection");
            Equal(0.8f, PlayerArmorCurve.Reduction(264f, 66f, 0.8f), "configured cap threshold");
            Equal(0.8f, PlayerArmorCurve.Reduction(100000f, 66f, 0.8f), "configured cap above threshold");
            Equal(0.8f, PlayerArmorCurve.Reduction(float.PositiveInfinity, 66f, 0.8f), "configured infinity cap");
            foreach (float armor in new[] { float.NegativeInfinity, -1f, 0f, float.NaN })
                Equal(0f, PlayerArmorCurve.Reduction(armor, 66f, 0.8f), "invalid or nonpositive armor remains unprotected");

            Hero hero = new Hero { Armor = 99f, Weight = new ArmorWeight() };
            Hero.Current = hero;
            SteelAndBonePlugin plugin = NewPlugin(true, true, true);
            SteelAndBonePlugin.Instance = plugin;
            SetPrivate(plugin, "_playerArmorCurveConstant", new ConfigEntry<float>(66f));
            SetPrivate(plugin, "_playerArmorProtectionCap", new ConfigEntry<float>(0.8f));
            foreach (float armor in new[] { -1f, 0f, 99f, 264f, 100000f, float.PositiveInfinity })
            {
                hero.Armor = armor;
                float remaining = SteelAndBonePlugin.PlayerArmorRemaining(armor, hero);
                Equal(1f - PlayerArmorCurve.Reduction(armor, 66f, 0.8f), remaining, "combat/prediction shared conversion uses configured curve");
                Equal((1f - remaining) * 100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "display agrees with shared combat/prediction conversion");
            }
            hero.Armor = 99f;
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(99f, new Npc()), "configured curve leaves NPC conversion native");
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            Equal(0.05f, SteelAndBonePlugin.PlayerArmorRemaining(99f, hero), "borrowed hero bypasses configured curve");
            Equal(99f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "borrowed hero display remains native");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;

            var view = new Awaken.TG.Main.Heroes.CharacterSheet.Items.Equipment.VEquipmentUI();
            UnityEngine.Object.TestObjects = new object[] { view };
            MethodInfo refresh = typeof(SteelAndBonePlugin).GetMethod("RefreshPlayerArmorDisplay", BindingFlags.NonPublic | BindingFlags.Instance);
            refresh.Invoke(plugin, new object[] { false });
            Equal(1f, view.RefreshCount, "first display refresh");
            refresh.Invoke(plugin, new object[] { false });
            Equal(1f, view.RefreshCount, "stable display does not refresh");
            SetPrivate(plugin, "_playerArmorCurveConstant", new ConfigEntry<float>(50f));
            refresh.Invoke(plugin, new object[] { true });
            Equal(2f, view.RefreshCount, "forced refresh updates a changed curve with unchanged armor");
            SetPrivate(plugin, "_playerArmorProtectionCap", new ConfigEntry<float>(0.95f));
            Equal(PlayerArmorCurve.Reduction(99f) * 100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "neutral settings retain default curve");
            SetPrivate(plugin, "_playerArmorCurveConstant", null);
            SetPrivate(plugin, "_playerArmorProtectionCap", null);
            Equal(1f - PlayerArmorCurve.Reduction(99f), SteelAndBonePlugin.PlayerArmorRemaining(99f, hero), "missing entries fall back to default curve");
            Equal(PlayerArmorCurve.Reduction(99f) * 100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), "missing entries display default curve");
            UnityEngine.Object.TestObjects = new object[0];
            Hero.Current = null;
            SteelAndBonePlugin.Instance = null;
        }

        private static void TestCombatAndPredictionTranspilers()
        {
            MethodInfo native = AccessTools.Method(typeof(Damage), nameof(Damage.GetArmorMitigatedMultiplier), new[] { typeof(float) });
            MethodInfo replacement = AccessTools.Method(typeof(SteelAndBonePlugin), nameof(SteelAndBonePlugin.PlayerArmorRemaining));
            Label label = NewLabel();
            ExceptionBlock begin = new ExceptionBlock(ExceptionBlockType.BeginExceptionBlock, null);
            ExceptionBlock end = new ExceptionBlock(ExceptionBlockType.EndExceptionBlock, null);
            CodeInstruction call = new CodeInstruction(OpCodes.Call, native);
            call.labels.Add(label);
            call.blocks.Add(begin);
            call.blocks.Add(end);

            List<CodeInstruction> combat = InvokeNestedTranspiler("PlayerArmorCombatPatch", new[] { new CodeInstruction(OpCodes.Nop), call, new CodeInstruction(OpCodes.Ret) });
            AssertArmorReplacement(combat, OpCodes.Ldarg_2, replacement, label, (ExceptionBlock?)begin, (ExceptionBlock?)end, "combat");

            CodeInstruction predictionCall = new CodeInstruction(OpCodes.Call, native);
            List<CodeInstruction> prediction = InvokeNestedTranspiler("PlayerArmorPredictionPatch", new[] { new CodeInstruction(OpCodes.Nop), predictionCall, new CodeInstruction(OpCodes.Ret) });
            AssertArmorReplacement(prediction, OpCodes.Ldarg_0, replacement, default(Label), null, null, "prediction");

            Throws(() => SteelAndBonePlugin.ReplaceArmorConversion(new[] { new CodeInstruction(OpCodes.Ret) }, OpCodes.Ldarg_2),
                "zero native armor conversions are rejected");
            Throws(() => SteelAndBonePlugin.ReplaceArmorConversion(new[] {
                new CodeInstruction(OpCodes.Call, native), new CodeInstruction(OpCodes.Call, native) }, OpCodes.Ldarg_2),
                "multiple native armor conversions are rejected");
        }

        private static void TestPhysicalArmorTiers()
        {
            Hero hero = new Hero { Armor = 90f, Weight = new ArmorWeight() };
            SteelAndBonePlugin plugin = NewPlugin(true, true, true);
            SteelAndBonePlugin.Instance = plugin;
            SetPrivate(plugin, "_modifyArmorTierProtection", new ConfigEntry<bool>(true));
            ItemWeight[] tiers = { ItemWeight.Light, ItemWeight.Medium, ItemWeight.Heavy, ItemWeight.Overload };
            float[] expectedArmor = { 90f, 94.5f, 99f, 99f };
            DamageSubType[] physical = { DamageSubType.GenericPhysical, DamageSubType.Slashing, DamageSubType.Piercing, DamageSubType.Bludgeoning };
            for (int i = 0; i < tiers.Length; i++)
            {
                hero.Weight.ArmorWeightType = tiers[i];
                foreach (DamageSubType subtype in physical)
                {
                    float armor = SteelAndBonePlugin.ApplyPhysicalArmorTier(hero, subtype, 90f);
                    Equal(expectedArmor[i], armor, tiers[i] + " physical points");
                    Equal(50f / (expectedArmor[i] - 20f + 50f),
                        SteelAndBonePlugin.PlayerArmorRemaining(armor - 20f, hero), tiers[i] + " penetration follows bonus");
                }
                foreach (DamageSubType subtype in new[] { DamageSubType.GenericMagical, DamageSubType.Fire, DamageSubType.Cold,
                    DamageSubType.Electric, DamageSubType.Poison, DamageSubType.Wet, DamageSubType.Wyrdness, DamageSubType.Pure, DamageSubType.Default })
                {
                    Equal(90f, SteelAndBonePlugin.ApplyPhysicalArmorTier(hero, subtype, 90f), tiers[i] + " nonphysical remains unchanged");
                }
                Equal(90f / 140f * 100f, SteelAndBonePlugin.ArmorValueForDisplay(hero), tiers[i] + " generic display excludes physical-only bonus");
            }
            Equal(0f, SteelAndBonePlugin.ApplyPhysicalArmorTier(hero, DamageSubType.GenericPhysical, 0f), "zero armor stays zero");
            Equal(-10f, SteelAndBonePlugin.ApplyPhysicalArmorTier(hero, DamageSubType.GenericPhysical, -10f), "negative armor stays unchanged");
            foreach (string gate in new[] { "_modifyArmorTierProtection", "_modifyPlayerArmorCurve", "_difficultyModifiersEnabled", "_enabled" })
            {
                SetPrivate(plugin, gate, new ConfigEntry<bool>(false));
                Equal(90f, SteelAndBonePlugin.ApplyPhysicalArmorTier(hero, DamageSubType.GenericPhysical, 90f), gate + " disables tier bonus");
                SetPrivate(plugin, gate, new ConfigEntry<bool>(true));
            }
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            Equal(90f, SteelAndBonePlugin.ApplyPhysicalArmorTier(hero, DamageSubType.GenericPhysical, 90f), "borrowed hero retains native armor");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            SetPrivate(plugin, "_playerArmorReady", false);
            Equal(90f, SteelAndBonePlugin.ApplyPhysicalArmorTier(hero, DamageSubType.GenericPhysical, 90f), "failed hooks disable tier bonus");
            SetPrivate(plugin, "_playerArmorReady", true);
            hero.Weight = null;
            Equal(90f, SteelAndBonePlugin.ApplyPhysicalArmorTier(hero, DamageSubType.GenericPhysical, 90f), "missing weight stays neutral");
            Equal(90f, SteelAndBonePlugin.ApplyPhysicalArmorTier(null, DamageSubType.GenericPhysical, 90f), "missing hero stays neutral");
            SteelAndBonePlugin.Instance = null;
        }

        private static void TestDisplayTranspiler()
        {
            MethodInfo armorValue = AccessTools.Method(typeof(Hero), nameof(Hero.ArmorValue), Type.EmptyTypes);
            MethodInfo replacement = AccessTools.Method(typeof(SteelAndBonePlugin), nameof(SteelAndBonePlugin.ArmorValueForDisplay));
            Label label = NewLabel();
            ExceptionBlock begin = new ExceptionBlock(ExceptionBlockType.BeginExceptionBlock, null);
            CodeInstruction call = new CodeInstruction(OpCodes.Call, armorValue);
            call.labels.Add(label);
            call.blocks.Add(begin);
            List<CodeInstruction> transformed = InvokeNestedTranspiler("PlayerArmorDisplayPatch", new[] {
                new CodeInstruction(OpCodes.Nop), call, new CodeInstruction(OpCodes.Ldc_R4, 0.01f), new CodeInstruction(OpCodes.Mul), new CodeInstruction(OpCodes.Ret) });
            True(transformed[1].Calls(replacement), "display replaces Hero.ArmorValue only before native percentage conversion");
            True(transformed[1].labels.Contains(label), "display preserves branch label");
            True(transformed[1].blocks.Any(block => block.blockType == begin.blockType), "display preserves exception boundary");
            True(transformed[2].opcode == OpCodes.Ldc_R4 && Equals(transformed[2].operand, 0.01f) && transformed[3].opcode == OpCodes.Mul,
                "display retains native localized percentage formatting sequence");

            Throws(() => InvokeNestedTranspiler("PlayerArmorDisplayPatch", new[] {
                new CodeInstruction(OpCodes.Call, armorValue), new CodeInstruction(OpCodes.Ldc_R4, 0.02f), new CodeInstruction(OpCodes.Mul) }),
                "display rejects a changed percentage conversion");
            Throws(() => InvokeNestedTranspiler("PlayerArmorDisplayPatch", new[] {
                new CodeInstruction(OpCodes.Call, armorValue), new CodeInstruction(OpCodes.Ldc_R4, 0.01f), new CodeInstruction(OpCodes.Mul),
                new CodeInstruction(OpCodes.Call, armorValue), new CodeInstruction(OpCodes.Ldc_R4, 0.01f), new CodeInstruction(OpCodes.Mul) }),
                "display rejects multiple percentage conversions");
        }

        private static SteelAndBonePlugin NewPlugin(bool enabled, bool ready, bool setting)
        {
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            plugin.enabled = enabled;
            SetPrivate(plugin, "_playerArmorReady", ready);
            SetConfig(plugin, setting);
            return plugin;
        }

        private static void SetConfig(SteelAndBonePlugin plugin, bool value)
        {
            SetPrivate(plugin, "_modifyPlayerArmorCurve", new ConfigEntry<bool>(value));
        }

        private static void SetPrivate(object instance, string field, object value)
        {
            FieldInfo info = instance.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
            if (info == null) throw new InvalidOperationException("Missing production field " + field);
            info.SetValue(instance, value);
        }

        private static List<CodeInstruction> InvokeNestedTranspiler(string name, IEnumerable<CodeInstruction> instructions)
        {
            Type nested = typeof(SteelAndBonePlugin).GetNestedType(name, BindingFlags.NonPublic);
            MethodInfo transpiler = nested == null ? null : nested.GetMethod("Transpiler", BindingFlags.Public | BindingFlags.Static);
            if (transpiler == null) throw new InvalidOperationException("Missing production transpiler " + name);
            return ((IEnumerable<CodeInstruction>)transpiler.Invoke(null, new object[] { instructions })).ToList();
        }

        private static void AssertArmorReplacement(List<CodeInstruction> actual, OpCode expectedArgument, MethodInfo replacement,
            Label expectedLabel, ExceptionBlock? expectedBegin, ExceptionBlock? expectedEnd, string name)
        {
            int callIndex = actual.FindIndex(instruction => instruction.Calls(replacement));
            True(callIndex > 0, name + " inserts replacement call");
            True(actual[callIndex - 1].opcode == expectedArgument, name + " loads exact target argument");
            if (!expectedLabel.Equals(default(Label)))
            {
                True(actual[callIndex - 1].labels.Contains(expectedLabel), name + " moves branch label before injected target load");
                True(!actual[callIndex].labels.Contains(expectedLabel), name + " leaves replacement call without moved label");
            }
            if (expectedBegin.HasValue)
            {
                True(actual[callIndex - 1].blocks.Any(block => block.blockType == expectedBegin.Value.blockType), name + " moves begin exception boundary before target load");
                True(!actual[callIndex].blocks.Any(block => block.blockType == expectedBegin.Value.blockType), name + " removes moved begin boundary from replacement call");
                True(actual[callIndex].blocks.Any(block => block.blockType == expectedEnd.Value.blockType), name + " preserves end exception boundary on replacement call");
            }
        }

        private static Label NewLabel()
        {
            return new DynamicMethod("label", typeof(void), Type.EmptyTypes).GetILGenerator().DefineLabel();
        }

        private static float EffectiveHealthMultiplier(float armor)
        {
            return 1f / (1f - PlayerArmorCurve.Reduction(armor));
        }

        private static void Equal(float expected, float actual, string message)
        {
            if (float.IsNaN(actual) || Math.Abs(expected - actual) > 0.0001f) throw new InvalidOperationException(message + ": expected " + expected + ", got " + actual);
        }

        private static void True(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        private static void Throws(Action action, string message)
        {
            try { action(); }
            catch (TargetInvocationException ex) when (ex.InnerException is InvalidOperationException) { return; }
            catch (InvalidOperationException) { return; }
            throw new InvalidOperationException(message);
        }
    }
}

namespace BepInEx.Configuration
{
    public sealed class ConfigEntry<T>
    {
        public ConfigEntry(T value) { Value = value; }
        public T Value { get; set; }
    }
}

namespace Awaken.TG.MVC { }

namespace HarmonyLib
{
    public sealed class Harmony
    {
        public Harmony(string id) { }
        public void Patch(MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null, HarmonyMethod transpiler = null) { }
        public void UnpatchSelf() { }
    }

    public sealed class HarmonyMethod : Attribute
    {
        public HarmonyMethod(Type type, string name) { }
    }

    public static class AccessTools
    {
        public static MethodInfo Method(Type type, string name, Type[] parameters = null)
        {
            return type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance, null, parameters ?? Type.EmptyTypes, null);
        }
        public static FieldInfo Field(Type type, string name)
        {
            return type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance);
        }
    }

    public enum ExceptionBlockType { BeginExceptionBlock, BeginCatchBlock, BeginExceptFilterBlock, BeginFaultBlock, BeginFinallyBlock, EndExceptionBlock }
    public struct ExceptionBlock
    {
        public readonly ExceptionBlockType blockType;
        public readonly Type catchType;
        public ExceptionBlock(ExceptionBlockType blockType, Type catchType) { this.blockType = blockType; this.catchType = catchType; }
    }

    public class CodeInstruction
    {
        public OpCode opcode;
        public object operand;
        public List<Label> labels = new List<Label>();
        public List<ExceptionBlock> blocks = new List<ExceptionBlock>();
        public CodeInstruction(OpCode opcode, object operand = null) { this.opcode = opcode; this.operand = operand; }
        public CodeInstruction(CodeInstruction other)
        {
            opcode = other.opcode; operand = other.operand;
            labels = new List<Label>(other.labels); blocks = new List<ExceptionBlock>(other.blocks);
        }
        public bool Calls(MethodInfo method) { return operand as MethodInfo == method && (opcode == OpCodes.Call || opcode == OpCodes.Callvirt); }
    }
}

namespace UnityEngine
{
    public enum FindObjectsSortMode { None }
    public sealed class GameObject { public bool activeInHierarchy = true; }
    public class Object
    {
        public static object[] TestObjects = new object[0];
        public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) { return TestObjects.OfType<T>().ToArray(); }
    }
}

namespace Awaken.TG.Main.Character
{
    public interface IAlive { }
    public interface ICharacter : IAlive { }
    public sealed class Npc : IAlive { }
}

namespace Awaken.TG.Main.Fights.DamageInfo
{
    using Awaken.TG.Main.Character;
    public enum DamageSubType { GenericPhysical, Slashing, Piercing, Bludgeoning, GenericMagical, Fire, Cold, Electric, Poison, Wet, Wyrdness, Pure, Default }
    public class Damage { public static float GetArmorMitigatedMultiplier(float armor) { return 1f - Math.Min(Math.Max(armor / 100f, 0f), 0.95f); } public static float PreCalculateTakenDamage(ICharacter target, float damage, bool ignoreArmor, DamageSubType subtype) { return damage; } }
    public class DamageTypeDataBase { public float CalculateMultiplier(ref Damage damage, IAlive target) { return 1f; } }
}

namespace Awaken.TG.Main.Heroes
{
    using Awaken.TG.Main.Character;
    public class Hero : IAlive
    {
        public static Hero Current { get; set; }
        public float Armor { get; set; }
        public Awaken.TG.Main.Heroes.Items.ArmorWeight Weight { get; set; }
        public bool HasBeenDiscarded { get; set; }
        public object Inventory { get; set; } = new object();
        public object AliveStats { get; set; } = new object();
        public float ArmorValue() { return Armor; }
        public T TryGetElement<T>() where T : class { return Weight as T; }
        public float TotalArmor(Awaken.TG.Main.Fights.DamageInfo.DamageSubType subtype) { return Armor; }
    }
}

namespace Awaken.TG.Main.Heroes.Items
{
    public class ArmorWeight { public float ArmorWeightScore { get; set; } public ItemWeight ArmorWeightType { get; set; } }
    public enum ItemWeight { Light, Medium, Heavy, Overload }
}

namespace Awaken.TG.Main.Heroes.CharacterSheet.Items.Equipment
{
    public class VEquipmentUI
    {
        public UnityEngine.GameObject gameObject = new UnityEngine.GameObject();
        private object armorTitle;
        public int RefreshCount { get; private set; }
        public void SetArmorWeightBar(float amount) { RefreshCount++; }
    }
}

namespace Grailwright.Shared
{
    public static class GrailFloatingTextLoadErrorNotifier { public static void TryShowLoadTimeError(string guid, string name, string message) { } }
}

namespace Grailwright.Shared
{
    internal static class BorrowedHeroContext { internal static bool IsActive; }
}
