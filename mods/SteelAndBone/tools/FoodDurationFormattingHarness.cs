using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace SteelAndBone
{
    // Native doubles bound to the actual production patches below. Harmony must
    // execute their prefixes/finalizers, including nested calls and exceptions.
    public interface ICharacter { }
    public sealed class TokenText
    {
        public TokenType Type = TokenType.SkillVariable;
        public string FormatSpecifier;
        public int AdditionalInt;
    }
    public sealed class TokenType
    {
        public static readonly TokenType SkillVariable = new TokenType();
        public static CultureInfo Culture = CultureInfo.InvariantCulture;
        public static Action DuringResolve;
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static string GetVariable(TokenText token, string input, ICharacter owner, object payload)
        {
            DuringResolve?.Invoke();
            Item item = (Item)payload;
            if (item.ThrowToken) { throw new InvalidOperationException("native token failure"); }
            return item.Values[input].ToString(token.FormatSpecifier, Culture).Replace(' ', '\u00a0');
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static string Resolve(TokenText token, string input, Item item)
        {
            return GetVariable(token, input, null, item);
        }
    }
    public sealed class Graph { public string GUID; }
    public static class AliveStatType { public static readonly object HealthRegen = new object(); }
    public sealed class Skill
    {
        public Graph Graph;
        public object Stat = AliveStatType.HealthRegen;
        public object GetRichEnum(string name) { return Stat; }
    }
    public sealed class Template { public bool IsPotion; }
    public sealed class Item
    {
        public Template Template = new Template();
        public bool IsEdible = true;
        public bool Adjusted;
        public bool ThrowToken;
        public readonly Dictionary<int, Skill> Skills = new Dictionary<int, Skill>();
        public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
        public Skill SkillForVariable(string input, int index)
        {
            Skill skill;
            return Skills.TryGetValue(index, out skill) ? skill : null;
        }
    }
    public sealed class ExistingItemDescriptor
    {
        public Item ExistingItem;
        public Func<string> Body;
        public string ItemDescription
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            get { return Body(); }
        }
    }
    public sealed class Stat
    {
        public float BaseValue;
        public readonly List<StatTweak> Tweaks = new List<StatTweak>();
        public float Value
        {
            get { float value = BaseValue; foreach (StatTweak tweak in Tweaks) { value *= tweak.Multiplier; } return value; }
        }
    }
    public class StatTweak
    {
        private readonly Stat _stat;
        public readonly float Multiplier;
        public bool MarkedNotSaved;
        public virtual bool IsNotSaved { get { return false; } }
        public StatTweak(Stat stat, float multiplier, object priority, object operation, Hero hero)
        {
            _stat = stat; Multiplier = multiplier; stat.Tweaks.Add(this);
        }
        public void Discard() { _stat.Tweaks.Remove(this); }
    }
    public static class TweakPriority { public static readonly object Multiply = new object(); }
    public static class OperationType { public static readonly object Multi = new object(); }
    public sealed class HeroStats { public Stat ParryStaminaDamageMultiplier = new Stat { BaseValue = .4f }; }
    public sealed class Hero : ICharacter
    {
        public static Hero Current = new Hero();
        public HeroStats HeroStats = new HeroStats();
    }
    public sealed class Damage { public object DamageDealerPure; }
    public sealed class HealthElement { }
    public sealed class NpcElement { public bool Eligible = true; public float Tenacity = .70f; }
    public sealed class HookResult<T, U> { public U Value; }
    public sealed class HeroParry
    {
        public Action DuringParry;
        public bool Throw;
        public float Observed;
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void OnTakingDamage(HookResult<HealthElement, Damage> hook)
        {
            Observed = 100f * Hero.Current.HeroStats.ParryStaminaDamageMultiplier.Value;
            DuringParry?.Invoke();
            if (Throw) { throw new InvalidOperationException("native parry failure"); }
        }
    }

    public partial class SteelAndBonePlugin
    {
        private const string StandardFoodRecoveryGraphGuid = "1c2da8428b5a74142b93ed84593676a9";
        private static SteelAndBonePlugin Instance;
        [ThreadStatic] private static ItemDescriptionPatchState _activeFoodDescriptionState;
        private bool _enabled = true;
        private bool _parrySawWeakness;
        private float _diagnostic;
        private sealed class FoodSkillOverrideState { internal Item Item; internal bool Restored; internal bool WasAdjusted; }
        private sealed class ParryItemDescriptionPatchState { }
        private FoodSkillOverrideState ApplyFoodSkillOverrides(Item item, Hero hero)
        {
            if (!_enabled) { return null; }
            FoodSkillOverrideState state = new FoodSkillOverrideState { Item = item, WasAdjusted = item.Adjusted };
            item.Adjusted = true;
            return state;
        }
        private static void RestoreFoodSkillOverrides(FoodSkillOverrideState state)
        {
            if (state == null || state.Restored) { return; }
            state.Restored = true; state.Item.Adjusted = state.WasAdjusted;
        }
        private ParryItemDescriptionPatchState ApplyParryItemDescriptionValue(Item item, Hero hero) { return null; }
        private static void RestoreParryItemDescriptionValue(ParryItemDescriptionPatchState state) { }
        private static string ReplaceParryItemDescription(ParryItemDescriptionPatchState state, string text) { return text; }
        private string AppendFoodStaminaDescription(FoodSkillOverrideState state, string text) { return text; }
        private void Warn(string text) { throw new Exception(text); }
        private bool TryGetTenacity(Damage damage, NpcElement target, bool weakness, out float tenacity)
        {
            _parrySawWeakness |= weakness;
            tenacity = target == null ? 0 : target.Tenacity;
            return _enabled && target != null && target.Eligible;
        }
        private void LogDifficultyDiagnostic(string name, float before, float after, float multiplier) { _diagnostic = multiplier; }

        // PRODUCTION_METHODS

        private static void Equal(string expected, string actual, string label)
        {
            if (expected != actual) { throw new Exception(label + ": expected " + expected + ", got " + actual); }
        }
        private static void Near(float expected, float actual, string label)
        {
            if (Math.Abs(expected - actual) > .0001f) { throw new Exception(label + ": expected " + expected + ", got " + actual); }
        }
        private static void Check(bool condition, string label) { if (!condition) { throw new Exception(label); } }
        private static void ExpectFailure(Action action)
        {
            try { action(); } catch (InvalidOperationException) { return; }
            throw new Exception("Expected native exception to survive finalizer");
        }
        private static Item Food()
        {
            Item item = new Item();
            item.Skills[0] = new Skill { Graph = new Graph { GUID = StandardFoodRecoveryGraphGuid } };
            item.Values["DurationCalculated"] = 479.9998f;
            item.Values["HealValue"] = 123.4567f;
            return item;
        }
        private static string Describe(Item item, TokenText token, string input = "DurationCalculated")
        {
            return new ExistingItemDescriptor { ExistingItem = item, Body = () => TokenType.Resolve(token, input, item) }.ItemDescription;
        }
        public static void Run()
        {
            Instance = new SteelAndBonePlugin();
            Harmony harmony = new Harmony("steel-and-bone.food-duration-parry-fixture");
            harmony.Patch(AccessTools.Method(typeof(TokenType), "GetVariable"),
                prefix: new HarmonyMethod(typeof(FoodDurationTokenPatch), "Prefix"),
                postfix: new HarmonyMethod(typeof(FoodDurationTokenPatch), "Postfix"),
                finalizer: new HarmonyMethod(typeof(FoodDurationTokenPatch), "Finalizer"));
            harmony.Patch(AccessTools.PropertyGetter(typeof(ExistingItemDescriptor), "ItemDescription"),
                prefix: new HarmonyMethod(typeof(ItemDescriptionPatch), "Prefix"),
                postfix: new HarmonyMethod(typeof(ItemDescriptionPatch), "Postfix"),
                finalizer: new HarmonyMethod(typeof(ItemDescriptionPatch), "Finalizer"));
            harmony.Patch(AccessTools.Method(typeof(HeroParry), "OnTakingDamage"),
                prefix: new HarmonyMethod(typeof(TenacityParryPatch), "Prefix"),
                finalizer: new HarmonyMethod(typeof(TenacityParryPatch), "Finalizer"));
            TestFood();
            TestParry();
            Console.WriteLine("Food duration and parry Tenacity real Harmony regressions passed.");
        }
        private static void TestFood()
        {
            Item item = Food();
            TokenText token = new TokenText();
            Equal("480", Describe(item, token), "x8 duration hides float residue");
            Check(token.FormatSpecifier == null && !item.Adjusted && _activeFoodDescriptionState == null, "descriptor restores native state");
            Equal("479.9998", TokenType.Resolve(token, "DurationCalculated", item), "outside descriptor keeps native precision");
            item.Values["DurationCalculated"] = 240f;
            Equal("240", Describe(item, token), "x4 duration");
            item.Values["DurationCalculated"] = 480.125f;
            Equal("480.125", Describe(item, token), "fractional Custom duration");
            TokenType.Culture = CultureInfo.GetCultureInfo("de-DE");
            Equal("480,125", Describe(item, token), "selected locale");
            TokenType.Culture = CultureInfo.InvariantCulture;
            token.FormatSpecifier = "F4";
            Equal("480.1250", Describe(item, token), "authored precision wins");
            Equal("F4", token.FormatSpecifier, "authored precision restored");
            token.FormatSpecifier = "";
            item.Values["DurationCalculated"] = 479.9998f;
            Equal("480", Describe(item, token), "empty format supported");
            Equal("", token.FormatSpecifier, "empty format restored exactly");
            Equal("123.4567", Describe(item, token, "HealValue"), "health token remains native");
            token.Type = new TokenType();
            Equal("479.9998", Describe(item, token), "nonvariable token untouched");
            token.Type = TokenType.SkillVariable;
            token.AdditionalInt = 1;
            item.Skills[1] = new Skill { Graph = new Graph { GUID = "other-effect" } };
            Equal("479.9998", Describe(item, token), "indexed other effect untouched");
            item.Skills[1] = item.Skills[0];
            Equal("480", Describe(item, token), "indexed health food formatted");
            item.Skills[1] = new Skill { Graph = item.Skills[0].Graph, Stat = new object() };
            Equal("479.9998", Describe(item, token), "same graph nonhealth untouched");
            token.AdditionalInt = 0;
            item.Template.IsPotion = true;
            Equal("479.9998", Describe(item, token), "potion excluded");
            item.Template.IsPotion = false;
            item.IsEdible = false;
            Equal("479.9998", Describe(item, token), "nonfood excluded");
            item.IsEdible = true;
            Instance._enabled = false;
            Equal("479.9998", Describe(item, token), "disabled recovery excluded");
            Instance._enabled = true;
            Item other = Food();
            ExistingItemDescriptor outer = new ExistingItemDescriptor { ExistingItem = item, Body = () => {
                Equal("479.9998", TokenType.Resolve(token, "DurationCalculated", other), "unrelated payload excluded");
                Equal("480", Describe(other, token), "nested descriptor formats its item");
                other.ThrowToken = true;
                ExpectFailure(() => Describe(other, token));
                other.ThrowToken = false;
                Check(!other.Adjusted, "nested failed descriptor restores its item");
                Check(ReferenceEquals(_activeFoodDescriptionState.Food.Item, item), "outer scope restored");
                return TokenType.Resolve(token, "DurationCalculated", item);
            } };
            Equal("480", outer.ItemDescription, "nested outer descriptor");
            TokenType.DuringResolve = () => {
                TokenType.DuringResolve = null;
                Equal("480", TokenType.Resolve(token, "DurationCalculated", item), "reentrant same token");
                Equal("0.###", token.FormatSpecifier, "inner call retains outer temporary format");
            };
            Equal("480", Describe(item, token), "reentrant token completion");
            item.ThrowToken = true;
            ExpectFailure(() => Describe(item, token));
            Check(token.FormatSpecifier == "" && _activeFoodDescriptionState == null && !item.Adjusted, "token and descriptor exception restoration");
            item.ThrowToken = false;
            ExistingItemDescriptor failing = new ExistingItemDescriptor { ExistingItem = item, Body = () => { throw new InvalidOperationException(); } };
            ExpectFailure(() => { string ignored = failing.ItemDescription; });
            Check(_activeFoodDescriptionState == null && !item.Adjusted, "descriptor-only exception restoration");
            Near(479.9998f, item.Values["DurationCalculated"], "gameplay duration unchanged");
            Near(123.4567f, item.Values["HealValue"], "gameplay healing unchanged");
        }
        private static void TestParry()
        {
            HookResult<HealthElement, Damage> hook = new HookResult<HealthElement, Damage> {
                Value = new Damage { DamageDealerPure = new NpcElement() }
            };
            HeroParry parry = new HeroParry();
            parry.OnTakingDamage(hook);
            Near(26f, parry.Observed, "70 percent Tenacity retains 65 percent of native parry multiplier");
            Near(.65f, Instance._diagnostic, "diagnostic reflects half strength");
            Near(.4f, Hero.Current.HeroStats.ParryStaminaDamageMultiplier.Value, "native multiplier restored");
            Check(!Instance._parrySawWeakness, "parry route does not apply direct-hit weakness relief");
            NpcElement target = (NpcElement)hook.Value.DamageDealerPure;
            target.Eligible = false;
            parry.OnTakingDamage(hook);
            Near(40f, parry.Observed, "excluded attacker stays native");
            target.Eligible = true;
            Instance._enabled = false;
            parry.OnTakingDamage(hook);
            Near(40f, parry.Observed, "disabled Tenacity stays native");
            Instance._enabled = true;
            target.Tenacity = .2f;
            parry.DuringParry = () => {
                parry.DuringParry = null;
                HeroParry nested = new HeroParry { Throw = true };
                ExpectFailure(() => nested.OnTakingDamage(hook));
                Near(.36f, Hero.Current.HeroStats.ParryStaminaDamageMultiplier.Value, "nested failed parry restores outer tweak");
            };
            parry.Throw = true;
            ExpectFailure(() => parry.OnTakingDamage(hook));
            Near(36f, parry.Observed, "20 percent Tenacity retains 90 percent");
            Near(.4f, Hero.Current.HeroStats.ParryStaminaDamageMultiplier.Value, "failed native parry restores native multiplier");
            Check(Hero.Current.HeroStats.ParryStaminaDamageMultiplier.Tweaks.Count == 0, "no leaked parry tweaks");
            hook.Value.DamageDealerPure = Hero.Current;
            parry.Throw = false;
            parry.OnTakingDamage(hook);
            Near(40f, parry.Observed, "non-NPC attacker untouched");
        }
    }
}
