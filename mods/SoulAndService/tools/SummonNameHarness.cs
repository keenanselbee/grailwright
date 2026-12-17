namespace Awaken.TG.Main.Locations
{
    public sealed class LocationTemplate
    {
        public string GUID;
    }

    public sealed class Location
    {
        public LocationTemplate Template;
        public string DisplayName { get { return ""; } }
    }
}

namespace Awaken.Utility
{
    public static class LocalizationHelper
    {
        public static string Translation;
        public static bool Throw;
        public static int Calls;

        public static string Translate(string key)
        {
            Calls++;
            if (key != "npc_GreenKnight") throw new System.Exception("Wrong localization key");
            if (Throw) throw new System.InvalidOperationException("Not ready");
            return Translation;
        }
    }
}

namespace HarmonyLib
{
    public sealed class HarmonyMethod
    {
        public System.Reflection.MethodInfo Method;
        public HarmonyMethod(System.Type type, string name)
        {
            Method = type.GetMethod(name, System.Reflection.BindingFlags.Static
                | System.Reflection.BindingFlags.NonPublic);
        }
    }

    public static class AccessTools
    {
        public static System.Reflection.MethodInfo PropertyGetter(System.Type type, string name)
        {
            return type.GetProperty(name).GetGetMethod();
        }
    }

    public sealed class Harmony
    {
        public HarmonyMethod Postfix;
        public void Patch(System.Reflection.MethodInfo original, HarmonyMethod postfix)
        {
            if (original.Name != "get_DisplayName") throw new System.Exception("Wrong getter");
            Postfix = postfix;
        }
    }
}

namespace SoulAndService
{
    public sealed class SoulAndServicePlugin
    {
        public static SoulAndServicePlugin Instance;
        public bool IsEnabled = true;
        public bool KeepVanillaSummonsEffective;
        public int Diagnostics;
        public void LogDiagnostic(string text) { Diagnostics++; }
    }
}

namespace SummonNameHarness
{
    public static class Program
    {
        public static void Main() { Run(); }

        public static void Run()
        {
            var plugin = new SoulAndService.SoulAndServicePlugin();
            SoulAndService.SoulAndServicePlugin.Instance = plugin;
            var harmony = new HarmonyLib.Harmony();
            SoulAndService.SummonNameRuntime.Patch(harmony);
            var location = new Awaken.TG.Main.Locations.Location {
                Template = new Awaken.TG.Main.Locations.LocationTemplate {
                    GUID = "0bc2551e1e3df0c43a781bba29d2c330" } };
            System.Action<string, string> check = (input, expected) => {
                object[] args = { location, input };
                harmony.Postfix.Method.Invoke(null, args);
                if (!string.Equals((string)args[1], expected, System.StringComparison.Ordinal))
                    throw new System.Exception("Input '" + input + "': expected '" + expected
                        + "', got '" + args[1] + "'.");
            };
            Awaken.Utility.LocalizationHelper.Translation = "Sire Bertilak";
            foreach (var input in new[] { null, "", "  ", "The_Green_Knight",
                "Spec_Summon_GreenKnight", "Summon_GreenKnight" })
                check(input, "Sire Bertilak");
            if (plugin.Diagnostics != 1) throw new System.Exception("Repeated diagnostic");
            int calls = Awaken.Utility.LocalizationHelper.Calls;
            foreach (var name in new[] { "The Green Knight", "My_Knight", "Sir Bertilak",
                "柏提拉克爵士", "Lancelot", "Sir Vast" }) check(name, name);
            if (calls != Awaken.Utility.LocalizationHelper.Calls)
                throw new System.Exception("Valid name performed localization lookup");
            location.Template.GUID = "d182cd1da53ddc54dbfecc7ccc34e1b1";
            check("The_Green_Knight", "The_Green_Knight");
            check("", "");
            location.Template.GUID = "0BC2551E1E3DF0C43A781BBA29D2C330";
            plugin.IsEnabled = false;
            check("The_Green_Knight", "The_Green_Knight");
            plugin.IsEnabled = true;
            plugin.KeepVanillaSummonsEffective = true;
            check("The_Green_Knight", "The_Green_Knight");
            plugin.KeepVanillaSummonsEffective = false;
            Awaken.Utility.LocalizationHelper.Throw = true;
            check("The_Green_Knight", "Sir Bertilak");
            Awaken.Utility.LocalizationHelper.Throw = false;
            Awaken.Utility.LocalizationHelper.Translation = "  ";
            check("", "Sir Bertilak");
            Awaken.Utility.LocalizationHelper.Translation = "柏提拉克爵士";
            check("The_Green_Knight", "柏提拉克爵士");
            SoulAndService.SummonNameRuntime.Shutdown();
            check("The_Green_Knight", "柏提拉克爵士");
            if (plugin.Diagnostics != 2) throw new System.Exception("Lifecycle did not reset diagnostic");
            location.Template = null;
            check("The_Green_Knight", "The_Green_Knight");
            location = null;
            check("", "");
            SoulAndService.SoulAndServicePlugin.Instance = null;
            check("", "");
        }
    }
}
