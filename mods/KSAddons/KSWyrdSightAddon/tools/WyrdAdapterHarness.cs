using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;
using Keenan.TGFoA.WyrdSightAddon;

// Compile the actual plugin and adapter against deterministic engine doubles.
namespace UnityEngine {
    public enum KeyCode { None, Delete, End, Home }
    public static class Time { public static float realtimeSinceStartup; }
    public static class Mathf {
        public static float Clamp(float x,float a,float b) { return Math.Max(a,Math.Min(x,b)); }
        public static int Clamp(int x,int a,int b) { return Math.Max(a,Math.Min(x,b)); }
    }
    public static class Input {
        public static HashSet<KeyCode> Keys = new HashSet<KeyCode>();
        public static bool GetKeyDown(KeyCode k) { return Keys.Contains(k); }
    }
}
namespace BepInEx.Configuration {
    public class ConfigDefinition { public string Section,Key; public ConfigDefinition(string s,string k) { Section=s;Key=k; } }
    public class ConfigDescription { public ConfigDescription(string s,object a,params object[] b) {} }
    public class AcceptableValueRange<T> { public AcceptableValueRange(T a,T b) {} }
    public class ConfigEntry<T> {
        public T Value; public ConfigDefinition Definition; public event EventHandler SettingChanged;
        public ConfigEntry(T v, string s,string k) { Value=v;Definition=new ConfigDefinition(s,k); }
        public void Raise() { if(SettingChanged!=null) SettingChanged(this,EventArgs.Empty); }
    }
    public class ConfigFile {
        readonly Dictionary<string,object> entries=new Dictionary<string,object>();
        public string ConfigFilePath { get { return null; } }
        public ConfigEntry<T> Bind<T>(string s,string k,T v,object d) {
            ConfigEntry<T> e=new ConfigEntry<T>(v,s,k);entries[s+"/"+k]=e;return e;
        }
        public bool TryGetEntry<T>(string s,string k,out ConfigEntry<T> e) {
            object value; entries.TryGetValue(s+"/"+k,out value);e=value as ConfigEntry<T>;return e!=null;
        }
        public void Save() {} public void Clear() {entries.Clear();} public void Reload() {}
    }
}
namespace BepInEx {
    public class BepInPlugin:Attribute {public BepInPlugin(string a,string b,string c) {}}
    [AttributeUsage(AttributeTargets.Class,AllowMultiple=true)]
    public class BepInDependency:Attribute {
        public enum DependencyFlags { HardDependency, SoftDependency }
        public BepInDependency(string a,DependencyFlags b) {}
    }
    public class BaseUnityPlugin {
        public ConfigFile Config=new ConfigFile(); public TestLog Logger=new TestLog(); public bool enabled=true;
    }
    public class TestLog {
        public List<string> Warnings=new List<string>();
        public void LogInfo(object o) {} public void LogError(object o) {}
        public void LogWarning(object o) {Warnings.Add(o.ToString());}
    }
    public class PluginInfo {public BaseUnityPlugin Instance;}
}
namespace BepInEx.Bootstrap { public static class Chainloader {
    public static Dictionary<string,BepInEx.PluginInfo> PluginInfos=new Dictionary<string,BepInEx.PluginInfo>();
}}
namespace HarmonyLib {
    public class Harmony { public Harmony(string s) {} public void Patch(MethodInfo m,HarmonyMethod prefix) {} public void UnpatchSelf() {} }
    public class HarmonyMethod {public HarmonyMethod(Type t,string s) {}}
}
namespace Awaken.TG.Main.Heroes { public class Hero { public static Hero Current=new Hero(); } }
namespace Grailwright.Shared {
    public class ConfigRecoveryKeepCurrentDefaultRule {}
    public static class ConfigUiDescription {
        public const int DiagnosticsSectionOrder=99;
        public static object Create(params object[] args) {return null;}
    }
    public static class ConfigPreviousSettingsRecovery {public static void Bind(params object[] args) {}}
    public static class GrailFloatingTextLoadErrorNotifier {
        public static void TryShowLoadTimeError(params object[] args) {} public static void TryShowConfigReset(params object[] args) {}
    }
}
namespace AvalonUntold {
    public enum GlowMode { Thorough,Balanced,Precise }
    public class GlowController {
        public bool Active; public int DisableCount;
        public GlowController(object o) {} public void Tick(bool active,params object[] args) {Active=active;}
        public void Disable() {Active=false;DisableCount++;} public void Dispose() {Disable();}
    }
}
namespace WyrdSight.Glow.Helpers { public static class GlowConfigEvaluator {
    public static int Changes; public static bool Fail;
    public static void NotifyChanged() {Changes++;if(Fail) throw new Exception("evaluator failure");}
}}
namespace WyrdSight.Utils {public static class StorageTransformDumper {
    public static int Dumps; public static void DumpNearby() {Dumps++;}
}}

public class ModernParent:BepInEx.BaseUnityPlugin {
    private bool _toggledOn; public bool IsOn {get {return _toggledOn && Entry<bool>("General","Enabled").Value;}}
    public int WorldUpdates; public static List<string> Notices=new List<string>();
    public static bool NotifyEnabled=true;
    private void HandleInput() {} public void OnSceneChanged() {_toggledOn=true;}
    private void UpdateWyrdnight() {WorldUpdates++;}
    private static void Notify(string message) {if(NotifyEnabled) Notices.Add(message);}
    public void SetRaw(bool value) {_toggledOn=value;}
    public T EntryValue<T>(string s,string k) {return Entry<T>(s,k).Value;}
    public ConfigEntry<T> Entry<T>(string s,string k) {ConfigEntry<T> e;Config.TryGetEntry<T>(s,k,out e);return e;}
}
public class LegacyParent:BepInEx.BaseUnityPlugin {
    public bool Target; public bool IsToggledOn {get;private set;}
    public bool IsToggleTargetOn {get {return Target;}}
    public int Toggles,IllegalToggles;
    private void HandleInput() {} public void OnSceneChanged() {Target=true;}
    private void ToggleWyrdSight() {Toggles++;Target=!Target;IsToggledOn=true;}
    private void ToggleIllegalItemDisplay() {IllegalToggles++;}
}
public class WrongReturnParent:BepInEx.BaseUnityPlugin {
    private bool _toggledOn=false; public bool IsOn {get {return _toggledOn;}}
    private void HandleInput() {} public void OnSceneChanged() {}
    private int UpdateWyrdnight() {return 0;}
}
public class WrongStaticParent:BepInEx.BaseUnityPlugin {
    private bool _toggledOn=false; public bool IsOn {get {return _toggledOn;}}
    private void HandleInput() {} public void OnSceneChanged() {}
    private static void UpdateWyrdnight() {}
}
public class WrongParameterParent:BepInEx.BaseUnityPlugin {
    private bool _toggledOn=false; public bool IsOn {get {return _toggledOn;}}
    private void HandleInput() {} public void OnSceneChanged() {}
    private void UpdateWyrdnight(int unused) {}
}
public class MissingParent:BepInEx.BaseUnityPlugin {private void HandleInput() {}public void OnSceneChanged() {}}

public static class WyrdAdapterHarness {
    private static int assertions;
    private static void Check(bool ok,string name) {assertions++;if(!ok) throw new Exception(name);}
    private static object Call(object o,string name,params object[] args) {
        return o.GetType().GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(o,args);
    }
    private static object Field(object o,string name) {return o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);}
    private static void Set(object o,string name,object v) {o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(o,v);}
    private static void Configure(BepInEx.BaseUnityPlugin p,bool modern) {
        p.Config.Bind("General","Enabled",true,null);
        p.Config.Bind("General","Highlight Key",KeyCode.Delete,null);
        p.Config.Bind("Illegal","Illegal Item Hotkey",KeyCode.Delete,null);
        p.Config.Bind("Notifications","Enable Notifications",true,null);
        if(modern) {
            p.Config.Bind("General","Dump Storage Transforms Key",KeyCode.Delete,null);
            p.Config.Bind("Illegal","Enable Illegal Item Display",true,null);
        }
    }
    private static WyrdSightAddonPlugin Plugin(BepInEx.BaseUnityPlugin parent) {
        var p=new WyrdSightAddonPlugin();Call(p,"BindConfig");
        Check((bool)Call(p,"TryEnsureParent",parent),"resolve parent");
        Set(p,"_questGiverRuntime",new AvalonUntold.GlowController(null));
        return p;
    }
    private static bool Owns(WyrdSightAddonPlugin p) {return (bool)Field(p,"_ownsPulse");}
    public static string Run() {
        Time.realtimeSinceStartup=0;Input.Keys.Add(KeyCode.Delete);
        var modern=new ModernParent();Configure(modern,true);
        var adapter=new WyrdSightParentAdapter(modern,modern.Config);
        Check(adapter.Contract=="1.3.0 field/state","modern shape");
        Check(!adapter.Toggle(false) && !adapter.ReadRaw(),"no Hero mutation");
        Check(adapter.Toggle(true) && adapter.ReadRaw() && adapter.ReadActive(),"modern turn on");
        Check(modern.WorldUpdates==1 && WyrdSight.Glow.Helpers.GlowConfigEvaluator.Changes==1
            && ModernParent.Notices[0]=="Wyrd Sight Enabled","native side effects");
        modern.Entry<bool>("General","Enabled").Value=false;
        Check(adapter.ReadRaw() && !adapter.ReadActive(),"master disabled raw ownership distinct");
        adapter.HandleAuxiliaryInput(false,Input.GetKeyDown);
        Check(WyrdSight.Utils.StorageTransformDumper.Dumps==0,"no Hero auxiliary");
        adapter.HandleAuxiliaryInput(true,Input.GetKeyDown);
        Check(!modern.EntryValue<bool>("Illegal","Enable Illegal Item Display")
            && WyrdSight.Utils.StorageTransformDumper.Dumps==1,"overlapping auxiliary keys");
        modern.Entry<bool>("General","Enabled").Value=true;
        ModernParent.NotifyEnabled=false;int notices=ModernParent.Notices.Count;
        adapter.Toggle(true);Check(ModernParent.Notices.Count==notices,"notification preference");
        ModernParent.NotifyEnabled=true;
        WyrdSight.Glow.Helpers.GlowConfigEvaluator.Fail=true;
        try {adapter.Toggle(true);Check(false,"exception expected");} catch(TargetInvocationException) {}
        Check(!adapter.ReadRaw(),"failed transition restores raw");
        WyrdSight.Glow.Helpers.GlowConfigEvaluator.Fail=false;
        foreach(var bad in new BepInEx.BaseUnityPlugin[] {new MissingParent(),new WrongReturnParent(),new WrongStaticParent(),new WrongParameterParent()}) {
            Configure(bad,true);try {new WyrdSightParentAdapter(bad,bad.Config);Check(false,"reject incomplete shape");}
            catch(MissingMemberException) {assertions++;}
        }
        var wrongConfig=new ModernParent();Configure(wrongConfig,false);
        try {new WyrdSightParentAdapter(wrongConfig,wrongConfig.Config);Check(false,"reject missing config");}
        catch(MissingMemberException) {assertions++;}
        var wrongType=new ModernParent();Configure(wrongType,true);
        wrongType.Config.Bind("General","Highlight Key","Delete",null);
        try {new WyrdSightParentAdapter(wrongType,wrongType.Config);Check(false,"reject wrong config type");}
        catch(MissingMemberException) {assertions++;}
        var p=Plugin(modern);
        Awaken.TG.Main.Heroes.Hero.Current=null;
        Check(p.BeforeWyrdSightHandleInput(modern) && !Owns(p),"no Hero native input preserved");
        Awaken.TG.Main.Heroes.Hero.Current=new Awaken.TG.Main.Heroes.Hero();
        modern.SetRaw(true);p.BeforeWyrdSightHandleInput(modern);
        Check(!Owns(p) && adapter.ReadRaw(),"start enabled external ownership");
        modern.Entry<bool>("General","Enabled").Value=false;modern.SetRaw(false);
        p.BeforeWyrdSightHandleInput(modern);Check(!Owns(p) && !adapter.ReadRaw(),"disabled parent no pulse");
        modern.SetRaw(true);p.BeforeWyrdSightHandleInput(modern);
        Check(!Owns(p) && adapter.ReadRaw(),"disabled raw external on untouched");
        modern.Entry<bool>("General","Enabled").Value=true;modern.SetRaw(false);
        p.BeforeWyrdSightHandleInput(modern);Check(Owns(p) && adapter.ReadRaw(),"pulse acquired");
        Time.realtimeSinceStartup=2;p.BeforeWyrdSightHandleInput(modern);
        Check((float)Field(p,"_pulseEndsAt")==5,"repeat extends");
        Time.realtimeSinceStartup=3;Call(p,"UpdateOwnedPulse");Check(Owns(p),"original expiry extended");
        Time.realtimeSinceStartup=5;Call(p,"UpdateOwnedPulse");Check(!Owns(p) && !adapter.ReadRaw(),"expiry off");
        p.BeforeWyrdSightHandleInput(modern);
        modern.Entry<bool>("General","Enabled").Value=false;
        Time.realtimeSinceStartup=8;Call(p,"UpdateOwnedPulse");
        Check(!Owns(p) && !adapter.ReadRaw(),"disabled parent still clears owned raw pulse");
        modern.Entry<bool>("General","Enabled").Value=true;
        WyrdSight.Glow.Helpers.GlowConfigEvaluator.Fail=true;
        p.BeforeWyrdSightHandleInput(modern);
        Check(!Owns(p) && !adapter.ReadRaw(),"failed start remains unowned and off");
        Check(p.BeforeWyrdSightHandleInput(modern),"failed start restores native input");
        WyrdSight.Glow.Helpers.GlowConfigEvaluator.Fail=false;
        p=Plugin(modern);
        Time.realtimeSinceStartup=5;
        p.BeforeWyrdSightHandleInput(modern);modern.SetRaw(false);
        Time.realtimeSinceStartup=6;Call(p,"UpdateOwnedPulse");Check(!Owns(p),"external off clears ownership");
        p.BeforeWyrdSightHandleInput(modern);Call(p,"BeforeParentSceneChanged");modern.OnSceneChanged();
        Check(!Owns(p) && adapter.ReadRaw(),"scene reset external start enabled");
        var runtime=(AvalonUntold.GlowController)Field(p,"_questGiverRuntime");
        Call(p,"Update");Check(runtime.Active,"quest effective on");
        modern.Entry<bool>("General","Enabled").Value=false;Call(p,"Update");Check(!runtime.Active,"quest master disabled");
        modern.Entry<bool>("General","Enabled").Value=true;modern.SetRaw(false);
        p.BeforeWyrdSightHandleInput(modern);Call(p,"OnDisable");Check(!Owns(p) && !adapter.ReadRaw() && !runtime.Active,"component disable cleanup");
        p.BeforeWyrdSightHandleInput(modern);((ConfigEntry<bool>)Field(p,"_enabled")).Value=false;
        Call(p,"UpdateOwnedPulse");Check(!Owns(p) && !adapter.ReadRaw(),"setting disable cleanup");
        ((ConfigEntry<bool>)Field(p,"_enabled")).Value=true;
        p.BeforeWyrdSightHandleInput(modern);
        Awaken.TG.Main.Heroes.Hero.Current=null;
        Time.realtimeSinceStartup=10;Call(p,"UpdateOwnedPulse");Check(Owns(p),"missing Hero off retry");
        Time.realtimeSinceStartup=10.3f;Call(p,"UpdateOwnedPulse");
        Time.realtimeSinceStartup=10.6f;Call(p,"UpdateOwnedPulse");Check(!Owns(p) && adapter.ReadRaw(),"retry cap no unauthorized mutation");
        Check(p.BeforeWyrdSightHandleInput(modern),"retry cap restores native controls");
        Awaken.TG.Main.Heroes.Hero.Current=new Awaken.TG.Main.Heroes.Hero();modern.SetRaw(false);
        p=Plugin(modern);
        p.BeforeWyrdSightHandleInput(modern);Call(p,"OnDestroy");Check(!adapter.ReadRaw() && !Owns(p),"unload cleanup");
        p=Plugin(modern);p.BeforeWyrdSightHandleInput(modern);
        Awaken.TG.Main.Heroes.Hero.Current=null;Call(p,"OnDisable");
        Check(!Owns(p) && adapter.ReadRaw(),"no Hero disable releases ownership without mutation");
        Call(p,"OnDestroy");Check(adapter.ReadRaw(),"no Hero unload leaves parent alone");
        Awaken.TG.Main.Heroes.Hero.Current=new Awaken.TG.Main.Heroes.Hero();
        var legacy=new LegacyParent();Configure(legacy,false);var lp=Plugin(legacy);
        lp.BeforeWyrdSightHandleInput(legacy);Check(Owns(lp) && legacy.Target && legacy.IllegalToggles==1,"legacy pulse and auxiliary");
        Time.realtimeSinceStartup=14;Call(lp,"UpdateOwnedPulse");
        Check(!Owns(lp) && !legacy.Target && legacy.IsToggledOn && legacy.Toggles==2,"legacy fade does not retrigger off");
        Call(lp,"UpdateOwnedPulse");Check(legacy.Toggles==2,"legacy no toggles during fade");
        var failureParent=new ModernParent();Configure(failureParent,true);var fp=Plugin(failureParent);
        fp.BeforeWyrdSightHandleInput(failureParent);
        WyrdSight.Glow.Helpers.GlowConfigEvaluator.Fail=true;
        Time.realtimeSinceStartup=18;Call(fp,"UpdateOwnedPulse");Check(Owns(fp),"failed off retains owned retry");
        Time.realtimeSinceStartup=18.1f;Call(fp,"UpdateOwnedPulse");
        Check((int)Field(fp,"_offAttempts")==1,"off retry respects delay");
        Time.realtimeSinceStartup=18.3f;Call(fp,"UpdateOwnedPulse");
        Time.realtimeSinceStartup=18.6f;Call(fp,"UpdateOwnedPulse");
        Check(!Owns(fp) && failureParent.IsOn,"off exception cap leaves parent alone");
        Check(fp.BeforeWyrdSightHandleInput(failureParent),"off exception cap native input restored");
        int warnings=fp.Logger.Warnings.Count;
        fp.BeforeWyrdSightHandleInput(failureParent);Call(fp,"Update");
        Check(fp.Logger.Warnings.Count==warnings,"runtime fault does not rebind or warn each key");
        WyrdSight.Glow.Helpers.GlowConfigEvaluator.Fail=false;
        var changedKey=new ModernParent();Configure(changedKey,true);var kp=Plugin(changedKey);
        changedKey.Entry<KeyCode>("General","Highlight Key").Value=KeyCode.Home;
        Check(kp.BeforeWyrdSightHandleInput(changedKey) && !Owns(kp),"changed key respected immediately");
        var badPlugin=new WyrdSightAddonPlugin();Call(badPlugin,"BindConfig");var unsupported=new MissingParent();Configure(unsupported,false);
        Check(!(bool)Call(badPlugin,"TryEnsureParent",unsupported),"unsupported inactive");
        Check(badPlugin.BeforeWyrdSightHandleInput(unsupported),"unsupported native input");
        Check(badPlugin.Logger.Warnings.Count==1,"unsupported diagnostic once");
        return "Passed "+assertions+" adapter and production lifecycle assertions.";
    }
}
