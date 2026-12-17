using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;
using Mono.Cecil;

[assembly: AssemblyVersion("0.1.1.0")]
[assembly: AssemblyFileVersion("0.1.1.0")]

namespace GrailwrightLightingCompatibility
{
    public static class LightingCompatibilityPatcher
    {
        public const string PluginVersion = "0.1.1";
        private const string Owner = "ks.tgfoa.grailwright-lighting-compatibility";
        private const string RuntimeHash = "C7DCC8ECB507AD2422819075F744C2F7D6ED24BE358C1D700A5495A599088FF8";
        private const string RuntimeMvid = "ca6db18f-4cb5-415a-9a90-1e2da66b6973";
        private static readonly ManualLogSource Log = Logger.CreateLogSource("Wessberg Lighting Compatibility Fix");
        private static readonly Dictionary<Assembly, string> Repaired = new Dictionary<Assembly, string>();
        private static readonly Dictionary<string, Assembly> Loaded = new Dictionary<string, Assembly>(StringComparer.OrdinalIgnoreCase);
        private static readonly ParentIdentity[] Parents =
        {
            new ParentIdentity("TGAllLightsCastShadows", "com.wessberg.tgalllightscastshadows", "TGAllLightsCastShadows.ShadowManager", 2,
                "E33E356C19412128C94ED2C7E1F3CE084E4F138C8D096D995EBE54407A71E262"),
            new ParentIdentity("TGContactShadows", "com.wessberg.tgcontactshadows", "TGContactShadows.ContactShadowManager", 2,
                "BD295BA8731502CF1013B4D7A5595362B4BDE61492B0DB7FF072AA5780410809"),
            new ParentIdentity("TGGlobalIllumination", "com.wessberg.tgglobalillumination", "TGGlobalIllumination.GlobalIlluminationManager", 1,
                "474975A8B0968175B92DE4AFC9C1634DE095159FECB32BEF2833303D7BEEC056")
        };
        private static bool initialized;
        private static bool started;
        private static bool startupActive;
        private static string runtimePath;

        // BepInEx calls Finish even with no Managed assembly targets. Plugin assemblies are loaded later by Chainloader.
        public static IEnumerable<string> TargetDLLs { get { return new string[0]; } }
        public static void Patch(AssemblyDefinition assembly) { }

        public static bool IsRepaired(Assembly parent)
        {
            return parent != null && Repaired.ContainsKey(parent);
        }

        public static string GetRepairStatus(Assembly parent)
        {
            string path;
            return parent != null && Repaired.TryGetValue(parent, out path)
                ? "Scene handle repaired before parent initialization; original path: " + path
                : "No early scene-handle repair registered for this assembly.";
        }

        public static void Finish()
        {
            if (initialized)
                return;
            initialized = true;
            var harmony = new Harmony(Owner);
            try
            {
                runtimePath = Path.Combine(Paths.ManagedPath, "UnityEngine.CoreModule.dll");
                using (var runtime = AssemblyDefinition.ReadAssembly(runtimePath))
                {
                    MethodDefinition getter = RuntimeGetter(runtime);
                    if (getter.ReturnType.FullName == "System.Int32")
                    {
                        Log.LogInfo("Scene handles retain the legacy int API; early parent repair is unnecessary.");
                        return;
                    }
                    ValidateRuntime(runtime, File.ReadAllBytes(runtimePath));
                }
                RequireHash(typeof(Chainloader).Assembly.Location, "9FE4A88D4F949FCDB3222A05C1902FEC94F99655501E5EB60408543492CE9884", "BepInEx loader");
                RequireHash(Path.Combine(Paths.BepInExRootPath, "core", "BepInEx.Preloader.dll"), "9AB1376BB0D4CA87B6B63D493D3FFD5F025E94AC401D47243F0E46FD771909BD", "BepInEx preloader");
                RequireHash(typeof(Harmony).Assembly.Location, "1A21CC03424FC82C3DD1346905D16494536B9595AE4162228D99FB7C285C1031", "HarmonyX");
                if (AppDomain.CurrentDomain.GetAssemblies().Any(assembly => Parents.Any(parent => assembly.GetName().Name == parent.Name)))
                    throw new InvalidOperationException("A target parent is already loaded; hot repair is unsupported.");
                MethodInfo start = typeof(Chainloader).GetMethod("Start", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
                if (start == null || start.ReturnType != typeof(void))
                    throw new InvalidOperationException("BepInEx Chainloader.Start signature is unsupported.");
                harmony.Patch(start,
                    prefix: new HarmonyMethod(typeof(LightingCompatibilityPatcher), "BeginStartup"),
                    transpiler: new HarmonyMethod(typeof(LightingCompatibilityPatcher), "RedirectPluginLoad"),
                    finalizer: new HarmonyMethod(typeof(LightingCompatibilityPatcher), "EndStartup"));
                Log.LogInfo("Validated early loader hook ready for the three reviewed lighting parents; no parent has been changed on disk.");
            }
            catch (Exception error)
            {
                harmony.UnpatchSelf();
                Log.LogError("Early lighting repair unavailable; parents remain untouched: " + error.Message);
            }
        }

        private static void BeginStartup()
        {
            startupActive = !started;
            started = true;
        }

        private static void EndStartup()
        {
            startupActive = false;
        }

        internal static IEnumerable<CodeInstruction> RedirectPluginLoad(IEnumerable<CodeInstruction> source)
        {
            var instructions = source.ToList();
            MethodInfo original = typeof(Assembly).GetMethod("LoadFile", new[] { typeof(string) });
            CodeInstruction[] sites = instructions.Where(instruction => instruction.Calls(original)).ToArray();
            if (sites.Length != 1)
                throw new InvalidOperationException("Chainloader.Start must contain exactly one Assembly.LoadFile(string) call.");
            sites[0].operand = typeof(LightingCompatibilityPatcher).GetMethod("LoadParent", BindingFlags.NonPublic | BindingFlags.Static);
            return instructions;
        }

        private static Assembly LoadParent(string path)
        {
            ParentIdentity identity = Parents.SingleOrDefault(parent => string.Equals(Path.GetFileNameWithoutExtension(path), parent.Name, StringComparison.OrdinalIgnoreCase));
            if (!startupActive || identity == null)
                return Assembly.LoadFile(path);
            string canonicalPath = Path.GetFullPath(path);
            Assembly cached;
            if (Loaded.TryGetValue(canonicalPath, out cached))
                return cached;
            byte[] original = File.ReadAllBytes(canonicalPath);
            using (var parent = AssemblyDefinition.ReadAssembly(new MemoryStream(original)))
            {
                if (parent.Name.Name != identity.Name || !HasPluginIdentity(parent, identity.Guid))
                    throw new InvalidOperationException(identity.Name + ": plugin or assembly identity differs; no repair attempted.");
                if (AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == identity.Name))
                    throw new InvalidOperationException(identity.Name + ": assembly is already loaded; refusing a second load or hot repair.");
                if (SceneHandleRewriter.CountLegacyHandles(parent) == 0)
                {
                    Log.LogInfo(identity.Name + ": obsolete scene getter absent; original parent loaded without a repair. Feature compatibility requires its own checks.");
                    cached = Assembly.LoadFile(canonicalPath);
                }
                else
                {
                    if (Hash(original) != identity.Hash)
                        throw new InvalidOperationException(identity.Name + ": obsolete getter exists in an unreviewed binary; parent was not modified.");
                    Assembly loadedRuntime = AppDomain.CurrentDomain.GetAssemblies().SingleOrDefault(assembly => assembly.GetName().Name == "UnityEngine.CoreModule");
                    if (loadedRuntime == null || loadedRuntime.ManifestModule.ModuleVersionId.ToString() != RuntimeMvid)
                        throw new InvalidOperationException("Loaded Unity runtime differs from the reviewed runtime; no parent repair attempted.");
                    byte[] runtimeBytes = File.ReadAllBytes(runtimePath);
                    using (var runtime = AssemblyDefinition.ReadAssembly(new MemoryStream(runtimeBytes)))
                    {
                        ValidateRuntime(runtime, runtimeBytes);
                        SceneHandleRewriter.Rewrite(parent, identity.Manager, identity.UpdateCount,
                            RuntimeGetter(runtime), RuntimeConversion(runtime), canonicalPath);
                    }
                    using (var output = new MemoryStream())
                    {
                        parent.Write(output);
                        cached = Assembly.Load(output.ToArray());
                    }
                    Repaired.Add(cached, canonicalPath);
                    Log.LogInfo(identity.Name + ": repaired reviewed scene getter sites before Awake; original JSON directory preserved. SHA256=" + identity.Hash);
                }
                Loaded.Add(canonicalPath, cached);
                return cached;
            }
        }

        private static bool HasPluginIdentity(AssemblyDefinition parent, string guid)
        {
            return SceneHandleRewriter.AllTypes(parent.MainModule).SelectMany(type => type.CustomAttributes)
                .Count(attribute => attribute.AttributeType.FullName == "BepInEx.BepInPlugin" && attribute.ConstructorArguments.Count == 3 &&
                    object.Equals(attribute.ConstructorArguments[0].Value, guid)) == 1;
        }

        private static MethodDefinition RuntimeGetter(AssemblyDefinition runtime)
        {
            return runtime.MainModule.GetType("UnityEngine.SceneManagement.Scene").Methods.Single(method =>
                method.Name == "get_handle" && !method.IsStatic && method.Parameters.Count == 0);
        }

        private static MethodDefinition RuntimeConversion(AssemblyDefinition runtime)
        {
            return runtime.MainModule.GetType("UnityEngine.SceneManagement.SceneHandle").Methods.Single(method =>
                method.Name == "op_Implicit" && method.IsStatic && method.ReturnType.FullName == "System.Int32" &&
                method.Parameters.Count == 1 && method.Parameters[0].ParameterType.FullName == "UnityEngine.SceneManagement.SceneHandle");
        }

        private static void ValidateRuntime(AssemblyDefinition runtime, byte[] bytes)
        {
            if (Hash(bytes) != RuntimeHash || runtime.MainModule.Mvid.ToString() != RuntimeMvid ||
                RuntimeGetter(runtime).ReturnType.FullName != "UnityEngine.SceneManagement.SceneHandle")
                throw new InvalidOperationException("Unity SceneHandle runtime has not been reviewed; no truncating or guessed conversion is allowed.");
            RuntimeConversion(runtime);
        }

        private static void RequireHash(string path, string expected, string description)
        {
            if (Hash(File.ReadAllBytes(path)) != expected)
                throw new InvalidOperationException(description + " binary differs from the reviewed loader.");
        }

        private static string Hash(byte[] bytes)
        {
            using (SHA256 hash = SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-", string.Empty);
        }

        private sealed class ParentIdentity
        {
            internal readonly string Name;
            internal readonly string Guid;
            internal readonly string Manager;
            internal readonly int UpdateCount;
            internal readonly string Hash;

            internal ParentIdentity(string name, string guid, string manager, int updateCount, string hash)
            {
                Name = name;
                Guid = guid;
                Manager = manager;
                UpdateCount = updateCount;
                Hash = hash;
            }
        }
    }
}
