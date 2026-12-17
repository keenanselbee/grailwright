using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Locations;
using UnityEngine;

namespace UnityEngine
{
    public partial struct Vector3
    {
        public static Vector3 zero { get { return new Vector3(0f, 0f, 0f); } }
        public static Vector3 up { get { return new Vector3(0f, 1f, 0f); } }
        public static Vector3 forward { get { return new Vector3(0f, 0f, 1f); } }
        public Vector3 normalized
        {
            get
            {
                float magnitude = (float)System.Math.Sqrt(sqrMagnitude);
                return magnitude <= 0.0001f
                    ? zero
                    : new Vector3(x / magnitude, y / magnitude, z / magnitude);
            }
        }

        public void Normalize()
        {
            Vector3 value = normalized;
            x = value.x;
            y = value.y;
            z = value.z;
        }

        public static Vector3 operator +(Vector3 left, Vector3 right)
        {
            return new Vector3(left.x + right.x, left.y + right.y, left.z + right.z);
        }

        public static Vector3 operator *(Vector3 value, float scale)
        {
            return new Vector3(value.x * scale, value.y * scale, value.z * scale);
        }

        public static float Dot(Vector3 left, Vector3 right)
        {
            return left.x * right.x + left.y * right.y + left.z * right.z;
        }
    }

    public struct Quaternion
    {
        public static Quaternion LookRotation(Vector3 forward)
        {
            return new Quaternion();
        }

        public static Quaternion AngleAxis(float angle, Vector3 axis)
        {
            return new Quaternion();
        }

        public static Vector3 operator *(Quaternion rotation, Vector3 point)
        {
            return point;
        }

        public static Quaternion operator *(Quaternion left, Quaternion right)
        {
            return left;
        }
    }

    public partial struct Bounds
    {
        public Vector3 min;
        public Vector3 max;
        public Vector3 center;
    }

    public partial class Transform
    {
        public Vector3 forward = Vector3.forward;
    }

    public partial class Camera
    {
        public Transform transform = new Transform();
        public Vector3 WorldToViewportPoint(Vector3 point)
        {
            return new Vector3(2f, 2f, point.z <= 0f ? 1f : point.z);
        }
    }

    public static partial class Mathf
    {
        public static float Clamp(float value, float minimum, float maximum)
        {
            return value < minimum ? minimum : value > maximum ? maximum : value;
        }
    }
}

namespace Awaken.TG.MVC
{
    public sealed class HarnessEventSystem
    {
        public void TryDisposeListener(ref Awaken.TG.MVC.Events.IEventListener listener)
        {
            listener = null;
        }

        public void RemoveAllListenersOwnedBy(object owner, bool dispose)
        {
        }
    }

    public static class ModelUtils
    {
        public static void AfterFullyInitialized(Model model, System.Action callback, object unused)
        {
            callback();
        }
    }

    public static class ModelExtensions
    {
        public static Awaken.TG.MVC.Events.IEventListener ListenTo<TModel, TEvent>(
            TModel model,
            TEvent eventId,
            System.Action<Awaken.TG.Main.Fights.DamageInfo.Damage> callback,
            Awaken.TG.MVC.Events.IListenerOwner owner)
        {
            return new Listener();
        }

        private sealed class Listener : Awaken.TG.MVC.Events.IEventListener
        {
        }
    }

    public static partial class World
    {
        public static HarnessEventSystem EventSystem = new HarnessEventSystem();
    }
}

namespace Awaken.TG.Main.Heroes
{
    using Awaken.TG.Main.Fights.Factions.Markers;

    public sealed class HarnessHeroCombat
    {
        public bool IsHeroInFight;
    }

    public partial class VHeroController
    {
        public Vector3 LookDirection = Vector3.forward;
    }

    public partial class Hero
    {
        public Quaternion Rotation;
        public bool IsPortaling;
        public bool IsSwimming;
        public bool IsSafeFromWyrdness;
        public HarnessHeroCombat HeroCombat;

        public bool HasElement<T>()
        {
            return false;
        }
    }
}

namespace Awaken.TG.Main.AI.Movement.States
{
    public abstract class MovementState
    {
    }

    public sealed class Observe : MovementState
    {
    }

    public sealed class FollowMovement : MovementState
    {
        public FollowMovement(Hero hero, float distance, Vector3 position, float angle)
        {
        }
    }

    public sealed class Flee : MovementState
    {
        public Flee(Hero hero)
        {
        }
    }
}

namespace Awaken.TG.Main.Fights
{
    public sealed class HealthElement
    {
        public static class Events
        {
            public static readonly object BeforeDamageTaken = new object();
        }
    }

}

namespace Awaken.TG.Main.Fights.Factions.Markers
{
    public sealed class PacifistMarker
    {
    }
}

namespace Awaken.TG.Main.Fights.NPCs
{
    using Awaken.TG.Main.AI.Combat.Attachments;
    using Awaken.TG.Main.AI.Movement.States;
    using Awaken.TG.Main.Fights;

    public sealed class HarnessMovement
    {
        public MovementState Current;

        public void ChangeMainState(MovementState state)
        {
            Current = state;
        }

        public void ResetMainState(MovementState state)
        {
            if (Current == state) Current = null;
        }
    }

    public partial class NpcAI
    {
        public void EnterCombatWith(Awaken.TG.Main.Heroes.Hero hero)
        {
            EnterCombatWith(hero, false);
        }
    }

    public partial class NpcElement
    {
        private readonly System.Collections.Generic.Dictionary<System.Type, object> _watcherElements =
            new System.Collections.Generic.Dictionary<System.Type, object>();
        public bool Hostile = true;
        public HarnessMovement Movement = new HarnessMovement();
        public HealthElement HealthElement = new HealthElement();

        public bool IsHostileToHero()
        {
            return Hostile;
        }

        public T AddElement<T>() where T : class, new()
        {
            T value = new T();
            _watcherElements[typeof(T)] = value;
            return value;
        }

        public bool HasElement<T>() where T : class
        {
            return _watcherElements.ContainsKey(typeof(T));
        }

        public void OnCompletelyInitialized(System.Action<NpcElement> callback)
        {
            callback(this);
        }
    }
}

namespace Awaken.TG.Main.Fights.DamageInfo
{
    public partial class Damage
    {
        public object DamageDealerPure;
    }
}

namespace Awaken.TG.Main.Locations
{
    public partial class Location
    {
        public Awaken.TG.Main.AI.Combat.Attachments.HideEnemyFromPlayer AddElement(
            Awaken.TG.Main.AI.Combat.Attachments.HideEnemyFromPlayer value)
        {
            return value;
        }
    }
}

namespace Awaken.TG.MVC.Events
{
    public interface IListenerOwner
    {
        bool CanReceiveEvents { get; }
    }

    public interface IEventListener
    {
    }
}

namespace Awaken.TG.Main.AI.Combat.Attachments
{
    public sealed class BlockEnterCombatMarker : Awaken.TG.MVC.Elements.Element
    {
    }

    public sealed class HideEnemyFromPlayer : Awaken.TG.MVC.Elements.Element
    {
        public HideEnemyFromPlayer(bool hidden)
        {
        }
    }
}

namespace Awaken.TG.Main.Locations.Spawners
{
    public static class BaseLocationSpawner
    {
        public static Vector3 VerifyPosition(
            Vector3 requested,
            Awaken.TG.Main.Templates.LocationTemplate template,
            bool allow)
        {
            return requested;
        }
    }
}

namespace Awaken.TG.Main.Templates
{
    using Awaken.TG.Main.Locations;

    public sealed class LocationTemplate
    {
        public string GUID;
        public static int SpawnCount;

        public Location SpawnLocation(Vector3 position, Quaternion rotation)
        {
            SpawnCount++;
            Location location = new Location { Coords = position };
            location.AddElement(new Awaken.TG.Main.Fights.NPCs.NpcElement());
            return location;
        }
    }

    public sealed class TemplateReference
    {
        private readonly string _guid;

        public TemplateReference(string guid)
        {
            _guid = guid;
        }

        public T Get<T>(object unused) where T : class
        {
            return new LocationTemplate { GUID = _guid } as T;
        }
    }
}

namespace Awaken.TG.Main.Wyrdnessing
{
    public sealed class WyrdnessService
    {
        public bool IsInRepeller(Vector3 position)
        {
            return false;
        }
    }
}

namespace Pathfinding
{
    public sealed class GraphNode
    {
    }

    public sealed class NNConstraint
    {
        public static readonly NNConstraint Walkable = new NNConstraint();
    }

    public struct NNInfo
    {
        public GraphNode node;
    }

    public sealed class AstarPath
    {
        public static AstarPath active = new AstarPath();

        public NNInfo GetNearest(Vector3 position, NNConstraint constraint)
        {
            return new NNInfo { node = new GraphNode() };
        }
    }

    public static class PathUtilities
    {
        public static bool IsPathPossible(GraphNode first, GraphNode second)
        {
            return true;
        }
    }
}

namespace WatcherRuntimeHarness
{
    internal static class Placeholder
    {
    }
}
