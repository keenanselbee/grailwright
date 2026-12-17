using UnityEngine.SceneManagement;

namespace TGAllLightsCastShadowsAddon
{
    public sealed partial class Plugin
    {
        private bool _sceneTrackingSubscribed;

        private void SubscribeSceneTracking()
        {
            if (_sceneTrackingSubscribed)
            {
                return;
            }
            SceneManager.sceneLoaded += OnTrackedSceneLoaded;
            SceneManager.sceneUnloaded += OnTrackedSceneUnloaded;
            SceneManager.activeSceneChanged += OnTrackedActiveSceneChanged;
            _sceneTrackingSubscribed = true;
        }

        private void UnsubscribeSceneTracking()
        {
            if (!_sceneTrackingSubscribed)
            {
                return;
            }
            SceneManager.sceneLoaded -= OnTrackedSceneLoaded;
            SceneManager.sceneUnloaded -= OnTrackedSceneUnloaded;
            SceneManager.activeSceneChanged -= OnTrackedActiveSceneChanged;
            _sceneTrackingSubscribed = false;
        }

        private void OnTrackedSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            InvalidateTrackedScenes(false);
        }

        private void OnTrackedSceneUnloaded(Scene scene)
        {
            InvalidateTrackedScenes(false);
        }

        private void OnTrackedActiveSceneChanged(Scene previous, Scene current)
        {
            InvalidateTrackedScenes(true);
        }

        private void InvalidateTrackedScenes(bool activeSceneChanged)
        {
            // Events also invalidate additive scenes and reused scene identities.
            // Never collapse membership into a name, build index, or hash.
            // Keep surviving dawn/dusk ownership records on additive changes;
            // discovery prunes unloaded systems without reclaiming external edits.
            if (activeSceneChanged)
            {
                BeforeDawnDuskSceneTransition();
                RestoreAllManagedLights("active scene changed");
            }
            _hasDawnDuskSceneSnapshot = false;
            _dawnDuskSettingsDirty = true;
            _nextDawnDuskUpdate = 0f;
            _managedScene = SceneManager.GetActiveScene();
            _managedSettingsDirty = true;
            _nextManagedSelectionRefresh = 0f;
            NudgeParentScan();
        }
    }
}
