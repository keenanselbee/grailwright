using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HarmonyLib {
    public sealed class Harmony { public void Patch(MethodInfo method, HarmonyMethod prefix = null, HarmonyMethod postfix = null) {} }
    public sealed class HarmonyMethod { public HarmonyMethod(Type type, string name) {} }
    public static class AccessTools {
        public static FieldInfo Field(Type type, string name) { return type.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic); }
        public static MethodInfo DeclaredMethod(Type type, string name) { return type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly); }
    }
}

namespace UnityEngine {
    public struct Vector3 { public float x, y, z; }
    public struct Quaternion { }
    public static class Time { public static float time; }
    public static class Mathf {
        public static float Clamp01(float value) { return Math.Max(0f, Math.Min(1f, value)); }
        public static int CeilToInt(float value) { return (int)Math.Ceiling(value); }
    }
    public static class JsonUtility {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { IncludeFields = true, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
        public static string ToJson<T>(T value) { return JsonSerializer.Serialize(value, Options); }
        public static T FromJson<T>(string value) { return JsonSerializer.Deserialize<T>(value, Options); }
    }
}

namespace Awaken.TG.MVC {
    public class Model {
        public bool HasBeenDiscarded { get; private set; }
        public bool MarkedNotSaved { get; set; }
        public virtual void Discard() { HasBeenDiscarded = true; }
    }
    public static class World {
        private static readonly Dictionary<Type, List<object>> Values = new Dictionary<Type, List<object>>();
        public static IEnumerable<T> All<T>() { List<object> values; return Values.TryGetValue(typeof(T), out values) ? values.Cast<T>().ToArray() : Enumerable.Empty<T>(); }
        public static void Add<T>(T value) { List<object> values; if (!Values.TryGetValue(typeof(T), out values)) { values = new List<object>(); Values[typeof(T)] = values; } values.Add(value); }
        public static void Reset() { Values.Clear(); }
        public static Services Services = new Services();
    }
    public sealed class Services {
        private readonly Dictionary<Type, object> _values = new Dictionary<Type, object>();
        public T TryGet<T>() where T : class { object value; return _values.TryGetValue(typeof(T), out value) ? (T)value : null; }
        public void Set<T>(T value) where T : class { _values[typeof(T)] = value; }
    }
    public static class ModelExtensions {
        private static readonly Dictionary<object, List<Action>> Listeners = new Dictionary<object, List<Action>>();
        public static void ListenTo(object model, object eventValue, Action action, object owner) { List<Action> values; if (!Listeners.TryGetValue(model, out values)) { values = new List<Action>(); Listeners[model] = values; } values.Add(action); }
        public static void Fire(object model) { List<Action> values; if (Listeners.TryGetValue(model, out values)) { foreach (Action action in values.ToArray()) action(); } }
        public static void Reset() { Listeners.Clear(); }
    }
    public static class IAliveEvents { public static readonly object BeforeDeath = new object(); }
}

namespace Awaken.TG.Main.Character {
    public static class IAlive { public static class Events { public static readonly object BeforeDeath = new object(); } }
}

namespace Awaken.TG.Main.Heroes {
    public sealed class HeroStats { public readonly Stat SummonLimit = new Stat(); }
    public sealed class Stat { public int ModifiedInt; }
    public class Hero { public static Hero Current; public readonly HeroStats HeroStats = new HeroStats(); }
}

namespace Awaken.TG.Main.Fights.NPCs {
    using Awaken.TG.MVC;
    using Awaken.TG.Main.Locations;
    public enum NpcType { Critter, Trash, Normal, Elite, MiniBoss }
    public sealed class NpcTemplate { public string GUID; public NpcType NpcType; }
    public sealed class StoryBookmark { public string GUID { get; set; } }
    public sealed class NpcAlly { public object Ally; public NpcAlly(object ally) { Ally = ally; } }
    public sealed class Health { public float Percentage = 1f; public float UpperLimit = 100f; public void SetTo(float value) { Percentage = UpperLimit <= 0f ? 0f : value / UpperLimit; } }
    public sealed class NpcElement : Model {
        private readonly Dictionary<Type, object> _elements = new Dictionary<Type, object>();
        public Location ParentModel { get; set; }
        public NpcTemplate Template { get; set; }
        public StoryBookmark StoryOnDeath { get; set; }
        public bool IsAlive { get; set; } = true;
        public bool HasCompletelyInitialized { get; set; } = true;
        public bool AutoComplete { get; set; } = true;
        private readonly List<Action> _completion = new List<Action>();
        public UnityEngine.Vector3 Coords { get { return ParentModel == null ? default(UnityEngine.Vector3) : ParentModel.Coords; } }
        public UnityEngine.Quaternion Rotation { get { return ParentModel == null ? default(UnityEngine.Quaternion) : ParentModel.Rotation; } }
        public void OnCompletelyInitialized(Action action) { if (AutoComplete) action(); else _completion.Add(action); }
        public void CompleteInitialization() { foreach (Action action in _completion.ToArray()) action(); _completion.Clear(); }
        public Health Health { get; set; } = new Health();
        public object Faction { get; set; }
        public T TryGetElement<T>() where T : class { object value; return _elements.TryGetValue(typeof(T), out value) ? value as T : null; }
        public T Element<T>() where T : class { return TryGetElement<T>(); }
        public bool HasElement<T>() where T : class { return TryGetElement<T>() != null; }
        public void AddElement<T>(T element) where T : class { _elements[typeof(T)] = element; Awaken.TG.Main.AI.SummonsAndAllies.NpcAISummon summon = element as Awaken.TG.Main.AI.SummonsAndAllies.NpcAISummon; if (summon != null) { summon.ParentModel = this; World.Add(summon); } }
        public override void Discard() { base.Discard(); foreach (Model value in _elements.Values.OfType<Model>().ToArray()) value.Discard(); }
        public object GetFactionTemplateForSummon() { return Faction; }
        public void OverrideFaction(object faction, object context) { Faction = faction; }
    }
}

namespace Awaken.TG.Main.Locations {
    using Awaken.TG.MVC;
    using Awaken.TG.Main.Fights.NPCs;
    using Awaken.TG.Main.Locations.Setup;
    public class Location : Model {
        public LocationTemplate Template { get; set; }
        public UnityEngine.Vector3 Coords { get; set; }
        public UnityEngine.Quaternion Rotation { get; set; }
        private NpcElement _npc;
        private readonly List<Action> _completion = new List<Action>();
        public bool AutoComplete { get; set; } = true;
        public void SetNpc(NpcElement npc) { _npc = npc; npc.ParentModel = this; }
        public T Element<T>() where T : class { return _npc as T; }
        public void AfterFullyInitialized(Action action) { if (AutoComplete) action(); else _completion.Add(action); }
        public void CompleteInitialization() { foreach (Action action in _completion.ToArray()) action(); _completion.Clear(); }
        public override void Discard() { base.Discard(); if (_npc != null) _npc.Discard(); }
    }
}

namespace Awaken.TG.Main.Locations.Setup {
    using Awaken.TG.Main.Locations;
    using Awaken.TG.Main.Fights.NPCs;
    public sealed class LocationTemplate {
        public string GUID;
        public Func<Location> Spawn;
        public Location SpawnLocation(UnityEngine.Vector3 coords, UnityEngine.Quaternion rotation) { return Spawn == null ? null : Spawn(); }
    }
}

namespace Awaken.TG.Main.Templates {
    using System.Collections.Generic;
    using Awaken.TG.Main.Locations.Setup;
    public sealed class TemplateReference { public string GUID; }
    public sealed class TemplatesProvider {
        private readonly Dictionary<string, LocationTemplate> _values = new Dictionary<string, LocationTemplate>();
        public T Get<T>(string guid) where T : class { Awaken.TG.Main.Locations.Setup.LocationTemplate value; return _values.TryGetValue(guid, out value) ? value as T : null; }
        public void Add(Awaken.TG.Main.Locations.Setup.LocationTemplate value) { _values[value.GUID] = value; }
    }
}

namespace Awaken.TG.Main.AI.SummonsAndAllies {
    using Awaken.TG.MVC;
    using Awaken.TG.Main.Fights.NPCs;
    using Awaken.TG.Main.Heroes;
    public enum CharacterLimitedLocationType { None, HeroSummon }
    public interface INpcSummon { object Owner { get; } }
    public sealed class NpcHeroSummon : Model {
        public NpcElement ParentModel { get; set; }
        public Hero Owner { get; set; }
        public CharacterLimitedLocationType Type { get; set; }
        public bool RaisedForTest { get; set; }
        public bool IsAlive { get; set; } = true;
        public bool HasCompletelyInitialized { get; set; } = true;
        public UnityEngine.Vector3 Coords { get { return ParentModel == null ? default(UnityEngine.Vector3) : ParentModel.Coords; } }
        public UnityEngine.Quaternion Rotation { get { return ParentModel == null ? default(UnityEngine.Quaternion) : ParentModel.Rotation; } }
        public void OnCompletelyInitialized(Action action) { action(); }
    }
    public sealed class NpcAISummon : Model, INpcSummon {
        public NpcElement ParentModel { get; set; }
        public object Owner { get; set; }
        public bool IsAlive { get; set; } = true;
        public bool HasCompletelyInitialized { get; set; } = true;
        public UnityEngine.Vector3 Coords { get { return ParentModel == null ? default(UnityEngine.Vector3) : ParentModel.Coords; } }
        public UnityEngine.Quaternion Rotation { get { return ParentModel == null ? default(UnityEngine.Quaternion) : ParentModel.Rotation; } }
        public void OnCompletelyInitialized(Action action) { action(); }
        public NpcAISummon(NpcElement owner, float duration) { Owner = owner; }
        public void Destroy() { IsAlive = false; if (ParentModel != null) ParentModel.Discard(); }
        private void OnFullyInitialized() {}
    }
}

namespace Awaken.TG.Main.AI.Combat.Behaviours.Abstracts {
    using Awaken.TG.MVC;
    using Awaken.TG.Main.Fights.NPCs;
    public sealed class BehaviourParent { public NpcElement NpcElement; }
    public class EnemyBehaviourBase : Model {
        private readonly Dictionary<Type, object> _elements = new Dictionary<Type, object>();
        public BehaviourParent ParentModel { get; set; }
        public T TryGetElement<T>() where T : class { object value; return _elements.TryGetValue(typeof(T), out value) ? value as T : null; }
        public void AddElement<T>(T value) where T : class { _elements[typeof(T)] = value; }
        private void ApplyCooldown() {}
    }
    public sealed class EnemyBehaviourCooldown { public object Duration; public void Cooldown(EnemyBehaviourBase behaviour, object duration) { Duration = duration; } }
}

namespace Awaken.TG.Main.AI.Combat.Behaviours.MagicBehaviours {
    using Awaken.TG.Main.AI.Combat.Behaviours.Abstracts;
    using Awaken.TG.Main.Locations;
    using Awaken.TG.Main.Templates;
    public sealed class SummonAllyBehaviour : EnemyBehaviourBase {
        private TemplateReference allyToSpawn;
        private float maxAlliesSpawned;
        public SummonAllyBehaviour(string guid, int cap) { allyToSpawn = new TemplateReference { GUID = guid }; maxAlliesSpawned = cap; }
        private bool UseConditionsEnsured() { return true; }
        private Location SpawnSummon() { return null; }
        private void InitializeAlly(Location ally) {}
    }
}

namespace Awaken.TG.Main.AI.Utils {
    using Awaken.TG.Main.Fights.NPCs;
    public static class RepetitiveNpcUtils { public static void Check(NpcElement npc) {} }
}

namespace Awaken.TG.Main.Fights.Factions { public enum FactionOverrideContext { Summon } }
namespace Awaken.TG.Main.Heroes.Statuses.Duration { public sealed class TimeDuration { public bool IsInfinite; public float TimeLeft; } }

namespace SoulAndService {
    using Awaken.TG.Main.AI.SummonsAndAllies;
    using Awaken.TG.Main.Heroes;
    internal static class EncounterHostRuntime {
        internal static Awaken.TG.Main.Fights.NPCs.NpcElement Recovering;
        internal static bool IsRecoveringNpc(Awaken.TG.Main.Fights.NPCs.NpcElement npc) {
            return ReferenceEquals(npc, Recovering);
        }
    }
    public sealed class SoulAndServicePlugin { public static SoulAndServicePlugin Instance = new SoulAndServicePlugin(); public bool IsEnabled = true; public bool KeepVanillaSummonsEffective; public void LogWarning(string message) {} public void LogDiagnostic(string message) {} }
    internal static class ServantScopeRuntime {
        internal static bool IsManagedSummon(NpcHeroSummon summon) {
            SoulAndServicePlugin plugin = SoulAndServicePlugin.Instance;
            return plugin != null && plugin.IsEnabled && summon != null
                && summon.Owner == Hero.Current
                && summon.Type == CharacterLimitedLocationType.HeroSummon
                && (!plugin.KeepVanillaSummonsEffective || summon.RaisedForTest);
        }
    }
    public static class SoulSalvageRuntime { public static bool IsReanimatedMiniboss(NpcHeroSummon summon) { return false; } }
    public static class SummonRuntime { public static int GetEffectiveSummonLimit(int limit) { return limit; } }
    public static class TransientServantSaveRuntime {
        public static void MarkDependent(Awaken.TG.Main.Locations.Location location, Awaken.TG.Main.Locations.Location owner) {
            if (location != null) location.MarkedNotSaved = true;
        }
    }
}

namespace Grailwright.Shared
{
    internal static class BorrowedHeroContext { internal static bool IsActive; }
}
