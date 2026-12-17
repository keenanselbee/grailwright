using System;
using System.Collections.Generic;
using System.Reflection;

namespace EyesInTheDark
{
    // Only native boundaries are doubled. The runner compiles production rest
    // methods and the complete NightState/RestRisk policies beside this fixture.
    internal sealed class Setting<T>
    {
        internal T Value;
        internal Setting(T value) { Value = value; }
    }

    internal struct Vector3
    {
        internal float x;
        internal float sqrMagnitude { get { return x * x; } }
        public static Vector3 operator -(Vector3 left, Vector3 right)
        {
            return new Vector3 { x = left.x - right.x };
        }
    }

    internal sealed class GameObject { internal bool activeInHierarchy = true; }
    internal sealed class ARButton
    {
        private bool _internalHovering;
        internal bool Interactable;
        internal bool Selected;
        internal readonly GameObject gameObject = new GameObject();
        internal void PointTo(bool state) { _internalHovering = state; }
    }
    internal sealed class TMP_Text { internal string text; }
    internal sealed class FireplaceUI { internal bool UiVisible = true; }
    internal sealed class VFireplaceUI
    {
        private readonly TMP_Text descriptionLabel = new TMP_Text();
        internal readonly FireplaceUI Target = new FireplaceUI();
        internal bool DescriptionShown;
        internal int DescriptionCalls;
        private bool _isDescriptionShown;
        internal string Text { get { return descriptionLabel.text; } }
        private void ShowDescription(bool shown, string description)
        {
            DescriptionCalls++;
            if (!_isDescriptionShown)
            {
                _isDescriptionShown = shown;
                DescriptionShown = shown;
            }
            if (shown) descriptionLabel.text = description;
        }
        internal void ShowOtherAction(string description) { ShowDescription(true, description); }
    }
    internal sealed class Focus { internal object Focused; }
    internal static class RewiredHelper { internal static bool IsGamepad; }
    internal static class LocTerms { internal const string RestDescription = "Native rest description"; }
    internal static class Translation
    {
        internal static string Translate(this string term) { return term; }
    }
    internal sealed class HeroCombat { internal bool IsHeroInFight; }
    internal sealed class Hero
    {
        internal static Hero Current;
        internal bool HasBeenDiscarded;
        internal Vector3 Coords;
        internal readonly HeroCombat HeroCombat = new HeroCombat();
    }
    internal sealed class NpcAI
    {
        internal bool InCombat;
        internal bool InReturningToSpawn;
    }
    internal sealed class NpcElement
    {
        internal bool OnScene = true;
        internal bool Alive = true;
        internal Vector3 Coords;
        internal Hero Target;
        internal readonly NpcAI NpcAI = new NpcAI();
        internal bool IsOnSceneWithDomain(object domain) { return OnScene; }
        internal Hero GetCurrentTarget() { return Target; }
    }
    internal static class Domain
    {
        internal static object CurrentScene() { return null; }
    }
    internal sealed class HunterRuntime
    {
        internal bool IsInitializing;
        internal readonly List<NpcElement> Members = new List<NpcElement>();
        internal void CopyLiveMembers(List<NpcElement> destination)
        {
            destination.Clear();
            foreach (NpcElement npc in Members) if (npc.Alive) destination.Add(npc);
        }
    }
    internal sealed class WyrdnessService
    {
        internal bool Protected;
        internal bool IsInRepeller(Vector3 coords) { return Protected; }
    }
    internal sealed class Services
    {
        internal readonly WyrdnessService Wyrdness = new WyrdnessService();
        internal T TryGet<T>() where T : class { return Wyrdness as T; }
    }
    internal static class World
    {
        internal static Services Services;
        internal static Focus Focus;
        internal static GameRealTime Clock;
        internal static T Any<T>() where T : class
        {
            return typeof(T) == typeof(Focus) ? Focus as T : Clock as T;
        }
    }
    internal sealed class WeatherTime { internal float DayTime = 0.95f; }
    internal sealed class GameRealTime
    {
        internal bool HasBeenDiscarded;
        internal readonly WeatherTime WeatherTime = new WeatherTime();
    }
    internal sealed class RestPopupUI
    {
        internal bool HasBeenDiscarded;
        internal bool IsSafelyResting;
        internal float HourValueChange = 1f;
        internal bool Closed;
        internal void Close() { Closed = true; }
    }
    internal sealed class Log
    {
        internal void LogWarning(string message) { throw new Exception(message); }
    }
    internal sealed class RuntimeContext { internal NightObservation Observation; }

    internal partial class EyesInTheDarkPlugin
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly FieldInfo RestButtonHoverField = typeof(ARButton).GetField("_internalHovering", PrivateInstance);
        private static readonly FieldInfo FireplaceDescriptionField = typeof(VFireplaceUI).GetField("descriptionLabel", PrivateInstance);
        private static readonly MethodInfo FireplaceShowDescription = typeof(VFireplaceUI).GetMethod("ShowDescription", PrivateInstance);
        private readonly Setting<bool> _allowUnprotectedWyrdnightRest = new Setting<bool>(true);
        private readonly Setting<bool> _showWyrdnightRestAvailability = new Setting<bool>(true);
        private readonly HunterRuntime _hunterRuntime = new HunterRuntime();
        private readonly List<NpcElement> _restThreats = new List<NpcElement>();
        private readonly RestRiskTracker _restRisk = new RestRiskTracker(10);
        private readonly Log Logger = new Log();
        private RuntimeContext _context;
        private string _restAvailabilityReason;
        private string _ownedRestDescription;
        private bool _pendingRestHunt;
        private RestPopupUI _activeRestRiskPopup;
        private bool _hasActiveRestRiskWindow;
        private RestRiskWindow _activeRestRiskWindow;
        private bool _restRiskPreparedForUpcomingNight;
        private bool _restAtmosphereReconciliationPending;
        private bool _enabled = true;
        private bool IsFeatureEnabled() { return _enabled; }
        private RuntimeContext SampleContext() { return _context; }
        private void LogDiagnostic(string message) { }
        private static int _checks;

        private static EyesInTheDarkPlugin Fresh()
        {
            Hero.Current = new Hero();
            World.Services = new Services();
            World.Focus = new Focus();
            World.Clock = new GameRealTime();
            RewiredHelper.IsGamepad = false;
            return new EyesInTheDarkPlugin
            {
                _context = new RuntimeContext
                {
                    Observation = new NightObservation
                    {
                        HasPlayableHero = true, HeroAlive = true, SceneKnown = true,
                        SceneInitialized = true, HasWorldTime = true, HasHeroNightState = true,
                        IsOutdoor = true, AllowsWyrdNight = true, GameSaysNight = true,
                        HeroSaysNight = true
                    }
                }
            };
        }

        private static void Ensure(bool condition, string scenario)
        {
            if (!condition) throw new InvalidOperationException(scenario);
            _checks++;
        }

        private static void TestDangerAndRetry()
        {
            EyesInTheDarkPlugin plugin = Fresh();
            RestRiskWindow window;
            Ensure(RestRiskPolicy.TryCreateWindow(0.95f, 8f, out window), "Fixture overlaps Wyrdnight");
            plugin._restRisk.Evaluate(window, 100f, 100f, 100f, true, 1f);
            Ensure(plugin._restRisk.Disturbed, "Fixture models a prior interruption");
            Ensure(plugin.CanUseNativeRest(true), "Prior interruption alone does not disable retry");
            Ensure(plugin.TryBeginRest(new RestPopupUI()), "Prior interruption does not reject accepted rest");
            Ensure(plugin._hasActiveRestRiskWindow && plugin._activeRestRiskPopup != null,
                "Retry still prepares an interruption risk window");
            Ensure(plugin._restRiskPreparedForUpcomingNight && plugin._restAtmosphereReconciliationPending,
                "Accepted retry retains rest lifecycle reconciliation");
            Ensure(!plugin.CanUseNativeRest(false), "Native denial is never overridden");

            Hero.Current.HeroCombat.IsHeroInFight = true;
            Ensure(!plugin.CanUseNativeRest(true) && plugin._restAvailabilityReason == "Enemies nearby.",
                "Combat disables REST with its reason");
            RestPopupUI denied = new RestPopupUI();
            Ensure(!plugin.TryBeginRest(denied) && denied.Closed, "Combat final guard closes popup");
            World.Services.Wyrdness.Protected = true;
            Ensure(!plugin.CanUseNativeRest(true), "Active combat remains unsafe inside protection");
            Hero.Current.HeroCombat.IsHeroInFight = false;
            World.Services.Wyrdness.Protected = false;

            foreach (bool pending in new[] { true, false })
            {
                plugin._pendingRestHunt = pending;
                plugin._hunterRuntime.IsInitializing = !pending;
                Ensure(!plugin.CanUseNativeRest(true), "Pending/initializing hunt blocks exposed night");
                World.Services.Wyrdness.Protected = true;
                Ensure(plugin.CanUseNativeRest(true), "Pending/initializing hunt permits protection");
                Ensure(plugin.TryBeginRest(new RestPopupUI { IsSafelyResting = true }),
                    "Final guard permits protected rest during pending handoff");
                World.Services.Wyrdness.Protected = false;
                plugin._context.Observation.IsOutdoor = false;
                Ensure(plugin.CanUseNativeRest(true), "Pending/initializing hunt permits indoor rest");
                Ensure(plugin.TryBeginRest(new RestPopupUI()), "Final guard permits indoor rest");
                plugin._context.Observation.IsOutdoor = true;
                plugin._context.Observation.GameSaysNight = false;
                Ensure(plugin.CanUseNativeRest(true), "Pending/initializing hunt does not persist into daylight");
                plugin._context.Observation.GameSaysNight = true;
            }
            plugin._pendingRestHunt = false;
            plugin._hunterRuntime.IsInitializing = false;
            NpcElement hunter = new NpcElement { Coords = new Vector3 { x = 10f }, Target = Hero.Current };
            hunter.NpcAI.InCombat = true;
            plugin._hunterRuntime.Members.Add(hunter);
            Ensure(!plugin.CanUseNativeRest(true), "Nearby hunter targeting Hero blocks rest");
            hunter.Coords = new Vector3 { x = 100f };
            Ensure(plugin.CanUseNativeRest(true), "Distant owned hunter permits escape and retry");
            hunter.Coords = new Vector3 { x = 10f };
            hunter.NpcAI.InReturningToSpawn = true;
            Ensure(plugin.CanUseNativeRest(true), "Returning hunter does not retain a lock");
            hunter.NpcAI.InReturningToSpawn = false;
            hunter.NpcAI.InCombat = false;
            Ensure(plugin.CanUseNativeRest(true), "Unalerted owned actor does not block rest");
            hunter.NpcAI.InCombat = true;
            hunter.Target = null;
            Ensure(plugin.CanUseNativeRest(true), "Combat unrelated to Hero does not block rest");
            hunter.Target = Hero.Current;
            hunter.OnScene = false;
            Ensure(plugin.CanUseNativeRest(true), "Other-scene hunter does not block rest");
            hunter.OnScene = true;
            hunter.Alive = false;
            Ensure(plugin.CanUseNativeRest(true), "Defeated hunter permits retry");
        }

        private static void TestSettingsAndFinalGuard()
        {
            EyesInTheDarkPlugin plugin = Fresh();
            plugin._allowUnprotectedWyrdnightRest.Value = false;
            Ensure(!plugin.CanUseNativeRest(true)
                && plugin._restAvailabilityReason == "Unprotected rest is disabled during Wyrdnight.",
                "Cursed setting keeps exposed rest restriction and reason");
            World.Services.Wyrdness.Protected = true;
            Ensure(plugin.CanUseNativeRest(true), "Cursed setting permits protected rest");
            World.Services.Wyrdness.Protected = false;
            plugin._showWyrdnightRestAvailability.Value = false;
            Ensure(plugin.CanUseNativeRest(true) && plugin._restAvailabilityReason == null,
                "Presentation off preserves native button and clears injected reason");
            RestPopupUI denied = new RestPopupUI();
            Ensure(!plugin.TryBeginRest(denied) && denied.Closed,
                "Presentation off does not bypass Cursed final guard");
            plugin._allowUnprotectedWyrdnightRest.Value = true;
            Hero.Current.HeroCombat.IsHeroInFight = true;
            Ensure(plugin.CanUseNativeRest(true), "Presentation off preserves button in combat");
            Ensure(!plugin.TryBeginRest(new RestPopupUI()), "Presentation off preserves combat final guard");
            plugin._enabled = false;
            Ensure(plugin.CanUseNativeRest(true) && plugin.TryBeginRest(new RestPopupUI()),
                "Disabling mod returns control to native rest");
        }

        private static void TestDescriptions()
        {
            EyesInTheDarkPlugin plugin = Fresh();
            var view = new VFireplaceUI();
            var button = new ARButton { Interactable = false, Selected = false };
            plugin._restAvailabilityReason = "Enemies nearby.";
            button.PointTo(true);
            plugin.RefreshRestDescription(view, button);
            Ensure(view.DescriptionShown && view.Text == "Enemies nearby.",
                "Disabled mouse hover shows reason without Selected or normal hover event");
            button.Interactable = true;
            plugin.RefreshRestDescription(view, button);
            Ensure(view.DescriptionShown && view.Text == LocTerms.RestDescription,
                "Unblocking while hovered restores native REST description");

            button.Interactable = false;
            plugin.RefreshRestDescription(view, button);
            view.ShowOtherAction("Cook description");
            button.PointTo(false);
            int calls = view.DescriptionCalls;
            plugin.RefreshRestDescription(view, button);
            Ensure(view.DescriptionCalls == calls && view.Text == "Cook description" && view.DescriptionShown,
                "Leaving REST does not overwrite another action's description");
            button.PointTo(true);
            plugin.RefreshRestDescription(view, button);
            button.PointTo(false);
            plugin.RefreshRestDescription(view, button);
            Ensure(view.Text == string.Empty && plugin._ownedRestDescription == null,
                "Leaving owned reason clears native retained text and releases ownership");

            RewiredHelper.IsGamepad = true;
            World.Focus.Focused = button;
            Ensure(!button.Selected, "Controller fixture has no ARButton Selected state");
            plugin.RefreshRestDescription(view, button);
            Ensure(view.DescriptionShown && view.Text == "Enemies nearby.",
                "Controller focus shows disabled reason despite Selected being false");
            view.Target.UiVisible = false;
            plugin.RefreshRestDescription(view, button);
            Ensure(view.Text == string.Empty && plugin._ownedRestDescription == null,
                "Hidden fireplace cannot retain visible injected reason");
            view.Target.UiVisible = true;
            button.gameObject.activeInHierarchy = false;
            calls = view.DescriptionCalls;
            plugin.RefreshRestDescription(view, button);
            Ensure(view.DescriptionCalls == calls, "Inactive REST is not inspected");
            button.gameObject.activeInHierarchy = true;
            plugin.RefreshRestDescription(view, button);
            plugin._restAvailabilityReason = null;
            plugin.RefreshRestDescription(view, button);
            Ensure(view.Text == LocTerms.RestDescription,
                "Removing owned restriction restores normal description even under native denial");
            World.Focus.Focused = null;
            button.PointTo(true);
            calls = view.DescriptionCalls;
            plugin._restAvailabilityReason = "Enemies nearby.";
            plugin.RefreshRestDescription(view, button);
            Ensure(view.DescriptionCalls == calls, "Controller mode ignores stale mouse hover");
        }

        public static int Main()
        {
            try
            {
                TestDangerAndRetry();
                TestSettingsAndFinalGuard();
                TestDescriptions();
                Console.WriteLine("Rest availability: " + _checks + " behavioral checks passed.");
                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(exception);
                return 1;
            }
        }
    }
}
