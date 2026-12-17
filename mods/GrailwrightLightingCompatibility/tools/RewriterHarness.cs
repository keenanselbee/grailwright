using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using GrailwrightLightingCompatibility;

public static class RewriterHarness
{
    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new InvalidOperationException(message);
    }

    public static int Main(string[] args)
    {
        try
        {
            byte[] original = File.ReadAllBytes(args[0]);
            string originalPath = Path.GetFullPath(args[0]);
            using (var runtime = AssemblyDefinition.ReadAssembly(args[1]))
            {
                MethodDefinition getter = runtime.MainModule.GetType("UnityEngine.SceneManagement.Scene").Methods.Single(method => method.Name == "get_handle");
                MethodDefinition conversion = runtime.MainModule.GetType("UnityEngine.SceneManagement.SceneHandle").Methods.Single(method => method.Name == "op_Implicit");
                using (var parent = AssemblyDefinition.ReadAssembly(new MemoryStream(original)))
                {
                    Require(SceneHandleRewriter.CountLegacyHandles(parent) == 3, "Expected three legacy references.");
                    SceneHandleRewriter.Rewrite(parent, "FixtureLighting.Manager", 2, getter, conversion, originalPath);
                    Require(SceneHandleRewriter.CountLegacyHandles(parent) == 0, "All legacy references must be removed.");
                    using (var output = new MemoryStream())
                    {
                        parent.Write(output);
                        var loaded = Assembly.Load(output.ToArray());
                        var manager = Activator.CreateInstance(loaded.GetType("FixtureLighting.Manager"));
                        manager.GetType().GetMethod("Awake").Invoke(manager, null);
                        Require((int)manager.GetType().GetField("Last").GetValue(manager) == 37, "Repaired Awake must preserve integer behavior.");
                        manager.GetType().GetField("Last").SetValue(manager, -1);
                        manager.GetType().GetMethod("Update").Invoke(manager, null);
                        Require((int)manager.GetType().GetField("Last").GetValue(manager) == 37, "Repaired Update must preserve integer behavior.");
                        Type plugin = loaded.GetType("FixtureLighting.Plugin");
                        plugin.GetMethod("InitializeCommon").Invoke(null, new object[] { null });
                        Require((string)plugin.GetField("Directory").GetValue(null) == Path.GetDirectoryName(originalPath), "Original JSON directory must survive memory loading.");
                    }
                }
                using (var changed = AssemblyDefinition.ReadAssembly(new MemoryStream(original)))
                {
                    byte[] before;
                    using (var snapshot = new MemoryStream()) { changed.Write(snapshot); before = snapshot.ToArray(); }
                    bool rejected = false;
                    try { SceneHandleRewriter.Rewrite(changed, "FixtureLighting.Manager", 1, getter, conversion, originalPath); }
                    catch (InvalidOperationException) { rejected = true; }
                    Require(rejected, "Changed call counts must be rejected.");
                    using (var after = new MemoryStream())
                    {
                        changed.Write(after);
                        Require(before.SequenceEqual(after.ToArray()), "Rejected preflight must leave IL unchanged.");
                    }
                }
            }
            Require(original.SequenceEqual(File.ReadAllBytes(originalPath)), "Original parent bytes must remain unchanged.");
            Console.WriteLine("PASS: repaired Awake/Update, original JSON path, all-site scan, changed-count atomic rejection, and original bytes.");
            return 0;
        }
        catch (Exception error) { Console.WriteLine(error); return 1; }
    }
}
