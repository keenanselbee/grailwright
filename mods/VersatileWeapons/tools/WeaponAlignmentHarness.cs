using System;

namespace VersatileWeaponsWeaponAlignmentTests
{
    public struct Vector3
    {
        public float x, y, z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public static Vector3 operator +(Vector3 a, Vector3 b)
        {
            return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        }

        public static Vector3 operator -(Vector3 a, Vector3 b)
        {
            return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        }

        public float sqrMagnitude { get { return x * x + y * y + z * z; } }

        public static bool operator ==(Vector3 a, Vector3 b)
        {
            return (a - b).sqrMagnitude < 0.00000001f;
        }

        public static bool operator !=(Vector3 a, Vector3 b)
        {
            return !(a == b);
        }

        public override bool Equals(object other)
        {
            return other is Vector3 && this == (Vector3)other;
        }

        public override int GetHashCode()
        {
            return x.GetHashCode() ^ y.GetHashCode() ^ z.GetHashCode();
        }
    }

    public struct Quaternion
    {
        public bool QuarterTurn;

        public static bool operator ==(Quaternion a, Quaternion b)
        {
            return a.QuarterTurn == b.QuarterTurn;
        }

        public static bool operator !=(Quaternion a, Quaternion b)
        {
            return !(a == b);
        }

        public override bool Equals(object other)
        {
            return other is Quaternion && this == (Quaternion)other;
        }

        public override int GetHashCode()
        {
            return QuarterTurn.GetHashCode();
        }

        public static Vector3 operator *(Quaternion rotation, Vector3 position)
        {
            return rotation.QuarterTurn
                ? new Vector3(-position.y, position.x, position.z)
                : position;
        }
    }

    public static class Mathf
    {
        public static bool Approximately(float a, float b)
        {
            return Math.Abs(a - b) < 0.000001f;
        }
    }

    public sealed class Transform
    {
        public Transform parent;
        public Vector3 localPosition;
        public Quaternion localRotation;
    }

    public sealed class Template
    {
        public bool IsSword, IsBlunt, IsAxe;
    }

    public sealed class Item
    {
        public Template Template;
        public bool TwoHanded = true;
    }

    public sealed class CharacterHand
    {
        public Item Item;
        public Transform transform;
        public bool IsHidden, IsLoadingAnimator;
    }

    public sealed class Hero
    {
        public static Hero Current;
        public static bool TppActive;
        public bool IsAlive = true;
        public bool IsWeaponEquipped = true;
        public Transform MainHand = new Transform();
        public Transform OffHand = new Transform();
        public CharacterHand Weapon;
    }

    public sealed class ConfigEntry<T>
    {
        public T Value;

        public ConfigEntry(T value)
        {
            Value = value;
        }
    }

    public sealed class Plugin
    {
        private ConfigEntry<bool> _enabled = new ConfigEntry<bool>(true);
        private ConfigEntry<float> _oneHandedSwordPositionY = new ConfigEntry<float>(0.02f);
        private ConfigEntry<float> _oneHandedMacePositionY = new ConfigEntry<float>(-0.35f);
        private ConfigEntry<float> _oneHandedAxePositionY = new ConfigEntry<float>(-0.35f);
        private ConfigEntry<float> _thirdPersonOneHandedSwordPositionY = new ConfigEntry<float>(0.02f);
        private ConfigEntry<float> _thirdPersonOneHandedMacePositionY = new ConfigEntry<float>(-0.35f);
        private ConfigEntry<float> _thirdPersonOneHandedAxePositionY = new ConfigEntry<float>(-0.35f);
        private Transform _adjustedWeaponTransform;
        private Transform _adjustedWeaponParent;
        private Vector3 _originalWeaponLocalPosition;
        private Quaternion _originalWeaponLocalRotation;
        private Vector3 _appliedWeaponLocalPosition;
        private static int _checks;

        private static CharacterHand FindNativeOneHandedGripWeapon(Hero hero)
        {
            return hero == null ? null : hero.Weapon;
        }

        private bool IsUsingTwoHandedGrip(Item item)
        {
            return item != null && item.TwoHanded;
        }

        private static void LogDiagnostic(string message)
        {
        }

        // PRODUCTION_ALIGNMENT_METHODS

        private static void Check(string description, bool condition)
        {
            if (!condition)
            {
                throw new Exception(description);
            }

            _checks++;
        }

        private static CharacterHand Weapon(Hero hero, int family, Vector3 baseline)
        {
            return new CharacterHand
            {
                Item = new Item
                {
                    Template = new Template
                    {
                        IsSword = family == 0,
                        IsBlunt = family == 1,
                        IsAxe = family == 2
                    }
                },
                transform = new Transform
                {
                    parent = hero.MainHand,
                    localPosition = baseline,
                    localRotation = new Quaternion { QuarterTurn = true }
                }
            };
        }

        private static void CheckPosition(string description, Vector3 expected, CharacterHand weapon)
        {
            Check(description, expected == weapon.transform.localPosition);
        }

        public static string Run()
        {
            _checks = 0;
            Vector3 baseline = new Vector3(1.0f, 2.0f, 3.0f);
            float[] first = { 0.11f, -0.22f, -0.33f };
            float[] third = { 0.44f, -0.55f, -0.66f };
            for (int perspective = 0; perspective < 2; perspective++)
            {
                for (int family = 0; family < 3; family++)
                {
                    Plugin plugin = new Plugin();
                    plugin._oneHandedSwordPositionY.Value = first[0];
                    plugin._oneHandedMacePositionY.Value = first[1];
                    plugin._oneHandedAxePositionY.Value = first[2];
                    plugin._thirdPersonOneHandedSwordPositionY.Value = third[0];
                    plugin._thirdPersonOneHandedMacePositionY.Value = third[1];
                    plugin._thirdPersonOneHandedAxePositionY.Value = third[2];
                    Hero hero = new Hero();
                    Hero.Current = hero;
                    Hero.TppActive = perspective == 1;
                    hero.Weapon = Weapon(hero, family, baseline);
                    float correction = perspective == 1 ? third[family] : first[family];
                    Vector3 expected = baseline + new Vector3(-correction, 0, 0);
                    plugin.UpdateWeaponPosition();
                    CheckPosition("Each family selects only its active perspective setting", expected, hero.Weapon);
                    for (int frame = 0; frame < 20; frame++)
                    {
                        plugin.UpdateWeaponPosition();
                    }
                    CheckPosition("Repeated updates do not accumulate the local-axis correction", expected, hero.Weapon);
                    plugin.RestoreWeaponPosition();
                    CheckPosition("Restore returns the original local pose", baseline, hero.Weapon);
                }
            }

            Plugin lifecycle = new Plugin();
            Hero current = new Hero();
            Hero.Current = current;
            Hero.TppActive = false;
            CharacterHand original = Weapon(current, 0, baseline);
            current.Weapon = original;
            lifecycle.UpdateWeaponPosition();
            lifecycle._oneHandedSwordPositionY.Value = 0;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Zero disables and restores alignment", baseline, original);
            lifecycle._oneHandedSwordPositionY.Value = 0.02f;
            lifecycle.UpdateWeaponPosition();
            lifecycle._enabled.Value = false;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Disabling restores alignment", baseline, original);
            lifecycle._enabled.Value = true;
            lifecycle.UpdateWeaponPosition();
            original.Item.TwoHanded = false;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Returning to one-handed grip restores alignment", baseline, original);
            original.Item.TwoHanded = true;
            lifecycle.UpdateWeaponPosition();
            Hero.TppActive = true;
            lifecycle._thirdPersonOneHandedSwordPositionY.Value = 0.19f;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Same-view perspective swap selects its independent correction without accumulation",
                baseline + new Vector3(-0.19f, 0, 0), original);
            CharacterHand replacement = Weapon(current, 1, new Vector3(4, 5, 6));
            current.Weapon = replacement;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Weapon/view replacement restores the previous view", baseline, original);
            CheckPosition("Weapon/view replacement captures its own baseline",
                new Vector3(4.35f, 5, 6), replacement);
            Hero.TppActive = false;
            current.Weapon = original;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Perspective view replacement restores the outgoing view", new Vector3(4, 5, 6), replacement);
            CheckPosition("Perspective view replacement reapplies the incoming correction",
                baseline + new Vector3(-0.02f, 0, 0), original);

            Vector3 animatedBaseline = new Vector3(2, 3, 4);
            original.transform.localPosition = animatedBaseline;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("A refreshed animator pose becomes the baseline without reusing stale coordinates",
                animatedBaseline + new Vector3(-0.02f, 0, 0), original);
            original.IsLoadingAnimator = true;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Animator loading releases the correction", animatedBaseline, original);
            original.IsLoadingAnimator = false;
            lifecycle.UpdateWeaponPosition();
            original.Item.Template = new Template();
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Unsupported weapon families release the correction", animatedBaseline, original);
            original.Item.Template.IsSword = true;
            lifecycle.UpdateWeaponPosition();
            current.Weapon = null;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Unequipping restores the previous weapon view", animatedBaseline, original);
            current.Weapon = original;
            lifecycle.UpdateWeaponPosition();

            Vector3 sheath = new Vector3(8, 9, 10);
            Transform externalParent = new Transform();
            original.transform.parent = externalParent;
            original.transform.localPosition = sheath;
            original.IsHidden = true;
            current.IsWeaponEquipped = false;
            lifecycle.UpdateWeaponPosition();
            lifecycle.RestoreWeaponPosition();
            CheckPosition("Sheathing and explicit restore preserve the external socket pose", sheath, original);
            Check("Alignment never reparents an external socket", original.transform.parent == externalParent);
            original.IsHidden = false;
            current.IsWeaponEquipped = true;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Visible externally reparented view is not claimed as an alignment baseline", sheath, original);
            original.transform.parent = current.MainHand;
            original.transform.localPosition = baseline;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("Redraw captures the regular hand pose", baseline + new Vector3(-0.02f, 0, 0), original);
            original.transform.localPosition = sheath;
            lifecycle._enabled.Value = false;
            lifecycle.UpdateWeaponPosition();
            CheckPosition("A newer externally written local pose is preserved on disable", sheath, original);

            return "Versatile Weapons weapon-alignment executable checks passed: " + _checks + ".";
        }
    }
}
