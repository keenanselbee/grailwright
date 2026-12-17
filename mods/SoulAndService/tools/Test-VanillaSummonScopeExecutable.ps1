$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$scope = Get-Content -LiteralPath (Join-Path $modRoot 'src/ServantScopeRuntime.cs') -Raw
$harness = @'
namespace Awaken.TG.Main.Heroes { public class Hero { public static Hero Current; } }
namespace Awaken.TG.Main.AI.SummonsAndAllies {
    public class NpcHeroSummon {
        public object Ally, ParentModel = new object(), Location = new object();
        public bool RecordedRaised;
    }
    public class NpcHeroPetAlly : NpcHeroSummon { }
}
namespace SoulAndService {
    public class SoulAndServicePlugin {
        public static SoulAndServicePlugin Instance;
        public bool KeepVanillaSummonsEffective;
    }
    public static class TransientServantSaveRuntime {
        public static object ExactCopy;
        public static bool IsRaisedCopy(object location) { return object.ReferenceEquals(location, ExactCopy); }
    }
    public static class SoulSalvageRuntime {
        public static bool HasRaisedProvenance(Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon s) { return s.RecordedRaised; }
    }
    public static class ScopeRegression {
        private static void Check(bool value, string message) { if (!value) throw new System.Exception(message); }
        public static void Run() {
            var hero = new Awaken.TG.Main.Heroes.Hero();
            Awaken.TG.Main.Heroes.Hero.Current = hero;
            var plugin = new SoulAndServicePlugin();
            SoulAndServicePlugin.Instance = plugin;
            var ordinary = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon { Ally = hero };
            var raised = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon { Ally = hero, RecordedRaised = true };
            var creating = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon { Ally = hero };
            var pet = new Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroPetAlly { Ally = hero, RecordedRaised = true };
            TransientServantSaveRuntime.ExactCopy = creating.Location;
            Check(ServantScopeRuntime.IsManagedSummon(ordinary), "Default keeps ordinary overhaul");
            Check(!ServantScopeRuntime.IsVanillaSummon(ordinary), "Default not vanilla");
            plugin.KeepVanillaSummonsEffective = true;
            Check(ServantScopeRuntime.IsVanillaSummon(ordinary), "Ordinary native category");
            Check(!ServantScopeRuntime.IsManagedSummon(ordinary), "Ordinary excludes management");
            Check(ServantScopeRuntime.IsManagedSummon(raised), "Recorded/legacy raised category");
            Check(ServantScopeRuntime.IsManagedSummon(creating), "Exact pre-init copy category");
            Check(!ServantScopeRuntime.IsVanillaSummon(creating), "Pre-init copy never charged as ordinary");
            Check(!ServantScopeRuntime.IsManagedSummon(pet) && !ServantScopeRuntime.IsVanillaSummon(pet), "Pets separate");
            ordinary.Ally = new Awaken.TG.Main.Heroes.Hero();
            Check(!ServantScopeRuntime.IsManagedSummon(ordinary) && !ServantScopeRuntime.IsVanillaSummon(ordinary), "Foreign owner separate");
            ordinary.Ally = hero;
            ordinary.ParentModel = null;
            Check(ServantScopeRuntime.IsVanillaSummon(ordinary), "Partial lifecycle does not dereference missing NPC");
            Check(!ServantScopeRuntime.IsManagedSummon(null), "Null identity");
            Awaken.TG.Main.Heroes.Hero.Current = null;
            Check(!ServantScopeRuntime.IsManagedSummon(raised), "No hero is not ownership");
        }
    }
}
'@
Add-Type -TypeDefinition ($scope + [Environment]::NewLine + $harness)
[SoulAndService.ScopeRegression]::Run()

$runtime = Get-Content -LiteralPath (Join-Path $modRoot 'src/SummonRuntime.cs') -Raw
$plugin = Get-Content -LiteralPath (Join-Path $modRoot 'src/SoulAndService.cs') -Raw
$manifest = Get-Content -LiteralPath (Join-Path $modRoot 'mod.json') -Raw | ConvertFrom-Json
foreach ($file in @('src/ServantScopeRuntime.cs', 'src/VanillaSummonCapacityRuntime.cs')) {
    if ($manifest.sourceFiles -notcontains $file) { throw "Missing build source: $file" }
}
if ($plugin -notmatch '(?s)BindConfig\(\);\s*KeepVanillaSummonsEffective = KeepVanillaSummons.Value;' -or
    [regex]::Matches($plugin, 'KeepVanillaSummonsEffective =').Count -ne 1 -or
    !$plugin.Contains('RestorePreservedValue(KeepVanillaSummons,') -or
    !$plugin.Contains('CapturePreservedValue<bool>(profile, "Core", "KeepVanillaSummons")')) {
    throw 'The durable mode must latch after config recovery, once per process.'
}
if ($runtime -notmatch '(?s)AfterSummonInit\(.*?SoulSalvageRuntime.OnSummonInitialized\(__instance\);\s*if \(!ServantScopeRuntime.IsManagedSummon\(__instance\)\)' -or
    $runtime -notmatch '(?s)BeforeGetDestroyOnRest\(NpcHeroSummon __instance, ref bool __result\).*?IsVanillaSummon\(__instance\).*?return true;' -or
    $runtime -notmatch '(?s)UpdateSummoningTalentSupport\(.*?World.All<NpcHeroSummon>\(\).*?SynchronizeSummoningTalentFallbacks') {
    throw 'Ordinary bookkeeping, instance-aware rest, or retained native talent repair is missing.'
}
Write-Output 'Vanilla summon scope executable and lifecycle wiring checks passed.'
