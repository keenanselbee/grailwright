using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using EyesInTheDark;
using UnityEngine;
using UnityEngine.VFX;

// Production runtime runs intact; only its Unity, Harmony, logging, and bundle
// boundaries are doubled. These checks do not prove native rendering or baking.
namespace UnityEngine
{
    public class Object
    {
        private static int nextId;
        private readonly int id = ++nextId;
        public string name;
        public bool Destroyed;
        public int GetInstanceID() { return id; }
        public static bool operator ==(Object a, Object b)
        {
            bool left = ReferenceEquals(a, null) || a.Destroyed;
            bool right = ReferenceEquals(b, null) || b.Destroyed;
            return left || right ? left == right : ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) { return !(a == b); }
        public override bool Equals(object obj) { return ReferenceEquals(this, obj); }
        public override int GetHashCode() { return id; }
    }
    public class Behaviour : Object { public bool isActiveAndEnabled = true; }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float red, float green, float blue) { r = red; g = green; b = blue; a = 1; }
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float first, float second) { x = first; y = second; }
    }
    public static class Time { public static float unscaledTime; }
    public static class Application { public static string dataPath; }
    public static class Mathf
    {
        public static float Abs(float value) { return Math.Abs(value); }
        public static float Clamp(float value, float minimum, float maximum) { return Math.Max(minimum, Math.Min(maximum, value)); }
    }
    public static class Shader { public static int PropertyToID(string value) { return value.GetHashCode(); } }
    public class AsyncOperation
    {
        public bool isDone;
        public event Action<AsyncOperation> completed;
        public void Complete() { isDone = true; if (completed != null) completed(this); }
    }
    public sealed class AssetBundleCreateRequest : AsyncOperation { public AssetBundle assetBundle; }
    public sealed class AssetBundle : Object
    {
        public static AssetBundleCreateRequest Pending;
        public static int LoadCalls;
        public static bool RejectRequest;
        public VisualEffectAsset Asset = new VisualEffectAsset { name = SettlementEffectBundle.EffectName };
        public int Unloads;
        public static AssetBundleCreateRequest LoadFromMemoryAsync(byte[] bytes)
        {
            LoadCalls++;
            if (RejectRequest) return null;
            Pending = new AssetBundleCreateRequest();
            return Pending;
        }
        public T LoadAsset<T>(string path) where T : Object
        {
            if (path != "23cef6eaa5326714dafb7b4b68facb13") throw new Exception("Incorrect native container key");
            return Asset as T;
        }
        public void Unload(bool destroy) { if (!destroy) throw new Exception("Owned graph not destroyed"); Unloads++; }
    }
}
namespace UnityEngine.VFX
{
    public sealed class VisualEffectAsset : UnityEngine.Object { }
    public sealed class VisualEffect : Behaviour
    {
        private VisualEffectAsset asset;
        public bool HasSpawn = true, HasRange = true, pause;
        public float Spawn;
        public Vector2 Range;
        public VisualEffectAsset visualEffectAsset
        {
            get { return asset; }
            set { asset = value; Spawn = -1; Range = new Vector2(-1, -1); pause = false; }
        }
        public bool HasFloat(int id) { return HasSpawn; }
        public bool HasVector2(int id) { return HasRange; }
        public float GetFloat(int id) { return Spawn; }
        public Vector2 GetVector2(int id) { return Range; }
        public void SetFloat(int id, float value) { Spawn = value; }
        public void SetVector2(int id, Vector2 value) { Range = value; }
    }
}
namespace BepInEx.Logging
{
    public sealed class ManualLogSource
    {
        public readonly List<string> Warnings = new List<string>();
        public void LogInfo(string text) { }
        public void LogWarning(string text) { Warnings.Add(text); }
    }
}
namespace HarmonyLib
{
    public sealed class HarmonyMethod
    {
        public MethodInfo Method;
        public HarmonyMethod(Type type, string name) { Method = type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic); }
    }
    public sealed class Harmony
    {
        public static MethodInfo Postfix;
        public void Patch(MethodInfo original, HarmonyMethod postfix) { Postfix = postfix.Method; }
    }
    public static class AccessTools
    {
        public static Type TypeByName(string name) { return typeof(AccessTools).Assembly.GetType(name); }
        public static FieldInfo Field(Type type, string name) { return type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic); }
        public static MethodInfo Method(Type type, string name) { return type.GetMethod(name); }
    }
}
namespace Awaken.TG.Graphics.DayNightSystem
{
    public sealed class WyrdnightSplineRepeller : Behaviour
    {
        private readonly VisualEffect visualEffect;
        public WyrdnightSplineRepeller(VisualEffect effect) { visualEffect = effect; }
        public void UnityUpdate(float deltaTime) { GC.KeepAlive(visualEffect); }
    }
}
namespace EyesInTheDark
{
    internal static class WyrdVisualMath
    {
        public static bool Approximately(Color a, Color b) { return Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) + Math.Abs(a.a - b.a) < .0001f; }
    }
    internal static class SettlementEffectBundle
    {
        public const string SourceFileName = "fixture.bundle";
        public const string EffectName = "VFX_WyrdNight_Runes_Wall";
        public const string EffectAssetPath = "23cef6eaa5326714dafb7b4b68facb13";
        public static bool Fail;
        public static ManualResetEvent Gate;
        public static float LastIntensity;
        public static byte[] Create(byte[] source, float r, float g, float b, float intensity)
        {
            if (Gate != null && !Gate.WaitOne(5000)) throw new Exception("Fixture gate timeout");
            if (Fail) throw new InvalidDataException("fixture rejected");
            LastIntensity = intensity;
            return new byte[] { 1, 2, 3 };
        }
    }
}
internal static class Program
{
    private static int assertions;
    private static readonly Color Purple = new Color(.5f, .1f, 1);
    private sealed class Fixture : IDisposable
    {
        public readonly BepInEx.Logging.ManualLogSource Log = new BepInEx.Logging.ManualLogSource();
        public readonly SettlementBorderRuntime Runtime;
        public readonly VisualEffectAsset Native = new VisualEffectAsset { name = SettlementEffectBundle.EffectName };
        public readonly VisualEffect Effect = new VisualEffect();
        public readonly Awaken.TG.Graphics.DayNightSystem.WyrdnightSplineRepeller Repeller;
        public Fixture()
        {
            AssetBundle.Pending = null; AssetBundle.LoadCalls = 0; AssetBundle.RejectRequest = false;
            SettlementEffectBundle.Fail = false; SettlementEffectBundle.Gate = null; Time.unscaledTime = 0;
            string path = Path.Combine(Application.dataPath, "StreamingAssets", "aa", "StandaloneWindows64");
            Directory.CreateDirectory(path); File.WriteAllBytes(Path.Combine(path, SettlementEffectBundle.SourceFileName), new byte[] { 9 });
            Runtime = new SettlementBorderRuntime(Log); Runtime.Patch(new HarmonyLib.Harmony());
            Effect.visualEffectAsset = Native; Effect.Spawn = .7f; Effect.Range = new Vector2(3, 180); Effect.pause = true;
            Repeller = new Awaken.TG.Graphics.DayNightSystem.WyrdnightSplineRepeller(Effect);
        }
        public void Observe() { HarmonyLib.Harmony.Postfix.Invoke(null, new object[] { Repeller }); }
        public void Tick(bool active = true) { Runtime.Update(active, Purple, 1); }
        public void Start()
        {
            Tick(); Observe(); Time.unscaledTime = 1; Tick();
        }
        public void AwaitLoad()
        {
            Wait(() => { Tick(); return (AssetBundle.Pending != null && !AssetBundle.Pending.isDone) || Log.Warnings.Count != 0; });
        }
        public AssetBundle Finish()
        {
            AwaitLoad(); Check(AssetBundle.Pending != null, "native request started");
            AssetBundle bundle = new AssetBundle(); AssetBundle.Pending.assetBundle = bundle; AssetBundle.Pending.Complete(); Tick(); return bundle;
        }
        public void Dispose()
        {
            if (SettlementEffectBundle.Gate != null) SettlementEffectBundle.Gate.Set();
            Task task = typeof(SettlementBorderRuntime).GetField("_preparation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Runtime) as Task;
            if (task != null && !task.Wait(5000)) throw new Exception("Background fixture still running");
            Runtime.Release();
            if (SettlementEffectBundle.Gate != null) { SettlementEffectBundle.Gate.Dispose(); SettlementEffectBundle.Gate = null; }
        }
    }
    private static void Check(bool condition, string description) { assertions++; if (!condition) throw new Exception(description); }
    private static void Wait(Func<bool> condition)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition()) { if (DateTime.UtcNow > deadline) throw new Exception("Asynchronous fixture timed out"); Thread.Sleep(1); }
    }
    private static void Preserved(VisualEffect effect)
    {
        Check(effect.Spawn == .7f && effect.Range.x == 3 && effect.Range.y == 180 && effect.pause, "spawn, visibility, and pause preserved");
    }
    private static void Main(string[] args)
    {
        Application.dataPath = args[0];
        MatchingAndRestore(); ReconfigureAndExternalOwner(); Failures(); PendingRelease(); PreparationRelease(); StaleResults(); CompletedUnpolledRelease(); NativeGenerationChanges(); MissingOriginalRetainsOwnedBundle();
        Console.WriteLine("Settlement runtime: " + assertions + " assertions passed with native doubles; Unity loading and rendering remain pending.");
    }
    private static void MatchingAndRestore()
    {
        using (Fixture f = new Fixture())
        {
            f.Effect.visualEffectAsset = new VisualEffectAsset { name = "Unrelated" }; f.Start();
            Check(AssetBundle.LoadCalls == 0, "unrelated graph untouched");
            f.Effect.visualEffectAsset = f.Native; f.Effect.HasSpawn = false; f.Observe(); f.Tick();
            Check(AssetBundle.LoadCalls == 0, "missing exposed Spawn rejected");
            f.Effect.HasSpawn = true; f.Effect.HasRange = false; f.Observe(); f.Tick();
            Check(AssetBundle.LoadCalls == 0, "missing exposed VisibilityRange rejected");
            f.Effect.HasRange = true; f.Effect.Spawn = .7f; f.Effect.Range = new Vector2(3, 180); f.Effect.pause = true;
            f.Observe(); f.Tick(); AssetBundle bundle = f.Finish();
            Check(f.Effect.visualEffectAsset == bundle.Asset, "matching graph replaced after async completion"); Preserved(f.Effect);
            f.Repeller.isActiveAndEnabled = false; f.Tick();
            Check(f.Effect.visualEffectAsset == f.Native && bundle.Unloads == 1, "last disabled native repeller restored and variant unloaded");
            f.Repeller.isActiveAndEnabled = true; f.Observe(); f.Tick();
            Check(f.Effect.visualEffectAsset == f.Native, "reactivated repeller waits for fresh variant");
            bundle = f.Finish(); Check(f.Effect.visualEffectAsset == bundle.Asset, "reactivated repeller rebuilt asynchronously");
            f.Tick(false); Check(f.Effect.visualEffectAsset == f.Native, "disable restores native"); Preserved(f.Effect);
            Check(bundle.Unloads == 1, "disable unloads variant tied to native dependencies");
            f.Tick(); f.Observe(); f.Tick(); Check(f.Effect.visualEffectAsset == f.Native, "reenable keeps native while rebuilding");
            bundle = f.Finish(); Check(f.Effect.visualEffectAsset == bundle.Asset, "reenable loads fresh variant");
            f.Runtime.Release(); Check(f.Effect.visualEffectAsset == f.Native && bundle.Unloads == 1, "release restores before unload"); Preserved(f.Effect);
        }
    }
    private static void ReconfigureAndExternalOwner()
    {
        using (Fixture f = new Fixture())
        {
            f.Start(); AssetBundle first = f.Finish();
            Color next = new Color(.8f, .1f, 1); f.Runtime.Update(true, next, 9); Time.unscaledTime = 2;
            f.Runtime.Update(true, next, 9);
            AssetBundleCreateRequest previous = AssetBundle.Pending;
            Wait(() => { f.Runtime.Update(true, next, 9); return AssetBundle.Pending != previous; });
            AssetBundle second = new AssetBundle(); AssetBundle.Pending.assetBundle = second; AssetBundle.Pending.Complete(); f.Runtime.Update(true, next, 9);
            Check(first.Unloads == 1 && f.Effect.visualEffectAsset == second.Asset, "config update safely replaces owned variant");
            Check(SettlementEffectBundle.LastIntensity == 3, "intensity clamped before preparation"); Preserved(f.Effect);
            VisualEffectAsset external = new VisualEffectAsset { name = "ExternalChoice" }; f.Effect.visualEffectAsset = external;
            f.Runtime.Update(true, next, 3); f.Observe(); f.Tick(false); f.Runtime.Release();
            Check(f.Effect.visualEffectAsset == external && second.Unloads == 1, "external graph replacement retained during disable/release");
        }
    }
    private static void Failures()
    {
        for (int mode = 0; mode < 5; mode++)
        using (Fixture f = new Fixture())
        {
            if (mode == 0) File.Delete(Path.Combine(Application.dataPath, "StreamingAssets", "aa", "StandaloneWindows64", SettlementEffectBundle.SourceFileName));
            if (mode == 1) SettlementEffectBundle.Fail = true;
            if (mode == 2) AssetBundle.RejectRequest = true;
            f.Start(); f.AwaitLoad();
            AssetBundle rejected = null;
            if (mode >= 3)
            {
                if (mode == 4) { rejected = new AssetBundle { Asset = null }; AssetBundle.Pending.assetBundle = rejected; }
                AssetBundle.Pending.Complete(); f.Tick();
            }
            Check(f.Effect.visualEffectAsset == f.Native && f.Log.Warnings.Count == 1, "source/build/load failure leaves native graph: " + mode);
            if (rejected != null) Check(rejected.Unloads == 1, "missing graph bundle unloaded");
        }
    }
    private static void PendingRelease()
    {
        using (Fixture f = new Fixture())
        {
            f.Start(); f.AwaitLoad(); f.Runtime.Release();
            AssetBundle late = new AssetBundle(); AssetBundle.Pending.assetBundle = late; AssetBundle.Pending.Complete();
            Check(late.Unloads == 1 && f.Effect.visualEffectAsset == f.Native, "late native completion unloaded after release");
            f.Runtime.Release(); Check(late.Unloads == 1, "repeated release does not unload late completion twice");
        }
    }
    private static void PreparationRelease()
    {
        using (Fixture f = new Fixture())
        {
            SettlementEffectBundle.Gate = new ManualResetEvent(false); f.Start(); f.Runtime.Release();
            SettlementEffectBundle.Gate.Set();
            Task task = typeof(SettlementBorderRuntime).GetField("_preparation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f.Runtime) as Task;
            Check(task != null && task.Wait(5000), "released preparation finishes without unobserved worker fault");
            f.Tick(); Check(AssetBundle.LoadCalls == 0 && f.Effect.visualEffectAsset == f.Native, "released preparation never starts Unity load");
        }
    }
    private static void StaleResults()
    {
        using (Fixture f = new Fixture())
        {
            SettlementEffectBundle.Gate = new ManualResetEvent(false); f.Start();
            Color next = new Color(.8f, .2f, 1); f.Runtime.Update(true, next, 2);
            Task task = typeof(SettlementBorderRuntime).GetField("_preparation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f.Runtime) as Task;
            SettlementEffectBundle.Gate.Set(); Check(task.Wait(5000), "stale preparation completed");
            f.Runtime.Update(true, next, 2); Check(AssetBundle.LoadCalls == 0, "stale preparation discarded before Unity load");
        }
        using (Fixture f = new Fixture())
        {
            f.Start(); f.AwaitLoad(); Color next = new Color(.8f, .2f, 1); f.Runtime.Update(true, next, 2);
            AssetBundle stale = new AssetBundle(); AssetBundle.Pending.assetBundle = stale; AssetBundle.Pending.Complete(); f.Runtime.Update(true, next, 2);
            Check(stale.Unloads == 1 && f.Effect.visualEffectAsset == f.Native, "stale native completion discarded without application");
        }
    }
    private static void CompletedUnpolledRelease()
    {
        using (Fixture f = new Fixture())
        {
            f.Start(); f.AwaitLoad(); AssetBundle completed = new AssetBundle();
            AssetBundle.Pending.assetBundle = completed; AssetBundle.Pending.Complete(); f.Runtime.Release();
            Check(completed.Unloads == 1 && f.Effect.visualEffectAsset == f.Native, "completed unpolled native request unloaded on release");
            f.Runtime.Release(); Check(completed.Unloads == 1, "completed request release is idempotent");
        }
    }
    private static void NativeGenerationChanges()
    {
        using (Fixture f = new Fixture())
        {
            f.Start(); AssetBundle old = f.Finish();
            VisualEffectAsset reloaded = new VisualEffectAsset { name = SettlementEffectBundle.EffectName };
            f.Effect.visualEffectAsset = reloaded; f.Tick(); f.Observe();
            Check(old.Unloads == 1 && f.Effect.visualEffectAsset == reloaded, "same-name reloaded native graph never receives old clone");
            f.Tick(); AssetBundle fresh = f.Finish();
            Check(f.Effect.visualEffectAsset == fresh.Asset && fresh != old, "same-name native reload creates fresh owned bundle");
            f.Runtime.Release(); Check(f.Effect.visualEffectAsset == reloaded, "reload restoration targets new native instance");
        }
        for (int phase = 0; phase < 2; phase++)
        using (Fixture f = new Fixture())
        {
            if (phase == 0) SettlementEffectBundle.Gate = new ManualResetEvent(false);
            f.Start(); if (phase == 1) f.AwaitLoad();
            Task preparation = typeof(SettlementBorderRuntime).GetField("_preparation", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(f.Runtime) as Task;
            VisualEffectAsset nextNative = new VisualEffectAsset { name = SettlementEffectBundle.EffectName };
            VisualEffect nextEffect = new VisualEffect { visualEffectAsset = nextNative };
            var nextRepeller = new Awaken.TG.Graphics.DayNightSystem.WyrdnightSplineRepeller(nextEffect);
            HarmonyLib.Harmony.Postfix.Invoke(null, new object[] { nextRepeller });
            Check(f.Effect.visualEffectAsset == f.Native && nextEffect.visualEffectAsset == nextNative, "native generation switch preserves both originals: " + phase);
            if (phase == 0)
            {
                SettlementEffectBundle.Gate.Set(); Check(preparation.Wait(5000), "obsolete generation preparation finishes");
                f.Tick(); Check(AssetBundle.LoadCalls == 0, "obsolete native-generation preparation discarded");
            }
            else
            {
                AssetBundle stale = new AssetBundle(); AssetBundle.Pending.assetBundle = stale; AssetBundle.Pending.Complete(); f.Tick();
                Check(stale.Unloads == 1 && nextEffect.visualEffectAsset == nextNative, "obsolete native-generation load discarded");
            }
            AssetBundle current = f.Finish();
            Check(nextEffect.visualEffectAsset == current.Asset && f.Effect.visualEffectAsset == f.Native, "new generation alone receives fresh variant: " + phase);
            f.Runtime.Release(); Check(nextEffect.visualEffectAsset == nextNative, "new generation native restored: " + phase);
        }
    }
    private static void MissingOriginalRetainsOwnedBundle()
    {
        using (Fixture f = new Fixture())
        {
            f.Start(); AssetBundle bundle = f.Finish(); f.Native.Destroyed = true;
            f.Runtime.Release();
            Check(bundle.Unloads == 0 && f.Effect.visualEffectAsset == bundle.Asset, "missing original retains still-referenced owned bundle");
            Check(f.Log.Warnings.Count == 1, "failed restoration emits a diagnostic");
            f.Effect.Destroyed = true; f.Runtime.Release();
            Check(bundle.Unloads == 1, "destroyed renderer permits later owned-bundle cleanup");
        }
    }
}
