using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace BepInEx.Logging
{
    public sealed class ManualLogSource
    {
        public readonly List<string> Warnings = new List<string>();
        public readonly List<string> Infos = new List<string>();

        public void LogWarning(object value)
        {
            Warnings.Add(value == null ? string.Empty : value.ToString());
        }

        public void LogInfo(object value)
        {
            Infos.Add(value == null ? string.Empty : value.ToString());
        }
    }
}

namespace Awaken.TG.Main.Locations.Spawners
{
    public sealed class BaseLocationSpawner
    {
        public bool NativeAdmission = true;

        public bool CanSpawnWyrdSpawns
        {
            [MethodImpl(MethodImplOptions.NoInlining)]
            get { return NativeAdmission; }
        }
    }
}
