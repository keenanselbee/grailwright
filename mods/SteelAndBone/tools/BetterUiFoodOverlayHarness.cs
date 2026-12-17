using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;

namespace SteelAndBone
{
    public sealed partial class SteelAndBonePlugin
    {
        private const float NeutralTolerance = 0.0001f;
        private const string StandardFoodRecoveryGraphGuid = "food";
        private static readonly FieldInfo SkillVariableOverridesField = typeof(Skill).GetField("_variableOverrides");
        private static BetterUiFoodOverlayAdapter _betterUiFoodOverlay;
        [ThreadStatic] private static FoodSkillOverrideState _activeFoodSkillOverrideState;
        private bool _betterUiFoodOverlayFailed;
        private bool _enabled = true;
        private float _rate = 0.25f, _duration = 4, _stamina = 1;
        private int _warnings;
        private static SteelAndBonePlugin Instance;
        private bool FoodRecoveryModifierIsEffective() { return _enabled; }
        private float PresetFoodHealthRateMultiplier() { return _rate; }
        private float PresetFoodHealthDurationMultiplier() { return _duration; }
        private float PresetFoodStaminaRate() { return _stamina; }
        private void Warn(string message) { _warnings++; }
        private static void CaptureActiveFoodStatuses(Hero hero, HashSet<Status> result) { }
        // PRODUCTION_FOOD_METHODS

        private static void Check(bool condition, string message)
        {
            if (!condition) { throw new Exception(message); }
        }

        private static BetterUiFoodOverlayAdapter Resolve(Type helper)
        {
            BetterUiFoodOverlayAdapter result;
            Check(BetterUiFoodOverlayAdapter.TryCreate(helper, typeof(Item), typeof(Color), typeof(ValueTuple<string, Color>), out result), "Expected supported helper " + helper);
            return result;
        }

        // The fixture parent executes through real Harmony and production callbacks.
        private static List<Better_UI.Patches.ConsumableEffect> Collect(Item item, Action nested = null, bool fail = false)
        {
            Better_UI.Patches.ConsumableEffectHelper.Nested = nested;
            Better_UI.Patches.ConsumableEffectHelper.Fail = fail;
            return Better_UI.Patches.ConsumableEffectHelper.GetEffects(item, false);
        }

        private static void Patch(Harmony harmony)
        {
            Type patch = _betterUiFoodOverlay.UsesCollector ? typeof(BetterUiEffectCollectorPatch) : typeof(BetterUiConsumableEffectPatch);
            harmony.Patch(_betterUiFoodOverlay.Target,
                prefix: new HarmonyMethod(patch.GetMethod("Prefix")),
                postfix: new HarmonyMethod(patch.GetMethod("Postfix")),
                finalizer: new HarmonyMethod(patch.GetMethod("Finalizer")));
        }

        public static void Run()
        {
            Instance = new SteelAndBonePlugin();
            Hero.Current = new Hero();
            _betterUiFoodOverlay = Resolve(typeof(Better_UI.Patches.ConsumableEffectHelper));
            Check(_betterUiFoodOverlay.UsesCollector, "New parent selects collector only");
            Check(!Resolve(typeof(LegacyHelper)).UsesCollector, "Old parent selects legacy only");
            BetterUiFoodOverlayAdapter absent;
            Check(!BetterUiFoodOverlayAdapter.TryCreate(null, typeof(Item), typeof(Color), typeof(ValueTuple<string, Color>), out absent), "Absent parent");
            Check(!BetterUiFoodOverlayAdapter.TryCreate(typeof(ChangedCollector), typeof(Item), typeof(Color), typeof(ValueTuple<string, Color>), out absent), "Changed collector must never fall back to valid wrapper");
            Check(!BetterUiFoodOverlayAdapter.TryCreate(typeof(BadCount), typeof(Item), typeof(Color), typeof(ValueTuple<string, Color>), out absent), "Wrong count contract");
            Harmony harmony = new Harmony("steel-and-bone.food-harness");
            Patch(harmony);
            Item item = new Item();
            Skill skill = item.ItemEffectsSkills[0];
            List<SkillVariable> original = skill._variableOverrides;
            Action assertNative = () => Check(skill.GetVariable("AddValue", null) == 8 && skill.GetVariable("Duration", null) == 30 && _activeFoodSkillOverrideState == null, "Original values and transaction restored");
            var icons = Collect(item);
            Check(icons.Count == 2 && icons[0].Text == "+240/120s" && icons[1].Text == "+120/120s", "Icons receive adjusted health and stamina");
            Check(icons[1].Kind == Better_UI.Patches.EffectKind.Stamina && !icons[1].Permanent && icons[1].Color == new Color(0.4f, 1, 0.4f, 1), "Typed green temporary stamina");
            Check(Better_UI.Patches.ConsumableEffectHelper.LastEffectCount == icons.Count, "Icon count follows result");
            assertNative();
            string text = Better_UI.Patches.ConsumableEffectHelper.GetConsumableEffect(item, false).Item1;
            Check(text == "+240/120s +120/120s", "Text uses the same collector exactly once");
            _betterUiFoodOverlay.AppendStamina(icons, "+120/120s", new Color(0.4f, 1, 0.4f, 1));
            Check(icons.Count == 2 && Better_UI.Patches.ConsumableEffectHelper.LastEffectCount == 2, "Repeated completion cannot duplicate stamina or drift count");
            Collect(item, () => {
                Check(skill.GetVariable("AddValue", null) == 2, "Outer override active");
                Check(Collect(item)[0].Text == "+240/120s", "Nested collector does not multiply twice");
                Check(skill.GetVariable("Duration", null) == 120, "Nested cleanup preserves outer override");
                Item shared = new Item(); shared.ItemEffectsSkills[0] = skill;
                Check(Collect(shared)[0].Text == "+240/120s", "Nested item sharing a skill borrows its active transaction");
                try { Collect(item, null, true); } catch (InvalidOperationException) { }
                Check(skill.GetVariable("Duration", null) == 120, "Nested exception preserves outer override");
            });
            assertNative();
            try { Collect(item, null, true); } catch (InvalidOperationException) { }
            assertNative();
            Check(original.Count == 0 && ReferenceEquals(original, skill._variableOverrides), "Original list identity and values preserved");
            item.ItemEffectsSkills.Add(skill);
            Check(Collect(item)[0].Text == "+240/120s", "Repeated skill reference is adjusted once");
            item.ItemEffectsSkills.RemoveAt(1);
            Instance._stamina = 0;
            Check(Collect(item).Count == 1 && Better_UI.Patches.ConsumableEffectHelper.LastEffectCount == 1, "Zero stamina retains adjusted health and native count");
            Instance._stamina = 2.5f; Instance._rate = 0.5f; Instance._duration = 2;
            var changed = Collect(item);
            Check(changed[0].Text == "+240/60s" && changed[1].Text == "+150/60s", "Live multiplier refresh has no stale data");
            Instance._enabled = false;
            Check(Collect(item).Single().Text == "+240/30s", "Disabled recovery is native");
            Instance._enabled = true;
            item.Template.IsPotion = true;
            Check(Collect(item).Single().Text == "+240/30s", "Potion remains native");
            item.Template.IsPotion = false; item.IsEdible = false;
            Check(Collect(item).Single().Text == "+240/30s", "Nonfood remains native");
            item.IsEdible = true; Hero.Current = null;
            Check(Collect(item).Single().Text == "+240/30s", "No Hero remains native");
            Hero.Current = new Hero();
            Better_UI.Patches.ConsumableEffectHelper.ReturnNull = true;
            Check(Collect(item) == null, "Unsupported runtime result remains the parent's result");
            assertNative();
            Better_UI.Patches.ConsumableEffectHelper.ReturnNull = true;
            Check(Collect(item) == null, "Inactive adapter preserves later parent results");
            Check(Instance._warnings == 1 && Collect(item).Single().Text == "+240/30s", "Runtime failure disables optional behavior with one diagnostic");
            Instance._betterUiFoodOverlayFailed = false;
            harmony.UnpatchSelf();
            _betterUiFoodOverlay = Resolve(typeof(LegacyHelper));
            Patch(harmony);
            var legacy = LegacyHelper.GetConsumableEffect(item, false);
            Check(legacy.Item1.Contains("+240/60s") && legacy.Item1.Contains("+150/60s") && LegacyHelper.LastEffectCount == 2, "Legacy text shares adjusted health and adds one stamina with consistent count");
            assertNative();
            LegacyHelper.Empty = true;
            var emptyLegacy = LegacyHelper.GetConsumableEffect(item, false);
            Check(emptyLegacy.Item1 == "+150/60s" && LegacyHelper.LastEffectCount == 1, "Empty legacy result gains one effect and one count");
            LegacyHelper.Empty = false;
            harmony.UnpatchSelf();
            Check(LegacyHelper.GetConsumableEffect(item, false).Item1 == "+240/30s", "Unpatch restores parent");
            Console.WriteLine("Better UI food behavior passed through real Harmony: shared icons/text, legacy, nested success/error, restoration, live values, disabled, zero, potion/nonfood, counts, inactive failure, and unpatch.");
        }

        public static void ValidateBindings(string dll, string managed, string core, bool expectCollector)
        {
            AppDomain.CurrentDomain.AssemblyResolve += (sender, request) => {
                AssemblyName name = new AssemblyName(request.Name);
                foreach (string directory in new[] { managed, core }) {
                    string path = System.IO.Path.Combine(directory, name.Name + ".dll");
                    if (System.IO.File.Exists(path)) { return Assembly.LoadFrom(path); }
                }
                return null;
            };
            Assembly parent = Assembly.LoadFrom(System.IO.Path.GetFullPath(dll));
            Type helper = parent.GetType("Better_UI.Patches.ConsumableEffectHelper", true);
            Type item = Assembly.Load("TG.Main").GetType("Awaken.TG.Main.Heroes.Items.Item", true);
            Type color = Assembly.Load("UnityEngine.CoreModule").GetType("UnityEngine.Color", true);
            BetterUiFoodOverlayAdapter adapter;
            Check(BetterUiFoodOverlayAdapter.TryCreate(helper, item, color, typeof(ValueTuple<,>).MakeGenericType(typeof(string), color), out adapter), "Actual parent binding rejected: " + dll);
            Check(adapter.UsesCollector == expectCollector, "Actual parent selected wrong route");
            Console.WriteLine("Actual parent contract accepted: " + parent.GetName().Version + " -> " + adapter.Target.Name);
        }
    }
}

public sealed class Hero { public static Hero Current; }
public sealed class Status { }
public sealed class ItemTemplate { public bool IsPotion; }
public sealed class Item { public bool IsEdible = true; public ItemTemplate Template = new ItemTemplate(); public List<Skill> ItemEffectsSkills = new List<Skill> { new Skill() }; }
public sealed class Graph { public string GUID = "food"; }
public enum AliveStatType { HealthRegen }
public sealed class SkillVariable { public string Name; public float Value; public SkillVariable Copy() { return new SkillVariable { Name = Name, Value = Value }; } }
public sealed class Skill
{
    public Graph Graph = new Graph();
    public List<SkillVariable> _variableOverrides = new List<SkillVariable>();
    public AliveStatType GetRichEnum(string name) { return AliveStatType.HealthRegen; }
    public float? GetVariable(string name, Hero hero) { var value = _variableOverrides.FirstOrDefault(v => v.Name == name); return value != null ? value.Value : name == "Duration" ? 30 : 8; }
    public void OverrideVariable(string name, float value) { _variableOverrides.RemoveAll(v => v.Name == name); _variableOverrides.Add(new SkillVariable { Name = name, Value = value }); }
}
public struct Color
{
    private readonly float r, g, b, a;
    public Color(float red, float green, float blue, float alpha) { r = red; g = green; b = blue; a = alpha; }
    public static Color white = new Color(1, 1, 1, 1);
    public static bool operator ==(Color x, Color y) { return x.Equals(y); }
    public static bool operator !=(Color x, Color y) { return !x.Equals(y); }
    public override bool Equals(object o) { return o is Color && ((Color)o).r == r && ((Color)o).g == g && ((Color)o).b == b && ((Color)o).a == a; }
    public override int GetHashCode() { return r.GetHashCode(); }
}
public static class ColorUtility { public static string ToHtmlStringRGB(Color color) { return "FF0000"; } }
public static class Mathf { public static float Max(float a, float b) { return Math.Max(a, b); } public static int RoundToInt(float n) { return (int)Math.Round(n); } }
public static class LegacyHelper
{
    public static int LastEffectCount { get; private set; }
    public static bool Empty;
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static ValueTuple<string, Color> GetConsumableEffect(Item item, bool log)
    {
        LastEffectCount = Empty ? 0 : 1;
        Skill skill = item.ItemEffectsSkills[0];
        float duration = skill.GetVariable("Duration", null).Value;
        return new ValueTuple<string, Color>(Empty ? null : "+" + skill.GetVariable("AddValue", null).Value * duration + "/" + duration + "s", Color.white);
    }
}
public static class ChangedCollector
{
    public static int LastEffectCount { get; private set; }
    public static int GetEffects(Item item, bool log) { return 0; }
    public static ValueTuple<string, Color> GetConsumableEffect(Item item, bool log) { return default(ValueTuple<string, Color>); }
}
public static class BadCount
{
    public static int LastEffectCount { get { return 0; } }
    public static ValueTuple<string, Color> GetConsumableEffect(Item item, bool log) { return default(ValueTuple<string, Color>); }
}
namespace Better_UI.Patches
{
    public enum EffectKind { Health, Stamina }
    public struct ConsumableEffect
    {
        public readonly string Text; public readonly Color Color; public readonly EffectKind Kind; public readonly bool Permanent;
        public ConsumableEffect(string text, Color color, EffectKind kind, bool permanent) { Text = text; Color = color; Kind = kind; Permanent = permanent; }
    }
    public static class ConsumableEffectHelper
    {
        public static int LastEffectCount { get; private set; }
        public static Action Nested;
        public static bool Fail;
        public static bool ReturnNull;
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static ValueTuple<string, Color> GetConsumableEffect(Item item, bool log)
        {
            return new ValueTuple<string, Color>(string.Join(" ", GetEffects(item, log).Select(effect => effect.Text)), Color.white);
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static List<ConsumableEffect> GetEffects(Item item, bool log)
        {
            Action nested = Nested; bool fail = Fail; Nested = null; Fail = false;
            if (nested != null) { nested(); }
            if (fail) { throw new InvalidOperationException("parent failure"); }
            if (ReturnNull) { ReturnNull = false; return null; }
            Skill skill = item.ItemEffectsSkills[0];
            float duration = skill.GetVariable("Duration", null).Value;
            LastEffectCount = 1;
            return new List<ConsumableEffect> { new ConsumableEffect("+" + skill.GetVariable("AddValue", null).Value * duration + "/" + duration + "s", Color.white, EffectKind.Health, false) };
        }
    }
}
