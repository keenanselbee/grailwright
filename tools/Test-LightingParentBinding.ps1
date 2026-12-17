$ErrorActionPreference = 'Stop'
$source = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'shared\LightingParentBinding.cs') -Raw
$harness = @'
namespace BepInEx
{
    public class PluginInfo { public object Instance; }
}
namespace BepInEx.Bootstrap
{
    public static class Chainloader
    {
        public static readonly System.Collections.Generic.Dictionary<string, BepInEx.PluginInfo> PluginInfos = new System.Collections.Generic.Dictionary<string, BepInEx.PluginInfo>();
    }
}
public class BindingValidManager
{
    public void Awake() { System.GC.KeepAlive("startup"); }
    public void Update()
    {
        switch (System.Environment.TickCount % 5)
        {
            case 0: System.GC.KeepAlive(1L); break;
            case 1: System.GC.KeepAlive(2.3); break;
            case 2: System.GC.KeepAlive("two"); break;
            case 3: System.GC.KeepAlive(typeof(string)); break;
            default: System.GC.KeepAlive(null); break;
        }
    }
}
public class BindingWrongUpdate { public int Update() { return 0; } }
public class BindingStaticUpdate { public static void Update() { } }
public static class LightingBindingHarness
{
    public static void Run()
    {
        var owner = new BepInEx.PluginInfo { Instance = new BindingValidManager() };
        BepInEx.Bootstrap.Chainloader.PluginInfos.Add("parent", owner);
        if (Grailwright.Shared.LightingParentBinding.ResolveType("parent", "BindingValidManager") != typeof(BindingValidManager)) throw new System.Exception("wrong assembly binding");
        Reject(() => Grailwright.Shared.LightingParentBinding.ResolveType("absent", "BindingValidManager"));
        Reject(() => Grailwright.Shared.LightingParentBinding.ResolveType("parent", "NotInParent"));
        Reject(() => Grailwright.Shared.LightingParentBinding.RequireManagerUpdate(typeof(BindingWrongUpdate)));
        Reject(() => Grailwright.Shared.LightingParentBinding.RequireManagerUpdate(typeof(BindingStaticUpdate)));
        Grailwright.Shared.LightingParentBinding.RequireManagerUpdate(typeof(BindingValidManager));
        int reports = 0;
        Grailwright.Shared.LightingParentBinding.ValidateSceneMethods(typeof(BindingValidManager), message => reports++);
        if (reports != 1) throw new System.Exception("missing admission report");
        Reject(() => Grailwright.Shared.LightingParentBinding.ValidateSceneMethods(typeof(BindingWrongUpdate), message => {}));
    }
    private static void Reject(System.Action action)
    {
        try { action(); } catch (System.InvalidOperationException) { return; }
        catch (System.TypeLoadException) { return; }
        catch (System.MissingMethodException) { return; }
        throw new System.Exception("unsupported contract admitted");
    }
}
'@
Add-Type -TypeDefinition ($source + $harness)
[LightingBindingHarness]::Run()
Write-Host 'Lighting parent binding: registry isolation, exact update signatures, and startup IL admission passed.'
