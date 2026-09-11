using System;
using System.Collections.Generic;
using System.Reflection;
using Awaken.Kandra;
using Awaken.TG.MVC;
using Awaken.TG.Main.Fights.NPCs;
using Awaken.TG.Main.Locations;
using Awaken.Utility.Animations;
using HarmonyLib;
using UnityEngine;

namespace SoulAndService
{
    // Visual-only lifecycle: never creates loot, spends soul portions, replays
    // death stories, or substitutes a new source identity.
    internal static class MinibossCorpseRuntime
    {
        private static readonly FieldInfo IsRestoring =
            AccessTools.Field(typeof(NpcDummy), "_isRestoring");
        private static readonly FieldInfo FromAttachment =
            AccessTools.Field(typeof(NpcDummy), "_fromAttachment");

        internal static void Install(Harmony harmony)
        {
            if (IsRestoring == null || FromAttachment == null)
                throw new MissingFieldException("NpcDummy restoration metadata changed.");
            harmony.Patch(AccessTools.Method(typeof(NpcDummy), "AfterVisualLoaded"),
                prefix: new HarmonyMethod(typeof(MinibossCorpseRuntime), nameof(BeforeVisualLoaded))
                { priority = Priority.Last });
            harmony.Patch(AccessTools.Method(typeof(NpcDummy), "OnFullyInitialized"),
                postfix: new HarmonyMethod(typeof(MinibossCorpseRuntime), nameof(AfterFullyInitialized)));
            harmony.Patch(AccessTools.Method(typeof(NpcDummy), "OnSave"),
                prefix: new HarmonyMethod(typeof(MinibossCorpseRuntime), nameof(BeforeSave)));
            harmony.Patch(AccessTools.Method(typeof(Model), "DiscardInternal"),
                prefix: new HarmonyMethod(typeof(MinibossCorpseRuntime), nameof(BeforeDiscard)));
            harmony.Patch(AccessTools.Method(typeof(Location), "SetInteractability"),
                prefix: new HarmonyMethod(typeof(MinibossCorpseRuntime), nameof(BeforeInteractability)),
                postfix: new HarmonyMethod(typeof(MinibossCorpseRuntime), nameof(AfterInteractability)));
        }

        private static void BeforeVisualLoaded(NpcDummy __instance, Transform parentTransform)
        {
            if ((bool)IsRestoring.GetValue(__instance)
                && !(bool)FromAttachment.GetValue(__instance)
                && SoulSalvageRuntime.CanManageMinibossCorpseVisual(__instance))
                Begin(__instance, parentTransform, false);
        }

        private static void BeforeInteractability(Location __instance, out bool __state)
        {
            __state = ReferenceEquals(__instance.Interactability, LocationInteractability.Hidden);
        }

        private static void AfterFullyInitialized(NpcDummy __instance)
        {
            __instance.OnCompletelyInitialized(SoulSalvageRuntime.EnsureMinibossCorpseSaved);
        }

        private static void BeforeSave(NpcDummy __instance)
        {
            SoulSalvageRuntime.EnsureMinibossCorpseSaved(__instance);
        }

        private static void BeforeDiscard(Model __instance, bool fromDomainDrop)
        {
            SoulSalvageRuntime.TraceMinibossSourceDiscard(__instance as Location, fromDomainDrop);
        }

        private static void AfterInteractability(Location __instance, bool __state)
        {
            if (!__state || ReferenceEquals(__instance.Interactability, LocationInteractability.Hidden))
                return;
            NpcDummy dummy = __instance.TryGetElement<NpcDummy>();
            if (SoulSalvageRuntime.CanManageMinibossCorpseVisual(dummy))
                Begin(dummy, dummy.ParentTransform, true);
        }

        private static void Begin(NpcDummy dummy, Transform root, bool resumePhysics)
        {
            if (root == null || root.GetComponent<MinibossCorpseSettle>() != null)
                return;
            // A normal-priority addon prefix runs first on native restore. Let
            // its existing settle controller own rendering instead of capturing
            // one another's temporary hidden states. No assembly dependency.
            foreach (MonoBehaviour behaviour in root.GetComponents<MonoBehaviour>())
                if (behaviour != null && behaviour.GetType().FullName
                    == "Keenan.TGFoA.PersistentCorpsesAddon.CorpseSettleController")
                    return;
            root.gameObject.AddComponent<MinibossCorpseSettle>().Initialize(dummy, root, resumePhysics);
        }
    }

    public sealed class MinibossCorpseSettle : MonoBehaviour
    {
        private readonly Dictionary<Renderer, bool> _renderers = new Dictionary<Renderer, bool>();
        private readonly Dictionary<KandraRenderer, bool> _kandra = new Dictionary<KandraRenderer, bool>();
        private NpcDummy _dummy;
        private Transform _root;
        private Rigidbody[] _bodies = new Rigidbody[0];
        private bool _initialized;
        private bool _finished;
        private bool _resumePhysics;
        private float _physicsSeconds;
        private float _nextScan;
        private int _stableSteps;

        internal void Initialize(NpcDummy dummy, Transform root, bool resumePhysics)
        {
            _dummy = dummy;
            _root = root;
            _resumePhysics = resumePhysics;
            Conceal();
            dummy.OnCompletelyInitialized(OnInitialized);
        }

        private void OnInitialized(NpcDummy dummy)
        {
            if (_finished || this == null || _root == null)
                return;
            try
            {
                Conceal();
                _bodies = _root.GetComponentsInChildren<Rigidbody>(true);
                // Native load has already selected ragdoll versus custom death
                // animation. Never overwrite that selection on a normal load.
                if (_resumePhysics)
                {
                    bool hasDynamicBody = false;
                    foreach (Rigidbody body in _bodies)
                    {
                        if (body != null && !body.isKinematic)
                        {
                            body.WakeUp();
                            hasDynamicBody = true;
                        }
                    }
                    // Do not manufacture joints or force every collider dynamic.
                    // Only the native authored rig may rebuild a missing ragdoll.
                    RagdollController rig = _root.GetComponentInChildren<RagdollController>(true);
                    Animator[] animators = _root.GetComponentsInChildren<Animator>(true);
                    bool hasAnimation = false;
                    foreach (Animator animator in animators)
                        hasAnimation |= animator != null && animator.enabled;
                    if (!hasDynamicBody && !hasAnimation && rig != null
                        && rig.ragdollSetup != null && rig.rootBone != null)
                    {
                        rig.ApplyRagdoll();
                        _bodies = _root.GetComponentsInChildren<Rigidbody>(true);
                    }
                }
                // Initialization may itself take active frames. Start the
                // ragdoll's minimum settling window only after it exists.
                _physicsSeconds = 0f;
                _initialized = true;
            }
            catch (Exception exception)
            {
                SoulAndServicePlugin.Instance?.LogWarning(
                    "Miniboss corpse pose recovery failed: " + exception.GetBaseException().Message);
                Finish("native pose recovery unavailable; retained the original body and loot");
            }
        }

        private void FixedUpdate()
        {
            if (_finished)
                return;
            if (!SoulSalvageRuntime.CanManageMinibossCorpseVisual(_dummy))
            {
                Finish("corpse feature disabled, source hidden, or source unloaded");
                return;
            }
            // Pauses and loading screens must not spend the settling window.
            _physicsSeconds += Time.fixedDeltaTime;
            if (!_initialized)
            {
                if (_physicsSeconds >= 10f)
                    Finish("initialization timeout; retained native body");
                return;
            }
            int dynamicCount = 0;
            bool settled = true;
            foreach (Rigidbody body in _bodies)
            {
                if (body == null || body.isKinematic)
                    continue;
                dynamicCount++;
                if (!body.IsSleeping() && (body.linearVelocity.sqrMagnitude > 0.0064f
                    || body.angularVelocity.sqrMagnitude > 0.0225f))
                    settled = false;
            }
            _stableSteps = settled && dynamicCount > 0 ? _stableSteps + 1 : 0;
            if ((_physicsSeconds >= 0.75f && _stableSteps >= 3) || _physicsSeconds >= 2f)
                Finish(dynamicCount == 0 ? "native animation or no usable ragdoll; retained body"
                    : _stableSteps >= 3 ? "ragdoll settled" : "bounded settling timeout");
        }

        private void LateUpdate()
        {
            if (!_finished && !_initialized && _physicsSeconds >= _nextScan)
            {
                _nextScan = _physicsSeconds + 0.1f;
                Conceal();
            }
            if (!_finished)
            {
                foreach (Renderer renderer in _renderers.Keys)
                    if (renderer != null)
                        renderer.forceRenderingOff = true;
                foreach (KandraRenderer renderer in _kandra.Keys)
                    if (renderer != null)
                        renderer.enabled = false;
            }
        }

        private void Conceal()
        {
            if (_root == null)
                return;
            foreach (Renderer renderer in _root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || _renderers.ContainsKey(renderer))
                    continue;
                _renderers.Add(renderer, renderer.forceRenderingOff);
                renderer.forceRenderingOff = true;
            }
            foreach (KandraRenderer renderer in _root.GetComponentsInChildren<KandraRenderer>(true))
            {
                if (renderer == null || _kandra.ContainsKey(renderer))
                    continue;
                _kandra.Add(renderer, renderer.enabled);
                renderer.enabled = false;
            }
        }

        private void Finish(string reason)
        {
            if (_finished)
                return;
            _finished = true;
            RestoreRenderers();
            SoulAndServicePlugin.Instance?.LogDiagnostic("Miniboss corpse visual: " + reason + ".");
            Destroy(this);
        }

        private void RestoreRenderers()
        {
            foreach (KeyValuePair<Renderer, bool> entry in _renderers)
                if (entry.Key != null)
                    entry.Key.forceRenderingOff = entry.Value;
            foreach (KeyValuePair<KandraRenderer, bool> entry in _kandra)
                if (entry.Key != null)
                    entry.Key.enabled = entry.Value;
            _renderers.Clear();
            _kandra.Clear();
        }

        private void OnDestroy()
        {
            RestoreRenderers();
        }
    }
}
