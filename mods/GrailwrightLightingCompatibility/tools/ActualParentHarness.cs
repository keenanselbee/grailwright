using System;
using System.IO;
using System.Linq;
using System.Reflection;
using GrailwrightLightingCompatibility;
using Grailwright.Shared;

public static class ActualParentHarness
{
    public static int Main(string[] args)
    {
        try
        {
            string managed = args[0];
            string plugins = args[1];
            Assembly.LoadFile(Path.Combine(managed, "UnityEngine.CoreModule.dll"));
            Type patcher = typeof(LightingCompatibilityPatcher);
            patcher.GetField("runtimePath", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, Path.Combine(managed, "UnityEngine.CoreModule.dll"));
            patcher.GetField("startupActive", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, true);
            MethodInfo load = patcher.GetMethod("LoadParent", BindingFlags.NonPublic | BindingFlags.Static);
            string[] names = { "TGAllLightsCastShadows", "TGContactShadows", "TGGlobalIllumination" };
            string[] managers = { "TGAllLightsCastShadows.ShadowManager", "TGContactShadows.ContactShadowManager", "TGGlobalIllumination.GlobalIlluminationManager" };
            bool originalOnly = args.Length > 2 && args[2] == "original";
            for (int index = 0; index < names.Length; index++)
            {
                string path = Path.Combine(plugins, names[index], names[index] + ".dll");
                byte[] before = File.ReadAllBytes(path);
                if (originalOnly)
                {
                    bool rejected = false;
                    try { LightingParentBinding.ValidateSceneMethods(Assembly.LoadFile(path).GetType(managers[index], true), message => { }); }
                    catch (InvalidOperationException) { rejected = true; }
                    if (!rejected)
                        throw new InvalidOperationException("Original broken parent was not rejected before hooks: " + names[index]);
                    Console.WriteLine("PASS: shared addon preflight rejected original " + names[index] + " before any addon hooks.");
                    continue;
                }
                var parent = (Assembly)load.Invoke(null, new object[] { path });
                if (!LightingCompatibilityPatcher.IsRepaired(parent) || !object.ReferenceEquals(parent, load.Invoke(null, new object[] { path })))
                    throw new InvalidOperationException("Repair status or duplicate-load cache failed for " + names[index]);
                Type manager = parent.GetType(managers[index], true);
                LightingParentBinding.ValidateSceneMethods(manager, message => Console.WriteLine("VALIDATED: " + message));
                foreach (string methodName in new[] { "Awake", "Update" })
                {
                    MethodInfo method = manager.GetMethod(methodName);
                    if (method.MethodHandle.GetFunctionPointer() == IntPtr.Zero)
                        throw new InvalidOperationException("JIT compilation failed: " + method);
                }
                if (!before.SequenceEqual(File.ReadAllBytes(path)))
                    throw new InvalidOperationException("Original parent changed.");
                Console.WriteLine("PASS: " + names[index] + " repaired all getters, Awake/Update JIT-compiled, duplicate load reused, original bytes unchanged.");
            }
            return 0;
        }
        catch (Exception error) { Console.WriteLine(error); return 1; }
    }
}
