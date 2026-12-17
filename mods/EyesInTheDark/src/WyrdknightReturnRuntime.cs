using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.WyrdStalker;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Memories;
using Awaken.TG.Main.Timing;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Utils;
using BepInEx.Logging;
using HarmonyLib;

namespace EyesInTheDark
{
    internal static class WyrdknightReturnRuntime
    {
        internal const string MemoryContext = "ks.tgfoa.eyes-in-the-dark";
        internal const string DeathTimeKey = "wyrdknight-last-defeat-weather-ticks";
        private static Func<bool> _enabled;
        private static Func<float> _cooldownDays;
        private static Func<Hero, bool> _canSpawn;
        private static ManualLogSource _log;
        private static Type _activeControllerType;
        private static FieldInfo _controller;
        private static PropertyInfo _element;
        private static PropertyInfo _spawned;
        private static PropertyInfo _location;
        private static bool _ready;
        private static bool _failureLogged;

        internal static void Patch(Harmony harmony, Func<bool> enabled,
            Func<float> cooldownDays, Func<Hero, bool> canSpawn, ManualLogSource log)
        {
            _enabled = enabled;
            _cooldownDays = cooldownDays;
            _canSpawn = canSpawn;
            _log = log;
            Type active = typeof(HeroWyrdStalker).Assembly.GetType(
                "Awaken.TG.Main.Heroes.WyrdStalker.ActiveWyrdStalkerControllerBase", true);
            _activeControllerType = active;
            Type controller = active.BaseType;
            _controller = AccessTools.Field(typeof(HeroWyrdStalker), "_controllerBase");
            _element = AccessTools.Property(controller, "Element");
            _spawned = AccessTools.Property(controller, "Spawned");
            _location = AccessTools.Property(controller, "WyrdStalker");
            MethodInfo admission = AccessTools.DeclaredMethod(active, "ShouldSpawn");
            MethodInfo death = AccessTools.Method(typeof(HeroWyrdStalker), "OnWyrdStalkerDeath");
            if (_controller == null || _element == null || _spawned == null
                || _location == null || admission == null || death == null
                || admission.ReturnType != typeof(bool)
                || _location.PropertyType != typeof(WeakModelRef<Location>))
                throw new MissingMemberException("Native Wyrdknight return metadata changed.");

            harmony.Patch(admission,
                prefix: new HarmonyMethod(typeof(WyrdknightReturnRuntime), nameof(BeforeAdmission)),
                transpiler: new HarmonyMethod(typeof(WyrdknightReturnRuntime), nameof(ReplaceDeathGate)));
            harmony.Patch(death,
                postfix: new HarmonyMethod(typeof(WyrdknightReturnRuntime), nameof(AfterDeath)));
            _ready = true;
        }

        internal static void Release()
        {
            _ready = false;
            _enabled = null;
            _cooldownDays = null;
            _canSpawn = null;
            _log = null;
            _activeControllerType = null;
            _controller = null;
            _element = null;
            _spawned = null;
            _location = null;
            _failureLogged = false;
        }

        private static bool IsEnabled()
        {
            return _ready && _enabled != null && _enabled();
        }

        private static HeroWyrdStalker FindStalker(Hero hero)
        {
            if (hero == null || hero.HasBeenDiscarded)
                return null;
            HeroWyrdNight night = hero.TryGetElement<HeroWyrdNight>();
            return night == null ? null : night.TryGetElement<HeroWyrdStalker>();
        }

        // Query only the native controller's exact actor; never scan or adopt NPCs.
        internal static bool IsBusy(Hero hero)
        {
            if (!IsEnabled()) return false;
            try
            {
                HeroWyrdStalker stalker = FindStalker(hero);
                if (stalker == null || stalker.SoulsPickedUpCount < 3) return false;
                object controller = _controller.GetValue(stalker);
                if (controller == null || controller.GetType() != _activeControllerType
                    || !(bool)_spawned.GetValue(controller, null))
                    return false;
                var reference = (WeakModelRef<Location>)_location.GetValue(controller, null);
                Location location;
                if (!reference.TryGet(out location) || location.HasBeenDiscarded)
                    return false;
                NpcElement npc = location.TryGetElement<NpcElement>();
                if (npc != null) return npc.IsAlive;
                // Native death removes NpcElement and leaves a lootable NpcDummy.
                // A location with neither element may still be initializing.
                return location.TryGetElement<NpcDummy>() == null;
            }
            catch (Exception exception)
            {
                ReportFailure(exception);
                return true;
            }
        }

        internal static void Observe(Hero hero)
        {
            if (!IsEnabled() || !ReferenceEquals(hero, Hero.Current)) return;
            try
            {
                HeroWyrdStalker stalker = FindStalker(hero);
                if (stalker == null || !stalker.WyrdStalkerDead) return;
                ContextualFacts facts;
                long now;
                if (TryGetClockAndMemory(out facts, out now))
                    ReadOrStartCooldown(facts, now);
            }
            catch (Exception exception) { ReportFailure(exception); }
        }

        private static bool BeforeAdmission(object __instance, ref bool __result)
        {
            if (!IsEnabled()) return true;
            try
            {
                var stalker = (HeroWyrdStalker)_element.GetValue(__instance, null);
                if (stalker != null && ReferenceEquals(stalker.Hero, Hero.Current)
                    && _canSpawn(stalker.Hero)) return true;
                __result = false;
                return false;
            }
            catch (Exception exception)
            {
                ReportFailure(exception);
                __result = false;
                return false;
            }
        }

        private static IEnumerable<CodeInstruction> ReplaceDeathGate(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            MethodInfo native = AccessTools.PropertyGetter(typeof(HeroWyrdStalker), "WyrdStalkerDead");
            MethodInfo replacement = AccessTools.Method(typeof(WyrdknightReturnRuntime), nameof(IsDefeatBlocking));
            int matches = 0;
            foreach (CodeInstruction instruction in code)
            {
                if (!instruction.Calls(native)) continue;
                instruction.opcode = System.Reflection.Emit.OpCodes.Call;
                instruction.operand = replacement;
                matches++;
            }
            if (matches != 1)
                throw new InvalidOperationException("Expected one native Wyrdknight defeat gate; found " + matches + ".");
            return code;
        }

        // Replace only the read in active spawn admission. The saved native flag,
        // soul progression, native chance, placement, and template choice stay intact.
        private static bool IsDefeatBlocking(HeroWyrdStalker stalker)
        {
            bool dead = stalker.WyrdStalkerDead;
            if (!dead || !IsEnabled() || !ReferenceEquals(stalker.Hero, Hero.Current))
                return dead;
            try
            {
                ContextualFacts facts;
                long now;
                if (!TryGetClockAndMemory(out facts, out now)) return true;
                long defeated = ReadOrStartCooldown(facts, now);
                return !CooldownElapsed(defeated, now, _cooldownDays());
            }
            catch (Exception exception)
            {
                ReportFailure(exception);
                return true;
            }
        }

        private static void AfterDeath(HeroWyrdStalker __instance)
        {
            // Remember native defeats even with returns disabled, so reenabling
            // cannot reuse the expired timestamp of an earlier kill.
            if (!_ready || !ReferenceEquals(__instance.Hero, Hero.Current)
                || Grailwright.Shared.BorrowedHeroContext.IsActive) return;
            try
            {
                ContextualFacts facts;
                long now;
                if (!TryGetClockAndMemory(out facts, out now)) return;
                facts.Set(DeathTimeKey, now.ToString(CultureInfo.InvariantCulture));
                if (_log != null) _log.LogInfo("Wyrdknight defeated; return cooldown started for this save.");
            }
            catch (Exception exception) { ReportFailure(exception); }
        }

        private static bool TryGetClockAndMemory(out ContextualFacts facts, out long now)
        {
            facts = null;
            now = 0;
            GameRealTime clock = World.Any<GameRealTime>();
            if (clock == null || clock.HasBeenDiscarded) return false;
            GameplayMemory memory = World.Services.Get<GameplayMemory>();
            if (memory == null) return false;
            now = clock.WeatherTime.Date.Ticks;
            facts = memory.Context(MemoryContext);
            return true;
        }

        private static long ReadOrStartCooldown(ContextualFacts facts, long now)
        {
            long defeated;
            string stored = facts.Get<string>(DeathTimeKey, null);
            if (!long.TryParse(stored, NumberStyles.None, CultureInfo.InvariantCulture, out defeated)
                || defeated < DateTime.MinValue.Ticks || defeated > now)
            {
                // Already defeated when installed, invalid data, or a rewound clock:
                // begin a full wait instead of granting an immediate repeat.
                defeated = now;
                facts.Set(DeathTimeKey, defeated.ToString(CultureInfo.InvariantCulture));
            }
            return defeated;
        }

        internal static bool CooldownElapsed(long defeated, long now, float days)
        {
            return defeated >= 0 && now >= defeated && !float.IsNaN(days)
                && !float.IsInfinity(days) && days >= 1f && days <= 30f
                && (now - defeated) / (double)TimeSpan.TicksPerDay >= days;
        }

        private static void ReportFailure(Exception exception)
        {
            if (_failureLogged) return;
            _failureLogged = true;
            if (_log != null) _log.LogWarning("Wyrdknight repeat admission withheld: "
                + exception.GetBaseException().Message);
        }
    }
}
