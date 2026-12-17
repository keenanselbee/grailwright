using System;

namespace FirstPersonArmsAdjusterTests
{
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero { get { return new Vector3(); } }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
    }

    public sealed class Transform
    {
        public Vector3 localPosition;
        public Transform parent;
        public bool rotatedAndScaled;
        public Vector3 InverseTransformVector(Vector3 value)
        {
            return rotatedAndScaled ? new Vector3(value.y / 2, -value.x / 3, value.z / 4) : value;
        }
        public Vector3 TransformVector(Vector3 value)
        {
            return rotatedAndScaled ? new Vector3(-value.y * 3, value.x * 2, value.z * 4) : value;
        }
    }

    public sealed class AttachedEffects
    {
        // PRODUCTION_STATE
        // PRODUCTION_UPDATE
        // PRODUCTION_LATE_UPDATE

        private Transform effect;
        private PresentationEffectOffsetState state;
        private Vector3 offset;
        private bool bodyCompensated;
        private bool rendering;
        private static int assertions;

        private AttachedEffects(bool bodyCompensated, bool transformedParent)
        {
            this.bodyCompensated = bodyCompensated;
            effect = new Transform { parent = new Transform { rotatedAndScaled = transformedParent } };
            state = new PresentationEffectOffsetState(effect, bodyCompensated);
        }

        private void ApplyAttachedEffectOffsets() { state.Apply(offset); }
        private void RestoreAttachedEffectOffsets() { state.Restore(); }
        private void RestoreRenderOffset()
        {
            if (rendering) { state.ResumeAfterBodyRootRender(); rendering = false; }
        }
        private void BeginRender()
        {
            state.SuspendForBodyRootRender();
            rendering = true;
        }
        private Vector3 RenderedPosition()
        {
            Vector3 result = effect.parent.TransformVector(effect.localPosition);
            return result + (bodyCompensated && rendering ? offset : Vector3.zero);
        }
        private static void Equal(Vector3 actual, Vector3 expected, string message)
        {
            assertions++;
            if ((actual - expected).sqrMagnitude > 0.000000001f)
            {
                throw new Exception(message + ": actual (" + actual.x + ", " + actual.y + ", " + actual.z
                    + "), expected (" + expected.x + ", " + expected.y + ", " + expected.z + ")");
            }
        }

        private static void Frames(bool animated, bool bodyCompensated, bool transformedParent)
        {
            var plugin = new AttachedEffects(bodyCompensated, transformedParent);
            Vector3 native = new Vector3(0.01f, 0.02f, 0.03f);
            plugin.effect.localPosition = native;
            for (int frame = 0; frame < 30; frame++)
            {
                plugin.Update();
                Equal(plugin.effect.localPosition, native, "Update must restore the previous native pose");
                if (animated)
                {
                    native = new Vector3(frame * 0.001f, 0.02f, 0.01f + frame * 0.0005f);
                    plugin.effect.localPosition = native;
                }
                plugin.offset = new Vector3(0.04f, -0.02f, frame == 15 ? 0 : 0.30f + frame * 0.001f);
                plugin.LateUpdate();
                plugin.LateUpdate(); // Repeated apply must not accumulate translation.
                Vector3 expected = plugin.effect.parent.TransformVector(native) + plugin.offset;
                plugin.BeginRender();
                Equal(plugin.RenderedPosition(), expected, "Native animation plus exactly one presentation offset");
                plugin.RestoreRenderOffset();
                plugin.BeginRender(); // A second render must not add another offset.
                Equal(plugin.RenderedPosition(), expected, "Repeated render");
                // Leave this render interrupted: the next Update must finish it
                // before clearing attached offsets, in the production order.
            }
            plugin.Update();
            plugin.RestoreAttachedEffectOffsets();
            plugin.RestoreAttachedEffectOffsets();
            Equal(plugin.effect.localPosition, native, "Disable/cleanup restores the native pose without drift");

            // An inactive effect can retain its pose, then restart its native
            // animation when made visible on cast cancellation or recovery.
            plugin.LateUpdate();
            plugin.Update();
            native = new Vector3(0, 0, 0.01f);
            plugin.effect.localPosition = native;
            plugin.LateUpdate();
            plugin.BeginRender();
            Equal(plugin.RenderedPosition(), plugin.effect.parent.TransformVector(native) + plugin.offset,
                "Reactivation after native pose reset");
            plugin.RestoreRenderOffset();
            plugin.RestoreAttachedEffectOffsets();
            Equal(plugin.effect.localPosition, native, "Cleanup after completed render");
        }

        public static void Run()
        {
            foreach (bool animated in new[] { false, true })
                foreach (bool body in new[] { false, true })
                    foreach (bool transformed in new[] { false, true })
                        Frames(animated, body, transformed);
            Console.WriteLine("Attached-effect executable regression: " + assertions + " assertions passed.");
        }

        // Unrelated frame work is deliberately inert in this narrow fixture.
        private void RestoreHeadBob() { }
        private void UpdateFinisherGuardBlend() { }
        private void UpdateSprintShoulderRetractionBlend() { }
        private void UpdateTorsoRendererRetractionRig() { }
        private void UpdateFinisherTorsoRendererVisibility() { }
        private void UpdateHeadBob() { }
        private void UpdateFireplaceOffsetBlend() { }
        private void UpdateBowDrawGuardBlend() { }
        private void UpdateHeldMeleeOffsetBlend() { }
        private void UpdateSprintAttackOffsetBlend() { }
        private void UpdateDodgeShoulderRetractionBlend() { }
        private void UpdateSheathingOffsetBlend() { }
    }
}
