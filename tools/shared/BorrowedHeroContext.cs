using System;
using System.Reflection;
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
        private const string NoticePluginGuid = "ks.tgfoa.grail-floating-text";
        private static bool _suspended;
        private static Action<Hero> _enter;
        private static Action _leave;
        private static float _nextNotice;
        private static object _noticeProvider;
        private static bool _noticeResolved;
        private static Func<string, string, int, string, string, bool> _showNotice;
        private static Func<string, bool> _cancelNotice;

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
                    if (TryBindNoticeProvider()) _showNotice(
                        LessonSource, "native-encounter-rules", 1,
                        "Borrowed hero: original encounter combat and summoning rules are active. Your usual mod rules resume when you return.",
                        "shield");
                }
                catch { /* Optional presentation must not affect encounter compatibility. */ }
            }
        }

        private static bool TryBindNoticeProvider()
        {
            BepInEx.PluginInfo info;
            if (!BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(NoticePluginGuid, out info)
                || info == null || info.Instance == null) return false;

            if (ReferenceEquals(_noticeProvider, info.Instance) && _noticeResolved)
                return _showNotice != null;

            // Resolve only inside the registered provider's assembly. Cache unsupported
            // providers too, but allow a plugin that loads later to become available.
            _noticeProvider = info.Instance;
            _noticeResolved = true;
            _showNotice = null;
            _cancelNotice = null;
            Type api = info.Instance.GetType().Assembly.GetType("GrailFloatingText.NotificationApi", false);
            if (api == null) return false;
            MethodInfo show = api.GetMethod("TryShowOnceEvent", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(string), typeof(string), typeof(int), typeof(string), typeof(string) }, null);
            MethodInfo cancel = api.GetMethod("CancelOnceEvents", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(string) }, null);
            if (show == null || cancel == null || show.ReturnType != typeof(bool) || cancel.ReturnType != typeof(bool))
                return false;
            _cancelNotice = (Func<string, bool>)Delegate.CreateDelegate(typeof(Func<string, bool>), cancel);
            _showNotice = (Func<string, string, int, string, string, bool>)Delegate.CreateDelegate(
                typeof(Func<string, string, int, string, string, bool>), show);
            return true;
        }

        private static void CancelNotice()
        {
            try
            {
                _cancelNotice?.Invoke(LessonSource);
            }
            catch { }
        }

        internal static void Shutdown()
        {
            CancelNotice();
            _suspended = false;
            _enter = null;
            _leave = null;
            _nextNotice = 0.0f;
            _noticeProvider = null;
            _noticeResolved = false;
            _showNotice = null;
            _cancelNotice = null;
        }
    }
}
