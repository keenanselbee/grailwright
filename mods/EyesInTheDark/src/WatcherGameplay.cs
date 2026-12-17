using System;
using BepInEx.Configuration;

namespace EyesInTheDark
{
    public sealed partial class EyesInTheDarkPlugin
    {
        private readonly Random _watcherRewardRandom = new Random(unchecked(Environment.TickCount * 1223));
        private ConfigEntry<float> _watcherThreatMultiplier;
        private ConfigEntry<float> _watcherIntimidationChance;
        private ConfigEntry<float> _watcherKillReliefMinimum;
        private ConfigEntry<float> _watcherKillReliefMaximum;

        private void BindWatcherConfig()
        {
            _watcherThreatMultiplier = Config.Bind("Ambient Stalkers", "WatchingThreatMultiplier", 2f,
                UiDescription("Multiply normal positive threat gains while a passive watcher stalks you. Ends when it leaves or fights. Existing threat, reductions, reconstruction and diagnostic overrides are unchanged. Independent of gameplay presets.",
                    "Watchers", "Threat Gain While Watched", 14, 10, new AcceptableValueRange<float>(1f, 4f)));
            _watcherIntimidationChance = Config.Bind("Ambient Stalkers", "IntimidationChanceAtZeroThreat", 50f,
                UiDescription("Chance to drive a watcher away by deliberately approaching without attacking, at zero threat. Falls linearly to zero at 100 threat. One decision per watcher; repeated approaches do not reroll. Crowding a fleeing creature can still provoke it.",
                    "Watchers", "Drive Away Chance at 0 Threat (%)", 14, 20, new AcceptableValueRange<float>(0f, 100f)));
            _watcherKillReliefMinimum = Config.Bind("Ambient Stalkers", "EarlyKillReliefMinimum", 5f,
                UiDescription("Minimum threat relief for personally killing a watcher before it becomes an official hunt. Rolls once per kill; no official hunt recovery. Independent of gameplay presets.",
                    "Watchers", "Early Kill Relief Minimum", 14, 30, new AcceptableValueRange<float>(0f, 100f)));
            _watcherKillReliefMaximum = Config.Bind("Ambient Stalkers", "EarlyKillReliefMaximum", 10f,
                UiDescription("Maximum early watcher kill relief. A value below the minimum uses the minimum. Once promoted, the normal hunt reward applies instead.",
                    "Watchers", "Early Kill Relief Maximum", 14, 40, new AcceptableValueRange<float>(0f, 100f)));
        }

        private float WatchingThreatMultiplier()
        {
            return IsFeatureEnabled() && _enableAmbientStalkers != null && _enableAmbientStalkers.Value
                && _stalkerRuntime != null && _stalkerRuntime.IsActivelyWatching
                ? ValueOrDefault(_watcherThreatMultiplier, 2f) : 1f;
        }

        private void ApplyEarlyWatcherKillRelief()
        {
            float minimum = ValueOrDefault(_watcherKillReliefMinimum, 5f);
            float maximum = Math.Max(minimum, ValueOrDefault(_watcherKillReliefMaximum, 10f));
            float relief = minimum + (float)_watcherRewardRandom.NextDouble() * (maximum - minimum);
            ObserveThreatUpdate(_threat.Reduce(relief, ThreatChangeCause.StalkerKilled));
            LogDiagnostic("Early watcher kill: relief=" + relief.ToString("0.0")
                + "; official recovery and hunt pressure unchanged.");
        }

        private void TryPromoteWatcher(RuntimeContext context, bool transient)
        {
            if (transient || !_stalkerRuntime.WantsToLeadHunt(_threat.Value)
                || _hunterRuntime.IsInitializing || _hunterRuntime.IsActive || _departures.IsBusy
                || !CanAdmitEncounter(context)
                || (_huntDirector.State != DirectorState.Roaming && _huntDirector.State != DirectorState.Warning))
                return;
            var hero = _trackedHero;
            if (hero == null || hero.HasBeenDiscarded || !hero.IsAlive
                || (hero.HeroCombat != null && hero.HeroCombat.IsHeroInFight)) return;
            HunterSelectionResult selection = _hunterCatalog.SelectWithExistingPrimary(
                CurrentHunterSelectionContext(hero, HuntRegionResolver.Resolve(context.SceneName)),
                _stalkerRuntime.TemplateGuid);
            if (!selection.Success)
            {
                // A watcher does not bypass affordability, regional safety or elite rules.
                _stalkerRuntime.RequestHuntHandoff();
                LogDiagnostic("Watcher could not lead an eligible hunt; retreating: " + selection.Reason);
                return;
            }
            HuntEncounterPlan plan = selection.Plan;
            string scene = context.SceneName;
            _pendingHuntPlan = plan;
            _guardAwareness.Reset("watcher promotion requested");
            string reason;
            bool accepted = _hunterRuntime.TryStart(hero, plan,
                ValueOrDefault(_hunterSpawnDistance, DefaultHunterSpawnDistance), out reason,
                _stalkerRuntime,
                delegate
                {
                    RuntimeContext current = SampleContext();
                    return IsFeatureEnabled() && _enableAmbientStalkers.Value
                        && ReferenceEquals(hero, Awaken.TG.Main.Heroes.Hero.Current)
                        && _pendingHuntPlan == plan && string.Equals(scene, current.SceneName, StringComparison.Ordinal)
                        && CanAdmitEncounter(current) && !_departures.IsBusy
                        && _pacing.RemainingBudget >= plan.DangerCost
                        && _stalkerRuntime.WantsToLeadHunt(_threat.Value);
                });
            if (!accepted)
            {
                _pendingHuntPlan = null;
                _huntDirector.FailPlacement(CurrentHuntTuning());
                Logger.LogInfo("Watcher promotion deferred: " + reason + "; no budget spent.");
                return;
            }
            Logger.LogInfo("Watcher promotion requested: " + plan.DescribeComposition()
                + "; cost=" + plan.DangerCost.ToString("0.##") + "; exact original actor retained.");
            HandleHunterRuntimeEvents(context.SceneName);
        }
    }
}
