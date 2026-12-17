using System;
using System.Collections.Generic;
using Awaken.TG.Main.AI.SummonsAndAllies;
using Awaken.TG.Main.AI.Utils;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.General.StatTypes;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Stats;
using BepInEx.Configuration;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        public static SteelAndBonePlugin Instance;
        internal ConfigEntry<bool> _enabled = new ConfigEntry<bool>(true);
        internal ConfigEntry<bool> _difficultyModifiersEnabled = new ConfigEntry<bool>(true);
        private ConfigFile Config = new ConfigFile();
        private static object ConfigUi(params object[] values) { return new object(); }
        private void PatchOptionalPostfix(params object[] values) { }

        // PRODUCTION_GATE_METHODS

        internal void Initialize() { BindCampaignCombatOptions(); }
        internal void Configure(float incoming = 1.25f, float outgoing = 0.85f, float stamina = 1.1f)
        {
            _ownedSummonIncomingMultiplier.Value = incoming;
            _ownedSummonOutgoingMultiplier.Value = outgoing;
            _enemyStaminaRegenerationMultiplier.Value = stamina;
        }
        internal float DamageResult(Damage damage, float modifier)
        { ApplyOwnedSummonDamageOptions(damage, ref modifier); return modifier; }
        internal static float Regeneration(Stat stat, float result)
        { CampaignEnemyRegenerationPatch.Postfix(stat, ref result); return result; }
    }

    public static class CampaignCombatOptionsHarness
    {
        public static void Run()
        {
            TestSummonDamage();
            TestHostileRegeneration();
            Console.WriteLine("Steel and Bone campaign combat options executable regressions passed.");
        }
        private static SteelAndBonePlugin Setup()
        {
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            Hero.Current = new Hero();
            var plugin = new SteelAndBonePlugin();
            plugin.Initialize();
            SteelAndBonePlugin.Instance = plugin;
            return plugin;
        }
        private static NpcElement Root(Hero owner, CharacterLimitedLocationType type = CharacterLimitedLocationType.HeroSummon)
        {
            var npc = new NpcElement();
            npc.Elements.Add(new NpcHeroSummon { Owner = owner, Type = type });
            return npc;
        }
        private static NpcElement Child(NpcElement owner)
        {
            var npc = new NpcElement();
            npc.Elements.Add(new NpcAISummon { Owner = owner });
            return npc;
        }
        private static Damage Hit(object dealer, object target, object projectileOwner = null)
        {
            return new Damage { DamageDealerPure = dealer, TargetPure = target,
                Projectile = projectileOwner == null ? null : new Projectile { Owner = projectileOwner }, PoiseDamage = 44f };
        }
        private static void TestSummonDamage()
        {
            var plugin = Setup();
            var enemy = new NpcElement { Hostile = true };
            var ally = new NpcElement();
            var root = Root(Hero.Current);
            var child = Child(root);
            var grandchild = Child(child);
            var incoming = Hit(enemy, root, enemy);
            var outgoing = Hit(root, enemy, root);
            Equal(2f, plugin.DamageResult(incoming, 2f), "bound incoming default is neutral");
            Equal(2f, plugin.DamageResult(outgoing, 2f), "bound outgoing default is neutral");
            plugin.Configure();
            Equal(2.5f, plugin.DamageResult(incoming, 2f), "hostile hit on owned summon scales once despite duplicate projectile owner");
            Equal(1.7f, plugin.DamageResult(outgoing, 2f), "owned hit on hostile scales once despite duplicate projectile owner");
            Equal(44f, incoming.PoiseDamage, "incoming option leaves poise damage unchanged");
            Equal(44f, outgoing.PoiseDamage, "outgoing option leaves poise damage unchanged");
            foreach (NpcElement owned in new[] { root, child, grandchild })
            {
                Equal(2.5f, plugin.DamageResult(Hit(enemy, owned), 2f), "native owner chain incoming");
                Equal(1.7f, plugin.DamageResult(Hit(owned, enemy), 2f), "native owner chain outgoing");
                Equal(2.5f, plugin.DamageResult(Hit(null, owned, enemy), 2f), "hostile projectile owner incoming");
                Equal(1.7f, plugin.DamageResult(Hit(null, enemy, owned), 2f), "owned projectile owner outgoing");
            }
            Equal(2f, plugin.DamageResult(Hit(Hero.Current, enemy), 2f), "direct hero outgoing untouched");
            Equal(2f, plugin.DamageResult(Hit(enemy, Hero.Current), 2f), "direct hero incoming untouched");
            Equal(2f, plugin.DamageResult(Hit(Hero.Current, root), 2f), "hero hitting summon untouched");
            Equal(2f, plugin.DamageResult(Hit(ally, enemy), 2f), "unrelated ally outgoing untouched");
            Equal(2f, plugin.DamageResult(Hit(enemy, ally), 2f), "unrelated ally incoming untouched");
            Equal(2f, plugin.DamageResult(Hit(root, ally), 2f), "owned summon hitting nonhostile untouched");
            Equal(2f, plugin.DamageResult(Hit(ally, root), 2f), "nonhostile hitting owned summon untouched");
            Equal(2f, plugin.DamageResult(Hit(root, child), 2f), "owned summon versus owned summon untouched");
            root.Hostile = true;
            Equal(2f, plugin.DamageResult(Hit(root, child), 2f), "ownership excludes even hostile-flagged summon from hostile category");
            root.Hostile = false;
            foreach (NpcElement notOwned in new[] { Root(new Hero()), Root(Hero.Current, CharacterLimitedLocationType.Pet), new NpcElement() })
            {
                Equal(2f, plugin.DamageResult(Hit(notOwned, enemy), 2f), "wrong owner or summon type outgoing untouched");
                Equal(2f, plugin.DamageResult(Hit(enemy, notOwned), 2f), "wrong owner or summon type incoming untouched");
            }
            var cycle = Child(null);
            cycle.TryGetElement<NpcAISummon>().Owner = cycle;
            Equal(2f, plugin.DamageResult(Hit(cycle, enemy), 2f), "cyclic ownership rejected");
            Equal(2f, plugin.DamageResult(null, 2f), "missing damage untouched");
            Equal(2f, plugin.DamageResult(Hit(null, root), 2f), "unattributed damage untouched");
            Equal(2f, plugin.DamageResult(Hit(root, null), 2f), "missing target untouched");
            enemy.Hostile = false;
            Equal(2f, plugin.DamageResult(outgoing, 2f), "live hostility change immediately stops scaling");
            enemy.Hostile = true;
            enemy.IsAlive = false;
            Equal(2f, plugin.DamageResult(incoming, 2f), "dead hostile dealer rejected");
            Equal(2f, plugin.DamageResult(outgoing, 2f), "dead hostile target rejected");
            enemy.IsAlive = true;
            enemy.HasBeenDiscarded = true;
            Equal(2f, plugin.DamageResult(outgoing, 2f), "discarded hostile rejected");
            enemy.HasBeenDiscarded = false;
            root.IsAlive = false;
            Equal(2f, plugin.DamageResult(Hit(null, enemy, root), 2f), "projectile from dead owner follows live ownership boundary");
            Equal(2f, plugin.DamageResult(Hit(grandchild, enemy), 2f), "dead parent breaks child ownership chain");
            root.IsAlive = true;
            root.TryGetElement<NpcHeroSummon>().HasBeenDiscarded = true;
            Equal(2f, plugin.DamageResult(outgoing, 2f), "discarded summon element rejected");
            root.TryGetElement<NpcHeroSummon>().HasBeenDiscarded = false;
            foreach (ConfigEntry<bool> gate in new[] { plugin._enabled, plugin._difficultyModifiersEnabled })
            {
                gate.Value = false;
                Equal(2f, plugin.DamageResult(incoming, 2f), "disabled incoming untouched");
                Equal(2f, plugin.DamageResult(outgoing, 2f), "disabled outgoing untouched");
                gate.Value = true;
            }
            Grailwright.Shared.BorrowedHeroContext.IsActive = true;
            Equal(2f, plugin.DamageResult(incoming, 2f), "borrowed incoming untouched");
            Equal(2f, plugin.DamageResult(outgoing, 2f), "borrowed outgoing untouched");
            Grailwright.Shared.BorrowedHeroContext.IsActive = false;
            Hero.Current = null;
            Equal(2f, plugin.DamageResult(incoming, 2f), "missing hero incoming untouched");
            Equal(2f, plugin.DamageResult(outgoing, 2f), "missing hero outgoing untouched");
        }
        private static void TestHostileRegeneration()
        {
            var plugin = Setup();
            var enemy = new NpcElement { Hostile = true };
            foreach (CharacterStatType type in new[] { CharacterStatType.StaminaRegen, CharacterStatType.ManaRegen, CharacterStatType.ManaRegenPercentage })
                Equal(10f, SteelAndBonePlugin.Regeneration(new Stat(enemy, type, 10f), 10f), "bound recovery default neutral");
            plugin.Configure();
            foreach (CharacterStatType type in new[] { CharacterStatType.StaminaRegen, CharacterStatType.ManaRegen, CharacterStatType.ManaRegenPercentage })
            {
                float expected = type == CharacterStatType.StaminaRegen ? 11f : 10f;
                var stat = new Stat(enemy, type, 10f);
                Equal(expected, SteelAndBonePlugin.Regeneration(stat, 10f), "only positive hostile stamina regeneration scales; mana remains native");
                Equal(expected, SteelAndBonePlugin.Regeneration(stat, 10f), "repeated stat reads do not compound");
                Equal(10f, stat.BaseValue, "saved regeneration backing value unchanged");
                foreach (float value in new[] { 0f, -3f })
                    Equal(value, SteelAndBonePlugin.Regeneration(stat, value), "zero or negative recovery untouched");
                foreach (object owner in new object[] { Hero.Current, new NpcElement(), Root(Hero.Current), Child(Root(Hero.Current)), null })
                    Equal(10f, SteelAndBonePlugin.Regeneration(new Stat(owner, type, 10f), 10f), "nonhostile or non-NPC recovery untouched");
                enemy.Hostile = false;
                Equal(10f, SteelAndBonePlugin.Regeneration(stat, 10f), "changed faction reevaluated at read");
                enemy.Hostile = true;
                enemy.IsAlive = false;
                Equal(10f, SteelAndBonePlugin.Regeneration(stat, 10f), "dead hostile recovery untouched");
                enemy.IsAlive = true;
                enemy.HasBeenDiscarded = true;
                Equal(10f, SteelAndBonePlugin.Regeneration(stat, 10f), "discarded hostile recovery untouched");
                enemy.HasBeenDiscarded = false;
                foreach (Action disable in new Action[] {
                    () => plugin._enabled.Value = false,
                    () => plugin._difficultyModifiersEnabled.Value = false,
                    () => Grailwright.Shared.BorrowedHeroContext.IsActive = true,
                    () => SteelAndBonePlugin.Instance = null })
                {
                    disable();
                    Equal(10f, SteelAndBonePlugin.Regeneration(stat, 10f), "disabled/borrowed/missing plugin recovery untouched");
                    plugin._enabled.Value = true;
                    plugin._difficultyModifiersEnabled.Value = true;
                    Grailwright.Shared.BorrowedHeroContext.IsActive = false;
                    SteelAndBonePlugin.Instance = plugin;
                }
            }
            Equal(10f, SteelAndBonePlugin.Regeneration(new Stat(enemy, CharacterStatType.HealthRegen, 10f), 10f), "unrelated hostile stat untouched");
            var hostileOwned = Root(Hero.Current);
            hostileOwned.Hostile = true;
            Equal(10f, SteelAndBonePlugin.Regeneration(new Stat(hostileOwned, CharacterStatType.StaminaRegen, 10f), 10f), "hero ownership wins over hostile flag");
            Equal(0.025f, SteelAndBonePlugin.Regeneration(new Stat(enemy, CharacterStatType.ManaRegenPercentage, 0.025f), 0.025f), "percentage mana regeneration remains native");
            Hero.Current = null;
            Equal(10f, SteelAndBonePlugin.Regeneration(new Stat(enemy, CharacterStatType.StaminaRegen, 10f), 10f), "missing hero recovery untouched");
        }
        private static void Equal(float expected, float actual, string message)
        {
            if (float.IsNaN(actual) || Math.Abs(expected - actual) > 0.0001f)
                throw new InvalidOperationException(message + ": expected " + expected + ", got " + actual);
        }
    }
}
namespace BepInEx.Configuration
{
    public sealed class ConfigEntry<T> { public T Value; public ConfigEntry(T value) { Value = value; } }
    public sealed class AcceptableValueRange<T> { public AcceptableValueRange(T minimum, T maximum) { } }
    public sealed class ConfigFile { public ConfigEntry<T> Bind<T>(string section, string key, T value, object description) { return new ConfigEntry<T>(value); } }
}
namespace HarmonyLib { public static class AccessTools { public static System.Reflection.MethodInfo PropertyGetter(Type type, string name) { return type.GetProperty(name).GetMethod; } } }
namespace Grailwright.Shared { internal static class BorrowedHeroContext { internal static bool IsActive; } }
namespace Awaken.TG.Main.Heroes { public sealed class Hero { public static Hero Current; } }
namespace Awaken.TG.Main.General.StatTypes { public enum CharacterStatType { StaminaRegen, ManaRegen, ManaRegenPercentage, HealthRegen } }
namespace Awaken.TG.Main.Heroes.Stats
{
    public sealed class Stat
    {
        public object Owner;
        public CharacterStatType Type;
        public float BaseValue;
        public float ModifiedValue => BaseValue;
        public Stat(object owner, CharacterStatType type, float value) { Owner = owner; Type = type; BaseValue = value; }
    }
}
namespace Awaken.TG.Main.Fights.DamageInfo
{
    public sealed class Projectile { public object Owner; }
    public sealed class Damage { public object TargetPure; public object DamageDealerPure; public Projectile Projectile; public float PoiseDamage; }
}
namespace Awaken.TG.Main.Fights.NPCs
{
    public sealed class NpcElement
    {
        public bool IsAlive = true;
        public bool HasBeenDiscarded;
        public bool Hostile;
        public List<object> Elements = new List<object>();
        public T TryGetElement<T>() where T : class
        { foreach (object element in Elements) if (element is T match) return match; return null; }
    }
}
namespace Awaken.TG.Main.Fights.Factions { public static class WithFactionUtils { public static bool IsHostileToHero(NpcElement npc) { return npc.Hostile; } } }
namespace Awaken.TG.Main.AI.Utils { public enum CharacterLimitedLocationType { HeroSummon, NpcSummon, Pet } }
namespace Awaken.TG.Main.AI.SummonsAndAllies
{
    public interface INpcSummon { object Owner { get; } bool HasBeenDiscarded { get; } }
    public sealed class NpcHeroSummon : INpcSummon
    {
        public object Owner { get; set; }
        public bool HasBeenDiscarded { get; set; }
        public CharacterLimitedLocationType Type;
    }
    public sealed class NpcAISummon : INpcSummon
    {
        public object Owner { get; set; }
        public bool HasBeenDiscarded { get; set; }
    }
}
