namespace Awaken.TG.Main.Heroes
{
    public class Hero { public static Hero Current; }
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
    public enum NpcType { Trash, Normal, Elite, MiniBoss, Boss, Critter }
    public class NpcTemplate { public NpcType NpcType; }
    public class NpcElement
    {
        public bool IsAlive = true;
        public bool HasBeenDiscarded;
        public object CurrentDomain;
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
    public static class Time { public static float unscaledTime; }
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
        public static int Max(int a, int b) { return System.Math.Max(a, b); }
        public static float Min(float a, float b) { return System.Math.Min(a, b); }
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
        private static object scene = new object();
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
            Hero.Current = new Hero();
            Hero hero = Hero.Current;
            var plugin = new SteelAndBonePlugin();
            var target = new NpcElement { CurrentDomain = scene };
            NpcElement root = Root(hero);
            Near(plugin.HostResolveFactor(target, hero), 1f, "First creature must be free.");
            NpcElement wolf = Child(root);
            NpcElement wolf2 = Child(root);
            Time.unscaledTime += 2f;
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f * 2f / 7f, "Dryad and two wolves must count as three.");
            World.Models.Add(wolf.TryGetElement<NpcAISummon>());
            Time.unscaledTime += 2f;
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f * 2f / 7f, "Duplicate registry entries must count once.");
            wolf.Coords = new Vector3 { x = 50.01f };
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f / 7f, "Range must use each child's position.");
            wolf.Coords = new Vector3 { x = 50f };
            Near(plugin.HostResolveFactor(target, hero), 1f + 0.75f * 2f / 7f, "50 meters must be inclusive.");
            wolf.CurrentDomain = new object();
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
            Time.unscaledTime += 2f;
            Near(plugin.HostResolveFactor(target, hero), 1.75f, "Nine creatures must stay capped at eight.");
            Near(plugin.ApplyHostResolve(0.5f, target, hero), 0.8f, "Boss Tenacity must retain its 80% cap.");
            target.Template.NpcType = NpcType.Elite;
            Near(plugin.ApplyHostResolve(0.3f, target, hero), 0.375f, "Elite endpoint changed.");
            target.Template.NpcType = NpcType.MiniBoss;
            Near(plugin.ApplyHostResolve(0.38f, target, hero), 0.57f, "Miniboss endpoint changed.");
            Hero.Current = new Hero();
            Near(plugin.HostResolveFactor(target, Hero.Current), 1f, "Hero reload must invalidate the cached host.");
            Console.WriteLine("Ownership, nested/foreign/stale chains, hit attribution, body counts, range, reload, and curve endpoints passed.");
        }
    }
}
