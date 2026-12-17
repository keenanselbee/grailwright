using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Awaken.TG.MVC;
using Awaken.TG.MVC.Domains;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.Fights.Duels;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Locations;
using Awaken.TG.Main.Saving.Models;
using Awaken.TG.Main.Scenes;
using Awaken.TG.Main.Stories;
using Awaken.TG.Main.Stories.Execution;
using Awaken.TG.Main.Stories.Steps;
using Awaken.TG.Main.UI.TitleScreen.Loading;
using UnityEngine;

// Compile the complete production coordinator against these narrow native-shaped
// doubles. Snapshot serialization and sidecar internals have separate fixtures;
// this suite exercises the coordinator's real admission and lifecycle decisions.
namespace EncounterHostHarness
{
    public static class Program
    {
        internal static readonly List<string> Calls = new List<string>();
        private static readonly string[] Afterimages = {
            "6ea5e0598a3f5284a8794fbc3d788007", "7f31ff0d05959da46b16966cb35da0c1",
            "65829c1eee1f53d4ba5e6a6bb171abc5"
        };
        private static readonly string[] Duels = {
            "1ac5acf7255a1874f8fd6d6557ce5069", "567ab057b9229ce429bcaab7caa19b3e"
        };
        private const string ArchiveGuid = "fb416a5607561c543837a4bbffbbd147";
        private static int _assertions;

        public static int Main()
        {
            int failures = 0;
            try
            {
                foreach (Action scenario in new Action[] {
                    AdmissionIsExact, CapturePrecedesDetachAndRemoval,
                    AfterimageWaitsForTheCompletedReturn, HeroDeathAndReplacementAreDistinct,
                    OnlyTheObservedDuelCanReturn, AsyncInitializationRetainsSaveBlocking,
                    PartialRestoreFailsClosedWithoutRetry, CaptureFailureDoesNotRunNativeCleanup })
                {
                    try { scenario(); }
                    catch (Exception exception)
                    {
                        failures++;
                        Console.Error.WriteLine(scenario.Method.Name + ": " + exception);
                    }
                }
                Console.WriteLine("Encounter coordinator: " + _assertions + " assertions, " + failures + " failed scenarios.");
                return failures == 0 ? 0 : 1;
            }
            finally { SoulAndService.EncounterHostRuntime.Shutdown(); }
        }

        internal static object Hook(string name, params object[] args)
        {
            MethodInfo method = typeof(SoulAndService.EncounterHostRuntime).GetMethod(
                name, BindingFlags.Static | BindingFlags.NonPublic);
            if (method == null) throw new Exception("Missing production hook: " + name);
            try { return method.Invoke(null, args); }
            catch (TargetInvocationException exception) { throw exception.InnerException; }
        }

        private static object Host
        {
            get { return typeof(SoulAndService.EncounterHostRuntime).GetField("_host",
                BindingFlags.Static | BindingFlags.NonPublic).GetValue(null); }
        }

        private static bool HostFlag(string name)
        {
            return Host != null && (bool)Host.GetType().GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(Host);
        }

        private static void Assert(bool condition, string scenario)
        {
            _assertions++;
            if (!condition) throw new Exception("Encounter regression: " + scenario);
        }

        private static Hero Reset()
        {
            SoulAndService.EncounterHostRuntime.Shutdown();
            World.Models.Clear();
            World.PortalListeners.Clear();
            Calls.Clear();
            SoulAndService.EncounterHostStash.Reset();
            SoulAndService.SoulSalvageRuntime.Reset();
            SoulAndService.SummonerPersistenceRuntime.Reset();
            SoulAndService.SummonerRuntime.Roots.Clear();
            SoulAndService.SoulAndServicePlugin.Instance = new SoulAndService.SoulAndServicePlugin();
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            Time.frameCount = 0;
            Time.unscaledTime = 0;
            World.Services = new ServiceRegistry();
            World.Services.Scene.ActiveSceneRef = Awaken.TG.Assets.SceneReference.ByGuid(ArchiveGuid);
            Hero.Current = World.Add(new Hero { ID = "owner", Coords = new Vector3(4, 0, 6) });
            return Hero.Current;
        }

        internal static NpcHeroSummon Servant(Hero hero, string id, bool raised = true)
        {
            Location location = World.Add(new Location { ID = id + "/location", MarkedNotSaved = raised });
            NpcElement npc = World.Add(new NpcElement { ID = id + "/npc", ParentModel = location });
            NpcHeroSummon summon = World.Add(new NpcHeroSummon { ID = id, Owner = hero, ParentModel = npc });
            npc.Summon = summon;
            location.Npc = npc;
            SoulAndService.SoulSalvageRuntime.Live[id] = summon;
            if (raised) SoulAndService.SoulSalvageRuntime.Raised.Add(id);
            return summon;
        }

        private static NpcAISummon Child(NpcHeroSummon parent, string id)
        {
            Location location = World.Add(new Location { ID = id + "/location", MarkedNotSaved = true });
            NpcElement npc = World.Add(new NpcElement { ID = id + "/npc", ParentModel = location });
            NpcAISummon child = World.Add(new NpcAISummon { ID = id, ParentModel = npc });
            npc.Child = child;
            location.Npc = npc;
            SoulAndService.SummonerRuntime.Roots[npc.ID] = parent;
            return child;
        }

        private static Story StoryFor(Hero hero, string guid)
        {
            return new Story { Hero = hero, Guid = guid };
        }

        private static bool Swap(Story story)
        {
            object[] args = { story, null };
            return (bool)Hook("BeforeSwap", args);
        }

        private static bool Duel(Story story, bool discards = true)
        {
            object[] args = { new SDuelCreate { discardHeroSummons = discards }, story, null };
            return (bool)Hook("BeforeDuel", args);
        }

        private static SaveBlocker Blocker()
        {
            return World.Any<SaveBlocker>();
        }

        private static void Tick(int frames = 3)
        {
            Time.frameCount += frames;
            Time.unscaledTime += frames / 60.0f;
            SoulAndService.EncounterHostRuntime.Update();
        }

        private static void ReturnFromAfterimage(Story story, StepResult step)
        {
            Hook("AfterRestoreStep", story, step);
            Hook("OnPortalArrival", new Portal());
        }

        private static DuelController EndObservedDuel(Story story)
        {
            DuelController duel = World.Add(new DuelController { ID = "observed-duel" });
            Hook("AfterDuel", story);
            duel.EndDuel();
            Hook("AfterDuelEnded", duel);
            return duel;
        }

        private static void AdmissionIsExact()
        {
            foreach (string guid in Afterimages)
            {
                Hero hero = Reset();
                Servant(hero, "servant");
                Assert(Swap(StoryFor(hero, guid)), "reviewed Afterimage permits native encounter step");
                Assert(Host != null && SoulAndService.EncounterHostStash.Captures == 1,
                    "each exact Afterimage suspends its host");
            }
            foreach (string guid in Duels)
            {
                Hero hero = Reset();
                Servant(hero, "servant");
                Assert(Duel(StoryFor(hero, guid)), "reviewed Cairn step remains executable");
                Assert(Host != null && SoulAndService.EncounterHostStash.Captures == 1,
                    "each exact Cairn duel suspends its host");
            }
            foreach (string guid in Afterimages.Concat(Duels).Select(id => "0" + id.Substring(1))
                .Concat(new[] { "unrelated-story", "" }))
            {
                Hero hero = Reset();
                NpcHeroSummon servant = Servant(hero, "unrelated");
                Assert(Swap(StoryFor(hero, guid)) && Duel(StoryFor(hero, guid)),
                    "unreviewed stories retain native execution");
                Assert(Host == null && ReferenceEquals(World.ByID(servant.ID), servant)
                    && Blocker() == null && SoulAndService.EncounterHostStash.Captures == 0,
                    "unreviewed stories do not alter host or saving");
            }
            Hero owner = Reset();
            Servant(owner, "servant");
            Assert(Duel(StoryFor(owner, Duels[0]), false) && Host == null,
                "duel without summon cleanup needs no preservation");
            Assert(Swap(null) && Duel(null) && Host == null, "missing stories remain untouched");
            SoulAndService.SoulAndServicePlugin.Instance.IsEnabled = false;
            Assert(Swap(StoryFor(owner, Afterimages[0])) && Host == null, "disabled feature stays native");
            Reset();
            Assert(Swap(StoryFor(Hero.Current, Afterimages[0])) && Host == null,
                "empty host creates no blocker");
            owner = Reset();
            Servant(owner, "servant");
            World.Add(new CachedHeroData());
            Assert(Swap(StoryFor(owner, Afterimages[0])) && Host == null,
                "already cached borrowed hero cannot suspend again");
            owner = Reset();
            Servant(owner, "servant");
            World.Add(new DuelController());
            Assert(Duel(StoryFor(owner, Duels[0])) && Host == null,
                "existing duel cannot capture another host");
        }

        private static void CapturePrecedesDetachAndRemoval()
        {
            Hero hero = Reset();
            NpcHeroSummon root = Servant(hero, "root");
            NpcHeroSummon ordinary = Servant(hero, "ordinary", false);
            NpcAISummon child = Child(root, "child");
            NpcHeroSummon foreign = Servant(new Hero { ID = "other-owner" }, "foreign");
            NpcHeroPetAlly pet = World.Add(new NpcHeroPetAlly { ID = "pet", Owner = hero,
                ParentModel = new NpcElement { ID = "pet/npc", ParentModel = new Location { ID = "pet/location" } } });
            Assert(Swap(StoryFor(hero, Afterimages[0])), "captured host allows the reviewed encounter");
            Assert(SoulAndService.EncounterHostStash.Last.OriginalLocations.Count == 3,
                "snapshot includes roots and their dependent child once");
            Assert(World.ByID(root.ID) == null && World.ByID(ordinary.ID) == null
                && World.ByID(child.ID) == null, "captured originals leave native world");
            Assert(ReferenceEquals(World.ByID(foreign.ID), foreign) && ReferenceEquals(World.ByID(pet.ID), pet),
                "foreign servant and native pet remain untouched");
            Assert(Calls.IndexOf("snapshot") > Calls.IndexOf("capture:ordinary")
                && Calls.IndexOf("block") > Calls.IndexOf("snapshot")
                && Calls.IndexOf("detach:root") > Calls.IndexOf("block")
                && Calls.IndexOf("remove-originals") > Calls.IndexOf("detach:ordinary"),
                "complete capture and blocker precede detach and native removal");
            object existing = Host;
            Assert(Swap(StoryFor(hero, Afterimages[1])) && Duel(StoryFor(hero, Duels[0]))
                && ReferenceEquals(Host, existing) && SoulAndService.EncounterHostStash.Captures == 1,
                "nested reviewed encounters cannot overwrite the retained transaction");
        }

        private static void AfterimageWaitsForTheCompletedReturn()
        {
            Hero hero = Reset();
            Servant(hero, "root");
            Story story = StoryFor(hero, Afterimages[0]);
            Swap(story);
            StepResult step = new StepResult();
            Hook("AfterRestoreStep", StoryFor(hero, "unrelated"), new StepResult { IsDone = true });
            Hook("OnPortalArrival", new Portal());
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "unrelated restore step cannot return the host");
            World.Services.Scene.ActiveSceneRef = Awaken.TG.Assets.SceneReference.ByGuid("other-scene");
            ReturnFromAfterimage(story, step);
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "arrival outside Archive cannot restore");
            World.Services.Scene.ActiveSceneRef = Awaken.TG.Assets.SceneReference.ByGuid(ArchiveGuid);
            Hook("OnPortalArrival", new Portal());
            Tick(1);
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "portal arrival needs settling frames");
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0 && Blocker() != null,
                "return StepResult must actually finish");
            step.IsDone = true;
            World.Services.Scene.ActiveSceneRef = Awaken.TG.Assets.SceneReference.ByGuid("scene-changed-after-arrival");
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0,
                "a previously observed Archive arrival cannot restore into a later scene");
            World.Services.Scene.ActiveSceneRef = Awaken.TG.Assets.SceneReference.ByGuid(ArchiveGuid);
            LoadingScreenUI loading = World.Add(new LoadingScreenUI());
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "finished step still waits for loading");
            loading.Discard();
            CachedHeroData cached = World.Add(new CachedHeroData());
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "native cached hero must be restored first");
            cached.Discard();
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "borrowed-hero context must finish");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 1 && Blocker() != null,
                "all return gates allow one restoration while async init retains blocker");
        }

        private static void HeroDeathAndReplacementAreDistinct()
        {
            Hero hero = Reset();
            Servant(hero, "root");
            Story story = StoryFor(hero, Afterimages[0]);
            Swap(story);
            SaveBlocker blocker = Blocker();
            CachedHeroData cached = World.Add(new CachedHeroData());
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            Tick();
            Assert(Host != null && !blocker.HasBeenDiscarded && SoulAndService.EncounterHostStash.Restores == 0,
                "native borrowed state on the same hero retains the original host transaction");
            hero.IsAlive = false;
            Tick();
            Assert(Host != null && !blocker.HasBeenDiscarded,
                "same-instance borrowed hero death retains captured service");
            hero.IsAlive = true;
            cached.Discard();
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            ReturnFromAfterimage(story, new StepResult { IsDone = true });
            hero.IsAlive = false;
            Tick();
            Assert(Host != null && !blocker.HasBeenDiscarded && SoulAndService.EncounterHostStash.Restores == 0,
                "death on the same hero keeps recovery and save protection");
            hero.IsAlive = true;
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 1,
                "same-hero recovery can continue when that hero becomes alive");

            hero = Reset();
            Servant(hero, "root");
            story = StoryFor(hero, Afterimages[0]);
            Swap(story);
            blocker = Blocker();
            ReturnFromAfterimage(story, new StepResult { IsDone = true });
            World.Add(new CachedHeroData());
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            Hero.Current = new Hero { ID = "replacement-save-hero" };
            Tick();
            Assert(Host == null && blocker.HasBeenDiscarded && SoulAndService.EncounterHostStash.Restores == 0,
                "a replacement hero cannot inherit the previous world's host even with stale borrowed cache");

            hero = Reset();
            Servant(hero, "root");
            Swap(StoryFor(hero, Afterimages[0]));
            blocker = Blocker();
            Hook("BeforeDomainDrop", Domain.Interface);
            Assert(Host != null && !blocker.HasBeenDiscarded, "unrelated domain drop retains host");
            Hook("BeforeDomainDrop", Domain.Root);
            Assert(Host == null && blocker.HasBeenDiscarded, "gameplay ancestor drop clears old transaction");
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "dropped gameplay never respawns held servants");
        }

        private static void OnlyTheObservedDuelCanReturn()
        {
            Hero hero = Reset();
            Servant(hero, "root");
            Story story = StoryFor(hero, Duels[0]);
            Duel(story);
            DuelController observed = World.Add(new DuelController { ID = "observed" });
            Hook("AfterDuel", story);
            DuelController other = World.Add(new DuelController { ID = "unrelated" });
            other.EndDuel();
            Hook("AfterDuelEnded", other);
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "other duel cannot release the held host");
            Hook("AfterDuelEnded", observed);
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "observed duel must actually finish");
            observed.EndDuel();
            Hook("AfterDuelEnded", observed);
            Tick(1);
            Assert(SoulAndService.EncounterHostStash.Restores == 0, "duel completion also waits settling frames");
            World.Services.Scene.ActiveSceneRef = Awaken.TG.Assets.SceneReference.ByGuid("wrong-duel-return-scene");
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 0,
                "observed duel return must restore into the original scene");
            World.Services.Scene.ActiveSceneRef = Awaken.TG.Assets.SceneReference.ByGuid(ArchiveGuid);
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 1, "actual observed EndDuel permits restoration");
        }

        private static void AsyncInitializationRetainsSaveBlocking()
        {
            Hero hero = Reset();
            NpcHeroSummon original = Servant(hero, "root");
            Child(original, "child");
            Story story = StoryFor(hero, Duels[0]);
            Duel(story);
            SaveBlocker blocker = Blocker();
            EndObservedDuel(story);
            Tick();
            NpcHeroSummon restored = (NpcHeroSummon)World.ByID("root");
            Assert(restored != null && !ReferenceEquals(original, restored), "restoration rebinds a new native instance with the same ID");
            Assert(ReferenceEquals(SoulAndService.SoulSalvageRuntime.Live["root"], restored)
                && Calls.IndexOf("attach:root") < Calls.IndexOf("native-init:root"),
                "sidecar attaches before normal native summon initialization");
            Assert(SoulAndService.EncounterHostRuntime.IsRestoringSummon(restored) && !blocker.HasBeenDiscarded,
                "restoring identity remains guarded through async initialization");
            Assert(SoulAndService.EncounterHostRuntime.IsRestoringHost,
                "per-frame servant effects remain suspended while native recovery is active");
            NpcElement restoredChild = (NpcElement)World.ByID("child/npc");
            Assert((bool)Hook("IsRecoveringNpc", restored.ParentModel)
                && (bool)Hook("IsRecoveringNpc", restoredChild),
                "root and child cooldown recovery remain guarded during native initialization");
            Assert(!(bool)Hook("IsRecoveringNpc", new NpcElement { ID = "unrelated/npc" }),
                "native initialization guard is restricted to captured NPC identities");
            Assert(Calls.Count(call => call.StartsWith("teleport:")) == 2,
                "root and dependent location move into the return scene");
            restored.ParentModel.HasCompletelyInitialized = true;
            Tick();
            Assert(SoulAndService.SoulSalvageRuntime.Completions == 1 && !blocker.HasBeenDiscarded,
                "completed root alone cannot release an initializing dependent child");
            restoredChild.HasCompletelyInitialized = true;
            Tick();
            Assert(Host == null && blocker.HasBeenDiscarded && !SoulAndService.EncounterHostRuntime.IsRestoringSummon(restored),
                "all native initialization completes and releases save blocker");
            Assert(!SoulAndService.EncounterHostRuntime.IsRestoringHost,
                "routine servant effects resume only after recovery is released");
            Assert(!(bool)Hook("IsRecoveringNpc", restored.ParentModel)
                && !(bool)Hook("IsRecoveringNpc", restoredChild),
                "normal root and child native initialization policy resumes after recovery");
            Assert(SoulAndService.SummonerPersistenceRuntime.RestoredCooldowns == 2,
                "root and child native cooldowns restore exactly once without spawning children");
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 1 && SoulAndService.SoulSalvageRuntime.Completions == 1,
                "released transaction cannot recreate or recomplete its host");
        }

        private static void PartialRestoreFailsClosedWithoutRetry()
        {
            Hero hero = Reset();
            Servant(hero, "first");
            Servant(hero, "second");
            NpcHeroSummon unrelated = Servant(new Hero { ID = "other" }, "unrelated");
            Story story = StoryFor(hero, Duels[0]);
            Duel(story);
            SaveBlocker blocker = Blocker();
            SoulAndService.EncounterHostStash.FailRestoreAfterLocations = 1;
            EndObservedDuel(story);
            Tick();
            Assert(HostFlag("Failed") && !blocker.HasBeenDiscarded,
                "partial native restore failure retains recovery snapshot and save blocker");
            Assert(World.ByID("first") == null && World.ByID("second") == null
                && !SoulAndService.SoulSalvageRuntime.Live.ContainsKey("first")
                && SoulAndService.EncounterHostStash.PartialRemovals == 1,
                "failed restore removes partial copies and detaches their sidecars");
            Assert(ReferenceEquals(World.ByID(unrelated.ID), unrelated), "rollback preserves unrelated native models");
            Time.unscaledTime += 60;
            Tick();
            Tick();
            Assert(SoulAndService.EncounterHostStash.Restores == 1 && !blocker.HasBeenDiscarded,
                "failed host is never retried automatically or duplicated");
            Assert(SoulAndService.SoulProgressionRuntime.Notices > 0, "retained failure gives a reload recovery notice");
            SoulAndService.EncounterHostRuntime.Shutdown();
            Assert(blocker.HasBeenDiscarded && Host == null, "explicit teardown releases the held blocker");
        }

        private static void CaptureFailureDoesNotRunNativeCleanup()
        {
            Hero hero = Reset();
            NpcHeroSummon original = Servant(hero, "root");
            SoulAndService.EncounterHostStash.FailCapture = true;
            object[] arguments = { StoryFor(hero, Afterimages[0]), null };
            Assert(!(bool)Hook("BeforeSwap", arguments), "uncaptured snapshot stops the destructive native step");
            Assert(arguments[1] is StepResult && !((StepResult)arguments[1]).IsDone,
                "failed capture returns an incomplete native step instead of continuing cleanup");
            Assert(ReferenceEquals(World.ByID(original.ID), original)
                && !Calls.Contains("detach:root") && !Calls.Contains("remove-originals"),
                "capture failure leaves original model and service records attached");
            Assert(HostFlag("Failed") && Blocker() != null, "capture failure retains explicit recovery protection");
        }
    }
}

namespace UnityEngine
{
    public static class Time { public static int frameCount; public static float unscaledTime; }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 forward { get { return new Vector3(0, 0, 1); } }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator *(Vector3 value, float scale) { return new Vector3(value.x * scale, value.y * scale, value.z * scale); }
        public static float Distance(Vector3 a, Vector3 b) { return (float)Math.Sqrt((a.x-b.x)*(a.x-b.x) + (a.y-b.y)*(a.y-b.y) + (a.z-b.z)*(a.z-b.z)); }
    }
    public struct Quaternion
    {
        public static Quaternion Euler(float x, float y, float z) { return new Quaternion(); }
        public static Vector3 operator *(Quaternion q, Vector3 v) { return v; }
    }
}
public class AstarPath
{
    public static AstarPath active;
    public Pathfinding.NNInfo GetNearest(Vector3 position, Pathfinding.NNConstraint constraint) { return new Pathfinding.NNInfo { position = position }; }
}
namespace Pathfinding
{
    public struct NNInfo { public object node; public Vector3 position; }
    public class NNConstraint { public static readonly NNConstraint Walkable = new NNConstraint(); }
}
namespace HarmonyLib
{
    public class Harmony { public void Patch(MethodInfo original, HarmonyMethod prefix = null, HarmonyMethod postfix = null) { } }
    public class HarmonyMethod { public int priority; public HarmonyMethod(Type type, string name) { } }
    public static class Priority { public const int First = 1000; }
    public static class AccessTools
    {
        public static MethodInfo Method(Type type, string name) { return type.GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static); }
        public static MethodInfo DeclaredMethod(Type type, string name) { return Method(type, name); }
    }
}
namespace Awaken.TG.Assets
{
    public class SceneReference
    {
        private string _guid;
        public static SceneReference ByGuid(string guid) { return new SceneReference { _guid = guid }; }
        public override bool Equals(object other) { return other is SceneReference && ((SceneReference)other)._guid == _guid; }
        public override int GetHashCode() { return _guid.GetHashCode(); }
    }
}
namespace Awaken.TG.MVC.Domains
{
    public class Domain
    {
        public static readonly Domain Root = new Domain();
        public static readonly Domain Gameplay = new Domain { Parent = Root };
        public static readonly Domain Interface = new Domain { Parent = Root };
        public Domain Parent;
        public bool IsChildOf(Domain ancestor, bool includeSelf)
        {
            for (Domain current = includeSelf ? this : Parent; current != null; current = current.Parent)
                if (ReferenceEquals(current, ancestor)) return true;
            return false;
        }
    }
}
namespace Awaken.TG.MVC
{
    public class Model
    {
        public string ID;
        public bool HasBeenDiscarded, MarkedNotSaved;
        public Domain CurrentDomain = Domain.Gameplay;
        public void MoveToDomain(Domain domain) { CurrentDomain = domain; }
        public virtual void Discard() { HasBeenDiscarded = true; World.Models.Remove(this); }
        public void Restore() { }
    }
    public class ServiceRegistry
    {
        public SceneService Scene = new SceneService();
        public T TryGet<T>() where T : class { return Scene as T; }
        public T Get<T>() where T : class { return Scene as T; }
    }
    public static class World
    {
        public static readonly List<Model> Models = new List<Model>();
        public static readonly List<Action<Portal>> PortalListeners = new List<Action<Portal>>();
        public static ServiceRegistry Services = new ServiceRegistry();
        public static T Add<T>(T model) where T : Model
        {
            Models.Add(model);
            if (model is SaveBlocker) EncounterHostHarness.Program.Calls.Add("block");
            return model;
        }
        public static IEnumerable<T> All<T>() where T : Model { return Models.OfType<T>().Where(model => !model.HasBeenDiscarded).ToArray(); }
        public static T Any<T>() where T : Model { return All<T>().FirstOrDefault(); }
        public static Model ByID(string id) { return Models.FirstOrDefault(model => model.ID == id && !model.HasBeenDiscarded); }
        public static void DropDomain(Domain domain) { }
    }
    public static class ModelExtensions
    {
        public static void ListenTo(Model model, object evt, Action<Portal> callback, Model owner) { World.PortalListeners.Add(callback); }
    }
}
namespace Awaken.TG.Main.Heroes
{
    public class Hero : Model
    {
        public static Hero Current;
        public bool IsAlive = true;
        public Vector3 Coords;
        public static class Events { public static readonly object ArrivedAtPortal = new object(); }
    }
    public class CachedHeroData : Model { }
}
namespace Awaken.TG.Main.Locations
{
    public class Portal { }
    public class Location : Model
    {
        public NpcElement Npc;
        public T Element<T>() where T : class { return Npc as T; }
        public void SafelyMoveTo(Vector3 position) { EncounterHostHarness.Program.Calls.Add("teleport:" + ID); }
        public override void Discard()
        {
            if (Npc != null)
            {
                if (Npc.Summon != null) Npc.Summon.Discard();
                if (Npc.Child != null) Npc.Child.Discard();
                Npc.Discard();
            }
            base.Discard();
        }
    }
}
namespace Awaken.TG.Main.Fights.NPCs
{
    public class NpcElement : Model
    {
        public bool IsAlive = true, HasCompletelyInitialized = true;
        public Location ParentModel;
        public NpcHeroSummon Summon;
        public NpcAISummon Child;
        public void RemoveElementsOfType<T>() { }
        public void ForceEndCombat() { }
    }
}
namespace Awaken.TG.Main.AI { public class HeroSummonTargetOverride { } }
namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    public class NpcHeroSummon : Model
    {
        public bool Managed = true;
        public Hero Owner;
        public NpcElement ParentModel;
        public bool IsAlive { get { return !HasBeenDiscarded && ParentModel.IsAlive; } }
        public Location Location { get { return ParentModel.ParentModel; } }
        private void Init() { }
    }
    public class NpcHeroPetAlly : NpcHeroSummon { }
    public class NpcAISummon : Model
    {
        public NpcElement ParentModel;
        public bool IsAlive { get { return !HasBeenDiscarded && ParentModel.IsAlive; } }
    }
}
namespace Awaken.TG.Main.Fights.Duels
{
    public class DuelController : Model { public void EndDuel() { Discard(); } }
}
namespace Awaken.TG.Main.Locations.Attachments.Elements
{
    public class GameplayUniqueLocation
    {
        private Location _location;
        public static GameplayUniqueLocation InitializeForLocation(Location location) { return new GameplayUniqueLocation { _location = location }; }
        public void TeleportIntoCurrentScene(Vector3 position) { EncounterHostHarness.Program.Calls.Add("teleport:" + _location.ID); }
    }
}
namespace Awaken.TG.Main.Saving.Models
{
    public class SaveBlocker : Model { public SaveBlocker(string reason) { ID = reason; } }
}
namespace Awaken.TG.Main.Heroes.Items { public class Item : Model { public object Owner; } }
namespace Awaken.TG.Main.Scenes { public class SceneService { public Awaken.TG.Assets.SceneReference ActiveSceneRef; public Domain ActiveDomain = Domain.Gameplay; } }
namespace Awaken.TG.Main.Stories { public class Story { public string Guid; public Hero Hero; } }
namespace Awaken.TG.Main.Stories.Execution { public class StepResult { public bool IsDone; } }
namespace Awaken.TG.Main.Stories.Steps
{
    public class SSwapHero { public void Execute() { } }
    public class SRestoreHeroAfterSwap { public void Execute() { } }
    public class SDuelCreate { public bool discardHeroSummons; public void Execute() { } }
}
namespace Awaken.TG.Main.UI.TitleScreen.Loading { public class LoadingScreenUI : Model { } }
namespace Grailwright.Shared { public static class BorrowedHeroContext { public static bool IsActive; } }

namespace SoulAndService
{
    internal static class ServantScopeRuntime
    {
        internal static bool IsManagedSummon(NpcHeroSummon summon) { return summon != null && summon.Managed; }
    }
    internal class SoulAndServicePlugin
    {
        internal static SoulAndServicePlugin Instance = new SoulAndServicePlugin();
        internal bool IsEnabled = true;
        internal void LogDiagnostic(string message) { }
        internal void LogWarning(string message) { EncounterHostHarness.Program.Calls.Add("warning"); }
    }
    internal static class SoulProgressionRuntime
    {
        internal static int Notices;
        internal static void ShowSummonCommand(string message) { Notices++; }
    }
    internal static class TransientServantSaveRuntime
    {
        internal static void Mark(Location location) { EncounterHostHarness.Program.Calls.Add("transient:" + location.ID); }
    }
    internal class SummonerCooldownSnapshot { }
    internal static class SummonerPersistenceRuntime
    {
        internal static bool Pending;
        internal static int RestoredCooldowns;
        internal static void Reset() { Pending = false; RestoredCooldowns = 0; }
        internal static bool HasPendingRecovery(NpcHeroSummon summon) { return Pending; }
        internal static SummonerCooldownSnapshot[] CaptureCooldowns(NpcElement npc) { return new[] { new SummonerCooldownSnapshot() }; }
        internal static void RestoreCooldowns(NpcElement npc, SummonerCooldownSnapshot[] state) { RestoredCooldowns++; }
    }
    internal static class SummonerRuntime
    {
        internal static readonly Dictionary<string, NpcHeroSummon> Roots = new Dictionary<string, NpcHeroSummon>();
        internal static bool TryGetOwnedRoot(NpcElement npc, out NpcHeroSummon root) { return Roots.TryGetValue(npc.ID, out root); }
    }
    internal static class SoulSalvageRuntime
    {
        internal sealed class EncounterServantState { internal string Id; internal bool Detached; }
        internal static readonly Dictionary<string, NpcHeroSummon> Live = new Dictionary<string, NpcHeroSummon>();
        internal static readonly HashSet<string> Raised = new HashSet<string>();
        internal static int Completions;
        internal static void Reset() { Live.Clear(); Raised.Clear(); Completions = 0; SoulProgressionRuntime.Notices = 0; }
        internal static bool IsReanimatedSummon(string id) { return Raised.Contains(id); }
        internal static EncounterServantState CaptureEncounterState(NpcHeroSummon summon)
        {
            EncounterHostHarness.Program.Calls.Add("capture:" + summon.ID);
            return new EncounterServantState { Id = summon.ID };
        }
        internal static void DetachEncounterState(EncounterServantState state)
        {
            EncounterHostHarness.Program.Calls.Add("detach:" + state.Id);
            Live.Remove(state.Id);
            state.Detached = true;
        }
        internal static void RestoreEncounterStateBeforeInit(NpcHeroSummon summon, EncounterServantState state)
        {
            if (!state.Detached) throw new Exception("Restore without a detached sidecar");
            EncounterHostHarness.Program.Calls.Add("attach:" + summon.ID);
            Live[summon.ID] = summon;
        }
        internal static void CompleteEncounterStateRestore(NpcHeroSummon summon, EncounterServantState state)
        {
            if (!ReferenceEquals(Live[state.Id], summon)) throw new Exception("Completing the wrong native servant instance");
            EncounterHostHarness.Program.Calls.Add("complete:" + summon.ID);
            Completions++;
        }
    }
    internal sealed class EncounterHostStash
    {
        internal static int Captures, Restores, PartialRemovals;
        internal static bool FailCapture;
        internal static int FailRestoreAfterLocations;
        internal static EncounterHostStash Last;
        private static EncounterHostStash _restoring;
        private readonly List<Location> _restored = new List<Location>();
        internal readonly List<Location> OriginalLocations;
        private EncounterHostStash(IEnumerable<Location> locations) { OriginalLocations = locations.ToList(); }
        internal static void Reset()
        {
            Captures = Restores = PartialRemovals = 0;
            FailCapture = false;
            FailRestoreAfterLocations = -1;
            Last = _restoring = null;
        }
        internal static EncounterHostStash Capture(IEnumerable<Location> locations)
        {
            Captures++;
            EncounterHostHarness.Program.Calls.Add("snapshot");
            if (FailCapture) throw new Exception("Injected native snapshot failure");
            return Last = new EncounterHostStash(locations);
        }
        internal void RemoveOriginals()
        {
            EncounterHostHarness.Program.Calls.Add("remove-originals");
            foreach (Location location in OriginalLocations) location.Discard();
        }
        internal static bool ContainsRestoringId(string id)
        {
            return _restoring != null && _restoring.OriginalLocations.Any(location => location.ID == id
                || location.Npc.ID == id || (location.Npc.Summon != null && location.Npc.Summon.ID == id));
        }
        internal bool WasMarkedNotSaved(string id) { return OriginalLocations.Any(location => location.ID == id && location.MarkedNotSaved); }
        internal Domain GetOriginalDomain(string id) { return OriginalLocations.First(location => location.ID == id).CurrentDomain; }
        internal List<Model> Restore()
        {
            Restores++;
            _restoring = this;
            try
            {
                foreach (Location original in OriginalLocations)
                {
                    Location location = World.Add(new Location { ID = original.ID });
                    _restored.Add(location);
                    EncounterHostHarness.Program.Hook("BeforeModelRestore", location);
                    NpcElement npc = World.Add(new NpcElement { ID = original.Npc.ID,
                        ParentModel = location, HasCompletelyInitialized = false });
                    location.Npc = npc;
                    if (original.Npc.Summon != null)
                    {
                        NpcHeroSummon summon = World.Add(new NpcHeroSummon { ID = original.Npc.Summon.ID,
                            Owner = original.Npc.Summon.Owner, ParentModel = npc });
                        npc.Summon = summon;
                        EncounterHostHarness.Program.Hook("BeforeSummonInit", summon);
                        EncounterHostHarness.Program.Calls.Add("native-init:" + summon.ID);
                    }
                    else if (original.Npc.Child != null)
                    {
                        npc.Child = World.Add(new NpcAISummon { ID = original.Npc.Child.ID, ParentModel = npc });
                    }
                    if (FailRestoreAfterLocations >= 0 && _restored.Count >= FailRestoreAfterLocations)
                        throw new Exception("Injected failure after partial native restoration");
                }
                return _restored.Cast<Model>().ToList();
            }
            finally { _restoring = null; }
        }
        internal void RemoveRestored()
        {
            PartialRemovals++;
            foreach (Location location in _restored) location.Discard();
        }
    }
}
