using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Events;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Character;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Locations.Setup;
using Awaken.TG.Main.Scenes;
using Awaken.TG.Main.Stories.Quests;
using Awaken.TG.Main.Stories.Quests.Objectives.Trackers;
using HarmonyLib;
using UnityEngine;

namespace SoulAndService
{
    internal static class RestoringOrderRuntime
    {
        private static readonly string[] EnemyTags =
        {
            "PostHOS:AbandonedVillageEnemy", "PostHOS:GallowEnemy",
            "PostHOS:KingsRoadEnemy", "PostHOS:MerchRuinsEnemy", "Ulfr:ForgeTarget"
        };
        private static readonly string[] QuestGuids =
        {
            "ba60ab23923c60142ade0e1d47ead532", "f29af16d609c07447b431cf523a41016",
            "460430485454f5e41901ae40fc8fe181", "7580de83591f7d54385e24926c558a0f",
            "e213a2b13b11a07479d54a3da3ef8eaf"
        };
        private const string ForgeObjective = "0fd450c0-8afe-4640-b380-8651fbb7c81e";
        private const string IceWeaverLocation = "01320bdc662e90b48b2afc80807c6126";
        private static readonly string[] CleanupTags =
        {
            "Vidar:AmbushTeam", "seacoastMansion:bandit", "Wither:Summons"
        };
        private static readonly HashSet<Location> PendingCopies = new HashSet<Location>();
        private static readonly FieldInfo CountedData = AccessTools.Field(typeof(LocationSceneSpecificTracker), "_countedData");
        private static readonly FieldInfo Counter = AccessTools.Field(typeof(LocationSceneSpecificTracker), "_counter");
        private static readonly FieldInfo CounterActive = AccessTools.Field(typeof(LocationSceneSpecificTracker), "_counterActive");
        private static readonly FieldInfo CountOnlyAlive = AccessTools.Field(typeof(LocationSceneSpecificTracker), "_countOnlyAlive");
        private static readonly FieldInfo Amount = AccessTools.Field(typeof(LocationSceneSpecificTracker), "_amountToComplete");
        private static readonly FieldInfo CountType = AccessTools.Field(typeof(LocationSceneSpecificTracker), "_countType");
        private static readonly FieldInfo References = AccessTools.Field(typeof(LocationSceneSpecificTracker), "_locationsToTrack");
        private static readonly MethodInfo CorrectScene = AccessTools.PropertyGetter(typeof(BaseSceneSpecificTracker), "OnCorrectScene");
        private static readonly MethodInfo RemoveLocation = AccessTools.Method(typeof(LocationSceneSpecificTracker), "RemoveLocation");
        private static readonly MethodInfo CheckCompleted = AccessTools.Method(typeof(BaseTracker), "CheckIfCompleted");

        private sealed class Servant
        {
            internal NpcHeroSummon Summon;
            internal Location Location;
            internal string SourceId;
            internal int Camp;
            internal int LoggedEvents;
            internal IEventListener DeathListener;
        }

        private static readonly Dictionary<NpcHeroSummon, Servant> Servants =
            new Dictionary<NpcHeroSummon, Servant>();
        private static float _nextRefresh;
        private static float _nextListenerRetry;
        private static bool _listenerFailureLogged;
        private static bool _repairUnavailable;
        private static SceneLifetimeEvents _sceneEvents;
        private static IEventListener _storiesListener;
        private static IEventListener _domainListener;
        private static bool _mainSceneStoriesExecuted;

        internal static void Patch(Harmony harmony)
        {
            harmony.Patch(AccessTools.Method(typeof(LocationSceneSpecificTracker), "AddLocation")
                    ?? throw new MissingMethodException(typeof(LocationSceneSpecificTracker).FullName, "AddLocation"),
                prefix: new HarmonyMethod(typeof(RestoringOrderRuntime), nameof(BeforeAddLocation)));
        }

        private static bool BeforeAddLocation(LocationSceneSpecificTracker __instance, Location location)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            // Native registration runs synchronously, before NpcHeroSummon exists.
            // Only the exact object in our creation scope gets provisional ownership.
            return plugin == null || !plugin.IsConfiguredEnabled || !IsManagedCopy(location)
                || GetTrackedCamp(__instance) < 0;
        }

        private static bool IsManagedCopy(Location location)
        {
            if (location == null || location.HasBeenDiscarded)
            {
                return false;
            }
            if (PendingCopies.Contains(location))
            {
                return true;
            }
            foreach (Servant servant in Servants.Values)
            {
                if (ReferenceEquals(servant.Location, location) && !servant.Summon.HasBeenDiscarded
                    && servant.Summon.Owner == Hero.Current)
                {
                    return true;
                }
            }
            return false;
        }

        internal static Location CreateServantLocation(LocationTemplate template, Vector3 position, Quaternion rotation)
        {
            // SpawnLocation registers synchronously. Isolate instance tags before
            // ModelFullyInitialized can add the copy to a quest's cached counter.
            RuntimeLocationData data = new RuntimeLocationData(
                template, position, rotation, Vector3.one, null, string.Empty, null, -1);
            Location location = LocationCreator.CreateRuntimeLocation(template.name, in data);
            TransientServantSaveRuntime.Mark(location);
            StripEnemyTags(location);
            PendingCopies.Add(location);
            try
            {
                return World.Add(location);
            }
            finally
            {
                PendingCopies.Remove(location);
            }
        }

        private static void StripEnemyTags(Location location)
        {
            foreach (string tag in EnemyTags)
            {
                location.Tags.Remove(tag);
            }
            foreach (string tag in CleanupTags)
            {
                location.Tags.Remove(tag);
            }
        }

        internal static void ObserveServant(NpcHeroSummon summon, string sourceId)
        {
            if (summon == null || summon.HasBeenDiscarded || summon.Owner != Hero.Current
                || summon.ParentModel == null || Servants.ContainsKey(summon))
            {
                return;
            }
            Location location = summon.ParentModel.ParentModel;
            if (location == null || location.Spec == null || location.Spec.tags == null)
            {
                return;
            }
            int camp = -1;
            for (int i = 0; i < EnemyTags.Length; i++)
            {
                if (Array.IndexOf(location.Spec.tags, EnemyTags[i]) >= 0)
                {
                    camp = i;
                    break;
                }
            }
            if (location.Template != null && location.Template.GUID == IceWeaverLocation)
            {
                camp = 4;
            }
            bool cleanupTarget = false;
            foreach (string tag in CleanupTags)
            {
                cleanupTarget |= Array.IndexOf(location.Spec.tags, tag) >= 0;
            }
            if (camp < 0 && !cleanupTarget)
            {
                return;
            }
            Servant servant = new Servant
            {
                Summon = summon, Location = location, SourceId = sourceId, Camp = camp
            };
            Servants.Add(summon, servant);
            StripEnemyTags(location);
            servant.DeathListener = ModelExtensions.ListenTo(summon.ParentModel, IAlive.Events.BeforeDeath,
                () => Trace(servant, "death", 1), summon);
            _nextRefresh = 0.0f;
        }

        internal static void Update()
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (plugin == null || !plugin.IsConfiguredEnabled || World.EventSystem == null)
            {
                return;
            }
            if (Time.unscaledTime < _nextListenerRetry)
            {
                return;
            }
            try
            {
                // SceneLifetimeEvents constructs its singleton using World.EventSystem.
                // Access before services exist permanently faults the native type.
                // Once available, subscribe even before the hero or host exists.
                EnsureSceneListeners();
                _nextListenerRetry = 0.0f;
                _listenerFailureLogged = false;
            }
            catch (Exception exception)
            {
                _nextListenerRetry = Time.unscaledTime + 5.0f;
                if (!_listenerFailureLogged)
                {
                    plugin.LogWarning("Reviewed quest scene listeners unavailable; retrying in 5 seconds: " + exception);
                    _listenerFailureLogged = true;
                }
                return;
            }
            try
            {
                if (Servants.Count == 0 || Time.unscaledTime < _nextRefresh)
                {
                    return;
                }
                _nextRefresh = Time.unscaledTime + 1.0f;
                List<Servant> servants = new List<Servant>(Servants.Values);
                foreach (Servant servant in servants)
                {
                    if (!servant.Location.HasBeenDiscarded && !servant.Summon.HasBeenDiscarded
                        && servant.Summon.Owner == Hero.Current)
                    {
                        StripEnemyTags(servant.Location);
                    }
                    else
                    {
                        OnDiscard(servant.Summon, true);
                    }
                }
                // Never interpret the temporarily empty world during a load as a clear camp.
                if (_repairUnavailable || !_mainSceneStoriesExecuted
                    || Hero.Current == null || SceneLifetimeEvents.Get == null
                    || !SceneLifetimeEvents.Get.EverythingInitialized)
                {
                    return;
                }
                if (CountedData == null || Counter == null || CounterActive == null
                    || CountOnlyAlive == null || Amount == null || CountType == null
                    || References == null || CorrectScene == null || RemoveLocation == null || CheckCompleted == null)
                {
                    throw new MissingMemberException("Reviewed quest tracker repair API is unavailable.");
                }
                List<LocationSceneSpecificTracker> trackers = new List<LocationSceneSpecificTracker>();
                foreach (LocationSceneSpecificTracker tracker in World.All<LocationSceneSpecificTracker>())
                {
                    trackers.Add(tracker);
                }
                foreach (LocationSceneSpecificTracker tracker in trackers)
                {
                    RepairTracker(tracker, servants);
                }
            }
            catch (Exception exception)
            {
                if (!_repairUnavailable)
                {
                    plugin.LogWarning("Reviewed quest existing-counter repair disabled: " + exception);
                }
                _repairUnavailable = true;
            }
        }

        private static void EnsureSceneListeners()
        {
            SceneLifetimeEvents events = SceneLifetimeEvents.Get;
            if (ReferenceEquals(events, _sceneEvents))
            {
                return;
            }
            _sceneEvents = null;
            _mainSceneStoriesExecuted = false;
            World.EventSystem.TryDisposeListener(ref _storiesListener);
            World.EventSystem.TryDisposeListener(ref _domainListener);
            IEventListener storiesListener = null;
            try
            {
                storiesListener = World.EventSystem.ListenTo("*",
                    SceneLifetimeEvents.Events.AfterSceneStoriesExecuted,
                    (SceneLifetimeEventData data) =>
                    {
                        if (data.IsMainScene)
                        {
                            _mainSceneStoriesExecuted = true;
                            _nextRefresh = 0.0f;
                        }
                    });
                _domainListener = World.EventSystem.ListenTo("*",
                    SceneLifetimeEvents.Events.AfterDomainDrop,
                    (SceneLifetimeEventData data) =>
                    {
                        if (data.IsMainScene)
                        {
                            _mainSceneStoriesExecuted = false;
                        }
                    });
                _storiesListener = storiesListener;
                _sceneEvents = events;
            }
            catch
            {
                // Do not leave the first subscription behind if the second fails.
                World.EventSystem.TryDisposeListener(ref storiesListener);
                throw;
            }
        }

        private static int GetTrackedCamp(LocationSceneSpecificTracker tracker)
        {
            Quest quest = tracker.ParentModel == null ? null : tracker.ParentModel.ParentModel;
            if (tracker.HasBeenDiscarded || quest == null || quest.State != QuestState.Active
                || quest.Template == null || !tracker.CanBeCompleted
                || References == null || CountOnlyAlive == null || Amount == null || CountType == null)
            {
                return -1;
            }
            int camp = Array.IndexOf(QuestGuids, quest.Template.GUID);
            LocationReference[] references = References.GetValue(tracker) as LocationReference[];
            if (camp < 0 || !(bool)CountOnlyAlive.GetValue(tracker) || (int)Amount.GetValue(tracker) != 0
                || (LocationSceneSpecificTrackerAttachment.CountType)CountType.GetValue(tracker)
                    != LocationSceneSpecificTrackerAttachment.CountType.LesserOrEqual
                || references == null || references.Length != (camp == 4 ? 2 : 1) || references[0] == null
                || (int)references[0].targetTypes != 1 || references[0].tags == null
                || references[0].tags.Length != 1 || references[0].tags[0] != EnemyTags[camp])
            {
                return -1;
            }
            if (camp == 4)
            {
                if (tracker.ParentModel.Guid != ForgeObjective || references[1] == null
                    || (int)references[1].targetTypes != 2)
                {
                    return -1;
                }
                int templates = 0;
                foreach (LocationTemplate template in references[1].LocationTemplates)
                {
                    if (template == null || template.GUID != IceWeaverLocation)
                    {
                        return -1;
                    }
                    templates++;
                }
                if (templates != 1)
                {
                    return -1;
                }
            }
            return camp;
        }

        private static void RepairTracker(LocationSceneSpecificTracker tracker, List<Servant> servants)
        {
            int camp = GetTrackedCamp(tracker);
            if (camp < 0 || !(bool)CorrectScene.Invoke(tracker, null))
            {
                return;
            }
            Quest quest = tracker.ParentModel.ParentModel;
            LocationReference[] references = (LocationReference[])References.GetValue(tracker);
            IDictionary counted = CountedData.GetValue(tracker) as IDictionary;
            if (counted == null)
            {
                return;
            }
            bool hasProvenance = false;
            foreach (Servant servant in servants)
            {
                if (servant.Camp != camp || servant.Summon.HasBeenDiscarded
                    || servant.Location.HasBeenDiscarded || servant.Summon.Owner != Hero.Current)
                {
                    continue;
                }
                hasProvenance = true;
                if (counted.Contains(servant.Location))
                {
                    // Native removal also disposes its listeners, updates the UI,
                    // and runs ordinary completion. Do not fabricate a death event.
                    RemoveLocation.Invoke(tracker, new object[] { servant.Location });
                    if (tracker.HasBeenDiscarded || quest.State != QuestState.Active)
                    {
                        return;
                    }
                }
            }
            if (!hasProvenance || (bool)CounterActive.GetValue(tracker)
                || (int)Counter.GetValue(tracker) != 0 || counted.Count != 0)
            {
                return;
            }
            foreach (LocationReference reference in references)
            {
                foreach (Location location in reference.MatchingLocations(null))
                {
                    if (IsManagedCopy(location))
                    {
                        continue;
                    }
                    // Match native AddLocation, including unloaded NPC dummies and
                    // unknown living components. Unknown is not evidence of death.
                    IAlive alive;
                    NpcDummy dummy;
                    if (location.TryGetElement(out alive))
                    {
                        if (!alive.IsAlive || alive.IsDying)
                        {
                            continue;
                        }
                    }
                    else if (location.TryGetElement(out dummy) && dummy.HasDied)
                    {
                        continue;
                    }
                    return;
                }
            }
            // The native tracker never activates when restored with zero matches.
            // Only wake this exact quest tracker after scene readiness and a
            // proven camp servant; the native objective owns rewards and story.
            CounterActive.SetValue(tracker, true);
            CheckCompleted.Invoke(tracker, null);
        }

        internal static void TraceDestroy(NpcHeroSummon summon)
        {
            Servant servant;
            if (summon != null && Servants.TryGetValue(summon, out servant))
            {
                Trace(servant, "Destroy", 2);
            }
        }

        internal static void OnDiscard(NpcHeroSummon summon, bool fromDomainDrop)
        {
            Servant servant;
            if (summon == null || !Servants.TryGetValue(summon, out servant))
            {
                return;
            }
            if (!fromDomainDrop)
            {
                Trace(servant, "discard", 4);
            }
            World.EventSystem.TryDisposeListener(ref servant.DeathListener);
            Servants.Remove(summon);
        }

        private static void Trace(Servant servant, string reason, int flag)
        {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            if (servant.Camp < 0 || plugin == null || plugin.Diagnostics == null || !plugin.Diagnostics.Value
                || (servant.LoggedEvents & flag) != 0)
            {
                return;
            }
            servant.LoggedEvents |= flag;
            try
            {
                string state = "not present";
                foreach (Quest quest in World.All<Quest>())
                {
                    if (quest.Template != null && quest.Template.GUID == QuestGuids[servant.Camp])
                    {
                        state = quest.State.ToString();
                        break;
                    }
                }
                plugin.LogDiagnostic("Restoring Order servant " + reason
                    + "|source=" + servant.SourceId + "|copy=" + servant.Location.ID
                    + "|template=" + (servant.Location.Template == null ? "none" : servant.Location.Template.GUID)
                    + "|camp=" + EnemyTags[servant.Camp] + "|quest=" + state
                    + "|held=" + SummonRuntime.IsHeld(servant.Summon)
                    + "|scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name
                    + "|ready=" + (SceneLifetimeEvents.Get != null && SceneLifetimeEvents.Get.EverythingInitialized)
                    + "|sceneStoriesReady=" + _mainSceneStoriesExecuted
                    + "|position=" + servant.Location.Coords
                    + "\n" + new System.Diagnostics.StackTrace(1, false));
            }
            catch (Exception exception)
            {
                plugin.LogDiagnostic("Restoring Order lifetime diagnostic unavailable: " + exception.Message);
            }
        }

        internal static void Shutdown()
        {
            World.EventSystem?.TryDisposeListener(ref _storiesListener);
            World.EventSystem?.TryDisposeListener(ref _domainListener);
            _sceneEvents = null;
            _mainSceneStoriesExecuted = false;
            foreach (Servant servant in Servants.Values)
            {
                World.EventSystem?.TryDisposeListener(ref servant.DeathListener);
            }
            Servants.Clear();
            PendingCopies.Clear();
            _nextRefresh = 0.0f;
            _nextListenerRetry = 0.0f;
            _listenerFailureLogged = false;
            _repairUnavailable = false;
        }
    }
}
