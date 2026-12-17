using System;
using System.Reflection;
using Awaken.TG.Main.Heroes;
using Awaken.TG.Main.Heroes.Items;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace VersatileWeapons
{
    public sealed partial class Plugin
    {
        private ConfigEntry<bool> _keepTwoHandedWeaponsOnBack;
        private ConfigEntry<float> _pairedGreatweaponSpacing;
        private ConfigEntry<float> _pairedGreatweaponAngle;
        private Harmony _vsgHarmony;
        private FieldInfo _vsgBackWeaponBase;
        private MethodInfo _vsgApplyBackItemOffset;
        private MethodInfo _vsgRefreshSheathedWeapons;
        private MethodInfo _vsgRefreshReserves;
        private bool _vsgAvailable;
        private bool _vsgRefreshPending;
        private Hero _vsgObservedHero;
        private Item _vsgObservedMainItem;
        private Item _vsgObservedOffItem;
        private bool _vsgObservedPair;

        private void BindVisibleSheathedGearConfig()
        {
            const string section = "Visible Sheathed Gear Compatibility";
            _keepTwoHandedWeaponsOnBack = BindOrdered(section,
                "KeepTwoHandedWeaponsOnBack", true,
                "With Visible Sheathed Gear installed, keep native two-handed swords, axes, hammers, and spears on the back in either grip. Two equipped greatweapons in one-handed grip use separate back sockets. Disable to use VSG's normal placement.");
            _pairedGreatweaponSpacing = BindOrdered(section,
                "PairedGreatweaponSpacing", 0.22f,
                new ConfigDescription("Distance in meters between the two equipped greatweapon back sockets. VSG's own weapon adjustments still apply. A single greatweapon keeps VSG's normal back position.",
                    new AcceptableValueRange<float>(0.0f, 0.6f)));
            _pairedGreatweaponAngle = BindOrdered(section,
                "PairedGreatweaponAngle", -3.0f,
                new ConfigDescription("Opposing angle in degrees for each equipped greatweapon when both use one-handed grip. Negative values reverse the tilt. Adjust with spacing to fit the weapon models and armor.",
                    new AcceptableValueRange<float>(-15.0f, 45.0f)));
        }

        private void PatchVisibleSheathedGear()
        {
            BepInEx.PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue("com.thatsitsiryoureleaving.vsg", out info)
                || info.Instance == null)
            {
                return;
            }

            try
            {
                Assembly assembly = info.Instance.GetType().Assembly;
                Type gear = assembly.GetType("VSG.VisibleSheathedGear", true);
                Type sockets = gear.GetNestedType("HeroSocketSet", BindingFlags.NonPublic);
                Type hand = assembly.GetType("VSG.WeaponHand", true);
                Type channel = assembly.GetType("VSG.QuickSlotDisplayChannel", true);
                if (sockets == null || !hand.IsEnum || !channel.IsEnum)
                {
                    throw new MissingMemberException("VSG socket/hand/channel types changed.");
                }

                MethodInfo active = RequireVsgMethod(gear, "SelectSheathSocket", typeof(Transform),
                    typeof(Item), hand, sockets);
                MethodInfo reserve = RequireVsgMethod(gear, "SelectReserveSocket", typeof(Transform),
                    typeof(Item), hand, channel, sockets);
                _vsgApplyBackItemOffset = RequireVsgMethod(gear, "ApplyBackItemOffset", typeof(void),
                    typeof(Item), typeof(Transform));
                _vsgRefreshSheathedWeapons = RequireVsgMethod(gear, "RefreshSheathedWeaponPlacements", typeof(void));
                _vsgRefreshReserves = RequireVsgMethod(assembly.GetType("VSG.QuickSlotWeaponDisplay", true),
                    "RefreshPlacements", typeof(void));
                _vsgBackWeaponBase = sockets.GetField("BackWeaponBase", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (_vsgBackWeaponBase == null || _vsgBackWeaponBase.FieldType != typeof(Transform))
                {
                    throw new MissingFieldException("VSG BackWeaponBase changed.");
                }

                // A separate owner permits rolling back this optional integration without
                // affecting grip/combat patches if VSG's private interface changes.
                _vsgHarmony = new Harmony(PluginGuid + ".vsg");
                _vsgHarmony.Patch(active, prefix: new HarmonyMethod(typeof(Plugin), "VsgSheathSocketPrefix"));
                _vsgHarmony.Patch(reserve, prefix: new HarmonyMethod(typeof(Plugin), "VsgReserveSocketPrefix"));
                _vsgAvailable = true;
                _vsgRefreshPending = true;
                Logger.LogInfo("Visible Sheathed Gear back-socket integration ready (VSG " + info.Metadata.Version + ").");
            }
            catch (Exception exception)
            {
                if (_vsgHarmony != null)
                {
                    _vsgHarmony.UnpatchSelf();
                    _vsgHarmony = null;
                }
                FailVisibleSheathedGear(exception);
            }
        }

        private static MethodInfo RequireVsgMethod(Type type, string name, Type result, params Type[] parameters)
        {
            MethodInfo method = type.GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
                null, parameters, null);
            if (method == null || method.ReturnType != result)
            {
                throw new MissingMethodException(type.FullName, name);
            }
            return method;
        }

        private static bool IsNativeGreatweapon(Item item)
        {
            return item != null && item.Template != null && item.Template.IsTwoHanded
                && IsSupportedWeaponFamily(item.Template);
        }

        private bool HasPairedGreatweapons(Hero hero)
        {
            return hero != null && !ReferenceEquals(hero.MainHandItem, hero.OffHandItem)
                && IsNativeGreatweapon(hero.MainHandItem) && IsNativeGreatweapon(hero.OffHandItem)
                && !IsUsingTwoHandedGrip(hero.MainHandItem) && !IsUsingTwoHandedGrip(hero.OffHandItem);
        }

        private static bool VsgSheathSocketPrefix(Item item, object sockets, ref Transform __result)
        {
            return Instance == null || !Instance.TryGetVsgBackSocket(item, sockets, null, ref __result);
        }

        private static bool VsgReserveSocketPrefix(Item item, object channel, object sockets, ref Transform __result)
        {
            return Instance == null || !Instance.TryGetVsgBackSocket(item, sockets, channel, ref __result);
        }

        private bool TryGetVsgBackSocket(Item item, object sockets, object reserveChannel, ref Transform result)
        {
            if (!_vsgAvailable || !_enabled.Value || !_keepTwoHandedWeaponsOnBack.Value
                || !IsNativeGreatweapon(item) || sockets == null)
            {
                return false;
            }

            Hero hero = Hero.Current;
            bool reserve = reserveChannel != null;
            bool main = hero != null && ReferenceEquals(item, hero.MainHandItem);
            bool off = hero != null && ReferenceEquals(item, hero.OffHandItem);
            if (!reserve && !main && !off)
            {
                return false;
            }

            try
            {
                Transform back = (Transform)_vsgBackWeaponBase.GetValue(sockets);
                if (back == null)
                {
                    return false;
                }

                // Reserve selection remains VSG's responsibility. One bounded socket per
                // VSG channel avoids sharing item offsets with either active weapon.
                string lane = reserve ? "Reserve_" + reserveChannel : main ? "Main" : "Off";
                Transform layout = GetVsgLayoutChild(back, "VW_Greatweapon_" + lane);
                int side = !reserve && HasPairedGreatweapons(hero) ? (main ? 1 : -1) : 0;
                ApplyVsgPairLayout(layout, back.localRotation, side,
                    _pairedGreatweaponSpacing.Value, _pairedGreatweaponAngle.Value);
                Transform itemOffset = GetVsgLayoutChild(layout, "ItemOffset");
                _vsgApplyBackItemOffset.Invoke(null, new object[] { item, itemOffset });
                result = itemOffset;
                return true;
            }
            catch (Exception exception)
            {
                FailVisibleSheathedGear(exception);
                return false;
            }
        }

        private static Transform GetVsgLayoutChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child == null)
            {
                child = new GameObject(name).transform;
                child.SetParent(parent, false);
            }
            return child;
        }

        private static void ApplyVsgPairLayout(Transform layout, Quaternion backRotation, int side, float spacing, float angle)
        {
            // Work in the torso's axes: VSG's back base rotates its local axes for
            // weapon models. Preserve that orientation and its calibrated item offsets.
            Quaternion inverse = Quaternion.Inverse(backRotation);
            layout.localPosition = inverse * new Vector3(side * spacing * 0.5f, 0.0f, 0.0f);
            layout.localRotation = side == 0 ? Quaternion.identity
                : inverse * Quaternion.Euler(0.0f, 0.0f, side * angle) * backRotation;
            layout.localScale = Vector3.one;
        }

        private void RefreshVisibleSheathedGear()
        {
            if (_vsgHarmony == null)
            {
                return;
            }
            Hero hero = Hero.Current;
            Item main = hero == null ? null : hero.MainHandItem;
            Item off = hero == null ? null : hero.OffHandItem;
            bool pair = HasPairedGreatweapons(hero);
            if (!ReferenceEquals(hero, _vsgObservedHero) || !ReferenceEquals(main, _vsgObservedMainItem)
                || !ReferenceEquals(off, _vsgObservedOffItem) || pair != _vsgObservedPair)
            {
                _vsgObservedHero = hero;
                _vsgObservedMainItem = main;
                _vsgObservedOffItem = off;
                _vsgObservedPair = pair;
                _vsgRefreshPending = true;
            }
            if (!_vsgRefreshPending)
            {
                return;
            }
            _vsgRefreshPending = false;
            try
            {
                _vsgRefreshSheathedWeapons.Invoke(null, null);
                _vsgRefreshReserves.Invoke(null, null);
            }
            catch (Exception exception)
            {
                FailVisibleSheathedGear(exception);
                // Do not repeatedly invoke an incompatible refresh API every frame.
                _vsgRefreshPending = false;
            }
        }

        private void FailVisibleSheathedGear(Exception exception)
        {
            bool wasAvailable = _vsgAvailable;
            _vsgAvailable = false;
            _vsgRefreshPending = wasAvailable;
            Logger.LogWarning("VSG back-placement integration disabled; using VSG's normal placement. " + exception);
        }

        private void UnpatchVisibleSheathedGear()
        {
            if (_vsgHarmony == null)
            {
                return;
            }
            _vsgHarmony.UnpatchSelf();
            _vsgAvailable = false;
            _vsgRefreshPending = true;
            RefreshVisibleSheathedGear();
            _vsgHarmony = null;
            // VSG has restored its own sockets. Empty children live with its body
            // hierarchy; never destroy a node that may still own a weapon view.
        }
    }
}
