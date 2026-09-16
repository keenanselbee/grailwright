using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Setup;
using Awaken.TG.Main.Scenes;
using Awaken.TG.Main.Stories.Quests;
using Awaken.TG.Main.Stories.Quests.Objectives.Trackers;
using UnityEngine;
using HarmonyLib;

namespace SoulAndService {
    internal static class Program {
        const string Abandoned = "PostHOS:AbandonedVillageEnemy";
        const string Gallow = "PostHOS:GallowEnemy";
        const string AbandonedQuest = "ba60ab23923c60142ade0e1d47ead532";
        static readonly string[] EnemyTags = { Abandoned, "PostHOS:GallowEnemy", "PostHOS:KingsRoadEnemy", "PostHOS:MerchRuinsEnemy" };
        static int Main() {
            try {
                StartupBeforeWorldServices();
                ListenerSubscriptionRecovery();
                ListenerFailureWarningEpisodes();
                ShutdownBeforeBindingAndRetryReset();
                CounterRepairFailureRemainsDisabled();
                PreWorldAddTagIsolation();
                PendingOwnershipAndCleanupScope();
                ObservationFiltersAndCachedRemoval();
                SafeZeroMatchReactivation();
                ForgeSelectorScope();
                CleanupTagFamilies();
                QuestKillCredit();
                DiagnosticsAndCleanup();
                Console.WriteLine("Restoring Order runtime executable regressions passed.");
                return 0;
            } catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }
        static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static void StartupBeforeWorldServices() {
            // This must be the first test: a failed native static constructor
            // cannot be reset by a later fixture or recovered by catching it.
            World.EventSystem = null;
            Hero.Current = null;
            SoulAndServicePlugin.Instance = new SoulAndServicePlugin { IsEnabled = true, Diagnostics = new Entry<bool>() };
            RestoringOrderRuntime.Update();
            RestoringOrderRuntime.Update();
            Check(SoulAndServicePlugin.Instance.Warnings.Count == 0, "updates before world services must defer without faulting scene lifetime initialization");
            RestoringOrderRuntime.Shutdown();

            World.EventSystem = new EventSystemApi();
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 2, "listeners must bind once services exist even before a hero or servant exists");
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 2, "repeated ready updates must not duplicate scene listeners");
            SignalStories();
            Hero.Current = new Hero();
            SceneLifetimeEvents.Get.EverythingInitialized = true;
            var location = SourceLocation("startup-servant", Abandoned);
            RestoringOrderRuntime.ObserveServant(Summon(location), "startup-source");
            var tracker = Tracker(active: false, counter: 0);
            RestoringOrderRuntime.Update();
            Check(tracker.CounterActive && tracker.Checks == 1, "deferred startup must retain story readiness and enable later quest repair");
            Check(SoulAndServicePlugin.Instance.Warnings.Count == 0, "normal startup must leave quest repair available");
        }
        static void ListenerSubscriptionRecovery() {
            ListenerSubscriptionRecovery(1);
            ListenerSubscriptionRecovery(2);
        }
        static void ListenerSubscriptionRecovery(int failedAttempt) {
            Reset();
            World.EventSystem.FailSceneSubscriptionAttempt(failedAttempt);
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 0, "a failed scene subscription must not leave partial listeners active");
            Check(SoulAndServicePlugin.Instance.Warnings.Count == 1
                && SoulAndServicePlugin.Instance.Warnings[0].Contains("Injected scene subscription failure")
                && SoulAndServicePlugin.Instance.Warnings[0].Contains("at "),
                "each failed listener episode must log one warning with its full exception stack");
            int attemptsAfterFailure = World.EventSystem.SubscriptionAttempts;
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.SubscriptionAttempts == attemptsAfterFailure && World.EventSystem.ActiveCount == 0
                && SoulAndServicePlugin.Instance.Warnings.Count == 1,
                "listener retry must defer for five unscaled seconds without duplicate warnings");
            Time.unscaledTime += 4.9f;
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.SubscriptionAttempts == attemptsAfterFailure,
                "listener retry must remain deferred before five unscaled seconds");
            Time.unscaledTime += 0.2f;
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 2 && SoulAndServicePlugin.Instance.Warnings.Count == 1,
                "listener retry must bind both listeners once after its backoff");
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 2,
                "a recovered listener lifetime must not duplicate listeners on ordinary updates");

            var location = SourceLocation("listener-retry-" + failedAttempt, Abandoned);
            RestoringOrderRuntime.ObserveServant(Summon(location), "listener-retry");
            var tracker = Tracker(active: false, counter: 0);
            RestoringOrderRuntime.Update();
            Check(!tracker.CounterActive && tracker.Checks == 0,
                "listener recovery must not fabricate scene-story readiness");
            SignalStories();
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(tracker.CounterActive && tracker.Checks == 1,
                "recovered listeners must repair a reviewed quest only after the real scene-story event");
        }
        static void ListenerFailureWarningEpisodes() {
            Reset();
            World.EventSystem.FailSceneSubscriptionAttempt(1);
            World.EventSystem.FailSceneSubscriptionAttempt(2);
            RestoringOrderRuntime.Update();
            Check(SoulAndServicePlugin.Instance.Warnings.Count == 1,
                "the first failed listener retry episode must log once");
            Time.unscaledTime += 5.0f;
            RestoringOrderRuntime.Update();
            Check(SoulAndServicePlugin.Instance.Warnings.Count == 1 && World.EventSystem.ActiveCount == 0,
                "a repeated failure in the same retry episode must remain bounded to one warning");
            Time.unscaledTime += 5.0f;
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 2 && SoulAndServicePlugin.Instance.Warnings.Count == 1,
                "a listener retry episode must still recover after multiple failed intervals");

            SceneLifetimeEvents.Get = new SceneLifetimeEvents { EverythingInitialized = true };
            World.EventSystem.FailSceneSubscriptionAttempt(World.EventSystem.SubscriptionAttempts + 1);
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 0 && SoulAndServicePlugin.Instance.Warnings.Count == 2
                && SoulAndServicePlugin.Instance.Warnings[1].Contains("Injected scene subscription failure")
                && SoulAndServicePlugin.Instance.Warnings[1].Contains("at "),
                "a new scene lifetime must begin a new one-warning failure episode with full diagnostics");
        }
        static void ShutdownBeforeBindingAndRetryReset() {
            Reset();
            RestoringOrderRuntime.Shutdown();
            RestoringOrderRuntime.Shutdown();
            Check(World.EventSystem.ActiveCount == 0,
                "shutdown before listener binding and repeated shutdown must be null-safe");

            World.EventSystem.FailSceneSubscriptionAttempt(1);
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 0 && SoulAndServicePlugin.Instance.Warnings.Count == 1,
                "the retry-reset fixture must first fail listener binding");
            RestoringOrderRuntime.Shutdown();
            RestoringOrderRuntime.Update();
            Check(World.EventSystem.ActiveCount == 2,
                "shutdown must clear listener retry state so a later update binds immediately");
        }
        static void CounterRepairFailureRemainsDisabled() {
            Reset();
            var location = SourceLocation("counter-repair-failure", Abandoned);
            RestoringOrderRuntime.ObserveServant(Summon(location), "counter-repair-failure");
            var tracker = Tracker(counter: 1);
            tracker.Cache(location);
            tracker.ThrowOnRemoveLocation = true;
            RestoringOrderRuntime.Update();
            SignalStories();
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(SoulAndServicePlugin.Instance.Warnings.Count == 1
                && SoulAndServicePlugin.Instance.Warnings[0].Contains("existing-counter repair disabled")
                && SoulAndServicePlugin.Instance.Warnings[0].Contains("Injected native counter removal failure")
                && SoulAndServicePlugin.Instance.Warnings[0].Contains("at ")
                && tracker.NativeRemoveCalls == 0 && tracker.Cached(location),
                "an actual counter repair error must disable repair without reporting a completed native removal");
            tracker.ThrowOnRemoveLocation = false;
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(SoulAndServicePlugin.Instance.Warnings.Count == 1
                && tracker.NativeRemoveCalls == 0 && tracker.Cached(location),
                "a disabled counter repair path must not retry and mutate the quest later");
        }
        static void Reset(bool ready = true) {
            World.Reset();
            RestoringOrderRuntime.Shutdown();
            SummonRuntime.ResetRoots();
            Hero.Current = new Hero();
            SoulAndServicePlugin.Instance = new SoulAndServicePlugin { IsEnabled = true, Diagnostics = new Entry<bool> { Value = false } };
            SceneLifetimeEvents.Get = new SceneLifetimeEvents { EverythingInitialized = ready };
            Time.unscaledTime = 10f;
        }
        static LocationTemplate Template(params string[] tags) { return new LocationTemplate { GUID = "template", name = "test", tags = tags }; }
        static Location SourceLocation(string id, params string[] tags) {
            var location = new Location { ID = id, Spec = new LocationSpec { tags = tags }, Template = Template(tags) };
            location.Tags.AddRange(tags);
            return location;
        }
        static Location SourceLocation(string id, LocationTemplate template, params string[] tags) {
            var location = new Location { ID = id, Spec = new LocationSpec { tags = tags }, Template = template };
            location.Tags.AddRange(tags);
            return location;
        }
        static NpcHeroSummon Summon(Location location, Hero owner = null) {
            var npc = new NpcElement { ParentModel = location, ID = "npc-" + location.ID };
            location.Npc = npc;
            return new NpcHeroSummon { ParentModel = npc, Owner = owner ?? Hero.Current, ID = "summon-" + location.ID };
        }
        static LocationSceneSpecificTracker Tracker(string guid = AbandonedQuest, string tag = Abandoned, bool scene = true, bool active = true, int counter = 0, int amount = 0, bool onlyAlive = true, LocationSceneSpecificTrackerAttachment.CountType countType = LocationSceneSpecificTrackerAttachment.CountType.LesserOrEqual) {
            var tracker = new LocationSceneSpecificTracker { ParentModel = new Objective { ParentModel = new Quest { State = QuestState.Active, Template = new QuestTemplate { GUID = guid } } }, OnCorrectScene = scene, CanBeCompleted = true };
            tracker.Configure(active, counter, onlyAlive, amount, countType, new[] { new LocationReference { targetTypes = 1, tags = new[] { tag } } });
            World.Add(tracker);
            return tracker;
        }
        static void SignalStories() { World.EventSystem.Trigger(SceneLifetimeEvents.Events.AfterSceneStoriesExecuted, new SceneLifetimeEventData { IsMainScene = true }); }
        static int ServantCount() {
            var field = typeof(RestoringOrderRuntime).GetField("Servants", BindingFlags.Static | BindingFlags.NonPublic);
            return ((IDictionary)field.GetValue(null)).Count;
        }
        static bool BeforeAdd(LocationSceneSpecificTracker tracker, Location location) {
            var method = typeof(RestoringOrderRuntime).GetMethod("BeforeAddLocation", BindingFlags.Static | BindingFlags.NonPublic);
            return (bool)method.Invoke(null, new object[] { tracker, location });
        }
        static void PreWorldAddTagIsolation() {
            Reset();
            var template = Template(Abandoned, "Faction:Bandit", "Unrelated:Keep");
            bool preFullyInitialized = false;
            World.BeforeAddLocation = location => {
                preFullyInitialized = true;
                Check(!location.Tags.Contains(Abandoned), "camp tag must be absent before synchronous World.Add registration");
                Check(location.Tags.Contains("Faction:Bandit") && location.Tags.Contains("Unrelated:Keep"), "only camp tag may be removed from copy");
            };
            Location copy = RestoringOrderRuntime.CreateServantLocation(template, new Vector3(), new Quaternion());
            Check(preFullyInitialized, "test double must observe synchronous registration");
            Check(!copy.Tags.Contains(Abandoned), "ordinary copy must remain stripped after World.Add");
            Check(template.tags.Contains(Abandoned) && template.tags.Contains("Faction:Bandit"), "template/source tags must remain unchanged");
            Location persistentCopy = RestoringOrderRuntime.CreateServantLocation(template, new Vector3(), new Quaternion());
            Check(!persistentCopy.Tags.Contains(Abandoned), "shared helper must give persistent restoration the same isolation");
        }
        static void PendingOwnershipAndCleanupScope() {
            Reset();
            var tracker = Tracker();
            var template = Template(Abandoned, "Unrelated:Keep");
            World.BeforeAddLocation = location => Check(!BeforeAdd(tracker, location), "exact pending managed copy must skip synchronous tracker registration");
            RestoringOrderRuntime.CreateServantLocation(template, new Vector3(), new Quaternion());
            World.BeforeAddLocation = null;
            var enemy = SourceLocation("enemy", Abandoned);
            Check(BeforeAdd(tracker, enemy), "unowned original enemy must retain native registration");
            var foreign = Summon(SourceLocation("foreign", Abandoned), new Hero());
            RestoringOrderRuntime.ObserveServant(foreign, "foreign");
            Check(BeforeAdd(tracker, foreign.ParentModel.ParentModel), "foreign copy must not acquire managed ownership");
            var unrelated = SourceLocation("unrelated", "Other:Tag");
            Check(BeforeAdd(tracker, unrelated), "unrelated location must retain native registration");

            bool threw = false;
            World.BeforeAddLocation = location => { throw new InvalidOperationException("simulated registration failure"); };
            try { RestoringOrderRuntime.CreateServantLocation(template, new Vector3(), new Quaternion()); }
            catch (InvalidOperationException) { threw = true; }
            finally { World.BeforeAddLocation = null; }
            Check(threw, "test double must surface World.Add failure");
            var afterFailure = SourceLocation("after-failure", Abandoned);
            Check(BeforeAdd(tracker, afterFailure), "World.Add exception must clear pending ownership scope");
        }
        static void ObservationFiltersAndCachedRemoval() {
            Reset();
            var location = SourceLocation("owned", Abandoned, "Unrelated");
            var summon = Summon(location);
            RestoringOrderRuntime.ObserveServant(summon, "source-owned");
            Check(ServantCount() == 1 && !location.Tags.Contains(Abandoned), "only matching owned camp servant should be observed and stripped");
            Check(location.Spec.tags.Contains(Abandoned), "copy spec provenance must remain available after runtime tag removal");
            var foreign = Summon(SourceLocation("foreign", Abandoned), new Hero());
            RestoringOrderRuntime.ObserveServant(foreign, "source-foreign");
            var unrelated = Summon(SourceLocation("unrelated", "Unrelated"));
            RestoringOrderRuntime.ObserveServant(unrelated, "source-unrelated");
            Check(ServantCount() == 1, "foreign and unrelated summons must never enter repair provenance");

            var tracker = Tracker(counter: 1);
            tracker.Cache(location);
            RestoringOrderRuntime.Update();
            SignalStories();
            Time.unscaledTime += 2f;
            int listenersBefore = World.EventSystem.ActiveCount;
            RestoringOrderRuntime.Update();
            Check(!tracker.Cached(location) && tracker.NativeRemoveCalls == 1 && tracker.Counter == 0, "cached managed copy must use native RemoveLocation decrement");
            Check(tracker.ListenerCleanupCalls == 2 && World.EventSystem.ActiveCount == listenersBefore - 2, "native removal must clean cached listeners");
            Check(tracker.Checks == 1, "native removal must run ordinary completion exactly once");

            var bandit = SourceLocation("real", Abandoned);
            bandit.Npc = new NpcElement { ParentModel = bandit, IsAlive = true };
            World.Add(bandit);
            tracker.Cache(bandit);
            tracker.Configure(true, 1, true, 0, LocationSceneSpecificTrackerAttachment.CountType.LesserOrEqual, new[] { new LocationReference { targetTypes = 1, tags = new[] { Abandoned } } });
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(tracker.Cached(bandit) && tracker.NativeRemoveCalls == 1, "real tagged bandits must not be removed by servant repair");
        }
        static void AdvanceAfterStories() {
            SignalStories();
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
        }
        static void SafeZeroMatchReactivation() {
            Reset(false);
            var location = SourceLocation("reload-servant", Abandoned);
            var summon = Summon(location);
            RestoringOrderRuntime.ObserveServant(summon, "source-reload");
            var tracker = Tracker(active: false, counter: 0);
            RestoringOrderRuntime.Update();
            Check(!tracker.CounterActive && tracker.Checks == 0, "not-ready scenes must never reactivate zero-match tracker");
            SceneLifetimeEvents.Get.EverythingInitialized = true;
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(!tracker.CounterActive && tracker.Checks == 0, "scene initialization alone must not bypass unfinished startup stories");
            AdvanceAfterStories();
            Check(tracker.CounterActive && tracker.Checks == 1, "ready active exact quest with proven servant and zero matches must revalidate once");
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(tracker.Checks == 1, "reactivated tracker must not repeatedly complete");

            World.EventSystem.Trigger(SceneLifetimeEvents.Events.AfterDomainDrop, new SceneLifetimeEventData { IsMainScene = true });
            tracker.Configure(false, 0, true, 0, LocationSceneSpecificTrackerAttachment.CountType.LesserOrEqual, new[] { new LocationReference { targetTypes = 1, tags = new[] { Abandoned } } });
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(!tracker.CounterActive && tracker.Checks == 1, "main-domain drop must invalidate prior story readiness");
            World.EventSystem.Trigger(SceneLifetimeEvents.Events.AfterSceneStoriesExecuted, new SceneLifetimeEventData { IsMainScene = false });
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(!tracker.CounterActive && tracker.Checks == 1, "additive scene stories cannot establish main scene readiness");
            AdvanceAfterStories();
            Check(tracker.CounterActive && tracker.Checks == 2, "new main scene story completion must restore readiness");

            SceneLifetimeEvents.Get = new SceneLifetimeEvents { EverythingInitialized = true };
            tracker.Configure(false, 0, true, 0, LocationSceneSpecificTrackerAttachment.CountType.LesserOrEqual, new[] { new LocationReference { targetTypes = 1, tags = new[] { Abandoned } } });
            Time.unscaledTime += 2f;
            RestoringOrderRuntime.Update();
            Check(!tracker.CounterActive && tracker.Checks == 2, "a new scene lifetime must rebind without inheriting readiness");
            AdvanceAfterStories();
            Check(tracker.CounterActive && tracker.Checks == 3, "replacement lifetime listeners must receive new readiness");

            Reset();
            location = SourceLocation("other-quest", Abandoned); summon = Summon(location); RestoringOrderRuntime.ObserveServant(summon, "source"); tracker = Tracker(guid: "other", active: false, counter: 0);
            RestoringOrderRuntime.Update(); AdvanceAfterStories();
            Check(!tracker.CounterActive && tracker.Checks == 0, "other quests must not be affected");
            Reset();
            location = SourceLocation("wrong-scene", Abandoned); summon = Summon(location); RestoringOrderRuntime.ObserveServant(summon, "source"); tracker = Tracker(scene: false, active: false, counter: 0);
            RestoringOrderRuntime.Update(); AdvanceAfterStories();
            Check(!tracker.CounterActive && tracker.Checks == 0, "wrong scene must not be affected");

            Action<string, Action<Location>> blocks = (name, add) => {
                Reset(); var owned = SourceLocation(name + "-owned", Abandoned); RestoringOrderRuntime.ObserveServant(Summon(owned), "source"); var candidate = SourceLocation(name + "-candidate", Abandoned); add(candidate); World.Add(candidate); var t = Tracker(active:false,counter:0); RestoringOrderRuntime.Update(); AdvanceAfterStories(); Check(!t.CounterActive && t.Checks == 0, name + " must retain native matching guard");
            };
            blocks("alive", l => l.Npc = new NpcElement { ParentModel = l, IsAlive = true });
            blocks("unknown", l => { });
            blocks("live-dummy", l => l.Dummy = new NpcDummy { HasDied = false });
            Reset(); location = SourceLocation("dying-owned", Abandoned); RestoringOrderRuntime.ObserveServant(Summon(location), "source"); var dying = SourceLocation("dying", Abandoned); dying.Npc = new NpcElement { ParentModel = dying, IsAlive = true, IsDying = true }; World.Add(dying); tracker = Tracker(active:false,counter:0); RestoringOrderRuntime.Update(); AdvanceAfterStories();
            Check(tracker.CounterActive && tracker.Checks == 1, "dying native IAlive must be excluded just as native AddLocation does");
            Reset(); location = SourceLocation("dead-dummy-owned", Abandoned); RestoringOrderRuntime.ObserveServant(Summon(location), "source"); var deadDummy = SourceLocation("dead-dummy", Abandoned); deadDummy.Dummy = new NpcDummy { HasDied = true }; World.Add(deadDummy); tracker = Tracker(active:false,counter:0); RestoringOrderRuntime.Update(); AdvanceAfterStories();
            Check(tracker.CounterActive && tracker.Checks == 1, "dead NPC dummy must match native non-living exclusion and permit revalidation");
            string[] guids = { AbandonedQuest, "f29af16d609c07447b431cf523a41016", "460430485454f5e41901ae40fc8fe181", "7580de83591f7d54385e24926c558a0f" };
            for (int index = 0; index < EnemyTags.Length; index++) {
                Reset(); location = SourceLocation("camp-" + index, EnemyTags[index]); RestoringOrderRuntime.ObserveServant(Summon(location), "source"); tracker = Tracker(guids[index], EnemyTags[index], active:false,counter:0); RestoringOrderRuntime.Update(); AdvanceAfterStories();
                Check(tracker.CounterActive && tracker.Checks == 1, "every audited camp pair must revalidate only its matching quest");
            }
        }
        static LocationSceneSpecificTracker ForgeTracker(bool active = false, int counter = 0, bool scene = true, string objective = "0fd450c0-8afe-4640-b380-8651fbb7c81e", string templateGuid = "01320bdc662e90b48b2afc80807c6126") {
            var tracker = new LocationSceneSpecificTracker {
                ParentModel = new Objective { Guid = objective, ParentModel = new Quest { State = QuestState.Active, Template = new QuestTemplate { GUID = "e213a2b13b11a07479d54a3da3ef8eaf" } } },
                OnCorrectScene = scene, CanBeCompleted = true
            };
            tracker.Configure(active, counter, true, 0, LocationSceneSpecificTrackerAttachment.CountType.LesserOrEqual, new[] {
                new LocationReference { targetTypes = 1, tags = new[] { "Ulfr:ForgeTarget" } },
                new LocationReference { targetTypes = 2, LocationTemplates = new[] { new LocationTemplate { GUID = templateGuid, name = "IceWeaver" } } }
            });
            World.Add(tracker);
            return tracker;
        }
        static void ForgeSelectorScope() {
            const string ice = "01320bdc662e90b48b2afc80807c6126";
            Reset();
            var iceTemplate = new LocationTemplate { GUID = ice, name = "IceWeaver", tags = new string[0] };
            var imported = SourceLocation("imported-ice", iceTemplate);
            var summon = Summon(imported);
            RestoringOrderRuntime.ObserveServant(summon, "ice-source");
            Check(ServantCount() == 1 && !imported.Tags.Contains("Ulfr:ForgeTarget"), "tagless imported Ice Weaver must establish Forge-only managed provenance");
            var tracker = ForgeTracker();
            RestoringOrderRuntime.Update(); AdvanceAfterStories();
            Check(tracker.CounterActive && tracker.Checks == 1, "exact Forge objective must repair a zero-match imported Ice Weaver");

            Reset();
            iceTemplate = new LocationTemplate { GUID = ice, name = "IceWeaver", tags = new string[0] };
            var cachedIce = SourceLocation("cached-ice", iceTemplate);
            RestoringOrderRuntime.ObserveServant(Summon(cachedIce), "ice-cached");
            tracker = ForgeTracker(active: true, counter: 1);
            tracker.Cache(cachedIce);
            RestoringOrderRuntime.Update(); SignalStories(); Time.unscaledTime += 2f; RestoringOrderRuntime.Update();
            Check(tracker.NativeRemoveCalls == 1 && tracker.ListenerCleanupCalls == 2, "Forge cached copy must use native cache removal and listener cleanup");

            Reset();
            iceTemplate = new LocationTemplate { GUID = ice, name = "IceWeaver", tags = new string[0] };
            RestoringOrderRuntime.ObserveServant(Summon(SourceLocation("owned-ice", iceTemplate)), "ice-owned");
            var original = SourceLocation("original-ice", iceTemplate);
            original.Npc = new NpcElement { ParentModel = original, IsAlive = true };
            World.Add(original);
            tracker = ForgeTracker(); RestoringOrderRuntime.Update(); AdvanceAfterStories();
            Check(!tracker.CounterActive && tracker.Checks == 0, "remaining original Ice Weaver must block Forge zero-counter reactivation through template selector");

            Reset();
            RestoringOrderRuntime.ObserveServant(Summon(SourceLocation("wrong-ice", new LocationTemplate { GUID = ice, name = "IceWeaver" })), "wrong");
            tracker = ForgeTracker(objective: "other-objective"); RestoringOrderRuntime.Update(); AdvanceAfterStories();
            Check(!tracker.CounterActive && tracker.Checks == 0, "Forge repair requires the exact objective GUID");
            Reset();
            RestoringOrderRuntime.ObserveServant(Summon(SourceLocation("wrong-template", new LocationTemplate { GUID = ice, name = "IceWeaver" })), "wrong");
            tracker = ForgeTracker(templateGuid: "other-template"); RestoringOrderRuntime.Update(); AdvanceAfterStories();
            Check(!tracker.CounterActive && tracker.Checks == 0, "Forge repair requires the exact Ice Weaver template selector");
        }
        static void CleanupTagFamilies() {
            string[] cleanup = { "Vidar:AmbushTeam", "seacoastMansion:bandit", "Wither:Summons" };
            foreach (string tag in cleanup) {
                Reset();
                var template = Template(tag, "Unrelated:Keep");
                var restored = RestoringOrderRuntime.CreateServantLocation(template, new Vector3(), new Quaternion());
                Check(!restored.Tags.Contains(tag) && restored.Tags.Contains("Unrelated:Keep"), tag + " must be stripped only from the restored managed copy");
                Check(template.tags.Contains(tag), tag + " must remain on source template");
                var owned = Summon(SourceLocation("owned-" + tag, template, tag, "Unrelated:Keep"));
                RestoringOrderRuntime.ObserveServant(owned, "cleanup-source");
                Check(!owned.ParentModel.ParentModel.Tags.Contains(tag), tag + " must be stripped from an observed eligible copy");
                var original = SourceLocation("original-" + tag, template, tag);
                Check(original.Tags.Contains(tag), tag + " must not mutate an original encounter location");
            }
        }
        static void QuestKillCredit() {
            const string tower = "3497cc087a79de74691247bc5ae58797";
            const string wiseObjective = "c4375b7f-317b-4330-a164-40d9f8da80d7";
            const string boldObjective = "fe79e1e8-3291-431e-b4c3-e39fb659c699";
            Reset();
            var ownedRoot = Summon(SourceLocation("root", "Other"));
            var descendant = new NpcElement { ID = "descendant", IsAlive = true };
            SummonRuntime.SetServingRoot(descendant, ownedRoot);
            var wise = KillTrackerFor(tower, wiseObjective, "wise", null);
            var bold = KillTrackerFor(tower, boldObjective, "bold", "sword");
            var unrelated = KillTrackerFor("other-quest", wiseObjective, "wise", null);
            var wrongObjective = KillTrackerFor(tower, "other-objective", "wise", null);
            InvokeDeath(Outcome(descendant, "wise", null));
            Check(wise.NativeKillCalls == 1 && bold.NativeKillCalls == 0, "owned descendant must credit only the exact matching Tower gift once");
            Check(wise.ObjectiveFailed, "native gift failure must remain authoritative");
            InvokeDeath(Outcome(descendant, "wise", null));
            Check(wise.NativeKillCalls == 1, "failed objective must not receive repeated credit");
            // Rearm fixtures so later exclusion checks cannot pass merely because
            // the preceding positive case already failed the objective.
            wise.CanBeCompleted = true;
            Check(unrelated.NativeKillCalls == 0 && wrongObjective.NativeKillCalls == 0, "unrelated quest/objective trackers must not receive descendant credit");
            InvokeDeath(Outcome(descendant, "bold", "sword"));
            Check(bold.NativeKillCalls == 1, "second reviewed Tower objective must retain native weapon/victim matching");
            Check(bold.ObjectiveFailed, "second native gift must also fail");
            bold.CanBeCompleted = true;
            InvokeDeath(Outcome(descendant, "bold", "axe"));
            Check(bold.NativeKillCalls == 1, "native weapon mismatch must remain rejected");
            InvokeDeath(Outcome(descendant, "other", null));
            Check(wise.NativeKillCalls == 1, "native victim mismatch must remain rejected");

            descendant.HeroSummon = ownedRoot;
            InvokeDeath(Outcome(descendant, "wise", null));
            Check(wise.NativeKillCalls == 1, "direct native hero summons must not receive duplicate synthetic credit");
            descendant.HeroSummon = null;
            SummonRuntime.ResetRoots();
            InvokeDeath(Outcome(descendant, "wise", null));
            Check(wise.NativeKillCalls == 1, "unresolved or cyclic/foreign ownership must not receive credit");
            SummonRuntime.SetServingRoot(descendant, new NpcHeroSummon { Owner = new Hero() });
            InvokeDeath(Outcome(descendant, "wise", null));
            Check(wise.NativeKillCalls == 1, "foreign root must not receive credit");
            SoulAndServicePlugin.Instance.IsEnabled = false;
            SummonRuntime.SetServingRoot(descendant, ownedRoot);
            InvokeDeath(Outcome(descendant, "wise", null));
            Check(wise.NativeKillCalls == 1, "disabled plugin must not route credit");
            SoulAndServicePlugin.Instance.IsEnabled = true;
            wise.ParentModel.ParentModel.State = QuestState.Inactive;
            InvokeDeath(Outcome(descendant, "wise", null));
            Check(wise.NativeKillCalls == 1, "inactive objective quest must not receive credit");
            wise.ParentModel.ParentModel.State = QuestState.Active; wise.CanBeCompleted = false;
            InvokeDeath(Outcome(descendant, "wise", null));
            Check(wise.NativeKillCalls == 1, "non-completable objective must not receive credit");

            var harmony = new Harmony(); QuestKillCreditRuntime.Patch(harmony);
            Check(harmony.Patches.Any(p => p == "OnDeathEvents:BeforeDeathEvents"), "credit runtime must bind only at native death events, never ordinary damage events");
        }
        static KillTracker KillTrackerFor(string questGuid, string objectiveGuid, string victim, string weapon) {
            var tracker = new KillTracker { ParentModel = new Objective { Guid = objectiveGuid, ParentModel = new Quest { State = QuestState.Active, Template = new QuestTemplate { GUID = questGuid } } }, RequiredVictimId = victim, RequiredWeaponId = weapon, CanBeCompleted = true };
            World.Add(tracker); return tracker;
        }
        static DamageOutcome Outcome(NpcElement attacker, string target, string weapon) {
            var victim = new NpcElement { ID = target, IsAlive = false };
            return new DamageOutcome { AttackerPure = attacker, TargetPure = victim, Damage = new Damage { TargetPure = victim, ItemId = weapon } };
        }
        static void InvokeDeath(DamageOutcome outcome) {
            var method = typeof(QuestKillCreditRuntime).GetMethod("BeforeDeathEvents", BindingFlags.Static | BindingFlags.NonPublic);
            method.Invoke(null, new object[] { outcome });
        }
        static void DiagnosticsAndCleanup() {
            Reset();
            var location = SourceLocation("diagnostic", Abandoned);
            var summon = Summon(location);
            RestoringOrderRuntime.ObserveServant(summon, "source-diagnostic");
            RestoringOrderRuntime.Update();
            RestoringOrderRuntime.TraceDestroy(summon);
            RestoringOrderRuntime.TraceDestroy(summon);
            Check(SoulAndServicePlugin.Instance.DiagnosticsLog.Count == 0, "disabled diagnostics must not build/log stack traces");
            SoulAndServicePlugin.Instance.Diagnostics.Value = true;
            RestoringOrderRuntime.TraceDestroy(summon);
            RestoringOrderRuntime.TraceDestroy(summon);
            Check(SoulAndServicePlugin.Instance.DiagnosticsLog.Count == 1 && SoulAndServicePlugin.Instance.DiagnosticsLog[0].Contains("source-diagnostic"), "each diagnostic reason must be bounded to one event");
            int listeners = World.EventSystem.ActiveCount;
            RestoringOrderRuntime.OnDiscard(summon, false);
            Check(ServantCount() == 0 && World.EventSystem.ActiveCount == listeners - 1, "discard must remove servant and death listener");
            RestoringOrderRuntime.ObserveServant(Summon(SourceLocation("shutdown", Gallow)), "source-shutdown");
            Check(ServantCount() == 1, "other exact camp must be tracked before shutdown");
            RestoringOrderRuntime.Shutdown();
            Check(ServantCount() == 0 && World.EventSystem.ActiveCount == 0, "shutdown must dispose all listeners and reset state");
        }
    }
}
