using System.Reflection;
using BepInEx;

namespace TGContactShadows
{
    [BepInPlugin("com.wessberg.tgcontactshadows", "Authored native-fixed fixture", "2.0.0")]
    public sealed class Plugin
    {
        public static string Location()
        {
            return Assembly.GetExecutingAssembly().Location;
        }
    }
}
