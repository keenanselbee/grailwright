using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors;
using Awaken.TG.Main.Skills;
using Awaken.TG.Main.Skills.Passives;
using Awaken.TG.Main.Skills.Units.Passives;
using Awaken.TG.MVC.Events;
using Unity.VisualScripting;

namespace HarmonyLib {
    public sealed class HarmonyMethod : Attribute { public HarmonyMethod(Type type, string name) { } }
    public static class AccessTools {
        public static MethodInfo Method(Type type, string name, Type[] args = null) => type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static, null, args, null);
        public static MethodInfo DeclaredMethod(Type type, string name, Type[] args = null) => type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static, null, args, null);
        public static MethodInfo PropertyGetter(Type type, string name) => type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)?.GetGetMethod(true);
    }
}

namespace Awaken.TG.MVC.Events {
    public interface IEventListener : IDisposable { object Owner { get; } }
    public sealed class Event<TSource, TPayload> { }
    public class TestListener : IEventListener {
        private readonly Action _dispose;
        public TestListener(object owner, Action dispose = null) { Owner = owner; _dispose = dispose; }
        public object Owner { get; }
        public bool Disposed { get; private set; }
        public void Dispose() { if (!Disposed) { Disposed = true; _dispose?.Invoke(); } }
    }
}

namespace Awaken.TG.Main.Character {
    using Awaken.TG.MVC.Events;
    public class ICharacter {
        public static class Events { public static readonly Event<ICharacter, AttackParameters> OnAttackStart = new Event<ICharacter, AttackParameters>(); }
        private readonly List<TestAttackListener> _attackListeners = new List<TestAttackListener>();
        internal void Add(TestAttackListener listener) => _attackListeners.Add(listener);
        internal void Remove(TestAttackListener listener) => _attackListeners.Remove(listener);
        public int AttackListenerCount => _attackListeners.Count;
        public void RaiseAttack(AttackParameters attack) { foreach (var listener in _attackListeners.ToArray()) listener.Invoke(attack); }
        internal sealed class TestAttackListener : TestListener {
            private readonly Action<AttackParameters> _callback;
            public TestAttackListener(object owner, Action<AttackParameters> callback, Action dispose) : base(owner, dispose) { _callback = callback; }
            public void Invoke(AttackParameters attack) { if (!Disposed) _callback(attack); }
        }
    }
}

namespace Awaken.TG.MVC {
    using System;
    using Awaken.TG.Main.Character;
    using Awaken.TG.MVC.Events;
    public static class ModelExtensions {
        public static IEventListener ListenTo(ICharacter source, Event<ICharacter, AttackParameters> evt, Action<AttackParameters> callback, object owner) {
            ICharacter.TestAttackListener listener = null;
            listener = new ICharacter.TestAttackListener(owner, callback, () => source.Remove(listener));
            source.Add(listener);
            return listener;
        }
    }
}

namespace Awaken.TG.Main.General.StatTypes {
    public class StatType { public StatType(string name) { DisplayName = name; } public string DisplayName { get; } }
    public sealed class CharacterStatType : StatType { private CharacterStatType(string n) : base(n) { } public static readonly CharacterStatType DebuffStrength = new CharacterStatType("Debuff strength"); public static readonly CharacterStatType DebuffDuration = new CharacterStatType("Debuff duration"); }
    public sealed class HeroStatType : StatType { private HeroStatType(string n) : base(n) { } public static readonly HeroStatType OutgoingBuildupMultiplier = new HeroStatType("Outgoing buildup"); }
}

namespace Awaken.TG.Main.Heroes {
    using Awaken.TG.Main.Character;
    public sealed class RecalculableStat { public int RecalculateCount { get; private set; } public void RecalculateTweaks() => RecalculateCount++; }
    public sealed class CharacterStats { public RecalculableStat DebuffStrength { get; } = new RecalculableStat(); }
    public class Hero : ICharacter { public static Hero Current { get; set; } public CharacterStats CharacterStats { get; } = new CharacterStats(); }
}

namespace Awaken.TG.Main.Heroes.Items {
    using System.Collections.Generic;
    using Awaken.TG.Main.Skills;
    public sealed class ItemTemplate { public ItemTemplate(string guid) { GUID = guid; } public string GUID { get; set; } }
    public sealed class Item { public Item(string guid) { Template = new ItemTemplate(guid); } public ItemTemplate Template { get; set; } public List<Skill> ItemEffectsSkills { get; } = new List<Skill>(); }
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
    public sealed class SkillGraph { public SkillGraph(string guid) { GUID = guid; } public string GUID { get; set; } }
    public sealed class Skill {
        public static Action<Skill, string, RefFloat> VariablePostfix;
        private readonly Dictionary<string, float?> _variables = new Dictionary<string, float?>();
        public Skill(Item item, string graph, ICharacter owner) { SourceItem = item; Graph = new SkillGraph(graph); Owner = owner; }
        public Item SourceItem { get; set; } public SkillGraph Graph { get; set; } public ICharacter Owner { get; set; } public object RichEnum { get; set; }
        public void SetVariable(string name, float? value) => _variables[name] = value;
        public float? GetVariable(string name, ICharacter character) { var r = new RefFloat { Value = _variables.TryGetValue(name, out var v) ? v : null }; VariablePostfix?.Invoke(this, name, r); return r.Value; }
        public object GetRichEnum(string name) => RichEnum;
    }
    public sealed class RefFloat { public float? Value; }
}

namespace Awaken.TG.Main.Skills.Passives {
    using Awaken.TG.Main.Skills;
    public sealed class PassiveOperation { public float Calculate(float original, float value) => original + value; }
    public sealed class PassiveStatModifier { public PassiveStatModifier(Skill skill) { ParentModel = skill; } public Skill ParentModel { get; } public PassiveOperation OperationType { get; } = new PassiveOperation(); public float TweakFn(float original) => original; }
}

namespace Awaken.TG.Main.Fights.DamageInfo {
    using Awaken.TG.Main.Heroes.Items;
    public sealed class Damage { public bool IsPrimary; public bool IsHeavyAttack; public bool IsPush; public Item Item; }
    public sealed class DamageOutcome { public Damage Damage; }
    public sealed class AttackParameters { public Item Item; public bool IsHeavyAttack; }
}

namespace Unity.VisualScripting {
    using System;
    public sealed class FlowStack { public object machine; }
    public sealed class Flow { public FlowStack stack { get; } = new FlowStack(); }
    public sealed class GraphReference { public object machine; }
    public class Divide<T> { public Guid guid; public T Operation(Flow flow) => default(T); }
    public class GetMember { public Guid guid; private object Value(Flow flow) => null; }
}

namespace Awaken.TG.Main.Skills.Units.Passives {
    using System.Collections.Generic;
    using Awaken.TG.Main.Character;
    using Awaken.TG.Main.Fights.DamageInfo;
    using Awaken.TG.MVC.Events;
    using Unity.VisualScripting;
    public class PassiveListenerWithPayloadUnit<TSource, TPayload> { public virtual IEnumerable<IEventListener> Listeners(Awaken.TG.Main.Skills.Skill skill) => new IEventListener[0]; public virtual void Trigger(GraphReference reference, TPayload payload) { } }
    public sealed class OnDamageDealtUnit : PassiveListenerWithPayloadUnit<ICharacter, DamageOutcome> { }
    public sealed class OtherDamageUnit : PassiveListenerWithPayloadUnit<ICharacter, DamageOutcome> { }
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
    using Awaken.TG.Main.Fights.DamageInfo;
    using Awaken.TG.Main.General.StatTypes;
    using Awaken.TG.Main.Heroes;
    using Awaken.TG.Main.Heroes.Items;
    using Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors;
    using Awaken.TG.Main.Skills;
    using Awaken.TG.Main.Skills.Passives;
    using Awaken.TG.Main.Skills.Units.Passives;
    using Awaken.TG.MVC.Events;
    using Awaken.TG.Main.Utility.Skills;
    using Unity.VisualScripting;

    public sealed class TestHarmony { public void Patch(MethodInfo method, object prefix = null, object postfix = null) { } }
    public partial class SteelAndBonePlugin {
        public static SteelAndBonePlugin Instance { get; set; }
        private readonly TestHarmony _harmony = new TestHarmony();
        private bool _enabled = true;
        private bool _borrowed;
        private const string PoisonRingGraphGuid = "3cc098a10aab6374aaa50c8404c77996";
        private bool DifficultyModifiersAreEnabled() => _enabled && !_borrowed;
        public void SetGate(bool enabled, bool borrowed = false) { _enabled = enabled; _borrowed = borrowed; }
    }

    public static class EquipmentBalanceHarness {
        const string Spear = "083b1a542d1d1b04e9a5c4c27191b5a3", Witchglass = "af663e6eb04a6784d97e0c2163c6bdfa", Axe = "37ff164808e8a1f498fac58db24720ab", Storm = "d57bd10710dfcc74793f4e8f53468250", Mantle = "cba2c1e94f17e2246b5e2955e2bd244f";
        const string Stats = "e699a32c4d76b8b48aa933b6586a5bca", Burn = "47ded88f9b86cbb4494d75c8d2ffa268", Buildup = "a4472ca1ed562d74086eff6cfed95bcb", StormGraph = "ea79cf5e379844f4ca8cce746fa8aa94";
        static readonly Guid BurnNode = new Guid("0cdb7728-f7f3-45fb-8a68-39259a15b653"), BuildupNode = new Guid("ae0a6125-0233-460a-90ff-aaf9eee06280");
        static SteelAndBonePlugin plugin;
        static MethodInfo Method(string type, string method) => typeof(SteelAndBonePlugin).GetNestedType(type, BindingFlags.NonPublic).GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
        static object[] Invoke(string type, string method, params object[] args) { Method(type, method).Invoke(null, args); return args; }
        static T InvokeResult<T>(string type, string method, params object[] args) => (T)Method(type, method).Invoke(null, args);
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static void Equal(float? actual, float? expected, string message) => Require(actual == expected, message + $" (got {actual}, expected {expected})");
        static Skill Skill(string item, string graph, ICharacter owner, object stat = null) { var s = new Skill(new Item(item), graph, owner) { RichEnum = stat }; return s; }
        static Flow Flow(Skill s) { var f = new Flow(); f.stack.machine = new ScriptMachineWithSkill { Owner = s }; return f; }
        static GraphReference Reference(Skill s) => new GraphReference { machine = new ScriptMachineWithSkill { Owner = s } };
        static bool Trigger(PassiveListenerWithPayloadUnit<ICharacter, DamageOutcome> unit, Skill s, Damage d) => InvokeResult<bool>("StormTriggerPatch", "Prefix", unit, Reference(s), new DamageOutcome { Damage = d });
        static Damage Heavy(Item item, bool primary = true) => new Damage { Item = item, IsHeavyAttack = true, IsPrimary = primary };
        static void VariablePostfix(Skill skill, string variable, RefFloat value) { object[] args = { skill, variable, value.Value }; Invoke("EquipmentVariablePatch", "Postfix", args); value.Value = (float?)args[2]; }

        public static void Run() {
            plugin = new SteelAndBonePlugin(); SteelAndBonePlugin.Instance = plugin; Awaken.TG.Main.Skills.Skill.VariablePostfix = VariablePostfix;
            TestVariableScopes(); TestFractions(); TestStormLifecycle(); TestDescriptions(); TestWitchglassRefresh();
            Console.WriteLine("EquipmentBalance executable regressions passed.");
        }

        static void TestVariableScopes() {
            var hero = new Hero();
            var spear = Skill(Spear, "3cc098a10aab6374aaa50c8404c77996", hero); spear.SetVariable("BonusDamageMultiplier", 9); spear.SetVariable("BonusDamageGain", 9); spear.SetVariable("Unrelated", 9);
            Equal(spear.GetVariable("BonusDamageMultiplier", hero), .5f, "Spear multiplier exact scope"); Equal(spear.GetVariable("BonusDamageGain", hero), 0, "Spear gain exact scope"); Equal(spear.GetVariable("Unrelated", hero), 9, "Spear unrelated variable");
            var witch = Skill(Witchglass, Stats, hero, CharacterStatType.DebuffStrength); witch.SetVariable("ValueCalculated", .8f); witch.SetVariable("GainValue", .8f); witch.SetVariable("DebuffDuration", .8f);
            Equal(witch.GetVariable("ValueCalculated", hero), .25f, "Witchglass strength value"); Equal(witch.GetVariable("GainValue", hero), 0, "Witchglass strength gain"); Equal(witch.GetVariable("DebuffDuration", hero), .8f, "Witchglass duration variable untouched");
            var duration = Skill(Witchglass, Stats, hero, CharacterStatType.DebuffDuration); duration.SetVariable("ValueCalculated", .8f); Equal(duration.GetVariable("ValueCalculated", hero), .8f, "Witchglass duration stat untouched");
            foreach (var graph in new[] { Burn, Buildup }) { var axe = Skill(Axe, graph, hero); axe.SetVariable("MaxDamageMultiplier", 7); axe.SetVariable("MaxDamageGain", 7); Equal(axe.GetVariable("MaxDamageMultiplier", hero), 1.5f, "Axe multiplier scope"); Equal(axe.GetVariable("MaxDamageGain", hero), 0, "Axe gain scope"); }
            var storm = Skill(Storm, StormGraph, hero); storm.SetVariable("DamageMultiplier", 8); storm.SetVariable("GainDamageMultiplier", 8); Equal(storm.GetVariable("DamageMultiplier", hero), 4, "Storm multiplier scope"); Equal(storm.GetVariable("GainDamageMultiplier", hero), 0, "Storm gain scope");
            var wrong = Skill(Spear, "wrong", hero); wrong.SetVariable("BonusDamageMultiplier", 9); Equal(wrong.GetVariable("BonusDamageMultiplier", hero), 9, "Wrong graph untouched");
            var wrongItem = Skill("other", "3cc098a10aab6374aaa50c8404c77996", hero); wrongItem.SetVariable("BonusDamageMultiplier", 9); Equal(wrongItem.GetVariable("BonusDamageMultiplier", hero), 9, "Wrong template untouched");
            plugin.SetGate(false); Equal(spear.GetVariable("BonusDamageMultiplier", hero), 9, "Disabled gate"); plugin.SetGate(true, true); Equal(spear.GetVariable("BonusDamageMultiplier", hero), 9, "Borrowed gate"); plugin.SetGate(true);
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

        static IEnumerable<IEventListener> Attach(OnDamageDealtUnit unit, Skill skill, out TestListener native) { native = new TestListener("native"); object[] a = { unit, skill, (IEnumerable<IEventListener>)new IEventListener[] { native } }; Invoke("StormListenersPatch", "Postfix", a); return (IEnumerable<IEventListener>)a[2]; }
        static void TestStormLifecycle() {
            var hero = new Hero(); var storm = Skill(Storm, StormGraph, hero); var unit = new OnDamageDealtUnit(); TestListener native; var listeners = Attach(unit, storm, out native).ToList(); Require(listeners.Count == 2 && ReferenceEquals(listeners[0], native) && hero.AttackListenerCount == 1, "Storm preserves native listener enumeration"); Require(listeners.Last().Owner == storm, "Storm listener has skill owner");
            Require(!Trigger(unit, storm, Heavy(storm.SourceItem)), "No attack blocks storm"); hero.RaiseAttack(new AttackParameters { Item = storm.SourceItem, IsHeavyAttack = false }); Require(!Trigger(unit, storm, Heavy(storm.SourceItem)), "Light attack blocks storm"); hero.RaiseAttack(new AttackParameters { Item = new Item(Storm), IsHeavyAttack = true }); Require(!Trigger(unit, storm, Heavy(storm.SourceItem)), "Foreign item does not arm storm");
            hero.RaiseAttack(new AttackParameters { Item = storm.SourceItem, IsHeavyAttack = true }); Require(Trigger(unit, storm, Heavy(storm.SourceItem)), "First heavy event is eligible"); Require(!Trigger(unit, storm, Heavy(storm.SourceItem)), "Failed first roll still consumes cleave opportunity");
            hero.RaiseAttack(new AttackParameters { Item = storm.SourceItem, IsHeavyAttack = true }); Require(Trigger(unit, storm, Heavy(storm.SourceItem, false)), "Secondary damage passes native gate without spending"); Require(Trigger(unit, storm, Heavy(storm.SourceItem)), "Primary follows secondary with one roll");
            var other = Skill(Storm, StormGraph, hero); TestListener otherNative; var otherListeners = Attach(unit, other, out otherNative).ToList(); hero.RaiseAttack(new AttackParameters { Item = other.SourceItem, IsHeavyAttack = true }); Require(!Trigger(unit, storm, Heavy(storm.SourceItem)), "Separate item does not arm first skill"); Require(Trigger(unit, other, Heavy(other.SourceItem)), "Separate skill has independent state");
            hero.RaiseAttack(new AttackParameters { Item = storm.SourceItem, IsHeavyAttack = true }); plugin.SetGate(false); Require(Trigger(unit, storm, Heavy(storm.SourceItem)), "Disabled native trigger passes through"); plugin.SetGate(true); Require(Trigger(unit, storm, Heavy(storm.SourceItem)), "Disabled native trigger does not spend an armed roll");
            foreach (var listener in listeners) listener.Dispose(); Require(hero.AttackListenerCount == 1, "Disposing first native set removes only its owned listener"); hero.RaiseAttack(new AttackParameters { Item = storm.SourceItem, IsHeavyAttack = true }); Require(!Trigger(unit, storm, Heavy(storm.SourceItem)), "Removed listener cannot rearm state");
            var reequipped = Attach(unit, storm, out native).ToList(); Require(!Trigger(unit, storm, Heavy(storm.SourceItem)), "Reequip begins blocked before a new attack"); hero.RaiseAttack(new AttackParameters { Item = storm.SourceItem, IsHeavyAttack = true }); Require(Trigger(unit, storm, Heavy(storm.SourceItem)), "Reequip replaces state fresh"); foreach (var listener in reequipped) listener.Dispose(); foreach (var listener in otherListeners) listener.Dispose(); Require(hero.AttackListenerCount == 0, "Disposing all sets removes all owned attack listeners");
        }

        static void TestDescriptions() {
            var hero = new Hero(); Hero.Current = hero; var mantle = new Item(Mantle); var mantleSkill = Skill(Mantle, Stats, hero, HeroStatType.OutgoingBuildupMultiplier); mantleSkill.SetVariable("ValueCalculated", .29f); mantle.ItemEffectsSkills.Add(mantleSkill); object[] a = { new ExistingItemDescriptor(mantle), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", a); Require(((string)a[1]).EndsWith("Outgoing buildup: +29%"), "Catalyst uses effective numeric value");
            var wrong = new Item(Mantle); wrong.ItemEffectsSkills.Add(Skill(Mantle, Stats, hero, CharacterStatType.DebuffStrength)); object[] b = { new ExistingItemDescriptor(wrong), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", b); Require((string)b[1] == "Native", "Catalyst append is conditional");
            foreach (var pair in new[] { Tuple.Create(Axe, "Heavy detonation"), Tuple.Create(Storm, "Lightning rolls once") }) { object[] d = { new ExistingItemDescriptor(new Item(pair.Item1)), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", d); Require(((string)d[1]).Contains(pair.Item2), "Equipment append exact item"); }
            plugin.SetGate(false); object[] disabled = { new ExistingItemDescriptor(mantle), "Native" }; Invoke("EquipmentDescriptionPatch", "Postfix", disabled); Require((string)disabled[1] == "Native", "Disabled tooltip untouched"); plugin.SetGate(true);
        }

        static void TestWitchglassRefresh() {
            var hero = new Hero(); Hero.Current = hero; plugin.SetGate(true);
            // Invoke private instance method directly; no production calculation is replicated here.
            typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 1, "Enable refresh recalculates passive");
            typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 1, "Stable state does not recalculate");
            var witch = Skill(Witchglass, Stats, hero, CharacterStatType.DebuffStrength); witch.SetVariable("ValueCalculated", .8f); var modifier = new PassiveStatModifier(witch);
            object[] active = { modifier, 1f, 0f }; bool handled = InvokeResult<bool>("WitchglassTweakPatch", "Prefix", active); Require(!handled && (float)active[2] == 1.25f, "Witchglass passive reads patched live value");
            plugin.SetGate(false); typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 2, "Disable refresh recalculates passive"); object[] off = { modifier, 1f, 0f }; handled = InvokeResult<bool>("WitchglassTweakPatch", "Prefix", off); Require(!handled && (float)off[2] == 1.8f, "Witchglass passive restores live native value");
            plugin.SetGate(true); typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 3, "Re-enable refresh recalculates");
            plugin.SetGate(true, true); typeof(SteelAndBonePlugin).GetMethod("RefreshEquipmentBalance", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(plugin, null); Require(hero.CharacterStats.DebuffStrength.RecalculateCount == 4, "Borrowed gate refresh recalculates");
        }
    }
}
