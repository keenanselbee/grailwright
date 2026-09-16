$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$pacingSource = Get-Content -LiteralPath (Join-Path $modRoot "src\PacingState.cs") -Raw
$huntSource = Get-Content -LiteralPath (Join-Path $modRoot "src\HuntDirector.cs") -Raw
$catalogSource = Get-Content -LiteralPath (Join-Path $modRoot "src\HunterCatalog.cs") -Raw
$threatSource = Get-Content -LiteralPath (Join-Path $modRoot "src\ThreatState.cs") -Raw
$worldTimescaleSource = Get-Content -LiteralPath (Join-Path $modRoot "src\WorldTimescale.cs") -Raw
$pluginSource = Get-Content -LiteralPath (Join-Path $modRoot "src\EyesInTheDark.cs") -Raw

foreach ($required in @(
    'private const int ConfigSchemaVersion = 26;',
    'private const float DefaultBaseNightMinutes = 6f;',
    'private const float DefaultMaximumThreatNightMinutes = 12f;',
    'private const float DefaultPassiveThreatPerNight = 20.0f;',
    'private const float DefaultCombatThreatPerWindow = 2.0f;',
    'private const float DefaultCombatResponseSeconds = 1.5f;',
    'private const float DefaultBaseDangerBudget = 52.0f;',
    'private const float DefaultLongNightBonusScale = 0.35f;',
    'private const float DefaultMaximumLongNightBonus = 0.75f;',
    'private const float DefaultBaseHazardPerMinute = 0.07f;',
    'private const float DefaultThreatHazardPerMinute = 0.60f;',
    'private const float DefaultNightProgressHazardPerMinute = 0.14f;',
    'private const float DefaultMinimumHazardTarget = 0.85f;',
    'private const float DefaultMaximumHazardTarget = 1.15f;',
    'private const float DefaultWarningSeconds = 6.0f;',
    'private const int DefaultMaximumPackSize = 2;',
    'private const float DefaultSidecarChance = 0.75f;',
    'private const float DefaultKillThreatRelief = 35.0f;',
    'private const float DefaultKillRecoverySeconds = 90.0f;',
    'private const float DefaultEscapeRecoverySeconds = 180.0f;',
    'private const float DefaultFailedPlacementRecoverySeconds = 30.0f;',
    'context.WorldDurationMultiplier,',
    'maximumConfiguredNightMultiplier')) {
    if (!$pluginSource.Contains($required)) {
        throw "Encounter pacing default or maximum-night budget basis is missing: $required"
    }
}

# Keep the executable fixture on the production policy class while leaving the
# game-bound controller out of this isolated contracts process.
$worldPolicySource = ($worldTimescaleSource -split '(?m)^    internal sealed class WorldTimescaleController', 2)[0] + [Environment]::NewLine + '}'

$tests = @'
namespace EyesInTheDark
{
    public static class EncounterPacingContractHarness
    {
        private const int SeedsPerRegion = 32;
        private const float VanillaCycleMinutes = 20f;
        private const float BaseNightMinutes = 6f;
        private const float MaximumThreatNightMinutes = 12f;
        private const float FightDurationSeconds = 25f;
        private const float CombatWindowThreat = 2f;

        private sealed class Metrics
        {
            public int Nights;
            public int ZeroHuntNights;
            public int MinimumHunts = int.MaxValue;
            public int MaximumHunts;
            public int Hunts;
            public int RegionalPrimaries;
            public int TotalPrimaries;
            public int Groups;
            public float PeakThreatSum;
            public float MaximumPeakThreat;
            public float DurationSum;
            public float MinimumDuration = float.MaxValue;
            public float MaximumDuration;
            public float SpentBudgetSum;
            public int EncounterIntervalCount;
            public float EncounterIntervalSum;
            public readonly HashSet<string> Primaries = new HashSet<string>();

            public void RecordNight(
                int hunts,
                float peakThreat,
                float durationSeconds,
                float spentBudget,
                int encounterIntervalCount,
                float encounterIntervalSum)
            {
                Nights++;
                Hunts += hunts;
                MinimumHunts = Math.Min(MinimumHunts, hunts);
                MaximumHunts = Math.Max(MaximumHunts, hunts);
                if (hunts == 0) { ZeroHuntNights++; }
                PeakThreatSum += peakThreat;
                MaximumPeakThreat = Math.Max(MaximumPeakThreat, peakThreat);
                DurationSum += durationSeconds;
                MinimumDuration = Math.Min(MinimumDuration, durationSeconds);
                MaximumDuration = Math.Max(MaximumDuration, durationSeconds);
                SpentBudgetSum += spentBudget;
                EncounterIntervalCount += encounterIntervalCount;
                EncounterIntervalSum += encounterIntervalSum;
            }
        }

        private sealed class Scenario
        {
            public readonly string Name;
            public readonly int CombatActivityIntervalSeconds;
            public readonly int ProjectileActivityIntervalSeconds;
            public readonly int TrueCombatIntervalSeconds;
            public readonly bool RequiresHighThreat;

            public Scenario(
                string name,
                int combatActivityIntervalSeconds,
                int projectileActivityIntervalSeconds,
                int trueCombatIntervalSeconds,
                bool requiresHighThreat = false)
            {
                Name = name;
                CombatActivityIntervalSeconds = combatActivityIntervalSeconds;
                ProjectileActivityIntervalSeconds = projectileActivityIntervalSeconds;
                TrueCombatIntervalSeconds = trueCombatIntervalSeconds;
                RequiresHighThreat = requiresHighThreat;
            }
        }

        public static void Run()
        {
            AssertFallbackAndResidualBudgetPolicy();
            AssertRegionalSelectionAndRepetition();
            AssertThreatSensitiveGroupFrequency();
            AssertOrdinaryCombatWarningContract();
            AssertPassiveHandoffContract();

            Scenario[] scenarios =
            {
                new Scenario("quiet", 0, 0, 0),
                new Scenario("active-combat", 45, 0, 45),
                new Scenario("frequent-combat", 18, 0, 18),
                new Scenario("high-activity", 0, 3, 120, true)
            };
            for (int index = 0; index < scenarios.Length; index++)
            {
                Metrics metrics = RunSeededNights(scenarios[index], 10000);
                PrintMetrics(scenarios[index].Name, metrics);
                Ensure(metrics.Nights == SeedsPerRegion * 4,
                    "Each Watchful scenario covers 32 seeds in four regions");
                Ensure(metrics.TotalPrimaries > 0,
                    "Each Watchful scenario retains at least one curated hunt");
                Ensure(metrics.RegionalPrimaries > 0,
                    "Each Watchful scenario retains regional candidates");
                Ensure(metrics.Groups > 0,
                    "Actual 0.75 sidecar chance produces small groups");
                if (scenarios[index].RequiresHighThreat)
                {
                    Ensure(metrics.MaximumPeakThreat >= 99f
                            && metrics.PeakThreatSum / metrics.Nights >= 75f,
                        "High-activity Watchful fixture exercises actual 75..100 threat");
                }
            }

            Console.WriteLine(
                "EITD model assumptions: one-second exposed active ticks; "
                + "ThreatState receives already-accepted 2-point combat windows "
                + "every 45s (active-combat) or 18s (frequent-combat); high-activity "
                + "uses accepted projectile/spell windows every 3s independently of "
                + "HeroInUnrelatedCombat plus a two-second ordinary-combat flag every 120s. "
                + "Official hunts last 25s, "
                + "end in a kill, apply 35 relief, then use the 90s recovery. "
                + "The 6..12 minute clock follows current ThreatState value, while "
                + "the initial budget uses the production configured-maximum-night "
                + "multiplier. This is an executable source model, not native-game evidence.");
        }

        private static void AssertFallbackAndResidualBudgetPolicy()
        {
            HunterCatalogDirector catalog = new HunterCatalogDirector(71);
            HunterSelectionContext residual = Context(HuntRegion.HornsOfTheSouth, 30, 55f, 8f, 2, 0.75f);
            Near(catalog.MinimumEligibleDangerCost(residual), 9f,
                "Regional minimum ignores affordable universal residual fallback");
            Ensure(!catalog.Select(residual).Success,
                "Residual budget does not buy a repeated universal fallback");

            HunterSelectionContext early = Context(HuntRegion.HornsOfTheSouth, 1, 20f, 8f, 1, 0f);
            HunterSelectionResult fallback = catalog.Select(early);
            Ensure(fallback.Success && fallback.Plan.Primary.Family == HunterFamily.Wyrdspirit,
                "Genuine level-one fallback remains available");
        }

        private static void AssertRegionalSelectionAndRepetition()
        {
            HunterCatalogDirector catalog = new HunterCatalogDirector(73);
            HunterSelectionContext context = Context(HuntRegion.Cuanacht, 30, 60f, 100f, 2, 0.75f);
            string previous = string.Empty;
            int regional = 0;
            int universal = 0;
            int regionalSidecars = 0;
            int universalSidecars = 0;
            for (int sample = 0; sample < 240; sample++)
            {
                HunterSelectionResult selected = catalog.Select(context);
                Ensure(selected.Success, "Seeded regional selection");
                HunterProfile primary = selected.Plan.Primary;
                Ensure(primary.Id != previous,
                    "No immediate primary repeat when regional alternatives exist");
                if (primary.IsUniversal) { universal++; } else { regional++; }
                for (int member = 1; member < selected.Plan.Members.Count; member++)
                {
                    if (selected.Plan.Members[member].IsUniversal) { universalSidecars++; }
                    else { regionalSidecars++; }
                }
                previous = primary.Id;
                catalog.RecordConfirmed(selected.Plan);
            }
            Ensure(regional > universal * 4,
                "Regional profiles lead the seeded regional sequence");
            Ensure(regionalSidecars > 0 && regionalSidecars > universalSidecars * 4,
                "Regional sidecars are preferred when available");
        }

        private static void AssertThreatSensitiveGroupFrequency()
        {
            int lowGroups = CountGroups(0f);
            int highGroups = CountGroups(100f);
            Ensure(lowGroups > 40, "Low-threat deliberate group chance remains observable");
            Ensure(highGroups > lowGroups + 100,
                "High threat materially increases small-group frequency");
            Console.WriteLine("EITD group model: low=" + lowGroups
                + "/300, high=" + highGroups + "/300; sidecarChance=0.75.");
        }

        private static int CountGroups(float threat)
        {
            int groups = 0;
            for (int seed = 0; seed < 300; seed++)
            {
                HunterCatalogDirector catalog = new HunterCatalogDirector(1000 + seed);
                HunterSelectionResult selected = catalog.Select(Context(
                    HuntRegion.HornsOfTheSouth, 30, threat, 100f, 2, 0.75f));
                Ensure(selected.Success, "Group-frequency selection");
                if (selected.Plan.Count > 1) { groups++; }
            }
            return groups;
        }

        private static void AssertOrdinaryCombatWarningContract()
        {
            HuntTuning tuning = WatchfulTuning(1f);
            tuning.BaseHazardPerMinute = 60f;
            tuning.ThreatHazardPerMinute = 0f;
            tuning.NightProgressHazardPerMinute = 0f;
            HuntDirector director = new HuntDirector(9101);
            HuntFrame frame = BaseFrame(100f, false, false);
            HuntDirective first = director.Tick(frame, tuning);
            Ensure(first.Kind == HuntDirectiveKind.WarningCommitted,
                "Ordinary-combat fixture first earns a warning");
            float preservedPressure = director.HazardPressure;
            frame.HeroInUnrelatedCombat = true;
            HuntDirective cancelled = director.Tick(frame, tuning);
            Ensure(cancelled.Kind == HuntDirectiveKind.WarningCancelled
                    && director.HazardPressure >= preservedPressure - 0.001f,
                "Combat cancellation retains earned pressure");
            frame.HeroInUnrelatedCombat = false;
            for (int second = 0; second < 7; second++) { director.Tick(frame, tuning); }
            HuntDirective warning = director.Tick(frame, tuning);
            Ensure(warning.Kind == HuntDirectiveKind.WarningCommitted,
                "Post-combat grace replays a fresh full warning");
            for (int second = 0; second < 5; second++)
            {
                Ensure(director.Tick(frame, tuning).Kind != HuntDirectiveKind.RequestPlacement,
                    "Fresh warning retains its full configured duration");
            }
            Ensure(director.Tick(frame, tuning).Kind == HuntDirectiveKind.RequestPlacement,
                "Fresh warning requests placement after six active seconds");
        }

        private static void AssertPassiveHandoffContract()
        {
            HuntTuning tuning = WatchfulTuning(1f);
            tuning.BaseHazardPerMinute = 60f;
            tuning.ThreatHazardPerMinute = 0f;
            tuning.NightProgressHazardPerMinute = 0f;
            HuntDirector director = new HuntDirector(9102);
            HuntFrame held = BaseFrame(100f, true, true);
            for (int second = 0; second < 4; second++)
            {
                Ensure(director.Tick(held, tuning).Kind != HuntDirectiveKind.WarningCommitted,
                    "Passive watcher may accumulate pressure without placing");
            }
            Ensure(director.WantsEncounterLane && director.State == DirectorState.Roaming,
                "Passive watcher exposes a pending handoff while holding the lane");
            HuntFrame released = BaseFrame(100f, false, false);
            Ensure(director.Tick(released, tuning).Kind == HuntDirectiveKind.WarningCommitted,
                "Released passive lane begins a fresh warning");
            for (int second = 0; second < 5; second++)
            {
                Ensure(director.Tick(released, tuning).Kind != HuntDirectiveKind.RequestPlacement,
                    "Released lane does not skip the warning");
            }
            Ensure(director.Tick(released, tuning).Kind == HuntDirectiveKind.RequestPlacement,
                "Released lane requests placement after its fresh warning");
        }

        private static Metrics RunSeededNights(Scenario scenario, int seedBase)
        {
            Metrics metrics = new Metrics();
            HuntRegion[] regions =
            {
                HuntRegion.HornsOfTheSouth, HuntRegion.Cuanacht,
                HuntRegion.Forlorn, HuntRegion.Sarras
            };
            int[] levels = { 4, 20, 30, 30 };
            for (int regionIndex = 0; regionIndex < regions.Length; regionIndex++)
            {
                for (int offset = 0; offset < SeedsPerRegion; offset++)
                {
                    RunNight(scenario, regions[regionIndex], levels[regionIndex],
                        seedBase + regionIndex * 100 + offset, metrics);
                }
            }
            return metrics;
        }

        private static void RunNight(Scenario scenario, HuntRegion region, int playerLevel, int seed, Metrics metrics)
        {
            ThreatState threat = new ThreatState();
            ThreatTuning threatTuning = new ThreatTuning
            {
                PassiveThreatPerNight = 20f, ProtectedDecayPerMinute = 0f,
                InteriorDecayPerMinute = 0f, LoadReconstructionAtDawn = 8f,
                GraceSeconds = 15f
            };
            // Establish the actual ThreatState at progress zero to take its normal load/grace path.
            threat.Advance(new ThreatFrame
            {
                IsKnownDaylight = false, IsValidWyrdNight = true,
                IsOutdoor = true, IsProtected = false,
                CanAdvanceActiveTime = false, NightProgress = 0f, ActiveSeconds = 0f
            }, threatTuning);

            float maximumNightMultiplier = WorldTimescalePolicy.PhaseDurationMultiplier(
                VanillaCycleMinutes, WorldTimescalePolicy.DynamicNightMinutes(
                    BaseNightMinutes, MaximumThreatNightMinutes, 100f), true);
            NightPacingState pacing = new NightPacingState();
            NightBudgetSnapshot budget = pacing.BeginNight(Math.Max(1f, maximumNightMultiplier),
                new PacingTuning
                {
                    BaseDangerBudget = 52f, LongNightBonusScale = 0.35f,
                    MaximumLongNightBonus = 0.75f
                });
            Ensure(budget.InitialBudget > 52f,
                "Configured maximum-night multiplier grants the long-night budget bonus");

            HuntDirector director = new HuntDirector(seed);
            HunterCatalogDirector catalog = new HunterCatalogDirector(seed + 50000);
            HuntTuning tuning = WatchfulTuning(1f);
            float progress = 0f;
            int hunts = 0;
            int fightRemaining = 0;
            int unrelatedCombatRemaining = 0;
            int lastPlacementSecond = -1;
            int encounterIntervalCount = 0;
            float encounterIntervalSum = 0f;
            float spentBudget = 0f;
            float peakThreat = threat.Value;
            float elapsedSeconds = 0f;
            for (int second = 0; second < 2000 && progress < 1f; second++)
            {
                bool trueCombatStarts = unrelatedCombatRemaining == 0
                    && scenario.TrueCombatIntervalSeconds > 0
                    && second > 15
                    && second % scenario.TrueCombatIntervalSeconds == 0;
                if (trueCombatStarts)
                {
                    unrelatedCombatRemaining = 2;
                }
                bool combatActivity = scenario.CombatActivityIntervalSeconds > 0
                    && second > 15
                    && second % scenario.CombatActivityIntervalSeconds == 0;
                bool projectileActivity = scenario.ProjectileActivityIntervalSeconds > 0
                    && second > 15
                    && second % scenario.ProjectileActivityIntervalSeconds == 0;
                float nightMinutes = WorldTimescalePolicy.DynamicNightMinutes(
                    BaseNightMinutes, MaximumThreatNightMinutes, threat.Value);
                progress = Math.Min(1f, progress + 1f / (nightMinutes * 60f));
                elapsedSeconds++;
                threat.Advance(new ThreatFrame
                {
                    IsKnownDaylight = false, IsValidWyrdNight = true,
                    IsOutdoor = true, IsProtected = false,
                    CanAdvanceActiveTime = true, NightProgress = progress, ActiveSeconds = 1f
                }, threatTuning);
                if (combatActivity || projectileActivity)
                {
                    ThreatUpdateResult activity = threat.AddActivity(
                        CombatWindowThreat, ThreatChangeCause.Combat);
                    Ensure(activity.Cause == ThreatChangeCause.Combat,
                        "Scripted combat/projectile windows are accepted by actual ThreatState");
                }
                peakThreat = Math.Max(peakThreat, threat.Value);

                HunterSelectionContext context = Context(region, playerLevel, threat.Value,
                    pacing.RemainingBudget, 2, 0.75f);
                tuning.HunterDangerCost = catalog.MinimumEligibleDangerCost(context);
                HuntFrame frame = new HuntFrame
                {
                    IsValidWyrdNight = true, IsExposed = true, IsProtected = false,
                    HeroInUnrelatedCombat = unrelatedCombatRemaining > 0,
                    EncounterLaneBusy = fightRemaining > 0, PassiveStalkerOwnsLane = false,
                    CanAdvance = true, ActiveSeconds = 1f, Threat = threat.Value,
                    NightProgress = progress, RemainingDangerBudget = pacing.RemainingBudget
                };
                HuntDirective directive = director.Tick(frame, tuning);
                if (directive.Kind == HuntDirectiveKind.RequestPlacement)
                {
                    HunterSelectionResult selected = catalog.Select(context);
                    if (!selected.Success)
                    {
                        director.FailPlacement(tuning);
                    }
                    else
                    {
                        float before;
                        float after;
                        Ensure(pacing.TrySpend(selected.Plan.DangerCost, out before, out after),
                            "Model commits only affordable curated plans");
                        Ensure(after >= -0.001f && after <= before + 0.001f,
                            "Model budget remains bounded after a plan");
                        hunts++;
                        spentBudget += selected.Plan.DangerCost;
                        if (lastPlacementSecond >= 0)
                        {
                            encounterIntervalCount++;
                            encounterIntervalSum += elapsedSeconds - lastPlacementSecond;
                        }
                        lastPlacementSecond = (int)elapsedSeconds;
                        metrics.TotalPrimaries++;
                        if (!selected.Plan.Primary.IsUniversal) { metrics.RegionalPrimaries++; }
                        if (selected.Plan.Count > 1) { metrics.Groups++; }
                        metrics.Primaries.Add(selected.Plan.Primary.Id);
                        catalog.RecordConfirmed(selected.Plan);
                        director.ConfirmPlacement();
                        fightRemaining = (int)FightDurationSeconds;
                    }
                }

                if (fightRemaining > 0)
                {
                    fightRemaining--;
                    if (fightRemaining == 0)
                    {
                        director.Resolve(HuntResolution.HunterKilled, tuning);
                        threat.Reduce(35f, ThreatChangeCause.OfficialHunterKilled);
                    }
                }
                if (unrelatedCombatRemaining > 0) { unrelatedCombatRemaining--; }
            }

            Ensure(progress >= 1f, "Dynamic 6..12 minute model reaches dawn within its bound");
            Ensure(pacing.RemainingBudget >= -0.001f
                    && pacing.RemainingBudget <= pacing.InitialBudget + 0.001f,
                "Full-night Watchful budget invariant in " + region);
            metrics.RecordNight(
                hunts,
                peakThreat,
                elapsedSeconds,
                spentBudget,
                encounterIntervalCount,
                encounterIntervalSum);
        }

        private static HuntTuning WatchfulTuning(float hunterDangerCost)
        {
            return new HuntTuning
            {
                BaseHazardPerMinute = 0.07f, ThreatHazardPerMinute = 0.60f,
                NightProgressHazardPerMinute = 0.14f, MinimumHazardTarget = 0.85f,
                MaximumHazardTarget = 1.15f, WarningSeconds = 6f,
                KillRecoverySeconds = 90f, EscapeRecoverySeconds = 180f,
                FailedPlacementRecoverySeconds = 30f, HunterDangerCost = hunterDangerCost
            };
        }

        private static HuntFrame BaseFrame(float budget, bool laneBusy, bool passiveOwnsLane)
        {
            return new HuntFrame
            {
                IsValidWyrdNight = true, IsExposed = true, IsProtected = false,
                HeroInUnrelatedCombat = false, EncounterLaneBusy = laneBusy,
                PassiveStalkerOwnsLane = passiveOwnsLane, CanAdvance = true,
                ActiveSeconds = 1f, Threat = 0f, NightProgress = 0f,
                RemainingDangerBudget = budget
            };
        }

        private static HunterSelectionContext Context(HuntRegion region, int level,
            float threat, float budget, int maximumPackSize, float sidecarChance)
        {
            return new HunterSelectionContext
            {
                Region = region, PlayerLevel = level, Threat = threat,
                RemainingBudget = budget, DangerCostMultiplier = 1f,
                SidecarChance = sidecarChance, MaximumPackSize = maximumPackSize,
                AllowEliteEnemies = false
            };
        }

        private static void PrintMetrics(string scenario, Metrics metrics)
        {
            float mean = metrics.Nights == 0 ? 0f : (float)metrics.Hunts / metrics.Nights;
            float zeroFraction = metrics.Nights == 0 ? 0f : (float)metrics.ZeroHuntNights / metrics.Nights;
            float meanPeakThreat = metrics.Nights == 0
                ? 0f
                : metrics.PeakThreatSum / metrics.Nights;
            float meanDuration = metrics.Nights == 0
                ? 0f
                : metrics.DurationSum / metrics.Nights;
            float meanSpentBudget = metrics.Nights == 0
                ? 0f
                : metrics.SpentBudgetSum / metrics.Nights;
            string meanEncounterInterval = metrics.EncounterIntervalCount == 0
                ? "n/a"
                : (metrics.EncounterIntervalSum / metrics.EncounterIntervalCount)
                    .ToString("0.0");
            Console.WriteLine("EITD Watchful " + scenario + ": nights=" + metrics.Nights
                + "; hunts[min/max/mean]=" + metrics.MinimumHunts + "/" + metrics.MaximumHunts
                + "/" + mean.ToString("0.00") + "; zero=" + zeroFraction.ToString("0.000")
                + "; regional/total=" + metrics.RegionalPrimaries + "/" + metrics.TotalPrimaries
                + "; groups=" + metrics.Groups + "; uniquePrimaries=" + metrics.Primaries.Count
                + "; peakThreat[mean/max]=" + meanPeakThreat.ToString("0.0")
                + "/" + metrics.MaximumPeakThreat.ToString("0.0")
                + "; duration[min/mean/max]=" + metrics.MinimumDuration.ToString("0")
                + "/" + meanDuration.ToString("0.0")
                + "/" + metrics.MaximumDuration.ToString("0")
                + "; spentBudgetMean=" + meanSpentBudget.ToString("0.00")
                + "; encounterIntervalMean=" + meanEncounterInterval + ".");
        }

        private static void Near(float actual, float expected, string message)
        {
            Ensure(Math.Abs(actual - expected) < 0.001f,
                message + ": expected=" + expected + ", actual=" + actual);
        }

        private static void Ensure(bool condition, string message)
        {
            if (!condition) { throw new InvalidOperationException(message); }
        }
    }
}
'@

$stubs = @'
namespace EyesInTheDark
{
    internal enum DirectorState { Inactive, Roaming, Warning, ActiveHunt, Recovery }
    internal static class NightStateEvaluator
    {
        public const float NightEndFraction = 0f;
        public const float NightStartFraction = 1f;
    }
}
'@

$source = "using System;" + [Environment]::NewLine `
    + "using System.Collections.Generic;" + [Environment]::NewLine `
    + "using System.Globalization;" + [Environment]::NewLine `
    + $stubs + [Environment]::NewLine `
    + ($pacingSource -replace '(?m)^using .+;\r?\n', '') + [Environment]::NewLine `
    + ($huntSource -replace '(?m)^using .+;\r?\n', '') + [Environment]::NewLine `
    + ($catalogSource -replace '(?m)^using .+;\r?\n', '') + [Environment]::NewLine `
    + ($threatSource -replace '(?m)^using .+;\r?\n', '') + [Environment]::NewLine `
    + ($worldPolicySource -replace '(?m)^using .+;\r?\n', '') + [Environment]::NewLine `
    + $tests
Add-Type -TypeDefinition $source -Language CSharp
[EyesInTheDark.EncounterPacingContractHarness]::Run()

Write-Host "Eyes in the Dark encounter pacing contracts passed."
