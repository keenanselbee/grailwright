using System;
using System.Runtime.InteropServices;

public static class MonoHarnessHost
{
    [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibrary(string path);
    [DllImport("kernel32", CharSet = CharSet.Ansi, SetLastError = true)]
    private static extern IntPtr GetProcAddress(IntPtr module, string name);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void SetPath(string path);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate void SetDirectories(string assemblyDirectory, string configurationDirectory);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr Initialize(string name, string version);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate IntPtr OpenAssembly(IntPtr domain, string path);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)] private delegate int Execute(IntPtr domain, IntPtr assembly, int count, IntPtr arguments);

    private static T Export<T>(IntPtr library, string name) where T : class
    {
        IntPtr address = GetProcAddress(library, name);
        if (address == IntPtr.Zero)
            throw new InvalidOperationException("Missing Mono embedding API: " + name);
        return Marshal.GetDelegateForFunctionPointer(address, typeof(T)) as T;
    }

    public static int Main(string[] args)
    {
        IntPtr library = LoadLibrary(args[0]);
        if (library == IntPtr.Zero)
            throw new InvalidOperationException("Cannot load the selected Mono runtime.");
        Export<SetPath>(library, "mono_set_assemblies_path")(args[1]);
        Export<SetDirectories>(library, "mono_set_dirs")(args[1], args[2]);
        Export<SetPath>(library, "mono_config_parse")(null);
        IntPtr domain = Export<Initialize>(library, "mono_jit_init_version")("LightingCompatibilityHarness", "v4.0.30319");
        IntPtr assembly = Export<OpenAssembly>(library, "mono_domain_assembly_open")(domain, args[3]);
        if (domain == IntPtr.Zero || assembly == IntPtr.Zero)
            return 2;
        int count = args.Length - 3;
        IntPtr arguments = Marshal.AllocHGlobal(IntPtr.Size * count);
        for (int index = 0; index < count; index++)
            Marshal.WriteIntPtr(arguments, index * IntPtr.Size, Marshal.StringToHGlobalAnsi(args[index + 3]));
        // The isolated host exits after the managed harness. It never starts the Unity player.
        return Export<Execute>(library, "mono_jit_exec")(domain, assembly, count, arguments);
    }
}
