using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace HarmonyLib {
    public sealed class HarmonyMethod { public HarmonyMethod(Type type, string name) { Type = type; Name = name; } public Type Type; public string Name; }
    public sealed class Harmony { public readonly List<string> Patches = new List<string>(); public void Patch(MethodInfo original, HarmonyMethod prefix = null) { Patches.Add(original == null ? "missing" : original.Name + ":" + (prefix == null ? "" : prefix.Name)); } }
    public static class AccessTools {
        public static FieldInfo Field(Type type, string name) { return type.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); }
        public static MethodInfo Method(Type type, string name) { return type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); }
        public static MethodInfo PropertyGetter(Type type, string name) { return type.GetProperty(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).GetGetMethod(true); }
    }
}
namespace UnityEngine {
    public struct Vector3 { public float x, y, z; public override string ToString() { return x + "," + y + "," + z; } public static Vector3 one { get { return new Vector3 { x = 1, y = 1, z = 1 }; } } }
    public struct Quaternion { }
    public static class Time { public static float unscaledTime; }
}
namespace UnityEngine.SceneManagement { public struct Scene { public string name; } public static class SceneManager { public static Scene Active; public static Scene GetActiveScene() { return Active; } } }

namespace Awaken.TG.MVC.Events { public interface IEventListener { bool Disposed { get; } void Dispose(); } internal sealed class Listener : IEventListener { public bool Disposed { get; private set; } public void Dispose() { Disposed = true; } } }
namespace Awaken.TG.MVC {
    using Awaken.TG.MVC.Events;
    public class Model { public bool HasBeenDiscarded { get; set; } public bool MarkedNotSaved { get; set; } public string ID { get; set; } public string Guid { get; set; } }
    public static class World {
        static readonly List<object> Values = new List<object>();
        public static EventSystemApi EventSystem = new EventSystemApi();
        public static Action<Awaken.TG.Main.Locations.Location> BeforeAddLocation;
        public static T Add<T>(T value) where T : Model { var location = value as Awaken.TG.Main.Locations.Location; if (location != null && BeforeAddLocation != null) BeforeAddLocation(location); Values.Add(value); return value; }
        public static IEnumerable<T> All<T>() { return Values.OfType<T>().ToArray(); }
        public static void Reset() { Values.Clear(); BeforeAddLocation = null; EventSystem.Reset(); }
    }
    public static class ModelExtensions {
        public static IEventListener ListenTo(object source, object evt, Action action, object owner) { return World.EventSystem.NewListener(); }
    }
    public sealed class EventSystemApi {
        readonly List<IEventListener> listeners = new List<IEventListener>();
        readonly Dictionary<object, List<Action<object>>> callbacks = new Dictionary<object, List<Action<object>>>();
        readonly HashSet<int> failedSubscriptionAttempts = new HashSet<int>();
        int subscriptionAttempts;
        public IEventListener NewListener() { var value = new Listener(); listeners.Add(value); return value; }
        public IEventListener ListenTo<T>(string wildcard, object evt, Action<T> callback) {
            subscriptionAttempts++;
            if (failedSubscriptionAttempts.Remove(subscriptionAttempts)) {
                throw new InvalidOperationException("Injected scene subscription failure " + subscriptionAttempts + ".");
            }
            var listener = NewListener(); List<Action<object>> values; if (!callbacks.TryGetValue(evt, out values)) { values = new List<Action<object>>(); callbacks[evt] = values; } values.Add(value => { if (!listener.Disposed) callback((T)value); }); return listener;
        }
        public void Trigger<T>(object evt, T value) { List<Action<object>> values; if (callbacks.TryGetValue(evt, out values)) foreach (Action<object> callback in values.ToArray()) callback(value); }
        // The installed native implementation throws for a null listener. Production
        // code must use TryDisposeListener where a listener has not been established.
        public void DisposeListener(ref IEventListener listener) { listener.Dispose(); listener = null; }
        public void TryDisposeListener(ref IEventListener listener) { if (listener != null) DisposeListener(ref listener); }
        public void FailSceneSubscriptionAttempt(int attempt) { failedSubscriptionAttempts.Add(attempt); }
        public int SubscriptionAttempts { get { return subscriptionAttempts; } }
        public int ActiveCount { get { return listeners.Count(x => !x.Disposed); } }
        public void Reset() { listeners.Clear(); callbacks.Clear(); failedSubscriptionAttempts.Clear(); subscriptionAttempts = 0; }
    }
}
namespace Awaken.TG.Main.Character { public interface IAlive { bool IsAlive { get; } bool IsDying { get; } public static class Events { public static readonly object BeforeDeath = new object(); } } }
namespace Awaken.TG.Main.Heroes { public sealed class Hero { public static Hero Current; } }
namespace Awaken.TG.Main.Fights.NPCs {
    using Awaken.TG.MVC; using Awaken.TG.Main.Locations;
    public sealed class NpcElement : Model, Awaken.TG.Main.Character.IAlive {
        public Location ParentModel; public bool IsAlive { get; set; } = true; public bool IsDying { get; set; } public NpcDummy Dummy;
        public Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon HeroSummon;
        public bool TryGetElement<T>(out T value) where T : class { if (typeof(T) == typeof(Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon) && HeroSummon != null) { value = HeroSummon as T; return true; } value = this as T; return value != null; }
        public bool HasElement<T>() where T : class { T ignored; return TryGetElement(out ignored); }
    }
    public sealed class NpcDummy { public bool HasDied; }
}
namespace Awaken.TG.Main.AI.SummonsAndAllies {
    using Awaken.TG.MVC; using Awaken.TG.Main.Fights.NPCs; using Awaken.TG.Main.Heroes;
    public sealed class NpcHeroSummon : Model { public Hero Owner; public NpcElement ParentModel; }
}
namespace Awaken.TG.Main.Locations.Setup {
    using Awaken.TG.Main.Locations; using UnityEngine; using UnityEngine.SceneManagement;
    public sealed class LocationTemplate { public string GUID; public string name; public string[] tags = new string[0]; }
    public static class LocationCreator {
        public static Location CreateRuntimeLocation(string context, in RuntimeLocationData data) {
            var location = new Location { Template = data.Template, Spec = new LocationSpec { tags = data.Template.tags.ToArray() }, Coords = data.Position, Rotation = data.Rotation, ID = "runtime:" + context }; location.Tags.AddRange(data.Template.tags); return location;
        }
    }
}
namespace Awaken.TG.Main.Locations {
    using System.Linq; using Awaken.TG.MVC; using Awaken.TG.Main.Fights.NPCs; using Awaken.TG.Main.Locations.Setup; using UnityEngine; using UnityEngine.SceneManagement;
    public struct RuntimeLocationData {
        public LocationTemplate Template; public Vector3 Position; public Quaternion Rotation;
        public RuntimeLocationData(LocationTemplate template, Vector3 position, Quaternion rotation, Vector3 scale, object prefab, string name, Scene? scene, int ng) { Template = template; Position = position; Rotation = rotation; }
    }
    public sealed class LocationSpec { public string[] tags; }
    public class Location : Model {
        public LocationTemplate Template; public LocationSpec Spec; public Vector3 Coords; public Quaternion Rotation; public readonly List<string> Tags = new List<string>(); public NpcElement Npc; public NpcDummy Dummy;
        public bool TryGetElement<T>(out T value) where T : class {
            if (typeof(T) == typeof(Awaken.TG.Main.Character.IAlive) && Npc != null) { value = Npc as T; return true; }
            if (typeof(T) == typeof(NpcDummy) && Dummy != null) { value = Dummy as T; return true; }
            value = null; return false;
        }
    }
    public sealed class LocationReference {
        public int targetTypes; public string[] tags;
        public LocationTemplate[] LocationTemplates = new LocationTemplate[0];
        public IEnumerable<Location> MatchingLocations(object story) { return World.All<Location>().Where(IsMatching).ToArray(); }
        public bool IsMatching(Location location) {
            if (targetTypes == 1) return tags != null && tags.Length != 0 && tags.All(tag => location.Tags.Contains(tag));
            if (targetTypes == 2) return LocationTemplates != null && LocationTemplates.Any(template => template != null && location.Template != null && template.GUID == location.Template.GUID);
            return false;
        }
    }
}
namespace Awaken.TG.Main.Scenes {
    public sealed class SceneLifetimeEventData { public bool IsMainScene; }
    public sealed class SceneLifetimeEvents {
        public static class Events { public static readonly object AfterSceneStoriesExecuted = new object(); public static readonly object AfterDomainDrop = new object(); }
        public static SceneLifetimeEvents Get;
        public bool EverythingInitialized;
        // Native construction requires World.EventSystem. An early access must
        // poison this type for the process, just as it does in the game.
        static SceneLifetimeEvents() { Get = new SceneLifetimeEvents(); }
        public SceneLifetimeEvents() { Awaken.TG.MVC.World.EventSystem.NewListener().Dispose(); }
    }
}
namespace Awaken.TG.Main.Stories.Quests {
    using Awaken.TG.MVC;
    public enum QuestState { Inactive, Active, Completed }
    public sealed class QuestTemplate { public string GUID; }
    public sealed class Quest : Model { public QuestState State; public QuestTemplate Template; }
    public sealed class Objective : Model { public Quest ParentModel; }
}
namespace Awaken.TG.Main.Stories.Quests.Objectives.Trackers {
    using System.Collections; using System.Collections.Generic; using Awaken.TG.MVC; using Awaken.TG.MVC.Events; using Awaken.TG.Main.Locations; using Awaken.TG.Main.Stories.Quests;
    public class BaseTracker : Model { public Objective ParentModel; public bool CanBeCompleted = true; internal int CompletionChecks; protected void CheckIfCompleted() { CompletionChecks++; } }
    public class BaseSceneSpecificTracker : BaseTracker { public bool OnCorrectScene { get; set; } }
    public sealed class LocationSceneSpecificTrackerAttachment { public enum CountType { LesserOrEqual, Equal, GreaterOrEqual } }
    public sealed class LocationSceneSpecificTracker : BaseSceneSpecificTracker {
        struct Listeners { public IEventListener discardListener; public IEventListener killListener; }
        private Dictionary<Location, Listeners> _countedData = new Dictionary<Location, Listeners>();
        private int _counter; private bool _counterActive; private bool _countOnlyAlive; private int _amountToComplete; private LocationSceneSpecificTrackerAttachment.CountType _countType; private LocationReference[] _locationsToTrack;
        public int NativeRemoveCalls; public int ListenerCleanupCalls; public bool ThrowOnRemoveLocation;
        public void Configure(bool active, int counter, bool onlyAlive, int amount, LocationSceneSpecificTrackerAttachment.CountType type, LocationReference[] refs) { _counterActive=active; _counter=counter; _countOnlyAlive=onlyAlive; _amountToComplete=amount; _countType=type; _locationsToTrack=refs; }
        public void Cache(Location location) { _countedData.Add(location, new Listeners { discardListener = World.EventSystem.NewListener(), killListener = World.EventSystem.NewListener() }); }
        public bool Cached(Location location) { return _countedData.ContainsKey(location); }
        public int Counter { get { return _counter; } } public bool CounterActive { get { return _counterActive; } } public int CachedCount { get { return _countedData.Count; } } public int Checks { get { return CompletionChecks; } }
        private void RemoveLocation(Location location) { if (ThrowOnRemoveLocation) throw new InvalidOperationException("Injected native counter removal failure."); Listeners value; if (_countedData.TryGetValue(location, out value)) { World.EventSystem.DisposeListener(ref value.discardListener); World.EventSystem.DisposeListener(ref value.killListener); ListenerCleanupCalls += 2; _countedData.Remove(location); _counter--; NativeRemoveCalls++; CheckIfCompleted(); } }
    }
    public sealed class KillTracker : BaseTracker {
        public string RequiredVictimId; public string RequiredWeaponId; public int NativeKillCalls; public bool ObjectiveFailed;
        private void OnHeroKilledSomething(Awaken.TG.Main.Fights.DamageInfo.DamageOutcome outcome) {
            var target = outcome.Damage == null ? null : outcome.Damage.TargetPure as Awaken.TG.Main.Fights.NPCs.NpcElement;
            if (target != null && (RequiredVictimId == null || target.ID == RequiredVictimId)
                && (RequiredWeaponId == null || outcome.Damage.ItemId == RequiredWeaponId)) {
                NativeKillCalls++; ObjectiveFailed = true; CanBeCompleted = false;
            }
        }
    }
}
namespace Awaken.TG.Main.Fights.DamageInfo {
    public sealed class Damage { public object TargetPure; public string ItemId; }
    public sealed class DamageOutcome { public Damage Damage; public object AttackerPure; public object TargetPure; }
}
namespace Awaken.TG.Main.Fights.NPCs { public sealed class HealthElement { private void OnDeathEvents(Awaken.TG.Main.Fights.DamageInfo.DamageOutcome outcome) { } } }
namespace SoulAndService {
    using System.Collections.Generic; using Awaken.TG.Main.AI.SummonsAndAllies;
    public sealed class Entry<T> { public T Value; }
    public sealed class SoulAndServicePlugin { public static SoulAndServicePlugin Instance; public bool IsEnabled; public bool IsConfiguredEnabled => IsEnabled; public Entry<bool> Diagnostics; public readonly List<string> DiagnosticsLog = new List<string>(); public readonly List<string> Warnings = new List<string>(); public void LogDiagnostic(string message) { DiagnosticsLog.Add(message); } public void LogWarning(string message) { Warnings.Add(message); } }
    public static class SummonRuntime {
        static readonly Dictionary<Awaken.TG.Main.Fights.NPCs.NpcElement, NpcHeroSummon> Roots = new Dictionary<Awaken.TG.Main.Fights.NPCs.NpcElement, NpcHeroSummon>();
        public static bool IsHeld(NpcHeroSummon summon) { return false; }
        public static void SetServingRoot(Awaken.TG.Main.Fights.NPCs.NpcElement npc, NpcHeroSummon root) { if (root == null) Roots.Remove(npc); else Roots[npc] = root; }
        public static void ResetRoots() { Roots.Clear(); }
        public static bool TryGetServingRoot(Awaken.TG.Main.Fights.NPCs.NpcElement npc, out NpcHeroSummon root) { return Roots.TryGetValue(npc, out root) && root != null && root.Owner == Awaken.TG.Main.Heroes.Hero.Current && !root.HasBeenDiscarded; }
    }
    public static class SummonerRuntime {
        public static bool TryGetServingRoot(Awaken.TG.Main.Fights.NPCs.NpcElement npc, out NpcHeroSummon root) { return SummonRuntime.TryGetServingRoot(npc, out root); }
    }
    public static class TransientServantSaveRuntime {
        public static void Mark(Awaken.TG.Main.Locations.Location location) { if (location != null) location.MarkedNotSaved = true; }
    }
}
