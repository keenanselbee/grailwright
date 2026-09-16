using System;
using System.Reflection;
using Awaken.TG.Main.Locations.Spawners;
using BepInEx.Logging;
using HarmonyLib;

namespace EyesInTheDark
{
    // Gate only new automatic night batches. The native night-change handler,
    // template bookkeeping, existing actors and progression stalker stay native.
    internal static class NativeWyrdspawnControl
    {
        private static Func<bool> _ownsNight;
        private static ManualLogSource _log;
        private static bool _failureLogged;
        private static bool _suppressionLogged;

        public static void Patch(
            Harmony harmony, Func<bool> ownsNight, ManualLogSource log)
        {
            _ownsNight = ownsNight;
            _log = log;
            MethodInfo getter = AccessTools.PropertyGetter(
                typeof(BaseLocationSpawner), "CanSpawnWyrdSpawns");
            if (getter == null || getter.ReturnType != typeof(bool))
            {
                throw new MissingMethodException(
                    "Native automatic Wyrdspawn admission is unavailable");
            }
            harmony.Patch(getter, postfix: new HarmonyMethod(
                typeof(NativeWyrdspawnControl), nameof(AfterCanSpawn)));
        }

        public static void Release()
        {
            _ownsNight = null;
            _log = null;
            _failureLogged = false;
            _suppressionLogged = false;
        }

        private static void AfterCanSpawn(ref bool __result)
        {
            if (!__result || _ownsNight == null)
            {
                return;
            }
            try
            {
                if (_ownsNight())
                {
                    __result = false;
                    if (!_suppressionLogged && _log != null)
                    {
                        _suppressionLogged = true;
                        _log.LogInfo("Eyes owns new automatic Wyrdspawn night "
                            + "batches; ordinary spawns and progression stalkers remain native.");
                    }
                }
            }
            catch (Exception exception)
            {
                // Uncertain ownership always retains the native answer.
                __result = true;
                if (!_failureLogged && _log != null)
                {
                    _failureLogged = true;
                    _log.LogWarning("Native Wyrdspawn admission retained: "
                        + exception.GetBaseException().Message);
                }
            }
        }
    }
}
