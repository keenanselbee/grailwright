$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$catalog = Get-Content -LiteralPath (Join-Path $modRoot 'src\HunterCatalog.cs') -Raw
$ambient = Get-Content -LiteralPath (Join-Path $modRoot 'src\AmbientStalkerDirector.cs') -Raw

$tests = @'
namespace EyesInTheDark
{
    public static class LevelSelectionContracts
    {
        private static void Ensure(bool condition, string message)
        {
            if (!condition) throw new Exception(message);
        }

        public static void Run()
        {
            HunterProfile drowner;
            Ensure(HunterCatalogDirector.TryGetProfile("drowner-hos", out drowner), "HoS drowner exists");
            Ensure(drowner.LeaderLevelWeight(12, 24f) == 1f, "Early leadership retains full weight");
            float previous = 1f;
            for (int level = 13; level <= 80; level++)
            {
                float weight = drowner.LeaderLevelWeight(level, 24f);
                Ensure(weight <= previous && weight >= 0.1999f, "Smooth decline preserves occasional weak leaders");
                previous = weight;
            }
            Ensure(Math.Abs(previous - 0.2f) < 0.0001f, "Outgrown leadership reaches twenty percent weight");
            Ensure(drowner.LeaderLevelWeight(80, 11f) == 1f, "Best remaining affordable option is not suppressed");

            HuntRegion[] regions = { HuntRegion.HornsOfTheSouth, HuntRegion.Cuanacht, HuntRegion.Forlorn, HuntRegion.Sarras };
            int[] earlyLevels = { 12, 28, 40, 32 };
            for (int regionIndex = 0; regionIndex < regions.Length; regionIndex++)
            {
                HuntRegion region = regions[regionIndex];
                double earlyHunts = HuntRate(region, earlyLevels[regionIndex], 25f, false);
                double lateHunts = HuntRate(region, 80, 25f, false);
                double earlyWatchers = WatcherRate(region, earlyLevels[regionIndex], 25f, false);
                double lateWatchers = WatcherRate(region, 80, 25f, false);
                Ensure(lateHunts > 0 && lateHunts < earlyHunts * 0.95, region + " weak hunt leaders become less frequent");
                Ensure(lateWatchers > 0 && lateWatchers < earlyWatchers * 0.95, region + " weak watchers become less frequent");
                Console.WriteLine("{0}: weaker hunt leaders {1:P1} -> {2:P1}; watchers {3:P1} -> {4:P1}",
                    region, earlyHunts, lateHunts, earlyWatchers, lateWatchers);
                HuntRate(region, 80, 90f, true);
                WatcherRate(region, 80, 60f, true);
                WatcherRate(region, 80, 60f, false);

                // Vary scarce budgets and elite availability through the actual selector.
                for (int budget = 0; budget <= 50; budget++)
                {
                    var director = new HunterCatalogDirector(13);
                    var context = Context(region, 80, 90f, budget % 2 == 0);
                    context.RemainingBudget = budget;
                    for (int sample = 0; sample < 20; sample++)
                    {
                        var result = director.Select(context);
                        if (!result.Success) continue;
                        Ensure(result.Plan.DangerCost <= budget, "Selection stays within scarce budget");
                        Ensure(result.Plan.Primary.IsUniversal || result.Plan.Primary.Region == region, "Regional identity retained");
                        Ensure(context.AllowEliteEnemies || !result.Plan.Primary.IsElite, "Elite opt-out retained");
                        director.RecordConfirmed(result.Plan);
                    }
                }
            }

            var fallback = Context(HuntRegion.HornsOfTheSouth, 80, 90f, false);
            fallback.RemainingBudget = 9f;
            var cheap = new HunterCatalogDirector(9).Select(fallback);
            Ensure(cheap.Success && cheap.Plan.Primary.Id == "flamegobbler-hos", "Only affordable regional leader survives");
            fallback.RemainingBudget = 8f;
            Ensure(!new HunterCatalogDirector(9).Select(fallback).Success, "No universal budget bypass");

            var promotion = Context(HuntRegion.HornsOfTheSouth, 80, 90f, true);
            promotion.MaximumPackSize = 3;
            promotion.SidecarChance = 1f;
            var adopted = new HunterCatalogDirector(5).SelectWithExistingPrimary(promotion, drowner.TemplateGuid);
            Ensure(adopted.Success && adopted.Plan.Primary == drowner, "Existing weak watcher retains exact identity");
            Ensure(adopted.Plan.Count > 1, "Weak companions remain available");
            promotion.RemainingBudget = 10f;
            Ensure(!new HunterCatalogDirector(5).SelectWithExistingPrimary(promotion, drowner.TemplateGuid).Success,
                "Promotion still obeys budget");

            HunterProfile brute;
            Ensure(HunterCatalogDirector.TryGetProfile("drowner-two-hand-sarras", out brute), "Regional brute exists");
            Ensure(brute.LeaderLevelWeight(38, 36f) == 1f, "Stronger drowner variant has its own later window");
            var early = new HunterCatalogDirector(7).Select(Context(HuntRegion.HornsOfTheSouth, 1, 90f, true));
            Ensure(early.Success && early.Plan.Primary.IsUniversal && early.Plan.Count == 1, "New-character safety unchanged");
        }

        private static HunterSelectionContext Context(HuntRegion region, int level, float threat, bool elites)
        {
            return new HunterSelectionContext { Region = region, PlayerLevel = level, Threat = threat,
                RemainingBudget = 100f, DangerCostMultiplier = 1f, MaximumPackSize = 1,
                SidecarChance = 0f, AllowEliteEnemies = elites };
        }

        private static double HuntRate(HuntRegion region, int level, float threat, bool elites)
        {
            var director = new HunterCatalogDirector(2345);
            int weaker = 0;
            for (int index = 0; index < 10000; index++)
            {
                var result = director.Select(Context(region, level, threat, elites));
                Ensure(result.Success, "Ample-budget hunt pool remains populated");
                var profile = result.Plan.Primary;
                Ensure(profile.MinimumPlayerLevel <= level && (elites || !profile.IsElite), "Hunt safety gates remain enforced");
                if (profile.PreferredThroughLevel > 0) weaker++;
                director.RecordConfirmed(result.Plan);
            }
            return weaker / 10000d;
        }

        private static double WatcherRate(HuntRegion region, int level, float threat, bool elites)
        {
            var director = new AmbientStalkerCatalogDirector(2345);
            int weaker = 0;
            for (int index = 0; index < 10000; index++)
            {
                var result = director.Select(new AmbientStalkerSelectionContext {
                    Region = region, PlayerLevel = level, Threat = threat, AllowHighPressure = elites });
                Ensure(result.Success, "Eligible watcher pool remains populated");
                var profile = result.Profile;
                Ensure(profile.HuntProfile != null, "Every watcher uses reviewed hunter leadership metadata");
                Ensure(profile.MinimumPlayerLevel <= level && (profile.IsUniversal || profile.Region == region), "Watcher regional and level gates retained");
                Ensure(elites || profile.Band == AmbientStalkerBand.Ordinary, "Disabled high-pressure band remains disabled");
                if (profile.HuntProfile.PreferredThroughLevel > 0) weaker++;
                director.RecordConfirmed(profile);
            }
            return weaker / 10000d;
        }
    }
}
'@
Add-Type -TypeDefinition ("#pragma warning disable 0649`n" + $catalog + ($ambient -replace '(?m)^using .+;\r?\n', '') + $tests)
[EyesInTheDark.LevelSelectionContracts]::Run()
Write-Host 'Eyes in the Dark level selection contracts passed.'
