using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            string assemblyPath = Path.GetFullPath(args.Single());
            string managed = Path.GetDirectoryName(assemblyPath);
            // Metadata-only loading neither executes nor initializes game/Unity code.
            using (MetadataLoadContext context = new MetadataLoadContext(
                new PathAssemblyResolver(Directory.GetFiles(managed, "*.dll")), "mscorlib"))
            {
                Assembly assembly = context.LoadFromAssemblyPath(assemblyPath);
                Type saveSystem = assembly.GetType("Awaken.TG.Main.Saving.SaveSystem", true);
                MethodInfo serialize = saveSystem.GetMethod("Serialize",
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly);
                ParameterInfo[] parameters = serialize.GetParameters();
                if (serialize.ReturnType.FullName != "System.Boolean" || parameters.Length != 3
                    || parameters[0].Name != "allModels" || parameters[1].Name != "domain"
                    || parameters[0].ParameterType.GetGenericTypeDefinition().FullName != "Awaken.Utility.Collections.StructList`1"
                    || parameters[0].ParameterType.GetGenericArguments()[0].FullName != "Awaken.TG.MVC.Model"
                    || parameters[1].ParameterType.FullName != "Awaken.TG.MVC.Domains.Domain"
                    || parameters[2].ParameterType.FullName != "Awaken.TG.MVC.Serialization.IARStream")
                {
                    throw new InvalidOperationException("Installed ordinary-save Harmony target or named argument contract changed.");
                }
            }
            using (FileStream input = File.OpenRead(assemblyPath))
            using (SHA256 hash = SHA256.Create())
            {
                Console.WriteLine("Installed SaveSystem.Serialize metadata signature passed; SHA256="
                    + Convert.ToHexString(hash.ComputeHash(input)));
            }
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error);
            return 1;
        }
    }
}
