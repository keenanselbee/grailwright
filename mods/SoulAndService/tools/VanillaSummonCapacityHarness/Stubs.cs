// Independently authored game-service fixture. This models observable native registry
// contracts; it does not compile or redistribute decompiled game source.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.AI.Utils;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Stats;

namespace SoulAndService
{
    internal static class Hooks
    {
        internal static object Call(string name, params object[] args)
        {
            MethodInfo method = typeof(VanillaSummonCapacityRuntime).GetMethod(name,
                BindingFlags.Static | BindingFlags.NonPublic);
            try
            {
                return method.Invoke(null, args);
            }
            catch (TargetInvocationException exception)
            {
                throw exception.InnerException;
            }
        }
    }

    internal sealed class SoulAndServicePlugin
    {
        internal static SoulAndServicePlugin Instance;
        internal bool IsEnabled;
        internal bool KeepVanillaSummonsEffective;
        internal readonly List<string> Warnings = new List<string>();
        internal void LogWarning(string message) { Warnings.Add(message); }
    }

    internal static class ServantScopeRuntime
    {
        internal static bool IsVanillaSummon(NpcHeroSummon summon)
        {
            return summon != null && !summon.HasBeenDiscarded
                && !(summon is NpcHeroPetAlly) && summon.Owner == Hero.Current
                && summon.Type == CharacterLimitedLocationType.HeroSummon && !summon.Managed;
        }
    }
}

namespace HarmonyLib
{
    public sealed class Harmony
    {
        public void Patch(MethodInfo method, HarmonyMethod prefix = null,
            HarmonyMethod postfix = null, HarmonyMethod finalizer = null) { }
    }
    public sealed class HarmonyMethod
    {
        public HarmonyMethod(Type type, string name)
        {
            if (type.GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic) == null)
            {
                throw new MissingMethodException(type.FullName, name);
            }
        }
    }
    public static class AccessTools
    {
        public static FieldInfo Field(Type type, string name)
        {
            return type.GetField(name, BindingFlags.Instance | BindingFlags.Static
                | BindingFlags.Public | BindingFlags.NonPublic);
        }
        public static MethodInfo DeclaredMethod(Type type, string name)
        {
            return type.GetMethod(name, BindingFlags.Instance | BindingFlags.Static
                | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        }
    }
}

namespace UnityEngine
{
    public static class Time
    {
        public static float unscaledTime = 100.0f;
    }
}

namespace Awaken.TG.MVC
{
    public static class World
    {
        private static readonly List<object> Models = new List<object>();
        public static CharacterLimitedLocations Registry;
        public static IEnumerable<T> All<T>() { return Models.OfType<T>(); }
        public static void Add(object model) { Models.Add(model); }
        public static void Remove(object model) { Models.Remove(model); }
        public static void Clear() { Models.Clear(); }
    }
}

namespace Awaken.TG.Main.Heroes.Stats
{
    public sealed class Stat
    {
        public int ModifiedInt;
        public struct StatChange
        {
            public Stat stat;
            public float value;
        }
    }
}

namespace Awaken.TG.Main.Heroes
{
    public sealed class Hero
    {
        public static Hero Current;
        public readonly HeroStats HeroStats = new HeroStats();
        public float ReservedMana;
    }
    public sealed class HeroStats
    {
        public readonly Stat SummonLimit = new Stat();
    }
}

namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    public class NpcHeroSummon : ICharacterLimitedLocation
    {
        public Hero Owner { get; private set; }
        public virtual CharacterLimitedLocationType Type => CharacterLimitedLocationType.HeroSummon;
        public readonly string Id;
        public readonly bool Managed;
        public readonly string Item;
        public readonly float Mana;
        public bool HasBeenDiscarded;
        public int DestroyCalls;
        public NpcHeroSummon(Hero owner, string id, bool managed, string item, float mana)
        {
            Owner = owner; Id = id; Managed = managed; Item = item; Mana = mana;
        }
        protected void OnInitialize() { SoulAndService.Hooks.Call("BeforeSummonInitialize", this); }
        protected void OnRestore() { SoulAndService.Hooks.Call("BeforeSummonRestore", this); }
        public void Initialize() { OnInitialize(); Owner.ReservedMana += Mana; }
        public void Restore() { OnRestore(); Owner.ReservedMana += Mana; }
        public virtual int LimitForCharacter(Hero owner)
        {
            object[] args = { this, owner.HeroStats.SummonLimit.ModifiedInt };
            SoulAndService.Hooks.Call("AfterLimitForCharacter", args);
            return (int)args[1];
        }
        public void Destroy()
        {
            if (HasBeenDiscarded)
            {
                throw new InvalidOperationException("Duplicate destruction: " + Id);
            }
            DestroyCalls++;
            HasBeenDiscarded = true;
            Owner.ReservedMana -= Mana;
            Awaken.TG.MVC.World.Registry.Unregister(this);
            Awaken.TG.MVC.World.Remove(this);
        }
    }
    public sealed class NpcHeroPetAlly : NpcHeroSummon
    {
        public NpcHeroPetAlly(Hero owner, string id) : base(owner, id, false, null, 0.0f) { }
        public override CharacterLimitedLocationType Type => CharacterLimitedLocationType.None;
        public override int LimitForCharacter(Hero owner) { return 1; }
    }
}

namespace Awaken.TG.Main.AI.Utils
{
    public enum CharacterLimitedLocationType { None, HeroSummon, NpcSummon }
    public interface ICharacterLimitedLocation
    {
        Hero Owner { get; }
        CharacterLimitedLocationType Type { get; }
        void Destroy();
        int LimitForCharacter(Hero owner);
    }
    public sealed class CharacterLimitedLocations
    {
        // Test-owned circular storage implements the observed native contracts.
        private sealed class CharacterLocations
        {
            public readonly Hero owner;
            private readonly CharacterLimitedLocationType _type;
            private ICharacterLimitedLocation[] _locations;
            private int _oldestIndex;
            private int _emptyCount;
            internal bool RemovalLock;
            internal int Count => _locations.Length - _emptyCount;
            internal CharacterLocations(ICharacterLimitedLocation first)
            {
                owner = first.Owner;
                _type = first.Type;
                _locations = new ICharacterLimitedLocation[first.LimitForCharacter(first.Owner)];
                _emptyCount = _locations.Length;
            }
            internal bool Owns(ICharacterLimitedLocation summon)
            {
                return owner == summon.Owner && _type == summon.Type;
            }
            internal List<ICharacterLimitedLocation> Read()
            {
                List<ICharacterLimitedLocation> result = new List<ICharacterLimitedLocation>();
                for (int offset = 0; offset < Count; offset++)
                {
                    result.Add(_locations[(_oldestIndex + offset) % _locations.Length]);
                }
                return result;
            }
            private void Write(List<ICharacterLimitedLocation> ordered, int capacity, int start = 0)
            {
                _locations = new ICharacterLimitedLocation[capacity];
                _emptyCount = capacity - ordered.Count;
                _oldestIndex = capacity == 0 ? 0 : start % capacity;
                for (int index = 0; index < ordered.Count; index++)
                {
                    _locations[(_oldestIndex + index) % capacity] = ordered[index];
                }
            }
            internal void Wrap(int start) { Write(Read(), _locations.Length, start); }
            private void LimitChanged(int capacity)
            {
                object[] args = { this, capacity };
                SoulAndService.Hooks.Call("BeforePhysicalLimitChanged", args);
                capacity = (int)args[1];
                if (capacity == _locations.Length) return;
                List<ICharacterLimitedLocation> newestFirst = Read();
                newestFirst.Reverse();
                RemovalLock = true;
                foreach (ICharacterLimitedLocation victim in newestFirst.Skip(capacity)) victim.Destroy();
                Write(newestFirst.Take(capacity).ToList(), capacity);
                RemovalLock = false;
            }
            private void AddLocation(ICharacterLimitedLocation summon)
            {
                if (!(bool)SoulAndService.Hooks.Call("BeforeAddLocation", this, summon)) return;
                List<ICharacterLimitedLocation> ordered = Read();
                if (ordered.Count == _locations.Length)
                {
                    ICharacterLimitedLocation victim = ordered[0];
                    ordered.RemoveAt(0);
                    RemovalLock = true;
                    victim.Destroy();
                    RemovalLock = false;
                }
                ordered.Add(summon);
                Write(ordered, _locations.Length);
            }
            private void RemoveLocation(ICharacterLimitedLocation summon)
            {
                List<ICharacterLimitedLocation> ordered = Read();
                if (!ordered.Remove(summon)) throw new InvalidOperationException("Missing native registry member.");
                Write(ordered, _locations.Length);
            }
        }

        private readonly List<CharacterLocations> _registered = new List<CharacterLocations>();
        public readonly List<int> Notifications = new List<int>();
        public IEnumerable<NpcHeroSummon> Members => _registered.SelectMany(registry => registry.Read()).Cast<NpcHeroSummon>();
        public void Register(ICharacterLimitedLocation summon)
        {
            CharacterLocations registry = _registered.FirstOrDefault(candidate => candidate.Owns(summon));
            if (registry == null)
            {
                registry = new CharacterLocations(summon);
                _registered.Add(registry);
            }
            typeof(CharacterLocations).GetMethod("AddLocation", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(registry, new object[] { summon });
            Notifications.Add(registry.Count);
        }
        public void Unregister(ICharacterLimitedLocation summon)
        {
            if (!(bool)SoulAndService.Hooks.Call("BeforeUnregister", summon)) return;
            CharacterLocations registry = _registered.FirstOrDefault(candidate => candidate.Owns(summon));
            if (registry == null || registry.RemovalLock) return;
            typeof(CharacterLocations).GetMethod("RemoveLocation", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(registry, new object[] { summon });
            Notifications.Add(registry.Count);
            if (registry.Count == 0) _registered.Remove(registry);
        }
        private void HeroSummonLimitChanged(Stat.StatChange change)
        {
            if (!(bool)SoulAndService.Hooks.Call("BeforeHeroSummonLimitChanged", this, change)) return;
            CharacterLocations first = _registered.FirstOrDefault(registry => registry.owner == Hero.Current);
            if (first != null)
            {
                typeof(CharacterLocations).GetMethod("LimitChanged", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(first, new object[] { change.stat.ModifiedInt });
            }
        }
        public void ChangeLimit(int limit)
        {
            Stat stat = Hero.Current.HeroStats.SummonLimit;
            float difference = limit - stat.ModifiedInt;
            stat.ModifiedInt = limit;
            HeroSummonLimitChanged(new Stat.StatChange { stat = stat, value = difference });
        }
        private void AttachLimitsAfterAllStateChangesAreApplied() { }
        public void Attach(IEnumerable<NpcHeroSummon> summons, bool fail = false)
        {
            object[] state = { false };
            SoulAndService.Hooks.Call("BeforeAttachLimits", state);
            Exception failure = null;
            try
            {
                foreach (NpcHeroSummon summon in summons) Register(summon);
                if (fail) throw new InvalidOperationException("Fixture attach failure.");
            }
            catch (Exception exception)
            {
                failure = exception;
                throw;
            }
            finally
            {
                SoulAndService.Hooks.Call("AfterAttachLimits", failure, state[0]);
            }
        }
        public void WrapStorage(int start)
        {
            foreach (CharacterLocations registry in _registered) registry.Wrap(start);
        }
        public bool CanCast(string item, int itemCap)
        {
            bool nativeResult = Awaken.TG.MVC.World.All<NpcHeroSummon>().Count(summon => summon.Item == item) < itemCap;
            object[] args = { nativeResult };
            SoulAndService.Hooks.Call("AfterCanSpawnSummon", args);
            return (bool)args[0];
        }
    }
}

namespace Awaken.TG.Main.Skills.Units.Variables
{
    public sealed class SkillHeroSummonsLimit
    {
        private void Definition()
        {
            int maximum = 1;
            Func<int> first = () => maximum;
            Func<object, bool> second = flow => maximum > 0;
            GC.KeepAlive(first);
            GC.KeepAlive(second);
        }
    }
}
