using System;
using Awaken.TG.Main.Heroes;
using BepInEx.Configuration;

namespace EyesInTheDark
{
    public sealed partial class EyesInTheDarkPlugin
    {
        private ConfigEntry<bool> _enableWyrdknightReturn;
        private ConfigEntry<float> _wyrdknightReturnDays;

        private void BindWyrdknightConfig()
        {
            _enableWyrdknightReturn = Config.Bind("Wyrdknight", "EnableReturn", true,
                UiDescription("Let the native Wyrdknight return after defeat. Keeps its soul-progression requirements, native strength, spawning, and loot. Coordinates with Eyes encounters so a new hunt or watcher does not overlap it. Independent of gameplay presets.",
                    "Wyrdknight", "Allow Wyrdknight to Return", 15, 10));
            _wyrdknightReturnDays = Config.Bind("Wyrdknight", "ReturnCooldownDays", 3f,
                UiDescription("In-game days after defeat before the Wyrdknight becomes eligible to appear again. Rest and travel advance this weather-clock delay; spawning still requires native Wyrdnight conditions. Saved separately for each playthrough. An already defeated Wyrdknight starts this wait when first observed with the feature enabled.",
                    "Wyrdknight", "Return Cooldown (Game Days)", 15, 20,
                    new AcceptableValueRange<float>(1f, 30f)));
        }

        private bool IsWyrdknightReturnEnabled()
        {
            return CanReceiveEvents && IsFeatureEnabled()
                && !Grailwright.Shared.BorrowedHeroContext.IsActive
                && _enableWyrdknightReturn != null && _enableWyrdknightReturn.Value;
        }

        private void PatchWyrdknightReturn()
        {
            try
            {
                WyrdknightReturnRuntime.Patch(_harmony, IsWyrdknightReturnEnabled,
                    () => _wyrdknightReturnDays.Value, CanAdmitWyrdknight, Logger);
            }
            catch (Exception exception)
            {
                WyrdknightReturnRuntime.Release();
                Logger.LogWarning("Wyrdknight return unavailable; native behavior retained: "
                    + exception.GetBaseException().Message);
            }
        }

        private void ObserveWyrdknight(RuntimeContext context)
        {
            NightObservation observation = context.Observation;
            if (observation.HasPlayableHero && observation.HeroAlive
                && observation.SceneInitialized && !observation.AtTitleScreen
                && !observation.IsLoading && !observation.IsTransitioning
                && !observation.IsTraveling && !observation.IsResting)
                WyrdknightReturnRuntime.Observe(Hero.Current);
        }

        private bool IsWyrdknightEncounterBusy()
        {
            return WyrdknightReturnRuntime.IsBusy(Hero.Current);
        }

        private bool CanAdmitWyrdknight(Hero hero)
        {
            if (!ReferenceEquals(hero, Hero.Current) || _hunterRuntime == null
                || _stalkerRuntime == null || _departures == null)
                return false;
            // Sample at native admission rather than trusting the last polling frame.
            RuntimeContext context = SampleContext();
            NightObservation observation = context.Observation;
            return observation.HasPlayableHero && observation.HeroAlive
                && observation.SceneInitialized && !observation.AtTitleScreen
                && !observation.IsLoading && !observation.IsTransitioning
                && !observation.IsTraveling && !observation.IsResting
                && !observation.IsPrologue && IsKnownValidWyrdNight(context)
                && CanAdmitEncounter(context)
                && HuntRegionResolver.Resolve(context.SceneName) != HuntRegion.Unknown
                && hero.HeroCombat != null && !hero.HeroCombat.IsHeroInFight
                && !_pendingRestHunt && !_hunterRuntime.IsInitializing
                && !_hunterRuntime.IsActive && !_stalkerRuntime.IsBusy
                && !_departures.IsBusy && _huntDirector.State == DirectorState.Roaming;
        }
    }
}
