$ErrorActionPreference = 'Stop'
$modRoot = Split-Path -Parent $PSScriptRoot
$tracking = Get-Content -LiteralPath (Join-Path $modRoot 'src\SceneTracking.cs') -Raw
$harness = @'
using System;
namespace UnityEngine.SceneManagement
{
    public struct Scene { public int Identity; }
    public enum LoadSceneMode { Single, Additive }
    public static class SceneManager
    {
        public static event Action<Scene, LoadSceneMode> sceneLoaded;
        public static event Action<Scene> sceneUnloaded;
        public static event Action<Scene, Scene> activeSceneChanged;
        public static Scene Active;
        public static Scene GetActiveScene() { return Active; }
        public static void Load() { if (sceneLoaded != null) sceneLoaded(Active, LoadSceneMode.Additive); }
        public static void Unload() { if (sceneUnloaded != null) sceneUnloaded(Active); }
        public static void Change(Scene next)
        {
            Scene previous = Active; Active = next;
            if (activeSceneChanged != null) activeSceneChanged(previous, next);
        }
    }
}
namespace TGAllLightsCastShadowsAddon
{
    public sealed partial class Plugin
    {
        private UnityEngine.SceneManagement.Scene _managedScene;
        private bool _managedSettingsDirty;
        private float _nextManagedSelectionRefresh = 10f;
        private bool _hasDawnDuskSceneSnapshot = true;
        private bool _dawnDuskSettingsDirty;
        private float _nextDawnDuskUpdate = 10f;
        public int Restores;
        public int Invalidations;
        public int ScanRequests;
        private void BeforeDawnDuskSceneTransition() { Invalidations++; }
        private void RestoreAllManagedLights(string reason) { Restores++; }
        private void NudgeParentScan() { ScanRequests++; }
        public static void Run()
        {
            var plugin = new Plugin();
            plugin.SubscribeSceneTracking(); plugin.SubscribeSceneTracking();
            UnityEngine.SceneManagement.SceneManager.Load();
            Check(plugin.ScanRequests == 1 && plugin.Restores == 0, "duplicate subscription/additive ownership");
            Check(!plugin._hasDawnDuskSceneSnapshot && plugin._dawnDuskSettingsDirty && plugin._nextDawnDuskUpdate == 0f, "additive discovery invalidation");
            Check(plugin._managedSettingsDirty && plugin._nextManagedSelectionRefresh == 0f, "refresh invalidation");
            UnityEngine.SceneManagement.SceneManager.Unload();
            UnityEngine.SceneManagement.SceneManager.Load();
            Check(plugin.Restores == 0 && plugin.Invalidations == 0, "surviving ownership on additive membership");
            Check(plugin.ScanRequests == 3, "empty-cache rediscovery request");
            UnityEngine.SceneManagement.SceneManager.Change(new UnityEngine.SceneManagement.Scene { Identity = 17 });
            Check(plugin._managedScene.Identity == 17 && plugin.Restores == 1, "active scene transition");
            plugin.UnsubscribeSceneTracking(); plugin.UnsubscribeSceneTracking();
            UnityEngine.SceneManagement.SceneManager.Load();
            UnityEngine.SceneManagement.SceneManager.Unload();
            UnityEngine.SceneManagement.SceneManager.Change(new UnityEngine.SceneManagement.Scene());
            Check(plugin.Restores == 1 && plugin.Invalidations == 1 && plugin.ScanRequests == 4, "unload subscription cleanup");
        }
        private static void Check(bool value, string message)
        {
            if (!value) throw new Exception(message);
        }
    }
}
'@
Add-Type -TypeDefinition ('using System;' + $tracking + $harness.Replace('using System;', ''))
[TGAllLightsCastShadowsAddon.Plugin]::Run()
$controllers = Get-Content -LiteralPath (Join-Path $modRoot 'src\ManagedShadowController.cs'), (Join-Path $modRoot 'src\DawnDuskShadowController.cs') -Raw
if (($controllers -join "`n") -match '\.handle\b|_dawnDuskSceneSignature') {
    throw 'Obsolete scene handle or hashed membership remains in controllers.'
}
Write-Host 'Scene tracking: event invalidation, reused identities, active scenes, and unsubscribe checks passed.'
