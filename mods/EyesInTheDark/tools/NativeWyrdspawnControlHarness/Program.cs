using System;
using Awaken.TG.Main.Locations.Spawners;
using BepInEx.Logging;
using HarmonyLib;

namespace EyesInTheDark
{
    internal static class Program
    {
        private static int Main()
        {
            Harmony harmony = new Harmony(
                "ks.tgfoa.eyes-in-the-dark.native-wyrdspawn-fixture");
            Harmony failureHarmony = new Harmony(
                "ks.tgfoa.eyes-in-the-dark.native-wyrdspawn-failure-fixture");
            BaseLocationSpawner spawner = new BaseLocationSpawner();
            ManualLogSource log = new ManualLogSource();
            bool ownsNight = false;
            int callbacks = 0;
            try
            {
                NativeWyrdspawnControl.Patch(
                    harmony,
                    () =>
                    {
                        callbacks++;
                        return ownsNight;
                    },
                    log);

                Require(spawner.CanSpawnWyrdSpawns,
                    "Unowned native admission stays enabled.");
                Require(callbacks == 1,
                    "The ownership callback observes enabled native admission.");

                ownsNight = true;
                Require(!spawner.CanSpawnWyrdSpawns,
                    "Owned night suppresses only enabled native admission.");
                Require(log.Infos.Count == 1,
                    "First owned suppression logs one bounded info line.");
                Require(!spawner.CanSpawnWyrdSpawns,
                    "Repeated owned admission remains suppressed.");
                Require(log.Infos.Count == 1,
                    "Repeated owned suppression does not repeat the info line.");

                int beforeNativeFalse = callbacks;
                spawner.NativeAdmission = false;
                Require(!spawner.CanSpawnWyrdSpawns,
                    "Native false admission remains false.");
                Require(callbacks == beforeNativeFalse,
                    "Native false admission does not invoke ownership.");

                spawner.NativeAdmission = true;
                NativeWyrdspawnControl.Release();
                Require(spawner.CanSpawnWyrdSpawns,
                    "Release restores native admission while the patch remains installed.");
                Require(callbacks == beforeNativeFalse,
                    "Release clears the ownership callback.");
                harmony.UnpatchSelf();
                Require(spawner.CanSpawnWyrdSpawns,
                    "Harmony unpatch restores the no-inline native getter.");

                NativeWyrdspawnControl.Patch(
                    failureHarmony,
                    () => { throw new InvalidOperationException("fixture callback"); },
                    log);
                Require(spawner.CanSpawnWyrdSpawns,
                    "Callback failure retains native admission.");
                Require(spawner.CanSpawnWyrdSpawns,
                    "Repeated callback failure retains native admission.");
                Require(log.Warnings.Count == 1,
                    "Callback failure logs one bounded warning.");

                NativeWyrdspawnControl.Release();
                failureHarmony.UnpatchSelf();
                Require(spawner.CanSpawnWyrdSpawns,
                    "Failure-path unpatch restores the no-inline native getter.");
                Console.WriteLine(
                    "Native Wyrdspawn gate fixture passed: callbacks="
                    + callbacks + ", warnings=" + log.Warnings.Count + ".");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
            finally
            {
                NativeWyrdspawnControl.Release();
                harmony.UnpatchSelf();
                failureHarmony.UnpatchSelf();
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
