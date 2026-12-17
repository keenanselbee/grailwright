using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace GrailwrightLightingCompatibility
{
    internal static class SceneHandleRewriter
    {
        internal static IEnumerable<TypeDefinition> AllTypes(ModuleDefinition module)
        {
            var pending = new Stack<TypeDefinition>(module.Types);
            while (pending.Count != 0)
            {
                TypeDefinition type = pending.Pop();
                yield return type;
                foreach (TypeDefinition nested in type.NestedTypes)
                    pending.Push(nested);
            }
        }

        internal static bool IsLegacyHandle(Instruction instruction)
        {
            var member = instruction.Operand as MethodReference;
            return member != null && member.DeclaringType.FullName == "UnityEngine.SceneManagement.Scene" &&
                member.DeclaringType.Scope.Name == "UnityEngine.CoreModule" && member.Name == "get_handle" &&
                member.HasThis && member.Parameters.Count == 0 && member.ReturnType.FullName == "System.Int32";
        }

        internal static int CountLegacyHandles(AssemblyDefinition assembly)
        {
            return AllTypes(assembly.MainModule).SelectMany(type => type.Methods).Where(method => method.HasBody)
                .Sum(method => method.Body.Instructions.Count(IsLegacyHandle));
        }

        // Preflight the complete edit before changing any instruction. Callers also require an exact file hash.
        internal static void Rewrite(AssemblyDefinition parent, string managerName, int updateCount,
            MethodDefinition runtimeGetter, MethodDefinition conversion, string originalPath)
        {
            TypeDefinition manager = AllTypes(parent.MainModule).Single(type => type.FullName == managerName);
            MethodDefinition awake = manager.Methods.Single(method => method.Name == "Awake" && !method.IsStatic &&
                method.Parameters.Count == 0 && method.ReturnType.FullName == "System.Void");
            MethodDefinition update = manager.Methods.Single(method => method.Name == "Update" && !method.IsStatic &&
                method.Parameters.Count == 0 && method.ReturnType.FullName == "System.Void");
            Instruction[] awakeSites = awake.Body.Instructions.Where(IsLegacyHandle).ToArray();
            Instruction[] updateSites = update.Body.Instructions.Where(IsLegacyHandle).ToArray();
            if (awakeSites.Length != 1 || updateSites.Length != updateCount ||
                CountLegacyHandles(parent) != 1 + updateCount ||
                awakeSites.Concat(updateSites).Any(site => site.OpCode != OpCodes.Call))
                throw new InvalidOperationException("Parent scene getter sites differ from the reviewed implementation.");

            MethodDefinition[] methods = AllTypes(parent.MainModule).SelectMany(type => type.Methods)
                .Where(method => method.HasBody).ToArray();
            var locationSites = methods.SelectMany(method => method.Body.Instructions.Select(site => new { Method = method, Site = site }))
                .Where(pair => pair.Site.Operand is MethodReference &&
                    ((MethodReference)pair.Site.Operand).DeclaringType.FullName == "System.Reflection.Assembly" &&
                    (((MethodReference)pair.Site.Operand).Name == "get_Location" ||
                     ((MethodReference)pair.Site.Operand).Name == "get_CodeBase")).ToArray();
            if (locationSites.Length != 1 || locationSites[0].Method.DeclaringType.FullName !=
                managerName.Substring(0, managerName.LastIndexOf('.')) + ".Plugin" ||
                locationSites[0].Method.Name != "InitializeCommon" || !locationSites[0].Method.IsStatic ||
                locationSites[0].Method.Parameters.Count != 1 ||
                locationSites[0].Method.Parameters[0].ParameterType.FullName != "BepInEx.Logging.ManualLogSource" ||
                locationSites[0].Site.OpCode != OpCodes.Callvirt ||
                ((MethodReference)locationSites[0].Site.Operand).FullName != "System.String System.Reflection.Assembly::get_Location()")
                throw new InvalidOperationException("Parent assembly-path contract differs from the reviewed implementation.");

            MethodReference getterReference = parent.MainModule.ImportReference(runtimeGetter);
            MethodReference conversionReference = parent.MainModule.ImportReference(conversion);
            foreach (MethodDefinition method in new[] { awake, update })
            {
                foreach (Instruction site in method.Body.Instructions.Where(IsLegacyHandle).ToArray())
                {
                    site.Operand = getterReference;
                    method.Body.GetILProcessor().InsertAfter(site, Instruction.Create(OpCodes.Call, conversionReference));
                }
            }

            // Assembly.Load(byte[]) has an empty Location. Preserve the parent's original JSON directory locally.
            Instruction location = locationSites[0].Site;
            location.OpCode = OpCodes.Pop;
            location.Operand = null;
            locationSites[0].Method.Body.GetILProcessor().InsertAfter(location, Instruction.Create(OpCodes.Ldstr, originalPath));
            foreach (MethodDefinition method in new[] { awake, update, locationSites[0].Method })
                WidenBranches(method);
        }

        private static void WidenBranches(MethodDefinition method)
        {
            // Inserting conversion calls can move a previously valid short branch beyond its signed-byte range.
            foreach (Instruction instruction in method.Body.Instructions)
            {
                switch (instruction.OpCode.Code)
                {
                    case Code.Br_S: instruction.OpCode = OpCodes.Br; break;
                    case Code.Brfalse_S: instruction.OpCode = OpCodes.Brfalse; break;
                    case Code.Brtrue_S: instruction.OpCode = OpCodes.Brtrue; break;
                    case Code.Beq_S: instruction.OpCode = OpCodes.Beq; break;
                    case Code.Bge_S: instruction.OpCode = OpCodes.Bge; break;
                    case Code.Bge_Un_S: instruction.OpCode = OpCodes.Bge_Un; break;
                    case Code.Bgt_S: instruction.OpCode = OpCodes.Bgt; break;
                    case Code.Bgt_Un_S: instruction.OpCode = OpCodes.Bgt_Un; break;
                    case Code.Ble_S: instruction.OpCode = OpCodes.Ble; break;
                    case Code.Ble_Un_S: instruction.OpCode = OpCodes.Ble_Un; break;
                    case Code.Blt_S: instruction.OpCode = OpCodes.Blt; break;
                    case Code.Blt_Un_S: instruction.OpCode = OpCodes.Blt_Un; break;
                    case Code.Bne_Un_S: instruction.OpCode = OpCodes.Bne_Un; break;
                    case Code.Leave_S: instruction.OpCode = OpCodes.Leave; break;
                }
            }
        }
    }
}
