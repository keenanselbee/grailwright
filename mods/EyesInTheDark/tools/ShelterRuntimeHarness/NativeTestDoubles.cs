using System;
using System.Collections.Generic;
using System.Reflection;
using Awaken.TG.Assets;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.General.Configs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items.Attachments;
using Awaken.TG.Main.Heroes.Resting;
using Awaken.TG.Main.Locations.Actions;
using Awaken.TG.Main.Scenes;
using Awaken.TG.Main.Timing;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace UnityEngine
{
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public static Vector3 operator -(Vector3 left, Vector3 right)
        {
            return new Vector3(left.x - right.x, left.y - right.y, left.z - right.z);
        }

        public float sqrMagnitude
        {
            get { return x * x + y * y + z * z; }
        }
    }

    public static class Time
    {
        public static float timeScale = 1f;
        public static float unscaledDeltaTime = 0.2f;
    }

    public sealed class GameObject
    {
        public bool activeSelf;
        public void SetActive(bool active)
        {
            activeSelf = active;
        }
    }
}

namespace BepInEx.Configuration
{
    public sealed class ConfigEntry<T>
    {
        public T Value;
        public ConfigEntry(T value)
        {
            Value = value;
        }
    }

    public sealed class AcceptableValueRange<T>
    {
        public AcceptableValueRange(T minimum, T maximum)
        {
        }
    }

    public sealed class ConfigFile
    {
        public ConfigEntry<T> Bind<T>(string section, string key, T value, object description)
        {
            return new ConfigEntry<T>(value);
        }
    }
}

namespace BepInEx.Logging
{
    public sealed class ManualLogSource
    {
        public readonly List<string> Warnings = new List<string>();
        public readonly List<string> Errors = new List<string>();
        public void LogWarning(object message)
        {
            Warnings.Add(message.ToString());
        }

        public void LogError(object message)
        {
            Errors.Add(message.ToString());
        }
    }
}

namespace BepInEx
{
    public sealed class PluginInfo
    {
    }
}

namespace BepInEx.Bootstrap
{
    public static class Chainloader
    {
        public static readonly Dictionary<string, BepInEx.PluginInfo> PluginInfos =
            new Dictionary<string, BepInEx.PluginInfo>();
    }
}

namespace Awaken.TG.MVC
{
    public class Model
    {
        public bool HasBeenDiscarded;
    }

    public sealed class ServiceBag
    {
        private readonly Dictionary<Type, object> _services = new Dictionary<Type, object>();

        public T TryGet<T>() where T : class
        {
            object value;
            return _services.TryGetValue(typeof(T), out value) ? value as T : null;
        }

        public void Set<T>(T value) where T : class
        {
            _services[typeof(T)] = value;
        }
    }

    public static class World
    {
        public static ServiceBag Services = new ServiceBag();
        public static readonly List<NpcElement> Npcs = new List<NpcElement>();
        public static GameRealTime Time;
        public static object Fireplace;
        public static object Blocker;

        public static IEnumerable<T> All<T>() where T : class
        {
            if (typeof(T) == typeof(NpcElement))
            {
                foreach (NpcElement npc in Npcs)
                    yield return npc as T;
            }
        }

        public static T Any<T>() where T : class
        {
            if (typeof(T) == typeof(GameRealTime))
                return Time as T;
            if (typeof(T).Name == "FireplaceUI")
                return Fireplace as T;
            if (typeof(T).Name == "MapInteractabilityBlocker")
                return Blocker as T;
            return null;
        }

        public static void Reset()
        {
            Services = new ServiceBag();
            Npcs.Clear();
            Time = null;
            Fireplace = null;
            Blocker = null;
        }
    }
}

namespace Awaken.TG.MVC.Domains
{
    public sealed class Domain
    {
        private static readonly Domain Current = new Domain();
        public static Domain CurrentScene()
        {
            return Current;
        }
    }
}

namespace Awaken.TG.Assets
{
    public sealed class SceneReference
    {
        public string Id;
        public SceneReference(string id)
        {
            Id = id;
        }
    }

    public sealed class SceneConfigStore
    {
        private readonly Dictionary<string, Awaken.TG.Main.General.Configs.SceneConfig> _configs =
            new Dictionary<string, Awaken.TG.Main.General.Configs.SceneConfig>();

        public Awaken.TG.Main.General.Configs.SceneConfig GetSceneConfig(SceneReference reference)
        {
            if (reference == null) return null;
            Awaken.TG.Main.General.Configs.SceneConfig config;
            return _configs.TryGetValue(reference.Id, out config) ? config : null;
        }

        public void Set(SceneReference reference, Awaken.TG.Main.General.Configs.SceneConfig config)
        {
            _configs[reference.Id] = config;
        }
    }

    public sealed class CommonReferences
    {
        public static CommonReferences Get;
        public SceneConfigStore SceneConfigs = new SceneConfigStore();
    }
}

namespace Awaken.TG.Main.General.Configs
{
    public sealed class SceneConfig
    {
        public string GUID;
        public string sceneName;
        public bool openWorld;
        public bool allowWyrdNight;
        public bool additive;
        public bool prologue;
    }
}

namespace Awaken.TG.Main.Scenes
{
    public sealed class SceneService
    {
        public SceneReference ActiveSceneRef;
    }
}

namespace Awaken.TG.Main.Timing
{
    public sealed class WeatherTime
    {
        public DateTime Date;
    }

    public sealed class GameRealTime
    {
        public WeatherTime WeatherTime = new WeatherTime();
        public bool WillSkipTimeBeInterrupted(
            float skipTimeInHours,
            bool native,
            ref float skipTimeInHoursTillInterrupt)
        {
            return native;
        }
    }
}

namespace Awaken.TG.Main.Heroes
{
    using Awaken.TG.MVC;

    public class Invisibility
    {
        public bool Blocks;
        public virtual bool BlocksPerception(NpcElement npc)
        {
            return Blocks;
        }
    }

    public sealed class HeroFireplaceInvisibility : Invisibility
    {
    }

    public sealed class Hero : Model
    {
        private readonly List<Invisibility> _invisibility = new List<Invisibility>();
        public static Hero Current;
        public bool IsAlive = true;
        public bool InCombat;
        public Vector3 Coords;
        public object AIEntity = new object();

        public bool IsInCombat()
        {
            return InCombat;
        }

        public IEnumerable<T> Elements<T>() where T : class
        {
            if (typeof(T) == typeof(Invisibility))
            {
                foreach (Invisibility value in _invisibility)
                    yield return value as T;
            }
        }

        public void AddInvisibility(Invisibility invisibility)
        {
            _invisibility.Add(invisibility);
        }
    }
}

namespace Awaken.TG.Main.Fights
{
    public sealed class Placeholder
    {
    }
}

namespace Awaken.TG.Main.Fights.NPCs
{
    using Awaken.TG.MVC;
    using Awaken.TG.MVC.Domains;

    public enum VisibleState
    {
        Visible,
        Covered
    }

    public sealed class NpcPresence
    {
        public bool Available = true;
        public bool Attached = true;
    }

    public sealed class MovementController
    {
        public bool enabled = true;
    }

    public sealed class NpcMovement
    {
        public MovementController Controller = new MovementController();
    }

    public sealed class NpcParent : Model
    {
        private readonly HashSet<Type> _elements = new HashSet<Type>();

        public bool HasElement<T>()
        {
            return _elements.Contains(typeof(T));
        }

        public void AddElement<T>()
        {
            _elements.Add(typeof(T));
        }
    }

    public sealed class NpcAI
    {
        public bool Working = true;
        public bool InCombat;
        public bool InReturningToSpawn;
        public VisibleState Visibility = VisibleState.Visible;
        public int EnterCombatCalls;
        public bool LastForce;
        public Hero LastTarget;

        public VisibleState CanSee(object hero, bool throughAI)
        {
            return Visibility;
        }

        public void EnterCombatWith(Hero hero, bool force)
        {
            EnterCombatCalls++;
            LastTarget = hero;
            LastForce = force;
            InCombat = true;
        }
    }

    public sealed class NpcElement : Model
    {
        public bool HasCompletelyInitialized = true;
        public bool IsAlive = true;
        public bool IsDying;
        public bool IsUnique;
        public bool IsSummonOrAlly;
        public bool Hostile = true;
        public bool WantsFight = true;
        public bool CanFight = true;
        public bool OnScene = true;
        public object StoryOnDeath;
        public Vector3 Coords;
        public NpcAI NpcAI = new NpcAI();
        public NpcPresence NpcPresence = new NpcPresence();
        public NpcMovement Movement = new NpcMovement();
        public NpcParent ParentModel = new NpcParent();

        public bool IsOnSceneWithDomain(Domain domain)
        {
            return OnScene;
        }

        public bool IsHostileToHero()
        {
            return Hostile;
        }

        public bool WantToFight(Hero hero)
        {
            return WantsFight;
        }

        public bool CanEnterCombat(bool force)
        {
            return CanFight;
        }

        public object GetCurrentTarget()
        {
            return NpcAI.LastTarget;
        }
    }
}

namespace Awaken.TG.Main.Heroes.Items.Attachments
{
    using Awaken.TG.MVC;

    public sealed class ItemTemplate
    {
        public string GUID;
    }

    public sealed class Item
    {
        public object Owner;
        public ItemTemplate Template = new ItemTemplate();
    }

    public sealed class ItemPlaceLocation
    {
        public Item ParentModel;
        public bool SceneRequirementFulfilled
        {
            get { return false; }
        }
    }
}

namespace Awaken.TG.Main.Locations
{
    using Awaken.TG.Assets;
    using Awaken.TG.MVC;
    using Awaken.TG.MVC.Domains;

    public interface IPortalOverride
    {
    }

    public sealed class PortalParent
    {
        public Domain CurrentDomain = Domain.CurrentScene();
    }

    public sealed class Portal : Model
    {
        private SceneReference _targetScene;
        private readonly List<IPortalOverride> _overrides = new List<IPortalOverride>();
        public bool IsFrom = true;
        public bool IsTo;
        public bool IsHiddenFromUI;
        public PortalParent ParentModel = new PortalParent();

        public void SetTarget(SceneReference target)
        {
            _targetScene = target;
        }

        public void AddOverride(IPortalOverride value)
        {
            _overrides.Add(value);
        }

        public IEnumerable<T> Elements<T>() where T : class
        {
            if (typeof(T) == typeof(IPortalOverride))
            {
                foreach (IPortalOverride value in _overrides)
                    yield return value as T;
            }
        }
    }
}

namespace Awaken.TG.Main.Locations.Actions
{
    using Awaken.TG.Main.Locations;

    public sealed class TravelAction
    {
        public Portal ParentModel;
        public bool DisableInCombat
        {
            get { return true; }
        }
    }

    public sealed class DialogueAction
    {
    }
}

namespace Awaken.TG.Main.Locations.Setup
{
    public sealed class RuntimeLocationInitializer
    {
    }
}

namespace Awaken.TG.Main.Crafting.Fireplace
{
    using Awaken.TG.Main.Heroes.Items.Attachments;
    using Awaken.TG.Main.Locations.Setup;
    using Awaken.TG.MVC.Domains;

    public sealed class FireplaceLocation
    {
        public bool HasBeenDiscarded;
        public object Initializer = new RuntimeLocationInitializer();
        public ItemTemplate Template = new ItemTemplate();
        public Domain CurrentDomain = Domain.CurrentScene();
    }

    public sealed class WyrdRepellingFireplaceUI
    {
        public sealed class TalkData
        {
            public FireplaceLocation fireplaceLocation;
        }

        private TalkData _talkData = new TalkData();
        public bool HasBeenDiscarded;

        public void SetLocation(FireplaceLocation location)
        {
            _talkData.fireplaceLocation = location;
        }

        public void SpawnForedweller(Vector3 position)
        {
        }

        public void RecallPet()
        {
        }
    }

    public sealed class VWyrdRepellingFireplaceUI
    {
        public WyrdRepellingFireplaceUI Target;
        private GameObject recallPet = new GameObject();
        public void RefreshActions()
        {
        }
    }
}

namespace Awaken.TG.Main.Heroes.Resting
{
    public sealed class RestPopupUI
    {
        public int HourValueChange;

        public void Rest()
        {
        }
    }
}

namespace Awaken.TG.Graphics.Scene
{
    public sealed class MapInteractabilityBlocker : Awaken.TG.MVC.Model
    {
    }
}

namespace Awaken.TG.MVC.UI.Universal
{
    public sealed class FireplaceUI : Awaken.TG.MVC.Model
    {
    }
}

namespace Awaken.TG.Main.Locations.Attachments.Elements
{
    public sealed class GameplayUniqueLocation
    {
    }
}

namespace Awaken.TG.Main.Fights.Factions
{
    public sealed class Placeholder
    {
    }
}

namespace Awaken.TG.Main.Scenes.SceneConstructors
{
    public sealed class Placeholder
    {
    }
}

namespace Pathfinding
{
    using UnityEngine;

    public sealed class GraphNode
    {
        public bool Walkable = true;
        public uint GraphIndex;
        public uint Area = 1;
    }

    public struct NNInfo
    {
        public GraphNode node;
        public Vector3 position;
    }

    public sealed class NNConstraint
    {
        public static readonly NNConstraint Walkable = new NNConstraint();
    }

    public interface IRaycastableGraph
    {
        bool Linecast(Vector3 start, Vector3 end);
    }

    public sealed class TestGraph : IRaycastableGraph
    {
        public bool Blocked;
        public bool Linecast(Vector3 start, Vector3 end)
        {
            return Blocked;
        }
    }

    public sealed class AstarData
    {
        public object[] graphs;
    }

    public sealed class AstarPath
    {
        public static AstarPath active;
        public AstarData data;
        public bool InvalidStart;
        public bool InvalidEnd;
        public bool DifferentArea;
        public bool FarFromNode;
        private int _calls;

        public NNInfo GetNearest(Vector3 position, NNConstraint constraint)
        {
            bool start = _calls++ % 2 == 0;
            GraphNode node = new GraphNode
            {
                GraphIndex = 0,
                Area = (uint)((DifferentArea && !start) ? 2 : 1),
                Walkable = !(start ? InvalidStart : InvalidEnd)
            };
            Vector3 nodePosition = FarFromNode
                ? new Vector3(position.x + 2f, position.y, position.z)
                : position;
            return new NNInfo { node = node, position = nodePosition };
        }

        public void ResetCalls()
        {
            _calls = 0;
        }
    }
}

namespace Grailwright.Shared
{
    public static class BorrowedHeroContext
    {
        public static bool IsActive;
    }
}

namespace EyesInTheDark
{
    using Awaken.TG.MVC;
    using Awaken.TG.Main.Fights;

    public sealed class NightObservation
    {
        public bool HasPlayableHero = true;
        public bool AtTitleScreen;
        public bool IsLoading;
        public bool IsTransitioning;
        public bool IsTraveling;
        public bool SceneInitialized = true;
        public bool IsResting;
    }

    public sealed class RuntimeContext
    {
        public NightObservation Observation = new NightObservation();
    }

    public sealed partial class EyesInTheDarkPlugin
    {
        public static EyesInTheDarkPlugin Instance;
        public readonly BepInEx.Configuration.ConfigFile Config = new BepInEx.Configuration.ConfigFile();
        public readonly BepInEx.Logging.ManualLogSource Logger = new BepInEx.Logging.ManualLogSource();
        internal readonly Harmony _harmony = new Harmony("eitd.shelter.runtime.harness");
        internal bool HarnessFeatureEnabled = true;
        internal RuntimeContext HarnessContext = new RuntimeContext();
        internal readonly List<string> Diagnostics = new List<string>();

        private bool IsFeatureEnabled()
        {
            return HarnessFeatureEnabled;
        }

        private RuntimeContext SampleContext()
        {
            return HarnessContext;
        }

        private bool IsLiveModel(Model model)
        {
            return model != null && !model.HasBeenDiscarded;
        }

        private object UiDescription(
            string description,
            string section,
            string displayName,
            int sectionOrder,
            int order,
            object acceptable = null)
        {
            return description;
        }

        private void LogDiagnostic(string message)
        {
            Diagnostics.Add(message);
        }

        internal void HarnessInitialize()
        {
            Instance = this;
            _shelterReady = true;
            _shelterRestHooksReady = true;
            _indoorCamping = new ConfigEntry<bool>(true);
            _localRestDanger = new ConfigEntry<bool>(true);
            _combatDoorEscape = new ConfigEntry<bool>(true);
            _localRestChance = new ConfigEntry<float>(100f);
            _localRestRadius = new ConfigEntry<float>(35f);
        }

        internal void HarnessSetWake(Hero hero, NpcElement enemy, string sceneGuid, long startMinute, float hours, bool committed, bool popup)
        {
            _shelterWake = new ShelterWake
            {
                Hero = hero,
                Enemy = new WeakReference(enemy),
                SceneGuid = sceneGuid,
                StartMinute = startMinute,
                Hours = hours,
                Committed = committed
            };
            _shelterRestPopup = popup ? new RestPopupUI() : null;
        }

        internal bool HarnessWakeExists
        {
            get { return _shelterWake != null; }
        }

        internal bool HarnessWakeCommitted
        {
            get { return _shelterWake != null && _shelterWake.Committed; }
        }

        internal float HarnessWakeStableSeconds
        {
            get { return _shelterWake == null ? -1f : _shelterWake.StableSeconds; }
        }

        internal float HarnessWakeHours
        {
            get { return _shelterWake == null ? -1f : _shelterWake.Hours; }
        }

        internal NpcElement HarnessWakeEnemy
        {
            get { return _shelterWake == null ? null : _shelterWake.Enemy.Target as NpcElement; }
        }

        internal void HarnessBeforeInterruption(ref float hours)
        {
            ShelterWake state;
            ShelterPatch.BeforeInterruptionQuery(ref hours, out state);
            _harnessQueryState = state;
        }

        internal void HarnessAfterInterruption(ref float until, ref bool result)
        {
            ShelterPatch.AfterInterruptionQuery(_harnessQueryState, ref until, ref result);
        }

        internal void HarnessFinishRest(Exception exception)
        {
            ShelterPatch.FinishRest(exception);
        }

        internal void HarnessTickShelterRest()
        {
            TickShelterRest();
        }

        internal void HarnessPrepareShelterRest(RestPopupUI popup)
        {
            PrepareShelterRest(popup);
        }

        internal void HarnessPatchShelter()
        {
            PatchShelter();
        }

        internal bool HarnessShelterReady
        {
            get { return _shelterReady; }
        }

        internal void HarnessPlacement(ItemPlaceLocation location, ref bool result)
        {
            ShelterPatch.AfterPlacementScene(location, ref result);
        }

        internal void HarnessCombatDoor(TravelAction action, ref bool result)
        {
            ShelterPatch.AfterDisableInCombat(action, ref result);
        }

        internal void HarnessSetFeatureEnabled(bool enabled)
        {
            HarnessFeatureEnabled = enabled;
        }

        internal void HarnessSetLocalDanger(bool enabled)
        {
            _localRestDanger.Value = enabled;
        }

        internal void HarnessSetIndoorCamping(bool enabled)
        {
            _indoorCamping.Value = enabled;
        }

        internal void HarnessSetCombatDoorEscape(bool enabled)
        {
            _combatDoorEscape.Value = enabled;
        }

        private ShelterWake _harnessQueryState;
    }
}
