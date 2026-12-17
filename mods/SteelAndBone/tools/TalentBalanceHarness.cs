using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Development.Talents;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Skills;
using Awaken.TG.Main.Skills.Units.Passives;
using Unity.VisualScripting;
using Awaken.TG.VisualScripts.Units.Utils;

// Production TalentBalance.cs is compiled verbatim. Native doubles exercise its hook wiring;
// Test-TalentBalanceExecutable additionally inspects current installed native branch ordering.
namespace HarmonyLib
{
    public sealed class HarmonyMethod : Attribute { public HarmonyMethod(Type type, string name) { } }
    public sealed class CodeInstruction
    {
        public OpCode opcode;
        public object operand;
        public readonly List<string> labels = new List<string>();
        public CodeInstruction(OpCode op, object arg = null) { opcode = op; operand = arg; }
        public bool Calls(MethodInfo method) { return Equals(operand, method); }
    }
    public static class AccessTools
    {
        const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        public static MethodInfo Method(Type type, string name, Type[] args = null)
        { return args == null ? type.GetMethod(name, Flags) : type.GetMethod(name, Flags, null, args, null); }
        public static MethodInfo DeclaredMethod(Type type, string name, Type[] args = null)
        { return args == null ? type.GetMethod(name, Flags | BindingFlags.DeclaredOnly) : type.GetMethod(name, Flags | BindingFlags.DeclaredOnly, null, args, null); }
        public static MethodInfo PropertyGetter(Type type, string name) { return type.GetProperty(name, Flags).GetGetMethod(true); }
    }
}
namespace Awaken.TG.Main.Character
{
    public interface IAlive { }
    public class ICharacter : IAlive { }
    public class HealthElement { private void OnDamage(Damage damage) { } private void BeforeHealthDecreaseEvents(Damage damage) { } }
}
namespace Awaken.TG.Main.General.StatTypes
{
    public sealed class CharacterStatType { public static readonly CharacterStatType Stamina = new CharacterStatType(); }
}
namespace Awaken.TG.Main.Heroes.Stats
{
    public class ContractContext { }
    public class Stat
    {
        public float ModifiedValue;
        public virtual bool IncreaseBy(float amount, ContractContext context = null)
        {
            object[] args = { this, amount };
            SteelAndBone.TalentBalanceHarness.Hook("GarbReturnLimitPatch", "Prefix", args);
            ModifiedValue += (float)args[1];
            return true;
        }
    }
}
namespace Awaken.TG.Main.Heroes
{
    public class CharacterStats { public Stat MaxStamina = new Stat { ModifiedValue = 100 }; public Stat Stamina = new Stat(); }
    public class Hero : ICharacter
    {
        public static Hero Current;
        public CharacterStats CharacterStats = new CharacterStats();
        public float Armor = 100;
    }
}
namespace Awaken.TG.Main.Heroes.Items
{
    public class ItemTemplate { public string GUID; }
    public class Item { public ItemTemplate Template = new ItemTemplate(); public bool IsMelee = true; }
}
namespace Awaken.TG.Main.Heroes.Items.Tooltips.Descriptors
{
    public class ExistingItemDescriptor { public Item ExistingItem; public string ItemDescription { get { return "Native"; } } }
}
namespace Awaken.TG.Main.Heroes.Development.Talents
{
    public class TalentTemplate
    {
        public string GUID;
        public struct Level
        {
            public List<SkillReference> Skills;
            public string Description(Talent talent, int level) { return "Native"; }
        }
    }
    public class Talent { public TalentTemplate Template = new TalentTemplate(); }
}
namespace Awaken.TG.Main.Skills
{
    public class SkillGraph { public string GUID; }
    public class TemplateReference { public string GUID; }
    public class SkillVariable { public string name; public float value; }
    public class SkillReference { public TemplateReference skillGraphRef; public List<SkillVariable> variables = new List<SkillVariable>(); }
    public class Skill
    {
        public object ParentModel;
        public SkillGraph Graph = new SkillGraph();
        public Item SourceItem;
        public ICharacter Owner;
        public bool IsLearned = true;
        public bool HasBeenDiscarded;
        public object Enum;
        public readonly Dictionary<string, float> Variables = new Dictionary<string, float>();
        public object GetRichEnum(string name) { return Enum; }
        public float? GetVariable(string name, ICharacter character)
        {
            float? value = Variables.TryGetValue(name, out float result) ? result : (float?)null;
            object[] args = { this, name, value };
            SteelAndBone.TalentBalanceHarness.Hook("BalancedTalentVariablePatch", "Postfix", args);
            return (float?)args[2];
        }
    }
}
namespace Awaken.TG.Main.Utility.Skills { public class ScriptMachineWithSkill { public Skill Owner; } }
namespace Awaken.TG.VisualScripts.Units.Utils { public struct AutoDisposableFlow { public Flow flow; } }
namespace Unity.VisualScripting
{
    public class GraphReference { public object machine; }
    public class GraphStack { public object machine; public GraphReference AsReference() { return new GraphReference { machine = machine }; } }
    public class ValueOutput { }
    public class Flow { public GraphStack stack = new GraphStack(); public object Payload; private object GetValue(ValueOutput port) { return Payload; } }
    public class GetMember { public Guid guid; public object Value(Flow flow) { return null; } }
}
namespace Awaken.TG.Main.Fights.DamageInfo
{
    public class RawDamageData
    {
        public float Base = 100, Multiplier = 1, Added = 1;
        public float CalculatedValue { get { return Base * Multiplier * Added; } }
    }
    public class Damage
    {
        public ICharacter DamageDealerPure;
        public Item Item = new Item();
        public bool IsPrimary = true, IsDamageOverTime;
        public bool Cancelled, HitboxPrevented;
        public RawDamageData RawData = new RawDamageData();
        public float Amount { get { return RawData.CalculatedValue; } }
        public void AddBonusMultiplier(float bonus) { RawData.Added += bonus; }
    }
    public class DamageTypeDataBase
    {
        public float Factor = .5f;
        public float ObservedAmount;
        public float CalculateMultiplier(ref Damage damage, IAlive target) { ObservedAmount = damage.Amount; return Factor; }
    }
    public struct DamageOutcome { public Damage Damage; public float FinalAmount; public float Amount { get { return Damage.Amount; } } }
}
namespace Awaken.TG.Main.Skills.Units.Passives
{
    public class PassiveListenerUnit
    {
        public Dictionary<string, ValueOutput> valueOutputs = new Dictionary<string, ValueOutput> { { "TPayload", new ValueOutput() } };
        public void Enable(Skill skill, Flow flow) { }
        public void Disable(Skill skill, Flow flow) { }
        protected void Trigger(AutoDisposableFlow flow, uint id) { }
    }
    public class PassiveListenerWithPayloadUnit<TSource, TPayload> : PassiveListenerUnit
    {
        public Action<TPayload> NativeGraph;
        protected IEnumerable<int> Listeners(Skill skill, Flow flow) { yield return 1; }
        protected virtual void Trigger(GraphReference reference, TPayload payload)
        {
            NativeGraph(payload);
        }
        public void Run(GraphReference reference, TPayload payload) { Trigger(reference, payload); }
    }
    public class BeforeDamageDealtUnit : PassiveListenerWithPayloadUnit<ICharacter, Damage> { }
    public class OnDamageDealtUnit : PassiveListenerWithPayloadUnit<ICharacter, DamageOutcome> { }
}
namespace SteelAndBone
{
    public class TestTalentHarmony
    {
        public int Count;
        public void Patch(MethodInfo method, object prefix = null, object postfix = null, object transpiler = null, object finalizer = null)
        { if (method == null) throw new Exception("Missing native target"); Count++; }
    }
    public partial class SteelAndBonePlugin
    {
        public static SteelAndBonePlugin Instance;
        private TestTalentHarmony _harmony = new TestTalentHarmony();
        public bool Enabled = true, ItemTweaks = true, Borrowed;
        private bool ItemTweaksAreEnabled() { return Enabled && ItemTweaks && !Borrowed; }
        public void Initialize() { PatchTalentBalance(); }
        public void Stop() { ShutdownTalentBalance(); }
    }

    public static class TalentBalanceHarness
    {
        const string BestTalent = "400cd277bbcc15b4dbca53e11747ef5c", BestGraph = "e3d919df2c6ac1d43bef2082226d8807";
        const string RespiteTalent = "eff9b527060186948b916f6c7250c371", RespiteGraph = "3eeca72ba85ad934c9d7ec1d1a071926";
        const string GarbGraph = "0ca1671654218694fad03deeb1e5bf11", Crow = "a506079ce861234469da8d50c3ff2659", Fledgeling = "4066d05b1855e4d4b85c9ea8ebd71281";
        static SteelAndBonePlugin plugin;
        static Hero hero;
        static BeforeDamageDealtUnit unit;
        static Flow flow;
        static Skill best;
        static int nativeInvocations, assertions;
        public static object Hook(string type, string name, object[] args)
        {
            MethodInfo method = typeof(SteelAndBonePlugin).GetNestedType(type, BindingFlags.NonPublic).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic);
            return method.Invoke(null, args);
        }
        static void Require(bool value, string message) { assertions++; if (!value) throw new Exception(message); }
        static void Equal(float expected, float actual, string message) { Require(!float.IsNaN(actual) && Math.Abs(expected-actual) < .0001f, message + ": expected " + expected + ", actual " + actual); }
        static Skill Talent(string id, string graph)
        { return new Skill { ParentModel = new Talent { Template = new TalentTemplate { GUID = id } }, Graph = new SkillGraph { GUID = graph }, Owner = hero, Enum = CharacterStatType.Stamina }; }
        static Flow SkillFlow(Skill skill) { return new Flow { stack = new GraphStack { machine = new Awaken.TG.Main.Utility.Skills.ScriptMachineWithSkill { Owner = skill } } }; }
        static void Register(Skill skill)
        {
            best = skill; flow = SkillFlow(skill);
            unit = new BeforeDamageDealtUnit();
            unit.NativeGraph = damage =>
            {
                nativeInvocations++;
                if (damage.Item != null && damage.Item.IsMelee && hero.Armor > 0 && damage.Amount != 0)
                    damage.AddBonusMultiplier(skill.GetVariable("ValueMultiplier", hero).Value * hero.Armor / damage.Amount);
            };
            Hook("BestOffenseRegistrationPatch", "Postfix", new object[] { unit, skill, flow });
        }
        static Damage Packet() { return new Damage { DamageDealerPure = hero }; }
        static float Calculate(Damage damage, DamageTypeDataBase data)
        {
            object[] args = { data, damage, hero };
            float result = (float)typeof(SteelAndBonePlugin).GetMethod("CalculateMultiplierWithBestOffense", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
            return result;
        }
        static float NativePipeline(Damage damage, float targetFactor = .5f, float critical = 1)
        {
            if (damage.Cancelled || damage.HitboxPrevented) return 0;
            var data = new DamageTypeDataBase { Factor = targetFactor };
            damage.RawData.Multiplier *= Calculate(damage, data);
            damage.RawData.Multiplier *= critical;
            RunLate(damage);
            return damage.Amount;
        }
        static void RunLate(Damage damage)
        {
            object[] scope = { damage, null };
            Hook("TalentLateDamagePatch", "Prefix", scope);
            try { unit.Run(flow.stack.AsReference(), damage); }
            finally { Hook("TalentLateDamagePatch", "Finalizer", new object[] { null, scope[1] }); }
        }
        static void TestBestOffense()
        {
            foreach (float rank in new[] { .2f, .4f, .6f })
            {
                Skill skill = Talent(BestTalent, BestGraph); skill.Variables["ValueMultiplier"] = rank; Register(skill);
                nativeInvocations = 0;
                Equal((100+100*rank)*.5f, NativePipeline(Packet()), "native graph executes before armor, late copy suppressed");
                Require(nativeInvocations == 2, "early native graph plus zero-contribution native late graph");
                Equal((100+100*rank)*1.5f*2, NativePipeline(Packet(), 1.5f, 2), "weakness and critical also affect early armor contribution");
            }
            var cancelled = Packet(); cancelled.Cancelled = true; nativeInvocations = 0;
            Equal(0, NativePipeline(cancelled), "cancelled hit"); Require(nativeInvocations == 0, "cancellation precedes early hook");
            var hitbox = Packet(); hitbox.HitboxPrevented = true;
            Equal(0, NativePipeline(hitbox), "hitbox prevention"); Require(nativeInvocations == 0, "hitbox prevention precedes early hook");
            Equal(0, NativePipeline(Packet(), 0), "immunity remains zero and late graph cannot restore damage");
            var repeated = Packet(); Calculate(repeated, new DamageTypeDataBase()); float once = repeated.Amount;
            Calculate(repeated, new DamageTypeDataBase()); Equal(once, repeated.Amount, "same packet early callback cannot add twice");
            var secondary = Packet(); secondary.IsPrimary = false; Equal(50, NativePipeline(secondary), "secondary melee proc excluded without late fallback");
            var dot = Packet(); dot.IsDamageOverTime = true; Equal(50, NativePipeline(dot), "melee-item DoT excluded");
            var ranged = Packet(); ranged.Item.IsMelee = false; Equal(50, NativePipeline(ranged), "ranged packet unchanged");
            var missingItem = Packet(); missingItem.Item = null; Equal(50, NativePipeline(missingItem), "missing item unchanged");
            var npc = Packet(); npc.DamageDealerPure = new ICharacter(); Equal(.5f, Calculate(npc, new DamageTypeDataBase()), "unrelated dealer native calculation"); Equal(100,npc.Amount,"unrelated dealer packet unchanged");
            hero.Armor = 0; Equal(50, NativePipeline(Packet()), "zero armor remains native"); hero.Armor = 100;
            var zero = Packet(); zero.RawData.Base = 0; Equal(0, NativePipeline(zero), "zero packet remains zero");
            var accumulated = Packet(); accumulated.RawData.Added = 2;
            Equal(115, NativePipeline(accumulated), "native additive accumulator semantics retained, not rewritten as universally flat");
            plugin.ItemTweaks = false; Equal(110, NativePipeline(Packet()), "disabled toggle restores native late graph"); plugin.ItemTweaks = true;
            plugin.Borrowed = true; Equal(110, NativePipeline(Packet()), "borrowed hero restores native late graph"); plugin.Borrowed = false;
            plugin.Enabled = false; Equal(110, NativePipeline(Packet()), "disabled difficulty restores native late graph"); plugin.Enabled = true;
            var snapshot = Packet(); Calculate(snapshot, new DamageTypeDataBase()); plugin.ItemTweaks = false;
            RunLate(snapshot); Equal(160, snapshot.Amount, "toggle inside packet does not duplicate an already moved contribution"); plugin.ItemTweaks = true;
            var unlearned = best; unlearned.IsLearned = false; nativeInvocations = 0;
            Calculate(Packet(), new DamageTypeDataBase()); Require(nativeInvocations == 0, "forgotten cached talent cannot execute");
            Skill newRank = Talent(BestTalent, BestGraph); newRank.Variables["ValueMultiplier"] = .4f; Register(newRank);
            Equal(70, NativePipeline(Packet()), "rank replacement uses newly registered graph");
            Equal(70, NativePipeline(Packet()), "another target/packet receives one contribution");
            nativeInvocations = 0;
            Hook("BestOffenseDisablePatch", "Prefix", new object[] { unit, best });
            Calculate(Packet(),new DamageTypeDataBase()); Require(nativeInvocations==0,"disabled native passive cannot run from stale cache even while learned");
            Equal(90,NativePipeline(Packet()),"missing early registration preserves the exact primary native late contribution");
            Register(newRank); Equal(70,NativePipeline(Packet()),"native re-enable registers one fresh listener reference");
            var outer = Packet(); Calculate(outer,new DamageTypeDataBase());
            object[] outerScope = { outer, null }; Hook("TalentLateDamagePatch","Prefix",outerScope);
            Equal(70,NativePipeline(Packet()),"nested primary hit does not inherit outer late suppression during its early graph");
            Equal(0,best.GetVariable("ValueMultiplier",hero).Value,"nested hit restores outer late scope");
            Hook("TalentLateDamagePatch","Finalizer",new object[]{null,outerScope[1]});
            Equal(.4f,best.GetVariable("ValueMultiplier",hero).Value,"late scope restoration leaves rank variable native outside packet");
            Skill foreign = Talent("other-talent", BestGraph); foreign.Variables["ValueMultiplier"] = .9f;
            object[] foreignScope = { Packet(), null }; Hook("TalentLateDamagePatch","Prefix",foreignScope);
            Equal(.9f,foreign.GetVariable("ValueMultiplier",hero).Value,"same graph under other talent untouched");
            Hook("TalentLateDamagePatch","Finalizer",new object[]{null,foreignScope[1]});
            var original = HarmonyLib.AccessTools.Method(typeof(DamageTypeDataBase), "CalculateMultiplier", new[] { typeof(Damage).MakeByRefType(), typeof(IAlive) });
            var call = new HarmonyLib.CodeInstruction(OpCodes.Callvirt, original); call.labels.Add("branch-target");
            var transformed = ((IEnumerable<HarmonyLib.CodeInstruction>)Hook("BestOffenseEarlyPatch", "Transpiler", new object[] { new[] { call } })).ToList();
            Require(transformed.Count == 1 && transformed[0].opcode == OpCodes.Call && transformed[0].labels.Contains("branch-target"), "same-stack replacement retains instruction labels");
            foreach (int count in new[] { 0, 2 })
            {
                bool rejected = false;
                try { Hook("BestOffenseEarlyPatch", "Transpiler", new object[] { Enumerable.Range(0,count).Select(i=>new HarmonyLib.CodeInstruction(OpCodes.Callvirt,original)).ToArray() }); }
                catch (TargetInvocationException ex) { rejected = ex.InnerException is InvalidOperationException; }
                Require(rejected, "missing/ambiguous native early anchors fail closed");
            }
        }
        static void TestRespiteAndDescriptions()
        {
            var skill = Talent(RespiteTalent, RespiteGraph); skill.Variables["StatValue"] = float.PositiveInfinity;
            hero.CharacterStats.MaxStamina.ModifiedValue = 108; hero.CharacterStats.Stamina.ModifiedValue = 0;
            Equal(27, skill.GetVariable("StatValue",hero).Value, "finite resolved-max refund");
            hero.CharacterStats.Stamina.ModifiedValue = 100; Equal(8, skill.GetVariable("StatValue",hero).Value, "refund limited to missing stamina");
            hero.CharacterStats.Stamina.ModifiedValue = 108; Equal(0, skill.GetVariable("StatValue",hero).Value, "full bar returns zero");
            plugin.ItemTweaks = false; Require(float.IsPositiveInfinity(skill.GetVariable("StatValue",hero).Value), "disabled refund restores infinity"); plugin.ItemTweaks = true;
            plugin.Borrowed = true; Require(float.IsPositiveInfinity(skill.GetVariable("StatValue",hero).Value), "borrowed refund native"); plugin.Borrowed = false;
            ((Talent)skill.ParentModel).Template.GUID = "unrelated"; Require(float.IsPositiveInfinity(skill.GetVariable("StatValue",hero).Value), "same graph under different talent native");
            foreach (var tuple in new[] { Tuple.Create(BestTalent,BestGraph,"ValueMultiplier",.2f,"20%"),Tuple.Create(BestTalent,BestGraph,"ValueMultiplier",.6f,"60%"),Tuple.Create(RespiteTalent,RespiteGraph,"Chance",.2f,"20%"),Tuple.Create(RespiteTalent,RespiteGraph,"Chance",.4f,"40%") })
            {
                var level = new TalentTemplate.Level { Skills = new List<SkillReference> { new SkillReference { skillGraphRef = new TemplateReference { GUID = tuple.Item2 }, variables = new List<SkillVariable> { new SkillVariable { name = tuple.Item3, value = tuple.Item4 } } } } };
                var talent = new Talent { Template = new TalentTemplate { GUID = tuple.Item1 } };
                object[] args = { level, talent, "Native" }; Hook("BalancedTalentDescriptionPatch","Postfix",args);
                Require(((string)args[2]).Contains(tuple.Item5), "current/next rank uses supplied level binding");
                if(tuple.Item1==RespiteTalent) Require(((string)args[2]).Contains("25%"), "finite refund tooltip");
                plugin.ItemTweaks = false; args[2] = "Native"; Hook("BalancedTalentDescriptionPatch","Postfix",args); Require((string)args[2]=="Native", "native description restored"); plugin.ItemTweaks = true;
            }
        }
        static void GarbInvocation(Skill skill, float actual, float nominal, Action inside = null)
        {
            var localFlow = SkillFlow(skill); var outcome = new DamageOutcome { FinalAmount = actual, Damage = new Damage() }; outcome.Damage.RawData.Base = nominal;
            localFlow.Payload = outcome;
            object[] scope = { new OnDamageDealtUnit(), new AutoDisposableFlow { flow = localFlow }, null };
            Hook("GarbInvocationPatch", "Prefix", scope);
            try
            {
                if(inside!=null) inside();
                object[] amount = { new GetMember { guid = new Guid("9b1016a6-d6ac-4d35-a112-43b68aaf523e") }, localFlow, (object)nominal };
                Hook("GarbAmountPatch", "Postfix", amount);
                hero.CharacterStats.Stamina.IncreaseBy((float)amount[2] * skill.Variables["ModifyValue"]);
            }
            finally { Hook("GarbInvocationPatch", "Finalizer", new object[] { null, scope[2] }); }
        }
        static void TestGarb()
        {
            hero.CharacterStats.MaxStamina.ModifiedValue = 100;
            object[] unrelated = { new BeforeDamageDealtUnit(), new AutoDisposableFlow { flow = new Flow { Payload = Packet() } }, null };
            Hook("GarbInvocationPatch","Prefix",unrelated);
            Hook("GarbInvocationPatch","Finalizer",new object[]{null,unrelated[2]});
            Require(true,"unrelated reference payload never casts to DamageOutcome through nongeneric hook");
            foreach(var tuple in new[] {Tuple.Create(Crow,.15f),Tuple.Create(Fledgeling,.1f)})
            {
                var skill = new Skill { SourceItem = new Item { Template = new ItemTemplate { GUID = tuple.Item1 } }, Graph = new SkillGraph { GUID = GarbGraph }, Owner = hero, Enum = CharacterStatType.Stamina }; skill.Variables["ModifyValue"] = tuple.Item2;
                hero.CharacterStats.Stamina.ModifiedValue = 0; GarbInvocation(skill,10,1000); Equal(10*tuple.Item2,hero.CharacterStats.Stamina.ModifiedValue,"overkill excluded at exact amount node");
                hero.CharacterStats.Stamina.ModifiedValue = 99; GarbInvocation(skill,1000,1000); Equal(100,hero.CharacterStats.Stamina.ModifiedValue,"explicit missing-stamina clamp even on overflow-permitting double");
                hero.CharacterStats.Stamina.ModifiedValue = 0; GarbInvocation(skill,-10,1000); Equal(0,hero.CharacterStats.Stamina.ModifiedValue,"negative actual loss cannot drain stamina");
                plugin.ItemTweaks = false; GarbInvocation(skill,10,100); Equal(100*tuple.Item2,hero.CharacterStats.Stamina.ModifiedValue,"disabled nominal basis restored"); plugin.ItemTweaks=true;
                hero.CharacterStats.Stamina.ModifiedValue = 0;
                GarbInvocation(skill,10,1000,()=> { var foreign = new Skill { Owner=hero }; foreign.Variables["ModifyValue"] = 0; GarbInvocation(foreign,10,100); });
                Equal(10*tuple.Item2,hero.CharacterStats.Stamina.ModifiedValue,"nested unrelated listener restores outer scope");
                hero.CharacterStats.Stamina.ModifiedValue = 0;
                try { GarbInvocation(skill,10,1000,()=> { throw new InvalidOperationException("native graph failure"); }); } catch(InvalidOperationException) { }
                hero.CharacterStats.Stamina.IncreaseBy(120); Equal(120,hero.CharacterStats.Stamina.ModifiedValue,"exception finalizer clears refund scope, unrelated increases untouched");
                skill.SourceItem.Template.GUID="other-item"; hero.CharacterStats.Stamina.ModifiedValue=0; GarbInvocation(skill,10,100); Equal(100*tuple.Item2,hero.CharacterStats.Stamina.ModifiedValue,"same return graph on other equipment remains native");
            }
        }
        public static void Main()
        {
            plugin = new SteelAndBonePlugin(); SteelAndBonePlugin.Instance=plugin; hero=new Hero(); Hero.Current=hero; plugin.Initialize();
            TestBestOffense(); TestRespiteAndDescriptions(); TestGarb();
            plugin.Stop(); Equal(90,NativePipeline(Packet()),"shutdown restores native late route");
            Console.WriteLine("Talent balance executable hook checks passed: "+assertions+" assertions.");
        }
    }
}
