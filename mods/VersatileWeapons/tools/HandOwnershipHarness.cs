using System;
using System.Collections.Generic;

namespace VersatileWeaponsOwnershipTests
{
    public sealed class EquipmentType
    {
        public static readonly EquipmentType Fists = new EquipmentType();
        public static readonly EquipmentType OneHanded = new EquipmentType();
        public static readonly EquipmentType Shield = new EquipmentType();
        public static readonly EquipmentType Magic = new EquipmentType();
        public static readonly EquipmentType Rod = new EquipmentType();
    }

    public enum WeaponRestriction { None, MainHand, OffHand, BothMainHands, AdditionalMainHand, AdditionalOffHand, BothAdditionalHands }
    public enum GripCombatMode { None, OneHanded, TwoHanded, DualWielding, OffHandMelee, OneHandedWithOffHandMelee }
    public class Model { public string ID; }
    public sealed class ItemTemplate { public bool IsPolearm, IsAxe, IsBlunt; }
    public sealed class Item : Model
    {
        public EquipmentType EquipmentType;
        public bool IsFists, IsDefaultFists;
        public WeaponRestriction Slot;
        public ItemTemplate Template = new ItemTemplate();
    }
    public class CharacterHandBase { public Item Item; public object Owner; }
    public sealed class CharacterHand : CharacterHandBase { }
    public sealed class Hero
    {
        public static Hero Current;
        public static bool TppActive;
        public Item MainHandItem, OffHandItem;
        public CharacterHandBase MainHandWeapon, OffHandWeapon;
    }
    public sealed class ARAssetReference
    {
        public string Address;
        public bool IsSet = true;
        public ARAssetReference(string address) { Address = address; }
    }
    public sealed class Asset
    {
        public ARAssetReference Value;
        public ARAssetReference Get() { return Value; }
    }
    public sealed class GameConstants
    {
        public Asset defaultMeleeOffHand = new Asset { Value = new ARAssetReference("off-FPP") };
        public Asset defaultMeleeOffHandTpp = new Asset { Value = new ARAssetReference("off-TPP") };
    }
    public sealed class GripMemoryRecord { public string OwnerHand, WeaponId, PairedItemId; }

    public sealed class Plugin
    {
        public static Plugin Instance = new Plugin();
        private static CharacterHand _active;
        private static bool _twoHanded;
        private static int _checks;
        private static readonly string[] OneHandedLayers = { "1H_MainHand" };
        private static readonly string[] OffHandMeleeLayers = { "Magic_MeleeOffHand" };
        private const string OneHandedSwordFppAddress = "sword-FPP", OneHandedSwordTppAddress = "sword-TPP";
        private const string OneHandedAxeFppAddress = "axe-FPP", OneHandedBluntFppAddress = "blunt-FPP";
        private const string OneHandedPolearmFppAddress = "pole-FPP", OneHandedPolearmTppAddress = "pole-TPP";

        public bool IsUsingTwoHandedGrip(Item item)
        {
            return _twoHanded && _active != null && ReferenceEquals(item, _active.Item);
        }
        private static CharacterHandBase GetActiveTwoHandedGripWeapon(Hero hero)
        {
            return _twoHanded ? _active : null;
        }
        private static Item GetActiveTwoHandedGripItem(Hero hero)
        {
            return _twoHanded && _active != null ? _active.Item : null;
        }
        private static bool IsShield(Item item) { return item.EquipmentType == EquipmentType.Shield; }
        private static bool IsSupportedPairedHandItem(Item item) { return true; }
        private static GameConstants GetGameConstants() { return new GameConstants(); }

        // PRODUCTION_METHODS

        private static void Check(string description, bool condition)
        {
            if (!condition) { throw new Exception(description); }
            _checks++;
        }
        private static CharacterHand Hand(Hero hero, WeaponRestriction slot, string id)
        {
            return new CharacterHand
            {
                Owner = hero,
                Item = new Item { ID = id, EquipmentType = EquipmentType.OneHanded, Slot = slot }
            };
        }
        private static bool NativeMatch(WeaponRestriction restriction, CharacterHandBase hand)
        {
            if (restriction == WeaponRestriction.None) { return true; }
            if (hand == null || hand.Item == null) { return false; }
            WeaponRestriction slot = hand.Item.Slot;
            if (restriction == WeaponRestriction.BothMainHands)
            {
                return slot == WeaponRestriction.MainHand || slot == WeaponRestriction.OffHand;
            }
            if (restriction == WeaponRestriction.BothAdditionalHands)
            {
                return slot == WeaponRestriction.AdditionalMainHand || slot == WeaponRestriction.AdditionalOffHand;
            }
            return restriction == slot;
        }
        private static bool Match(WeaponRestriction restriction, CharacterHandBase hand)
        {
            bool result = NativeMatch(restriction, hand);
            RestrictionPatch.Apply(restriction, hand, ref result);
            return result;
        }

        public static string Run()
        {
            _checks = 0;
            Hero hero = new Hero();
            Hero.Current = hero;
            CharacterHand weapon = Hand(hero, WeaponRestriction.MainHand, "greatweapon");
            hero.MainHandItem = hero.OffHandItem = weapon.Item;
            hero.MainHandWeapon = hero.OffHandWeapon = weapon;
            _active = weapon;
            _twoHanded = true;
            Check("Mirrored loadout has main-hand ownership", GetGripOwnerHand(hero, weapon) == "M");
            Check("Mirrored loadout is not an offhand grip", GetActiveOffHandTwoHandedGripWeapon(hero) == null);
            Check("Mirrored active weapon is never suppressed", !IsMainHandSuppressed() && !IsOffHandSuppressed());
            Check("Mirrored weapon accepts native attack restriction", Match(WeaponRestriction.MainHand, weapon));
            Check("Mirrored slot is logically unpaired", GetPairedItem(hero, weapon.Item) == null);
            CharacterHand npc = Hand(null, WeaponRestriction.MainHand, "npc");
            npc.Owner = new object();
            Check("NPC attacks survive mirrored two-handed grip", Match(WeaponRestriction.MainHand, npc));
            GripMemoryRecord memory = new GripMemoryRecord { OwnerHand = "O", WeaponId = weapon.Item.ID, PairedItemId = String.Empty };
            Check("Old mirrored offhand memory is invalidated", !GripMemoryRecordMatchesCurrentEquipment(hero, memory));
            memory.OwnerHand = "M";
            Check("Canonical mirrored memory remains valid", GripMemoryRecordMatchesCurrentEquipment(hero, memory));

            _twoHanded = false;
            Check("Mirrored one-handed grip selects one melee FSM", GetGripCombatMode(hero, weapon) == GripCombatMode.OneHanded);
            Check("Mirrored weapon never supplies parallel offhand melee", !UsesParallelOffHandMeleeMode(hero, weapon));
            Check("Mirrored one-handed grip uses main-hand layer", GetOneHandedLayers(weapon)[0] == "1H_MainHand");
            for (int family = 0; family < 4; family++)
            {
                weapon.Item.Template = new ItemTemplate { IsAxe = family == 1, IsBlunt = family == 2, IsPolearm = family == 3 };
                foreach (bool thirdPerson in new[] { false, true })
                {
                    Hero.TppActive = thirdPerson;
                    string expected = thirdPerson ? (family == 3 ? "pole-TPP" : "sword-TPP")
                        : new[] { "sword-FPP", "axe-FPP", "blunt-FPP", "pole-FPP" }[family];
                    Check("Mirrored family/perspective controller " + family + "/" + thirdPerson,
                        CreateOneHandedWeaponController(weapon, null).Address == expected);
                }
            }

            CharacterHand off = Hand(hero, WeaponRestriction.OffHand, "second-greatweapon");
            off.Item.Template = weapon.Item.Template;
            hero.OffHandItem = off.Item;
            hero.OffHandWeapon = off;
            Check("Distinct items sharing a template retain dual wield", GetGripCombatMode(hero, weapon) == GripCombatMode.DualWielding);
            Check("Changed pair invalidates old memory", !GripMemoryRecordMatchesCurrentEquipment(hero, memory));
            _twoHanded = true;
            Check("Main-hand grip suppresses only its distinct pair", !IsMainHandSuppressed() && IsOffHandSuppressed());

            hero.MainHandItem.EquipmentType = EquipmentType.Magic;
            _active = off;
            Check("Genuine offhand grip is recognized", ReferenceEquals(GetActiveOffHandTwoHandedGripWeapon(hero), off));
            Check("Offhand grip suppresses only main hand", IsMainHandSuppressed() && !IsOffHandSuppressed());
            Check("Offhand player accepts unchanged native main-hand restriction", Match(WeaponRestriction.MainHand, off));
            Check("Current paired hand does not also attack", !Match(WeaponRestriction.MainHand, weapon));
            foreach (WeaponRestriction restriction in Enum.GetValues(typeof(WeaponRestriction)))
            {
                Check("NPC restriction remains native: " + restriction, Match(restriction, npc) == NativeMatch(restriction, npc));
                if (restriction != WeaponRestriction.MainHand)
                {
                    Check("Non-main restriction remains native: " + restriction, Match(restriction, off) == NativeMatch(restriction, off));
                }
            }
            CharacterHand stale = Hand(hero, WeaponRestriction.MainHand, "stale");
            Check("Stale player views keep native matching", Match(WeaponRestriction.MainHand, stale));
            bool falseResult = false;
            RestrictionPatch.Apply(WeaponRestriction.MainHand, npc, ref falseResult);
            Check("NPC native rejection is preserved", !falseResult);
            bool nullResult = true;
            RestrictionPatch.Apply(WeaponRestriction.MainHand, null, ref nullResult);
            Check("Null-hand result is untouched", nullResult);
            memory = new GripMemoryRecord { OwnerHand = "O", WeaponId = off.Item.ID, PairedItemId = weapon.Item.ID };
            Check("Genuine offhand memory remains valid", GripMemoryRecordMatchesCurrentEquipment(hero, memory));

            _twoHanded = false;
            Check("Offhand one-handed FSM is retained", GetGripCombatMode(hero, off) == GripCombatMode.OffHandMelee);
            Check("Offhand one-handed layer is retained", GetOneHandedLayers(off)[0] == "Magic_MeleeOffHand");
            foreach (bool thirdPerson in new[] { false, true })
            {
                Hero.TppActive = thirdPerson;
                Check("Offhand controller perspective " + thirdPerson,
                    CreateOneHandedWeaponController(off, null).Address == (thirdPerson ? "off-TPP" : "off-FPP"));
            }
            Check("Inactive remap preserves main-hand attacks", Match(WeaponRestriction.MainHand, weapon));
            Check("Inactive remap preserves offhand attacks", Match(WeaponRestriction.OffHand, off));
            Check("Inactive remap suppresses neither hand", !IsMainHandSuppressed() && !IsOffHandSuppressed());
            Hero.Current = null;
            Check("Missing hero preserves NPC attacks", Match(WeaponRestriction.MainHand, npc));
            return "Versatile Weapons hand-ownership executable checks passed: " + _checks + ". Unity animation and physics require in-game verification.";
        }
    }

    public static class RestrictionPatch
    {
        // PRODUCTION_MATCHER

        public static void Apply(WeaponRestriction restriction, CharacterHandBase hand, ref bool result)
        {
            Postfix(restriction, hand, ref result);
        }
    }
}
