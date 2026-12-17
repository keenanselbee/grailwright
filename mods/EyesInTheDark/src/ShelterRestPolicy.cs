using System;

namespace EyesInTheDark
{
    // A reproducible schedule on the game's clock. Opening/cancelling the
    // popup, splitting a rest, and reloading do not generate a fresh roll.
    internal static class ShelterRestPolicy
    {
        internal const int IntervalMinutes = 15;
        internal const int MaximumContributors = 4;

        internal static bool TryFindInterruption(
            string sceneGuid, long startMinute, int requestedMinutes,
            int reachableEnemies, float chancePerEnemyPerHour,
            out int minutesUntilInterruption)
        {
            minutesUntilInterruption = 0;
            if (string.IsNullOrEmpty(sceneGuid) || startMinute < 0
                || requestedMinutes <= 0 || requestedMinutes > 1440
                || reachableEnemies <= 0 || float.IsNaN(chancePerEnemyPerHour)
                || float.IsInfinity(chancePerEnemyPerHour))
                return false;

            double chance = Math.Max(0d, Math.Min(1d, chancePerEnemyPerHour / 100d));
            int contributors = Math.Min(MaximumContributors, reachableEnemies);
            double intervalChance = 1d - Math.Pow(1d - chance, contributors / 4d);
            long endMinute = startMinute + requestedMinutes;
            for (long interval = startMinute / IntervalMinutes;
                interval <= endMinute / IntervalMinutes; interval++)
            {
                uint hash = Hash(sceneGuid, interval, 0x7c91u);
                if (hash / 4294967296d >= intervalChance)
                    continue;
                long eventMinute = interval * IntervalMinutes
                    + 1 + Hash(sceneGuid, interval, 0xa38du) % IntervalMinutes;
                if (eventMinute > startMinute && eventMinute <= endMinute)
                {
                    minutesUntilInterruption = (int)(eventMinute - startMinute);
                    return true;
                }
            }
            return false;
        }

        private static uint Hash(string identity, long interval, uint salt)
        {
            unchecked
            {
                uint value = 2166136261u ^ salt;
                foreach (char character in identity)
                    value = (value ^ character) * 16777619u;
                value = (value ^ (uint)interval) * 16777619u;
                value = (value ^ (uint)(interval >> 32)) * 16777619u;
                value ^= value >> 16;
                value *= 0x7feb352du;
                value ^= value >> 15;
                value *= 0x846ca68bu;
                return value ^ (value >> 16);
            }
        }
    }
}
