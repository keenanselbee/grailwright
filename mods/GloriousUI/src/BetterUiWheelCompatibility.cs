using System;
using System.Reflection;
using HarmonyLib;

namespace GloriousUI
{
    // Guard the shared writers, including calls outside VCQuickLoadout.Refresh.
    internal sealed class BetterUiWheelCompatibility : IDisposable
    {
        internal const string Owner = "ks.tgfoa.glorious-ui.better-ui-wheel";
        private static BetterUiWheelCompatibility _active;
        private readonly Func<object, bool> _ownsOption;
        private readonly Action<string> _warn;
        private Harmony _harmony;
        private bool _reportedFailure;

        internal BetterUiWheelCompatibility(Func<object, bool> ownsOption, Action<string> warn)
        {
            _ownsOption = ownsOption ?? throw new ArgumentNullException(nameof(ownsOption));
            _warn = warn ?? throw new ArgumentNullException(nameof(warn));
        }

        internal static BetterUiWheelCompatibility TryInstall(
            Func<Type> resolveParent, Type optionType, Func<object, bool> ownsOption, Action<string> warn)
        {
            BetterUiWheelCompatibility guard = null;
            try
            {
                Type parent = resolveParent();
                if (parent == null) return null;
                guard = new BetterUiWheelCompatibility(ownsOption, warn);
                if (guard.Install(parent, optionType)) return guard;
                guard.Dispose();
            }
            catch (Exception ex)
            {
                string cleanup = string.Empty;
                if (guard != null)
                {
                    try { guard.Dispose(); }
                    catch (Exception releaseError) { cleanup = " Cleanup: " + releaseError.GetBaseException().Message; }
                }
                warn("Optional Better UI wheel integration is unavailable; Glorious UI remains active: "
                    + ex.GetBaseException().Message + cleanup);
            }
            return null;
        }

        internal static MethodInfo ResolveWriter(Type parentType, Type optionType, string name)
        {
            if (parentType == null || optionType == null) return null;
            try
            {
                MethodInfo method = parentType.GetMethod(name,
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly,
                    null, new[] { optionType }, null);
                return method != null && !method.ContainsGenericParameters && method.ReturnType == typeof(void)
                    ? method : null;
            }
            catch (Exception)
            {
                // An ambiguous or unloadable optional contract must not abort Glorious UI.
                return null;
            }
        }

        internal bool Install(Type parentType, Type optionType)
        {
            if (_harmony != null) return true;
            MethodInfo icons = ResolveWriter(parentType, optionType, "ApplyWheelIcons");
            MethodInfo layout = ResolveWriter(parentType, optionType, "RestoreSlotLocals");
            if (icons == null || layout == null)
            {
                _warn("Better UI wheel coexistence could not be validated: expected icon/layout writers are missing or changed. Check virtual loadout presentation before using both wheel integrations.");
                return false;
            }
            if (_active != null && !ReferenceEquals(_active, this))
            {
                _warn("A Better UI wheel compatibility owner is already active; duplicate installation was skipped.");
                return false;
            }
            _harmony = new Harmony(Owner);
            _active = this;
            try
            {
                MethodInfo prefix = typeof(BetterUiWheelCompatibility).GetMethod(
                    nameof(AllowParentWrite), BindingFlags.Static | BindingFlags.NonPublic);
                _harmony.Patch(icons, prefix: new HarmonyMethod(prefix));
                _harmony.Patch(layout, prefix: new HarmonyMethod(prefix));
                return true;
            }
            catch (Exception ex)
            {
                Dispose();
                _warn("Better UI wheel protection could not be installed: " + ex.GetBaseException().Message);
                return false;
            }
        }

        private static bool AllowParentWrite(object __0)
        {
            BetterUiWheelCompatibility active = _active;
            if (active == null || __0 == null) return true;
            try
            {
                return !active._ownsOption(__0);
            }
            catch (Exception ex)
            {
                if (!active._reportedFailure)
                {
                    active._reportedFailure = true;
                    active._warn("Better UI wheel ownership could not be checked; native writes continue: " + ex.GetBaseException().Message);
                }
                return true;
            }
        }

        public void Dispose()
        {
            if (ReferenceEquals(_active, this)) _active = null;
            if (_harmony != null)
            {
                _harmony.UnpatchSelf();
                _harmony = null;
            }
        }
    }
}
