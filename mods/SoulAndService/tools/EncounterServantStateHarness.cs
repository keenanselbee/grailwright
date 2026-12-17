using System;
using System.Collections.Generic;
using System.Linq;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes.Stats;
using Awaken.TG.Main.Locations;
using UnityEngine;

// The complete production sidecar is linked into this executable. The doubles
// expose only native state/stat APIs and existing S&S dependencies, so new spend,
// refund, dependent-spawn, or service-ending calls cannot silently pass this suite.
namespace EncounterServantStateHarness
{
    public static class Program
    {
        internal static int Assertions;
        public static int Main()
        {
            try
            {
                SoulAndService.SoulSalvageRuntime.TestCaptureAndRestore();
                SoulAndService.SoulSalvageRuntime.TestOrdinaryPersistenceIndependence();
                SoulAndService.SoulSalvageRuntime.TestMinibossHealth();
                SoulAndService.SoulSalvageRuntime.TestInvalidAndChangedServices();
                Console.WriteLine("Encounter servant sidecar: " + Assertions + " assertions passed.");
                return 0;
            }
            catch (Exception exception) { Console.Error.WriteLine(exception); return 1; }
        }
        internal static void Check(bool condition, string scenario)
        {
            Assertions++;
            if (!condition) throw new Exception("Encounter sidecar regression: " + scenario);
        }
        internal static void Close(float expected, float actual, string scenario)
        {
            Check(!float.IsNaN(actual) && Math.Abs(expected - actual) < 0.00001f, scenario);
        }
        internal static void Reject(Action action, string scenario)
        {
            bool rejected = false;
            try { action(); } catch (InvalidOperationException) { rejected = true; }
            Check(rejected, scenario);
        }
    }
}

namespace UnityEngine
{
    public struct Vector3 { public float x; }
    public struct Quaternion { public float x; }
    public static class Mathf
    {
        public static float Clamp01(float value) { return Math.Max(0, Math.Min(1, value)); }
    }
}
namespace Awaken.TG.MVC
{
    public class Model { public string ID; public bool HasBeenDiscarded, MarkedNotSaved; }
    public static class World
    {
        public static readonly List<Location> Locations = new List<Location>();
        public static IEnumerable<T> All<T>() { return Locations.Cast<T>(); }
    }
}
namespace Awaken.TG.Main.Locations
{
    public enum LocationInteractability { Hidden }
    public class Location : Model
    {
        public Vector3 Coords;
        public Quaternion Rotation;
        public bool Hidden;
        public readonly HashSet<Type> Removed = new HashSet<Type>();
        public void SetInteractability(LocationInteractability value) { Hidden = true; }
        public void RemoveElementsOfType<T>() { Removed.Add(typeof(T)); }
    }
}
namespace Awaken.TG.Main.Locations.Actions { public class SearchAction { } }
namespace Awaken.TG.Main.Heroes.Thievery { public class PickpocketAction { } }
namespace Awaken.TG.Main.Locations.Attachments.Elements { public class AliveLocationDeathReward { } }
namespace Awaken.TG.Main.Character { public class PreventExpRewardMarker { } }
namespace Awaken.TG.Main.Heroes.Stats
{
    public class Stat { public float Value = 100; }
    public class StatTweak : Model
    {
        public static int Created;
        public static StatTweak Multi(Stat stat, float multiplier, object unused, object owner)
        {
            Created++;
            stat.Value *= multiplier;
            return new StatTweak();
        }
    }
}
namespace Awaken.TG.Main.Fights.NPCs
{
    public class NpcHealthRegeneration { }
    public class HealthStat
    {
        public Stat Maximum;
        public float ModifiedValue;
        public float Percentage { get { return ModifiedValue / Maximum.Value; } }
        public void SetToFull() { ModifiedValue = Maximum.Value; }
        public void DecreaseBy(float value) { ModifiedValue -= value; }
    }
    public class AliveStats { public Stat MaxHealth = new Stat(); }
    public class NpcElement : Model
    {
        public Location ParentModel = new Location();
        public AliveStats AliveStats = new AliveStats();
        public HealthStat Health;
        public readonly HashSet<Type> Removed = new HashSet<Type>();
        public readonly HashSet<Type> Markers = new HashSet<Type>();
        public NpcElement() { Health = new HealthStat { Maximum = AliveStats.MaxHealth, ModifiedValue = 40 }; }
        public void RemoveElementsOfType<T>() { Removed.Add(typeof(T)); }
        public void AddMarkerElement<T>() { Markers.Add(typeof(T)); }
    }
}
namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    public class NpcHeroSummon : Model { public NpcElement ParentModel = new NpcElement(); }
}

namespace SoulAndService
{
    internal class Setting { internal bool Value; }
    internal class SoulAndServicePlugin
    {
        internal static SoulAndServicePlugin Instance;
        internal Setting PersistentServants = new Setting();
    }
    internal static class SoulforgedRuntime
    {
        internal static int RestoreCalls, RestoredRank;
        internal static float RestoredMaximum, RestoredDamage, RestoredEmpowerment;
        internal static float FinalMaximumBonus;
        internal static void Reset()
        {
            RestoreCalls = RestoredRank = 0;
            RestoredMaximum = RestoredDamage = RestoredEmpowerment = FinalMaximumBonus = 0;
        }
        internal static void GetPersistenceState(NpcHeroSummon summon, out float maximum,
            out float damage, out int rank) { maximum = 150; damage = 555; rank = 8; }
        internal static void RestorePersistenceState(NpcHeroSummon summon, float maximum,
            float damage, int rank, float empowerment)
        {
            RestoreCalls++;
            RestoredMaximum = maximum;
            RestoredDamage = damage;
            RestoredRank = rank;
            RestoredEmpowerment = empowerment;
            summon.ParentModel.AliveStats.MaxHealth.Value += FinalMaximumBonus;
        }
    }
    internal static class SummonRuntime
    {
        internal static float GetEmpowermentCombatMultiplier(string id) { return 1.37f; }
    }
    internal static class SoulProgressionRuntime
    {
        internal static float GetQualityHealthMultiplier(int quality) { return 1.5f; }
    }
    internal static class TransientServantSaveRuntime
    {
        internal static Location Marked;
        internal static void Mark(Location location) { Marked = location; }
    }
    internal static class RestoringOrderRuntime
    {
        internal static int Observations;
        internal static void ObserveServant(NpcHeroSummon summon, string source) { Observations++; }
    }
    internal static class ReanimationGlyphRuntime
    {
        internal static int Attached;
        internal static void Attach(string id, NpcElement npc) { Attached++; }
    }
    internal static partial class SoulSalvageRuntime
    {
        private sealed class ReanimationRecord
        {
            internal Location SourceCorpse, RaisedLocation;
            internal NpcElement RaisedNpc;
            internal StatTweak QualityHealthTweak;
            internal string SourceId;
            internal bool ServiceInitialized, IsMiniboss;
            internal Vector3 LastSafeCoords;
            internal Quaternion LastSafeRotation;
            internal int QualityTier, Investment, EmpowermentInvestment;
        }
        private sealed class OrdinarySummonInvestment { internal int Investment, EmpowermentInvestment; }
        private static readonly Dictionary<string, ReanimationRecord> Reanimations = new Dictionary<string, ReanimationRecord>();
        private static readonly Dictionary<string, OrdinarySummonInvestment> OrdinarySummonInvestments = new Dictionary<string, OrdinarySummonInvestment>();
        private static readonly List<NpcHeroSummon> PendingLegacyRaisedRestores = new List<NpcHeroSummon>();
        private static int RaisedSaves, OrdinarySaves, Portraits;
        private static void SetSummonSavedState(NpcHeroSummon summon, bool persistent)
        {
            if (!persistent) summon.ParentModel.ParentModel.MarkedNotSaved = true;
        }
        private static bool EnsureRaisedServantPortrait(NpcElement npc) { Portraits++; return true; }
        private static void SavePersistentReanimation(string id, ReanimationRecord record)
        {
            if (SoulAndServicePlugin.Instance.PersistentServants.Value) RaisedSaves++;
        }
        private static void SaveOrdinarySummonInvestment(string id, OrdinarySummonInvestment investment) { OrdinarySaves++; }

        private static void ResetFixture()
        {
            Reanimations.Clear();
            OrdinarySummonInvestments.Clear();
            PendingLegacyRaisedRestores.Clear();
            World.Locations.Clear();
            SoulAndServicePlugin.Instance = new SoulAndServicePlugin();
            SoulforgedRuntime.Reset();
            StatTweak.Created = RaisedSaves = OrdinarySaves = Portraits = 0;
            TransientServantSaveRuntime.Marked = null;
            RestoringOrderRuntime.Observations = ReanimationGlyphRuntime.Attached = 0;
        }

        private static ReanimationRecord Record(NpcHeroSummon summon)
        {
            ReanimationRecord record = new ReanimationRecord {
                SourceId = "source", SourceCorpse = new Location { ID = "source" },
                RaisedNpc = summon.ParentModel, RaisedLocation = summon.ParentModel.ParentModel,
                ServiceInitialized = true, QualityTier = 2, Investment = 48,
                EmpowermentInvestment = 24, QualityHealthTweak = new StatTweak()
            };
            Reanimations[summon.ID] = record;
            return record;
        }

        internal static void TestCaptureAndRestore()
        {
            ResetFixture();
            NpcHeroSummon original = new NpcHeroSummon { ID = "raised" };
            ReanimationRecord record = Record(original);
            StatTweak oldTweak = record.QualityHealthTweak;
            PendingLegacyRaisedRestores.Add(original);
            EncounterServantState state = CaptureEncounterState(original);
            Check(ReferenceEquals(Reanimations[original.ID], record) && record.ServiceInitialized
                && ReferenceEquals(record.QualityHealthTweak, oldTweak), "capture leaves original service untouched");
            Check(state.SummonId == original.ID, "sidecar retains exact native summon identity");
            Reject(() => RestoreEncounterStateBeforeInit(original, state), "restore requires a successful detach");
            DetachEncounterState(state);
            DetachEncounterState(state);
            Check(Reanimations.Count == 0 && PendingLegacyRaisedRestores.Count == 0,
                "detach removes only active and pending registry links");
            Check(record.Investment == 48 && record.EmpowermentInvestment == 24
                && record.ServiceInitialized && ReferenceEquals(record.QualityHealthTweak, oldTweak),
                "detach leaves payments, active service, and old model tweaks intact until native disposal");
            Reject(() => RestoreEncounterStateBeforeInit(new NpcHeroSummon { ID = "wrong" }, state),
                "a different native identity cannot acquire the captured service");
            record.SourceCorpse.HasBeenDiscarded = true;
            Location discardedSource = new Location { ID = "source", HasBeenDiscarded = true };
            Location sourceReloaded = new Location { ID = "source" };
            World.Locations.Add(discardedSource);
            World.Locations.Add(sourceReloaded);
            NpcHeroSummon restored = new NpcHeroSummon { ID = "raised" };
            restored.ParentModel.ParentModel.Coords = new Vector3 { x = 7 };
            restored.ParentModel.ParentModel.Rotation = new Quaternion { x = 9 };
            RestoreEncounterStateBeforeInit(restored, state);
            RestoreEncounterStateBeforeInit(restored, state);
            Check(ReferenceEquals(Reanimations[restored.ID], record)
                && ReferenceEquals(record.RaisedNpc, restored.ParentModel)
                && ReferenceEquals(record.RaisedLocation, restored.ParentModel.ParentModel),
                "restored native objects rebind the original service record");
            Check(ReferenceEquals(record.SourceCorpse, sourceReloaded) && sourceReloaded.Hidden,
                "source reconnects by exact identity, excluding discarded models");
            Check(record.QualityHealthTweak == null && !record.ServiceInitialized,
                "restoration clears stale max-health tweak and waits for completion");
            Check(record.LastSafeCoords.x == 7 && record.LastSafeRotation.x == 9,
                "new native location supplies safe placement state");
            Check(ReferenceEquals(TransientServantSaveRuntime.Marked, restored.ParentModel.ParentModel)
                && RestoringOrderRuntime.Observations == 1, "transient and encounter identity attach exactly once");
            SoulforgedRuntime.FinalMaximumBonus = 20;
            CompleteEncounterStateRestore(restored, state);
            Check(record.ServiceInitialized && record.QualityHealthTweak.MarkedNotSaved,
                "quality tweak is rebuilt unsaved before service resumes");
            Close(170, restored.ParentModel.AliveStats.MaxHealth.Value, "quality plus final restore modifiers compose");
            Close(68, restored.ParentModel.Health.ModifiedValue, "40 percent Health restores after all maximum modifiers");
            Close(150, SoulforgedRuntime.RestoredMaximum, "original rank-health baseline retained");
            Close(555, SoulforgedRuntime.RestoredDamage, "exact accumulated damage retained");
            Close(1.37f, SoulforgedRuntime.RestoredEmpowerment, "exact Empowerment roll retained");
            Check(SoulforgedRuntime.RestoredRank == 8, "earned rank remains unchanged");
            Check(Portraits == 1 && ReanimationGlyphRuntime.Attached == 1,
                "portrait and body glyph restore once");
            Check(restored.ParentModel.ParentModel.Removed.Count == 3
                && restored.ParentModel.Removed.Contains(typeof(NpcHealthRegeneration))
                && restored.ParentModel.Markers.Contains(typeof(Awaken.TG.Main.Character.PreventExpRewardMarker)),
                "restored raised copy retains its no-loot, no-XP, and regeneration boundaries");
            Check(RaisedSaves == 0 && OrdinarySaves == 0,
                "encounter preservation does not enable durable persistence");
            CompleteEncounterStateRestore(restored, state);
            Check(StatTweak.Created == 1 && SoulforgedRuntime.RestoreCalls == 1
                && Portraits == 1 && ReanimationGlyphRuntime.Attached == 1,
                "repeated completion cannot stack health or progression effects");
        }

        internal static void TestOrdinaryPersistenceIndependence()
        {
            foreach (bool persistent in new[] { false, true })
            {
                ResetFixture();
                SoulAndServicePlugin.Instance.PersistentServants.Value = persistent;
                NpcHeroSummon original = new NpcHeroSummon { ID = "ordinary" };
                OrdinarySummonInvestment investment = new OrdinarySummonInvestment {
                    Investment = 23, EmpowermentInvestment = 11
                };
                OrdinarySummonInvestments[original.ID] = investment;
                EncounterServantState state = CaptureEncounterState(original);
                DetachEncounterState(state);
                NpcHeroSummon restored = new NpcHeroSummon { ID = original.ID };
                RestoreEncounterStateBeforeInit(restored, state);
                CompleteEncounterStateRestore(restored, state);
                Check(ReferenceEquals(OrdinarySummonInvestments[original.ID], investment)
                    && investment.Investment == 23 && investment.EmpowermentInvestment == 11,
                    "ordinary exact investments survive independently of persistent-servant setting");
                Check(restored.ParentModel.ParentModel.MarkedNotSaved == !persistent,
                    "ordinary restored model follows the existing save-admission setting");
                Check(OrdinarySaves == (persistent ? 1 : 0) && RaisedSaves == 0,
                    "ordinary durable facts write only when persistence is enabled");
                Close(40, restored.ParentModel.Health.ModifiedValue, "ordinary Health fraction survives");
                Check(StatTweak.Created == 0 && Portraits == 0 && ReanimationGlyphRuntime.Attached == 0,
                    "ordinary summons receive no raised-body quality or presentation effects");
            }
        }

        internal static void TestMinibossHealth()
        {
            ResetFixture();
            SoulAndServicePlugin.Instance.PersistentServants.Value = true;
            NpcHeroSummon original = new NpcHeroSummon { ID = "miniboss" };
            ReanimationRecord record = Record(original);
            record.IsMiniboss = true;
            EncounterServantState state = CaptureEncounterState(original);
            DetachEncounterState(state);
            NpcHeroSummon restored = new NpcHeroSummon { ID = original.ID };
            RestoreEncounterStateBeforeInit(restored, state);
            CompleteEncounterStateRestore(restored, state);
            Close(50, restored.ParentModel.AliveStats.MaxHealth.Value,
                "miniboss uses its existing half-health contract instead of ordinary quality multiplier");
            Close(20, restored.ParentModel.Health.ModifiedValue, "miniboss Health percentage survives max-health reduction");
            Check(RaisedSaves == 1 && OrdinarySaves == 0, "raised durable persistence follows its existing setting");
            Check(ReferenceEquals(record.SourceCorpse, Reanimations[original.ID].SourceCorpse)
                && record.Investment == 48 && record.EmpowermentInvestment == 24,
                "miniboss source and exact investments remain owned by the original service");
        }

        internal static void TestInvalidAndChangedServices()
        {
            ResetFixture();
            Reject(() => CaptureEncounterState(null), "null servant is not capturable");
            Reject(() => CaptureEncounterState(new NpcHeroSummon { ID = "discarded", HasBeenDiscarded = true }),
                "discarded servant is not capturable");
            NpcHeroSummon pending = new NpcHeroSummon { ID = "pending" };
            Record(pending).ServiceInitialized = false;
            Reject(() => CaptureEncounterState(pending), "raised service must finish initial setup before capture");
            foreach (string changed in new[] { "discarded", "missing-record", "different-record", "different-investment" })
            {
                ResetFixture();
                NpcHeroSummon original = new NpcHeroSummon { ID = "raised" };
                ReanimationRecord record = Record(original);
                EncounterServantState state = CaptureEncounterState(original);
                if (changed == "discarded") original.HasBeenDiscarded = true;
                if (changed == "missing-record") Reanimations.Remove(original.ID);
                if (changed == "different-record") Reanimations[original.ID] = new ReanimationRecord();
                if (changed == "different-investment") OrdinarySummonInvestments[original.ID] = new OrdinarySummonInvestment();
                Reject(() => DetachEncounterState(state), "changed or ended service cannot detach stale capture: " + changed);
                if (changed != "missing-record")
                    Check(Reanimations.ContainsKey(original.ID), "rejected detach cannot remove the current service");
                Check(record.Investment == 48 && record.EmpowermentInvestment == 24,
                    "rejected detach preserves original recorded payments");
            }
            ResetFixture();
            NpcHeroSummon root = new NpcHeroSummon { ID = "raised" };
            Record(root);
            EncounterServantState held = CaptureEncounterState(root);
            DetachEncounterState(held);
            NpcHeroSummon restoredRoot = new NpcHeroSummon { ID = root.ID };
            RestoreEncounterStateBeforeInit(restoredRoot, held);
            restoredRoot.HasBeenDiscarded = true;
            Reject(() => CompleteEncounterStateRestore(restoredRoot, held),
                "discarded restored servant cannot complete service");
            Check(SoulforgedRuntime.RestoreCalls == 0 && StatTweak.Created == 0,
                "invalid completion applies no partial stat or progression effects");
        }

        private static void Check(bool condition, string scenario) { EncounterServantStateHarness.Program.Check(condition, scenario); }
        private static void Close(float expected, float actual, string scenario) { EncounterServantStateHarness.Program.Close(expected, actual, scenario); }
        private static void Reject(Action action, string scenario) { EncounterServantStateHarness.Program.Reject(action, scenario); }
    }
}
