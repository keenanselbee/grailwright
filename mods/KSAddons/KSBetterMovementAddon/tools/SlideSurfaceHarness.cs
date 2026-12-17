using System;
using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using UniTaskVoid = System.Threading.Tasks.Task;
using Awaken.TG.Main.Heroes.Combat;
using Awaken.TG.Main.Heroes.FootSteps;
using Awaken.TG.Main.Heroes.MovementSystems;
using Awaken.TG.Main.Utility.Animations;
using Awaken.TG.Main.Utility.Terrain;
using BepInEx.Logging;
using FMODUnity;
using HarmonyLib;
using UnityEngine;

namespace UnityEngine
{
    public class Object
    {
        internal bool destroyed;
        public static int InstantiateCount;
        public static int DestroyCount;
        public static readonly List<string> Lifecycle = new List<string>();

        public static T Instantiate<T>(T original) where T : Object
        {
            InstantiateCount++;
            ComputeShader shader = original as ComputeShader;
            if (shader != null)
            {
                return (T)(Object)shader.Clone();
            }

            throw new InvalidOperationException("The fixture only instantiates ComputeShader objects.");
        }

        public static void Destroy(Object target)
        {
            if (target != null && !target.destroyed)
            {
                target.destroyed = true;
                DestroyCount++;
                Lifecycle.Add("destroy:" + (target as ComputeShader).Name);
            }
        }

        public static T FindAnyObjectByType<T>() where T : Object
        {
            return null;
        }

        public static bool operator ==(Object left, Object right)
        {
            bool leftNull = ReferenceEquals(left, null) || (!ReferenceEquals(left, null) && left.destroyed);
            bool rightNull = ReferenceEquals(right, null) || (!ReferenceEquals(right, null) && right.destroyed);
            if (leftNull || rightNull) { return leftNull == rightNull; }
            return ReferenceEquals(left, right);
        }

        public static bool operator !=(Object left, Object right) { return !(left == right); }
        public override bool Equals(object other) { return this == other as Object; }
        public override int GetHashCode() { return base.GetHashCode(); }
    }

    public sealed class ComputeShader : Object
    {
        public readonly string Name;
        public object Results;

        public ComputeShader(string name) { Name = name; }

        internal ComputeShader Clone()
        {
            return new ComputeShader(Name + " (slide clone)") { Results = Results };
        }
    }

    public sealed class Texture2D : Object { }
    public sealed class Transform : Object { public Vector3 position; }
    public struct Vector2 { }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 up { get { return new Vector3(0f, 1f, 0f); } }
        public static Vector3 down { get { return new Vector3(0f, -1f, 0f); } }
        public static Vector3 operator +(Vector3 left, Vector3 right)
        {
            return new Vector3(left.x + right.x, left.y + right.y, left.z + right.z);
        }
        public static Vector3 operator *(Vector3 value, float scalar)
        {
            return new Vector3(value.x * scalar, value.y * scalar, value.z * scalar);
        }
    }

    public enum QueryTriggerInteraction { Ignore }
    public struct RaycastHit { public Collider collider; }
    public class Collider : Object
    {
        public object ParentComponent;
        public object GetComponentInParent(Type type)
        {
            return ParentComponent != null && type.IsInstanceOfType(ParentComponent)
                ? ParentComponent
                : null;
        }

        public T GetComponentInParent<T>() where T : class
        {
            return ParentComponent as T;
        }
    }

    public static class Physics
    {
        public static Collider NextCollider;
        public static bool Raycast(
            Vector3 origin,
            Vector3 direction,
            out RaycastHit hit,
            float distance,
            int layerMask,
            QueryTriggerInteraction query)
        {
            hit = new RaycastHit { collider = NextCollider };
            return NextCollider != null;
        }
    }
}

namespace BepInEx.Logging
{
    public sealed class ManualLogSource
    {
        public readonly List<string> Warnings = new List<string>();
        public void LogWarning(object value) { Warnings.Add(value == null ? string.Empty : value.ToString()); }
        public void LogInfo(object value) { }
    }
}

namespace HarmonyLib
{
    public static class AccessTools
    {
        public static FieldInfo Field(Type type, string name)
        {
            return type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        }
    }
}

namespace FMODUnity
{
    public struct FMODParameter
    {
        public string name;
        public float value;
        public FMODParameter(string name, float value) { this.name = name; this.value = value; }
    }
}

namespace Awaken.TG.Main.Heroes.Combat
{
    public sealed class VHeroController : UnityEngine.Object
    {
        public readonly UnityEngine.Transform Transform = new UnityEngine.Transform();
        public UnityEngine.Vector3 HorizontalVelocity;
        public float HorizontalSpeed;
        public Awaken.TG.Main.Heroes.FootSteps.VHeroFootsteps Footsteps;

        public T GetComponentInChildren<T>(bool includeInactive) where T : class
        {
            return Footsteps as T;
        }

        public T GetComponentInParent<T>() where T : class
        {
            return Footsteps as T;
        }
    }
}

namespace Awaken.TG.Main.Heroes.MovementSystems
{
    public sealed class HumanoidMovementBase : UnityEngine.Object
    {
        public Awaken.TG.Main.Heroes.Combat.VHeroController Controller;
    }
}

namespace Awaken.TG.Main.Heroes.FootSteps
{
    public sealed class VHeroFootsteps : UnityEngine.Object
    {
        private UnityEngine.ComputeShader splatmapsSampleShader;
        private bool _walkOnWater;

        public VHeroFootsteps(UnityEngine.ComputeShader shader) { splatmapsSampleShader = shader; }
        public void SetWalkingOnWater(bool value) { _walkOnWater = value; }
    }
}

namespace Awaken.TG.Main.Utility.Animations { }

namespace Awaken.TG.Main.Utility.Terrain
{
    public sealed class SurfaceType
    {
        public readonly string FModParameterName;
        public SurfaceType(string name) { FModParameterName = name; }
        public static readonly SurfaceType TerrainGround = new SurfaceType("ground");
        public static readonly SurfaceType TerrainGrass = new SurfaceType("grass");
        public static readonly SurfaceType TerrainPuddle = new SurfaceType("puddle");
        public static readonly SurfaceType[] TerrainTypes = { TerrainGround, TerrainGrass, TerrainPuddle };
    }

    public sealed class MeshSurfaceType : UnityEngine.Object
    {
        public SurfaceType SurfaceType;
    }

    public interface IFootstepSource
    {
        void GetSampleData(
            UnityEngine.RaycastHit hit,
            out UnityEngine.Texture2D[] splatmaps,
            out int[] fmodIndices,
            out UnityEngine.Vector2 uv);
    }

    public sealed class TerrainFootstepSource : IFootstepSource
    {
        public void GetSampleData(
            UnityEngine.RaycastHit hit,
            out UnityEngine.Texture2D[] splatmaps,
            out int[] fmodIndices,
            out UnityEngine.Vector2 uv)
        {
            splatmaps = new UnityEngine.Texture2D[0];
            fmodIndices = new int[0];
            uv = new UnityEngine.Vector2();
        }
    }

    public static class FootStepsUtils
    {
        public static void ClearParameters(FMODUnity.FMODParameter[] parameters)
        {
            for (int index = 0; index < parameters.Length; index++)
            {
                parameters[index].value = 0f;
            }
        }
    }

    public sealed class FootstepCategoryProvider : IDisposable
    {
        public static int ConstructionCount;
        public static int DisposeCount;
        public static bool ThrowOnNextConstruction;
        public static TaskCompletionSource<bool> PendingSample;

        private readonly UnityEngine.ComputeShader _shader;
        private bool _disposed;

        public FootstepCategoryProvider(UnityEngine.ComputeShader shader)
        {
            ConstructionCount++;
            _shader = shader;
            if (ThrowOnNextConstruction)
            {
                ThrowOnNextConstruction = false;
                throw new InvalidOperationException("fixture provider construction failure");
            }

            // The native provider owns this binding. The test verifies that
            // production gives it a clone rather than the hero-owned shader.
            _shader.Results = "provider-results-" + ConstructionCount;
        }

        public Task FillFootsteps(
            UnityEngine.Texture2D[] splatmaps,
            int[] fmodIndices,
            UnityEngine.Vector2 uv,
            FMODUnity.FMODParameter[] parameters,
            string fallback)
        {
            Task gate = PendingSample == null ? Task.CompletedTask : PendingSample.Task;
            return Complete(gate, parameters, fallback);
        }

        private static async Task Complete(
            Task gate,
            FMODUnity.FMODParameter[] parameters,
            string fallback)
        {
            await gate;
            parameters[1] = new FMODUnity.FMODParameter(SurfaceType.TerrainGrass.FModParameterName, 1f);
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                DisposeCount++;
                UnityEngine.Object.Lifecycle.Add("dispose-provider:" + _shader.Name);
            }
        }
    }
}

namespace Keenan.TGFoA.BetterMovementAddon
{
    internal sealed class BetterMovementAddonPlugin
    {
        internal bool DiagnosticsEnabled { get { return false; } }
        internal static bool TryGetController(
            Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase movement,
            out Awaken.TG.Main.Heroes.Combat.VHeroController controller)
        {
            controller = movement == null ? null : movement.Controller;
            return controller != null;
        }
    }

    internal static class SlideSurfaceHarnessTaskExtensions
    {
        internal static void Forget(this Task task)
        {
            if (task == null) { throw new ArgumentNullException("task"); }
            LastForgotten = task;
        }

        internal static Task LastForgotten;
    }

    public static class SlideSurfaceExecutableHarness
    {
        private static int _assertions;

        public static async Task RunAsync()
        {
            NativeBindingAndReuse();
            DestroyedHeroReplacementReleasesOldOwnedResources();
            await DisposeDefersPendingReleaseAndSuppressesCallback();
            InitializationFailureFallsBackAndRecovers();
            Console.WriteLine("Slide surface executable regression: " + _assertions + " assertions passed.");
        }

        private static void NativeBindingAndReuse()
        {
            ResetFixture();
            UnityEngine.ComputeShader native = new UnityEngine.ComputeShader("hero shader");
            native.Results = "native-results";
            Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase movement;
            SlideSurfaceDetector detector = CreateDetector(native, out movement);
            detector.BeginSlide(1);

            string first = Request(detector, movement, 1);
            Assert(first == "grass", "A completed terrain sample selects the provider surface.");
            Assert(native.Results as string == "native-results", "Provider initialization must preserve the native Results binding.");
            UnityEngine.ComputeShader owned = SamplingShader(detector);
            Assert(owned != null && !System.Object.ReferenceEquals(owned, native), "The detector owns a shader clone.");
            Assert(Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.ConstructionCount == 1,
                "The first sample constructs one provider.");
            Assert(UnityEngine.Object.InstantiateCount == 1, "The first sample clones the hero shader once.");

            string second = Request(detector, movement, 1);
            Assert(second == "grass", "A repeated sample completes through the existing provider.");
            Assert(Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.ConstructionCount == 1,
                "Repeated samples reuse the provider.");
            Assert(UnityEngine.Object.InstantiateCount == 1, "Repeated samples reuse the owned shader clone.");
            detector.Dispose();
            Assert(owned.destroyed, "Ordinary disposal destroys the owned shader.");
            Assert(!native.destroyed, "Ordinary disposal must never destroy the native hero shader.");
            Assert(Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.DisposeCount == 1,
                "Ordinary disposal releases the provider once.");
            Assert(UnityEngine.Object.Lifecycle[0] == "dispose-provider:" + owned.Name
                && UnityEngine.Object.Lifecycle[1] == "destroy:" + owned.Name,
                "Provider disposal must precede destruction of its owned shader.");
            detector.Dispose();
            Assert(Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.DisposeCount == 1
                && UnityEngine.Object.DestroyCount == 1,
                "Ordinary disposal is idempotent.");
        }

        private static void DestroyedHeroReplacementReleasesOldOwnedResources()
        {
            ResetFixture();
            UnityEngine.ComputeShader firstNative = new UnityEngine.ComputeShader("first hero shader");
            Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase movement;
            SlideSurfaceDetector detector = CreateDetector(firstNative, out movement);
            detector.BeginSlide(1);
            Request(detector, movement, 1);
            UnityEngine.ComputeShader firstOwned = SamplingShader(detector);

            UnityEngine.ComputeShader secondNative = new UnityEngine.ComputeShader("second hero shader");
            Awaken.TG.Main.Heroes.Combat.VHeroController replacement = new Awaken.TG.Main.Heroes.Combat.VHeroController();
            replacement.Footsteps = new Awaken.TG.Main.Heroes.FootSteps.VHeroFootsteps(secondNative);
            movement.Controller.Footsteps.destroyed = true;
            movement.Controller = replacement;
            Request(detector, movement, 1);

            Assert(firstOwned.destroyed, "A destroyed hero replacement releases the prior owned shader.");
            Assert(Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.DisposeCount == 1,
                "Hero replacement disposes the prior provider once.");
            Assert(UnityEngine.Object.InstantiateCount == 2, "Hero replacement clones the new hero shader.");
            Assert(!System.Object.ReferenceEquals(SamplingShader(detector), firstOwned), "The replacement owns a new clone.");
            detector.Dispose();
        }

        private static async Task DisposeDefersPendingReleaseAndSuppressesCallback()
        {
            ResetFixture();
            UnityEngine.ComputeShader native = new UnityEngine.ComputeShader("pending hero shader");
            Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase movement;
            SlideSurfaceDetector detector = CreateDetector(native, out movement);
            detector.BeginSlide(1);
            Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.PendingSample = new TaskCompletionSource<bool>();
            bool callback = false;
            PrepareTerrain();
            detector.RequestSurface(movement, 1, delegate { callback = true; });
            Task pending = SlideSurfaceHarnessTaskExtensions.LastForgotten;
            Assert(pending != null && !pending.IsCompleted, "The fixture must hold an actual pending terrain request.");
            UnityEngine.ComputeShader owned = SamplingShader(detector);
            detector.Dispose();
            detector.Dispose();
            Assert(!owned.destroyed, "Dispose retains owned resources while a terrain request is pending.");
            Assert(Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.DisposeCount == 0,
                "Dispose does not release the pending provider early.");

            Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.PendingSample.SetResult(true);
            await pending;
            Assert(!callback, "A disposed detector must not invoke the pending callback.");
            Assert(owned.destroyed, "The completed pending request releases the owned shader.");
            Assert(Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.DisposeCount == 1,
                "The completed pending request disposes its provider exactly once.");
        }

        private static void InitializationFailureFallsBackAndRecovers()
        {
            ResetFixture();
            UnityEngine.ComputeShader native = new UnityEngine.ComputeShader("retry hero shader");
            native.Results = "native-results";
            Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase movement;
            SlideSurfaceDetector detector = CreateDetector(native, out movement);
            detector.BeginSlide(1);
            Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.ThrowOnNextConstruction = true;
            string fallback = Request(detector, movement, 1);
            Assert(fallback == "ground", "Provider initialization failure falls back to ground audio.");
            Assert(UnityEngine.Object.InstantiateCount == 1 && UnityEngine.Object.DestroyCount == 1,
                "Failed initialization destroys its owned shader clone.");
            Assert(SamplingShader(detector) == null && Provider(detector) == null,
                "Failed initialization retains no half-created provider state.");
            Assert(native.Results as string == "native-results",
                "Failed initialization does not alter the native binding; actual=" + native.Results);

            string recovered = Request(detector, movement, 1);
            Assert(recovered == "grass", "A later request can recover after an initialization failure.");
            Assert(UnityEngine.Object.InstantiateCount == 2,
                "Recovery uses a fresh shader clone.");
            detector.Dispose();
        }

        private static SlideSurfaceDetector CreateDetector(
            UnityEngine.ComputeShader native,
            out Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase movement)
        {
            Awaken.TG.Main.Heroes.Combat.VHeroController controller = new Awaken.TG.Main.Heroes.Combat.VHeroController();
            controller.Footsteps = new Awaken.TG.Main.Heroes.FootSteps.VHeroFootsteps(native);
            movement = new Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase { Controller = controller };
            return new SlideSurfaceDetector(new BetterMovementAddonPlugin(), new BepInEx.Logging.ManualLogSource());
        }

        private static string Request(
            SlideSurfaceDetector detector,
            Awaken.TG.Main.Heroes.MovementSystems.HumanoidMovementBase movement,
            int generation)
        {
            PrepareTerrain();
            string resolved = null;
            detector.RequestSurface(movement, generation, delegate(int ignored, string surface) { resolved = surface; });
            return resolved;
        }

        private static void PrepareTerrain()
        {
            UnityEngine.Physics.NextCollider = new UnityEngine.Collider
            {
                ParentComponent = new Awaken.TG.Main.Utility.Terrain.TerrainFootstepSource()
            };
        }

        private static UnityEngine.ComputeShader SamplingShader(SlideSurfaceDetector detector)
        {
            return (UnityEngine.ComputeShader)PrivateField("_samplingShader").GetValue(detector);
        }

        private static Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider Provider(SlideSurfaceDetector detector)
        {
            return (Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider)PrivateField("_provider").GetValue(detector);
        }

        private static FieldInfo PrivateField(string name)
        {
            FieldInfo field = typeof(SlideSurfaceDetector).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) { throw new Exception("Production detector is missing expected field: " + name); }
            return field;
        }

        private static void ResetFixture()
        {
            UnityEngine.Object.InstantiateCount = 0;
            UnityEngine.Object.DestroyCount = 0;
            UnityEngine.Object.Lifecycle.Clear();
            UnityEngine.Physics.NextCollider = null;
            Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.ConstructionCount = 0;
            Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.DisposeCount = 0;
            Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.ThrowOnNextConstruction = false;
            Awaken.TG.Main.Utility.Terrain.FootstepCategoryProvider.PendingSample = null;
            SlideSurfaceHarnessTaskExtensions.LastForgotten = null;
        }

        private static void Assert(bool condition, string message)
        {
            _assertions++;
            if (!condition) { throw new Exception(message); }
        }
    }
}
