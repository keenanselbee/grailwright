using System;
using Awaken.TG.MVC;
using Awaken.TG.Main.Heroes;
using HarmonyLib;
using UnityEngine;

namespace Grailwright.Shared
{
    // Compiled into each consumer: the native cache is the shared authority.
    internal static class BorrowedHeroContext
    {
        private const string LessonSource = "grailwright.borrowed-hero";
        private static bool _suspended;
        private static Action<Hero> _enter;
        private static Action _leave;
        private static float _nextNotice;

        internal static bool IsActive
        {
            get { return _suspended || World.Any<CachedHeroData>() != null; }
        }

        internal static void Patch(Harmony harmony, Action<Hero> enter, Action leave)
        {
            _enter = enter;
            _leave = leave;
            harmony.Patch(AccessTools.Method(typeof(CachedHeroData), "StashDevelopment"),
                prefix: new HarmonyMethod(typeof(BorrowedHeroContext), nameof(BeforeStash)));
        }

        private static void BeforeStash(Hero hero)
        {
            // The hero instance is reused. Remove owned tweaks before stats are captured.
            _suspended = true;
            _enter(hero);
        }

        internal static void Update(bool showNotice)
        {
            bool cached = World.Any<CachedHeroData>() != null;
            if (cached && !_suspended)
            {
                _suspended = true;
                _enter(Hero.Current);
            }
            else if (!cached && _suspended)
            {
                // Update runs after the native restore/discard/summon-dismissal call stack.
                _suspended = false;
                CancelNotice();
                _leave();
            }
            if (cached && showNotice && Time.unscaledTime >= _nextNotice)
            {
                _nextNotice = Time.unscaledTime + 5.0f;
                try
                {
                    Type api = AccessTools.TypeByName("GrailFloatingText.NotificationApi");
                    api?.GetMethod("TryShowOnceEvent")?.Invoke(null, new object[] {
                        LessonSource, "native-encounter-rules", 1,
                        "Borrowed hero: original encounter combat and summoning rules are active. Your usual mod rules resume when you return.",
                        "shield" });
                }
                catch { /* Optional presentation must not affect encounter compatibility. */ }
            }
        }

        private static void CancelNotice()
        {
            try
            {
                AccessTools.TypeByName("GrailFloatingText.NotificationApi")?
                    .GetMethod("CancelOnceEvents")?.Invoke(null, new object[] { LessonSource });
            }
            catch { }
        }

        internal static void Shutdown()
        {
            CancelNotice();
            _suspended = false;
            _enter = null;
            _leave = null;
        }
    }
}
