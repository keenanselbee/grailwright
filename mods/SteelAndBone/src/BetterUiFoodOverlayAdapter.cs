using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace SteelAndBone
{
    // Better UI remains optional. Admit a complete inspected contract before patching it.
    internal sealed class BetterUiFoodOverlayAdapter
    {
        internal MethodInfo Target;
        internal bool UsesCollector;
        private MethodInfo _countGetter;
        private MethodInfo _countSetter;
        private ConstructorInfo _effectConstructor;
        private FieldInfo _textField;
        private FieldInfo _kindField;
        private object _staminaKind;

        internal static bool TryCreate(
            Type helper, Type itemType, Type colorType, Type legacyResultType,
            out BetterUiFoodOverlayAdapter adapter)
        {
            try
            {
                return TryResolve(helper, itemType, colorType, legacyResultType, out adapter);
            }
            catch (Exception)
            {
                adapter = null;
                return false;
            }
        }

        private static bool TryResolve(
            Type helper, Type itemType, Type colorType, Type legacyResultType,
            out BetterUiFoodOverlayAdapter adapter)
        {
            adapter = null;
            if (helper == null) { return false; }
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly;
            PropertyInfo count = helper.GetProperty("LastEffectCount", flags);
            MethodInfo getter = count == null ? null : count.GetGetMethod(true);
            MethodInfo setter = count == null ? null : count.GetSetMethod(true);
            if (count == null || count.PropertyType != typeof(int) || count.GetIndexParameters().Length != 0
                || getter == null || setter == null || !getter.IsStatic || !setter.IsStatic)
            {
                return false;
            }

            BetterUiFoodOverlayAdapter candidate = new BetterUiFoodOverlayAdapter
            {
                _countGetter = getter,
                _countSetter = setter
            };
            bool hasCollector = false;
            foreach (MethodInfo method in helper.GetMethods(flags))
            {
                hasCollector |= method.Name == "GetEffects";
            }
            if (hasCollector)
            {
                MethodInfo collector = helper.GetMethod("GetEffects", flags, null, new[] { itemType, typeof(bool) }, null);
                if (collector == null || !collector.IsPublic || !collector.IsStatic || collector.ContainsGenericParameters
                    || !collector.ReturnType.IsGenericType
                    || collector.ReturnType.GetGenericTypeDefinition() != typeof(List<>)) { return false; }
                Type effect = collector.ReturnType.GetGenericArguments()[0];
                FieldInfo text = effect.GetField("Text", flags);
                FieldInfo color = effect.GetField("Color", flags);
                FieldInfo kind = effect.GetField("Kind", flags);
                FieldInfo permanent = effect.GetField("Permanent", flags);
                if (!effect.IsValueType || effect.IsEnum || effect.FullName != "Better_UI.Patches.ConsumableEffect"
                    || !IsInstanceField(text, typeof(string)) || !IsInstanceField(color, colorType)
                    || kind == null || !kind.IsPublic || !kind.IsInitOnly || kind.IsStatic || !kind.FieldType.IsEnum
                    || kind.FieldType.FullName != "Better_UI.Patches.EffectKind"
                    || !IsInstanceField(permanent, typeof(bool))) { return false; }
                FieldInfo stamina = kind.FieldType.GetField("Stamina", BindingFlags.Public | BindingFlags.Static);
                ConstructorInfo constructor = effect.GetConstructor(new[] { typeof(string), colorType, kind.FieldType, typeof(bool) });
                if (stamina == null || !stamina.IsLiteral || constructor == null) { return false; }
                candidate.Target = collector;
                candidate.UsesCollector = true;
                candidate._effectConstructor = constructor;
                candidate._textField = text;
                candidate._kindField = kind;
                candidate._staminaKind = Enum.ToObject(kind.FieldType, stamina.GetRawConstantValue());
            }
            else
            {
                MethodInfo legacy = helper.GetMethod("GetConsumableEffect", flags, null, new[] { itemType, typeof(bool) }, null);
                if (legacy == null || !legacy.IsPublic || !legacy.IsStatic || legacy.ContainsGenericParameters || legacy.ReturnType != legacyResultType) { return false; }
                candidate.Target = legacy;
            }
            adapter = candidate;
            return true;
        }

        private static bool IsInstanceField(FieldInfo field, Type type)
        {
            return field != null && field.IsPublic && field.IsInitOnly && !field.IsStatic && field.FieldType == type;
        }

        internal void AppendStamina(object result, string text, object color)
        {
            IList effects = result as IList;
            if (effects == null || result.GetType() != Target.ReturnType || effects.IsReadOnly || effects.IsFixedSize)
            {
                throw new InvalidOperationException("Better UI returned an unsupported effect collection.");
            }
            foreach (object effect in effects)
            {
                if (Equals(_kindField.GetValue(effect), _staminaKind)
                    && string.Equals((string)_textField.GetValue(effect), text, StringComparison.Ordinal))
                {
                    SetCount(effects.Count);
                    return;
                }
            }
            object added = _effectConstructor.Invoke(new[] { (object)text, color, _staminaKind, false });
            int index = effects.Add(added);
            try
            {
                SetCount(effects.Count);
            }
            catch
            {
                effects.RemoveAt(index);
                throw;
            }
        }

        internal void IncrementLegacyCount()
        {
            SetCount(Math.Max(0, (int)_countGetter.Invoke(null, null)) + 1);
        }

        private void SetCount(int count)
        {
            _countSetter.Invoke(null, new object[] { count });
        }
    }
}
