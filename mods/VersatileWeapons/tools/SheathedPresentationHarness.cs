using System;

namespace VersatileWeaponsSheathedPresentationTests
{
    public struct Vector3
    {
        public readonly string Value;

        public Vector3(string value)
        {
            Value = value;
        }

        public override bool Equals(object other)
        {
            return other is Vector3 && ((Vector3)other).Value == Value;
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : Value.GetHashCode();
        }
    }

    public struct Quaternion
    {
        public readonly string Value;

        public Quaternion(string value)
        {
            Value = value;
        }

        public override bool Equals(object other)
        {
            return other is Quaternion && ((Quaternion)other).Value == Value;
        }

        public override int GetHashCode()
        {
            return Value == null ? 0 : Value.GetHashCode();
        }
    }

    public sealed class Transform
    {
        public readonly string Name;
        public Transform parent;
        public Vector3 localPosition;
        public Quaternion localRotation;
        public Vector3 localScale;
        public int SetParentCalls;

        public Transform(string name)
        {
            Name = name;
        }

        public void SetParent(Transform newParent, bool worldPositionStays)
        {
            parent = newParent;
            SetParentCalls++;
        }
    }

    public sealed class Item { }

    public sealed class CharacterHandBase
    {
        public Item Item;
        public Transform transform;
        public bool IsHidden;
    }

    public sealed class Hero
    {
        public static Hero Current;
        public bool IsWeaponEquipped;
        public Transform MainHand;
        public Transform OffHand;
    }

    public sealed class Plugin
    {
        private static CharacterHandBase _active;
        private static bool _twoHanded;
        private static int _checks;

        private CharacterHandBase _offHandTwoHandedPresentationWeapon;
        private Transform _offHandTwoHandedPresentationOriginalParent;
        private Transform _offHandTwoHandedPresentationAppliedParent;
        private Vector3 _offHandTwoHandedPresentationLocalPosition;
        private Quaternion _offHandTwoHandedPresentationLocalRotation;
        private Vector3 _offHandTwoHandedPresentationLocalScale;

        private static CharacterHandBase GetActiveOffHandTwoHandedGripWeapon(Hero hero)
        {
            return _twoHanded ? _active : null;
        }

        private static bool IsOffHandGripWeapon(
            Hero hero,
            CharacterHandBase weapon)
        {
            return hero != null && ReferenceEquals(weapon, _active);
        }

        private static void LogDiagnostic(string message)
        {
        }

        // PRODUCTION_PRESENTATION_METHODS

        private static void Check(string description, bool condition)
        {
            if (!condition)
            {
                throw new Exception(description);
            }

            _checks++;
        }

        private static void CheckTransform(
            string description,
            Transform expectedParent,
            Vector3 expectedPosition,
            Quaternion expectedRotation,
            Vector3 expectedScale,
            Transform actual)
        {
            Check(description + " parent", ReferenceEquals(expectedParent, actual.parent));
            Check(description + " position", expectedPosition.Equals(actual.localPosition));
            Check(description + " rotation", expectedRotation.Equals(actual.localRotation));
            Check(description + " scale", expectedScale.Equals(actual.localScale));
        }

        private static CharacterHandBase Weapon(
            Transform parent,
            Vector3 position,
            Quaternion rotation,
            Vector3 scale)
        {
            return new CharacterHandBase
            {
                Item = new Item(),
                transform = new Transform("weapon")
                {
                    parent = parent,
                    localPosition = position,
                    localRotation = rotation,
                    localScale = scale
                }
            };
        }

        private void ResetPresentation()
        {
            _offHandTwoHandedPresentationWeapon = null;
            _offHandTwoHandedPresentationOriginalParent = null;
            _offHandTwoHandedPresentationAppliedParent = null;
            _offHandTwoHandedPresentationLocalPosition = new Vector3();
            _offHandTwoHandedPresentationLocalRotation = new Quaternion();
            _offHandTwoHandedPresentationLocalScale = new Vector3();
        }

        public static string Run()
        {
            _checks = 0;
            Transform main = new Transform("main");
            Transform off = new Transform("off");
            Transform body = new Transform("vsg-body");
            Vector3 baselinePosition = new Vector3("offhand-baseline-position");
            Quaternion baselineRotation = new Quaternion("offhand-baseline-rotation");
            Vector3 baselineScale = new Vector3("offhand-baseline-scale");
            Vector3 sheathPosition = new Vector3("vsg-sheath-position");
            Quaternion sheathRotation = new Quaternion("vsg-sheath-rotation");
            Vector3 sheathScale = new Vector3("vsg-sheath-scale");
            Hero hero = new Hero
            {
                IsWeaponEquipped = true,
                MainHand = main,
                OffHand = off
            };
            Hero.Current = hero;
            Plugin plugin = new Plugin();
            CharacterHandBase weapon = Weapon(
                off,
                baselinePosition,
                baselineRotation,
                baselineScale);
            _active = weapon;
            _twoHanded = true;

            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "Drawn offhand two-handed presentation uses the main-hand socket and baseline pose",
                main,
                baselinePosition,
                baselineRotation,
                baselineScale,
                weapon.transform);
            Check("VW records its actual main-hand parent", ReferenceEquals(
                plugin._offHandTwoHandedPresentationAppliedParent,
                main));

            // Animator reloads can hide a hand while the hero remains drawn.
            // The body socket is exclusively VSG's during that interval.
            weapon.IsHidden = true;
            weapon.transform.parent = body;
            weapon.transform.localPosition = sheathPosition;
            weapon.transform.localRotation = sheathRotation;
            weapon.transform.localScale = sheathScale;
            int callsBeforeHiddenReload = weapon.transform.SetParentCalls;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "A hidden animator reload while drawn preserves VSG's socket",
                body,
                sheathPosition,
                sheathRotation,
                sheathScale,
                weapon.transform);
            Check("A hidden animator reload does not reparent the view",
                weapon.transform.SetParentCalls == callsBeforeHiddenReload);
            weapon.IsHidden = false;
            weapon.transform.parent = main;
            weapon.transform.localPosition = baselinePosition;
            weapon.transform.localRotation = baselineRotation;
            weapon.transform.localScale = baselineScale;
            plugin.UpdateOffHandTwoHandedPresentation(hero);

            int callsBeforeSheath = weapon.transform.SetParentCalls;
            hero.IsWeaponEquipped = false;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            Check("Sheath start leaves the view at VW's main socket for the hide animation",
                ReferenceEquals(weapon.transform.parent, main));
            Check("Sheath start does not reparent the view", weapon.transform.SetParentCalls == callsBeforeSheath);

            weapon.IsHidden = true;
            weapon.transform.parent = body;
            weapon.transform.localPosition = sheathPosition;
            weapon.transform.localRotation = sheathRotation;
            weapon.transform.localScale = sheathScale;
            callsBeforeSheath = weapon.transform.SetParentCalls;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "Hidden VSG socket owns its sheathed view",
                body,
                sheathPosition,
                sheathRotation,
                sheathScale,
                weapon.transform);
            Check("Repeated updates do not overwrite a hidden VSG socket",
                weapon.transform.SetParentCalls == callsBeforeSheath);

            // VSG's recorded original parent is VW's main-hand socket. It
            // restores that parent before VW sees the drawn component again.
            weapon.IsHidden = false;
            hero.IsWeaponEquipped = true;
            weapon.transform.parent = main;
            weapon.transform.localPosition = baselinePosition;
            weapon.transform.localRotation = baselineRotation;
            weapon.transform.localScale = baselineScale;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "Redraw restores VW's main socket and original hand pose",
                main,
                baselinePosition,
                baselineRotation,
                baselineScale,
                weapon.transform);

            // A visible external parent is also outside VW's ownership. This
            // models a native or third-party refresh which has not yet restored
            // the regular hand socket.
            weapon.transform.parent = body;
            weapon.transform.localPosition = sheathPosition;
            weapon.transform.localRotation = sheathRotation;
            weapon.transform.localScale = sheathScale;
            callsBeforeSheath = weapon.transform.SetParentCalls;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "A visible external parent while drawn remains untouched",
                body,
                sheathPosition,
                sheathRotation,
                sheathScale,
                weapon.transform);
            Check("A visible external parent is not reclaimed by VW",
                weapon.transform.SetParentCalls == callsBeforeSheath);
            weapon.transform.parent = main;
            weapon.transform.localPosition = baselinePosition;
            weapon.transform.localRotation = baselineRotation;
            weapon.transform.localScale = baselineScale;
            plugin.UpdateOffHandTwoHandedPresentation(hero);

            _twoHanded = false;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "Leaving two-handed grip restores the original offhand socket and pose",
                off,
                baselinePosition,
                baselineRotation,
                baselineScale,
                weapon.transform);

            _twoHanded = true;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            weapon.IsHidden = true;
            hero.IsWeaponEquipped = false;
            weapon.transform.parent = body;
            weapon.transform.localPosition = sheathPosition;
            weapon.transform.localRotation = sheathRotation;
            weapon.transform.localScale = sheathScale;
            callsBeforeSheath = weapon.transform.SetParentCalls;
            plugin.RestoreOffHandTwoHandedPresentation();
            CheckTransform(
                "Direct restore while VSG owns the hidden view does not overwrite it",
                body,
                sheathPosition,
                sheathRotation,
                sheathScale,
                weapon.transform);
            Check("Restore stays pending while the view has an external parent",
                plugin._offHandTwoHandedPresentationWeapon != null
                    && weapon.transform.SetParentCalls == callsBeforeSheath);

            weapon.IsHidden = false;
            hero.IsWeaponEquipped = true;
            weapon.transform.parent = main;
            weapon.transform.localPosition = baselinePosition;
            weapon.transform.localRotation = baselineRotation;
            weapon.transform.localScale = baselineScale;
            plugin.RestoreOffHandTwoHandedPresentation();
            CheckTransform(
                "Pending restore completes once VSG redraws VW's applied parent",
                off,
                baselinePosition,
                baselineRotation,
                baselineScale,
                weapon.transform);

            plugin.ResetPresentation();
            Transform initialOff = new Transform("initial-off");
            hero.OffHand = initialOff;
            hero.IsWeaponEquipped = false;
            CharacterHandBase initiallySheathed = Weapon(
                body,
                sheathPosition,
                sheathRotation,
                sheathScale);
            initiallySheathed.IsHidden = true;
            _active = initiallySheathed;
            _twoHanded = true;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            Check("Initial sheathed discovery does not capture a VSG socket pose",
                plugin._offHandTwoHandedPresentationWeapon == null);
            CheckTransform(
                "Initial sheathed discovery leaves VSG's pose untouched",
                body,
                sheathPosition,
                sheathRotation,
                sheathScale,
                initiallySheathed.transform);

            initiallySheathed.IsHidden = false;
            hero.IsWeaponEquipped = true;
            initiallySheathed.transform.parent = initialOff;
            initiallySheathed.transform.localPosition = baselinePosition;
            initiallySheathed.transform.localRotation = baselineRotation;
            initiallySheathed.transform.localScale = baselineScale;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            _twoHanded = false;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "First redraw after initial sheath restores the true offhand baseline",
                initialOff,
                baselinePosition,
                baselineRotation,
                baselineScale,
                initiallySheathed.transform);

            Transform replacementOff = new Transform("replacement-off");
            Transform replacementPerspectiveOff = new Transform(
                "replacement-perspective-off");
            hero.OffHand = replacementOff;
            hero.IsWeaponEquipped = true;
            CharacterHandBase replacement = Weapon(
                replacementOff,
                baselinePosition,
                baselineRotation,
                baselineScale);
            _active = replacement;
            _twoHanded = true;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "A replacement offhand weapon receives VW's presentation",
                main,
                baselinePosition,
                baselineRotation,
                baselineScale,
                replacement.transform);
            hero.OffHand = replacementPerspectiveOff;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            _twoHanded = false;
            plugin.UpdateOffHandTwoHandedPresentation(hero);
            CheckTransform(
                "A replaced offhand socket receives the pending restore",
                replacementPerspectiveOff,
                baselinePosition,
                baselineRotation,
                baselineScale,
                replacement.transform);

            return "Versatile Weapons sheathed-presentation executable checks passed: "
                + _checks
                + ".";
        }
    }
}
