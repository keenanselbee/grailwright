using System.IO;
using System.Reflection;
using BepInEx.Logging;
using UnityEngine.SceneManagement;

namespace FixtureLighting
{
    public sealed class Manager
    {
        public int Last;
        public void Awake()
        {
            Scene scene = new Scene();
            Last = scene.handle;
        }

        public void Update()
        {
            Scene scene = new Scene();
            if (scene.handle != Last)
                Last = scene.handle;
        }
    }

    public static class Plugin
    {
        public static string Directory;
        public static void InitializeCommon(ManualLogSource log)
        {
            Directory = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        }
    }
}
