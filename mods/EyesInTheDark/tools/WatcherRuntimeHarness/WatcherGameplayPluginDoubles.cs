using BepInEx.Configuration;
using BepInEx.Logging;
using Awaken.TG.Main.Heroes;

namespace BepInEx.Configuration
{
    public sealed class ConfigEntry<T>
    {
        public ConfigEntry(T value)
        {
            Value = value;
        }

        public T Value;
    }

    public sealed class AcceptableValueRange<T>
    {
        public AcceptableValueRange(T minimum, T maximum)
        {
        }
    }
}

namespace EyesInTheDark
{
    internal sealed class WatcherHarnessConfig
    {
        public ConfigEntry<T> Bind<T>(string section, string key, T value, object description)
        {
            return new ConfigEntry<T>(value);
        }
    }

    internal enum DirectorState
    {
        Inactive,
        Roaming,
        Warning,
        ActiveHunt
    }

    internal sealed class WatcherHarnessHuntDirector
    {
        public DirectorState State = DirectorState.Roaming;
        public int FailedPlacements;

        public void FailPlacement(WatcherHarnessHuntTuning tuning)
        {
            FailedPlacements++;
        }
    }

    internal sealed class WatcherHarnessPacing
    {
        public float RemainingBudget;
    }

    internal sealed class WatcherHarnessGuardAwareness
    {
        public int Resets;

        public void Reset(string reason)
        {
            Resets++;
        }
    }

    internal sealed class WatcherHarnessHuntTuning
    {
    }

    public sealed partial class EyesInTheDarkPlugin
    {
        private const float DefaultHunterSpawnDistance = 25f;

        private struct RuntimeContext
        {
            public readonly string SceneName;

            public RuntimeContext(string sceneName)
            {
                SceneName = sceneName;
            }
        }

        private readonly WatcherHarnessConfig Config = new WatcherHarnessConfig();
        public ManualLogSource Logger = new ManualLogSource();
        internal bool FeatureEnabled = true;
        private ConfigEntry<bool> _enableAmbientStalkers;
        private AmbientStalkerRuntime _stalkerRuntime;
        private FirstHunterRuntime _hunterRuntime;
        private EncounterDepartureRuntime _departures;
        private WatcherHarnessHuntDirector _huntDirector;
        private WatcherHarnessPacing _pacing;
        private WatcherHarnessGuardAwareness _guardAwareness;
        private HunterCatalogDirector _hunterCatalog;
        private ThreatState _threat;
        private Hero _trackedHero;
        private HuntEncounterPlan _pendingHuntPlan;
        private ConfigEntry<float> _hunterSpawnDistance;
        internal bool AdmissionAllowed = true;
        internal bool DropBudgetOnSecondAdmission;
        internal int AdmissionCalls;
        internal int HandledHunterEvents;
        internal ThreatUpdateResult LastThreatUpdate;

        public EyesInTheDarkPlugin()
        {
            _enableAmbientStalkers = new ConfigEntry<bool>(true);
            _hunterSpawnDistance = new ConfigEntry<float>(25f);
            _departures = new EncounterDepartureRuntime(Logger);
            _hunterRuntime = new FirstHunterRuntime(Logger, 711, _departures);
            _huntDirector = new WatcherHarnessHuntDirector();
            _pacing = new WatcherHarnessPacing { RemainingBudget = 100f };
            _guardAwareness = new WatcherHarnessGuardAwareness();
            _hunterCatalog = new HunterCatalogDirector(712);
            _threat = new ThreatState();
        }

        private bool IsFeatureEnabled()
        {
            return FeatureEnabled;
        }

        private static object UiDescription(
            string description, string category, string label, int group, int order,
            AcceptableValueRange<float> range)
        {
            return description;
        }

        private static T ValueOrDefault<T>(ConfigEntry<T> entry, T fallback)
        {
            return entry == null ? fallback : entry.Value;
        }

        private void ObserveThreatUpdate(ThreatUpdateResult update)
        {
            LastThreatUpdate = update;
        }

        private void LogDiagnostic(string message)
        {
            Logger.LogInfo(message);
        }

        private bool CanAdmitEncounter(RuntimeContext context)
        {
            AdmissionCalls++;
            if (DropBudgetOnSecondAdmission && AdmissionCalls >= 2)
                _pacing.RemainingBudget = 0f;
            return AdmissionAllowed;
        }

        private RuntimeContext SampleContext()
        {
            return new RuntimeContext("watcher-harness");
        }

        private HunterSelectionContext CurrentHunterSelectionContext(Hero hero, HuntRegion region)
        {
            return new HunterSelectionContext
            {
                Region = HuntRegion.HornsOfTheSouth,
                PlayerLevel = 50,
                Threat = _threat.Value,
                RemainingBudget = _pacing.RemainingBudget,
                DangerCostMultiplier = 1f,
                SidecarChance = 0f,
                MaximumPackSize = 1,
                AllowEliteEnemies = true
            };
        }

        private WatcherHarnessHuntTuning CurrentHuntTuning()
        {
            return new WatcherHarnessHuntTuning();
        }

        private void HandleHunterRuntimeEvents(string sceneName = null)
        {
            HandledHunterEvents++;
        }

        internal void HarnessConfigureWatcher(
            AmbientStalkerRuntime watcher,
            ThreatState threat,
            Hero hero,
            bool featureEnabled,
            bool ambientEnabled,
            float multiplier,
            float reliefMinimum,
            float reliefMaximum)
        {
            _stalkerRuntime = watcher;
            _threat = threat;
            _trackedHero = hero;
            FeatureEnabled = featureEnabled;
            _enableAmbientStalkers.Value = ambientEnabled;
            _watcherThreatMultiplier = new ConfigEntry<float>(multiplier);
            _watcherKillReliefMinimum = new ConfigEntry<float>(reliefMinimum);
            _watcherKillReliefMaximum = new ConfigEntry<float>(reliefMaximum);
            _watcherIntimidationChance = new ConfigEntry<float>(50f);
            AdmissionCalls = 0;
            HandledHunterEvents = 0;
            DropBudgetOnSecondAdmission = false;
            AdmissionAllowed = true;
            _pacing.RemainingBudget = 100f;
        }

        internal float HarnessWatchingThreatMultiplier()
        {
            return WatchingThreatMultiplier();
        }

        internal void HarnessApplyEarlyWatcherKillRelief()
        {
            ApplyEarlyWatcherKillRelief();
        }

        internal void HarnessTryPromoteWatcher()
        {
            TryPromoteWatcher(new RuntimeContext("watcher-harness"), false);
        }

        internal void HarnessSetThreatBudget(float budget)
        {
            _pacing.RemainingBudget = budget;
        }

        internal bool HarnessHunterIsActive
        {
            get { return _hunterRuntime.IsActive || _hunterRuntime.IsInitializing; }
        }

        internal bool HarnessPendingPlan
        {
            get { return _pendingHuntPlan != null; }
        }

        private void EnterBorrowedHero(Hero hero)
        {
        }

        private void LeaveBorrowedHero()
        {
        }

        private void OnSummonDamageDealt(
            Awaken.TG.Main.Fights.DamageInfo.DamageOutcome outcome)
        {
        }

        private void OnSummonKill(
            Awaken.TG.Main.Fights.DamageInfo.DamageOutcome outcome)
        {
        }
    }
}
