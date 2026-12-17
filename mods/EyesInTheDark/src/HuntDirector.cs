using System;

namespace EyesInTheDark
{
    internal enum HuntDirectiveKind
    {
        None,
        WarningCommitted,
        RequestPlacement,
        WarningCancelled,
        RecoveryEnded
    }

    internal enum HuntResolution
    {
        None,
        HunterKilled,
        Escaped,
        InteriorEscape,
        Dawn,
        PlayerDeath,
        GameplayLoad,
        LostTarget,
        PlacementFailed
    }

    internal struct HuntTuning
    {
        public float BaseHazardPerMinute;
        public float ThreatHazardPerMinute;
        public float NightProgressHazardPerMinute;
        public float MinimumHazardTarget;
        public float MaximumHazardTarget;
        public float WarningSeconds;
        public float KillRecoveryMinimumSeconds;
        public float KillRecoveryMaximumSeconds;
        public float EscapeRecoveryMinimumSeconds;
        public float EscapeRecoveryMaximumSeconds;
        public float KillThreatReliefMinimum;
        public float KillThreatReliefMaximum;
        public float FailedPlacementRecoverySeconds;
        public float HunterDangerCost;
    }

    internal struct HuntFrame
    {
        public bool IsValidWyrdNight;
        public bool IsExposed;
        public bool IsProtected;
        public bool HeroInUnrelatedCombat;
        public bool EncounterLaneBusy;
        public bool PassiveStalkerOwnsLane;
        public bool CanAdvance;
        public float ActiveSeconds;
        public float Threat;
        public float NightProgress;
        public float RemainingNightSeconds;
        public float RemainingDangerBudget;
    }

    internal struct HuntDirective
    {
        public readonly HuntDirectiveKind Kind;
        public readonly DirectorState PreviousState;
        public readonly DirectorState CurrentState;
        public readonly float Pressure;
        public readonly float Target;
        public readonly string Reason;

        public HuntDirective(
            HuntDirectiveKind kind,
            DirectorState previousState,
            DirectorState currentState,
            float pressure,
            float target,
            string reason)
        {
            Kind = kind;
            PreviousState = previousState;
            CurrentState = currentState;
            Pressure = pressure;
            Target = target;
            Reason = reason ?? string.Empty;
        }
    }

    internal sealed class HuntDirector
    {
        internal const float MinimumRemainingNightSeconds = 60f;
        private readonly Random _random;
        private bool _placementRequested;
        private int _placementFailures;
        private float _combatGraceSeconds;

        public bool WantsEncounterLane
        {
            get
            {
                return State == DirectorState.Roaming
                    && HazardTarget > 0f
                    && HazardPressure >= HazardTarget * 0.75f;
            }
        }

        public DirectorState State { get; private set; }
        public float HazardPressure { get; private set; }
        public float HazardTarget { get; private set; }
        public float WarningRemainingSeconds { get; private set; }
        public float RecoveryRemainingSeconds { get; private set; }
        public float ResolvedKillThreatRelief { get; private set; }
        public HuntResolution LastResolution { get; private set; }

        public HuntDirector(int seed)
        {
            _random = new Random(seed);
            State = DirectorState.Roaming;
        }

        public HuntDirective Tick(HuntFrame frame, HuntTuning tuning)
        {
            EnsureTarget(tuning);

            if (State == DirectorState.ActiveHunt)
            {
                return None();
            }

            float activeSeconds = frame.CanAdvance
                ? FiniteNonNegative(frame.ActiveSeconds)
                : 0f;
            if (frame.HeroInUnrelatedCombat)
            {
                _combatGraceSeconds = 8f;
            }
            else if (activeSeconds > 0f)
            {
                _combatGraceSeconds = Math.Max(
                    0f, _combatGraceSeconds - activeSeconds);
            }
            if (State == DirectorState.Recovery)
            {
                if (activeSeconds <= 0f)
                {
                    return None();
                }

                RecoveryRemainingSeconds = Math.Max(
                    0f,
                    RecoveryRemainingSeconds - activeSeconds);
                if (RecoveryRemainingSeconds > 0f)
                {
                    return None();
                }

                DirectorState previous = State;
                State = DirectorState.Roaming;
                LastResolution = HuntResolution.None;
                return Result(
                    HuntDirectiveKind.RecoveryEnded,
                    previous,
                    "recovery elapsed");
            }

            bool environmentEligible = frame.IsValidWyrdNight
                && frame.RemainingNightSeconds > MinimumRemainingNightSeconds
                && frame.IsExposed
                && !frame.IsProtected
                && frame.RemainingDangerBudget
                    >= FiniteNonNegative(tuning.HunterDangerCost);
            bool pressureEligible = environmentEligible
                && (!frame.EncounterLaneBusy
                    || frame.PassiveStalkerOwnsLane);
            bool eligible = pressureEligible && !frame.EncounterLaneBusy
                && !frame.HeroInUnrelatedCombat && _combatGraceSeconds <= 0f;

            if (State == DirectorState.Warning)
            {
                if (!eligible)
                {
                    DirectorState previous = State;
                    State = DirectorState.Roaming;
                    _placementRequested = false;
                    WarningRemainingSeconds = 0f;
                    // A temporary fight or watcher must not erase an earned
                    // opportunity. Returning to safety still softens pressure.
                    if (!environmentEligible)
                    {
                        HazardPressure = Math.Min(
                            HazardPressure,
                            HazardTarget * 0.5f);
                        ResetTarget(tuning);
                    }
                    return Result(
                        HuntDirectiveKind.WarningCancelled,
                        previous,
                        DescribeIneligible(frame, tuning));
                }

                if (!_placementRequested && activeSeconds > 0f)
                {
                    WarningRemainingSeconds = Math.Max(
                        0f,
                        WarningRemainingSeconds - activeSeconds);
                    if (WarningRemainingSeconds <= 0f)
                    {
                        _placementRequested = true;
                        return Result(
                            HuntDirectiveKind.RequestPlacement,
                            State,
                            "warning elapsed");
                    }
                }

                return None();
            }

            if (!pressureEligible || activeSeconds <= 0f)
            {
                return None();
            }

            float threat = Clamp01(frame.Threat / 100f);
            float progress = Clamp01(frame.NightProgress);
            float perMinute = FiniteNonNegative(
                tuning.BaseHazardPerMinute)
                + FiniteNonNegative(tuning.ThreatHazardPerMinute)
                    * (float)Math.Pow(threat, 1.5d)
                + FiniteNonNegative(
                    tuning.NightProgressHazardPerMinute)
                    * progress;
            HazardPressure = Math.Min(
                HazardTarget,
                HazardPressure + perMinute * activeSeconds / 60f
                    * (frame.HeroInUnrelatedCombat ? 0.5f : 1f));
            if (HazardPressure < HazardTarget || !eligible)
            {
                return None();
            }

            DirectorState oldState = State;
            State = DirectorState.Warning;
            WarningRemainingSeconds = Math.Max(
                0f,
                FiniteNonNegative(tuning.WarningSeconds));
            _placementRequested = false;
            return Result(
                HuntDirectiveKind.WarningCommitted,
                oldState,
                "hazard target reached");
        }

        public void ConfirmPlacement()
        {
            _placementFailures = 0;
            State = DirectorState.ActiveHunt;
            WarningRemainingSeconds = 0f;
            _placementRequested = false;
        }

        public void FailPlacement(HuntTuning tuning)
        {
            _placementFailures++;
            State = DirectorState.Recovery;
            // Two bounded retries retain the opportunity. Repeated failure
            // yields a fresh cycle instead of hammering unsuitable terrain.
            HazardPressure = _placementFailures < 3 ? HazardTarget : 0f;
            WarningRemainingSeconds = 0f;
            RecoveryRemainingSeconds = Math.Max(5f, FiniteNonNegative(
                tuning.FailedPlacementRecoverySeconds))
                    * Math.Min(3, _placementFailures);
            LastResolution = HuntResolution.PlacementFailed;
            _placementRequested = false;
            if (_placementFailures >= 3)
            {
                _placementFailures = 0;
                ResetTarget(tuning);
            }
        }

        public void Resolve(
            HuntResolution resolution,
            HuntTuning tuning)
        {
            ResolvedKillThreatRelief = resolution == HuntResolution.HunterKilled
                ? RollRange(tuning.KillThreatReliefMinimum, tuning.KillThreatReliefMaximum) : 0f;
            _placementFailures = 0;
            HazardPressure = 0f;
            WarningRemainingSeconds = 0f;
            _placementRequested = false;
            LastResolution = resolution;
            ResetTarget(tuning);

            if (resolution == HuntResolution.Dawn
                || resolution == HuntResolution.GameplayLoad
                || resolution == HuntResolution.PlayerDeath)
            {
                State = DirectorState.Roaming;
                RecoveryRemainingSeconds = 0f;
                return;
            }

            State = DirectorState.Recovery;
            RecoveryRemainingSeconds = resolution
                    == HuntResolution.HunterKilled
                ? RollRange(tuning.KillRecoveryMinimumSeconds, tuning.KillRecoveryMaximumSeconds)
                : resolution == HuntResolution.Escaped
                    || resolution == HuntResolution.InteriorEscape
                    ? RollRange(tuning.EscapeRecoveryMinimumSeconds, tuning.EscapeRecoveryMaximumSeconds)
                    : FiniteNonNegative(
                        tuning.FailedPlacementRecoverySeconds);
        }

        public void ResetNight(HuntTuning tuning)
        {
            ResolvedKillThreatRelief = 0f;
            _placementFailures = 0;
            _combatGraceSeconds = 0f;
            State = DirectorState.Roaming;
            HazardPressure = 0f;
            WarningRemainingSeconds = 0f;
            RecoveryRemainingSeconds = 0f;
            LastResolution = HuntResolution.None;
            _placementRequested = false;
            ResetTarget(tuning);
        }

        private float RollRange(float minimum, float maximum)
        {
            float lower = FiniteNonNegative(minimum);
            float upper = Math.Max(lower, FiniteNonNegative(maximum));
            return lower + (float)_random.NextDouble() * (upper - lower);
        }

        private void EnsureTarget(HuntTuning tuning)
        {
            if (HazardTarget <= 0f)
            {
                ResetTarget(tuning);
            }
        }

        private void ResetTarget(HuntTuning tuning)
        {
            float minimum = Math.Max(
                0.01f,
                FiniteNonNegative(tuning.MinimumHazardTarget));
            float maximum = Math.Max(
                minimum,
                FiniteNonNegative(tuning.MaximumHazardTarget));
            HazardTarget = minimum
                + (float)_random.NextDouble() * (maximum - minimum);
        }

        private HuntDirective None()
        {
            return Result(
                HuntDirectiveKind.None,
                State,
                string.Empty);
        }

        private HuntDirective Result(
            HuntDirectiveKind kind,
            DirectorState previous,
            string reason)
        {
            return new HuntDirective(
                kind,
                previous,
                State,
                HazardPressure,
                HazardTarget,
                reason);
        }

        internal string DescribeStatus(HuntFrame frame, HuntTuning tuning)
        {
            if (!frame.CanAdvance) return "active clock paused";
            if (State == DirectorState.ActiveHunt) return "active hunt";
            if (State == DirectorState.Recovery) return "recovery";
            if (!frame.IsValidWyrdNight || !frame.IsExposed || frame.IsProtected
                || frame.RemainingNightSeconds <= MinimumRemainingNightSeconds
                || frame.RemainingDangerBudget < FiniteNonNegative(tuning.HunterDangerCost)
                || frame.HeroInUnrelatedCombat || frame.EncounterLaneBusy)
                return DescribeIneligible(frame, tuning);
            if (_combatGraceSeconds > 0f) return "post-combat grace";
            return State == DirectorState.Warning ? "warning" : "building pressure";
        }

        private string DescribeIneligible(
            HuntFrame frame,
            HuntTuning tuning)
        {
            if (!(frame.RemainingNightSeconds > MinimumRemainingNightSeconds))
                return "insufficient known night remaining before dawn";
            if (!frame.IsValidWyrdNight)
            {
                return "invalid Wyrdnight state";
            }
            if (frame.IsProtected)
            {
                return "protected area";
            }
            if (!frame.IsExposed)
            {
                return "not exposed";
            }
            if (frame.HeroInUnrelatedCombat)
            {
                return "unrelated combat (half-speed pressure; admission blocked)";
            }
            if (frame.EncounterLaneBusy)
            {
                return frame.PassiveStalkerOwnsLane
                    ? "passive watcher (pressure continues; admission blocked)"
                    : "encounter or departure lane busy";
            }
            if (frame.RemainingDangerBudget
                < FiniteNonNegative(tuning.HunterDangerCost))
            {
                return "danger budget exhausted";
            }
            return _combatGraceSeconds > 0f ? "post-combat grace" : "unknown eligibility failure";
        }

        private static float Clamp01(float value)
        {
            if (float.IsNaN(value) || value <= 0f)
            {
                return 0f;
            }
            return float.IsInfinity(value) || value >= 1f
                ? 1f
                : value;
        }

        private static float FiniteNonNegative(float value)
        {
            return value > 0f
                && !float.IsNaN(value)
                && !float.IsInfinity(value)
                    ? value
                    : 0f;
        }
    }
}
