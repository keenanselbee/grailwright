using System;

namespace SteelAndBone
{
    // Only the native/config surfaces consumed by the extracted production methods are modeled.
    public partial class SteelAndBonePlugin
    {
        public static SteelAndBonePlugin Instance;
        internal ConfigEntry<bool> _enabled = new ConfigEntry<bool>(true);
        internal ConfigEntry<bool> _difficultyModifiersEnabled = new ConfigEntry<bool>(true);
        internal ConfigEntry<bool> _modifyCombatManaRegeneration = new ConfigEntry<bool>(true);
        internal ConfigEntry<float> _combatManaRegenerationMultiplier = new ConfigEntry<float>(0.70f);
        internal ConfigEntry<float> _combatStaminaRegenerationMultiplier = new ConfigEntry<float>(0.80f);
        internal ConfigEntry<float> _manaShieldEffectiveness = new ConfigEntry<float>(0.50f);

        // PRODUCTION_RESOURCE_METHODS

        internal static float ManaResult(Hero hero, float nativeResult, bool predicted)
        {
            if (predicted) PredictedCombatManaRegenerationPatch.Postfix(hero, ref nativeResult);
            else CombatManaRegenerationPatch.Postfix(hero, ref nativeResult);
            return nativeResult;
        }

        internal static float StatResult(Stat stat)
        {
            float result = stat.NativeModifiedValue;
            CampaignHeroStatPatch.Postfix(stat, ref result);
            return result;
        }
    }

    public static class CampaignResourceHarness
    {
        public static void Run()
        {
            TestManaRegeneration();
            TestHeroEffectiveStats();
            Console.WriteLine("Steel and Bone campaign resource executable regressions passed.");
        }

        private static SteelAndBonePlugin Setup(out Hero hero)
        {
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            hero = new Hero();
            Hero.Current = hero;
            var plugin = new SteelAndBonePlugin();
            SteelAndBonePlugin.Instance = plugin;
            return plugin;
        }

        private static void ManaEqual(float expected, Hero hero, float nativeResult, string message)
        {
            Equal(expected, SteelAndBonePlugin.ManaResult(hero, nativeResult, false), message + " actual");
            Equal(expected, SteelAndBonePlugin.ManaResult(hero, nativeResult, true), message + " predicted");
        }

        private static void TestManaRegeneration()
        {
            Hero hero;
            var plugin = Setup(out hero);
            foreach (float shield in new[] { 0f, 0.25f, 0.5f, 0.7f, 1f, 1.5f })
            {
                hero.CharacterStats.ManaShield = new Stat(hero, CharacterStatType.ManaShield, shield);
                foreach (float nativeResult in new[] { 0.25f, 10f, 40f })
                    ManaEqual(nativeResult * 0.70f, hero, nativeResult,
                        "already-native-computed positive mana regen scales equally at shield " + shield);
                Equal(shield, hero.CharacterStats.ManaShield.NativeModifiedValue, "mana scaling never mutates shield");
            }
            foreach (float nativeResult in new[] { -20f, -0.25f, 0f })
                ManaEqual(nativeResult, hero, nativeResult, "nonpositive mana regeneration unchanged");
            hero.HeroCombat.IsHeroInFight = false;
            ManaEqual(10f, hero, 10f, "out-of-combat mana regeneration unchanged");
            hero.HeroCombat.IsHeroInFight = true;
            hero.HasBeenDiscarded = true;
            ManaEqual(10f, hero, 10f, "discarded hero unchanged");
            hero.HasBeenDiscarded = false;
            hero.HeroCombat = null;
            ManaEqual(10f, hero, 10f, "missing combat context unchanged");
            hero.HeroCombat = new HeroCombat();
            ManaEqual(10f, null, 10f, "missing hero unchanged");
            SteelAndBonePlugin.Instance = null;
            ManaEqual(10f, hero, 10f, "missing plugin unchanged");
            SteelAndBonePlugin.Instance = plugin;
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            ManaEqual(10f, hero, 10f, "borrowed hero unchanged");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            foreach (ConfigEntry<bool> gate in new[] { plugin._enabled, plugin._difficultyModifiersEnabled, plugin._modifyCombatManaRegeneration })
            {
                gate.Value = false;
                ManaEqual(10f, hero, 10f, "disabled gate unchanged");
                gate.Value = true;
            }
            plugin._combatManaRegenerationMultiplier = null;
            ManaEqual(10f, hero, 10f, "missing multiplier unchanged");
            plugin._combatManaRegenerationMultiplier = new ConfigEntry<float>(1f);
            ManaEqual(10f, hero, 10f, "neutral multiplier unchanged");
            plugin._combatManaRegenerationMultiplier.Value = 2f;
            ManaEqual(10f, hero, 10f, "mana multiplier clamps at one");
            plugin._combatManaRegenerationMultiplier.Value = -1f;
            ManaEqual(0f, hero, 10f, "mana multiplier clamps at zero");
            plugin._combatManaRegenerationMultiplier.Value = 0.70f;
            plugin._modifyCombatManaRegeneration = null;
            ManaEqual(10f, hero, 10f, "missing feature gate unchanged");
            plugin._modifyCombatManaRegeneration = new ConfigEntry<bool>(true);
            plugin._enabled = null;
            ManaEqual(10f, hero, 10f, "missing master gate unchanged");
            plugin._enabled = new ConfigEntry<bool>(true);
            plugin._difficultyModifiersEnabled = null;
            ManaEqual(10f, hero, 10f, "missing difficulty gate unchanged");
        }

        private static void TestHeroEffectiveStats()
        {
            Hero hero;
            var plugin = Setup(out hero);
            var shield = new Stat(hero, CharacterStatType.ManaShield, 0.8f, 0.3f);
            var stamina = new Stat(hero, CharacterStatType.StaminaRegen, 20f, 5f);
            StatEqual(0.4f, shield, "only effective shield value scales");
            StatEqual(16f, stamina, "positive combat stamina regeneration scales");
            StatEqual(0.4f, shield, "repeated reads do not compound shield scaling");
            StatEqual(16f, stamina, "repeated reads do not compound stamina scaling");
            hero.HeroCombat.IsHeroInFight = false;
            StatEqual(0.4f, shield, "shield setting also applies out of combat");
            StatEqual(20f, stamina, "out-of-combat stamina unchanged");
            hero.HeroCombat = null;
            StatEqual(20f, stamina, "missing combat context stamina unchanged");
            hero.HeroCombat = new HeroCombat();
            foreach (CharacterStatType type in new[] { CharacterStatType.ManaShield, CharacterStatType.StaminaRegen })
            {
                foreach (float value in new[] { -20f, 0f })
                    StatEqual(value, new Stat(hero, type, value), "nonpositive stat unchanged");
                StatEqual(20f, new Stat(new Npc(), type, 20f), "NPC stat unchanged");
                StatEqual(20f, new Stat(new Hero(), type, 20f), "noncurrent hero stat unchanged");
                StatEqual(20f, new Stat(null, type, 20f), "ownerless stat unchanged");
            }
            foreach (CharacterStatType type in new[] { CharacterStatType.ManaRegen, CharacterStatType.HealthRegen, CharacterStatType.StaminaUsage })
                StatEqual(20f, new Stat(hero, type, 20f), "other stat types unchanged");
            Hero.Current = null;
            StatEqual(0.8f, shield, "missing current hero shield unchanged");
            StatEqual(20f, stamina, "missing current hero stamina unchanged");
            Hero.Current = hero;
            SteelAndBonePlugin.Instance = null;
            StatEqual(0.8f, shield, "missing plugin shield unchanged");
            StatEqual(20f, stamina, "missing plugin stamina unchanged");
            SteelAndBonePlugin.Instance = plugin;
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            StatEqual(0.8f, shield, "borrowed hero shield unchanged");
            StatEqual(20f, stamina, "borrowed hero stamina unchanged");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            foreach (ConfigEntry<bool> gate in new[] { plugin._enabled, plugin._difficultyModifiersEnabled })
            {
                gate.Value = false;
                StatEqual(0.8f, shield, "disabled gate shield unchanged");
                StatEqual(20f, stamina, "disabled gate stamina unchanged");
                gate.Value = true;
            }
            plugin._manaShieldEffectiveness.Value = 1f;
            plugin._combatStaminaRegenerationMultiplier.Value = 1f;
            StatEqual(0.8f, shield, "neutral shield multiplier unchanged");
            StatEqual(20f, stamina, "neutral stamina multiplier unchanged");
            plugin._manaShieldEffectiveness.Value = 0f;
            plugin._combatStaminaRegenerationMultiplier.Value = 0f;
            StatEqual(0f, shield, "zero shield multiplier supported");
            StatEqual(0f, stamina, "zero stamina multiplier supported");
            Hero.Current = null;
            SteelAndBonePlugin.Instance = null;
        }

        private static void StatEqual(float expected, Stat stat, string message)
        {
            float originalBase = stat.BaseValue;
            float originalNative = stat.NativeModifiedValue;
            Equal(expected, SteelAndBonePlugin.StatResult(stat), message);
            Equal(originalBase, stat.BaseValue, message + " preserves saved base");
            Equal(originalNative, stat.NativeModifiedValue, message + " preserves native effective backing value");
        }

        private static void Equal(float expected, float actual, string message)
        {
            if (float.IsNaN(actual) || Math.Abs(expected - actual) > 0.0001f)
                throw new InvalidOperationException(message + ": expected " + expected + ", got " + actual);
        }
    }

    internal sealed class ConfigEntry<T>
    {
        internal T Value;
        internal ConfigEntry(T value) { Value = value; }
    }
    internal enum CharacterStatType { ManaShield, StaminaRegen, ManaRegen, HealthRegen, StaminaUsage }
    internal sealed class Stat
    {
        internal object Owner;
        internal CharacterStatType Type;
        internal float BaseValue;
        internal float NativeModifiedValue;
        internal Stat(object owner, CharacterStatType type, float value, float? baseValue = null)
        { Owner = owner; Type = type; NativeModifiedValue = value; BaseValue = baseValue ?? value; }
    }
    internal sealed class CharacterStats { internal Stat ManaShield; }
    internal sealed class HeroCombat { internal bool IsHeroInFight = true; }
    internal sealed class Hero
    {
        internal static Hero Current;
        internal bool HasBeenDiscarded;
        internal HeroCombat HeroCombat = new HeroCombat();
        internal CharacterStats CharacterStats = new CharacterStats();
    }
    internal sealed class Npc { }
    internal static class Mathf { internal static float Clamp01(float value) { return Math.Min(1f, Math.Max(0f, value)); } }
}

namespace Grailwright.Shared
{
    internal static class BorrowedHeroContext { internal static bool IsActive; }
}
