using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

// Small renderer doubles model Unity destroyed-object equality and HDRP's
// cleanup-after-setup lifecycle. Production controller/pass sources run intact.
namespace UnityEngine
{
    public class Object
    {
        internal bool Destroyed;
        public string name;
        public static bool operator ==(Object left, Object right)
        {
            bool l = ReferenceEquals(left, null) || left.Destroyed;
            bool r = ReferenceEquals(right, null) || right.Destroyed;
            return l || r ? l == r : ReferenceEquals(left, right);
        }
        public static bool operator !=(Object left, Object right) { return !(left == right); }
        public override bool Equals(object value) { return ReferenceEquals(this, value); }
        public override int GetHashCode() { return base.GetHashCode(); }
    }
    public struct Scene { public bool IsValid() { return true; } }
    public class GameObject { public bool activeInHierarchy = true; public Scene scene; }
    public class Component : Object { public GameObject gameObject = new GameObject(); }
    public class Transform : Object { public Vector3 position; }
    public struct Vector3 { }
    public struct Color { public float r, g, b, a; }
    public static class Time { public static float unscaledTime; }
    public static class Resources
    {
        public static Object[] Objects;
        public static Object[] FindObjectsOfTypeAll(Type type) { return Objects; }
    }
    public static class Shader { public static int PropertyToID(string name) { return name.GetHashCode(); } }
    public class Material : Object
    {
        public static readonly List<Material> Created = new List<Material>();
        public Material() { name = "native"; }
        public Material(Material source) { name = source.name; Created.Add(this); }
        public bool HasProperty(int id) { return true; }
        public void SetVector(int id, Vector3 value) { }
        public void SetFloat(int id, float value) { }
        public void SetColor(int id, Color value) { }
    }
    public static class Mathf
    {
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static float Clamp(float v, float a, float b) { return Math.Min(b, Math.Max(a, v)); }
        public static float Clamp01(float v) { return Clamp(v, 0f, 1f); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); return Lerp(a, b, t * t * (3 - 2 * t)); }
    }
}
namespace UnityEngine.Rendering
{
    public static class CoreUtils
    {
        public static int Draws;
        public static void Destroy(UnityEngine.Object value) { if (value != null) value.Destroyed = true; }
        public static void DrawFullScreen(object command, Material material) { if (material == null) throw new Exception("Destroyed material drawn"); Draws++; }
    }
}
namespace UnityEngine.Rendering.HighDefinition
{
    public struct CustomPassContext { public object cmd; }
    public class CustomPass
    {
        public string name;
        public bool enabled = true;
        public int targetColorBuffer, targetDepthBuffer, clearFlags;
        private bool setup;
        protected virtual void Execute(CustomPassContext context) { }
        protected virtual void Cleanup() { }
        public void Render() { if (enabled) { setup = true; Execute(new CustomPassContext()); } }
        public void CleanupAfterSetup() { if (setup) { Cleanup(); setup = false; } }
    }
    public class CustomPassVolume : Component
    {
        public bool isActiveAndEnabled = true;
        public readonly List<CustomPass> customPasses = new List<CustomPass>();
        public void Disable() { isActiveAndEnabled = false; foreach (CustomPass pass in customPasses) pass.CleanupAfterSetup(); }
        public void Render() { if (isActiveAndEnabled) foreach (CustomPass pass in customPasses) pass.Render(); }
    }
}
namespace BepInEx.Logging { public class ManualLogSource { public void LogInfo(string text) { } public void LogWarning(string text) { throw new Exception(text); } } }
namespace HarmonyLib
{
    public static class AccessTools
    {
        public static Type TypeByName(string name) { return typeof(AccessTools).Assembly.GetType(name); }
        public static FieldInfo Field(Type type, string name) { return type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic); }
    }
}
namespace Awaken.TG.Graphics.DayNightSystem
{
    public class HeroWyrdNightEdge : CustomPass
    {
        public Color color;
        public float radius = 32f, thickness = .25f, maskIntensity = 3f;
        public Material sourceMaterial = new Material();
        public Transform targetObject = new Transform();
    }
    public class WyrdNightCustomPassController : Component
    {
        public CustomPassVolume _customPassVolume = new CustomPassVolume();
    }
}
namespace EyesInTheDark
{
    internal enum WyrdnessPalette { Purple, NativeOrange }
    internal static class WyrdVisualMath
    {
        public static Color NormalizeHdrHue(Color color) { return color; }
        public static Color ScaleSaturation(Color color, float amount) { return color; }
        public static Color ShiftTowardRed(Color color, Color red, float threat, float blend) { return color; }
    }
    public static class BoundaryRuntimeHarness
    {
        private static int checks;
        private static void Check(bool value, string message) { checks++; if (!value) throw new Exception(message); }
        public static void Main()
        {
            NightObservation observation = new NightObservation {
                HasPlayableHero = true, HeroAlive = true, SceneKnown = true,
                SceneInitialized = true, IsOutdoor = true, AllowsWyrdNight = true,
                HasWorldTime = true, GameSaysNight = true
            };
            Check(NightStateEvaluator.CanShowBoundary(observation, true, false), "real night must work even if sight mod says day");
            observation.GameSaysNight = false; observation.HeroSaysNight = true;
            Check(!NightStateEvaluator.CanShowBoundary(observation, true, false), "artificial night must not show daylight rings");
            observation.GameSaysNight = true;
            Check(!NightStateEvaluator.CanShowBoundary(observation, true, true), "protected town/bonfire");
            Check(!NightStateEvaluator.CanShowBoundary(observation, false, false), "unknown protection");
            foreach (string field in new[] { "HasPlayableHero", "HeroAlive", "SceneKnown", "SceneInitialized", "IsOutdoor", "AllowsWyrdNight", "HasWorldTime" })
            {
                object invalid = observation;
                typeof(NightObservation).GetField(field).SetValue(invalid, false);
                Check(!NightStateEvaluator.CanShowBoundary((NightObservation)invalid, true, false), field);
            }
            foreach (string field in new[] { "AtTitleScreen", "IsLoading", "IsTransitioning", "IsTraveling", "IsPrologue" })
            {
                object invalid = observation;
                typeof(NightObservation).GetField(field).SetValue(invalid, true);
                Check(!NightStateEvaluator.CanShowBoundary((NightObservation)invalid, true, false), field);
            }
            observation.IsResting = true;
            Check(NightStateEvaluator.CanShowBoundary(observation, true, false), "rest popup must not blink unchanged night rings");

            var native = new Awaken.TG.Graphics.DayNightSystem.WyrdNightCustomPassController();
            var edge = new Awaken.TG.Graphics.DayNightSystem.HeroWyrdNightEdge();
            var volume = native._customPassVolume;
            volume.customPasses.Add(edge);
            Resources.Objects = new UnityEngine.Object[] { native };
            var controller = new BoundaryController(new BepInEx.Logging.ManualLogSource(), null);
            var settings = new BoundarySettings { RenderMode = BoundaryRenderMode.Layered, HdrIntensity = 1f, ThreatVisualScale = 1f };
            controller.Update(true, false, settings, 0f, true);
            volume.Render();
            Check(CoreUtils.Draws == 0 && !edge.enabled, "daylight must suppress owned and replaced native pass");
            controller.Update(true, true, settings, 0f, true);
            volume.Render();
            Check(CoreUtils.Draws == 3, "night entry draws three rings");
            controller.Update(true, false, settings, 0f, true);
            controller.Tick(.1f, false); volume.Render();
            Check(CoreUtils.Draws == 3, "protection/dawn hides all rings even while paused");
            controller.Update(true, true, settings, 0f, true); volume.Render();
            Check(CoreUtils.Draws == 6, "leaving protection restores rings");
            CustomPass oldPass = volume.customPasses[1];
            volume.Disable();
            controller.Tick(.1f, true);
            controller.Update(true, true, settings, 0f, true);
            Check(!oldPass.enabled, "disabled volume remains hidden");
            volume.isActiveAndEnabled = true;
            controller.Update(true, true, settings, 0f, true); volume.Render();
            Check(CoreUtils.Draws == 9 && volume.customPasses.Count == 2 && volume.customPasses[1] != oldPass, "cleanup must recreate one complete pass");
            CoreUtils.Destroy(Material.Created[Material.Created.Count - 1]);
            controller.Update(true, true, settings, 0f, true); volume.Render();
            Check(CoreUtils.Draws == 12 && volume.customPasses.Count == 2, "partial material loss must recover");
            edge.targetObject = new Transform();
            controller.Update(true, true, settings, 0f, true); volume.Render();
            Check(CoreUtils.Draws == 15, "target replacement must recover");
            oldPass = volume.customPasses[1];
            edge.sourceMaterial = new Material();
            controller.Update(true, true, settings, 0f, true); volume.Render();
            Check(CoreUtils.Draws == 18 && oldPass != volume.customPasses[1], "source replacement must recover");
            settings.RenderMode = BoundaryRenderMode.Single;
            controller.Update(true, false, settings, 0f, true);
            Check(volume.customPasses.Count == 1 && edge.enabled, "single mode restores native rendering");
            settings.RenderMode = BoundaryRenderMode.Layered;
            controller.Update(true, true, settings, 0f, true);
            controller.Update(false, false, settings, 0f, true);
            Check(volume.customPasses.Count == 1 && edge.enabled && edge.radius == 32f, "disable restores native values");
            controller.Update(true, true, settings, 0f, true);
            native.gameObject.activeInHierarchy = false;
            var replacement = new Awaken.TG.Graphics.DayNightSystem.WyrdNightCustomPassController();
            var replacementEdge = new Awaken.TG.Graphics.DayNightSystem.HeroWyrdNightEdge();
            replacement._customPassVolume.customPasses.Add(replacementEdge);
            Resources.Objects = new UnityEngine.Object[] { native, replacement };
            controller.Update(true, true, settings, 0f, true);
            int previousDraws = CoreUtils.Draws;
            replacement._customPassVolume.Render();
            Check(CoreUtils.Draws == previousDraws + 3 && volume.customPasses.Count == 1 && edge.enabled,
                "inactive old scene must restore and attach the active replacement");
            controller.Release();
            Check(replacementEdge.enabled && replacement._customPassVolume.customPasses.Count == 1, "replacement release");
            foreach (Material material in Material.Created) Check(material == null, "owned material leaked");
            Console.WriteLine("Boundary regressions passed: " + checks + " assertions.");
        }
    }
}
