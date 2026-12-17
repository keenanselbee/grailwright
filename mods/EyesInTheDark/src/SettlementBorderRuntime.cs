using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using UnityEngine.VFX;

namespace EyesInTheDark
{
    // The shipped graph exposes only Spawn and VisibilityRange. Its colors are
    // constants, so use a privately loaded variant rather than changing the
    // shared native asset or pretending an unexposed VFX property is writable.
    internal sealed class SettlementBorderRuntime
    {
        private const string RepellerTypeName =
            "Awaken.TG.Graphics.DayNightSystem.WyrdnightSplineRepeller";
        private static readonly int SpawnId = Shader.PropertyToID("Spawn");
        private static readonly int VisibilityRangeId = Shader.PropertyToID("VisibilityRange");
        private static SettlementBorderRuntime _instance;

        private readonly ManualLogSource _log;
        private readonly Dictionary<int, BorderState> _states = new Dictionary<int, BorderState>();
        private readonly List<int> _staleIds = new List<int>();
        private FieldInfo _visualEffectField;
        private Task<PreparedBundle> _preparation;
        private AssetBundleCreateRequest _loadRequest;
        private AssetBundle _bundle;
        private VisualEffectAsset _purpleAsset;
        private VisualEffectAsset _nativeAsset;
        private VisualEffectAsset _buildingNativeAsset;
        private byte[] _sourceBytes;
        private Color _desiredColor;
        private float _desiredIntensity;
        private Color _buildingColor;
        private float _buildingIntensity;
        private Color _loadedColor;
        private float _loadedIntensity;
        private float _nextBuildTime;
        private bool _active;
        private bool _configured;
        private bool _failed;
        private bool _released;

        public SettlementBorderRuntime(ManualLogSource log)
        {
            _log = log;
            _instance = this;
        }

        public void Patch(Harmony harmony)
        {
            try
            {
                Type type = AccessTools.TypeByName(RepellerTypeName);
                _visualEffectField = type == null ? null : AccessTools.Field(type, "visualEffect");
                MethodInfo update = type == null ? null : AccessTools.Method(type, "UnityUpdate");
                if (_visualEffectField == null || _visualEffectField.FieldType != typeof(VisualEffect)
                    || update == null)
                {
                    throw new MissingMemberException("Settlement border effect binding changed.");
                }
                // Observes the native update; never suppresses events or protection logic.
                harmony.Patch(update, postfix: new HarmonyMethod(
                    typeof(SettlementBorderRuntime), nameof(RepellerUpdatePostfix)));
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        public void Update(bool active, Color color, float intensity)
        {
            if (_released || _failed)
            {
                return;
            }
            try
            {
                _active = active;
                intensity = Mathf.Clamp(intensity, 0f, 3f);
                if (!_configured || !WyrdVisualMath.Approximately(color, _desiredColor)
                    || Mathf.Abs(intensity - _desiredIntensity) > 0.0001f)
                {
                    _configured = true;
                    _desiredColor = color;
                    _desiredIntensity = intensity;
                    // Coalesce slider edits; a graph is never rebuilt for threat ticks.
                    _nextBuildTime = Time.unscaledTime + 0.5f;
                }

                CompletePreparation();
                if (!_active)
                {
                    ReleaseOwnedAssets();
                    _nativeAsset = null;
                    return;
                }

                _staleIds.Clear();
                foreach (KeyValuePair<int, BorderState> pair in _states)
                {
                    BorderState state = pair.Value;
                    if (state.Repeller == null || !state.Repeller.isActiveAndEnabled
                        || state.Effect == null || !state.Effect.isActiveAndEnabled)
                    {
                        Restore(state);
                        _staleIds.Add(pair.Key);
                    }
                    else if (state.Effect.visualEffectAsset != state.Original
                        && state.Effect.visualEffectAsset != _purpleAsset)
                    {
                        // Another owner replaced the graph; leave its choice alone.
                        _staleIds.Add(pair.Key);
                    }
                    else if (_purpleAsset != null)
                    {
                        Apply(state);
                    }
                }
                foreach (int id in _staleIds)
                {
                    _states.Remove(id);
                }
                if (_states.Count == 0)
                {
                    ReleaseOwnedAssets();
                    _nativeAsset = null;
                }

                bool current = _purpleAsset != null
                    && WyrdVisualMath.Approximately(_loadedColor, _desiredColor)
                    && Mathf.Abs(_loadedIntensity - _desiredIntensity) <= 0.0001f;
                if (!current && _states.Count > 0 && _preparation == null
                    && _loadRequest == null && Time.unscaledTime >= _nextBuildTime)
                {
                    BeginPreparation();
                }
            }
            catch (Exception exception)
            {
                Fail(exception);
            }
        }

        private void BeginPreparation()
        {
            _buildingColor = _desiredColor;
            _buildingIntensity = _desiredIntensity;
            _buildingNativeAsset = _nativeAsset;
            Color color = _buildingColor;
            float intensity = _buildingIntensity;
            byte[] cached = _sourceBytes;
            string path = Path.Combine(Application.dataPath, "StreamingAssets", "aa",
                "StandaloneWindows64", SettlementEffectBundle.SourceFileName);
            _preparation = Task.Run(() =>
            {
                try
                {
                    byte[] source = cached;
                    if (source == null)
                    {
                        FileInfo file = new FileInfo(path);
                        if (!file.Exists || file.Length > 16 * 1024 * 1024)
                        {
                            throw new InvalidDataException("Supported settlement effect bundle is missing or changed.");
                        }
                        source = File.ReadAllBytes(path);
                    }
                    return new PreparedBundle
                    {
                        Source = source,
                        Bytes = SettlementEffectBundle.Create(source, color.r, color.g, color.b, intensity)
                    };
                }
                catch (Exception exception)
                {
                    // Observe worker failures even when teardown happens before polling.
                    return new PreparedBundle { Error = exception };
                }
            });
        }

        private void CompletePreparation()
        {
            if (_preparation != null && _preparation.IsCompleted)
            {
                PreparedBundle prepared = _preparation.Result;
                _preparation = null;
                if (prepared.Error != null)
                {
                    throw new InvalidOperationException("Could not prepare private settlement colors.", prepared.Error);
                }
                _sourceBytes = prepared.Source;
                if (_buildingNativeAsset != _nativeAsset
                    || !WyrdVisualMath.Approximately(_buildingColor, _desiredColor)
                    || Mathf.Abs(_buildingIntensity - _desiredIntensity) > 0.0001f)
                {
                    return;
                }
                AssetBundleCreateRequest request = AssetBundle.LoadFromMemoryAsync(prepared.Bytes);
                if (request == null)
                {
                    throw new InvalidOperationException("Unity did not start loading the private settlement effect.");
                }
                _loadRequest = request;
                request.completed += operation =>
                {
                    if ((_released || _failed) && ReferenceEquals(_loadRequest, request))
                    {
                        _loadRequest = null;
                        if (request.assetBundle != null)
                        {
                            request.assetBundle.Unload(true);
                        }
                    }
                };
            }

            if (_loadRequest == null || !_loadRequest.isDone)
            {
                return;
            }
            AssetBundle nextBundle = _loadRequest.assetBundle;
            _loadRequest = null;
            if (nextBundle == null)
            {
                throw new InvalidOperationException("Unity rejected the private settlement effect bundle.");
            }
            if (_buildingNativeAsset != _nativeAsset
                || !WyrdVisualMath.Approximately(_buildingColor, _desiredColor)
                || Mathf.Abs(_buildingIntensity - _desiredIntensity) > 0.0001f)
            {
                nextBundle.Unload(true);
                return;
            }
            try
            {
                VisualEffectAsset nextAsset = nextBundle.LoadAsset<VisualEffectAsset>(
                    SettlementEffectBundle.EffectAssetPath);
                if (nextAsset == null)
                {
                    throw new InvalidOperationException("Private settlement graph was not found in its bundle.");
                }
                RestoreAll();
                if (_bundle != null)
                {
                    _bundle.Unload(true);
                }
                _bundle = nextBundle;
                _purpleAsset = nextAsset;
                _loadedColor = _buildingColor;
                _loadedIntensity = _buildingIntensity;
                _log.LogInfo("Settlement border color variant loaded; native protection remains unchanged.");
            }
            catch
            {
                nextBundle.Unload(true);
                throw;
            }
        }

        private void Observe(object repeller)
        {
            if (!_active || _failed || _released || _visualEffectField == null)
            {
                return;
            }
            Behaviour component = repeller as Behaviour;
            VisualEffect effect = _visualEffectField.GetValue(repeller) as VisualEffect;
            if (component == null || !component.isActiveAndEnabled || effect == null
                || !effect.isActiveAndEnabled || effect.visualEffectAsset == null)
            {
                return;
            }
            int id = effect.GetInstanceID();
            if (_states.ContainsKey(id))
            {
                return;
            }
            if (effect.visualEffectAsset == _purpleAsset
                || !string.Equals(effect.visualEffectAsset.name,
                    SettlementEffectBundle.EffectName, StringComparison.Ordinal)
                || !effect.HasFloat(SpawnId) || !effect.HasVector2(VisibilityRangeId))
            {
                return;
            }
            if (_nativeAsset != effect.visualEffectAsset)
            {
                // Addressables can reload this graph and its external textures on
                // travel. Never reuse a clone tied to a previous native instance.
                ReleaseOwnedAssets();
                if (_states.Count != 0)
                {
                    throw new InvalidOperationException("Previous settlement effects could not be restored.");
                }
                _nativeAsset = effect.visualEffectAsset;
            }
            BorderState state = new BorderState
            {
                Repeller = component,
                Effect = effect,
                Original = effect.visualEffectAsset
            };
            _states.Add(id, state);
            if (_purpleAsset != null)
            {
                Apply(state);
            }
        }

        private void Apply(BorderState state)
        {
            if (state.Effect.visualEffectAsset == state.Original)
            {
                Swap(state.Effect, _purpleAsset);
            }
        }

        private void Restore(BorderState state)
        {
            if (state.Effect != null && _purpleAsset != null
                && state.Effect.visualEffectAsset == _purpleAsset)
            {
                if (state.Original == null)
                {
                    throw new InvalidOperationException("The original settlement graph unloaded before its renderer.");
                }
                Swap(state.Effect, state.Original);
            }
        }

        private static void Swap(VisualEffect effect, VisualEffectAsset asset)
        {
            float spawn = effect.GetFloat(SpawnId);
            Vector2 range = effect.GetVector2(VisibilityRangeId);
            bool paused = effect.pause;
            effect.visualEffectAsset = asset;
            effect.SetFloat(SpawnId, spawn);
            effect.SetVector2(VisibilityRangeId, range);
            effect.pause = paused;
        }

        private void RestoreAll()
        {
            foreach (BorderState state in _states.Values)
            {
                Restore(state);
            }
        }

        private void Fail(Exception exception)
        {
            if (_failed)
            {
                return;
            }
            _failed = true;
            _active = false;
            _log.LogWarning("Settlement border recoloring is unavailable; keeping native visuals and protection: "
                + exception.GetBaseException().Message);
            ReleaseOwnedAssets();
        }

        public void Release()
        {
            _released = true;
            _active = false;
            ReleaseOwnedAssets();
            _sourceBytes = null;
            if (ReferenceEquals(_instance, this))
            {
                _instance = null;
            }
        }

        private void ReleaseOwnedAssets()
        {
            if (_loadRequest != null && _loadRequest.isDone)
            {
                if (_loadRequest.assetBundle != null)
                {
                    _loadRequest.assetBundle.Unload(true);
                }
                _loadRequest = null;
            }
            try
            {
                RestoreAll();
            }
            catch (Exception exception)
            {
                // Keep the owned bundle alive if a renderer could still reference it.
                _failed = true;
                _log.LogWarning("Settlement border restoration could not finish: "
                    + exception.GetBaseException().Message);
                return;
            }
            _states.Clear();
            if (_bundle != null)
            {
                _bundle.Unload(true);
                _bundle = null;
                _purpleAsset = null;
            }
        }

        private static void RepellerUpdatePostfix(object __instance)
        {
            SettlementBorderRuntime runtime = _instance;
            if (runtime == null)
            {
                return;
            }
            try
            {
                runtime.Observe(__instance);
            }
            catch (Exception exception)
            {
                runtime.Fail(exception);
            }
        }

        private sealed class BorderState
        {
            public Behaviour Repeller;
            public VisualEffect Effect;
            public VisualEffectAsset Original;
        }

        private sealed class PreparedBundle
        {
            public byte[] Source;
            public byte[] Bytes;
            public Exception Error;
        }
    }
}
