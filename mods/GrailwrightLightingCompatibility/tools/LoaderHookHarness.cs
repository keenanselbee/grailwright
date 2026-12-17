using System;
using System.Linq;
using System.Reflection;
using System.IO;
using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using GrailwrightLightingCompatibility;

public static class LoaderHookHarness
{
    public static int Main(string[] args)
    {
        typeof(Paths).GetMethod("SetExecutablePath", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null,
            new object[] { Path.Combine(args[0], "Probe.exe"), Path.Combine(args[0], "BepInEx"), args[1], null });
        var harmony = new Harmony("ks.tgfoa.lighting-compatibility-loader-test");
        MethodInfo target = typeof(Chainloader).GetMethod("Start", BindingFlags.Public | BindingFlags.Static);
        try
        {
            MethodInfo redirect = typeof(LightingCompatibilityPatcher).GetMethod("RedirectPluginLoad", BindingFlags.NonPublic | BindingFlags.Static);
            MethodInfo loadFile = typeof(Assembly).GetMethod("LoadFile", new[] { typeof(string) });
            foreach (int count in new[] { 0, 2 })
            {
                var instructions = new List<CodeInstruction>();
                for (int index = 0; index < count; index++) instructions.Add(new CodeInstruction(OpCodes.Call, loadFile));
                bool rejected = false;
                try { redirect.Invoke(null, new object[] { instructions }); }
                catch (TargetInvocationException error) { rejected = error.InnerException is InvalidOperationException; }
                if (!rejected || instructions.Any(instruction => !object.Equals(instruction.operand, loadFile)))
                    throw new InvalidOperationException("Invalid loader call counts must reject without mutation.");
            }
            harmony.Patch(target, transpiler: new HarmonyMethod(typeof(LightingCompatibilityPatcher), "RedirectPluginLoad"));
            if (!Harmony.GetPatchInfo(target).Owners.Contains(harmony.Id))
                throw new InvalidOperationException("Installed Chainloader.Start was not patched.");
            Console.WriteLine("PASS: zero/duplicate loader sites rejected atomically; installed Chainloader.Start compiled with production load redirection; no loader/game execution.");
            return 0;
        }
        catch (Exception error) { Console.WriteLine(error); return 1; }
        finally { harmony.UnpatchSelf(); }
    }
}
