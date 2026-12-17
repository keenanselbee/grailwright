using System;
using System.Collections.Generic;
using System.Reflection;
using Grailwright.Shared;
using Awaken.TG.MVC;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using Awaken.TG.Main.Heroes.Statuses;
using Awaken.TG.Main.Skills;
using UnityEngine;

namespace SteelAndBone
{
    // Native/Unity test doubles used only while compiling the authored encounter code.
    public sealed class TestHarmony
    {
        public void Patch(MethodBase original, HarmonyLib.HarmonyMethod prefix = null,
            HarmonyLib.HarmonyMethod postfix = null, HarmonyLib.HarmonyMethod transpiler = null) { }
    }

    public partial class SteelAndBonePlugin
    {
        public static SteelAndBonePlugin Instance { get; set; }
        public const string PluginGuid = "test.steel-and-bone";
        private readonly TestHarmony _harmony = new TestHarmony();
        private readonly List<string> _events = new List<string>();
        private readonly Dictionary<object, object> _pendingDamageFeedback = new Dictionary<object, object>();
        private Status _activePotionPoisoningDrainStatus;
        private Hero _activePotionPoisoningDrainHero;
        private PotionPoisoningBucket _activePotionPoisoningDrainBuckets;
        private PotionPoisoningBucket _pendingPotionPoisoningPenaltyBuckets;
        private float _potionPoisoningHealthDrainRemaining;
        private float _potionPoisoningManaDrainRemaining;
        private float _potionPoisoningStaminaDrainRemaining;
        private Action<string> _cancelLessons = ignored => { };
        private object _showLesson;
        private BepInEx.Configuration.ConfigEntry<bool> _enabled = new BepInEx.Configuration.ConfigEntry<bool>(true);
        private BepInEx.Configuration.ConfigEntry<bool> _difficultyModifiersEnabled = new BepInEx.Configuration.ConfigEntry<bool>(true);
        private BepInEx.Configuration.ConfigEntry<bool> _enableItemTweaks = new BepInEx.Configuration.ConfigEntry<bool>(true);
        private BepInEx.Configuration.ConfigEntry<bool> _tenacityEnabled = new BepInEx.Configuration.ConfigEntry<bool>(true);

        private enum PotionPoisoningBucket { None }

        private void RemoveDifficultyStatTweaks(Hero hero) { _events.Add("remove-stats:" + (hero == null ? "null" : hero.Name)); }
        private void RemoveAllEnemySightRangeTweaks() { _events.Add("remove-sight"); }
        private void RemoveAllEnemyMovementSpeedTweaks() { _events.Add("remove-speed"); }
        private void ClearPotionPoisoningBuckets(Hero hero) { _events.Add("clear-poison"); }
        private bool TryBindLessonProvider() { _events.Add("bind-lessons"); return true; }
        private void RefreshPlayerArmorDisplay() { _events.Add("refresh-armor"); }
        private void RefreshCampaignLogistics() { _events.Add("refresh-logistics"); }
        private void RefreshEquipmentBalance() { _events.Add("refresh-equipment"); }
        private void ReapplyDifficultyStatTweaks() { _events.Add("reapply-stats"); }
        private void RefreshEnemyRuntimeTweaks() { _events.Add("refresh-enemies"); }

        private const float NeutralTolerance = 0.0001f;
        private const float TenacityStartLevel = 1.0f;
        private const float TenacityFullLevel = 35.0f;
        private const float TenacityStartingStrength = 0.40f;
        private static float TenacityClassMaximum(NpcType type) { return type == NpcType.Elite ? 0.60f : 0.0f; }
        private float PresetTenacityFactor() { return 1.0f; }
        private static float ApplyHostResolve(float value, NpcElement target, Hero hero) { return value; }
        private static bool ApproximatelyNeutral(float value) { return Math.Abs(value - 1.0f) <= NeutralTolerance; }
        private static bool IsHeroDamageSource(Damage damage, Hero hero) { return damage != null && ReferenceEquals(damage.Source, hero); }
        private static object ResolveDamageTargetOwner(object healthElement, Damage damage) { return (healthElement as HealthElement)?.ParentModel; }
        private static float GetTenacityWeaknessStrength(Damage damage) { return 0.0f; }
        private void LogDifficultyDiagnostic(string name, float before, float after, float multiplier) { }
        private void RememberTenacityLesson(Damage damage, float weakness) { }
        private bool ItemTweaksAreEnabled() { return DifficultyModifiersAreEnabled() && _enableItemTweaks != null && _enableItemTweaks.Value; }
        public void SetItemTweaksForTest(bool value) { _enableItemTweaks.Value = value; }

        // TENACITY_METHODS
    }

    public static class EncounterBalanceHarness
    {
        private const string PoisonRing = "0229a18fa3f54c64092b10831807f911";
        private const string PoisonGraph = "3cc098a10aab6374aaa50c8404c77996";
        private const string Frozen = "ce04dd082f5464144b47788c07584172";

        public static void Run()
        {
            TestPoisonRingOverride();
            TestFreezeRecovery();
            TestFreezeReplacementRecovery();
            TestFreezeStateCleanup();
            TestBorrowedHeroLifecycle();
            TestBorrowedHeroNotifications();
            TestTenacityHealthDamage();
        }

        private static void TestPoisonRingOverride()
        {
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            SteelAndBonePlugin.Instance = plugin;
            Skill exact = SkillFor(PoisonRing, PoisonGraph);
            Equal(0.50f, InvokePoison(exact, "BonusDamageMultiplier", 1f), "ring multiplier is fixed at 50 percent");
            Equal(0f, InvokePoison(exact, "BonusDamageGain", .01f), "ring level gain is removed");
            Equal(0.50f, InvokePoison(exact, "BonusDamageCalculated", 0f), "ring calculated value matches fixed multiplier");
            Equal(1f, InvokePoison(SkillFor("other-item", PoisonGraph), "BonusDamageMultiplier", 1f), "other item retains native multiplier");
            Equal(1f, InvokePoison(SkillFor(PoisonRing, "other-graph"), "BonusDamageMultiplier", 1f), "other graph retains native multiplier");
            Equal(7f, InvokePoison(exact, "Unrelated", 7f), "unrelated ring variable retains native value");
            plugin.SetItemTweaksForTest(false);
            Equal(1f, InvokePoison(exact, "BonusDamageMultiplier", 1f), "item-tweaks toggle retains native ring multiplier");
            Equal(.01f, InvokePoison(exact, "BonusDamageGain", .01f), "item-tweaks toggle retains native ring gain");
            plugin.SetItemTweaksForTest(true);
            BorrowedHeroContext.Patch(new HarmonyLib.Harmony("ring"), ignoredHero => { }, () => { });
            InvokeBorrowedBeforeStash(new Hero { Name = "borrowed" });
            Equal(1f, InvokePoison(exact, "BonusDamageMultiplier", 1f), "borrowed-context pass-through retains native ring value");
            BorrowedHeroContext.Shutdown();
        }

        private static void TestFreezeRecovery()
        {
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            SteelAndBonePlugin.Instance = plugin;
            Hero hero = new Hero { Name = "hero" };
            Hero.Current = hero;
            NpcElement elite = new NpcElement { IsAlive = true, Template = new NpcTemplate { NpcType = NpcType.Elite } };
            CharacterStatuses statuses = new CharacterStatuses { ParentModel = elite };
            StatusTemplate frozen = new StatusTemplate { GUID = Frozen };
            StatusSourceInfo playerSource = new StatusSourceInfo { Source = hero };
            Time.unscaledTime = 10f;

            CharacterStatuses.AddResult first = default(CharacterStatuses.AddResult);
            True(InvokeFreezePrefix(statuses, frozen, playerSource, ref first), "first player freeze reaches native AddStatus");
            Status applied = new Status { Template = frozen };
            InvokeFreezePostfix(statuses, frozen, playerSource, new CharacterStatuses.AddResult { newStatus = applied });
            statuses.AllStatuses.Add(applied);
            CharacterStatuses.AddResult repeated = default(CharacterStatuses.AddResult);
            True(!InvokeFreezePrefix(statuses, frozen, playerSource, ref repeated), "existing frozen status blocks refresh");
            True(repeated.type == StatusAddType.None, "blocked refresh returns native no-add result");

            statuses.AllStatuses.Clear();
            InvokeFreezeEnded(applied, false);
            CharacterStatuses.AddResult duringRecovery = default(CharacterStatuses.AddResult);
            Time.unscaledTime = 12.99f;
            True(!InvokeFreezePrefix(statuses, frozen, playerSource, ref duringRecovery), "three-second recovery blocks reapplication");
            Time.unscaledTime = 13.01f;
            CharacterStatuses.AddResult afterRecovery = default(CharacterStatuses.AddResult);
            True(InvokeFreezePrefix(statuses, frozen, playerSource, ref afterRecovery), "freeze is allowed after recovery expiry");

            CharacterStatuses normalTarget = new CharacterStatuses { ParentModel = new NpcElement { IsAlive = true, Template = new NpcTemplate { NpcType = NpcType.Normal } } };
            CharacterStatuses.AddResult normalResult = default(CharacterStatuses.AddResult);
            True(InvokeFreezePrefix(normalTarget, frozen, playerSource, ref normalResult), "normal enemy uses native freeze behavior");
            CharacterStatuses.AddResult scriptedResult = default(CharacterStatuses.AddResult);
            True(InvokeFreezePrefix(statuses, frozen, new StatusSourceInfo(), ref scriptedResult), "scripted freeze uses native behavior");
            CharacterStatuses.AddResult foreignResult = default(CharacterStatuses.AddResult);
            True(InvokeFreezePrefix(statuses, frozen, new StatusSourceInfo { Source = new ForeignCharacter() }, ref foreignResult), "foreign-owned freeze uses native behavior");

            // A status that native AddStatus rejected never reaches postfix tracking, so discarding it cannot create recovery.
            NpcElement secondElite = new NpcElement { IsAlive = true, Template = new NpcTemplate { NpcType = NpcType.Elite } };
            CharacterStatuses secondStatuses = new CharacterStatuses { ParentModel = secondElite };
            Status nativeRejected = new Status { Template = frozen };
            InvokeFreezeEnded(nativeRejected, false);
            CharacterStatuses.AddResult rejectedResult = default(CharacterStatuses.AddResult);
            True(InvokeFreezePrefix(secondStatuses, frozen, playerSource, ref rejectedResult), "native rejected application creates no synthetic recovery");
        }

        private static void TestFreezeReplacementRecovery()
        {
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            SteelAndBonePlugin.Instance = plugin;
            Hero.Current = new Hero { Name = "hero" };
            CharacterStatuses statuses = new CharacterStatuses { ParentModel = new NpcElement { IsAlive = true, Template = new NpcTemplate { NpcType = NpcType.Elite } } };
            StatusTemplate frozen = new StatusTemplate { GUID = Frozen };
            StatusSourceInfo player = new StatusSourceInfo { Source = Hero.Current };
            Time.unscaledTime = 20f;
            Status original = ApplyNativeFreeze(statuses, frozen, player);
            Time.unscaledTime = 21f;
            Status replacement = ApplyNativeFreeze(statuses, frozen, new StatusSourceInfo());
            True(original.HasBeenDiscarded && replacement != null, "scripted native replacement is allowed");
            Time.unscaledTime = 26f;
            replacement = ApplyNativeFreeze(statuses, frozen, new StatusSourceInfo { Source = new ForeignCharacter() });
            True(replacement != null, "foreign replacement preserves continuous freeze tracking");
            PrivatePlugin("UpdateFreezeRecovery").Invoke(plugin, null);
            Time.unscaledTime = 34f;
            EndNativeFreeze(statuses, replacement, false);
            Time.unscaledTime = 36.99f;
            True(ApplyNativeFreeze(statuses, frozen, player) == null, "recovery lasts three seconds after final thaw, even after repeated foreign replacements");
            Time.unscaledTime = 37f;
            Status next = ApplyNativeFreeze(statuses, frozen, player);
            True(next != null, "player freeze resumes at final-thaw recovery boundary");
            EndNativeFreeze(statuses, next, true);
            True(RecoveryCount(plugin) == 0, "domain disposal creates no recovery");

            Status foreignOnly = ApplyNativeFreeze(statuses, frozen, new StatusSourceInfo());
            EndNativeFreeze(statuses, foreignOnly, false);
            True(ApplyNativeFreeze(statuses, frozen, player) != null, "foreign-only freeze never creates player recovery");
        }

        private static void TestFreezeStateCleanup()
        {
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            SteelAndBonePlugin.Instance = plugin;
            Hero.Current = new Hero { Name = "hero" };
            NpcElement elite = new NpcElement { IsAlive = true, Template = new NpcTemplate { NpcType = NpcType.Elite } };
            CharacterStatuses statuses = new CharacterStatuses { ParentModel = elite };
            StatusTemplate frozen = new StatusTemplate { GUID = Frozen };
            StatusSourceInfo player = new StatusSourceInfo { Source = Hero.Current };
            Time.unscaledTime = 40f;
            EndNativeFreeze(statuses, ApplyNativeFreeze(statuses, frozen, player), false);
            Equal(1, RecoveryCount(plugin), "thaw retains a recovery entry");
            Time.unscaledTime = 43f;
            PrivatePlugin("UpdateFreezeRecovery").Invoke(plugin, null);
            Equal(0, RecoveryCount(plugin), "ordinary update expires recovery without another freeze application");

            EndNativeFreeze(statuses, ApplyNativeFreeze(statuses, frozen, player), false);
            elite.HasBeenDiscarded = true;
            PrivatePlugin("UpdateFreezeRecovery").Invoke(plugin, null);
            Equal(0, RecoveryCount(plugin), "discarded enemy is removed before recovery expires");
            elite.HasBeenDiscarded = false;
            Status active = ApplyNativeFreeze(statuses, frozen, player);
            elite.IsAlive = false;
            PrivatePlugin("UpdateFreezeRecovery").Invoke(plugin, null);
            Equal(0, ((Dictionary<Status, NpcElement>)Get(plugin, "_playerFreezes")).Count, "death removes active freeze tracking");
            EndNativeFreeze(statuses, active, false);
            Equal(0, RecoveryCount(plugin), "dead target gains no recovery");

            elite.IsAlive = true;
            EndNativeFreeze(statuses, ApplyNativeFreeze(statuses, frozen, player), false);
            Hero.Current = null;
            PrivatePlugin("UpdateFreezeRecovery").Invoke(plugin, null);
            Equal(0, RecoveryCount(plugin), "world teardown clears remaining recovery");
            Hero.Current = new Hero { Name = "next hero" };
            ApplyNativeFreeze(statuses, frozen, new StatusSourceInfo { Source = Hero.Current });
            Hero.Current = null;
            PrivatePlugin("UpdateFreezeRecovery").Invoke(plugin, null);
            Equal(0, ((Dictionary<Status, NpcElement>)Get(plugin, "_playerFreezes")).Count, "world teardown clears active tracking");
        }

        private static int RecoveryCount(SteelAndBonePlugin plugin)
        {
            return ((Dictionary<NpcElement, float>)Get(plugin, "_freezeRecovery")).Count;
        }

        private static Status ApplyNativeFreeze(CharacterStatuses statuses, StatusTemplate template, StatusSourceInfo source)
        {
            // Mirror native Add/Replace ordering: Prefix, old status discard, new status, Postfix.
            CharacterStatuses.AddResult result = default(CharacterStatuses.AddResult);
            bool tracked;
            if (!InvokeFreezePrefix(statuses, template, source, ref result, out tracked)) return null;
            Status old = statuses.AllStatuses.Find(status => status.Template.GUID == template.GUID);
            if (old != null) EndNativeFreeze(statuses, old, false);
            Status added = new Status { Template = template };
            statuses.AllStatuses.Add(added);
            InvokeFreezePostfix(statuses, template, source, new CharacterStatuses.AddResult {
                type = old == null ? StatusAddType.Added : StatusAddType.Replace, oldStatus = old, newStatus = added
            }, tracked);
            return added;
        }

        private static void EndNativeFreeze(CharacterStatuses statuses, Status status, bool fromDomainDrop)
        {
            InvokeFreezeEnded(status, fromDomainDrop);
            status.Discard();
            statuses.AllStatuses.Remove(status);
        }

        private static void TestBorrowedHeroLifecycle()
        {
            BorrowedHeroContext.Shutdown();
            World.Reset();
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            SteelAndBonePlugin.Instance = plugin;
            Hero reused = new Hero { Name = "reused" };
            Hero.Current = reused;
            MethodInfo enter = PrivatePlugin("EnterBorrowedHero");
            MethodInfo leave = PrivatePlugin("LeaveBorrowedHero");
            BorrowedHeroContext.Patch(new HarmonyLib.Harmony("test"),
                (Action<Hero>)Delegate.CreateDelegate(typeof(Action<Hero>), plugin, enter),
                (Action)Delegate.CreateDelegate(typeof(Action), plugin, leave));

            InvokeBorrowedBeforeStash(reused);
            List<string> events = (List<string>)Get(plugin, "_events");
            True(events.Count > 0 && events[0] == "remove-stats:reused", "cleanup occurs before development capture on the reused hero");
            True(BorrowedHeroContext.IsActive, "before-stash suspends custom encounter rules");
            Equal(1, Count(events, "refresh-logistics"), "requirements and weight refresh before native capture");
            Equal(1, Count(events, "refresh-equipment"), "equipment bonuses refresh before native capture");
            int cleanupCount = events.Count;
            World.Cache = new CachedHeroData();
            BorrowedHeroContext.Update(false);
            Equal(cleanupCount, events.Count, "cached update does not repeat cleanup after stash");
            World.Cache = null;
            BorrowedHeroContext.Update(false);
            True(events.Contains("reapply-stats") && events.Contains("refresh-enemies"), "leave occurs after native cache disappears");
            Equal(2, Count(events, "refresh-logistics"), "requirements and weight resume after native restoration");
            Equal(2, Count(events, "refresh-equipment"), "equipment bonuses resume after native restoration");
            int leaveCount = Count(events, "reapply-stats");
            BorrowedHeroContext.Update(false);
            Equal(leaveCount, Count(events, "reapply-stats"), "repeated post-restore updates do not repeat leave cleanup");
            True(!BorrowedHeroContext.IsActive, "rules resume only after cache disappearance and update");
            BorrowedHeroContext.Shutdown();
        }

        private static void TestBorrowedHeroNotifications()
        {
            BorrowedHeroContext.Shutdown();
            World.Reset();
            BepInEx.Bootstrap.Chainloader.PluginInfos.Clear();
            GrailFloatingText.NotificationApi.Reset();
            Time.unscaledTime = 0f;
            int entered = 0, left = 0;
            BorrowedHeroContext.Patch(new HarmonyLib.Harmony("notices"), hero => entered++, () => left++);
            World.Cache = new CachedHeroData();
            BorrowedHeroContext.Update(true);
            Time.unscaledTime = 5f;
            BorrowedHeroContext.Update(true);
            Equal(0, GrailFloatingText.NotificationApi.Attempts, "missing registered provider does not find an unrelated loaded API");
            Equal(1, entered, "notification retries do not repeat encounter cleanup");

            const string guid = "ks.tgfoa.grail-floating-text";
            // This assembly has no GFT API, representing an unsupported provider.
            BepInEx.Bootstrap.Chainloader.PluginInfos[guid] = new BepInEx.PluginInfo { Instance = new object() };
            Time.unscaledTime = 10f;
            BorrowedHeroContext.Update(true);
            Time.unscaledTime = 15f;
            BorrowedHeroContext.Update(true);
            Equal(0, GrailFloatingText.NotificationApi.Attempts, "unsupported provider is harmless across retries");

            BepInEx.Bootstrap.Chainloader.PluginInfos[guid].Instance = new GrailFloatingText.TestPlugin();
            Time.unscaledTime = 20f;
            GrailFloatingText.NotificationApi.Accept = false;
            BorrowedHeroContext.Update(true);
            Equal(1, GrailFloatingText.NotificationApi.Attempts, "late compatible provider is discovered");
            Time.unscaledTime = 24f;
            BorrowedHeroContext.Update(true);
            Equal(1, GrailFloatingText.NotificationApi.Attempts, "notice attempts remain throttled");
            Time.unscaledTime = 25f;
            GrailFloatingText.NotificationApi.Accept = true;
            BorrowedHeroContext.Update(true);
            Time.unscaledTime = 30f;
            BorrowedHeroContext.Update(true);
            Equal(3, GrailFloatingText.NotificationApi.Attempts, "accepted pending notices remain eligible for retry after queue expiry");

            Grailwright.SecondConsumer.BorrowedHeroContext.Patch(new HarmonyLib.Harmony("second"), hero => { }, () => { });
            Grailwright.SecondConsumer.BorrowedHeroContext.Update(true);
            Equal(1, GrailFloatingText.NotificationApi.Events.Count, "both consumers submit the same deduplication identity");
            Time.unscaledTime = 35f;
            GrailFloatingText.NotificationApi.Throw = true;
            BorrowedHeroContext.Update(true);
            True(BorrowedHeroContext.IsActive, "notification exceptions cannot resume encounter gameplay");
            World.Cache = null;
            BorrowedHeroContext.Update(true);
            Grailwright.SecondConsumer.BorrowedHeroContext.Update(true);
            Equal(1, left, "failed cancellation cannot prevent native-context exit");
            True(!BorrowedHeroContext.IsActive, "native restoration still resumes gameplay after API failure");
            GrailFloatingText.NotificationApi.Throw = false;
            Grailwright.SecondConsumer.BorrowedHeroContext.Shutdown();
            BorrowedHeroContext.Shutdown();

            GrailFloatingText.NotificationApi.Reset();
            Time.unscaledTime = 0f;
            BorrowedHeroContext.Patch(new HarmonyLib.Harmony("restart"), hero => { }, () => { });
            World.Cache = new CachedHeroData();
            BorrowedHeroContext.Update(false);
            Equal(0, GrailFloatingText.NotificationApi.Attempts, "disabled notice does not call provider");
            BorrowedHeroContext.Update(true);
            Equal(1, GrailFloatingText.NotificationApi.Attempts, "shutdown resets binding and retry clock");
            World.Cache = null;
            BorrowedHeroContext.Update(true);
            Equal(1, GrailFloatingText.NotificationApi.Cancellations, "encounter exit cancels through cached binding");
            BorrowedHeroContext.Shutdown();
            BepInEx.Bootstrap.Chainloader.PluginInfos.Clear();
            World.Reset();
        }

        private static void TestTenacityHealthDamage()
        {
            BorrowedHeroContext.Shutdown();
            SteelAndBonePlugin plugin = new SteelAndBonePlugin();
            SteelAndBonePlugin.Instance = plugin;
            Hero hero = new Hero { Name = "hero", Level = new HeroLevel { ModifiedValue = 35f } };
            Hero.Current = hero;
            NpcElement elite = new NpcElement { IsAlive = true, Template = new NpcTemplate { NpcType = NpcType.Elite } };
            HealthElement health = new HealthElement { ParentModel = elite };
            Damage direct = new Damage { Source = hero, Type = DamageType.PhysicalHitSource };
            Damage dot = new Damage { Source = hero, Type = DamageType.Environment, IsDamageOverTime = true };
            float directModifier = 1f;
            float dotModifier = 1f;
            InvokeTenacityHealth(plugin, health, direct, ref directModifier);
            InvokeTenacityHealth(plugin, health, dot, ref dotModifier);
            Equal(0.70f, directModifier, "direct hit uses half Tenacity for health damage");
            Equal(directModifier, dotModifier, "attributable DoT uses the same half Tenacity health reduction");
            float foreign = 1f;
            InvokeTenacityHealth(plugin, health, new Damage { Source = new ForeignCharacter(), Type = DamageType.PhysicalHitSource }, ref foreign);
            Equal(1f, foreign, "foreign damage does not receive Tenacity");
            float environment = 1f;
            InvokeTenacityHealth(plugin, health, new Damage { Type = DamageType.Environment }, ref environment);
            Equal(1f, environment, "unattributed environment damage does not receive Tenacity");
            float interact = 1f;
            InvokeTenacityHealth(plugin, health, new Damage { Source = hero, Type = DamageType.Interact }, ref interact);
            Equal(1f, interact, "interact damage does not receive Tenacity");
            bool defaultDot = InvokeTryGetTenacity(plugin, dot, elite, true, false, out float ignored);
            bool allowedDot = InvokeTryGetTenacity(plugin, dot, elite, true, true, out float allowed);
            True(!defaultDot && allowedDot && Math.Abs(allowed - .60f) < .0001f, "only explicit health path allows attributable DoT");
            Damage staminaDot = new Damage { Source = hero, Type = DamageType.PhysicalHitSource, IsDamageOverTime = true, StaminaDamageAmount = 20f };
            InvokeTenacityStamina(plugin, health, staminaDot);
            Equal(20f, staminaDot.StaminaDamageAmount, "DoT stamina remains native");
            BorrowedHeroContext.Patch(new HarmonyLib.Harmony("tenacity"), ignoredHero => { }, () => { });
            InvokeBorrowedBeforeStash(hero);
            float borrowed = 1f;
            InvokeTenacityHealth(plugin, health, direct, ref borrowed);
            Equal(1f, borrowed, "borrowed hero disables Tenacity and preserves native health damage");
            BorrowedHeroContext.Shutdown();
        }

        private static Skill SkillFor(string itemGuid, string graphGuid)
        {
            return new Skill { Graph = new SkillGraph { GUID = graphGuid }, SourceItem = new Item { Template = new ItemTemplate { GUID = itemGuid } } };
        }
        private static float InvokePoison(Skill skill, string name, float native)
        {
            float? result = native;
            object[] args = { skill, name, result };
            PrivateNested("PoisonRingVariablePatch", "Postfix").Invoke(null, args);
            return ((float?)args[2]).Value;
        }
        private static bool InvokeFreezePrefix(CharacterStatuses statuses, StatusTemplate template, StatusSourceInfo source, ref CharacterStatuses.AddResult result)
        {
            bool tracked;
            return InvokeFreezePrefix(statuses, template, source, ref result, out tracked);
        }
        private static bool InvokeFreezePrefix(CharacterStatuses statuses, StatusTemplate template, StatusSourceInfo source, ref CharacterStatuses.AddResult result, out bool tracked)
        {
            object[] args = { statuses, template, source, result, false };
            bool continueNative = (bool)PrivateNested("FreezeApplicationPatch", "Prefix").Invoke(null, args);
            result = (CharacterStatuses.AddResult)args[3];
            tracked = (bool)args[4];
            return continueNative;
        }
        private static void InvokeFreezePostfix(CharacterStatuses statuses, StatusTemplate template, StatusSourceInfo source, CharacterStatuses.AddResult result, bool tracked = false)
        {
            PrivateNested("FreezeApplicationPatch", "Postfix").Invoke(null, new object[] { statuses, template, source, result, tracked });
        }
        private static void InvokeFreezeEnded(Status status, bool fromDomainDrop)
        {
            PrivateNested("FreezeEndedPatch", "Prefix").Invoke(null, new object[] { status, fromDomainDrop });
        }
        private static void InvokeBorrowedBeforeStash(Hero hero)
        {
            typeof(BorrowedHeroContext).GetMethod("BeforeStash", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { hero });
        }
        private static void InvokeTenacityHealth(SteelAndBonePlugin plugin, object health, Damage damage, ref float modifier)
        {
            object[] args = { health, damage, modifier };
            PrivatePlugin("ApplyTenacityHealthDamage").Invoke(plugin, args);
            modifier = (float)args[2];
        }
        private static void InvokeTenacityStamina(SteelAndBonePlugin plugin, HealthElement health, Damage damage) { PrivatePlugin("ApplyTenacityStaminaDamage").Invoke(plugin, new object[] { health, damage }); }
        private static bool InvokeTryGetTenacity(SteelAndBonePlugin plugin, Damage damage, NpcElement target, bool requireHero, bool allowDot, out float tenacity)
        {
            object[] args = { damage, target, requireHero, 0f, allowDot };
            bool result = (bool)PrivatePlugin("TryGetTenacity").Invoke(plugin, args);
            tenacity = (float)args[3];
            return result;
        }
        private static MethodInfo PrivateNested(string type, string method)
        {
            Type nested = typeof(SteelAndBonePlugin).GetNestedType(type, BindingFlags.NonPublic);
            MethodInfo found = nested == null ? null : nested.GetMethod(method, BindingFlags.Static | BindingFlags.NonPublic);
            if (found == null) throw new InvalidOperationException("Missing production callback " + type + "." + method);
            return found;
        }
        private static MethodInfo PrivatePlugin(string method)
        {
            MethodInfo found = typeof(SteelAndBonePlugin).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            if (found == null) throw new InvalidOperationException("Missing production method " + method);
            return found;
        }
        private static void Set(object instance, string field, object value) { instance.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(instance, value); }
        private static object Get(object instance, string field) { return instance.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance); }
        private static int Count(List<string> values, string value) { int count = 0; foreach (string item in values) if (item == value) count++; return count; }
        private static void Equal(float expected, float actual, string message) { if (Math.Abs(expected - actual) > .0001f) throw new InvalidOperationException(message + ": expected " + expected + ", got " + actual); }
        private static void Equal(int expected, int actual, string message) { if (expected != actual) throw new InvalidOperationException(message + ": expected " + expected + ", got " + actual); }
        private static void True(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    }
}

namespace HarmonyLib
{
    public sealed class Harmony { public Harmony(string id) { } public void Patch(MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null, HarmonyMethod transpiler = null) { } }
    public sealed class HarmonyMethod : Attribute { public HarmonyMethod(Type type, string name) { } }
    public static class AccessTools
    {
        public static MethodInfo Method(Type type, string name, Type[] parameters = null) { return type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance, null, parameters ?? Type.EmptyTypes, null); }
        public static MethodInfo DeclaredMethod(Type type, string name) { return type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance); }
        public static Type TypeByName(string name) { throw new InvalidOperationException("Global type scan is forbidden in encounter notifications."); }
    }
}

namespace UnityEngine
{
    public static class Time { public static float unscaledTime; }
    public static class Mathf
    {
        public static float Max(float left, float right) { return Math.Max(left, right); }
        public static float Clamp01(float value) { return Math.Max(0f, Math.Min(1f, value)); }
        public static float Lerp(float left, float right, float amount) { return left + (right - left) * amount; }
    }
}
namespace BepInEx.Configuration { public sealed class ConfigEntry<T> { public ConfigEntry(T value) { Value = value; } public T Value { get; set; } } }
namespace BepInEx { public sealed class PluginInfo { public object Instance { get; set; } } }
namespace BepInEx.Bootstrap
{
    public static class Chainloader
    {
        public static readonly Dictionary<string, BepInEx.PluginInfo> PluginInfos = new Dictionary<string, BepInEx.PluginInfo>();
    }
}
namespace GrailFloatingText
{
    public sealed class TestPlugin { }
    public static class NotificationApi
    {
        public static int Attempts, Cancellations;
        public static bool Accept, Throw;
        public static readonly HashSet<string> Events = new HashSet<string>();
        public static void Reset() { Attempts = Cancellations = 0; Accept = true; Throw = false; Events.Clear(); }
        public static bool TryShowOnceEvent(string source, string lesson, int revision, string text, string icon)
        {
            Attempts++;
            if (Throw) throw new InvalidOperationException("provider unavailable");
            if (Accept) Events.Add(source + "|" + lesson + "|" + revision);
            return Accept;
        }
        public static bool CancelOnceEvents(string source)
        {
            Cancellations++;
            if (Throw) throw new InvalidOperationException("provider unavailable");
            return true;
        }
    }
}

namespace Awaken.TG.MVC
{
    public static class World
    {
        public static Awaken.TG.Main.Heroes.CachedHeroData Cache;
        public static T Any<T>() where T : class { return Cache as T; }
        public static void Reset() { Cache = null; }
    }
}

namespace Awaken.TG.Main.Character { public interface ICharacter { } }
namespace Awaken.TG.Main.Heroes
{
    using Awaken.TG.Main.Character;
    public class Hero : ICharacter { public static Hero Current { get; set; } public string Name { get; set; } public HeroLevel Level { get; set; } }
    public class HeroLevel { public float ModifiedValue { get; set; } }
    public class CachedHeroData { public void StashDevelopment(Hero hero) { } }
    public sealed class ForeignCharacter : ICharacter { }
}
namespace Awaken.TG.Main.Heroes.Items { public class Item { public ItemTemplate Template { get; set; } } public class ItemTemplate { public string GUID { get; set; } } }
namespace Awaken.TG.Main.Skills { using Awaken.TG.Main.Character; using Awaken.TG.Main.Heroes.Items; public class Skill { public SkillGraph Graph { get; set; } public Item SourceItem { get; set; } public float? GetVariable(string name, ICharacter target) { return null; } } public class SkillGraph { public string GUID { get; set; } } }
namespace Awaken.TG.Main.Fights.NPCs
{
    using Awaken.TG.Main.Character; using Awaken.TG.Main.Heroes;
    public enum NpcType { Normal, Elite, MiniBoss, Boss }
    public class NpcTemplate { public NpcType NpcType { get; set; } }
    public class NpcElement : ICharacter { public bool HasBeenDiscarded { get; set; } public bool IsAlive { get; set; } public bool IsSummonOrAlly { get; set; } public NpcTemplate Template { get; set; } }
    public static class SummonOwnership { public static bool IsHeroOwned(NpcElement npc, Hero hero) { return false; } }
}
namespace Awaken.TG.Main.Fights.DamageInfo
{
    using Awaken.TG.Main.Character;
    public enum DamageType { PhysicalHitSource, MagicalHitSource, Interact, Environment }
    public class Damage { public ICharacter Source { get; set; } public DamageType Type { get; set; } public bool IsDamageOverTime { get; set; } public float StaminaDamageAmount { get; set; } }
    public class HealthElement { public object ParentModel { get; set; } }
    public static class WithFactionUtils { public static bool IsHostileToHero(Awaken.TG.Main.Fights.NPCs.NpcElement npc) { return true; } }
}
namespace Awaken.TG.Main.Heroes.Statuses
{
    using System.Collections.Generic; using Awaken.TG.Main.Character;
    public enum StatusAddType { None, Added, Replace }
    public class StatusTemplate { public string GUID { get; set; } }
    public class Status { public StatusTemplate Template { get; set; } public bool HasBeenDiscarded { get; set; } public void OnDiscard(bool fromDomainDrop) { } public void Discard() { HasBeenDiscarded = true; } }
    public class StatusSourceInfo { public ICharacter Source { get; set; } public ICharacter GetSourceCharacter { get { return Source; } } }
    public class CharacterStatuses { public object ParentModel { get; set; } public List<Status> AllStatuses { get; } = new List<Status>(); public struct AddResult { public StatusAddType type; public Status oldStatus; public Status newStatus; } public AddResult AddStatus(StatusTemplate template, StatusSourceInfo source) { return default(AddResult); } }
}
