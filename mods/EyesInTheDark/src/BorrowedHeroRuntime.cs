using System;
using Awaken.TG.Main.Heroes;

namespace EyesInTheDark
{
    public sealed partial class EyesInTheDarkPlugin
    {
        private void EnterBorrowedHero(Hero hero)
        {
            // Invalidate gameplay first: optional cleanup must never prevent
            // the native character snapshot or leave activity callbacks armed.
            _threat.NotifyLoad();
            _activity.ResetNight();
            _pacing.Reset();
            _notificationCooldowns.Reset();
            ResetBattlecryState();
            ResetRestRisk();
            _hasContext = false;
            _wasFeatureEnabled = false;
            _hasKnownProtectionState = false;
            _restAtmosphereReconciliationPending = false;
            _visualLoadContinuityPending = false;
            ReleaseForBorrowedHero(() => ResetHuntRuntime("borrowed hero", true));
            ReleaseForBorrowedHero(() => _worldTimescale?.Release(VanillaCycleMinutes()));
            ReleaseForBorrowedHero(() => _meter?.Release());
            ReleaseForBorrowedHero(() => _boundary?.Release());
            ReleaseForBorrowedHero(() => _wyrdVisuals?.Release());
            ReleaseForBorrowedHero(UnbindGftBuiltInEventClaims);
            ReleaseForBorrowedHero(RefreshActiveRestAvailability);
        }

        private void LeaveBorrowedHero()
        {
            // Same Hero instance; resample rather than replaying elapsed time.
            _threat.NotifyLoad();
            _activity.ResetNight();
            _hasContext = false;
            _pollElapsed = StatePollIntervalSeconds;
            _lastThreatClockSeconds = _activeRealTimeClock.Seconds;
            BindGftBuiltInEventClaims();
        }

        private void ReleaseForBorrowedHero(Action release)
        {
            try { release(); }
            catch (Exception exception)
            {
                Logger.LogWarning("Borrowed-hero cleanup could not release an Eyes-owned component: "
                    + exception.GetBaseException().Message);
            }
        }
    }
}
