using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.CompilerServices;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.WyrdStalker;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Memories;
using Awaken.TG.Main.Timing;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Utils;
using HarmonyLib;

namespace EyesInTheDark
{
    // These small fixtures model admission inputs and save ownership, not the
    // game's spawning implementation, actual serializer, placement, or rewards.
    internal static class WyrdknightReturnHarness
    {
        private static bool _enabled = true;
        private static bool _laneOpen = true;
        private static float _days = 3f;
        private static int _checks;
        private static readonly DateTime Start = new DateTime(2040, 1, 1);

        private static int Main()
        {
            try
            {
                WyrdknightReturnRuntime.Patch(new Harmony("eitd.wyrdknight.fixture"),
                    () => _enabled, () => _days, hero => _laneOpen, null);
                NativeAdmissionAndCooldown();
                SaveOwnershipAndRoundtrip();
                InvalidAndRewoundDates();
                DisabledAndLaneAdmission();
                ExactActorBusyState();
                CooldownBounds();
                SourceIntegration();
                ReleaseRestoresNativeBehavior();
                Console.WriteLine("Wyrdknight return fixture passed: " + _checks + " assertions with real Harmony patches.");
                Console.WriteLine("String-fact fixture roundtrip only; native game/save-load verification remains separate.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine(error);
                return 1;
            }
        }

        private static void Check(bool condition, string message)
        {
            _checks++;
            if (!condition) throw new InvalidOperationException(message);
        }

        private static HeroWyrdStalker Fresh(bool dead = false)
        {
            _enabled = true;
            _laneOpen = true;
            _days = 3f;
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            var hero = new Hero();
            Hero.Current = hero;
            hero.Night = new HeroWyrdNight();
            var stalker = new HeroWyrdStalker(hero) { WyrdStalkerDead = dead };
            hero.Night.Stalker = stalker;
            World.Memory = new GameplayMemory();
            World.Clock = new GameRealTime { WeatherTime = new WeatherTime { Date = Start } };
            return stalker;
        }

        private static ContextualFacts Facts
        {
            get { return World.Memory.Context(WyrdknightReturnRuntime.MemoryContext); }
        }

        private static string Stored
        {
            get { return Facts.Get<string>(WyrdknightReturnRuntime.DeathTimeKey, null); }
        }

        private static void Advance(TimeSpan elapsed)
        {
            World.Clock.WeatherTime.Date = World.Clock.WeatherTime.Date.Add(elapsed);
        }

        private static void NativeAdmissionAndCooldown()
        {
            HeroWyrdStalker stalker = Fresh();
            Check(stalker.Controller.Evaluate(), "First native encounter remains eligible.");
            Check(Stored == null, "Undefeated admission must not create a cooldown.");
            stalker.Controller.ProgressionAllows = false;
            Check(!stalker.Controller.Evaluate(), "Native soul progression rejection survives the patch.");
            stalker.Controller.ProgressionAllows = true;
            stalker.Controller.IsWyrdnight = false;
            Check(!stalker.Controller.Evaluate(), "Native night rejection survives the patch.");
            stalker.Controller.IsWyrdnight = true;
            stalker.Controller.NativeChanceAllows = false;
            Check(!stalker.Controller.Evaluate(), "Native random admission rejection survives the patch.");
            stalker.Controller.NativeChanceAllows = true;
            stalker.Defeat();
            string firstDeath = Stored;
            Check(firstDeath == Start.Ticks.ToString(CultureInfo.InvariantCulture), "Death records weather time as a string fact.");
            Check(stalker.WyrdStalkerDead && stalker.NativeSoulAwards == 1, "Native defeat state and progression still execute.");
            Check(!stalker.Controller.Evaluate(), "A newly defeated Wyrdknight cannot return immediately.");
            Advance(TimeSpan.FromHours(72) - TimeSpan.FromTicks(1));
            Check(!stalker.Controller.Evaluate(), "The last tick before 72 hours remains blocked.");
            Advance(TimeSpan.FromTicks(1));
            Check(stalker.Controller.Evaluate(), "Return becomes eligible at exactly 72 weather-clock hours.");
            Check(stalker.WyrdStalkerDead, "Repeat admission must preserve the native defeated flag.");
            Check(Stored == firstDeath, "Admission does not slide a valid cooldown forward.");
            stalker.Controller.ProgressionAllows = false;
            Check(!stalker.Controller.Evaluate(), "Repeat eligibility still cannot bypass native progression.");
            stalker.Controller.ProgressionAllows = true;
            stalker.Controller.IsWyrdnight = false;
            Check(!stalker.Controller.Evaluate(), "Elapsed cooldown does not bypass native night conditions.");
            stalker.Controller.IsWyrdnight = true;
            stalker.Defeat();
            Check(Stored != firstDeath && stalker.NativeSoulAwards == 2, "A subsequent native death restarts the saved timer.");
            Check(!stalker.Controller.Evaluate(), "Subsequent death requires another full wait.");
            Advance(TimeSpan.FromDays(3));
            Check(stalker.Controller.Evaluate(), "Another return is admitted after its own full wait.");
        }

        private static void SaveOwnershipAndRoundtrip()
        {
            HeroWyrdStalker first = Fresh(true);
            WyrdknightReturnRuntime.Observe(Hero.Current);
            string initial = Stored;
            Check(initial != null && !first.Controller.Evaluate(), "Existing defeated saves begin a full wait when observed.");
            Advance(TimeSpan.FromDays(1));
            WyrdknightReturnRuntime.Observe(Hero.Current);
            Check(Stored == initial, "Repeated observation preserves the first recorded defeat time.");
            GameplayMemory firstSave = World.Memory;
            byte[] serialized = firstSave.SerializeFixture();
            World.Memory = GameplayMemory.DeserializeFixture(serialized);
            Check(!ReferenceEquals(firstSave, World.Memory) && Stored == initial, "String facts survive a fresh fixture serialization roundtrip.");
            Advance(TimeSpan.FromDays(2));
            Check(first.Controller.Evaluate(), "Reloaded fixture facts retain elapsed cooldown eligibility.");

            GameplayMemory loadedFirst = World.Memory;
            World.Memory = new GameplayMemory();
            Check(!first.Controller.Evaluate(), "Switching save facts with the same hero cannot reuse another save's cooldown.");
            string secondStart = Stored;
            Check(secondStart != initial, "The newly selected save has its own start time.");
            World.Memory = loadedFirst;
            Check(first.Controller.Evaluate() && Stored == initial, "Switching back restores only that save's elapsed cooldown.");

            Hero staleHero = Hero.Current;
            HeroWyrdStalker current = Fresh(true);
            WyrdknightReturnRuntime.Observe(staleHero);
            Check(Stored == null, "Stale hero observation cannot initialize the current save.");
            Check(!first.Controller.Evaluate() && Stored == null, "Stale native controller cannot write current save facts.");
            first.Defeat();
            Check(Stored == null, "A stale hero's death cannot reset the current save.");
            WyrdknightReturnRuntime.Observe(Hero.Current);
            Check(Stored != null && !current.Controller.Evaluate(), "The current hero can initialize its own save.");
            Check(World.Memory.NonStringAccesses == 0, "Runtime persistence uses supported string facts exclusively.");
        }

        private static void InvalidAndRewoundDates()
        {
            foreach (string stored in new[] { null, "", "not-a-date", "-1", "9223372036854775808", "1.5", Start.AddDays(10).Ticks.ToString(CultureInfo.InvariantCulture) })
            {
                HeroWyrdStalker stalker = Fresh(true);
                if (stored != null) Facts.Set(WyrdknightReturnRuntime.DeathTimeKey, stored);
                Check(!stalker.Controller.Evaluate(), "Missing, malformed, negative, overflow, fractional, or future dates require a full wait: " + stored);
                Check(Stored == Start.Ticks.ToString(CultureInfo.InvariantCulture), "Invalid persisted date resets conservatively to now.");
                Advance(TimeSpan.FromDays(3));
                Check(stalker.Controller.Evaluate(), "Conservative reset eventually allows a native return.");
            }
            HeroWyrdStalker rewound = Fresh();
            rewound.Defeat();
            World.Clock.WeatherTime.Date = Start.AddDays(-1);
            Check(!rewound.Controller.Evaluate(), "A rewound weather clock cannot grant an early return.");
            Check(Stored == Start.AddDays(-1).Ticks.ToString(CultureInfo.InvariantCulture), "Rewound clock restarts a full wait in that save.");
            Fresh(true);
            World.Clock = null;
            WyrdknightReturnRuntime.Observe(Hero.Current);
            Check(Stored == null, "Missing clock does not fabricate a defeat date.");
            Check(!Hero.Current.Night.Stalker.Controller.Evaluate(), "Missing clock withholds repeat admission.");
            Fresh(true);
            World.Memory = null;
            Check(!Hero.Current.Night.Stalker.Controller.Evaluate(), "Missing save memory withholds repeat admission.");
        }

        private static void DisabledAndLaneAdmission()
        {
            HeroWyrdStalker stalker = Fresh();
            _enabled = false;
            _laneOpen = false;
            Check(stalker.Controller.Evaluate(), "Disabled feature retains native undefeated admission even with a denied Eyes lane.");
            WyrdknightReturnRuntime.Observe(Hero.Current);
            Check(Stored == null && Facts.Writes == 0, "Disabled observation and undefeated admission write no facts.");
            stalker.Defeat();
            string disabledDeath = Stored;
            WyrdknightReturnRuntime.Observe(Hero.Current);
            Check(disabledDeath == Start.Ticks.ToString(CultureInfo.InvariantCulture) && Facts.Writes == 1, "Disabled native death records cooldown bookkeeping without enabling returns.");
            Advance(TimeSpan.FromDays(40));
            Check(!stalker.Controller.Evaluate(), "Disabled feature preserves native permanent defeat rejection.");
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "Disabled feature does not claim the Eyes encounter lane.");
            stalker.Defeat();
            string latestDisabledDeath = Stored;
            Check(latestDisabledDeath != disabledDeath, "Fresh native death while disabled replaces an expired earlier timestamp.");
            _enabled = true;
            Check(!stalker.Controller.Evaluate() && Stored == latestDisabledDeath, "Lane prefix rejection preserves the recorded cooldown.");
            _laneOpen = true;
            Check(!stalker.Controller.Evaluate() && Stored == latestDisabledDeath, "Reenabling after a disabled native death cannot immediately repeat.");
            Advance(TimeSpan.FromDays(3));
            _laneOpen = false;
            Check(!stalker.Controller.Evaluate(), "Eyes lane denial blocks an otherwise eligible repeat.");
            _laneOpen = true;
            Check(stalker.Controller.Evaluate(), "Native admission can proceed when the Eyes lane opens.");
            stalker = Fresh(true);
            _laneOpen = false;
            Check(!stalker.Controller.Evaluate() && Stored == null, "Lane prefix rejection runs before missing-save cooldown initialization.");
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            stalker.Defeat();
            Check(Stored == null, "A borrowed hero's death cannot write playthrough cooldown bookkeeping.");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
        }

        private static void ExactActorBusyState()
        {
            HeroWyrdStalker stalker = Fresh();
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "Absent native actor leaves the lane free.");
            var actor = new Location { Npc = new NpcElement { IsAlive = true } };
            stalker.Controller.Spawned = true;
            stalker.Controller.WyrdStalker = new WeakModelRef<Location>(actor);
            Check(WyrdknightReturnRuntime.IsBusy(Hero.Current), "A living exact native actor owns the lane.");
            stalker.SoulsPickedUpCount = 2;
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "A pre-progression native watcher cannot own the active encounter lane.");
            stalker.SoulsPickedUpCount = 3;
            actor.Npc.IsAlive = false;
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "A dead exact native actor releases the lane.");
            actor.Npc.HasBeenDiscarded = true;
            actor.Corpse = new NpcDummy();
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "A discarded NPC replaced by its native corpse releases the lane.");
            actor.Npc = null;
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "A removed NPC with a surviving native corpse releases the lane.");
            actor.Corpse = null;
            Check(WyrdknightReturnRuntime.IsBusy(Hero.Current), "An initializing native location with neither NPC nor corpse remains conservatively busy.");
            actor.HasBeenDiscarded = true;
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "A discarded native actor releases the lane.");
            actor.HasBeenDiscarded = false;
            stalker.Controller.Spawned = false;
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "An unspawned controller does not claim a stale actor.");
            stalker.Controller.Spawned = true;
            stalker.Controller.WyrdStalker = new WeakModelRef<Location>(null);
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "A missing weak-reference target releases the lane.");
            Check(!WyrdknightReturnRuntime.IsBusy(new Hero()), "Another hero without the native stalker cannot adopt this actor.");
            Check(!WyrdknightReturnRuntime.IsBusy(null), "No hero leaves the lane free.");
            stalker.UsePassiveActor(actor);
            Check(!WyrdknightReturnRuntime.IsBusy(Hero.Current), "A passive native watcher does not own the active encounter lane.");
        }

        private static void CooldownBounds()
        {
            foreach (float days in new[] { 0f, 0.99f, 30.01f, float.NaN, float.PositiveInfinity, float.NegativeInfinity })
                Check(!WyrdknightReturnRuntime.CooldownElapsed(0, TimeSpan.FromDays(100).Ticks, days), "Invalid cooldown bounds cannot grant admission: " + days);
            Check(WyrdknightReturnRuntime.CooldownElapsed(0, TimeSpan.FromDays(1).Ticks, 1f), "Minimum one-day cooldown is supported.");
            Check(WyrdknightReturnRuntime.CooldownElapsed(0, TimeSpan.FromDays(30).Ticks, 30f), "Maximum thirty-day cooldown is supported.");
            Check(!WyrdknightReturnRuntime.CooldownElapsed(10, 9, 1f), "Negative elapsed time cannot satisfy cooldown.");
            HeroWyrdStalker stalker = Fresh();
            stalker.Defeat();
            _days = 1f;
            Advance(TimeSpan.FromDays(1));
            Check(stalker.Controller.Evaluate(), "Configured minimum reaches actual patched native admission.");
            _days = 30f;
            Check(!stalker.Controller.Evaluate(), "Configured maximum extends actual patched native admission.");
        }

        private static string Block(string source, string marker)
        {
            int start = source.IndexOf(marker, StringComparison.Ordinal);
            Check(start >= 0, "Source integration marker exists: " + marker);
            int opening = source.IndexOf('{', start);
            int depth = 0;
            for (int i = opening; i >= 0 && i < source.Length; i++)
            {
                if (source[i] == '{') depth++;
                if (source[i] == '}' && --depth == 0) return source.Substring(opening, i - opening + 1);
            }
            throw new InvalidOperationException("Unclosed source integration block: " + marker);
        }

        private static void SourceIntegration()
        {
            string repo = Environment.GetEnvironmentVariable("EITD_HARNESS_REPO");
            string root = File.ReadAllText(Path.Combine(repo, "mods/EyesInTheDark/src/EyesInTheDark.cs"));
            string integration = File.ReadAllText(Path.Combine(repo, "mods/EyesInTheDark/src/WyrdknightReturn.cs"));
            Check(root.Contains("BindWyrdknightConfig();"), "Root config binding includes Wyrdknight settings.");
            Check(root.Contains("PatchWyrdknightReturn();"), "Root startup installs native return hooks.");
            Check(root.Contains("ObserveWyrdknight(nextContext);"), "Runtime polling observes loaded defeated saves.");
            Check(root.Contains("WyrdknightReturnRuntime.Release();"), "Root teardown releases runtime delegates.");
            Check(Block(root, "private bool CanAdmitEncounter(").Contains("IsWyrdknightEncounterBusy()"), "Shared encounter admission respects native Wyrdknight ownership.");
            Check(Block(root, "HuntFrame frame = new HuntFrame").Contains("IsWyrdknightEncounterBusy()"), "Hunt director frame respects native Wyrdknight ownership.");
            Check(Block(root, "if (_pendingRestHunt && !transient)").Contains("IsWyrdknightEncounterBusy()"), "Pending rest hunt respects native Wyrdknight ownership.");
            Check(integration.Contains("new AcceptableValueRange<float>(1f, 30f)"), "Player config bounds cooldown to one through thirty days.");
            string admission = Block(integration, "private bool CanAdmitWyrdknight(");
            foreach (string gate in new[] { "CanAdmitEncounter(context)", "_pendingRestHunt", "_hunterRuntime.IsInitializing", "_hunterRuntime.IsActive", "_stalkerRuntime.IsBusy", "_departures.IsBusy", "IsHeroInFight", "DirectorState.Roaming" })
                Check(admission.Contains(gate), "Native admission integrates the existing lane/safety gate: " + gate);
        }

        private static void ReleaseRestoresNativeBehavior()
        {
            HeroWyrdStalker stalker = Fresh(true);
            WyrdknightReturnRuntime.Observe(Hero.Current);
            Advance(TimeSpan.FromDays(3));
            Check(stalker.Controller.Evaluate(), "Pre-release runtime is active.");
            int writes = Facts.Writes;
            WyrdknightReturnRuntime.Release();
            Check(!stalker.Controller.Evaluate(), "Release leaves patched admission with native defeated behavior.");
            stalker.Defeat();
            WyrdknightReturnRuntime.Observe(Hero.Current);
            Check(Facts.Writes == writes, "Released hooks cannot write facts.");
            stalker.WyrdStalkerDead = false;
            _laneOpen = false;
            Check(stalker.Controller.Evaluate(), "Released prefix preserves native undefeated admission.");
        }
    }
}

namespace BepInEx.Logging
{
    public sealed class ManualLogSource
    {
        public void LogInfo(object value) { }
        public void LogWarning(object value) { }
    }
}

namespace Grailwright.Shared
{
    internal static class BorrowedHeroContext { internal static bool IsActive; }
}

namespace Awaken.TG.MVC
{
    public static class World
    {
        public static GameRealTime Clock;
        public static GameplayMemory Memory;
        public static readonly ServiceRegistry Services = new ServiceRegistry();
        public static T Any<T>() where T : class { return Clock as T; }
    }

    public sealed class ServiceRegistry
    {
        public T Get<T>() where T : class { return World.Memory as T; }
    }
}

namespace Awaken.TG.MVC.Utils
{
    public struct WeakModelRef<T> where T : class
    {
        private readonly T _value;
        public WeakModelRef(T value) { _value = value; }
        public bool TryGet(out T value) { value = _value; return value != null; }
    }
}

namespace Awaken.TG.Main.Memories
{
    public sealed class ContextualFacts
    {
        internal readonly Dictionary<string, string> Values = new Dictionary<string, string>();
        private readonly GameplayMemory _memory;
        public int Writes;
        internal ContextualFacts(GameplayMemory memory) { _memory = memory; }
        public T Get<T>(string key, T fallback)
        {
            if (typeof(T) != typeof(string)) { _memory.NonStringAccesses++; throw new NotSupportedException("Fixture facts only support strings."); }
            string value;
            return Values.TryGetValue(key, out value) ? (T)(object)value : fallback;
        }
        public void Set<T>(string key, T value)
        {
            if (typeof(T) != typeof(string)) { _memory.NonStringAccesses++; throw new NotSupportedException("Fixture facts only support strings."); }
            Values[key] = (string)(object)value;
            Writes++;
        }
    }

    public sealed class GameplayMemory
    {
        private readonly Dictionary<string, ContextualFacts> _contexts = new Dictionary<string, ContextualFacts>();
        public int NonStringAccesses;
        public ContextualFacts Context(string key)
        {
            ContextualFacts facts;
            if (!_contexts.TryGetValue(key, out facts)) _contexts.Add(key, facts = new ContextualFacts(this));
            return facts;
        }
        public byte[] SerializeFixture()
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(_contexts.Count);
                foreach (var context in _contexts)
                {
                    writer.Write(context.Key);
                    writer.Write(context.Value.Values.Count);
                    foreach (var fact in context.Value.Values) { writer.Write(fact.Key); writer.Write(fact.Value); }
                }
                writer.Flush();
                return stream.ToArray();
            }
        }
        public static GameplayMemory DeserializeFixture(byte[] serialized)
        {
            var memory = new GameplayMemory();
            using (var stream = new MemoryStream(serialized))
            using (var reader = new BinaryReader(stream))
            {
                int contexts = reader.ReadInt32();
                for (int i = 0; i < contexts; i++)
                {
                    ContextualFacts facts = memory.Context(reader.ReadString());
                    int count = reader.ReadInt32();
                    for (int j = 0; j < count; j++) facts.Set(reader.ReadString(), reader.ReadString());
                }
            }
            return memory;
        }
    }
}

namespace Awaken.TG.Main.Timing
{
    public sealed class WeatherTime { public DateTime Date; }
    public sealed class GameRealTime { public bool HasBeenDiscarded; public WeatherTime WeatherTime; }
}

namespace Awaken.TG.Main.Fights.NPCs
{
    public sealed class NpcElement { public bool IsAlive; public bool HasBeenDiscarded; }
    public sealed class NpcDummy { }
}

namespace Awaken.TG.Main.Locations
{
    public sealed class Location
    {
        public bool HasBeenDiscarded;
        public NpcElement Npc;
        public NpcDummy Corpse;
        public T TryGetElement<T>() where T : class
        {
            if (typeof(T) == typeof(NpcElement))
                return Npc != null && !Npc.HasBeenDiscarded ? Npc as T : null;
            return Corpse as T;
        }
    }
}

namespace Awaken.TG.Main.Heroes
{
    public sealed class Hero
    {
        public static Hero Current;
        public bool HasBeenDiscarded;
        public HeroWyrdNight Night;
        public T TryGetElement<T>() where T : class { return Night as T; }
    }
}

namespace Awaken.TG.Main.Heroes.WyrdStalker
{
    public sealed class HeroWyrdNight
    {
        public HeroWyrdStalker Stalker;
        public T TryGetElement<T>() where T : class { return Stalker as T; }
    }

    public sealed class HeroWyrdStalker
    {
        private WyrdStalkerControllerBase _controllerBase;
        public Hero Hero { get; private set; }
        public bool WyrdStalkerDead { [MethodImpl(MethodImplOptions.NoInlining)] get; set; }
        public int NativeSoulAwards;
        public int SoulsPickedUpCount = 3;
        public HeroWyrdStalker(Hero hero)
        {
            Hero = hero;
            _controllerBase = new ActiveWyrdStalkerControllerBase(this);
        }
        public ActiveWyrdStalkerControllerBase Controller { get { return (ActiveWyrdStalkerControllerBase)_controllerBase; } }
        public void UsePassiveActor(Location actor)
        {
            _controllerBase = new PassiveWyrdStalkerController(this)
            {
                Spawned = true,
                WyrdStalker = new WeakModelRef<Location>(actor)
            };
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public void Defeat() { OnWyrdStalkerDeath(); }
        [MethodImpl(MethodImplOptions.NoInlining)]
        private void OnWyrdStalkerDeath() { WyrdStalkerDead = true; NativeSoulAwards++; }
    }

    public abstract class WyrdStalkerControllerBase
    {
        public HeroWyrdStalker Element { get; private set; }
        public bool Spawned { get; set; }
        public WeakModelRef<Location> WyrdStalker { get; set; }
        protected WyrdStalkerControllerBase(HeroWyrdStalker element) { Element = element; }
    }

    public class ActiveWyrdStalkerControllerBase : WyrdStalkerControllerBase
    {
        public bool ProgressionAllows = true;
        public bool IsWyrdnight = true;
        public bool NativeChanceAllows = true;
        public ActiveWyrdStalkerControllerBase(HeroWyrdStalker element) : base(element) { }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public bool Evaluate() { return ShouldSpawn(); }
        [MethodImpl(MethodImplOptions.NoInlining)]
        protected bool ShouldSpawn()
        {
            return !Element.WyrdStalkerDead && ProgressionAllows && IsWyrdnight && NativeChanceAllows;
        }
    }

    public sealed class PassiveWyrdStalkerController : WyrdStalkerControllerBase
    {
        public PassiveWyrdStalkerController(HeroWyrdStalker element) : base(element) { }
    }
}
