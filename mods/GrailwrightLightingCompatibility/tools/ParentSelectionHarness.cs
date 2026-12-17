using System;
using System.IO;
using System.Reflection;
using GrailwrightLightingCompatibility;

public static class ParentSelectionHarness
{
    public static int Main(string[] args)
    {
        try
        {
            Type patcher = typeof(LightingCompatibilityPatcher);
            patcher.GetField("startupActive", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, true);
            MethodInfo load = patcher.GetMethod("LoadParent", BindingFlags.NonPublic | BindingFlags.Static);
            if (args[1] == "unknown")
            {
                try { load.Invoke(null, new object[] { args[0] }); }
                catch (TargetInvocationException error)
                {
                    if (error.InnerException.Message.Contains("unreviewed binary"))
                    {
                        Console.WriteLine("PASS: unknown same-label parent rejected before load or mutation.");
                        return 0;
                    }
                    throw;
                }
                throw new InvalidOperationException("Unknown broken parent must be rejected.");
            }
            var parent = (Assembly)load.Invoke(null, new object[] { args[0] });
            string path = Path.GetFullPath(args[0]);
            if (LightingCompatibilityPatcher.IsRepaired(parent) || parent.Location != path ||
                (string)parent.GetType("TGContactShadows.Plugin").GetMethod("Location").Invoke(null, null) != path ||
                !object.ReferenceEquals(parent, load.Invoke(null, new object[] { args[0] })))
                throw new InvalidOperationException("Native-fixed parent must load unchanged, retain Location, and reuse its assembly.");
            Console.WriteLine("PASS: authored native-fixed parent bypassed all repair, retained real Location, and reused its assembly.");
            return 0;
        }
        catch (Exception error) { Console.WriteLine(error); return 1; }
    }
}
