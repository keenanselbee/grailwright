using System;
using System.Collections.Generic;
using Awaken.TG.Main.Fights.DamageInfo;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Heroes;
using BepInEx.Configuration;

namespace SteelAndBone
{
    public partial class SteelAndBonePlugin
    {
        private readonly ConfigFile Config = new ConfigFile();
        private bool _enabled = true;
        private bool _difficultyEnabled = true;
        private bool _borrowedHero;
        private bool DifficultyModifiersAreEnabled() { return _enabled && _difficultyEnabled && !_borrowedHero; }
        private object ConfigUi(params object[] values) { return values; }
        private void RestorePreservedSetting(Grailwright.Shared.ConfigRecoveryCustomizationProfile profile,
            ConfigEntry<float> setting, ref int restoredCount, ref int clampedCount)
        {
            profile.Restored.Add(setting);
            restoredCount++;
        }
        private bool IsHeroDamageSource(object source, object hero)
        {
            Damage damage = (Damage)source;
            object dealer = damage.DamageDealerPure ?? damage.Projectile?.Owner;
            return ReferenceEquals(dealer, hero) || SummonOwnership.IsHeroOwned(dealer as NpcElement, (Hero)hero);
        }

        public static void RunWyrdspawnTests()
        {
            var plugin = new SteelAndBonePlugin();
            plugin.BindWyrdspawnBalance();
            Hero hero = Hero.Current = new Hero();
            var wyrd = new NpcElement { Template = new Template { GUID = "3c6f13e6f926144419a6756bbdf7f4f8" }, Hostile = true };
            var ally = new NpcElement { Owner = hero };
            var dependent = new NpcElement { Owner = ally };
            var foreign = new NpcElement { Hostile = true };
            var hit = new Damage { TargetPure = hero, DamageDealerPure = wyrd };
            Check(plugin, hit, 1f, "neutral defaults");
            plugin._damageFromWyrdspawnMultiplier.Value = 0.5f;
            plugin._damageToWyrdspawnMultiplier.Value = 2f;
            Check(plugin, hit, 0.5f, "incoming only, despite both controls active");
            hit.TargetPure = ally;
            Check(plugin, hit, 0.5f, "owned summon target");
            hit.TargetPure = dependent;
            Check(plugin, hit, 0.5f, "dependent owned summon target");
            hit.TargetPure = foreign;
            Check(plugin, hit, 1f, "foreign NPC target");
            hit.TargetPure = hero;
            hit.DamageDealerPure = null;
            hit.Projectile = new Projectile { Owner = wyrd };
            Check(plugin, hit, 0.5f, "incoming projectile owner");
            hit.Projectile = null;
            Check(plugin, hit, 1f, "unattributed incoming damage");
            hit.DamageDealerPure = wyrd;
            hit.Type = DamageType.Status;
            hit.IsDamageOverTime = true;
            Check(plugin, hit, 0.5f, "attributable status DoT");
            foreach (DamageType type in new[] { DamageType.Environment, DamageType.Interact, DamageType.Fall, DamageType.Trap })
            {
                hit.Type = type;
                Check(plugin, hit, 1f, "environment exclusion " + type);
            }
            hit.Type = DamageType.PhysicalHitSource;
            hit.IsDamageOverTime = false;
            plugin._enabled = false;
            Check(plugin, hit, 1f, "mod disabled");
            plugin._enabled = true;
            plugin._difficultyEnabled = false;
            Check(plugin, hit, 1f, "difficulty disabled");
            plugin._difficultyEnabled = true;
            plugin._borrowedHero = true;
            Check(plugin, hit, 1f, "borrowed hero");
            plugin._borrowedHero = false;

            hit.TargetPure = wyrd;
            hit.DamageDealerPure = hero;
            Check(plugin, hit, 2f, "hero outgoing");
            hit.DamageDealerPure = dependent;
            Check(plugin, hit, 2f, "owned dependent outgoing");
            hit.DamageDealerPure = null;
            hit.Projectile = new Projectile { Owner = hero };
            Check(plugin, hit, 2f, "hero projectile outgoing");
            hit.Projectile.Owner = dependent;
            Check(plugin, hit, 2f, "summon projectile outgoing");
            hit.Projectile = null;
            hit.DamageDealerPure = foreign;
            Check(plugin, hit, 1f, "foreign attacker");
            hit.DamageDealerPure = hero;
            foreach (string guid in new[] {
                "654d09671017a2c4287af8c7d14bb5c3", // Ice Trial
                "6cf057d557523c54d948b67ee276f47c", // Charred Conclave
                "cdfb9cd87635b154d920bf54e1e0929f", // challenge
                "4e6d2a7ead3099d41bf2f84b6d2f3017", // tutorial
                "843643575fa01ba4292e60afb9291fea", // Wyrdspirit location identity
                "NPCTemplate_EnemyMonster_T1_Wyrdspawn", "Wyrdspawn", "", null,
                "prefix3c6f13e6f926144419a6756bbdf7f4f8", "3c6f13e6f926144419a6756bbdf7f4f8-extra" })
            {
                wyrd.Template.GUID = guid;
                wyrd.Template.Name = "NPCTemplate_EnemyMonster_T1_Wyrdspawn";
                Check(plugin, hit, 1f, "exact identity exclusion " + guid);
            }
            foreach (string guid in new[] {
                "3c6f13e6f926144419a6756bbdf7f4f8", "15fd9e7cb719e1a4ba5213d81668b25f",
                "9a5f80c4ecacdfa4498ff46f80d8d9c8", "624bf72daf3544c4ab16672a60821470",
                "08fa854dcdd31b5438dc7d10d1df006d", "f4c58e6f1d112e345bf40bb721695f08",
                "b3a3e258ca9aeb749bc97fdfac77d5d0", "d8342f2ca8c101b4a9a40fc222c70367",
                "6f2218fc1f18aef429f3b0a88bd46bc2", "898a15dce07bc9143b88c7cd10519579" })
            {
                wyrd.Template.GUID = guid;
                Check(plugin, hit, 2f, "ordinary tier admitted " + guid);
            }
            wyrd.IsSummonOrAlly = true;
            Check(plugin, hit, 1f, "friendly or raised variant");
            wyrd.IsSummonOrAlly = false;
            wyrd.Owner = hero;
            Check(plugin, hit, 1f, "owned native template even with hostile faction");
            wyrd.Owner = null;
            wyrd.Hostile = false;
            Check(plugin, hit, 1f, "non-hostile ordinary template");
            wyrd.Hostile = true;
            wyrd.HasBeenDiscarded = true;
            Check(plugin, hit, 1f, "discarded actor");
            wyrd.HasBeenDiscarded = false;
            var profile = new Grailwright.Shared.ConfigRecoveryCustomizationProfile();
            int restored = 0, clamped = 0;
            plugin.RestoreWyrdspawnSettings(profile, ref restored, ref clamped);
            if (restored != 2 || !profile.Restored.Contains(plugin._damageFromWyrdspawnMultiplier)
                || !profile.Restored.Contains(plugin._damageToWyrdspawnMultiplier)) throw new Exception("Both durable settings must participate in recovery.");
            Console.WriteLine("Wyrdspawn balance executable regressions passed.");
        }

        private static void Check(SteelAndBonePlugin plugin, Damage damage, float expected, string label)
        {
            // Re-evaluating the same native damage object must not compound a cached
            // mutation or suppress fresh calculations; each modifier input is independent.
            for (int index = 0; index < 2; index++)
            {
                float value = 0.8f;
                plugin.ApplyWyrdspawnDamageOptions(damage, ref value);
                if (Math.Abs(value - 0.8f * expected) > 0.00001f) throw new Exception(label + ": " + value);
            }
        }
    }
    internal static class SummonOwnership
    {
        internal static bool IsHeroOwned(NpcElement npc, Hero hero)
        {
            for (int depth = 0; npc != null && depth < 8; depth++)
            {
                if (ReferenceEquals(npc.Owner, hero)) return true;
                npc = npc.Owner as NpcElement;
            }
            return false;
        }
    }
}
namespace Awaken.TG.Main.Heroes { public sealed class Hero { public static Hero Current; } }
namespace Awaken.TG.Main.Fights.NPCs
{
    public sealed class Template { public string GUID; public string Name; }
    public sealed class NpcElement { public Template Template; public bool Hostile; public bool HasBeenDiscarded; public bool IsSummonOrAlly; public object Owner; }
}
namespace Awaken.TG.Main.Fights.Factions
{
    public static class WithFactionUtils { public static bool IsHostileToHero(NpcElement npc) { return npc.Hostile; } }
}
namespace Awaken.TG.Main.Fights.DamageInfo
{
    public enum DamageType { PhysicalHitSource, MagicalHitSource, Status, Environment, Fall, Trap, Interact }
    public sealed class Projectile { public object Owner; }
    public sealed class Damage { public object TargetPure; public object DamageDealerPure; public Projectile Projectile; public DamageType Type; public bool IsDamageOverTime; }
}
namespace Grailwright.Shared { public sealed class ConfigRecoveryCustomizationProfile { public readonly List<object> Restored = new List<object>(); } }
namespace BepInEx.Configuration
{
    public sealed class ConfigEntry<T> { public T Value; }
    public sealed class AcceptableValueRange<T> { public AcceptableValueRange(T minimum, T maximum) { } }
    public sealed class ConfigFile
    {
        public ConfigEntry<T> Bind<T>(string section, string name, T value, object description) { return new ConfigEntry<T> { Value = value }; }
    }
}
