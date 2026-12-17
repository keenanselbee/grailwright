using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using VersatileWeapons;

namespace BepInEx.Configuration
{
    public sealed class ConfigEntry<T>
    {
        public T Value;

        public ConfigEntry(T value)
        {
            Value = value;
        }
    }

    public sealed class ConfigDescription
    {
        public ConfigDescription(string description, object acceptableValues) { }
    }

    public sealed class AcceptableValueRange<T>
    {
        public AcceptableValueRange(T minimum, T maximum) { }
    }
}

namespace BepInEx
{
    public sealed class PluginMetadata
    {
        public Version Version = new Version(1, 0, 0);
    }

    public sealed class PluginInfo
    {
        public object Instance;
        public PluginMetadata Metadata = new PluginMetadata();
    }
}

namespace BepInEx.Bootstrap
{
    public static class Chainloader
    {
        public static readonly Dictionary<string, PluginInfo> PluginInfos =
            new Dictionary<string, PluginInfo>();
    }
}

namespace HarmonyLib
{
    public sealed class HarmonyMethod : Attribute
    {
        public HarmonyMethod(Type type, string name) { }
    }

    public sealed class Harmony
    {
        public readonly string Id;
        public int PatchCount;
        public bool Unpatched;

        public Harmony(string id)
        {
            Id = id;
        }

        public void Patch(MethodInfo method, HarmonyMethod prefix = null)
        {
            if (method == null || prefix == null)
            {
                throw new ArgumentNullException();
            }

            PatchCount++;
        }

        public void UnpatchSelf()
        {
            Unpatched = true;
        }
    }
}

namespace UnityEngine
{
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }

        public static Vector3 zero { get { return new Vector3(0f, 0f, 0f); } }
        public static Vector3 one { get { return new Vector3(1f, 1f, 1f); } }

        public static Vector3 operator *(float scalar, Vector3 value)
        {
            return new Vector3(scalar * value.x, scalar * value.y, scalar * value.z);
        }

        public static Vector3 operator *(Vector3 value, float scalar)
        {
            return scalar * value;
        }
    }

    public struct Quaternion
    {
        public float x;
        public float y;
        public float z;
        public float w;

        public Quaternion(float x, float y, float z, float w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }

        public static Quaternion identity { get { return new Quaternion(0f, 0f, 0f, 1f); } }

        public static Quaternion Euler(float x, float y, float z)
        {
            double rx = x * Math.PI / 360.0;
            double ry = y * Math.PI / 360.0;
            double rz = z * Math.PI / 360.0;
            double cx = Math.Cos(rx);
            double sx = Math.Sin(rx);
            double cy = Math.Cos(ry);
            double sy = Math.Sin(ry);
            double cz = Math.Cos(rz);
            double sz = Math.Sin(rz);
            return new Quaternion(
                (float)(sx * cy * cz - cx * sy * sz),
                (float)(cx * sy * cz + sx * cy * sz),
                (float)(cx * cy * sz - sx * sy * cz),
                (float)(cx * cy * cz + sx * sy * sz));
        }

        public static Quaternion Inverse(Quaternion value)
        {
            float length = value.x * value.x + value.y * value.y
                + value.z * value.z + value.w * value.w;
            return new Quaternion(-value.x / length, -value.y / length,
                -value.z / length, value.w / length);
        }

        public static Quaternion operator *(Quaternion left, Quaternion right)
        {
            return new Quaternion(
                left.w * right.x + left.x * right.w + left.y * right.z - left.z * right.y,
                left.w * right.y - left.x * right.z + left.y * right.w + left.z * right.x,
                left.w * right.z + left.x * right.y - left.y * right.x + left.z * right.w,
                left.w * right.w - left.x * right.x - left.y * right.y - left.z * right.z);
        }

        public static Vector3 operator *(Quaternion rotation, Vector3 value)
        {
            Quaternion point = new Quaternion(value.x, value.y, value.z, 0f);
            Quaternion result = rotation * point * Inverse(rotation);
            return new Vector3(result.x, result.y, result.z);
        }
    }

    public sealed class GameObject
    {
        public readonly Transform transform;

        public GameObject(string name)
        {
            transform = new Transform(name);
        }
    }

    public sealed class Transform
    {
        private readonly List<Transform> _children = new List<Transform>();

        public readonly string name;
        public Transform parent;
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localScale = Vector3.one;

        public Transform(string name)
        {
            this.name = name;
        }

        public void SetParent(Transform newParent, bool worldPositionStays)
        {
            if (parent != null)
            {
                parent._children.Remove(this);
            }

            parent = newParent;
            if (newParent != null && !newParent._children.Contains(this))
            {
                newParent._children.Add(this);
            }
        }

        public Transform Find(string childName)
        {
            return _children.Find(child => child.name == childName);
        }
    }
}

namespace Awaken.TG.Main.Heroes.Items
{
    public sealed class ItemTemplate
    {
        public bool IsTwoHanded;
        public bool Supported;
    }

    public sealed class Item
    {
        public readonly string Name;
        public ItemTemplate Template;
        public bool TwoHandedGrip;
        public bool ThrowOnOffset;
        public Vector3 Offset;
        public Quaternion OffsetRotation = Quaternion.identity;

        public Item(string name, bool twoHanded, bool supported)
        {
            Name = name;
            Template = new ItemTemplate { IsTwoHanded = twoHanded, Supported = supported };
        }
    }
}

namespace Awaken.TG.Main.Heroes
{
    public sealed class Hero
    {
        public static Hero Current;
        public Item MainHandItem;
        public Item OffHandItem;
    }
}

namespace VersatileWeapons
{
    public sealed class TestLogger
    {
        public int InfoCount;
        public int WarningCount;

        public void LogInfo(string message)
        {
            InfoCount++;
        }

        public void LogWarning(string message)
        {
            WarningCount++;
        }
    }

    public sealed partial class Plugin
    {
        public const string PluginGuid = "ks.tgfoa.versatile-weapons";
        public static Plugin Instance;

        private ConfigEntry<bool> _enabled = new ConfigEntry<bool>(true);
        private readonly Harmony _coreHarmony = new Harmony(PluginGuid);
        private readonly TestLogger Logger = new TestLogger();

        private ConfigEntry<T> BindOrdered<T>(
            string section,
            string key,
            T value,
            string description)
        {
            return new ConfigEntry<T>(value);
        }

        private ConfigEntry<T> BindOrdered<T>(
            string section,
            string key,
            T value,
            ConfigDescription description)
        {
            return new ConfigEntry<T>(value);
        }

        private static bool IsSupportedWeaponFamily(ItemTemplate template)
        {
            return template != null && template.Supported;
        }

        private bool IsUsingTwoHandedGrip(Item item)
        {
            return item != null && item.TwoHandedGrip;
        }

        internal void TestConfigure(bool enabled, bool keepBack, float spacing, float angle)
        {
            _enabled = new ConfigEntry<bool>(enabled);
            _keepTwoHandedWeaponsOnBack = new ConfigEntry<bool>(keepBack);
            _pairedGreatweaponSpacing = new ConfigEntry<float>(spacing);
            _pairedGreatweaponAngle = new ConfigEntry<float>(angle);
        }

        internal void TestPatchVsg()
        {
            PatchVisibleSheathedGear();
        }

        internal bool TestRoute(Item item, object sockets, object channel, ref Transform result)
        {
            return TryGetVsgBackSocket(item, sockets, channel, ref result);
        }

        internal void TestRefresh()
        {
            RefreshVisibleSheathedGear();
        }

        internal void TestRequestRefresh()
        {
            _vsgRefreshPending = true;
        }

        internal void TestUnpatchVsg()
        {
            UnpatchVisibleSheathedGear();
        }

        internal bool TestAvailable { get { return _vsgAvailable; } }
        internal bool TestHasVsgHarmony { get { return _vsgHarmony != null; } }
        internal int TestVsgPatchCount { get { return _vsgHarmony == null ? 0 : _vsgHarmony.PatchCount; } }
        internal bool TestCoreHarmonyIntact { get { return !_coreHarmony.Unpatched; } }
        internal int TestWarnings { get { return Logger.WarningCount; } }
    }

}

// PRODUCTION_VSG_COMPATIBILITY_SOURCE

namespace VSG
{
    internal enum WeaponHand { Primary, RightHand, LeftHand }
    internal enum QuickSlotDisplayChannel { RightHand, LeftHand, TwoHanded, Bow }

    public sealed class Plugin { }

    internal static class VisibleSheathedGear
    {
        private sealed class HeroSocketSet
        {
            internal Transform BackWeaponBase;

            internal HeroSocketSet(Transform backWeaponBase)
            {
                BackWeaponBase = backWeaponBase;
            }
        }

        internal static int SheathedRefreshes;
        internal static bool ThrowOnRefresh;

        private static Transform SelectSheathSocket(
            Item item,
            WeaponHand hand,
            HeroSocketSet sockets)
        {
            return sockets.BackWeaponBase;
        }

        private static Transform SelectReserveSocket(
            Item item,
            WeaponHand hand,
            QuickSlotDisplayChannel channel,
            HeroSocketSet sockets)
        {
            return sockets.BackWeaponBase;
        }

        private static void ApplyBackItemOffset(Item item, Transform socket)
        {
            if (item.ThrowOnOffset)
            {
                throw new InvalidOperationException("offset API failed");
            }

            socket.localPosition = item.Offset;
            socket.localRotation = item.OffsetRotation;
        }

        internal static void RefreshSheathedWeaponPlacements()
        {
            SheathedRefreshes++;
            if (ThrowOnRefresh)
            {
                throw new MissingMethodException("refresh API failed");
            }
        }

        internal static object CreateSockets(Transform backWeaponBase)
        {
            return new HeroSocketSet(backWeaponBase);
        }
    }

    internal static class QuickSlotWeaponDisplay
    {
        internal static int ReserveRefreshes;

        internal static void RefreshPlacements()
        {
            ReserveRefreshes++;
        }
    }
}

namespace VersatileWeaponsVsgCompatibilityTests
{
    public static class Contract
    {
        private static int _checks;

        private static void Check(string description, bool condition)
        {
            if (!condition)
            {
                throw new Exception(description);
            }

            _checks++;
        }

        private static bool Near(float left, float right)
        {
            return Math.Abs(left - right) < 0.0001f;
        }

        private static bool SameVector(Vector3 left, Vector3 right)
        {
            return Near(left.x, right.x) && Near(left.y, right.y) && Near(left.z, right.z);
        }

        private static bool SameQuaternion(Quaternion left, Quaternion right)
        {
            return Near(left.x, right.x) && Near(left.y, right.y)
                && Near(left.z, right.z) && Near(left.w, right.w);
        }

        private static Item Greatweapon(string name)
        {
            return new Item(name, true, true);
        }

        private static Plugin NewPlugin(bool enabled, bool keepBack, float spacing, float angle)
        {
            Plugin plugin = new Plugin();
            Plugin.Instance = plugin;
            plugin.TestConfigure(enabled, keepBack, spacing, angle);
            return plugin;
        }

        private static void InstallVsg()
        {
            Chainloader.PluginInfos.Clear();
            Chainloader.PluginInfos.Add("com.thatsitsiryoureleaving.vsg",
                new PluginInfo { Instance = new VSG.Plugin() });
            VSG.VisibleSheathedGear.SheathedRefreshes = 0;
            VSG.VisibleSheathedGear.ThrowOnRefresh = false;
            VSG.QuickSlotWeaponDisplay.ReserveRefreshes = 0;
        }

        private static Transform Route(
            Plugin plugin,
            Item item,
            object sockets,
            object channel = null)
        {
            Transform result = null;
            Check("VSG route is claimed for " + item.Name,
                plugin.TestRoute(item, sockets, channel, ref result));
            Check("VSG route returns a socket for " + item.Name, result != null);
            return result;
        }

        public static string Run()
        {
            _checks = 0;
            Chainloader.PluginInfos.Clear();
            Plugin absent = NewPlugin(true, true, 0.22f, 12f);
            absent.TestPatchVsg();
            Transform unused = null;
            Check("Absent VSG leaves compatibility disabled", !absent.TestAvailable);
            Check("Absent VSG does not claim VSG routing",
                !absent.TestRoute(Greatweapon("absent"), new object(), null, ref unused));

            InstallVsg();
            Transform back = new Transform("vsg-back");
            object sockets = VSG.VisibleSheathedGear.CreateSockets(back);
            Hero hero = new Hero();
            Hero.Current = hero;
            Plugin plugin = NewPlugin(true, true, 0.22f, 12f);
            plugin.TestPatchVsg();
            Check("Installed VSG enables the optional integration", plugin.TestAvailable);
            Check("Installed VSG receives both socket prefixes", plugin.TestVsgPatchCount == 2);

            Plugin disabled = NewPlugin(false, true, 0.22f, 12f);
            disabled.TestPatchVsg();
            unused = null;
            Check("Disabled VW falls through to normal VSG placement",
                !disabled.TestRoute(Greatweapon("disabled"), sockets, null, ref unused));
            plugin.TestConfigure(true, false, 0.22f, 12f);
            unused = null;
            Check("Disabled back setting falls through to normal VSG placement",
                !plugin.TestRoute(Greatweapon("setting-off"), sockets, null, ref unused));
            plugin.TestConfigure(true, true, 0.22f, 12f);

            Item main = Greatweapon("main");
            Item off = Greatweapon("off");
            off.Template = main.Template;
            main.Offset = new Vector3(1f, 2f, 3f);
            off.Offset = new Vector3(-1f, -2f, -3f);
            hero.MainHandItem = main;
            hero.OffHandItem = off;
            Transform mainSocket = Route(plugin, main, sockets);
            Transform offSocket = Route(plugin, off, sockets);
            Check("Two equipped greatweapons use separate item sockets", !ReferenceEquals(mainSocket, offSocket));
            Check("Main greatweapon has its own layout lane", mainSocket.parent.name == "VW_Greatweapon_Main");
            Check("Offhand greatweapon has its own layout lane", offSocket.parent.name == "VW_Greatweapon_Off");
            Check("Main item offset remains item-specific", SameVector(mainSocket.localPosition, main.Offset));
            Check("Offhand item offset remains item-specific", SameVector(offSocket.localPosition, off.Offset));
            Check("Distinct items sharing one template retain separate sockets",
                !ReferenceEquals(mainSocket, offSocket));
            Check("Paired main socket is spaced positively", Near(mainSocket.parent.localPosition.x, 0.11f));
            Check("Paired offhand socket is spaced negatively", Near(offSocket.parent.localPosition.x, -0.11f));
            Transform mainSocketAgain = Route(plugin, main, sockets);
            Check("Repeated active selection keeps the same socket", ReferenceEquals(mainSocketAgain, mainSocket));
            Check("Repeated active selection does not accumulate spacing", Near(mainSocketAgain.parent.localPosition.x, 0.11f));

            Item nativeOneHanded = new Item("native-one-handed", false, true)
            {
                TwoHandedGrip = true
            };
            hero.MainHandItem = nativeOneHanded;
            unused = null;
            Check("Native one-handed two-handed grip falls through to VSG",
                !plugin.TestRoute(nativeOneHanded, sockets, null, ref unused));
            Item excluded = new Item("excluded-two-handed", true, false);
            hero.MainHandItem = excluded;
            unused = null;
            Check("Excluded two-handed family falls through to VSG",
                !plugin.TestRoute(excluded, sockets, null, ref unused));

            Item same = Greatweapon("same");
            hero.MainHandItem = same;
            hero.OffHandItem = same;
            Transform sameMain = Route(plugin, same, sockets);
            Transform sameOff = Route(plugin, same, sockets);
            Check("Mirrored same item has one pose", ReferenceEquals(sameMain, sameOff));
            Check("Mirrored same item keeps the normal centered layout", SameVector(sameMain.parent.localPosition, Vector3.zero));

            hero.MainHandItem = main;
            hero.OffHandItem = off;
            main.TwoHandedGrip = true;
            Transform suppressed = Route(plugin, main, sockets);
            Check("Two-handed grip suppresses paired spread", SameVector(suppressed.parent.localPosition, Vector3.zero));
            Check("Two-handed grip suppresses paired angle", SameQuaternion(suppressed.parent.localRotation, Quaternion.identity));
            main.TwoHandedGrip = false;

            hero.OffHandItem = null;
            Transform single = Route(plugin, main, sockets);
            Check("Single native greatweapon keeps VSG's centered back pose", SameVector(single.parent.localPosition, Vector3.zero));

            hero.OffHandItem = off;
            Transform activeBeforeReserve = Route(plugin, main, sockets);
            Transform reserveTwoHanded = Route(plugin, off, sockets, VSG.QuickSlotDisplayChannel.TwoHanded);
            Transform reserveRight = Route(plugin, off, sockets, VSG.QuickSlotDisplayChannel.RightHand);
            Check("Reserve channels use distinct layout lanes", !ReferenceEquals(reserveTwoHanded, reserveRight));
            Check("Reserve lane is separate from active weapon layout", !ReferenceEquals(activeBeforeReserve, reserveTwoHanded));
            Check("Reserve routing does not mutate active item offset", SameVector(activeBeforeReserve.localPosition, main.Offset));

            plugin.TestRequestRefresh();
            plugin.TestRefresh();
            Check("VSG sheathed refresh is invoked once", VSG.VisibleSheathedGear.SheathedRefreshes == 1);
            Check("VSG reserve refresh is invoked once", VSG.QuickSlotWeaponDisplay.ReserveRefreshes == 1);
            plugin.TestRefresh();
            Check("Settled state does not continuously refresh VSG", VSG.VisibleSheathedGear.SheathedRefreshes == 1);

            plugin.TestConfigure(true, false, 0.22f, 12f);
            plugin.TestRequestRefresh();
            plugin.TestRefresh();
            unused = null;
            Check("Setting toggle restores native VSG selection", !plugin.TestRoute(main, sockets, null, ref unused));
            Check("Setting toggle requests VSG refresh", VSG.VisibleSheathedGear.SheathedRefreshes == 2);
            plugin.TestConfigure(true, true, 0.22f, 12f);
            hero.OffHandItem = null;
            plugin.TestRefresh();
            Check("Pair to single equipment change refreshes VSG", VSG.VisibleSheathedGear.SheathedRefreshes == 3);

            Transform rotatedBack = new Transform("rotated-back");
            rotatedBack.localRotation = Quaternion.Euler(0f, 90f, 0f);
            object rotatedSockets = VSG.VisibleSheathedGear.CreateSockets(rotatedBack);
            hero.OffHandItem = off;
            Transform rotated = Route(plugin, main, rotatedSockets);
            Vector3 expectedTorsoAxisPosition = Quaternion.Inverse(rotatedBack.localRotation)
                * new Vector3(0.11f, 0f, 0f);
            Check("Paired spacing follows the torso back-axis rotation",
                SameVector(rotated.parent.localPosition, expectedTorsoAxisPosition));
            Check("Paired spacing is positive main-hand X in torso space",
                SameVector(rotatedBack.localRotation * rotated.parent.localPosition,
                    new Vector3(0.11f, 0f, 0f)));
            Quaternion torsoSpaceAngle = rotatedBack.localRotation
                * rotated.parent.localRotation
                * Quaternion.Inverse(rotatedBack.localRotation);
            Check("Paired angle is the configured positive Z angle in torso space",
                SameQuaternion(torsoSpaceAngle, Quaternion.Euler(0f, 0f, 12f)));

            Hero replacementHero = new Hero
            {
                MainHandItem = main,
                OffHandItem = off
            };
            Transform replacementBack = new Transform("replacement-back");
            object replacementSockets = VSG.VisibleSheathedGear.CreateSockets(replacementBack);
            Hero.Current = replacementHero;
            Transform replacement = Route(plugin, main, replacementSockets);
            Check("Changed hero uses a new body socket tree", ReferenceEquals(replacement.parent.parent, replacementBack));
            Check("Changed hero does not reuse the previous body child", !ReferenceEquals(replacement.parent.parent, back));

            main.ThrowOnOffset = true;
            Transform failing = null;
            Check("Reflective VSG offset failure falls through safely",
                !plugin.TestRoute(main, replacementSockets, null, ref failing));
            Check("Reflective VSG failure disables only the optional integration", !plugin.TestAvailable);
            Check("Reflective VSG failure leaves core Harmony intact", plugin.TestCoreHarmonyIntact);
            Check("Reflective VSG failure is logged", plugin.TestWarnings > 0);

            InstallVsg();
            Plugin teardown = NewPlugin(true, true, 0.22f, 12f);
            teardown.TestPatchVsg();
            teardown.TestRequestRefresh();
            teardown.TestUnpatchVsg();
            Check("VSG teardown removes only the optional Harmony owner", !teardown.TestHasVsgHarmony);
            Check("VSG teardown restores native refresh ownership", !teardown.TestAvailable);
            Check("VSG teardown leaves core Harmony intact", teardown.TestCoreHarmonyIntact);
            Check("VSG teardown requests a final native refresh", VSG.VisibleSheathedGear.SheathedRefreshes == 1);

            InstallVsg();
            Plugin refreshFailure = NewPlugin(true, true, 0.22f, 12f);
            refreshFailure.TestPatchVsg();
            VSG.VisibleSheathedGear.ThrowOnRefresh = true;
            refreshFailure.TestRefresh();
            int failedRefreshes = VSG.VisibleSheathedGear.SheathedRefreshes;
            refreshFailure.TestRefresh();
            Check("A failed VSG refresh disables the optional integration", !refreshFailure.TestAvailable);
            Check("A failed VSG refresh is not retried every frame", VSG.VisibleSheathedGear.SheathedRefreshes == failedRefreshes);
            Check("A failed VSG refresh leaves core Harmony intact", refreshFailure.TestCoreHarmonyIntact);
            VSG.VisibleSheathedGear.ThrowOnRefresh = false;

            return "Versatile Weapons VSG compatibility executable checks passed: " + _checks + ".";
        }
    }
}
