using System;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using GrailwrightLightingCompatibility;

public static class StartupGateHarness
{
    public static int Main(string[] args)
    {
        try
        {
            typeof(Paths).GetMethod("SetExecutablePath", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null,
                new object[] { Path.Combine(args[0], "Probe.exe"), Path.Combine(args[0], "BepInEx"), args[1], null });
            LightingCompatibilityPatcher.Finish();
            LightingCompatibilityPatcher.Finish();
            MethodInfo start = typeof(Chainloader).GetMethod("Start", BindingFlags.Public | BindingFlags.Static);
            Patches patches = Harmony.GetPatchInfo(start);
            int count = patches == null ? 0 : patches.Transpilers.Count(patch => patch.owner == "ks.tgfoa.grailwright-lighting-compatibility");
            bool shouldPatch = args[2] == "supported";
            if (count != (shouldPatch ? 1 : 0))
                throw new InvalidOperationException("Unexpected startup patch count " + count + " for " + args[2]);
            Console.WriteLine("PASS: complete Finish gate " + args[2] + "; repeated initialization installs " + count + " loader transpiler(s).");
            return 0;
        }
        catch (Exception error) { Console.WriteLine(error); return 1; }
    }
}
