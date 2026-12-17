using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using GloriousUI;
using HarmonyLib;

internal sealed class Option
{
    internal int NativeIndex;
    internal string Icon;
    internal string Layout;
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal void Refresh() { Parent.ApplyWheelIcons(this); Parent.RestoreSlotLocals(this); }
}
internal static class Parent
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void ApplyWheelIcons(Option option) { if (option != null) option.Icon = "native" + option.NativeIndex; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void RestoreSlotLocals(Option option) { if (option != null) option.Layout = "native"; }
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void IndependentRefresh(Option option)
    {
        RestoreSlotLocals(option);
        option.Refresh();
        ApplyWheelIcons(option);
    }
}
internal static class ChangedParent
{
    internal static int ApplyWheelIcons(Option option) { return 0; }
    internal static void RestoreSlotLocals(Option option) { }
}
internal static class PartialParent
{
    internal static void ApplyWheelIcons(Option option) { }
}
internal static class AmbiguousParent
{
    internal static void ApplyWheelIcons(Option option) { }
    internal static void ApplyWheelIcons<T>(Option option) { }
    internal static void RestoreSlotLocals(Option option) { }
}
internal static class Program
{
    private static readonly HashSet<object> Owned = new HashSet<object>();
    private static bool enabled = true;
    private static int checks;
    private static int foreignCalls;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }
    private static bool GloriousPrefix(Option __instance)
    {
        if (!enabled || !Owned.Contains(__instance)) return true;
        __instance.Icon = "virtual"; __instance.Layout = "virtual";
        return false;
    }
    private static void ParentPostfix(Option __instance)
    {
        Parent.RestoreSlotLocals(__instance); Parent.ApplyWheelIcons(__instance);
    }
    private static void ForeignPrefix() { foreignCalls++; }
    private static MethodInfo Method(Type type, string name) => AccessTools.Method(type, name);

    public static int Main()
    {
        var warnings = new List<string>();
        Check(BetterUiWheelCompatibility.TryInstall(() => null, typeof(Option), x => false, warnings.Add) == null
            && warnings.Count == 0, "absent parent is quiet");
        Check(BetterUiWheelCompatibility.TryInstall(() => throw new TypeLoadException("parent dependency"), typeof(Option), x => false, warnings.Add) == null
            && warnings.Count == 1, "parent discovery failure is optional");
        Check(BetterUiWheelCompatibility.TryInstall(() => typeof(Parent), typeof(Option), null, warnings.Add) == null
            && warnings.Count == 2, "construction failure is optional");
        using (var guard = new BetterUiWheelCompatibility(x => enabled && Owned.Contains(x), warnings.Add))
        {
            Check(!guard.Install(typeof(ChangedParent), typeof(Option)), "changed return rejected");
            Check(!guard.Install(typeof(PartialParent), typeof(Option)), "partial contract rejected");
            Check(!guard.Install(typeof(AmbiguousParent), typeof(Option)), "ambiguous contract rejected without throwing");
            Check(!guard.Install(null, typeof(Option)), "missing parent rejected");
            Check(Harmony.GetPatchInfo(Method(typeof(PartialParent), "ApplyWheelIcons")) == null, "no partial patch");
            Check(guard.Install(typeof(Parent), typeof(Option)), "supported contract installed");
            Check(guard.Install(typeof(Parent), typeof(Option)), "repeat install idempotent");
            using (var duplicate = new BetterUiWheelCompatibility(x => false, warnings.Add))
            {
                Check(!duplicate.Install(typeof(Parent), typeof(Option)), "duplicate owner rejected without removing original guard");
            }
            var virtualOption = new Option { NativeIndex = 1, Icon = "virtual", Layout = "virtual" };
            var nativeOption = new Option { NativeIndex = 1 };
            Owned.Add(virtualOption);
            Parent.ApplyWheelIcons(virtualOption); Parent.RestoreSlotLocals(virtualOption);
            Check(virtualOption.Icon == "virtual" && virtualOption.Layout == "virtual", "owned writers skipped");
            Parent.IndependentRefresh(nativeOption);
            Check(nativeOption.Icon == "native1" && nativeOption.Layout == "native", "same index unowned remains native");

            var wheel = new Harmony("test.wheel");
            foreach (int priority in new[] { Priority.First, Priority.Last })
            {
                wheel.Patch(Method(typeof(Option), "Refresh"),
                    prefix: new HarmonyMethod(Method(typeof(Program), "GloriousPrefix")) { priority = priority },
                    postfix: new HarmonyMethod(Method(typeof(Program), "ParentPostfix")));
                virtualOption.Icon = "stale"; virtualOption.Layout = "stale";
                Parent.IndependentRefresh(virtualOption);
                Check(virtualOption.Icon == "virtual" && virtualOption.Layout == "virtual", "both entry points protected at priority " + priority);
                wheel.UnpatchSelf();
            }
            enabled = false;
            Parent.IndependentRefresh(virtualOption);
            Check(virtualOption.Icon == "native1", "disabled ownership releases native");
            enabled = true;
            Owned.Remove(virtualOption);
            Parent.ApplyWheelIcons(virtualOption);
            Check(virtualOption.Icon == "native1", "removed proxy releases native");
            var rebuilt = new Option { NativeIndex = 1, Icon = "rebuilt" };
            Owned.Add(rebuilt); Parent.ApplyWheelIcons(rebuilt);
            Check(rebuilt.Icon == "rebuilt", "rebuilt identity owns independently");
            Parent.ApplyWheelIcons(null);
            var foreign = new Harmony("test.foreign");
            foreign.Patch(Method(typeof(Parent), "ApplyWheelIcons"), prefix: new HarmonyMethod(Method(typeof(Program), "ForeignPrefix")));
            guard.Dispose();
            Parent.ApplyWheelIcons(rebuilt);
            Check(rebuilt.Icon == "native1" && foreignCalls == 1, "dispose restores native and preserves foreign patch");
            foreign.UnpatchSelf();
        }
        using (var failure = new BetterUiWheelCompatibility(x => throw new InvalidOperationException("probe"), warnings.Add))
        {
            failure.Install(typeof(Parent), typeof(Option));
            int before = warnings.Count;
            var option = new Option();
            Parent.ApplyWheelIcons(option); Parent.ApplyWheelIcons(option);
            Check(option.Icon == "native0" && warnings.Count == before + 1, "ownership exception allows native and logs once");
        }
        Console.WriteLine("Better UI wheel executable checks passed: " + checks);
        return 0;
    }
}
