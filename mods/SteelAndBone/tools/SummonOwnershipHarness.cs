namespace Awaken.TG.Main.Heroes
{
    public class Hero { public static Hero Current; public bool HasBeenDiscarded; public Awaken.TG.MVC.Domains.Domain CurrentDomain; }
}
namespace Awaken.TG.Main.AI.Utils
{
    public enum CharacterLimitedLocationType { HeroSummon, Pet, NpcSummon }
}
namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    public interface INpcSummon { object Owner { get; } bool HasBeenDiscarded { get; } }
    public class NpcHeroSummon : INpcSummon
    {
        public object Owner { get; set; }
        public bool HasBeenDiscarded { get; set; }
        public Awaken.TG.Main.Fights.NPCs.NpcElement ParentModel;
        public Awaken.TG.Main.AI.Utils.CharacterLimitedLocationType Type;
    }
    public class NpcAISummon : INpcSummon
    {
        public object Owner { get; set; }
        public bool HasBeenDiscarded { get; set; }
        public Awaken.TG.Main.Fights.NPCs.NpcElement ParentModel;
    }
}
namespace Awaken.TG.Main.Fights.NPCs
{
    public enum NpcType { Trash, Normal, Elite, MiniBoss, Boss, Critter, HeroSummon }
    public class NpcTemplate { public NpcType NpcType; }
    public class NpcElement
    {
        public bool IsAlive = true;
        public bool HasBeenDiscarded;
        public Awaken.TG.MVC.Domains.Domain CurrentDomain; public bool IsSummonOrAlly; public bool Hostile = true; public Awaken.TG.Main.AI.NpcAI NpcAI = new Awaken.TG.Main.AI.NpcAI { InCombat = true }; public object CurrentTarget; public object GetCurrentTarget() { return CurrentTarget; }
        public UnityEngine.Vector3 Coords;
        public NpcTemplate Template = new NpcTemplate { NpcType = NpcType.Boss };
        public readonly System.Collections.Generic.List<object> Elements = new System.Collections.Generic.List<object>();
        public T TryGetElement<T>() where T : class
        {
            foreach (object element in Elements) { if (element is T) return element as T; }
            return null;
        }
    }
}
namespace Awaken.TG.MVC.Domains { public class Domain { } }
namespace Awaken.TG.Main.AI { public sealed class NpcAI { public bool InCombat; } }
namespace Awaken.TG.Main.Fights.Factions { public static class WithFactionUtils { public static bool IsHostileToHero(Awaken.TG.Main.Fights.NPCs.NpcElement npc) { return npc.Hostile; } } }
namespace Awaken.TG.MVC
{
    public static class World
    {
        public static readonly System.Collections.Generic.List<object> Models = new System.Collections.Generic.List<object>();
        public static System.Collections.Generic.IEnumerable<T> All<T>() where T : class
        {
            foreach (object model in Models) { if (model is T) yield return model as T; }
        }
    }
}
namespace UnityEngine
{
    public static class Time { public static float unscaledTime; public static float time; }
    public struct Vector3
    {
        public float x;
        public float sqrMagnitude { get { return x * x; } }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3 { x = a.x - b.x }; }
    }
    public static class Mathf
    {
        public static float Clamp01(float v) { return System.Math.Max(0f, System.Math.Min(1f, v)); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static int Max(int a, int b) { return System.Math.Max(a, b); } public static float Max(float a, float b) { return System.Math.Max(a, b); }
        public static float Min(float a, float b) { return System.Math.Min(a, b); } public static float MoveTowards(float current, float target, float maxDelta) { return System.Math.Abs(target-current) <= maxDelta ? target : current + System.Math.Sign(target-current)*maxDelta; }
    }
}
namespace SteelAndBone
{
    public class DamageDouble
    {
        public object DamageDealerPure { get; set; }
        public object Projectile { get; set; }
    }
    public class ProjectileDouble { public object Owner { get; set; } }
    public static class SummonOwnershipTests
    {
        private static Awaken.TG.MVC.Domains.Domain scene = new Awaken.TG.MVC.Domains.Domain();
        private static NpcElement Root(Hero hero)
        {
            var npc = new NpcElement { CurrentDomain = scene };
            var summon = new NpcHeroSummon { ParentModel = npc, Owner = hero };
            npc.Elements.Add(summon);
            World.Models.Add(summon);
            return npc;
        }
        private static NpcElement Child(NpcElement owner)
        {
            var npc = new NpcElement { CurrentDomain = scene };
            var summon = new NpcAISummon { ParentModel = npc, Owner = owner };
            npc.Elements.Add(summon);
            World.Models.Add(summon);
            return npc;
        }
        private static void Check(bool value, string message)
        {
            if (!value) throw new System.Exception(message);
        }
        private static void Near(float actual, float expected, string message)
        {
            Check(System.Math.Abs(actual - expected) < 0.00001f, message);
        }
        public static void Run()
        {
            Hero.Current = new Hero { CurrentDomain = scene };
            Hero hero = Hero.Current; Time.time = 0;
            var plugin = new SteelAndBonePlugin();
            var target = new NpcElement { CurrentDomain = scene };
            NpcElement root = Root(hero);
            Near(plugin.HostResolveFactor(target, hero), 1f, "First creature must be free.");
            NpcElement wolf = Child(root);
            NpcElement wolf2 = Child(root);
            Time.time += 2f;
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f * 2f / 7f, "Dryad and two wolves must count as three.");
            World.Models.Add(wolf.TryGetElement<NpcAISummon>());
            Time.time += 2f;
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f * 2f / 7f, "Duplicate registry entries must count once.");
            wolf.Coords = new Vector3 { x = 50.01f };
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f / 7f, "Range must use each child's position.");
            wolf.Coords = new Vector3 { x = 50f };
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f * 2f / 7f, "50 meters must be inclusive.");
            wolf.CurrentDomain = new Awaken.TG.MVC.Domains.Domain();
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f / 7f, "Other scenes must not count.");
            wolf.CurrentDomain = scene;
            Check(SummonOwnership.IsHeroOwned(Child(wolf), hero), "Nested descendants must qualify.");
            var hit = new DamageDouble { DamageDealerPure = wolf };
            Check(plugin.IsHeroDamageSource(hit, hero), "Dependent melee damage must qualify.");
            Check(!plugin.IsDirectHeroDamageSource(hit, hero), "Dependent damage must not become a direct hero hit.");
            hit.DamageDealerPure = null;
            hit.Projectile = new ProjectileDouble { Owner = wolf };
            Check(plugin.IsHeroDamageSource(hit, hero), "Dependent projectile damage must qualify.");
            Check(SteelAndBonePlugin.IsHeroSummonSource(wolf), "Dependent buildup source must qualify.");
            root.IsAlive = false;
            Near(plugin.HostResolveFactor(target, hero), 1f, "Dead parents must immediately invalidate cached descendants.");
            Check(!plugin.IsHeroDamageSource(hit, hero), "Dead ownership must not qualify.");
            root.IsAlive = true;
            wolf.TryGetElement<NpcAISummon>().HasBeenDiscarded = true;
            Check(!SummonOwnership.IsHeroOwned(wolf, hero), "Discarded summon components must not qualify.");
            Check(!SummonOwnership.IsHeroOwned(Child(Root(new Hero())), hero), "Foreign ownership must not qualify.");
            Check(!SummonOwnership.IsHeroOwned(new NpcElement(), hero), "Unrelated allies must not qualify.");
            NpcElement pet = Root(hero);
            pet.TryGetElement<NpcHeroSummon>().Type = Awaken.TG.Main.AI.Utils.CharacterLimitedLocationType.Pet;
            Check(!SummonOwnership.IsHeroOwned(Child(pet), hero), "Pet roots must not become Hero Summons.");
            NpcElement cyclic = Child(wolf2);
            cyclic.TryGetElement<NpcAISummon>().Owner = cyclic;
            Check(!SummonOwnership.IsHeroOwned(cyclic, hero), "Cycles must terminate safely.");
            World.Models.Clear();
            for (int i = 0; i < 9; i++) Root(hero);
            Time.time += 2f;
            Near(plugin.HostResolveFactor(target, hero), 1.75f, "Nine creatures must stay capped at eight.");
            Near(plugin.ApplyHostResolve(0.5f, target, hero), 0.8f, "Boss Tenacity must retain its 80% cap.");
            target.Template.NpcType = NpcType.Elite;
            Near(plugin.ApplyHostResolve(0.3f, target, hero), 0.375f, "Elite endpoint changed.");
            target.Template.NpcType = NpcType.MiniBoss;
            Near(plugin.ApplyHostResolve(0.38f, target, hero), 0.57f, "Miniboss endpoint changed.");
            // Direct samples cover every enemy count: the queried target is present but never adds to itself.
            for (int enemies = 0; enemies <= 6; enemies++) {
                World.Models.Clear(); plugin.ResetHostResolveState(); Time.time += 2f;
                Root(hero); Root(hero);
                target = new NpcElement { CurrentDomain = scene, CurrentTarget = hero };
                World.Models.Add(target);
                for (int i = 0; i < enemies; i++) World.Models.Add(new NpcElement { CurrentDomain = scene, CurrentTarget = hero });
                plugin.HostResolveCrowdRetention(target, hero);
                Near(plugin.SampleHostResolveCrowdRetention(target), 1f - .1f * System.Math.Min(enemies, 5),
                    "Crowd samples must cover zero through five eligible adds and the overflow cap.");
            }

            // Production enemy eligibility admits only active hostile Tenacity enemies that target
            // the hero or a recursively-owned summon; target/domain/range are local sample rules.
            World.Models.Clear(); plugin.ResetHostResolveState(); Time.time = 100f; Time.unscaledTime = 0f;
            root = Root(hero); NpcElement secondRoot = Root(hero);
            target = new NpcElement { CurrentDomain = scene, CurrentTarget = hero, Template = new NpcTemplate { NpcType = NpcType.Boss } };
            NpcElement dependentTarget = Child(root);
            var crowdEnemy = new NpcElement { CurrentDomain = scene, CurrentTarget = dependentTarget };
            var idle = new NpcElement { CurrentDomain = scene, CurrentTarget = hero, NpcAI = new Awaken.TG.Main.AI.NpcAI { InCombat = false } };
            var critter = new NpcElement { CurrentDomain = scene, CurrentTarget = hero, Template = new NpcTemplate { NpcType = NpcType.Critter } };
            var ally = new NpcElement { CurrentDomain = scene, CurrentTarget = hero, IsSummonOrAlly = true };
            var foreign = new NpcElement { CurrentDomain = new Awaken.TG.MVC.Domains.Domain(), CurrentTarget = hero };
            var far = new NpcElement { CurrentDomain = scene, CurrentTarget = hero, Coords = new Vector3 { x = 50.01f } };
            var unrelated = new NpcElement { CurrentDomain = scene, CurrentTarget = new object() };
            World.Models.Add(target); World.Models.Add(crowdEnemy); World.Models.Add(idle); World.Models.Add(critter);
            World.Models.Add(ally); World.Models.Add(foreign); World.Models.Add(far); World.Models.Add(unrelated);
            Check(SteelAndBonePlugin.IsHostResolveEnemyEligible(crowdEnemy, hero), "Dependent summon targets must count as an active fight.");
            Check(!SteelAndBonePlugin.IsHostResolveEnemyEligible(idle, hero)
                && !SteelAndBonePlugin.IsHostResolveEnemyEligible(critter, hero)
                && !SteelAndBonePlugin.IsHostResolveEnemyEligible(ally, hero)
                && !SteelAndBonePlugin.IsHostResolveEnemyEligible(unrelated, hero),
                "Idle, critter, ally, and unrelated enemies must not enter the hostile snapshot.");
            Check(SteelAndBonePlugin.IsHostResolveEnemyEligible(foreign, hero)
                && SteelAndBonePlugin.IsHostResolveEnemyEligible(far, hero),
                "Domain and range are target-local sample checks after eligibility.");
            Near(plugin.HostResolveCrowdRetention(target, hero), .9f,
                "One dependent-target enemy counts while the target, foreign, and far enemies do not.");
            Check(plugin.HostResolveSnapshotVersion == 1, "First Host Resolve query must create one snapshot.");
            var secondTarget = new NpcElement { CurrentDomain = scene, CurrentTarget = hero };
            Near(plugin.HostResolveCrowdRetention(secondTarget, hero), .8f, "Targets share the same one-second hostile snapshot while each excludes only itself.");
            Check(plugin.HostResolveSnapshotVersion == 1 && plugin.HostResolveTargetCount == 2,
                "Per-target state is reused without rebuilding the snapshot.");
            Time.time += .99f;
            plugin.HostResolveCrowdRetention(target, hero);
            Check(plugin.HostResolveSnapshotVersion == 1, "Snapshot remains cached before one gameplay second elapses.");
            Time.time += .01f;
            plugin.HostResolveCrowdRetention(target, hero);
            Check(plugin.HostResolveSnapshotVersion == 2, "Snapshot refreshes at the one-second gameplay interval.");

            // A new sample changes the target only; the existing value moves at .25/sec.
            World.Models.Remove(crowdEnemy);
            Time.time += 1f;
            Near(plugin.HostResolveCrowdRetention(target, hero), .9f,
                "A refreshed clear crowd sets the target after retaining the current value.");
            Time.time += .25f;
            Near(plugin.HostResolveCrowdRetention(target, hero), .9625f,
                "Crowd relief recovers by .25 per gameplay second.");
            Time.unscaledTime += 30f;
            Near(plugin.HostResolveCrowdRetention(target, hero), .9625f,
                "Paused gameplay time freezes Host Resolve smoothing even when unscaled time advances.");
            Time.time += .15f;
            Near(plugin.HostResolveCrowdRetention(target, hero), 1f,
                "The upward transition reaches its sampled target without overshoot.");
            for (int i = 0; i < 5; i++) World.Models.Add(new NpcElement { CurrentDomain = scene, CurrentTarget = hero });
            Time.time += .60f;
            Near(plugin.HostResolveCrowdRetention(target, hero), 1f,
                "A denser crowd updates the target after the current retention is sampled.");
            Time.time += .25f;
            Near(plugin.HostResolveCrowdRetention(target, hero), .9375f,
                "Crowd pressure falls by .25 per gameplay second.");
            Time.time += 2f;
            Near(plugin.HostResolveCrowdRetention(target, hero), .5f,
                "Five or more additional enemies clamp crowd retention at one-half.");

            // Class factors, six/eight-body interpolation, and the 80% cap all execute in production methods.
            World.Models.Clear(); plugin.ResetHostResolveState(); Time.time += 2f;
            for (int i = 0; i < 6; i++) Root(hero);
            NpcType[] types = { NpcType.Trash, NpcType.Normal, NpcType.Elite, NpcType.MiniBoss, NpcType.Boss };
            float[] maxima = { 1.25f, 1.25f, 1.25f, 1.5f, 1.75f };
            for (int i = 0; i < types.Length; i++) {
                target = new NpcElement { CurrentDomain = scene, Template = new NpcTemplate { NpcType = types[i] } };
                Near(plugin.HostResolveFactor(target, hero), 1f + (maxima[i] - 1f) * 5f / 7f,
                    "Six summons must interpolate every eligible enemy class.");
            }
            target.Template.NpcType = NpcType.Boss;
            Near(plugin.ApplyHostResolve(.375f, target, hero), .57589287f, "Tempered six-summon Boss progression must preserve capped headroom.");
            Near(plugin.ApplyHostResolve(.5f, target, hero), .71428573f, "Hardened six-summon Boss progression must preserve capped headroom.");
            Near(plugin.ApplyHostResolve(.625f, target, hero), .75f, "Crucible six-summon Boss progression must preserve capped headroom.");
            for (int i = 0; i < 2; i++) Root(hero);
            Time.time += 1f;
            target.Template.NpcType = NpcType.Trash;
            Near(plugin.ApplyHostResolve(.3f, target, hero), .375f, "Common eight-summon endpoint must use x1.25.");
            target.Template.NpcType = NpcType.MiniBoss;
            Near(plugin.ApplyHostResolve(.38f, target, hero), .57f, "MiniBoss eight-summon endpoint must use x1.50.");
            target.Template.NpcType = NpcType.Boss;
            Near(plugin.ApplyHostResolve(.5f, target, hero), .8f, "Boss eight-summon endpoint must use x1.75 and cap at 80%.");
            Near(plugin.ApplyHostResolve(.9f, target, hero), .8f, "A capped baseline must not gain Host Resolve headroom.");

            // Cross the published formula with every class/preset, free/partial/full hosts,
            // and every crowd count, including both saturation limits.
            float[] classBases = { .12f, .18f, .30f, .38f, .50f };
            foreach (float preset in new[] { .75f, 1f, 1.25f })
            for (int typeIndex = 0; typeIndex < types.Length; typeIndex++)
            foreach (int bodies in new[] { 0, 1, 6, 8, 9 })
            for (int adds = 0; adds <= 6; adds++) {
                World.Models.Clear(); plugin.ResetHostResolveState(); Time.time += 2f;
                for (int i = 0; i < bodies; i++) Root(hero);
                target = new NpcElement { CurrentDomain = scene, CurrentTarget = hero,
                    Template = new NpcTemplate { NpcType = types[typeIndex] } };
                World.Models.Add(target);
                for (int i = 0; i < adds; i++) World.Models.Add(new NpcElement { CurrentDomain = scene, CurrentTarget = hero });
                float baseline = classBases[typeIndex] * preset;
                float endpoint = System.Math.Min(.8f, baseline * maxima[typeIndex]);
                float hostProgress = System.Math.Max(0, System.Math.Min(8, bodies) - 1) / 7f;
                float expected = baseline + (endpoint - baseline) * hostProgress * (1f - .1f * System.Math.Min(5, adds));
                float actual = plugin.ApplyHostResolve(baseline, target, hero);
                Near(actual, expected, "Combined class/preset/host/crowd formula must retain capped baseline headroom.");
                Check(actual >= baseline - .00001f && actual <= endpoint + .00001f,
                    "Crowd relief never reduces baseline or exceeds the lone-enemy endpoint.");
            }

            // Cached members are revalidated on every hit, without waiting for the next snapshot.
            World.Models.Clear(); plugin.ResetHostResolveState(); Time.time += 2f;
            root = Root(hero); secondRoot = Root(hero); target = new NpcElement { CurrentDomain = scene };
            Near(plugin.HostResolveFactor(target, hero), 1f + .75f / 7f, "Two living owned summons give one increment.");
            root.IsAlive = false;
            Near(plugin.HostResolveFactor(target, hero), 1f, "A summon death immediately invalidates the cached member.");
            root.IsAlive = true;
            secondRoot.TryGetElement<NpcHeroSummon>().Owner = new Hero { CurrentDomain = scene };
            Near(plugin.HostResolveFactor(target, hero), 1f, "An owner change immediately invalidates the cached member.");

            // Lifecycle resets cover disabled/suspended Tenacity, hero replacement, discard, and domain changes.
            secondRoot.TryGetElement<NpcHeroSummon>().Owner = hero;
            Time.time += 2f; plugin.HostResolveCrowdRetention(target, hero);
            Check(plugin.HostResolveTargetCount == 1, "Lifecycle setup must have cached target state.");
            plugin.HarnessTenacityEnabled = false; plugin.UpdateHostResolveLifecycle();
            Check(plugin.HostResolveTargetCount == 0 && plugin.HostResolveSnapshotVersion == 0,
                "Disabled or borrowed/suspended Tenacity clears Host Resolve references.");
            plugin.HarnessTenacityEnabled = true; Time.time += 2f; plugin.HostResolveCrowdRetention(target, hero);
            Hero.Current = new Hero { CurrentDomain = scene }; plugin.UpdateHostResolveLifecycle();
            Check(plugin.HostResolveTargetCount == 0, "Hero replacement clears Host Resolve references.");
            hero = Hero.Current; root.TryGetElement<NpcHeroSummon>().Owner = hero; secondRoot.TryGetElement<NpcHeroSummon>().Owner = hero;
            Time.time += 2f; plugin.HostResolveCrowdRetention(target, hero);
            hero.HasBeenDiscarded = true; plugin.UpdateHostResolveLifecycle();
            Check(plugin.HostResolveTargetCount == 0, "Discarded heroes clear Host Resolve references.");
            hero.HasBeenDiscarded = false; target.CurrentDomain = hero.CurrentDomain; root.CurrentDomain = hero.CurrentDomain; secondRoot.CurrentDomain = hero.CurrentDomain;
            Time.time += 2f; plugin.HostResolveCrowdRetention(target, hero);
            hero.CurrentDomain = new Awaken.TG.MVC.Domains.Domain(); plugin.UpdateHostResolveLifecycle();
            Check(plugin.HostResolveTargetCount == 0, "Domain changes clear Host Resolve references.");
            plugin.ResetHostResolveState();
            Check(plugin.HostResolveTargetCount == 0 && plugin.HostResolveSnapshotVersion == 0,
                "Shutdown's shared reset clears every Host Resolve reference.");

            // Target states retain a strict 128 cap, prune after five unused gameplay seconds,
            // and preserve list capacity across reset for reuse.
            World.Models.Clear(); plugin.ResetHostResolveState(); Time.time += 2f;
            hero = new Hero { CurrentDomain = scene }; Hero.Current = hero; Root(hero); Root(hero);
            var cachedTargets = new System.Collections.Generic.List<NpcElement>();
            for (int i = 0; i < 128; i++) {
                var cachedTarget = new NpcElement { CurrentDomain = scene, CurrentTarget = hero };
                cachedTargets.Add(cachedTarget); World.Models.Add(cachedTarget);
                plugin.HostResolveCrowdRetention(cachedTarget, hero);
            }
            Check(plugin.HostResolveTargetCount == 128, "Host Resolve retains exactly 128 target states.");
            var overflowTarget = new NpcElement { CurrentDomain = scene, CurrentTarget = hero };
            Near(plugin.HostResolveCrowdRetention(overflowTarget, hero), 1f, "The 129th target uses ordinary Host Resolve without eviction.");
            Check(plugin.HostResolveTargetCount == 128, "Overflow must not replace a warm target state.");
            int summonCapacity = plugin.HostResolveSummonCapacity;
            int enemyCapacity = plugin.HostResolveEnemyCapacity;
            Time.time += 5.01f;
            plugin.HostResolveCrowdRetention(overflowTarget, hero);
            Check(plugin.HostResolveTargetCount == 1 && plugin.HostResolvePruneCapacity >= 128,
                "Sampling prunes five-second-unused targets through the reusable prune buffer.");
            plugin.ResetHostResolveState();
            Check(plugin.HostResolveSummonCapacity >= summonCapacity && plugin.HostResolveEnemyCapacity >= enemyCapacity,
                "Reset clears Host Resolve contents while retaining warmed list capacity.");

            // This only measures extracted, warmed production delegates at a fixed gameplay time.
            // It excludes native registry-refresh/frame profiling, which requires an in-game profiler.
            World.Models.Clear(); plugin.ResetHostResolveState(); Time.time += 2f; Root(hero); Root(hero);
            target = new NpcElement { CurrentDomain = scene, Template = new NpcTemplate { NpcType = NpcType.Boss } };
            Check(plugin.MeasureHostResolveWarmedAllocations(target, hero, 10000) == 0,
                "Warm Host Resolve hits must allocate no managed bytes in the extracted harness.");
            Console.WriteLine("Ownership, cached Host Resolve eligibility, smoothing, lifecycle, capacity, and curve regressions passed.");
        }
    }
}
