using System;
using System.Reflection;
using BepInEx.Configuration;
using UnityEngine;

namespace Keenan.TGFoA.WyrdSightAddon
{
    // Bind a complete known shape before touching parent state or intercepting input.
    internal sealed class WyrdSightParentAdapter
    {
        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic;
        private readonly object _parent;
        private readonly ConfigEntry<bool> _enabled;
        private readonly ConfigEntry<KeyCode> _highlightKey;
        private readonly ConfigEntry<KeyCode> _illegalKey;
        private readonly ConfigEntry<KeyCode> _dumpKey;
        private readonly ConfigEntry<bool> _illegalDisplay;
        private readonly MethodInfo _rawGetter;
        private readonly MethodInfo _activeGetter;
        private readonly MethodInfo _toggle;
        private readonly FieldInfo _rawField;
        private readonly MethodInfo _updateWyrdnight;
        private readonly MethodInfo _notifyChanged;
        private readonly MethodInfo _notify;
        private readonly MethodInfo _toggleIllegal;
        private readonly MethodInfo _dump;

        internal MethodInfo HandleInput { get; private set; }
        internal MethodInfo SceneChanged { get; private set; }
        internal string Contract { get; private set; }
        internal KeyCode HighlightKey { get { return _highlightKey.Value; } }
        internal bool Enabled { get { return _enabled.Value; } }

        internal WyrdSightParentAdapter(object parent, ConfigFile config)
        {
            _parent = parent;
            Type type = parent.GetType();
            HandleInput = RequireMethod(type, "HandleInput", false, typeof(void));
            SceneChanged = RequireMethod(type, "OnSceneChanged", false, typeof(void));
            _enabled = RequireEntry<bool>(config, "General", "Enabled");
            _highlightKey = RequireEntry<KeyCode>(config, "General", "Highlight Key");
            _illegalKey = RequireEntry<KeyCode>(config, "Illegal", "Illegal Item Hotkey");
            RequireEntry<bool>(config, "Notifications", "Enable Notifications");
            if (type.GetField("_toggledOn", Members | BindingFlags.Instance) != null
                || type.GetProperty("IsOn", Members | BindingFlags.Instance) != null)
            {
                Contract = "1.3.0 field/state";
                _rawField = type.GetField("_toggledOn", Members | BindingFlags.Instance);
                if (_rawField == null || _rawField.FieldType != typeof(bool)
                    || _rawField.IsStatic || _rawField.IsInitOnly)
                {
                    throw new MissingMemberException("Wyrd Sight requires a writable instance bool _toggledOn.");
                }
                _activeGetter = RequireMethod(type, "get_IsOn", false, typeof(bool));
                _updateWyrdnight = RequireMethod(type, "UpdateWyrdnight", false, typeof(void));
                _notifyChanged = RequireMethod(
                    type.Assembly.GetType("WyrdSight.Glow.Helpers.GlowConfigEvaluator"),
                    "NotifyChanged", true, typeof(void));
                _notify = RequireMethod(type, "Notify", true, typeof(void), typeof(string));
                _dump = RequireMethod(type.Assembly.GetType("WyrdSight.Utils.StorageTransformDumper"),
                    "DumpNearby", true, typeof(void));
                _dumpKey = RequireEntry<KeyCode>(config, "General", "Dump Storage Transforms Key");
                _illegalDisplay = RequireEntry<bool>(config, "Illegal", "Enable Illegal Item Display");
            }
            else
            {
                Contract = "1.2.0 method/target";
                _toggle = RequireMethod(type, "ToggleWyrdSight", false, typeof(void));
                RequireMethod(type, "get_IsToggledOn", false, typeof(bool));
                _rawGetter = RequireMethod(type, "get_IsToggleTargetOn", false, typeof(bool));
                _activeGetter = _rawGetter;
                _toggleIllegal = RequireMethod(type, "ToggleIllegalItemDisplay", false, typeof(void));
            }
        }

        internal bool ReadRaw()
        {
            return _rawField == null
                ? (bool)_rawGetter.Invoke(_parent, null)
                : (bool)_rawField.GetValue(_parent);
        }

        internal bool ReadActive()
        {
            return Enabled && (bool)_activeGetter.Invoke(_parent, null);
        }

        internal bool Toggle(bool hasHero)
        {
            if (!hasHero)
            {
                return false;
            }
            if (_toggle != null)
            {
                _toggle.Invoke(_parent, null);
                return true;
            }

            bool previous = ReadRaw();
            _rawField.SetValue(_parent, !previous);
            try
            {
                _updateWyrdnight.Invoke(_parent, null);
                _notifyChanged.Invoke(null, null);
                _notify.Invoke(null, new object[] { "Wyrd Sight " + (!previous ? "Enabled" : "Disabled") });
                return true;
            }
            catch
            {
                // Never strand an unowned raw-on state if a side effect throws.
                _rawField.SetValue(_parent, previous);
                try { _updateWyrdnight.Invoke(_parent, null); } catch { }
                try { _notifyChanged.Invoke(null, null); } catch { }
                throw;
            }
        }

        internal void HandleAuxiliaryInput(bool hasHero, Func<KeyCode, bool> keyDown)
        {
            if (!hasHero)
            {
                return;
            }
            if (keyDown(_illegalKey.Value))
            {
                if (_toggleIllegal != null)
                {
                    _toggleIllegal.Invoke(_parent, null);
                }
                else
                {
                    _illegalDisplay.Value = !_illegalDisplay.Value;
                    _notify.Invoke(null, new object[] {
                        "Illegal Item Display " + (_illegalDisplay.Value ? "Enabled" : "Disabled") });
                }
            }
            if (_dumpKey != null && keyDown(_dumpKey.Value))
            {
                _dump.Invoke(null, null);
            }
        }

        private static MethodInfo RequireMethod(Type type, string name, bool isStatic,
            Type result, params Type[] parameters)
        {
            MethodInfo method = type == null ? null : type.GetMethod(name,
                Members | BindingFlags.Instance | BindingFlags.Static, null, parameters, null);
            if (method == null || method.IsStatic != isStatic || method.ReturnType != result
                || method.ContainsGenericParameters)
            {
                throw new MissingMethodException("Unsupported Wyrd Sight contract: "
                    + (type == null ? "missing type" : type.FullName) + "." + name + ".");
            }
            return method;
        }

        private static ConfigEntry<T> RequireEntry<T>(ConfigFile config, string section, string key)
        {
            ConfigEntry<T> entry;
            if (!config.TryGetEntry<T>(section, key, out entry))
            {
                throw new MissingMemberException("Wyrd Sight requires " + section + " / " + key
                    + " with type " + typeof(T).Name + ".");
            }
            return entry;
        }
    }
}
