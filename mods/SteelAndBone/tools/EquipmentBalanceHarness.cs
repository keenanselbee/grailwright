using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors;
using Awaken.TG.Main.Skills;
using Awaken.TG.Main.Skills.Passives;
using Unity.VisualScripting;

namespace HarmonyLib {
    public sealed class HarmonyMethod : Attribute { public HarmonyMethod(Type type, string name) { } }
    public sealed class CodeInstruction {
        public System.Reflection.Emit.OpCode opcode;
        public object operand;
        public bool Calls(MethodInfo method) => operand == method;
    }
    public static class AccessTools {
        public static MethodInfo Method(Type type, string name, Type[] args = null) {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
            return args == null ? type.GetMethod(name, flags) : type.GetMethod(name, flags, null, args, null);
        }
        public static MethodInfo DeclaredMethod(Type type, string name, Type[] args = null) => type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static, null, args, null);
        public static MethodInfo PropertyGetter(Type type, string name) => type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)?.GetGetMethod(true);
    }
}

namespace BepInEx.Configuration {
    public sealed class ConfigEntry<T> { public T Value { get; set; } }
}

namespace Awaken.TG.Main.Character {
    public class ICharacter { }
}

namespace Awaken.TG.Main.General.StatTypes {
    public class StatType { public StatType(string name) { DisplayName = name; } public string DisplayName { get; } }
    public sealed class CharacterStatType : StatType { private CharacterStatType(string n) : base(n) { } public static readonly CharacterStatType DebuffStrength = new CharacterStatType("Debuff strength"); public static readonly CharacterStatType DebuffDuration = new CharacterStatType("Debuff duration"); public static readonly CharacterStatType RangedDamageMultiplier = new CharacterStatType("Ranged damage"); public static readonly CharacterStatType StaminaUsageMultiplier = new CharacterStatType("Stamina usage"); public static readonly CharacterStatType ManaShield = new CharacterStatType("Mana shield"); public static readonly CharacterStatType MeleeDamageMultiplier = new CharacterStatType("Melee damage"); }
    public sealed class HeroStatType : StatType { private HeroStatType(string n) : base(n) { } public static readonly HeroStatType OutgoingBuildupMultiplier = new HeroStatType("Outgoing buildup"); public static readonly HeroStatType SneakDamageMultiplier = new HeroStatType("Sneak damage"); public static readonly HeroStatType CriticalDamageMultiplier = new HeroStatType("Critical damage"); public static readonly HeroStatType BowDrawSpeed = new HeroStatType("Bow draw speed"); public static readonly HeroStatType RangedCriticalChance = new HeroStatType("Ranged critical chance"); public static readonly HeroStatType WeakSpotDamageMultiplier = new HeroStatType("Weak spot damage"); }
}

namespace Awaken.TG.Main.Heroes.Stats {
    public class Stat { public float BaseValue { get; set; } public object Owner { get; set; } public Awaken.TG.Main.Heroes.Items.ItemStatType Type { get; set; } }
}

namespace Awaken.TG.Main.Heroes {
    using Awaken.TG.Main.Character;
    public sealed class RecalculableStat { public float ModifiedValue { get; set; } public int RecalculateCount { get; private set; } public void RecalculateTweaks() => RecalculateCount++; }
    public sealed class CharacterStats { public RecalculableStat DebuffStrength { get; } = new RecalculableStat(); public RecalculableStat RangedDamageMultiplier { get; } = new RecalculableStat(); public RecalculableStat StaminaUsageMultiplier { get; } = new RecalculableStat(); public RecalculableStat ManaShield { get; } = new RecalculableStat(); public RecalculableStat MeleeDamageMultiplier { get; } = new RecalculableStat(); }
    public sealed class HeroStats { public RecalculableStat SneakDamageMultiplier { get; } = new RecalculableStat(); public RecalculableStat CriticalDamageMultiplier { get; } = new RecalculableStat(); public RecalculableStat BowDrawSpeed { get; } = new RecalculableStat(); public RecalculableStat RangedCriticalChance { get; } = new RecalculableStat(); public RecalculableStat WeakSpotDamageMultiplier { get; } = new RecalculableStat(); }
    public class Hero : ICharacter { public static Hero Current { get; set; } public CharacterStats CharacterStats { get; } = new CharacterStats(); public HeroStats HeroStats { get; } = new HeroStats(); }
}

namespace Awaken.TG.Main.Heroes.Items.Attachments { public sealed class ItemStatsAttachment { public float minDamage; public float maxDamage; } }

namespace Awaken.TG.Main.Heroes.Items {
    using System.Collections.Generic;
    using Awaken.TG.Main.Skills;
    public sealed class ItemTemplate { public ItemTemplate(string guid) { GUID = guid; } public string GUID { get; set; } public Awaken.TG.Main.Heroes.Items.Attachments.ItemStatsAttachment Stats; public T GetAttachment<T>() where T : class => Stats as T; }
    public sealed class Item { public Item(string guid) { Template = new ItemTemplate(guid); } public ItemTemplate Template { get; set; } public List<Skill> ItemEffectsSkills { get; } = new List<Skill>(); public bool IsShortBow, IsMediumBow, IsHeavyBow, IsArrow; public ICharacter Character; }
    public sealed class ItemStatType { public ItemStatType() { } public static readonly ItemStatType CriticalDamageMultiplier = new ItemStatType(); public static readonly ItemStatType BaseMinDmg = new ItemStatType(); public static readonly ItemStatType BaseMaxDmg = new ItemStatType(); public static readonly ItemStatType Armor = new ItemStatType(); }
}

namespace Awaken.TG.Main.Heroes.Stats {
    using Awaken.TG.Main.Heroes.Items;
    public sealed class ItemStat : Stat {
        public ItemStat(Item owner, ItemStatType type, float modifiedValue) { Owner = owner; Type = type; NativeModifiedValue = modifiedValue; BaseValue = modifiedValue; }
        public float NativeModifiedValue { get; set; }
        public int RecalculateCount { get; private set; }
        public void RecalculateTweaks(bool _) => RecalculateCount++;
        public float ModifiedValue => NativeModifiedValue;
    }
}

namespace Awaken.TG.Main.Heroes.Stats.Tweaks { using Awaken.TG.Main.Heroes.Stats; public sealed class TweakSystem { public void Recalculate(Stat stat) { } } }

namespace Awaken.TG.Main.Heroes.Statuses {
    using Awaken.TG.Main.Heroes.Items;
    public sealed class StatusTemplate { public StatusTemplate(string guid) { GUID = guid; } public string GUID { get; set; } }
    public sealed class StatusSourceInfo { public Item Item; public Item GetSourceItemSafe => Item; }
    public sealed class Status { public StatusTemplate Template; public StatusSourceInfo SourceInfo; }
}

namespace Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors {
    using Awaken.TG.Main.Heroes.Items;
    public sealed class ExistingItemDescriptor { public ExistingItemDescriptor(Item item) { ExistingItem = item; } public Item ExistingItem { get; } public string ItemDescription => "native"; }
}

namespace Awaken.TG.Main.Skills {
    using System;
    using System.Collections.Generic;
    using Awaken.TG.Main.Character;
    using Awaken.TG.Main.Heroes.Items;
    using Awaken.TG.Main.Heroes.Statuses;
    public sealed class SkillGraph { public SkillGraph(string guid) { GUID = guid; } public string GUID { get; set; } }
    public sealed class Skill {
        public static Action<Skill, string, RefFloat> VariablePostfix;
        private readonly Dictionary<string, float?> _variables = new Dictionary<string, float?>();
        private readonly Dictionary<string, object> _richEnums = new Dictionary<string, object>();
        public Skill(Item item, string graph, ICharacter owner) { SourceItem = item; ParentModel = item; Graph = new SkillGraph(graph); Owner = owner; }
        public Skill(Status status, string graph, ICharacter owner) { ParentModel = status; Graph = new SkillGraph(graph); Owner = owner; }
        public Item SourceItem { get; set; } public object ParentModel { get; set; } public SkillGraph Graph { get; set; } public ICharacter Owner { get; set; } public object RichEnum { get; set; } public bool CalculateUndertowStat { get; set; } public bool CalculateValueWithGain { get; set; } public string ComputedGainName { get; set; } = "GainValue"; public int Level { get; set; }
        public void SetVariable(string name, float? value) => _variables[name] = value;
        public void SetRichEnum(string name, object value) => _richEnums[name] = value;
        public float? GetVariable(string name, ICharacter character) {
            float? native = _variables.TryGetValue(name, out var v) ? v : null;
            if (CalculateValueWithGain && name == "ValueCalculated") {
                float? value = GetVariable("ModifyValue", character), gain = GetVariable(ComputedGainName, character);
                native = value.HasValue && gain.HasValue ? value.Value + gain.Value * Level : (float?)null;
            }
            if (CalculateUndertowStat && name == "StatCalculated" && Owner is Hero hero) {
                float? coefficient = GetVariable("StatPreCalculated", character);
                native = coefficient.HasValue ? hero.HeroStats.SneakDamageMultiplier.ModifiedValue * coefficient.Value : (float?)null;
            }
            var r = new RefFloat { Value = native }; VariablePostfix?.Invoke(this, name, r); return r.Value;
        }
        public object GetRichEnum(string name) => _richEnums.TryGetValue(name, out var value) ? value : RichEnum;
    }
    public sealed class RefFloat { public float? Value; }
}

namespace Awaken.TG.Main.Skills.Passives {
    using Awaken.TG.Main.Skills;
    public sealed class PassiveOperation { public float Calculate(float original, float value) => original + value; }
    public sealed class PassiveStatModifier { public PassiveStatModifier(Skill skill) { ParentModel = skill; } public Skill ParentModel { get; } public PassiveOperation OperationType { get; } = new PassiveOperation(); public float TweakFn(float original) => original; }
}

namespace Unity.VisualScripting {
    using System;
    public sealed class FlowStack { public object machine; }
    public sealed class Flow { public FlowStack stack { get; } = new FlowStack(); }
    public class Divide<T> { public Guid guid; public T Operation(Flow flow) => default(T); }
    public class GetMember { public Guid guid; private object Value(Flow flow) => null; }
}

namespace Awaken.TG.Main.Utility.Skills {
    using Awaken.TG.Main.Skills;
    public sealed class ScriptMachineWithSkill { public Skill Owner; }
}

namespace SteelAndBone {
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Reflection;
    using Awaken.TG.Main.Character;
    using Awaken.TG.Main.General.StatTypes;
    using Awaken.TG.Main.Heroes;
    using Awaken.TG.Main.Heroes.Items;
    using Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors;
    using Awaken.TG.Main.Heroes.Stats;
    using Awaken.TG.Main.Skills;
    using Awaken.TG.Main.Skills.Passives;
    using Awaken.TG.Main.Utility.Skills;
    using Unity.VisualScripting;

    public sealed class TestHarmony {
        public static readonly List<MethodInfo> PatchedMethods = new List<MethodInfo>();
        public void Patch(MethodInfo method, object prefix = null, object postfix = null, object transpiler = null) {
            if (method == null) throw new InvalidOperationException("Missing equipment patch target");
            PatchedMethods.Add(method);
        }
    }
    public partial class SteelAndBonePlugin {
        // TalentBalance has its own executable/native-contract suite.
        private void PatchTalentBalance() { }
        private void ShutdownTalentBalance() { }
        public static SteelAndBonePlugin Instance { get; set; }
        private readonly TestHarmony _harmony = new TestHarmony();
        private bool _enabled = true;
        private bool _borrowed;
        private const string PoisonRingGraphGuid = "3cc098a10aab6374aaa50c8404c77996";
        private bool DifficultyModifiersAreEnabled() => _enabled && !_borrowed;
        public void SetGate(bool enabled, bool borrowed = false) { _enabled = enabled; _borrowed = borrowed; }
        public void SetItemTweaks(bool enabled) { _enableItemTweaks = new BepInEx.Configuration.ConfigEntry<bool> { Value = enabled }; }
    }

    public static class EquipmentBalanceHarness {
        const string Spear = "083b1a542d1d1b04e9a5c4c27191b5a3", Witchglass = "af663e6eb04a6784d97e0c2163c6bdfa", Axe = "37ff164808e8a1f498fac58db24720ab", Storm = "d57bd10710dfcc74793f4e8f53468250", Mantle = "cba2c1e94f17e2246b5e2955e2bd244f", Undertow = "d914fc53933f8634f86bc518b6d279e1", LegacyUndertow = "ad9884e67e0e27a46ba79b67502f74dd", Anchor = "26f781968b8edda48994fd38f5b28882", Lightning = "c16d865e5109cdd49a185d81393421cf";
        const string Stats = "e699a32c4d76b8b48aa933b6586a5bca", Conversion = "5b62d967456f0e040aace9179c247ca2", Burn = "47ded88f9b86cbb4494d75c8d2ffa268", Buildup = "a4472ca1ed562d74086eff6cfed95bcb", StormGraph = "ea79cf5e379844f4ca8cce746fa8aa94", LightningGraph = "ea79cf5e379844f4ca8cce746fa8aa94";
        static readonly Guid BurnNode = new Guid("0cdb7728-f7f3-45fb-8a68-39259a15b653"), BuildupNode = new Guid("ae0a6125-0233-460a-90ff-aaf9eee06280");
        static SteelAndBonePlugin plugin;
        static MethodInfo Method(string type, string method) => typeof(SteelAndBonePlugin).GetNestedType(type, BindingFlags.NonPublic).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
        static object[] Invoke(string type, string method, params object[] args) { Method(type, method).Invoke(null, args); return args; }
        static T InvokeResult<T>(string type, string method, params object[] args) => (T)Method(type, method).Invoke(null, args);
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static void Equal(float? actual, float? expected, string message) => Require(actual == expected, message + $" (got {actual}, expected {expected})");
        static Skill Skill(string item, string graph, ICharacter owner, object stat = null) { var s = new Skill(new Item(item), graph, owner) { RichEnum = stat }; return s; }
        static Flow Flow(Skill s) { var f = new Flow(); f.stack.machine = new ScriptMachineWithSkill { Owner = s }; return f; }
        static void VariablePostfix(Skill skill, string variable, RefFloat value) { object[] args = { skill, variable, value.Value }; Invoke("EquipmentVariablePatch", "Postfix", args); value.Value = (float?)args[2]; }

        public static void Run() {
            plugin = new SteelAndBonePlugin(); SteelAndBonePlugin.Instance = plugin; plugin.SetItemTweaks(true); Awaken.TG.Main.Skills.Skill.VariablePostfix = VariablePostfix;
            TestHarmony.PatchedMethods.Clear();
            typeof(SteelAndBonePlugin).GetMethod("PatchEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null);
            Require(TestHarmony.PatchedMethods.All(method => method.Name != "Listeners" && method.Name != "Trigger"), "Equipment balance does not intercept native damage listeners or triggers");
            Require(TestHarmony.PatchedMethods.Any(method => method.DeclaringType == typeof(Awaken.TG.Main.Heroes.Stats.Tweaks.TweakSystem) && method.Name == "Recalculate"), "Archery curve targets native recalculation");
            Require(TestHarmony.PatchedMethods.Any(method => method.DeclaringType == typeof(ItemStat) && method.Name == "get_ModifiedValue"), "Archery cache targets ItemStat getter");
            TestVariableScopes(); TestPercevalBalance(); TestArcheryBalance(); TestUndertowAndLightning(); TestAnchorCritical(); TestFractions(); TestDescriptions(); TestWitchglassRefresh();
            Console.WriteLine("EquipmentBalance executable regressions passed.");
        }

        static readonly string[] PercevalItems = {
            "4323309a65bea5641b0ffe6ab7a53c24", "2ce633449acda5a48a11bc079ae9c855",
            "e120c9ca30eda334791a7b0fbed33afc", "21fe317dd037a0645ba91f3e67966cc5",
            "c02c53d0ad5e91a47a6daf0eb50e853b"
        };
        const string PercevalDualWieldGraph = "94249f937e6730c469fd6b60928bbcb5";
        static readonly float[] PercevalNativeShield = { .10f, .20f, .10f, .15f, .15f };
        static readonly float[] PercevalShield = { .075f, .15f, .075f, .10f, .10f };
        static readonly float[] PercevalBaseMelee = { .10f, .20f, .10f, .10f, .10f };
        static readonly float[] PercevalNativeGain = { .01f, .02f, .01f, .01f, .01f };
        static readonly float[] PercevalGain = { .005f, .01f, .005f, .005f, .005f };

        static void Near(float? actual, float expected, string message) {
            Require(actual.HasValue && Math.Abs(actual.Value - expected) < .00001f,
                message + $" (got {actual}, expected {expected})");
        }

        static Skill PercevalSkill(int piece, Hero hero, int level, bool shield) {
            var skill = Skill(PercevalItems[piece], shield ? Stats : PercevalDualWieldGraph,
                hero, shield ? CharacterStatType.ManaShield : CharacterStatType.MeleeDamageMultiplier);
            skill.CalculateValueWithGain = true;
            // These two native graphs use different gain-variable names.
            skill.ComputedGainName = shield ? "GainValue" : "ValueGain";
            skill.Level = level;
            skill.SetVariable("ModifyValue", shield ? PercevalNativeShield[piece] : PercevalBaseMelee[piece]);
            skill.SetVariable(skill.ComputedGainName, shield ? 0f : PercevalNativeGain[piece]);
            skill.SetVariable("Unrelated", 23f);
            return skill;
        }

        static void CheckPercevalPassive(Skill skill, float expected, string message) {
            object[] args = { new PassiveStatModifier(skill), 2f, 0f };
            Require(!InvokeResult<bool>("WitchglassTweakPatch", "Prefix", args), message + " handles the existing passive");
            Near((float)args[2], 2f + expected, message + " composes with the existing stat");
        }

        static void TestPercevalBalance() {
            plugin.SetGate(true); plugin.SetItemTweaks(true);
            var hero = new Hero(); Hero.Current = hero;
            foreach (int level in new[] { 0, 7, 17, 100 }) {
                float shieldSum = 0f, meleeSum = 0f;
                for (int piece = 0; piece < PercevalItems.Length; piece++) {
                    Skill shield = PercevalSkill(piece, hero, level, true);
                    Skill melee = PercevalSkill(piece, hero, level, false);
                    float expectedMelee = PercevalBaseMelee[piece] + PercevalGain[piece] * level;
                    Near(shield.GetVariable("ValueCalculated", hero), PercevalShield[piece], "Perceval shield has no upgrade gain");
                    Near(melee.GetVariable("ModifyValue", hero), PercevalBaseMelee[piece], "Perceval base melee is preserved");
                    Near(melee.GetVariable("ValueCalculated", hero), expectedMelee, "Perceval melee uses native ValueGain without a ceiling");
                    Equal(melee.GetVariable("Unrelated", hero), 23f, "Perceval unrelated variables remain native");
                    CheckPercevalPassive(shield, PercevalShield[piece], "Perceval shield passive");
                    CheckPercevalPassive(melee, expectedMelee, "Perceval dual-wield passive");
                    shieldSum += shield.GetVariable("ValueCalculated", hero).Value;
                    meleeSum += melee.GetVariable("ValueCalculated", hero).Value;
                    var armor = new ItemStat(melee.SourceItem, ItemStatType.Armor, 8f + level);
                    object[] armorArgs = { armor, armor.ModifiedValue };
                    Invoke("AnchorCriticalPatch", "Postfix", armorArgs);
                    Near((float)armorArgs[1], 8f + level, "Perceval armor is untouched by the item-stat patch");
                    Near(armor.BaseValue, 8f + level, "Perceval saved armor base is untouched");
                }
                Near(shieldSum, .50f, "Full Perceval shield at every internal level");
                Near(meleeSum, .60f + .03f * level, "Full Perceval melee growth, including NG+ and uncapped high levels");
            }
            int[] mixedLevels = { 0, 7, 17, 10, 3 };
            float mixedMelee = 0f, partialShield = 0f;
            for (int piece = 0; piece < mixedLevels.Length; piece++) {
                mixedMelee += PercevalSkill(piece, hero, mixedLevels[piece], false).GetVariable("ValueCalculated", hero).Value;
                if (piece < 2) partialShield += PercevalSkill(piece, hero, mixedLevels[piece], true).GetVariable("ValueCalculated", hero).Value;
            }
            Near(mixedMelee, .82f, "Mixed item levels resolve independently");
            Near(partialShield, .225f, "Partial sets retain just their individual shield contributions");

            foreach (bool shield in new[] { true, false }) {
                for (int piece = 0; piece < PercevalItems.Length; piece++) {
                    foreach (int boundary in new[] { 0, 1, 2, 3, 4 }) {
                        Skill other = PercevalSkill(piece, hero, 7, shield);
                        float native = (shield ? PercevalNativeShield[piece] : PercevalBaseMelee[piece] + PercevalNativeGain[piece] * 7);
                        if (boundary == 0) other.SourceItem.Template.GUID = "unrelated-item";
                        else if (boundary == 1) other.Graph.GUID = shield ? PercevalDualWieldGraph : Stats;
                        else if (boundary == 2) other.RichEnum = CharacterStatType.DebuffDuration;
                        else if (boundary == 3) other.SourceItem = null;
                        else other.Graph = null;
                        Near(other.GetVariable("ValueCalculated", hero), native, "Perceval source/graph/stat/null boundary stays native");
                        object[] args = { new PassiveStatModifier(other), 2f, 91f };
                        Require(InvokeResult<bool>("WitchglassTweakPatch", "Prefix", args), "Unrelated passive remains on native route");
                        Equal((float)args[2], 91f, "Unrelated passive result is not replaced");
                    }
                }
            }

            MethodInfo refresh = typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance);
            refresh.Invoke(plugin, null);
            Require(hero.CharacterStats.ManaShield.RecalculateCount == 1 && hero.CharacterStats.MeleeDamageMultiplier.RecalculateCount == 1,
                "New hero refreshes both Perceval stats");
            refresh.Invoke(plugin, null);
            Require(hero.CharacterStats.ManaShield.RecalculateCount == 1 && hero.CharacterStats.MeleeDamageMultiplier.RecalculateCount == 1,
                "Stable Perceval state does not repeatedly refresh");
            // Reuse already-created skills/passives across every gate transition.
            Skill[] equippedShield = Enumerable.Range(0, 5).Select(i => PercevalSkill(i, hero, 17, true)).ToArray();
            Skill[] equippedMelee = Enumerable.Range(0, 5).Select(i => PercevalSkill(i, hero, 17, false)).ToArray();
            int refreshCount = 1;
            for (int gate = 0; gate < 3; gate++) {
                if (gate == 0) plugin.SetItemTweaks(false);
                else if (gate == 1) plugin.SetGate(false);
                else plugin.SetGate(true, true);
                refresh.Invoke(plugin, null); refreshCount++;
                Require(hero.CharacterStats.ManaShield.RecalculateCount == refreshCount && hero.CharacterStats.MeleeDamageMultiplier.RecalculateCount == refreshCount,
                    "Disabling or borrowing refreshes equipped Perceval stats");
                for (int piece = 0; piece < 5; piece++) {
                    CheckPercevalPassive(equippedShield[piece], PercevalNativeShield[piece], "Disabled Perceval shield restores native contribution");
                    CheckPercevalPassive(equippedMelee[piece], PercevalBaseMelee[piece] + PercevalNativeGain[piece] * 17,
                        "Disabled Perceval melee restores native contribution");
                }
                plugin.SetGate(true); plugin.SetItemTweaks(true);
                refresh.Invoke(plugin, null); refreshCount++;
                Require(hero.CharacterStats.ManaShield.RecalculateCount == refreshCount && hero.CharacterStats.MeleeDamageMultiplier.RecalculateCount == refreshCount,
                    "Re-enabling refreshes equipped Perceval stats");
                for (int piece = 0; piece < 5; piece++) {
                    CheckPercevalPassive(equippedShield[piece], PercevalShield[piece], "Perceval shield resumes without re-equipping");
                    CheckPercevalPassive(equippedMelee[piece], PercevalBaseMelee[piece] + PercevalGain[piece] * 17,
                        "Perceval melee resumes without re-equipping");
                }
            }
        }

        static T InvokeArchery<T>(string method, params object[] args) => (T)typeof(SteelAndBonePlugin).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
        static void InvokeArcheryPatch(string type, string method, params object[] args) => typeof(SteelAndBonePlugin).GetNestedType(type, BindingFlags.NonPublic).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
        sealed class Npc : ICharacter { }

        static Skill ArcherySkill(string item, object stat, float value, float gain, ICharacter owner) {
            var skill = Skill(item, Stats, owner, stat);
            skill.SetVariable("ModifyValue", value); skill.SetVariable("GainValue", gain); skill.CalculateValueWithGain = true; skill.Level = 2;
            return skill;
        }

        static Item ArcheryItem(string guid, float min, float max, bool arrow = false, bool heavy = false, bool noBowClass = false) {
            var item = new Item(guid) { IsArrow = arrow, IsMediumBow = !arrow && !heavy && !noBowClass, IsHeavyBow = !arrow && heavy };
            item.Template.Stats = new Awaken.TG.Main.Heroes.Items.Attachments.ItemStatsAttachment { minDamage = min, maxDamage = max };
            return item;
        }

        static void AssertArcheryBases(string guid, float nativeMin, float nativeMax, float expectedMin, float expectedMax, bool heavy = false, bool arrow = false) {
            var item = ArcheryItem(guid, nativeMin, nativeMax, arrow, heavy);
            var min = new ItemStat(item, ItemStatType.BaseMinDmg, nativeMin);
            var max = new ItemStat(item, ItemStatType.BaseMaxDmg, nativeMax);
            Equal(InvokeArchery<float>("GetArcheryDamageBase", min), expectedMin, "Explicit archery minimum mapping: " + guid);
            Equal(InvokeArchery<float>("GetArcheryDamageBase", max), expectedMax, "Explicit archery maximum mapping: " + guid);
            Require(min.BaseValue == nativeMin && max.BaseValue == nativeMax, "Explicit mapping preserves saved native bases: " + guid);
        }

        static void TestArcheryBalance() {
            const string Chest = "ae6d68df02ce1b24da9eba1491e456b6", Helm = "e0286ed67fc39354aa85569ee19418db", LegacyHelm = "ef03f16f2b3adfc4480d04372ba255fa", Gloves = "6183f97a43165bc48928356fcc396ffc", LegacyGloves = "a32bbd9e2d6cd924b852d060f442dc43", Boots = "22f041d36b6291043a07a4d25d304c86", Fleet = "54b9413df5c599c4d957765c422db8b3", Strong = "c54ab99fc4fc76c45b576f66249bd9ec", LegacyMarksman = "963d1aac721d5ee4aa33aaa0ecb54fc0", Decrease = "eb8447bbf43f4c54395094171e14688a", Dash = "1c6e187d4a5025048a1908cbfc20198c", Flat = "7d8079bcfdb8a654eaa1793a4e10fde6", Volley = "dec02fb63e594bb47a81b0b913191ea2", FlatStatus = "84b0670251297b04c9d9ca95c6f19902", Deadeye = "1dc7bc889c583e44faec4fbbcb06eb32";
            var hero = new Hero(); Hero.Current = hero; plugin.SetGate(true); plugin.SetItemTweaks(true);
            var expected = new[] {
                new { Item = Chest, Stat = (object)CharacterStatType.RangedDamageMultiplier, Value = .15f, Gain = .01f },
                new { Item = Helm, Stat = (object)CharacterStatType.RangedDamageMultiplier, Value = .10f, Gain = .005f },
                new { Item = LegacyHelm, Stat = (object)CharacterStatType.RangedDamageMultiplier, Value = .10f, Gain = .005f },
                new { Item = Boots, Stat = (object)CharacterStatType.RangedDamageMultiplier, Value = .10f, Gain = .01f },
                new { Item = Strong, Stat = (object)CharacterStatType.RangedDamageMultiplier, Value = .15f, Gain = .005f },
                new { Item = Gloves, Stat = (object)HeroStatType.BowDrawSpeed, Value = .25f, Gain = .005f },
                new { Item = LegacyGloves, Stat = (object)HeroStatType.BowDrawSpeed, Value = .25f, Gain = .005f },
                new { Item = Helm, Stat = (object)HeroStatType.RangedCriticalChance, Value = .05f, Gain = 0f },
                new { Item = LegacyHelm, Stat = (object)HeroStatType.RangedCriticalChance, Value = .05f, Gain = 0f },
                new { Item = LegacyGloves, Stat = (object)HeroStatType.RangedCriticalChance, Value = .10f, Gain = 0f },
                new { Item = LegacyMarksman, Stat = (object)HeroStatType.RangedCriticalChance, Value = .10f, Gain = 0f },
                new { Item = Deadeye, Stat = (object)HeroStatType.WeakSpotDamageMultiplier, Value = .5f, Gain = .02f }
            };
            foreach (var entry in expected) {
                var skill = ArcherySkill(entry.Item, entry.Stat, .9f, .07f, hero);
                Equal(skill.GetVariable("ModifyValue", hero), entry.Value, "Archery item base mapping");
                Equal(skill.GetVariable("GainValue", hero), entry.Gain, "Archery item gain mapping");
                var passive = new PassiveStatModifier(skill); object[] args = { passive, 1f, 0f };
                bool native = InvokeResult<bool>("WitchglassTweakPatch", "Prefix", args);
                Require(!native && (float)args[2] == 1f + entry.Value + entry.Gain * 2, "Mapped stat passive consumes computed ValueCalculated");
            }
            var deadeyeTooltip = ArcherySkill(Deadeye, HeroStatType.WeakSpotDamageMultiplier, 1f, .1f, hero);
            foreach (int level in new[] { 0, 5, 10, 20, 24, 25, 26, 100 }) {
                deadeyeTooltip.Level = level;
                float expectedDeadeye = Math.Min(.5f + .02f * level, 1f);
                Equal(deadeyeTooltip.GetVariable("ValueCalculated", hero), expectedDeadeye, "Deadeye tooltip follows bounded upgrade growth");
                object[] passiveArgs = { new PassiveStatModifier(deadeyeTooltip), 3f, 0f };
                Require(!InvokeResult<bool>("WitchglassTweakPatch", "Prefix", passiveArgs), "Deadeye passive evaluates its live computed value");
                Equal((float)passiveArgs[2], 3f + expectedDeadeye, "Deadeye cap applies to its contribution, preserving other bonuses");
                plugin.SetItemTweaks(false);
                Equal(deadeyeTooltip.GetVariable("ValueCalculated", hero), 1f + .1f * level, "Disabled Deadeye restores native upgrade growth above the cap");
                passiveArgs = new object[] { new PassiveStatModifier(deadeyeTooltip), 3f, 0f };
                Require(!InvokeResult<bool>("WitchglassTweakPatch", "Prefix", passiveArgs), "Disabled equipped passive reevaluates natively");
                Equal((float)passiveArgs[2], 4f + .1f * level, "Disabled passive restores native contribution");
                plugin.SetItemTweaks(true); plugin.SetGate(true, true);
                Equal(deadeyeTooltip.GetVariable("ValueCalculated", hero), 1f + .1f * level, "Borrowed hero suspends Deadeye growth cap");
                plugin.SetGate(true);
                Equal(deadeyeTooltip.GetVariable("ValueCalculated", hero), expectedDeadeye, "Same Deadeye reapplies bounded growth when resumed");
            }
            var deadeyeWrongStat = ArcherySkill(Deadeye, HeroStatType.RangedCriticalChance, .2f, .1f, hero);
            Equal(deadeyeWrongStat.GetVariable("ModifyValue", hero), .2f, "Deadeye unrelated stat remains native");
            deadeyeWrongStat.Level = 100;
            Equal(deadeyeWrongStat.GetVariable("ValueCalculated", hero), 10.2f, "Deadeye unrelated stat is not capped");
            var deadeyeWrongGraph = Skill(Deadeye, "other", hero, HeroStatType.WeakSpotDamageMultiplier); deadeyeWrongGraph.SetVariable("ModifyValue", .2f); deadeyeWrongGraph.SetVariable("GainValue", .1f);
            Equal(deadeyeWrongGraph.GetVariable("ModifyValue", hero), .2f, "Deadeye unrelated skill remains native");
            deadeyeWrongGraph.SetVariable("ValueCalculated", 4f);
            Equal(deadeyeWrongGraph.GetVariable("ValueCalculated", hero), 4f, "Deadeye unrelated graph is not capped");
            var otherWeakSpot = ArcherySkill("other", HeroStatType.WeakSpotDamageMultiplier, 2f, .1f, hero);
            Equal(otherWeakSpot.GetVariable("ValueCalculated", hero), 2.2f, "Other weak-spot equipment remains uncapped");
            var currentGloveCrit = ArcherySkill(Gloves, HeroStatType.RangedCriticalChance, .2f, 0, hero);
            Equal(currentGloveCrit.GetVariable("ModifyValue", hero), .2f, "Current glove crit damage/other skill remains native");
            var wrongStat = ArcherySkill(Chest, HeroStatType.BowDrawSpeed, .9f, .07f, hero);
            Equal(wrongStat.GetVariable("ModifyValue", hero), .9f, "Wrong item stat remains native");

            var chest = Skill(Chest, Decrease, hero, CharacterStatType.StaminaUsageMultiplier);
            chest.SetVariable("ModifyValue", .25f); chest.SetVariable("ValueGain", 0); chest.CalculateValueWithGain = true; chest.ComputedGainName = "ValueGain";
            Equal(chest.GetVariable("ModifyValue", hero), .15f, "Chest stamina base mapping");
            var chestPassive = new PassiveStatModifier(chest); object[] chestArgs = { chestPassive, 1f, 0f };
            Require(!InvokeResult<bool>("WitchglassTweakPatch", "Prefix", chestArgs) && (float)chestArgs[2] == .85f, "Chest decrease graph negates computed value once");

            var dash = Skill(Fleet, Dash, hero); dash.SetVariable("StatusVariableOverride1", .75f);
            Equal(dash.GetVariable("StatusVariableOverride1", hero), .4f, "Fleet dash creates reduced draw override");
            var status = new Awaken.TG.Main.Heroes.Statuses.Status { Template = new Awaken.TG.Main.Heroes.Statuses.StatusTemplate(FlatStatus), SourceInfo = new Awaken.TG.Main.Heroes.Statuses.StatusSourceInfo { Item = new Item(Fleet) } };
            var activeStatus = new Skill(status, Flat, hero); activeStatus.SetRichEnum("StatEnum", HeroStatType.BowDrawSpeed); activeStatus.SetVariable("AddValue", .75f);
            Require(activeStatus.SourceItem == null, "Active Fleetshot status has no Skill.SourceItem");
            Equal(activeStatus.GetVariable("AddValue", hero), .4f, "Existing Fleet status resolves reduced draw while enabled");
            var statusPassive = new PassiveStatModifier(activeStatus); object[] statusArgs = { statusPassive, 1f, 0f };
            Require(!InvokeResult<bool>("WitchglassTweakPatch", "Prefix", statusArgs) && (float)statusArgs[2] == 1.4f, "Fleet status passive reads active AddValue");
            plugin.SetItemTweaks(false); Equal(activeStatus.GetVariable("AddValue", hero), .75f, "Same active status restores native draw while disabled");
            statusArgs = new object[] { statusPassive, 1f, 0f }; Require(!InvokeResult<bool>("WitchglassTweakPatch", "Prefix", statusArgs) && (float)statusArgs[2] == 1.75f, "Disabled active status preserves duration but restores native value");
            plugin.SetItemTweaks(true); plugin.SetGate(true, true); Equal(activeStatus.GetVariable("AddValue", hero), .75f, "Borrowed gate restores native active status"); plugin.SetGate(true); Equal(activeStatus.GetVariable("AddValue", hero), .4f, "Same active status reapplies reduced value after owner gate returns");
            var otherStatus = new Skill(new Awaken.TG.Main.Heroes.Statuses.Status { Template = new Awaken.TG.Main.Heroes.Statuses.StatusTemplate(FlatStatus), SourceInfo = new Awaken.TG.Main.Heroes.Statuses.StatusSourceInfo { Item = new Item("other") } }, Flat, hero); otherStatus.SetRichEnum("StatEnum", HeroStatType.BowDrawSpeed); otherStatus.SetVariable("AddValue", .75f); Equal(otherStatus.GetVariable("AddValue", hero), .75f, "Other status source remains native");

            var volleyHero = Skill("talent", Volley, hero); volleyHero.SetVariable("RegenAmount", 6); Equal(volleyHero.GetVariable("RegenAmount", hero), 3, "Unending Volley halves hero rank value");
            var volleyNpc = Skill("talent", Volley, new Npc()); volleyNpc.SetVariable("RegenAmount", 6); Equal(volleyNpc.GetVariable("RegenAmount", new Npc()), 6, "Unending Volley leaves NPC value native");
            plugin.SetGate(false); Equal(volleyHero.GetVariable("RegenAmount", hero), 6, "Unending Volley restores native value when disabled"); plugin.SetGate(true);

            var bows = new[] {
                new { Guid = "53cf65fe1fbdc354090dd107d5b7c8e3", Min = 86f, Max = 95f, ExpectedMin = 40f, ExpectedMax = 44f, Heavy = false }, // Dolorous
                new { Guid = "c9ce8b8969d06e54b90b2877f9bdcdf1", Min = 81f, Max = 90f, ExpectedMin = 40f, ExpectedMax = 44f, Heavy = false }, // Perilous
                new { Guid = "76372a185772bae4e94ffbfd6d35b4bc", Min = 86f, Max = 95f, ExpectedMin = 40f, ExpectedMax = 44f, Heavy = false }, // Gilded
                new { Guid = "dbce58b9e5ee5fb4f9dec87b5ccce2ae", Min = 86f, Max = 95f, ExpectedMin = 44f, ExpectedMax = 48f, Heavy = false }, // Assassin
                new { Guid = Deadeye, Min = 117f, Max = 135f, ExpectedMin = 48f, ExpectedMax = 54f, Heavy = false },
                new { Guid = "e4c326b82696aeb48b6a1f97efe6068b", Min = 81f, Max = 90f, ExpectedMin = 50f, ExpectedMax = 56f, Heavy = false }, // Rime
                new { Guid = "03d044d2841bf634598cfe4f1700bd55", Min = 65f, Max = 75f, ExpectedMin = 53f, ExpectedMax = 59f, Heavy = false }, // Superior medium
                new { Guid = "da5613d050226134db3ac0f3ca06f432", Min = 112f, Max = 115f, ExpectedMin = 78f, ExpectedMax = 84f, Heavy = true }, // Harrowbend
                new { Guid = "312e62d0f4d277c4ebe04660a5b99a7a", Min = 135f, Max = 138f, ExpectedMin = 84f, ExpectedMax = 90f, Heavy = true }, // Siege
                new { Guid = "46c9f52ad82ed3b45b276fb9ebaaf05e", Min = 108f, Max = 125f, ExpectedMin = 70f, ExpectedMax = 80f, Heavy = false }, // Unraveling
                new { Guid = "1c0533f0af15ad44b86c9b3475f85cdc", Min = 108f, Max = 125f, ExpectedMin = 70f, ExpectedMax = 80f, Heavy = false }, // Pursuer
                new { Guid = "69b22b0abb79d364cb76abfc2c7e8c6c", Min = 77f, Max = 86f, ExpectedMin = 40f, ExpectedMax = 44f, Heavy = false }, // Coralsting
                new { Guid = "91f6636d04858b3468fdf8f52b245299", Min = 81f, Max = 90f, ExpectedMin = 41f, ExpectedMax = 45f, Heavy = false }, // Tidebreaker
                new { Guid = "4ff7450637a9c3647b6fc5babf05af9f", Min = 86f, Max = 95f, ExpectedMin = 50f, ExpectedMax = 56f, Heavy = false }, // Slack Tide
                new { Guid = "9a8561cc0d35cef42b0f2ea08be1147c", Min = 128f, Max = 133f, ExpectedMin = 78f, ExpectedMax = 84f, Heavy = true }, // Anchor's Mark
                new { Guid = "e30c2b1f6f4c5544aa36729578700dfc", Min = 130f, Max = 135f, ExpectedMin = 74f, ExpectedMax = 80f, Heavy = true } // Burial
            };
            foreach (var bow in bows) AssertArcheryBases(bow.Guid, bow.Min, bow.Max, bow.ExpectedMin, bow.ExpectedMax, bow.Heavy);
            var ordinaryHeavy = ArcheryItem("standard-heavy", 49, 52, false, true);
            Equal(InvokeArchery<float>("GetArcheryDamageBase", new ItemStat(ordinaryHeavy, ItemStatType.BaseMinDmg, 49)), 49, "Ordinary heavy bow remains native");
            var unknownBow = ArcheryItem("unknown", 86, 95);
            Equal(InvokeArchery<float>("GetArcheryDamageBase", new ItemStat(unknownBow, ItemStatType.BaseMinDmg, 86)), 86, "Unknown bow remains native");
            var debugBow = ArcheryItem("debug", 86, 95, false, false, true);
            Equal(InvokeArchery<float>("GetArcheryDamageBase", new ItemStat(debugBow, ItemStatType.BaseMinDmg, 86)), 86, "Debug bow without native class remains native");
            var targetNpc = ArcheryItem(Deadeye, 117, 135); targetNpc.Character = new Npc();
            Equal(InvokeArchery<float>("GetArcheryDamageBase", new ItemStat(targetNpc, ItemStatType.BaseMinDmg, 117)), 117, "NPC target bow remains native");

            var arrows = new[] {
                new { Guid = "0fd240ecd615a884c97a0bff38f4377a", Native = 29f, Expected = 19.5f },
                new { Guid = "b147dcceffdd1aa449c6f09f3af97281", Native = 30f, Expected = 20f }, new { Guid = "8c477c87860eedb48bf99c3e2a95cff9", Native = 30f, Expected = 20f }, new { Guid = "0935a5d1dc25386418baddfb6d7b833f", Native = 30f, Expected = 20f }, new { Guid = "56b26439640e2694aba697d96b92fde5", Native = 30f, Expected = 20f }, new { Guid = "c1ea0d4aaaac1ef469a58a09bad3513e", Native = 30f, Expected = 20f },
                new { Guid = "e42d61fb3c394a74d9d1b40869124b23", Native = 30f, Expected = 20f }, new { Guid = "6b9da43ba6ec6454e835e7fe6d431bf2", Native = 30f, Expected = 20f }, new { Guid = "25cefc71b74bc5e4abbcd24aafab68a1", Native = 40f, Expected = 25f }
            };
            foreach (var arrow in arrows) AssertArcheryBases(arrow.Guid, arrow.Native, arrow.Native, arrow.Expected, arrow.Expected, false, true);
            var deathArrow = ArcheryItem("bb66925b91db04543953794fa6163d98", 999999, 999999, true);
            Equal(InvokeArchery<float>("GetArcheryDamageBase", new ItemStat(deathArrow, ItemStatType.BaseMinDmg, 999999)), 999999, "Scripted Death's Arrow remains native");
            var unknownArrow = ArcheryItem("unknown-arrow", 40, 40, true);
            Equal(InvokeArchery<float>("GetArcheryDamageBase", new ItemStat(unknownArrow, ItemStatType.BaseMinDmg, 40)), 40, "Unknown arrow remains native");

            var lifecycleItem = ArcheryItem(Deadeye, 117, 135); var lifecycle = new ItemStat(lifecycleItem, ItemStatType.BaseMinDmg, 117);
            Equal(InvokeArchery<float>("GetArcheryDamageBase", lifecycle), 48, "Mapped bow normalizes before upgrades and buffs"); Require(lifecycle.BaseValue == 117 && InvokeArchery<float>("GetArcheryDamageBase", lifecycle) + 10 + 5 == 63, "Mapped bow preserves saved base plus external gains");
            InvokeArcheryPatch("ArcheryDamageRefreshPatch", "Prefix", lifecycle); Require(lifecycle.RecalculateCount == 1, "Archery cache refreshes active item once"); InvokeArcheryPatch("ArcheryDamageRefreshPatch", "Prefix", lifecycle); Require(lifecycle.RecalculateCount == 1, "Archery cache skips unchanged state");
            plugin.SetGate(true, true); InvokeArcheryPatch("ArcheryDamageRefreshPatch", "Prefix", lifecycle); Require(lifecycle.RecalculateCount == 2 && InvokeArchery<float>("GetArcheryDamageBase", lifecycle) == 117, "Same item refreshes and restores native base for borrowed hero");
            plugin.SetGate(true); InvokeArcheryPatch("ArcheryDamageRefreshPatch", "Prefix", lifecycle); Require(lifecycle.RecalculateCount == 3 && InvokeArchery<float>("GetArcheryDamageBase", lifecycle) == 48, "Same item refreshes when ownership gate returns");
            plugin.SetItemTweaks(false); InvokeArcheryPatch("ArcheryDamageRefreshPatch", "Prefix", lifecycle); Require(lifecycle.RecalculateCount == 4, "Same item refreshes when item tweaks disable"); plugin.SetItemTweaks(true); InvokeArcheryPatch("ArcheryDamageRefreshPatch", "Prefix", lifecycle); Require(lifecycle.RecalculateCount == 5, "Same item refreshes when item tweaks return");
            lifecycleItem.Character = new Npc(); InvokeArcheryPatch("ArcheryDamageRefreshPatch", "Prefix", lifecycle); Require(lifecycle.RecalculateCount == 6 && InvokeArchery<float>("GetArcheryDamageBase", lifecycle) == 117, "Same item refreshes on NPC owner transition"); lifecycleItem.Character = hero; InvokeArcheryPatch("ArcheryDamageRefreshPatch", "Prefix", lifecycle); Require(lifecycle.RecalculateCount == 7 && InvokeArchery<float>("GetArcheryDamageBase", lifecycle) == 48, "Same item refreshes when player ownership returns");
        }

        static void TestVariableScopes() {
            var hero = new Hero();
            var spear = Skill(Spear, "3cc098a10aab6374aaa50c8404c77996", hero); spear.SetVariable("BonusDamageMultiplier", 9); spear.SetVariable("BonusDamageGain", 9); spear.SetVariable("Unrelated", 9);
            Equal(spear.GetVariable("BonusDamageMultiplier", hero), .5f, "Spear multiplier exact scope"); Equal(spear.GetVariable("BonusDamageGain", hero), 0, "Spear gain exact scope"); Equal(spear.GetVariable("Unrelated", hero), 9, "Spear unrelated variable");
            var witch = Skill(Witchglass, Stats, hero, CharacterStatType.DebuffStrength); witch.SetVariable("ValueCalculated", .8f); witch.SetVariable("GainValue", .8f); witch.SetVariable("DebuffDuration", .8f);
            Equal(witch.GetVariable("ValueCalculated", hero), .25f, "Witchglass strength value"); Equal(witch.GetVariable("GainValue", hero), 0, "Witchglass strength gain"); Equal(witch.GetVariable("DebuffDuration", hero), .8f, "Witchglass duration variable untouched");
            var duration = Skill(Witchglass, Stats, hero, CharacterStatType.DebuffDuration); duration.SetVariable("ValueCalculated", .8f); Equal(duration.GetVariable("ValueCalculated", hero), .8f, "Witchglass duration stat untouched");
            foreach (var graph in new[] { Burn, Buildup }) { var axe = Skill(Axe, graph, hero); axe.SetVariable("MaxDamageMultiplier", 7); axe.SetVariable("MaxDamageGain", 7); Equal(axe.GetVariable("MaxDamageMultiplier", hero), 1.5f, "Axe multiplier scope"); Equal(axe.GetVariable("MaxDamageGain", hero), 0, "Axe gain scope"); }
            var storm = Skill(Storm, StormGraph, hero);
            storm.SetVariable("DamageMultiplier", 5); storm.SetVariable("GainDamageMultiplier", .3f);
            storm.SetVariable("Chance", .2f); storm.SetVariable("Range", 8);
            Equal(storm.GetVariable("Chance", hero), .2f, "Storm native chance preserved");
            Equal(storm.GetVariable("Range", hero), 8, "Storm native range preserved");
            Equal(storm.GetVariable("DamageMultiplier", hero), 5, "Storm native base multiplier preserved");
            Equal(storm.GetVariable("GainDamageMultiplier", hero), .3f, "Storm native upgrade scaling preserved");
            foreach (float nativeDamage in new[] { 5f, 6.5f, 8f }) {
                storm.SetVariable("CalculatedDamageMultiplier", nativeDamage);
                Equal(storm.GetVariable("CalculatedDamageMultiplier", hero), nativeDamage, "Storm native calculated damage preserved");
            }
            var wrong = Skill(Spear, "wrong", hero); wrong.SetVariable("BonusDamageMultiplier", 9); Equal(wrong.GetVariable("BonusDamageMultiplier", hero), 9, "Wrong graph untouched");
            var wrongItem = Skill("other", "3cc098a10aab6374aaa50c8404c77996", hero); wrongItem.SetVariable("BonusDamageMultiplier", 9); Equal(wrongItem.GetVariable("BonusDamageMultiplier", hero), 9, "Wrong template untouched");
            plugin.SetGate(false); Equal(spear.GetVariable("BonusDamageMultiplier", hero), 9, "Disabled gate"); plugin.SetGate(true, true); Equal(spear.GetVariable("BonusDamageMultiplier", hero), 9, "Borrowed gate"); plugin.SetGate(true);
        }

        static Skill UndertowConversion(string item, Hero hero, float nativeCoefficient, float nativeGain) {
            var skill = Skill(item, Conversion, hero);
            skill.SetRichEnum("ModifiedStat", HeroStatType.CriticalDamageMultiplier);
            skill.SetRichEnum("ReferencedStat", HeroStatType.SneakDamageMultiplier);
            skill.SetVariable("StatMultiplier", nativeCoefficient);
            skill.SetVariable("StatMultiplierGain", nativeGain);
            skill.SetVariable("StatPreCalculated", nativeCoefficient + nativeGain * 5);
            skill.SetVariable("StatForDescription", 99);
            skill.CalculateUndertowStat = true;
            return skill;
        }

        static void TestUndertowAndLightning() {
            var hero = new Hero(); Hero.Current = hero; hero.HeroStats.SneakDamageMultiplier.ModifiedValue = 6;
            foreach (var item in new[] { Undertow, LegacyUndertow }) {
                var vest = UndertowConversion(item, hero, .75f, .05f);
                Equal(vest.GetVariable("StatMultiplier", hero), .5f, "Undertow fixed coefficient");
                Equal(vest.GetVariable("StatMultiplierGain", hero), 0, "Undertow removes coefficient gain");
                Equal(vest.GetVariable("StatPreCalculated", hero), .5f, "Undertow fixed computed coefficient");
                Equal(vest.GetVariable("StatForDescription", hero), 50, "Undertow fixed description coefficient");
                Equal(vest.GetVariable("StatCalculated", hero), 2, "Undertow caps positive converted contribution");
                hero.HeroStats.SneakDamageMultiplier.ModifiedValue = -3;
                Equal(vest.GetVariable("StatCalculated", hero), -1.5f, "Undertow keeps negative native contribution");
                hero.HeroStats.SneakDamageMultiplier.ModifiedValue = 6;
            }
            var wrongEnum = UndertowConversion(Undertow, hero, .75f, .05f); wrongEnum.SetRichEnum("ReferencedStat", HeroStatType.OutgoingBuildupMultiplier);
            Equal(wrongEnum.GetVariable("StatMultiplier", hero), .75f, "Undertow wrong referenced stat untouched");
            var wrongItem = UndertowConversion("other", hero, .75f, .05f); Equal(wrongItem.GetVariable("StatMultiplierGain", hero), .05f, "Other conversion untouched");
            var lightning = Skill(Lightning, LightningGraph, hero);
            lightning.SetVariable("DamageMultiplier", 9); lightning.SetVariable("GainDamageMultiplier", .4f); lightning.SetVariable("CalculatedDamageMultiplier", 11); lightning.SetVariable("Chance", .2f); lightning.SetVariable("Range", 5);
            Equal(lightning.GetVariable("DamageMultiplier", hero), 1.2f, "Lightning fixed base damage");
            Equal(lightning.GetVariable("GainDamageMultiplier", hero), 0, "Lightning removes growth");
            Equal(lightning.GetVariable("CalculatedDamageMultiplier", hero), 1.2f, "Lightning fixed calculated damage");
            Equal(lightning.GetVariable("Chance", hero), .2f, "Lightning chance passthrough"); Equal(lightning.GetVariable("Range", hero), 5, "Lightning range passthrough");
            var wrongLightning = Skill(Lightning, "other", hero); wrongLightning.SetVariable("DamageMultiplier", 9); Equal(wrongLightning.GetVariable("DamageMultiplier", hero), 9, "Lightning wrong graph untouched");
            plugin.SetItemTweaks(false); Equal(lightning.GetVariable("DamageMultiplier", hero), 9, "Item-tweaks toggle restores lightning"); Equal(UndertowConversion(Undertow, hero, .75f, .05f).GetVariable("StatMultiplier", hero), .75f, "Item-tweaks toggle restores Undertow");
            plugin.SetItemTweaks(true); plugin.SetGate(false); Equal(lightning.GetVariable("DamageMultiplier", hero), 9, "Master gate restores lightning"); plugin.SetGate(true, true); Equal(lightning.GetVariable("DamageMultiplier", hero), 9, "Borrowed gate restores lightning"); plugin.SetGate(true);
        }

        static void TestAnchorCritical() {
            var anchor = new ItemStat(new Item(Anchor), ItemStatType.CriticalDamageMultiplier, 2); object[] exact = { anchor, 4f };
            Invoke("AnchorCriticalPatch", "Postfix", exact); Require((float)exact[1] == 3f, "Anchor removes only one intrinsic critical contribution");
            var other = new ItemStat(new Item("other"), ItemStatType.CriticalDamageMultiplier, 2); object[] wrongItem = { other, 4f }; Invoke("AnchorCriticalPatch", "Postfix", wrongItem); Require((float)wrongItem[1] == 4f, "Other item critical untouched");
            var wrongStat = new ItemStat(new Item(Anchor), new ItemStatType(), 2); object[] wrongType = { wrongStat, 4f }; Invoke("AnchorCriticalPatch", "Postfix", wrongType); Require((float)wrongType[1] == 4f, "Anchor noncritical stat untouched");
            plugin.SetItemTweaks(false); object[] disabled = { anchor, 4f }; Invoke("AnchorCriticalPatch", "Postfix", disabled); Require((float)disabled[1] == 4f, "Anchor item-tweaks toggle restores native value");
            plugin.SetItemTweaks(true); plugin.SetGate(false); object[] masterOff = { anchor, 4f }; Invoke("AnchorCriticalPatch", "Postfix", masterOff); Require((float)masterOff[1] == 4f, "Anchor master gate restores native value"); plugin.SetGate(true, true); object[] borrowed = { anchor, 4f }; Invoke("AnchorCriticalPatch", "Postfix", borrowed); Require((float)borrowed[1] == 4f, "Anchor borrowed gate restores native value"); plugin.SetGate(true);
        }

        static void TestFractions() {
            var hero = new Hero(); var burn = Skill(Axe, Burn, hero); var buildup = Skill(Axe, Buildup, hero);
            var cases = new[] { Tuple.Create(-1f, 0f), Tuple.Create(.25f, .25f), Tuple.Create(2f, 1f), Tuple.Create(float.NaN, 0f), Tuple.Create(float.PositiveInfinity, 1f), Tuple.Create(float.NegativeInfinity, 0f) };
            foreach (var test in cases) {
                object[] b = { new Divide<float> { guid = BurnNode }, Flow(burn), test.Item1 }; Invoke("GreataxeBurnFractionPatch", "Postfix", b); Require((float)b[2] == test.Item2, "Burn fraction clamp");
                object[] u = { new GetMember { guid = BuildupNode }, Flow(buildup), (object)test.Item1 }; Invoke("GreataxeBuildupFractionPatch", "Postfix", u); Require((float)u[2] == test.Item2, "Buildup fraction clamp");
            }
            object[] wrongNode = { new Divide<float> { guid = Guid.NewGuid() }, Flow(burn), 2f }; Invoke("GreataxeBurnFractionPatch", "Postfix", wrongNode); Require((float)wrongNode[2] == 2, "Wrong burn node untouched");
            object[] wrongBuildupNode = { new GetMember { guid = Guid.NewGuid() }, Flow(buildup), (object)2f }; Invoke("GreataxeBuildupFractionPatch", "Postfix", wrongBuildupNode); Require((float)wrongBuildupNode[2] == 2, "Wrong buildup node untouched");
            object[] wrongBurnGraph = { new Divide<float> { guid = BurnNode }, Flow(buildup), 2f }; Invoke("GreataxeBurnFractionPatch", "Postfix", wrongBurnGraph); Require((float)wrongBurnGraph[2] == 2, "Wrong burn graph untouched");
            object[] wrongGraph = { new GetMember { guid = BuildupNode }, Flow(burn), (object)2f }; Invoke("GreataxeBuildupFractionPatch", "Postfix", wrongGraph); Require((float)wrongGraph[2] == 2, "Wrong buildup graph untouched");
            object[] wrongItem = { new Divide<float> { guid = BurnNode }, Flow(Skill("other", Burn, hero)), 2f }; Invoke("GreataxeBurnFractionPatch", "Postfix", wrongItem); Require((float)wrongItem[2] == 2, "Wrong axe item untouched");
            object[] wrongBuildupItem = { new GetMember { guid = BuildupNode }, Flow(Skill("other", Buildup, hero)), (object)2f }; Invoke("GreataxeBuildupFractionPatch", "Postfix", wrongBuildupItem); Require((float)wrongBuildupItem[2] == 2, "Wrong buildup item untouched");
            plugin.SetGate(false); object[] disabled = { new Divide<float> { guid = BurnNode }, Flow(burn), 2f }; Invoke("GreataxeBurnFractionPatch", "Postfix", disabled); Require((float)disabled[2] == 2, "Disabled fraction untouched"); plugin.SetGate(true);
        }

        static void TestDescriptions() {
            var hero = new Hero(); Hero.Current = hero; var mantle = new Item(Mantle); var mantleSkill = Skill(Mantle, Stats, hero, HeroStatType.OutgoingBuildupMultiplier); mantleSkill.SetVariable("ValueCalculated", .29f); mantle.ItemEffectsSkills.Add(mantleSkill); object[] a = { new ExistingItemDescriptor(mantle), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", a); Require(((string)a[1]).EndsWith("Outgoing buildup: +29%"), "Catalyst uses effective numeric value");
            var wrong = new Item(Mantle); wrong.ItemEffectsSkills.Add(Skill(Mantle, Stats, hero, CharacterStatType.DebuffStrength)); object[] b = { new ExistingItemDescriptor(wrong), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", b); Require((string)b[1] == "Native", "Catalyst append is conditional");
            object[] axe = { new ExistingItemDescriptor(new Item(Axe)), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", axe); Require(((string)axe[1]).Contains("Heavy detonation"), "Axe description explains detonation");
            object[] storm = { new ExistingItemDescriptor(new Item(Storm)), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", storm); Require((string)storm[1] == "Native", "Storm native description untouched");
            object[] vest = { new ExistingItemDescriptor(new Item(Undertow)), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", vest); Require(((string)vest[1]).Contains("+200% critical damage"), "Current Undertow correction shown");
            object[] legacyVest = { new ExistingItemDescriptor(new Item(LegacyUndertow)), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", legacyVest); Require(((string)legacyVest[1]).Contains("+200% critical damage"), "Legacy Undertow correction shown");
            object[] anchor = { new ExistingItemDescriptor(new Item(Anchor)), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", anchor); Require(((string)anchor[1]).Contains("+100%"), "Anchor correction shown");
            plugin.SetItemTweaks(false); object[] itemDisabled = { new ExistingItemDescriptor(new Item(Anchor)), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", itemDisabled); Require((string)itemDisabled[1] == "Native", "Item-tweaks toggle hides Anchor correction");
            object[] mantleIndependent = { new ExistingItemDescriptor(mantle), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", mantleIndependent); Require(((string)mantleIndependent[1]).EndsWith("Outgoing buildup: +29%"), "Catalyst correction remains independent of item tweaks");
            plugin.SetItemTweaks(true); plugin.SetGate(false); object[] disabled = { new ExistingItemDescriptor(mantle), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", disabled); Require((string)disabled[1] == "Native", "Disabled tooltip untouched"); plugin.SetGate(true);
        }

        static void TestWitchglassRefresh() {
            var hero = new Hero(); Hero.Current = hero; plugin.SetGate(true);
            // Invoke private instance method directly; no production calculation is replicated here.
            hero.HeroStats.SneakDamageMultiplier.ModifiedValue = 1;
            typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 1 && hero.CharacterStats.RangedDamageMultiplier.RecalculateCount == 1 && hero.CharacterStats.StaminaUsageMultiplier.RecalculateCount == 1 && hero.HeroStats.BowDrawSpeed.RecalculateCount == 1 && hero.HeroStats.RangedCriticalChance.RecalculateCount == 1 && hero.HeroStats.WeakSpotDamageMultiplier.RecalculateCount == 1 && hero.HeroStats.CriticalDamageMultiplier.RecalculateCount == 1, "Enable refresh recalculates all affected passives");
            typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 1 && hero.CharacterStats.RangedDamageMultiplier.RecalculateCount == 1 && hero.CharacterStats.StaminaUsageMultiplier.RecalculateCount == 1 && hero.HeroStats.BowDrawSpeed.RecalculateCount == 1 && hero.HeroStats.RangedCriticalChance.RecalculateCount == 1 && hero.HeroStats.WeakSpotDamageMultiplier.RecalculateCount == 1 && hero.HeroStats.CriticalDamageMultiplier.RecalculateCount == 1, "Stable state does not recalculate");
            var witch = Skill(Witchglass, Stats, hero, CharacterStatType.DebuffStrength); witch.SetVariable("ValueCalculated", .8f); var modifier = new PassiveStatModifier(witch);
            object[] active = { modifier, 1f, 0f }; bool handled = InvokeResult<bool>("WitchglassTweakPatch", "Prefix", active); Require(!handled && (float)active[2] == 1.25f, "Witchglass passive reads patched live value");
            var vest = UndertowConversion(Undertow, hero, .5f, 0); var vestModifier = new PassiveStatModifier(vest); object[] vestActive = { vestModifier, 1f, 0f }; handled = InvokeResult<bool>("WitchglassTweakPatch", "Prefix", vestActive); Require(!handled && (float)vestActive[2] == 1.5f, "Undertow passive uses live converted value");
            hero.HeroStats.SneakDamageMultiplier.ModifiedValue = 8; typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.HeroStats.CriticalDamageMultiplier.RecalculateCount == 2 && hero.CharacterStats.DebuffStrength.RecalculateCount == 1 && hero.HeroStats.WeakSpotDamageMultiplier.RecalculateCount == 1, "Sneak change refreshes critical conversion only"); object[] vestCapped = { vestModifier, 1f, 0f }; handled = InvokeResult<bool>("WitchglassTweakPatch", "Prefix", vestCapped); Require(!handled && (float)vestCapped[2] == 3f, "Undertow live recalculation observes cap");
            plugin.SetGate(false); typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 2 && hero.CharacterStats.RangedDamageMultiplier.RecalculateCount == 2 && hero.CharacterStats.StaminaUsageMultiplier.RecalculateCount == 2 && hero.HeroStats.BowDrawSpeed.RecalculateCount == 2 && hero.HeroStats.RangedCriticalChance.RecalculateCount == 2 && hero.HeroStats.WeakSpotDamageMultiplier.RecalculateCount == 2 && hero.HeroStats.CriticalDamageMultiplier.RecalculateCount == 3, "Disable refresh recalculates all affected passives"); object[] off = { modifier, 1f, 0f }; handled = InvokeResult<bool>("WitchglassTweakPatch", "Prefix", off); Require(!handled && (float)off[2] == 1.8f, "Witchglass passive restores live native value");
            plugin.SetGate(true); typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 3 && hero.CharacterStats.RangedDamageMultiplier.RecalculateCount == 3 && hero.CharacterStats.StaminaUsageMultiplier.RecalculateCount == 3 && hero.HeroStats.BowDrawSpeed.RecalculateCount == 3 && hero.HeroStats.RangedCriticalChance.RecalculateCount == 3 && hero.HeroStats.WeakSpotDamageMultiplier.RecalculateCount == 3 && hero.HeroStats.CriticalDamageMultiplier.RecalculateCount == 4, "Re-enable refresh recalculates all affected passives");
            plugin.SetGate(true, true); typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 4 && hero.CharacterStats.RangedDamageMultiplier.RecalculateCount == 4 && hero.CharacterStats.StaminaUsageMultiplier.RecalculateCount == 4 && hero.HeroStats.BowDrawSpeed.RecalculateCount == 4 && hero.HeroStats.RangedCriticalChance.RecalculateCount == 4 && hero.HeroStats.WeakSpotDamageMultiplier.RecalculateCount == 4 && hero.HeroStats.CriticalDamageMultiplier.RecalculateCount == 5, "Borrowed gate refresh recalculates all affected passives");
        }
    }
}
