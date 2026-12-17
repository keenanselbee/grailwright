using System;
using System.Reflection;
using System.Reflection.Emit;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;

namespace Grailwright.Shared
{
    internal static class LightingParentBinding
    {
        internal static Type ResolveType(string pluginGuid, string typeName)
        {
            PluginInfo info;
            if (!Chainloader.PluginInfos.TryGetValue(pluginGuid, out info)
                || info.Instance == null)
            {
                throw new InvalidOperationException("Required lighting parent instance is unavailable: " + pluginGuid);
            }
            Type type = info.Instance.GetType().Assembly.GetType(typeName, false);
            if (type == null)
            {
                throw new TypeLoadException("Unsupported lighting parent contract: " + typeName);
            }
            return type;
        }

        internal static MethodInfo RequireManagerUpdate(Type manager)
        {
            MethodInfo update = manager.GetMethod("Update",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, Type.EmptyTypes, null);
            if (update == null || update.ReturnType != typeof(void) || update.IsGenericMethod)
            {
                throw new MissingMethodException("Unsupported lighting parent Update contract: " + manager.FullName);
            }
            return update;
        }

        internal static void ValidateSceneMethods(Type manager, Action<string> report)
        {
            var codes = new Dictionary<short, OpCode>();
            foreach (FieldInfo field in typeof(OpCodes).GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType == typeof(OpCode))
                {
                    OpCode code = (OpCode)field.GetValue(null);
                    codes[code.Value] = code;
                }
            }
            try
            {
                foreach (string name in new[] { "Awake", "Update" })
                {
                    MethodInfo method = manager.GetMethod(name,
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                        null, Type.EmptyTypes, null);
                    if (method == null || method.ReturnType != typeof(void)
                        || method.IsGenericMethod || method.GetMethodBody() == null)
                    {
                        throw new MissingMethodException(manager.FullName, name);
                    }
                    byte[] body = method.GetMethodBody().GetILAsByteArray();
                    for (int offset = 0; offset < body.Length;)
                    {
                        short value = body[offset++];
                        if (value == 0xfe) value = unchecked((short)(0xfe00 | body[offset++]));
                        OpCode code = codes[value];
                        if (code.OperandType == OperandType.InlineMethod
                            && method.Module.ResolveMethod(BitConverter.ToInt32(body, offset)) == null)
                        {
                            throw new MissingMethodException("Unresolved call in " + manager.FullName + "." + name);
                        }
                        switch (code.OperandType)
                        {
                            case OperandType.InlineNone: break;
                            case OperandType.ShortInlineBrTarget:
                            case OperandType.ShortInlineI:
                            case OperandType.ShortInlineVar: offset++; break;
                            case OperandType.InlineVar: offset += 2; break;
                            case OperandType.InlineI8:
                            case OperandType.InlineR: offset += 8; break;
                            case OperandType.InlineSwitch:
                                offset += 4 + checked(4 * BitConverter.ToInt32(body, offset)); break;
                            default: offset += 4; break;
                        }
                    }
                }
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    "The lighting parent's startup/update API is incompatible. For the supported older parent, enable Grailwright Lighting Compatibility in BepInEx/patchers and restart the game; otherwise use a compatible native parent update. No addon hooks were installed.", exception);
            }
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name != "GrailwrightLightingCompatibility") continue;
                Type patcher = assembly.GetType("GrailwrightLightingCompatibility.LightingCompatibilityPatcher", false);
                MethodInfo status = patcher == null ? null : patcher.GetMethod("IsRepaired",
                    BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(Assembly) }, null);
                if (status != null && status.ReturnType == typeof(bool)
                    && (bool)status.Invoke(null, new object[] { manager.Assembly }))
                {
                    report("Lighting parent scene API validated with the early in-memory compatibility repair.");
                    return;
                }
            }
            report("Lighting parent startup/update calls resolve without a reported temporary repair.");
        }
    }
}
