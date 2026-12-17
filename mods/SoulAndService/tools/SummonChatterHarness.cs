using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using SoulAndService;
using Awaken.TG.Main.AI.Barks;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Stories;

namespace UnityEngine { public static class Time { public static float time; } }
namespace Awaken.TG.MVC { }
namespace HarmonyLib
{
    public class HarmonyMethod { public HarmonyMethod(Type type, string name) { } }
    public class Harmony
    {
        public void Patch(object method, HarmonyMethod prefix, HarmonyMethod postfix,
            HarmonyMethod finalizer) { }
    }
    public static class AccessTools
    {
        public static object Method(Type type, string name, Type[] args) { return new object(); }
    }
}
namespace Awaken.TG.Main.Heroes { public class Hero { public static Hero Current; } }
namespace Awaken.TG.Main.Stories { public class Story { public bool WasDiscarded; } }
namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    public class NpcHeroSummon { public Hero Ally; public bool Managed = true; }
    public class NpcHeroPetAlly : NpcHeroSummon { }
}
namespace Awaken.TG.Main.AI.Barks
{
    public class Npc
    {
        public NpcHeroSummon Summon;
        public T TryGetElement<T>() where T : class { return Summon as T; }
    }
    public class BarkElement
    {
        public enum BarkType { Important }
        public Npc ParentModel;
    }
}
namespace SoulAndService
{
    public static class ServantScopeRuntime {
        public static bool IsManagedSummon(NpcHeroSummon summon) { return summon != null && summon.Managed; }
    }
    public class Setting<T> { public T Value; }
    public class SoulAndServicePlugin
    {
        public static SoulAndServicePlugin Instance;
        public bool enabled = true;
        public Setting<bool> FeatureEnabled = new Setting<bool> { Value = true };
        public Setting<SummonChatterMode> SummonChatter = new Setting<SummonChatterMode>
            { Value = SummonChatterMode.Reduced };
    }
}
public static class SummonChatterHarness
{
    private static readonly Type Runtime = typeof(SummonChatterRuntime);
    private static int _checks;
    private static object Call(string name, params object[] args)
    {
        return Runtime.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, args);
    }
    private static void Check(bool condition, string message)
    {
        _checks++;
        if (!condition) { throw new Exception(message); }
    }
    private static bool Begin(BarkElement bark, out bool state)
    {
        object[] args = { bark, new Story(), true, false };
        bool allowed = (bool)Call("BeforeBark", args);
        state = (bool)args[3];
        if (!allowed) { Check(args[1] == null && !(bool)args[2], "Rejected bark must return null/false"); }
        return allowed;
    }
    private static bool Attempt(BarkElement bark, Story story, bool nativeSuccess)
    {
        bool state;
        bool allowed = Begin(bark, out state);
        Call("AfterBark", allowed && nativeSuccess, allowed ? story : null, state);
        Call("FinishBark", state);
        return allowed;
    }
    public static string Run()
    {
        _checks = 0;
        Call("Shutdown");
        Hero.Current = new Hero();
        SoulAndServicePlugin.Instance = new SoulAndServicePlugin();
        var plugin = SoulAndServicePlugin.Instance;
        var first = new BarkElement { ParentModel = new Npc { Summon = new NpcHeroSummon { Ally = Hero.Current } } };
        var second = new BarkElement { ParentModel = new Npc { Summon = new NpcHeroSummon { Ally = Hero.Current } } };
        UnityEngine.Time.time = 100;
        var line = new Story();
        Check(Attempt(first, line, true), "First line allowed");
        Check(!Attempt(second, new Story(), true), "Shared host cooldown");
        UnityEngine.Time.time = 125;
        Check(!Attempt(second, new Story(), true), "Long line blocks overlap after cooldown");
        line.WasDiscarded = true;
        var next = new Story();
        Check(Attempt(second, next, true), "Other summon admitted when line finishes");
        next.WasDiscarded = true;
        UnityEngine.Time.time = 144.9f;
        Check(!Attempt(first, new Story(), true), "Interval is measured from successful start");
        UnityEngine.Time.time = 145;
        Check(Attempt(first, null, false), "Native rejection allowed through");
        Check(Attempt(second, new Story { WasDiscarded = true }, true), "Immediate native completion does not wedge gate");
        bool reserved;
        Check(Begin(first, out reserved), "Failed native start consumes no cooldown");
        Check(!Attempt(second, new Story(), true), "Reentrant startup is blocked");
        Call("FinishBark", reserved);
        Check(Attempt(second, new Story(), true), "Exception finalizer releases pending admission");
        plugin.SummonChatter.Value = SummonChatterMode.Normal;
        Check(Attempt(first, new Story(), true), "Normal bypasses reduced limits");
        plugin.SummonChatter.Value = SummonChatterMode.Off;
        Check(!Attempt(first, new Story(), true), "Off blocks new chatter");
        first.ParentModel.Summon.Managed = false;
        Check(Attempt(first, new Story(), true), "Native ordinary summon bypasses chatter override");
        first.ParentModel.Summon.Managed = true;
        var pet = new BarkElement { ParentModel = new Npc { Summon = new NpcHeroPetAlly { Ally = Hero.Current } } };
        Check(Attempt(pet, new Story(), true), "Pets unchanged");
        var enemy = new BarkElement { ParentModel = new Npc() };
        Check(Attempt(enemy, new Story(), true), "Ordinary NPCs unchanged");
        var foreign = new BarkElement { ParentModel = new Npc { Summon = new NpcHeroSummon { Ally = new Hero() } } };
        Check(Attempt(foreign, new Story(), true), "Other owners unchanged");
        plugin.FeatureEnabled.Value = false;
        Check(Attempt(first, new Story(), true), "Disabled feature unchanged");
        plugin.FeatureEnabled.Value = true;
        plugin.enabled = false;
        Check(Attempt(first, new Story(), true), "Disabled plugin unchanged");
        plugin.enabled = true;
        plugin.SummonChatter.Value = SummonChatterMode.Reduced;
        UnityEngine.Time.time = 1;
        Check(Attempt(first, new Story(), true), "Clock rollback resets active lines and cooldown");
        Hero.Current = new Hero();
        first.ParentModel.Summon.Ally = Hero.Current;
        Check(Attempt(first, new Story(), true), "New hero resets state");
        Call("Shutdown");
        Check(Attempt(first, new Story(), true), "Shutdown releases state");
        return "Summon chatter executable checks passed: " + _checks;
    }
}
