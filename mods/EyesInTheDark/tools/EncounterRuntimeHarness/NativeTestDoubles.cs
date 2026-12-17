using System;
using System.Collections.Generic;
using Awaken.TG.MVC;

namespace UnityEngine
{
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public static Vector3 operator -(Vector3 a, Vector3 b)
        {
            return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        }

        public float sqrMagnitude
        {
            get
            {
                return x * x + y * y + z * z;
            }
        }

        public static float Distance(Vector3 a, Vector3 b)
        {
            return (float)Math.Sqrt((a - b).sqrMagnitude);
        }
    }

    public static class Mathf
    {
        public static float Max(float a, float b)
        {
            return a > b ? a : b;
        }

        public static float Sqrt(float value)
        {
            return (float)Math.Sqrt(value);
        }
    }

    public class Component
    {
        private readonly Dictionary<Type, object> parts = new Dictionary<Type, object>();
        public T GetComponent<T>()
            where T : class
        {
            object result;
            return parts.TryGetValue(typeof(T), out result) ? result as T : null;
        }

        public void Put<T>(T value)
            where T : class
        {
            parts[typeof(T)] = value;
        }
    }

    public struct Bounds
    {
        public bool Visible;
    }

    public class Renderer
    {
        public Bounds bounds;
    }

    public class Transform
    {
        public Renderer[] Renderers { get; set; } = new Renderer[0];

        public T[] GetComponentsInChildren<T>()
            where T : class
        {
            if (typeof(T) != typeof(Renderer))
                return new T[0];
            T[] result = new T[Renderers.Length];
            for (int index = 0; index < Renderers.Length; index++)
                result[index] = Renderers[index] as T;
            return result;
        }
    }

    public class GameObject
    {
        public Transform transform { get; } = new Transform();
    }

    public class Camera
    {
        public bool SeesRenderers { get; set; }
    }

    public struct Plane
    {
        internal Camera Camera;
    }

    public static class GeometryUtility
    {
        public static Plane[] CalculateFrustumPlanes(Camera camera)
        {
            return new[] { new Plane { Camera = camera } };
        }

        public static bool TestPlanesAABB(Plane[] planes, Bounds bounds)
        {
            return planes != null && planes.Length > 0 && planes[0].Camera != null
                && planes[0].Camera.SeesRenderers && bounds.Visible;
        }
    }
}

namespace BepInEx.Logging
{
    public class ManualLogSource
    {
        public readonly List<string> Messages = new List<string>();
        public void LogInfo(object x)
        {
            Messages.Add("I:" + x);
        }

        public void LogDebug(object x)
        {
            Messages.Add("D:" + x);
        }

        public void LogWarning(object x)
        {
            Messages.Add("W:" + x);
        }
    }
}

namespace BepInEx
{
    public class PluginInfo
    {
        public object Instance { get; set; }
    }
}

namespace BepInEx.Bootstrap
{
    public static class Chainloader
    {
        public static readonly Dictionary<string, BepInEx.PluginInfo> PluginInfos = new Dictionary<string, BepInEx.PluginInfo>();
    }
}

namespace Awaken.TG.MVC
{
    public class Model
    {
        public static readonly List<string> DiscardedIds = new List<string>();
        public string ID { get; set; }
        public bool MarkedNotSaved { get; set; }
        public bool HasBeenDiscarded { get; set; }
        public bool ThrowOnDiscard { get; set; }
        public string DiscardFailureMessage { get; set; } = "discard";
        public int DiscardAttempts { get; private set; }
        public bool NativeSaveAllowed { get; set; } = true;

        public bool IsNotSaved
        {
            get
            {
                return MarkedNotSaved;
            }
        }

        public bool IsBeingSaved { get; private set; }

        public virtual void PrepareForSaving()
        {
            IsBeingSaved = false;
            var e = this as Elements.Element;
            if (!IsNotSaved && (e == null || e.GenericParentModel.AllowElementSave(e)))
                IsBeingSaved = NativeSaveAllowed;
        }

        public bool AllowElementSave(Elements.Element x)
        {
            return IsBeingSaved;
        }

        public virtual void Discard()
        {
            DiscardAttempts++;
            if (ThrowOnDiscard)
                throw new InvalidOperationException(DiscardFailureMessage);
            DiscardedIds.Add(ID);
            HasBeenDiscarded = true;
        }

        public static void ClearDiscardHistory()
        {
            DiscardedIds.Clear();
        }
    }

    public static class World
    {
        public static ServiceBag Services { get; set; }
    }

    public sealed class ServiceBag
    {
        private readonly Dictionary<Type, object> values = new Dictionary<Type, object>();
        public T TryGet<T>()
            where T : class
        {
            object x;
            return values.TryGetValue(typeof(T), out x) ? x as T : null;
        }

        public void Put<T>(T x)
            where T : class
        {
            values[typeof(T)] = x;
        }
    }
}

namespace Awaken.TG.MVC.Elements
{
    public class Element : Model
    {
        public Model GenericParentModel { get; set; }

        public void AddElement(object x)
        {
        }
    }
}

namespace Awaken.TG.Main.Locations
{
    using UnityEngine;
    using Awaken.TG.MVC;
    using Awaken.TG.MVC.Elements;

    public class Location : Model
    {
        readonly Dictionary<Type, object> parts = new Dictionary<Type, object>();
        public Vector3 Coords { get; set; }
        public Template Template { get; set; }
        public Component Spec { get; set; }
        public GameObject MainView { get; set; }

        public T TryGetElement<T>()
            where T : class
        {
            object x;
            return parts.TryGetValue(typeof(T), out x) ? x as T : null;
        }

        public bool HasElement<T>()
            where T : class
        {
            return TryGetElement<T>() != null;
        }

        public void AddElement<T>(T x)
            where T : class
        {
            parts[typeof(T)] = x;
            var e = x as Element;
            if (e != null)
                e.GenericParentModel = this;
        }
    }

    public class Template : Component
    {
        public string name;
    }
}

namespace Awaken.TG.Main.Heroes.Items
{
    using Awaken.TG.MVC;

    public class Item : Model
    {
        public object Owner { get; set; }
    }
}

namespace Awaken.TG.Main.Character
{
    public interface ICharacter
    {
    }
}

namespace Awaken.TG.Main.Heroes
{
    using Awaken.TG.MVC;
    using UnityEngine;

    public class VHeroController
    {
        public Camera MainCamera { get; set; }
    }

    public class Hero : Model, Awaken.TG.Main.Character.ICharacter
    {
        public static Hero Current { get; set; }
        public bool MainViewInitialized { get; set; } = true;
        public bool IsAlive { get; set; } = true;
        public bool IsDying { get; set; }
        public Vector3 Coords { get; set; }
        public VHeroController VHeroController { get; set; }
    }
}

namespace Awaken.TG.Main.Fights.NPCs
{
    using System.Collections.Generic;
    using Awaken.TG.MVC;
    using Awaken.TG.MVC.Elements;
    using Awaken.TG.Main.Character;
    using Awaken.TG.Main.Locations;
    using Awaken.TG.Main.Fights.Factions;

    public class NpcElement : Element, ICharacter
    {
        readonly Dictionary<Type, object> parts = new Dictionary<Type, object>();
        public bool IsAlive { get; set; } = true;
        public bool IsDying { get; set; }
        public bool IsSummonOrAlly { get; set; }
        public bool IsUnique { get; set; }
        public object StoryOnDeath { get; set; }
        public object NpcPresence { get; set; }
        public object Faction { get; set; } = new object ();
        public NpcAI NpcAI { get; set; } = new NpcAI();

        public Location ParentModel
        {
            get
            {
                return GenericParentModel as Location;
            }
        }

        public bool CanFight = true;
        public bool CanEnterCombat(bool x)
        {
            return CanFight;
        }

        public ICharacter GetCurrentTarget()
        {
            return NpcAI == null ? null : NpcAI.Target;
        }

        public T TryGetElement<T>()
            where T : class
        {
            object x;
            return parts.TryGetValue(typeof(T), out x) ? x as T : null;
        }

        public void AddElement<T>(T x)
            where T : class
        {
            parts[typeof(T)] = x;
            var e = x as Element;
            if (e != null)
                e.GenericParentModel = this.GenericParentModel;
        }
    }

    public class NpcAI
    {
        public bool Working { get; set; } = true;
        public bool InCombat { get; set; }
        public ICharacter Target { get; set; }

        public bool Acquire = true;
        public bool AcquireOnForce;
        public bool ThrowOnEnter;
        public void EnterCombatWith(ICharacter target, bool force)
        {
            if (ThrowOnEnter)
                throw new InvalidOperationException("enter");
            if (Acquire || (force && AcquireOnForce))
            {
                InCombat = true;
                Target = target;
            }
        }
    }
}

namespace Awaken.TG.Main.AI.Grid
{
    using System.Collections.Generic;
    using UnityEngine;
    using Awaken.TG.Main.Fights.NPCs;

    public class NpcGrid
    {
        public int Calls;
        public IEnumerable<NpcElement> Npcs = new NpcElement[0];
        public IEnumerable<NpcElement> GetNpcsInSphere(Vector3 c, float r)
        {
            Calls++;
            return Npcs;
        }
    }
}

namespace Awaken.TG.Main.Fights
{
    public static class AITargetingUtils
    {
        public static bool ForceAddCombatTarget(Awaken.TG.Main.Fights.NPCs.NpcElement a, Awaken.TG.Main.Character.ICharacter b, bool c)
        {
            a.NpcAI.Target = b;
            return true;
        }
    }
}

namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    using Awaken.TG.MVC;
    using Awaken.TG.Main.Fights.NPCs;
    using Awaken.TG.Main.Heroes;

    public enum CharacterLimitedLocationType
    {
        HeroSummon
    }

    public interface INpcSummon
    {
        object Owner { get; }

        bool HasBeenDiscarded { get; }
    }

    public class NpcHeroSummon : Awaken.TG.MVC.Elements.Element
    {
        public CharacterLimitedLocationType Type { get; set; }
        public Hero Owner { get; set; }
    }

    public class NpcSummon : INpcSummon
    {
        public object Owner { get; set; }
        public bool HasBeenDiscarded { get; set; }
    }
}

namespace Awaken.TG.Main.AI.Combat.Behaviours.MagicBehaviours
{
    using Awaken.TG.Main.Locations;
    using Awaken.TG.Main.Fights.NPCs;

    public class Parent
    {
        public NpcElement NpcElement { get; set; }
    }

    public class SummonAllyBehaviour
    {
        public Parent ParentModel { get; set; }

        public virtual void InitializeAlly(Location ally)
        {
        }
    }
}

namespace Awaken.TG.Main.Fights.Factions
{
    using Awaken.TG.Main.Fights.NPCs;

    public enum Antagonism
    {
        Hostile
    }

    public enum AntagonismLayer
    {
        Default
    }

    public enum AntagonismType
    {
        To
    }

    public static class WithFactionUtils
    {
        public static bool WantToFight(NpcElement a, NpcElement b)
        {
            return true;
        }
    }
}

namespace Awaken.TG.Main.Fights.Factions.Markers
{
    using System.Collections.Generic;
    using Awaken.TG.MVC.Elements;
    using Awaken.TG.Main.Fights.Factions;
    using Awaken.TG.Main.Character;

    public class CharacterAntagonism : Element
    {
        public static readonly List<CharacterAntagonism> Created = new List<CharacterAntagonism>();
        public CharacterAntagonism(AntagonismLayer a, AntagonismType b, ICharacter c, Antagonism d)
        {
            Created.Add(this);
        }
    }
}

namespace Awaken.TG.Main.Heroes.Statuses.Duration
{
    public class UntilIdle
    {
        public UntilIdle(object x)
        {
        }
    }

    public class AntagonismDuration : Awaken.TG.MVC.Elements.Element
    {
        public AntagonismDuration(UntilIdle x)
        {
        }
    }
}

namespace Awaken.TG.Main.Locations.Attachments
{
    public class NpcAttachment
    {
        public bool IsUnique;
        public State StoryOnDeath;
    }

    public class State
    {
        public bool IsSet;
    }
}

namespace Awaken.TG.Main.Locations.Attachments.Attachment
{
    public class NpcAttachment : Awaken.TG.Main.Locations.Attachments.NpcAttachment
    {
    }

    public class NpcPresenceAttachment
    {
    }

    public class ShopAttachment
    {
    }

    public class DialogueAttachment
    {
    }

    public class TemporaryDeathAttachment
    {
    }

    public class KillPreventionAttachment
    {
    }

    public class NpcKillOnSpawnAttachment
    {
    }
}

namespace Awaken.TG.Main.Locations.Attachments.Elements
{
    public class GameplayUniqueLocation
    {
    }
}

namespace Awaken.TG.Main.Locations.Actions
{
    public class DialogueAction
    {
    }
}

namespace Awaken.TG.Main.Locations.Shops
{
    public class Shop
    {
    }
}

namespace Awaken.TG.Main.Fights.NPCs.Presences
{
    public class NpcPresence
    {
    }
}

namespace Awaken.TG.Main.Locations.Actions.Attachments
{
    public class Placeholder
    {
    }
}

namespace Awaken.TG.Main.Locations.Setup
{
    public class Placeholder
    {
    }
}

namespace Awaken.TG.Main.AI.Utils
{
    public class Placeholder
    {
    }
}

namespace Awaken.TG.Main.Fights.DamageInfo
{
    public class Damage
    {
    }

    public class DamageOutcome
    {
        public Damage Damage { get; set; }
        public object AttackerPure { get; set; }
        public object TargetPure { get; set; }
    }
}

namespace SoulAndService
{
    using System.Collections.Generic;
    using Awaken.TG.Main.AI.SummonsAndAllies;
    using Awaken.TG.Main.Fights.NPCs;

    public sealed class SoulAndServicePlugin
    {
        public static SoulAndServicePlugin Instance;
        public bool IsEnabled = true;
        public int Warnings;
        public void LogWarning(string x)
        {
            Warnings++;
        }
    }

    // Encounters run outside the native serialization scope. The save
    // harness tests the real exclusion policy during serialization.
    internal static class OrdinarySummonSaveRuntime
    {
        internal static bool ShouldExclude(Awaken.TG.Main.Locations.Location location)
        {
            return false;
        }
    }

    public static class SummonerRuntime
    {
        public static NpcHeroSummon Root;
        public static readonly Dictionary<NpcElement, NpcHeroSummon> Roots = new Dictionary<NpcElement, NpcHeroSummon>();
        public static bool TryGetServingRoot(NpcElement x, out NpcHeroSummon root)
        {
            return Roots.TryGetValue(x, out root);
        }
    }

    public static class SummonRuntime
    {
        public static bool Explicit;
        public static bool HasExplicitTarget(NpcHeroSummon r, NpcElement t)
        {
            return Explicit;
        }
    }
}

namespace EyesInTheDark
{
    public sealed class FakeEyesProvider
    {
    }

    public sealed class HarnessThreat
    {
        public readonly List<string> Order;
        public bool Throw;
        public HarnessThreat(List<string> order)
        {
            Order = order;
        }

        public void NotifyLoad()
        {
            Order.Add("threat");
            if (Throw)
                throw new InvalidOperationException("threat");
        }
    }

    public sealed class HarnessReset
    {
        private readonly string _name;
        private readonly List<string> _order;
        public HarnessReset(string name, List<string> order)
        {
            _name = name;
            _order = order;
        }

        public void Reset()
        {
            _order.Add(_name);
        }

        public void ResetNight()
        {
            _order.Add(_name);
        }
    }

    public sealed class HarnessRelease
    {
        private readonly string _name;
        private readonly List<string> _order;
        public bool Throw;
        public int Releases;
        public Action OnRelease;
        public HarnessRelease(string name, List<string> order)
        {
            _name = name;
            _order = order;
        }

        public void Release()
        {
            Releases++;
            _order.Add(_name);
            if (OnRelease != null)
                OnRelease();
            if (Throw)
                throw new InvalidOperationException(_name);
        }

        public void Release(float unused)
        {
            Release();
        }
    }

    public sealed class HarnessClock
    {
        public double Seconds;
    }

    public sealed class HarnessStalker
    {
        public bool Passive;
        public bool IsPassiveStalker(Awaken.TG.Main.Fights.NPCs.NpcElement unused)
        {
            return Passive;
        }
    }

    public sealed partial class EyesInTheDarkPlugin
    {
        public static EyesInTheDarkPlugin Instance { get; set; }

        public BepInEx.Logging.ManualLogSource Logger = new BepInEx.Logging.ManualLogSource();
        internal bool CanReceiveEvents = true;
        internal bool FeatureEnabled = true;
        internal int DamageRoutes;
        internal int KillRoutes;

        internal readonly List<string> HarnessOrder = new List<string>();
        internal HarnessThreat _threat;
        internal HarnessReset _activity, _pacing, _notificationCooldowns;
        internal HarnessRelease _worldTimescale, _meter, _boundary, _wyrdVisuals;
        internal HarnessClock _activeRealTimeClock;
        internal HarnessStalker _stalkerRuntime;
        internal bool _hasContext = true, _wasFeatureEnabled = true, _hasKnownProtectionState = true;
        internal bool _restAtmosphereReconciliationPending = true, _visualLoadContinuityPending = true;
        internal float _pollElapsed;
        internal double _lastThreatClockSeconds;
        internal const float StatePollIntervalSeconds = 3f;
        public EyesInTheDarkPlugin()
        {
            _threat = new HarnessThreat(HarnessOrder);
            _activity = new HarnessReset("activity", HarnessOrder);
            _pacing = new HarnessReset("pacing", HarnessOrder);
            _notificationCooldowns = new HarnessReset("cooldowns", HarnessOrder);
            _worldTimescale = new HarnessRelease("timescale", HarnessOrder);
            _meter = new HarnessRelease("meter", HarnessOrder);
            _boundary = new HarnessRelease("boundary", HarnessOrder);
            _wyrdVisuals = new HarnessRelease("visual", HarnessOrder);
            _activeRealTimeClock = new HarnessClock();
            _stalkerRuntime = new HarnessStalker();
        }

        private bool IsFeatureEnabled()
        {
            return FeatureEnabled;
        }

        private float VanillaCycleMinutes()
        {
            return 10f;
        }

        private void ResetBattlecryState()
        {
            HarnessOrder.Add("battlecry");
        }

        private void ResetRestRisk()
        {
            HarnessOrder.Add("rest");
        }

        private void ResetHuntRuntime(string reason, bool unused)
        {
            HarnessOrder.Add("hunt");
        }

        private void UnbindGftBuiltInEventClaims()
        {
            HarnessOrder.Add("unbind");
        }

        private void BindGftBuiltInEventClaims()
        {
            HarnessOrder.Add("bind");
        }

        private void RefreshActiveRestAvailability()
        {
            HarnessOrder.Add("refresh");
        }

        private void OnDamageDealt(Awaken.TG.Main.Fights.DamageInfo.DamageOutcome unused)
        {
            DamageRoutes++;
        }

        private void OnKill(Awaken.TG.Main.Fights.DamageInfo.DamageOutcome unused)
        {
            KillRoutes++;
        }

        internal void TestEnterBorrowed(Awaken.TG.Main.Heroes.Hero hero)
        {
            EnterBorrowedHero(hero);
        }

        internal void TestLeaveBorrowed()
        {
            LeaveBorrowedHero();
        }

        internal void TestSummonDamage(Awaken.TG.Main.Fights.DamageInfo.DamageOutcome outcome)
        {
            OnSummonDamageDealt(outcome);
        }

        internal void TestSummonKill(Awaken.TG.Main.Fights.DamageInfo.DamageOutcome outcome)
        {
            OnSummonKill(outcome);
        }
    }
}
