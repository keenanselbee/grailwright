$ErrorActionPreference = "Stop"

$modRoot = Split-Path -Parent $PSScriptRoot
$directorSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\HuntDirector.cs") -Raw

$tests = @'
namespace EyesInTheDark
{
    internal enum DirectorState
    {
        Inactive,
        Roaming,
        Warning,
        ActiveHunt,
        Recovery
    }

    public static class FirstHuntContractHarness
    {
        public static void Run()
        {
            HuntTuning tuning = Tuning();
            HuntFrame eligible = Frame(75f, 0.5f, 30f);

            HuntDirector protectedDirector = new HuntDirector(11);
            HuntFrame protectedFrame = eligible;
            protectedFrame.IsProtected = true;
            protectedFrame.IsExposed = false;
            protectedDirector.Tick(protectedFrame, tuning);
            Near(protectedDirector.HazardPressure, 0f,
                "Protected hazard suspension");

            HuntDirector noBudgetDirector = new HuntDirector(11);
            HuntFrame noBudget = eligible;
            noBudget.RemainingDangerBudget = 9f;
            noBudgetDirector.Tick(noBudget, tuning);
            Near(noBudgetDirector.HazardPressure, 0f,
                "Insufficient-budget hazard suspension");

            HuntDirector low = new HuntDirector(17);
            HuntDirector high = new HuntDirector(17);
            low.Tick(Frame(10f, 0.5f, 30f), tuning);
            high.Tick(Frame(90f, 0.5f, 30f), tuning);
            Ensure(high.HazardPressure > low.HazardPressure,
                "Higher threat must accumulate hazard faster");

            AssertPauseProtectionAndCombatReplay(tuning, eligible);
            AssertPassiveWatcherHandoff(tuning, eligible);
            AssertBoundedPlacementFailures(tuning, eligible);
            AssertRandomizedOutcomes();

            HuntDirector director = new HuntDirector(23);
            HuntDirective warning = default(HuntDirective);
            for (int index = 0; index < 20; index++)
            {
                warning = director.Tick(eligible, tuning);
                if (warning.Kind == HuntDirectiveKind.WarningCommitted)
                {
                    break;
                }
            }
            Ensure(warning.Kind == HuntDirectiveKind.WarningCommitted,
                "Accumulated hazard commits one warning");
            Ensure(director.State == DirectorState.Warning,
                "Warning state");

            HuntFrame combat = eligible;
            combat.HeroInUnrelatedCombat = true;
            HuntDirective cancelled = director.Tick(combat, tuning);
            Ensure(cancelled.Kind == HuntDirectiveKind.WarningCancelled,
                "Unrelated combat pauses a pre-placement warning");
            Ensure(director.State == DirectorState.Roaming,
                "Combat-paused warning returns to roaming");

            director = new HuntDirector(29);
            while (director.Tick(eligible, tuning).Kind
                != HuntDirectiveKind.WarningCommitted)
            {
            }
            HuntDirective placement = director.Tick(eligible, tuning);
            while (placement.Kind != HuntDirectiveKind.RequestPlacement)
            {
                placement = director.Tick(eligible, tuning);
            }
            director.ConfirmPlacement();
            Ensure(director.State == DirectorState.ActiveHunt,
                "Confirmed placement creates one active hunt");
            Ensure(director.Tick(eligible, tuning).Kind
                == HuntDirectiveKind.None,
                "Active hunt cannot commit another hunt");

            director.Resolve(HuntResolution.HunterKilled, tuning);
            Ensure(director.State == DirectorState.Recovery,
                "Kill enters recovery");
            Near(director.RecoveryRemainingSeconds, 60f,
                "Kill recovery");

            director.ConfirmPlacement();
            director.Resolve(HuntResolution.Escaped, tuning);
            Near(director.RecoveryRemainingSeconds, 90f,
                "Escape recovery is longer");
            Ensure(director.RecoveryRemainingSeconds > 60f,
                "Escape residual pursuit exceeds kill recovery");

            director.FailPlacement(tuning);
            Ensure(director.LastResolution
                == HuntResolution.PlacementFailed,
                "Failed placement outcome");
            Near(director.RecoveryRemainingSeconds, 30f,
                "Failed placement retry protection");
        }

        private static void AssertRandomizedOutcomes()
        {
            HuntTuning tuning = Tuning();
            tuning.KillRecoveryMinimumSeconds = 45f;
            tuning.KillRecoveryMaximumSeconds = 75f;
            tuning.EscapeRecoveryMinimumSeconds = 60f;
            tuning.EscapeRecoveryMaximumSeconds = 90f;
            tuning.KillThreatReliefMinimum = 20f;
            tuning.KillThreatReliefMaximum = 30f;
            float lowest = float.MaxValue, highest = 0f, reliefTotal = 0f;
            for (int seed = 0; seed < 256; seed++)
            {
                HuntDirector director = new HuntDirector(seed);
                director.Resolve(HuntResolution.HunterKilled, tuning);
                float recovery = director.RecoveryRemainingSeconds;
                float relief = director.ResolvedKillThreatRelief;
                Ensure(recovery >= 45f && recovery <= 75f && relief >= 20f && relief <= 30f,
                    "Kill recovery and relief stay within their independent configured ranges");
                lowest = Math.Min(lowest, recovery);
                highest = Math.Max(highest, recovery);
                reliefTotal += relief;
                HuntFrame paused = Frame(50f, 0.5f, 100f);
                paused.CanAdvance = false;
                HuntTuning changed = tuning;
                changed.KillRecoveryMinimumSeconds = 200f;
                changed.KillRecoveryMaximumSeconds = 300f;
                director.Tick(paused, changed);
                Near(director.RecoveryRemainingSeconds, recovery, "Pause and setting edits never reroll recovery");
                Near(director.ResolvedKillThreatRelief, relief, "Resolved relief never rerolls during recovery");
                paused.CanAdvance = true;
                paused.ActiveSeconds = 1f;
                director.Tick(paused, changed);
                Near(director.RecoveryRemainingSeconds, recovery - 1f, "Stored recovery counts down normally");
                director.Resolve(HuntResolution.Escaped, tuning);
                Ensure(director.RecoveryRemainingSeconds >= 60f && director.RecoveryRemainingSeconds <= 90f,
                    "Escape recovery uses its own range");
                Near(director.ResolvedKillThreatRelief, 0f, "Escaping never awards rolled kill relief");
                director.Resolve(HuntResolution.InteriorEscape, tuning);
                Ensure(director.RecoveryRemainingSeconds >= 60f && director.RecoveryRemainingSeconds <= 90f,
                    "Interior escape shares randomized escape recovery");
            }
            Ensure(highest - lowest > 25f && reliefTotal / 256f > 24f && reliefTotal / 256f < 26f,
                "Seeded outcomes vary across the range around the intended average relief");
            HuntDirector fixedDirector = new HuntDirector(99);
            tuning.KillRecoveryMinimumSeconds = tuning.KillRecoveryMaximumSeconds = 60f;
            tuning.KillThreatReliefMinimum = tuning.KillThreatReliefMaximum = 25f;
            fixedDirector.Resolve(HuntResolution.HunterKilled, tuning);
            Near(fixedDirector.RecoveryRemainingSeconds, 60f, "Equal recovery bounds give an exact duration");
            Near(fixedDirector.ResolvedKillThreatRelief, 25f, "Equal relief bounds give exact relief");
            tuning.KillRecoveryMaximumSeconds = 45f;
            fixedDirector.Resolve(HuntResolution.HunterKilled, tuning);
            Near(fixedDirector.RecoveryRemainingSeconds, 60f, "Reversed bounds collapse to configured minimum");
        }

        private static HuntTuning Tuning()
        {
            return new HuntTuning
            {
                BaseHazardPerMinute = 0.01f,
                ThreatHazardPerMinute = 0.42f,
                NightProgressHazardPerMinute = 0.08f,
                MinimumHazardTarget = 0.85f,
                MaximumHazardTarget = 1.15f,
                WarningSeconds = 6f,
                KillRecoveryMinimumSeconds = 60f, KillRecoveryMaximumSeconds = 60f,
                EscapeRecoveryMinimumSeconds = 90f, EscapeRecoveryMaximumSeconds = 90f,
                FailedPlacementRecoverySeconds = 30f,
                HunterDangerCost = 10f
            };
        }

        private static HuntFrame Frame(
            float threat,
            float progress,
            float budget)
        {
            return new HuntFrame
            {
                IsValidWyrdNight = true,
                IsExposed = true,
                IsProtected = false,
                HeroInUnrelatedCombat = false,
                EncounterLaneBusy = false,
                PassiveStalkerOwnsLane = false,
                CanAdvance = true,
                ActiveSeconds = 60f,
                Threat = threat,
                NightProgress = progress,
                RemainingDangerBudget = budget,
                RemainingNightSeconds = float.PositiveInfinity
            };
        }

        private static void AssertPauseProtectionAndCombatReplay(
            HuntTuning tuning,
            HuntFrame eligible)
        {
            HuntDirector paused = new HuntDirector(31);
            HuntFrame pausedFrame = eligible;
            pausedFrame.CanAdvance = false;
            paused.Tick(pausedFrame, tuning);
            Near(paused.HazardPressure, 0f,
                "Paused gameplay does not accumulate pressure");

            HuntDirector protectedWarning = new HuntDirector(37);
            ReachWarning(protectedWarning, eligible, tuning);
            float protectedTarget = protectedWarning.HazardTarget;
            HuntFrame protection = eligible;
            protection.IsProtected = true;
            protection.IsExposed = false;
            Ensure(protectedWarning.Tick(protection, tuning).Kind
                    == HuntDirectiveKind.WarningCancelled,
                "Protection cancels a warning");
            Ensure(protectedWarning.HazardPressure
                    <= protectedTarget * 0.5f + 0.001f,
                "Environment cancellation softens retained pressure");

            HuntDirector combatWarning = new HuntDirector(41);
            ReachWarning(combatWarning, eligible, tuning);
            float earnedPressure = combatWarning.HazardPressure;
            HuntFrame combat = eligible;
            combat.HeroInUnrelatedCombat = true;
            Ensure(combatWarning.Tick(combat, tuning).Kind
                    == HuntDirectiveKind.WarningCancelled,
                "Combat pauses a warning without placing");
            Near(combatWarning.HazardPressure, earnedPressure,
                "Combat warning retains earned pressure");

            HuntFrame pausedCombat = combat;
            pausedCombat.CanAdvance = false;
            pausedCombat.HeroInUnrelatedCombat = false;
            combatWarning.Tick(pausedCombat, tuning);
            Near(combatWarning.HazardPressure, earnedPressure,
                "Paused post-combat grace retains pressure");

            HuntFrame recovered = eligible;
            recovered.ActiveSeconds = 1f;
            for (int second = 0; second < 7; second++)
            {
                Ensure(combatWarning.Tick(recovered, tuning).Kind
                        == HuntDirectiveKind.None,
                    "Eight-second post-combat grace delays replay");
            }
            Ensure(combatWarning.Tick(recovered, tuning).Kind
                    == HuntDirectiveKind.WarningCommitted,
                "Combat replay commits a fresh full warning after grace");
            for (int second = 0; second < 5; second++)
            {
                Ensure(combatWarning.Tick(recovered, tuning).Kind
                        == HuntDirectiveKind.None,
                    "Replayed warning retains its full duration");
            }
            Ensure(combatWarning.Tick(recovered, tuning).Kind
                    == HuntDirectiveKind.RequestPlacement,
                "Replayed warning requests placement only after full duration");
        }

        private static void AssertPassiveWatcherHandoff(
            HuntTuning tuning,
            HuntFrame eligible)
        {
            HuntDirector director = new HuntDirector(43);
            HuntFrame watcher = eligible;
            watcher.EncounterLaneBusy = true;
            watcher.PassiveStalkerOwnsLane = true;
            watcher.ActiveSeconds = 1f;
            for (int tick = 0; tick < 240 && !director.WantsEncounterLane; tick++)
            {
                Ensure(director.Tick(watcher, tuning).Kind
                        == HuntDirectiveKind.None,
                    "Passive watcher defers placement while pressure accumulates");
            }
            Ensure(director.WantsEncounterLane,
                "Seventy-five-percent pressure requests passive watcher handoff");
            Ensure(director.HazardPressure >= director.HazardTarget * 0.75f
                    && director.HazardPressure < director.HazardTarget,
                "Early watcher handoff occurs before warning pressure is ready");
            Ensure(director.State == DirectorState.Roaming,
                "Passive watcher does not create an overlapping warning");

            HuntFrame released = eligible;
            Ensure(director.Tick(released, tuning).Kind
                    == HuntDirectiveKind.WarningCommitted,
                "Released lane starts a fresh official warning");

            HuntDirector cutoff = new HuntDirector(47);
            HuntFrame nearDawn = eligible;
            nearDawn.ActiveSeconds = 1f;
            nearDawn.RemainingNightSeconds = 60f;
            for (int tick = 0; tick < 240; tick++)
            {
                Ensure(cutoff.Tick(nearDawn, tuning).Kind
                        != HuntDirectiveKind.WarningCommitted,
                    "Sixty seconds remaining fails closed for a new warning");
            }
            Ensure(cutoff.State == DirectorState.Roaming,
                "Near-dawn cutoff never enters warning state");

            HuntTuning beyondCutoffTuning = tuning;
            beyondCutoffTuning.BaseHazardPerMinute = 60f;
            beyondCutoffTuning.ThreatHazardPerMinute = 0f;
            beyondCutoffTuning.NightProgressHazardPerMinute = 0f;
            HuntDirector beyondCutoff = new HuntDirector(53);
            HuntFrame enoughNight = eligible;
            enoughNight.ActiveSeconds = 1f;
            enoughNight.RemainingNightSeconds = 60.1f;
            HuntDirective beyondWarning = default(HuntDirective);
            for (int tick = 0; tick < 3; tick++)
            {
                beyondWarning = beyondCutoff.Tick(enoughNight, beyondCutoffTuning);
                if (beyondWarning.Kind == HuntDirectiveKind.WarningCommitted)
                {
                    break;
                }
            }
            Ensure(beyondWarning.Kind == HuntDirectiveKind.WarningCommitted,
                "More than sixty seconds remaining permits a new warning");
            for (int tick = 0; tick < 5; tick++)
            {
                Ensure(beyondCutoff.Tick(enoughNight, beyondCutoffTuning).Kind
                        != HuntDirectiveKind.RequestPlacement,
                    "More-than-cutoff warning retains its full duration");
            }
            Ensure(beyondCutoff.Tick(enoughNight, beyondCutoffTuning).Kind
                    == HuntDirectiveKind.RequestPlacement,
                "More than sixty seconds remaining permits placement after warning");

            HuntDirector crossing = new HuntDirector(59);
            ReachWarning(crossing, eligible, tuning);
            HuntFrame expired = eligible;
            expired.RemainingNightSeconds = 59f;
            Ensure(crossing.Tick(expired, tuning).Kind == HuntDirectiveKind.WarningCancelled,
                "Warning crossing the actual-clock cutoff cancels instead of placing");
            expired.RemainingNightSeconds = float.NaN;
            Ensure(crossing.Tick(expired, tuning).Kind == HuntDirectiveKind.None,
                "Unknown remaining time never admits a hunt");
            crossing.ConfirmPlacement();
            expired.IsValidWyrdNight = false;
            expired.RemainingNightSeconds = 0f;
            Ensure(crossing.Tick(expired, tuning).Kind == HuntDirectiveKind.None
                    && crossing.State == DirectorState.ActiveHunt,
                "Admission cutoff alone does not cancel a live fight");
        }

        private static void AssertBoundedPlacementFailures(
            HuntTuning tuning,
            HuntFrame eligible)
        {
            HuntDirector director = new HuntDirector(47);
            director.Tick(eligible, tuning);
            float target = director.HazardTarget;

            director.FailPlacement(tuning);
            Near(director.HazardPressure, target,
                "First failed placement preserves ready pressure");
            Near(director.RecoveryRemainingSeconds, 30f,
                "First failed placement uses base retry delay");

            director.FailPlacement(tuning);
            Near(director.HazardPressure, target,
                "Second failed placement preserves ready pressure");
            Near(director.RecoveryRemainingSeconds, 60f,
                "Second failed placement doubles retry delay");

            director.FailPlacement(tuning);
            Near(director.HazardPressure, 0f,
                "Third failed placement starts a fresh pressure cycle");
            Near(director.RecoveryRemainingSeconds, 90f,
                "Third failed placement caps retry delay");

            director.ConfirmPlacement();
            director.FailPlacement(tuning);
            Near(director.RecoveryRemainingSeconds, 30f,
                "Confirmed placement resets failure streak");
            director.ResetNight(tuning);
            director.FailPlacement(tuning);
            Near(director.RecoveryRemainingSeconds, 30f,
                "New night resets failure streak");
        }

        private static void ReachWarning(
            HuntDirector director,
            HuntFrame frame,
            HuntTuning tuning)
        {
            for (int tick = 0; tick < 30; tick++)
            {
                if (director.Tick(frame, tuning).Kind
                    == HuntDirectiveKind.WarningCommitted)
                {
                    return;
                }
            }
            throw new InvalidOperationException(
                "Expected accumulated pressure to commit a warning.");
        }

        private static void Near(
            float actual,
            float expected,
            string message)
        {
            Ensure(System.Math.Abs(actual - expected) < 0.001f,
                message + ": expected=" + expected + ", actual=" + actual);
        }

        private static void Ensure(bool condition, string message)
        {
            if (!condition)
            {
                throw new System.InvalidOperationException(message);
            }
        }
    }
}
'@

$source = "using System;" + [Environment]::NewLine `
    + ($directorSource -replace '(?m)^using .+;\r?\n', '') `
    + [Environment]::NewLine `
    + $tests
Add-Type -TypeDefinition $source -Language CSharp
[EyesInTheDark.FirstHuntContractHarness]::Run()

$pluginSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\EyesInTheDark.cs") -Raw
$runtimeSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\FirstHunterRuntime.cs") -Raw
$catalogSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\HunterCatalog.cs") -Raw
$pacingSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\PacingState.cs") -Raw
$threatSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\ThreatState.cs") -Raw
$gftSource = Get-Content -LiteralPath (
    Join-Path $modRoot "src\GrailFloatingTextBridge.cs") -Raw
$providerSource = Get-Content -LiteralPath (
    Join-Path $modRoot "..\GrailFloatingText\src\GrailFloatingText.cs") -Raw

foreach ($required in @(
    '843643575fa01ba4292e60afb9291fea',
    'Spec_EnemyMonster_T1_Wyrdspirit',
    'a32e5074492cce34f89ff0667fdb41b7',
    '1a41678c288c2264c8bcfad7a6eb3ba3',
    '324e9b5ed131ce34eb12a520cdb2b52a',
    '3f7d4ccf62c440b40b1fca822ef6ac1b')) {
    if (!$catalogSource.Contains($required)) {
        throw "Curated hunter catalog is missing reviewed identity: $required"
    }
}

foreach ($required in @(
    'BaseLocationSpawner.VerifyPosition(',
    'template.SpawnLocation(',
    'TransientEncounterRuntime.Mark(location)',
    'wyrdness.IsInRepeller(verified)',
    'hero.HasElement<PacifistMarker>()',
    '.Npc.NpcAI.EnterCombatWith(hero)',
    '.Npc.NpcAI.EnterCombatWith(hero, true)',
    'member.Npc.NpcAI.InCombat',
    'ReferenceEquals(member.Npc.GetCurrentTarget(), hero)',
    'native combat entry did not acquire the exact Hero target',
    'ReacquisitionIntervalSeconds = 2f',
    'ReacquisitionDistanceMeters = 60f',
    'MaximumReacquisitionAttemptsPerMember = 3',
    'member.ReacquisitionAttempts++',
    'ReferenceEquals(npc, _members[0].Npc)')) {
    if (!$runtimeSource.Contains($required)) {
        throw "First hunter runtime is missing safety token: $required"
    }
}

if (!$pluginSource.Contains('case HunterRuntimeEventKind.PlacementConfirmed:') -or
    !$pluginSource.Contains('_pacing.TrySpend(')) {
    throw "Danger budget spending is not gated by placement confirmation."
}
if (!$pluginSource.Contains('HuntResolution.LostTarget') -or
    !$pluginSource.Contains('_pacing.Refund(')) {
    throw "Invalid active-target handling does not restore its danger cost."
}
if (!$pacingSource.Contains('public bool TrySpend(') -or
    !$threatSource.Contains('OfficialHunterKilled') -or
    !$threatSource.Contains('HunterEscaped')) {
    throw "Pacing spend/refund or differentiated threat relief is incomplete."
}
if (!$gftSource.Contains('WyrdnessPalette.NativeOrange') -or
    !$gftSource.Contains('warning ? "High" : "Normal"') -or
    !$pluginSource.Contains('"eyes-in-the-dark-hunt"')) {
    throw "Committed-hunt GFT palette and High-priority presentation is incomplete."
}
foreach ($required in @(
    'ScanEyesInTheDarkCompatibility();',
    '"kane.tgfoa.wyrd-hunt"',
    '"ks.tgfoa.eyes-in-the-dark"',
    '"Wyrd Hunt is flagged as incompatible with Eyes in the Dark."',
    '"DeathWrench.TimeMod"',
    '"TimeMod"',
    '"Custom Timescale is flagged as incompatible with Eyes in the Dark."',
    '"OnMainMenu"')) {
    if (!$providerSource.Contains($required)) {
        throw "GFT soft incompatibility convention is missing token: $required"
    }
}
if ($pluginSource.Contains('kane.tgfoa.wyrd-hunt') -or
    $runtimeSource.Contains('kane.tgfoa.wyrd-hunt')) {
    throw "Eyes in the Dark must not implement its own Wyrd Hunt scanner."
}

Write-Host "Eyes in the Dark first official hunt contracts passed."
