using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

namespace SoulAndService
{
    internal static class NativeSignatureProbe
    {
        internal static void Run(string assemblyPath)
        {
            assemblyPath = Path.GetFullPath(assemblyPath);
            string managed = Path.GetDirectoryName(assemblyPath);
            string harmonyPath = Path.GetFullPath(Path.Combine(managed, "..", "..", "BepInEx", "core", "0Harmony.dll"));
            List<string> references = Directory.GetFiles(managed, "*.dll").ToList();
            if (File.Exists(harmonyPath)) references.Add(harmonyPath);
            // Metadata-only loading neither initializes nor executes game or Unity code.
            using (MetadataLoadContext context = new MetadataLoadContext(new PathAssemblyResolver(references), "mscorlib"))
            {
                Assembly game = context.LoadFromAssemblyPath(assemblyPath);
                Type summon = RequireType(game, "Awaken.TG.Main.AI.SummonsAndAllies.NpcHeroSummon");
                RequireMethod(summon, "OnInitialize", "System.Void");
                RequireMethod(summon, "OnRestore", "System.Void");
                RequireMethod(summon, "LimitForCharacter", "System.Int32", "Awaken.TG.Main.Character.ICharacter");
                Type service = RequireType(game, "Awaken.TG.Main.AI.Utils.CharacterLimitedLocations");
                Type registry = service.GetNestedType("CharacterLocations", BindingFlags.NonPublic)
                    ?? throw new MissingMemberException(service.FullName, "CharacterLocations");
                const string limitedLocation = "Awaken.TG.Main.AI.Utils.ICharacterLimitedLocation";
                RequireMethod(registry, "AddLocation", "System.Void", limitedLocation);
                RequireMethod(registry, "RemoveLocation", "System.Void", limitedLocation);
                RequireMethod(registry, "LimitChanged", "System.Void", "System.Int32");
                RequireField(registry, "owner", "Awaken.TG.Main.Character.ICharacter");
                RequireField(registry, "_type", "Awaken.TG.Main.AI.Utils.CharacterLimitedLocationType");
                RequireField(registry, "_locations", limitedLocation + "[]");
                RequireField(registry, "_oldestIndex", "System.Int32");
                RequireField(registry, "_emptyCount", "System.Int32");
                RequireMethod(service, "Unregister", "System.Void", limitedLocation);
                RequireMethod(service, "HeroSummonLimitChanged", "System.Void",
                    "Awaken.TG.Main.Heroes.Stats.Stat+StatChange");
                RequireMethod(service, "AttachLimitsAfterAllStateChangesAreApplied", "System.Void",
                    "Awaken.TG.Main.Scenes.SceneLifetimeEvents");
                if (service.GetField("_registered", BindingFlags.Instance | BindingFlags.NonPublic) == null)
                {
                    throw new MissingFieldException(service.FullName, "_registered");
                }
                Type skill = RequireType(game, "Awaken.TG.Main.Skills.Units.Variables.SkillHeroSummonsLimit");
                Type closure = skill.GetNestedType("<>c__DisplayClass0_0", BindingFlags.NonPublic)
                    ?? throw new MissingMemberException(skill.FullName, "<>c__DisplayClass0_0");
                RequireMethod(closure, "<Definition>b__1", "System.Boolean", "Unity.VisualScripting.Flow");
                // Harmony resolves these original arguments by name rather than position.
                RequireParameterName(registry, "AddLocation", "location");
                RequireParameterName(service, "Unregister", "location");
                RequireParameterName(service, "HeroSummonLimitChanged", "change");
            }
            string hash;
            using (FileStream input = File.OpenRead(assemblyPath))
            using (SHA256 sha = SHA256.Create())
            {
                hash = BitConverter.ToString(sha.ComputeHash(input)).Replace("-", string.Empty);
            }
            Console.WriteLine("Installed native capacity patch signatures verified (metadata only); TG.Main.dll SHA256=" + hash);
        }

        private static Type RequireType(Assembly assembly, string name)
        {
            return assembly.GetType(name, true);
        }

        private static void RequireMethod(Type type, string name, string result, params string[] parameters)
        {
            MethodInfo method = type.GetMethod(name, BindingFlags.DeclaredOnly | BindingFlags.Instance
                | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (method == null || method.ReturnType.FullName != result
                || !method.GetParameters().Select(parameter => parameter.ParameterType.FullName).SequenceEqual(parameters))
            {
                throw new InvalidOperationException("Native capacity patch signature changed: " + type.FullName + "." + name);
            }
        }

        private static void RequireParameterName(Type type, string method, string name)
        {
            MethodInfo found = type.GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (found.GetParameters()[0].Name != name)
            {
                throw new InvalidOperationException("Native Harmony argument name changed: " + type.FullName + "." + method);
            }
        }

        private static void RequireField(Type type, string name, string expected)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null || field.FieldType.FullName != expected)
            {
                throw new InvalidOperationException("Native registry field changed: " + type.FullName + "." + name);
            }
        }
    }
}
