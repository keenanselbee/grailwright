using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;

namespace Grailwright.Shared { public enum CorpseQualityTier { Meager, Worthy, Potent, Prime } }
namespace VanillaSummonEconomyHarness
{
    public class Model { public string ID; public bool MarkedNotSaved; }
    public class Hero { public static Hero Current = new Hero(); }
    public class Item { }
    public enum CastingHand { MainHand, OffHand }
    public class HealthElement { public object ParentModel; }
    public class NpcElement : Model
    {
        public Model ParentModel = new Model();
        public NpcHeroSummon Summon;
        public HealthElement HealthElement;
        public T TryGetElement<T>() where T : class { return Summon as T; }
        public void OnCompletelyInitialized(Action action) { action(); }
    }
    public class NpcHeroSummon : Model
    {
        public object Ally = Hero.Current;
        public Item Item = new Item();
        public NpcElement ParentModel = new NpcElement();
        public bool HasBeenDiscarded;
        public void Destroy() { HasBeenDiscarded = true; }
    }
    public class NpcHeroPetAlly : NpcHeroSummon { }
    public static class TransientServantSaveRuntime
    {
        public static readonly HashSet<Model> Copies = new HashSet<Model>();
        public static bool IsRaisedCopy(Model location) { return Copies.Contains(location); }
    }
    public class Setting { public bool Value = true; }
    public class SoulAndServicePlugin
    {
        public static SoulAndServicePlugin Instance = new SoulAndServicePlugin();
        public bool IsEnabled = true;
        public bool KeepVanillaSummonsEffective;
        public Setting PersistentServants = new Setting();
        public Setting SoulSalvageOverhaul = new Setting();
        public void LogDiagnostic(string message) { }
        public void LogWarning(string message) { }
    }
    public static class ServantScopeRuntime
    {
        public static bool IsVanillaSummon(NpcHeroSummon summon)
        {
            return summon != null && SoulAndServicePlugin.Instance.KeepVanillaSummonsEffective
                && !SoulSalvageRuntime.HasRaisedProvenance(summon);
        }
    }
    public static class EncounterHostRuntime { public static bool IsRestoringSummon(NpcHeroSummon summon) { return false; } }
    public static class RestoringOrderRuntime { public static void TraceDestroy(NpcHeroSummon summon) { } }
    public static class Mathf { public static int Clamp(int value, int minimum, int maximum) { return Math.Min(maximum, Math.Max(minimum, value)); } }
    public static class SoulProgressionRuntime
    {
        public static int Charges;
        public static int GetNecromanticPower() { return 0; }
        public static bool TrySpendSoulVigor(int cost, out int before, out int after)
        { Charges++; before = 100; after = 100 - cost; return true; }
        public static void ShowSoulVigorWanesAfterSpend(int before, int after) { }
        public static void ShowSummonCreated(string name, int cost) { }
        public static void ShowInsufficientSoulVigor(int cost) { }
        public static int GetScaledCorpseSoulVigorAward(int value, float fraction) { return (int)Math.Round(value * fraction); }
    }
    public static class SoulSalvageRuntime
    {
        private const float ServantFinalRewardFraction = 0.75f;
        private sealed class OrdinarySummonInvestment
        {
            internal int InvestedSoulVigor;
            internal int EmpowermentSoulVigorInvestment;
            internal Grailwright.Shared.CorpseQualityTier QualityTier;
        }
        private struct CastState { internal bool IsSoulSalvage; internal bool IsHeavy; internal Item Item; }
        private sealed class ReanimationRecord { internal bool DismissedAsRemains; }
        private static bool _lightCastActive, _heavyCastActive, _lightHarvestCompleted, _nativeSummonCastHandled, _nativeSoulRendDispatch, _lightPreserveTarget;
        private static float _lightResolvedManaReturn;
        private static NpcHeroSummon _lightTarget, _heavyTarget, _pendingLightLayerPreserveSummon = null;
        private static NpcHeroSummon FocusedManaged;
        private static bool CastItemValid = true;
        private static readonly Item CastItem = new Item();
        private static int Fallbacks, Harvests;
        private static readonly ConditionalWeakTable<NpcHeroSummon, object> RestoredOrdinarySummons = new ConditionalWeakTable<NpcHeroSummon, object>();
        private static readonly Dictionary<string, ReanimationRecord> Reanimations = new Dictionary<string, ReanimationRecord>();
        private static readonly Dictionary<string, OrdinarySummonInvestment> OrdinarySummonInvestments = new Dictionary<string, OrdinarySummonInvestment>();
        private static readonly List<NpcHeroSummon> PendingLegacyRaisedRestores = new List<NpcHeroSummon>();
        private static readonly Dictionary<string, int> Facts = new Dictionary<string, int>();
        private static int ReadPersistedInt(string id, string name) { int value; return Facts.TryGetValue(id + "." + name, out value) ? value : 0; }
        private static void WritePersistedInt(string id, string name, int value) { Facts[id + "." + name] = value; }
        private static void SetSummonSavedState(NpcHeroSummon summon, bool persistent) { summon.ParentModel.MarkedNotSaved = !persistent; }
        private static void EnsureRaisedPersistenceSceneListener() { }
        private static Grailwright.Shared.CorpseQualityTier ResolveOrdinarySummonQualityTier(int tier, bool current, Item item) { return Grailwright.Shared.CorpseQualityTier.Meager; }
        private static Grailwright.Shared.CorpseQualityTier GetOrdinarySummonQualityTier(Item item) { return Grailwright.Shared.CorpseQualityTier.Meager; }
        private static int GetOrdinarySummonTier(Item item) { return 1; }
        private static int GetOrdinarySummonSoulVigorCost(int tier, int power) { return 6; }
        private static void RegisterOrdinarySummonCastInfo(Item item, int tier) { }
        private static void SaveOrdinarySummonInvestment(string id, OrdinarySummonInvestment investment) { WritePersistedInt(id, "ordinary_active", 1); WritePersistedInt(id, "ordinary_investment", investment.InvestedSoulVigor); }
        private static string GetSummonDisplayName(NpcHeroSummon summon) { return summon.ID; }
        private static void CompleteLightSummonHarvest(NpcHeroSummon summon) { Harvests++; _lightHarvestCompleted = true; }
        private static void TryServeHeavyTarget(NpcHeroSummon summon) { Fallbacks++; }
        private static void TryUseHeavyCast(Item item) { Fallbacks++; }
        private static void TryUseLightCast(Item item) { Fallbacks++; }
        private static bool TryGetSoulRendCastItem(CastingHand hand, out Item item) { item = CastItem; return CastItemValid; }
        private static bool IsSoulSalvageItem(Item item) { return ReferenceEquals(item, CastItem); }
        private static void TryCaptureFocusedHeavyTarget() { _heavyTarget = FocusedManaged; }
        private static bool ShouldPreserveLightLayerTarget(NpcHeroSummon summon) { return _lightPreserveTarget; }
        private static int GetFractionalCorpseManaReward(Grailwright.Shared.CorpseQualityTier tier, float fraction) { return (int)Math.Round(20 * fraction); }
        /* PRODUCTION METHODS */
        private static void Check(bool condition, string message) { if (!condition) { throw new Exception(message); } }
        private static NpcHeroSummon Summon(string id)
        {
            NpcHeroSummon summon = new NpcHeroSummon { ID = id };
            summon.ParentModel.Summon = summon;
            summon.ParentModel.HealthElement = new HealthElement { ParentModel = summon.ParentModel };
            return summon;
        }
        public static void Run()
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            plugin.KeepVanillaSummonsEffective = true;
            NpcHeroSummon native = Summon("native");
            native.ParentModel.MarkedNotSaved = true;
            OnSummonInitialized(native);
            Check(SoulProgressionRuntime.Charges == 0 && native.ParentModel.MarkedNotSaved, "native creation must preserve native save flags and avoid charge");
            Check(ReadPersistedInt(native.ID, "ordinary_native_created") == 1 && !OrdinarySummonInvestments.ContainsKey(native.ID), "native creation records only free origin");
            NpcHeroSummon copy = Summon("new-raised-copy");
            TransientServantSaveRuntime.Copies.Add(copy.ParentModel.ParentModel);
            OnSummonInitialized(copy);
            Check(ReadPersistedInt(copy.ID, "ordinary_native_created") == 0
                && !OrdinarySummonInvestments.ContainsKey(copy.ID),
                "exact raised copy must bypass ordinary initialization before live reanimation registration");
            WritePersistedInt("paid", "ordinary_active", 1);
            WritePersistedInt("paid", "ordinary_investment", 12);
            OnSummonInitialized(Summon("paid"));
            Check(!OrdinarySummonInvestments.ContainsKey("paid") && ReadPersistedInt("paid", "ordinary_native_created") == 0, "paid investment must stay dormant without losing entitlement");
            WritePersistedInt("legacy-raised", "raised_active", 1);
            Check(HasRaisedProvenance(Summon("legacy-raised")) && !HasRaisedProvenance(native), "only raised facts identify legacy servants");
            WritePersistedInt("rank-only", "rank", 17);
            Check(!HasRaisedProvenance(Summon("rank-only")), "ordinary rank must never identify a raised servant");
            plugin.KeepVanillaSummonsEffective = false;
            NpcHeroSummon adopted = Summon("native");
            BeforeSummonRestore(adopted);
            OnSummonInitialized(adopted);
            Check(SoulProgressionRuntime.Charges == 0 && OrdinarySummonInvestments[adopted.ID].InvestedSoulVigor == 0, "mode transition adopts free summon without charge or invented investment");
            NpcHeroSummon old = Summon("old-untracked");
            BeforeSummonRestore(old);
            OnSummonInitialized(old);
            Check(SoulProgressionRuntime.Charges == 0 && ReadPersistedInt(old.ID, "ordinary_native_created") == 1, "native restore without facts must not become a fresh purchase");
            OnSummonInitialized(Summon("paid"));
            Check(SoulProgressionRuntime.Charges == 0 && OrdinarySummonInvestments["paid"].InvestedSoulVigor == 12, "paid restore keeps exact investment without charging again");
            plugin.PersistentServants.Value = false;
            OnSummonInitialized(Summon("paid"));
            Check(SoulProgressionRuntime.Charges == 0, "existing paid facts prevent a repeat charge even when persistence is now disabled");
            plugin.PersistentServants.Value = true;
            NpcHeroSummon fresh = Summon("fresh");
            OnSummonInitialized(fresh);
            OnSummonInitialized(fresh);
            Check(SoulProgressionRuntime.Charges == 1 && OrdinarySummonInvestments[fresh.ID].InvestedSoulVigor == 6, "new managed cast charges exactly once");
            plugin.PersistentServants.Value = false;
            NpcHeroSummon latePersistent = Summon("paid-before-persistence");
            OnSummonInitialized(latePersistent);
            Check(ReadPersistedInt(latePersistent.ID, "ordinary_active") == 0,
                "fixture must begin with payment recorded only in the live investment table");
            plugin.PersistentServants.Value = true;
            SaveOrdinarySummonInvestments();
            Check(ReadPersistedInt(latePersistent.ID, "ordinary_investment") == 6,
                "next-save persistence must preserve payment made while persistence was off");
            int chargesBeforeRestore = SoulProgressionRuntime.Charges;
            OrdinarySummonInvestments.Remove(latePersistent.ID);
            BeforeSummonRestore(latePersistent);
            OnSummonInitialized(latePersistent);
            Check(SoulProgressionRuntime.Charges == chargesBeforeRestore
                && OrdinarySummonInvestments[latePersistent.ID].InvestedSoulVigor == 6,
                "restoring a newly persistent paid summon must neither recharge nor lose its entitlement");
            int rewardMana;
            int rewardVigor;
            GetFinalServantHarvestRewards(adopted.ID, false, Grailwright.Shared.CorpseQualityTier.Meager, 20, out rewardMana, out rewardVigor);
            Check(rewardMana == 0 && rewardVigor == 0, "free native adoption must never mint base Mana or Vigor");
            GetFinalServantHarvestRewards("paid", false, Grailwright.Shared.CorpseQualityTier.Meager, 20, out rewardMana, out rewardVigor);
            Check(rewardMana == 15 && rewardVigor == 15, "prior paid ordinary base rewards remain intact");
            GetFinalServantHarvestRewards("legacy-raised", true, Grailwright.Shared.CorpseQualityTier.Meager, 20, out rewardMana, out rewardVigor);
            Check(rewardMana == 15 && rewardVigor == 0, "raised Vigor remains deferred to its existing service-end path");
            RunNativeDispatchRegressions(native);
        }

        private static void ResetCastFixture()
        {
            ClearLightCastState();
            Fallbacks = Harvests = 0;
            FocusedManaged = null;
            CastItemValid = true;
        }

        private static bool InvokeOrdinaryHook(int hook, NpcHeroSummon ordinary)
        {
            switch (hook)
            {
                case 0:
                    float mana = 19;
                    bool native = BeforeGetManaExpended(ordinary, ref mana, 19);
                    if (native) Check(mana == 19, "native Mana read must retain its return value");
                    return native;
                case 1: return BeforeDestroySummon(ordinary);
                case 2: return BeforeDestroyHeavyTarget(ordinary.ParentModel);
                case 3: return BeforeKillHeavyTarget(ordinary.ParentModel.HealthElement);
                default: throw new Exception("Unknown ordinary hook");
            }
        }

        private static void FinishPreparedCast(bool heavy, NpcHeroSummon managedTarget = null)
        {
            CastState state;
            BeforeCastingEnded(CastingHand.MainHand, !heavy, out state);
            Check(_nativeSoulRendDispatch, "valid cast preparation must open native dispatch");
            if (!heavy) _lightTarget = managedTarget;
            AfterCastingEnded(state);
            FinalizeCastingEnded();
        }

        private static void CheckCastCleared()
        {
            Check(!_nativeSoulRendDispatch && !_nativeSummonCastHandled
                && !_lightCastActive && !_heavyCastActive
                && _lightTarget == null && _heavyTarget == null
                && _lightResolvedManaReturn == 0,
                "completed, canceled, or failed cast must clear dispatch and target state");
        }

        private static void RunNativeDispatchRegressions(NpcHeroSummon native)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            plugin.KeepVanillaSummonsEffective = true;
            foreach (bool heavy in new[] { false, true })
            {
                for (int hook = 0; hook < 4; hook++)
                {
                    foreach (bool managedAction in new[] { false, true })
                    {
                        ResetCastFixture();
                        NpcHeroSummon managed = managedAction ? Summon("managed-target") : null;
                        if (managed != null) Reanimations[managed.ID] = new ReanimationRecord();
                        FocusedManaged = managed;
                        BeginSoulRendCast(CastingHand.MainHand, !heavy);
                        Check(!_nativeSoulRendDispatch, "charging alone must not open native dispatch");
                        Check(InvokeOrdinaryHook(hook, native), "unrelated ordinary operation during charge must remain native");
                        Check(!_nativeSummonCastHandled, "ordinary activity during charge must not consume the pending cast");
                        FinishPreparedCast(heavy, managed);
                        Check(Fallbacks + Harvests == 1,
                            "unrelated ordinary charge-time hook must preserve exactly one intended corpse or managed action");
                        Check(Harvests == (!heavy && managedAction ? 1 : 0), "light managed target must retain its selected harvest");
                        CheckCastCleared();
                    }

                    ResetCastFixture();
                    BeginSoulRendCast(CastingHand.MainHand, !heavy);
                    CastState state;
                    BeforeCastingEnded(CastingHand.MainHand, !heavy, out state);
                    Check(InvokeOrdinaryHook(hook, native) && _nativeSummonCastHandled,
                        "native ordinary operation inside synchronous dispatch must consume the cast");
                    AfterCastingEnded(state);
                    FinalizeCastingEnded();
                    Check(Fallbacks == 0 && Harvests == 0,
                        "native dispatch sacrifice must suppress extra managed harvest and nearby fallback");
                    CheckCastCleared();

                    ResetCastFixture();
                    BeginSoulRendCast(CastingHand.MainHand, !heavy);
                    BeforeCastingEnded(CastingHand.MainHand, !heavy, out state);
                    try
                    {
                        InvokeOrdinaryHook(hook, native);
                        throw new InvalidOperationException("simulated native graph failure");
                    }
                    catch (InvalidOperationException) { }
                    finally { FinalizeCastingEnded(); }
                    CheckCastCleared();
                    BeginSoulRendCast(CastingHand.MainHand, !heavy);
                    FinishPreparedCast(heavy);
                    Check(Fallbacks == 1 && Harvests == 0, "native exception must not suppress the next cast");
                }

                ResetCastFixture();
                BeginSoulRendCast(CastingHand.MainHand, !heavy);
                BeforeCastingCanceled(CastItem);
                CheckCastCleared();
                BeginSoulRendCast(CastingHand.MainHand, !heavy);
                FinishPreparedCast(heavy);
                Check(Fallbacks == 1 && Harvests == 0, "cancellation must not suppress the next cast");

                ResetCastFixture();
                BeginSoulRendCast(CastingHand.MainHand, !heavy);
                CastItemValid = false;
                CastState invalid;
                BeforeCastingEnded(CastingHand.MainHand, !heavy, out invalid);
                Check(!invalid.IsSoulSalvage && !_nativeSoulRendDispatch, "invalid cast preparation must not open native dispatch");
                AfterCastingEnded(invalid);
                FinalizeCastingEnded();
                Check(Fallbacks == 0 && Harvests == 0, "invalid preparation cannot resolve a managed action");
                CheckCastCleared();

                plugin.KeepVanillaSummonsEffective = false;
                ResetCastFixture();
                FocusedManaged = heavy ? native : null;
                BeginSoulRendCast(CastingHand.MainHand, !heavy);
                CastState original;
                BeforeCastingEnded(CastingHand.MainHand, !heavy, out original);
                float mana = 19;
                Check(!BeforeGetManaExpended(native, ref mana, 19) && mana == 0,
                    "disabled vanilla mode must retain managed Soul Rend interception");
                AfterCastingEnded(original);
                FinalizeCastingEnded();
                Check(Fallbacks + Harvests == 1, "disabled vanilla mode must resolve its managed target exactly once");
                CheckCastCleared();
                plugin.KeepVanillaSummonsEffective = true;
            }
        }
        public static int Main()
        {
            try { Run(); return 0; }
            catch (Exception exception) { Console.WriteLine(exception.Message); return 1; }
        }
    }
}
