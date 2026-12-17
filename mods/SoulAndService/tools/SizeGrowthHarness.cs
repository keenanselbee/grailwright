using System;
using System.Collections.Generic;

namespace SizeGrowthHarness
{
    internal class Model
    {
        internal string ID;
    }

    internal sealed class NpcHeroSummon : Model
    {
    }

    internal sealed class ConfigEntry
    {
        internal float Value;
    }

    internal sealed class SoulAndServicePlugin
    {
        internal static SoulAndServicePlugin Instance;
        internal ConfigEntry ServantSizeGrowthPercent;
        internal ConfigEntry SoulforgedDamagePerRank = null;
    }

    internal static class Mathf
    {
        internal static float Min(float left, float right)
        {
            return Math.Min(left, right);
        }

        internal static float Clamp(float value, float minimum, float maximum)
        {
            return Math.Max(minimum, Math.Min(maximum, value));
        }

        internal static float Clamp01(float value)
        {
            return Math.Max(0.0f, Math.Min(1.0f, value));
        }
    }

    internal static partial class SoulforgedRuntime
    {
        internal static int Rank;

        internal static int GetEffectiveRank(string summonId)
        {
            return Rank;
        }
    }

    internal static partial class SummonRuntime
    {
        internal sealed class EmpowermentState
        {
            internal bool IsEmpowered;
            internal float SizeMultiplier;
            internal float CombatMultiplier;
        }

        internal static readonly Dictionary<string, EmpowermentState>
            EmpowermentStates = new Dictionary<string, EmpowermentState>();
    }

    public static class Program
    {
        public static void Run()
        {
            NpcHeroSummon servant = new NpcHeroSummon { ID = "existing-servant" };
            SummonRuntime.EmpowermentState empowerment =
                new SummonRuntime.EmpowermentState
                {
                    IsEmpowered = true,
                    SizeMultiplier = 1.20f,
                    CombatMultiplier = 1.50f
                };
            SummonRuntime.EmpowermentStates[servant.ID] = empowerment;
            SoulforgedRuntime.Rank = 17;

            SoulAndServicePlugin.Instance = null;
            AssertClose(1.30f, SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                "Unbound configuration retains full growth");
            SoulAndServicePlugin plugin = new SoulAndServicePlugin();
            SoulAndServicePlugin.Instance = plugin;
            AssertClose(1.30f, SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                "Missing additive setting retains full growth");
            plugin.ServantSizeGrowthPercent = new ConfigEntry();
            AssertClose(1.0f, SummonRuntime.GetCombinedVisualSizeMultiplier(null),
                "Absent servant has original scale");

            foreach (int rank in new[] { 0, 1, 8, 10, 17 })
            {
                SoulforgedRuntime.Rank = rank;
                foreach (float empowerSize in new[] { 1.0f, 1.05f, 1.12f, 1.20f })
                {
                    empowerment.IsEmpowered = empowerSize > 1.0f;
                    empowerment.SizeMultiplier = empowerSize;
                    float fullSize = Math.Min(1.30f,
                        (1.0f + rank * 0.005f) * empowerSize);
                    foreach (float percent in new[] { 0.0f, 25.0f, 50.0f, 100.0f })
                    {
                        plugin.ServantSizeGrowthPercent.Value = percent;
                        AssertClose(1.0f + (fullSize - 1.0f) * percent / 100.0f,
                            SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                            "Rank/Empowerment growth matrix");
                        AssertClose(1.0f + rank * 0.01f,
                            SoulforgedRuntime.GetMultiplier(servant.ID),
                            "Growth setting preserves Soulforged resistance bonus");
                        AssertClose(1.0f + rank * 0.02f,
                            SoulforgedRuntime.GetDamageMultiplier(servant.ID),
                            "Growth setting preserves Soulforged damage bonus");
                        AssertClose(empowerment.IsEmpowered ? 1.50f : 1.0f,
                            SummonRuntime.GetEmpowermentCombatMultiplier(servant.ID),
                            "Growth setting preserves Empowerment combat bonus");
                    }
                }
            }

            SoulforgedRuntime.Rank = 17;
            empowerment.IsEmpowered = true;
            empowerment.SizeMultiplier = 1.20f;
            plugin.ServantSizeGrowthPercent.Value = 100.0f;
            AssertClose(1.30f, SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                "Full combined growth remains capped");
            plugin.ServantSizeGrowthPercent.Value = 50.0f;
            AssertClose(1.15f, SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                "Half growth scales the capped combined result once");
            plugin.ServantSizeGrowthPercent.Value = 0.0f;
            AssertClose(1.0f, SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                "Live zero restores existing servant baseline");
            plugin.ServantSizeGrowthPercent.Value = 100.0f;
            AssertClose(1.30f, SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                "Live restoration does not compound existing growth");
            plugin.ServantSizeGrowthPercent.Value = -20.0f;
            AssertClose(1.0f, SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                "Negative values cannot shrink servants");
            plugin.ServantSizeGrowthPercent.Value = 150.0f;
            AssertClose(1.30f, SummonRuntime.GetCombinedVisualSizeMultiplier(servant),
                "Excess values cannot bypass the growth ceiling");
            AssertClose(1.20f, empowerment.SizeMultiplier,
                "Visual preference preserves recorded Empowerment growth");
            AssertClose(1.50f, empowerment.CombatMultiplier,
                "Visual preference preserves the recorded Empowerment roll");
        }

        private static void AssertClose(float expected, float actual, string scenario)
        {
            if (float.IsNaN(actual) || Math.Abs(expected - actual) > 0.000001f)
            {
                throw new InvalidOperationException(scenario + ": expected "
                    + expected + ", got " + actual);
            }
        }
    }
}
