using UnityEngine;

namespace BattleImpactLab
{
    public enum NativeParticleKind { Slash, Ink }
    public enum NativeZoomMode { Off, In, Out }

    public sealed class NativeEffectOptions : MonoBehaviour
    {
        public bool ParticleEnabled = true, CameraEnabled = true;
        public NativeParticleKind ParticleKind;
        public Sprite CustomSprite;
        [Min(.01f)] public float ParticleScale = 1;
        public Color ParticleColor = Color.white;
        [Min(.01f)] public float ParticleLifetime = .2f;
        [Header("Legacy direct-call tuning (bus presenter owns screen tuning when assigned)")]
        public NativeZoomMode ZoomMode = NativeZoomMode.Off;
        [Range(.1f, 2f)] public float ZoomScale = .9f;
        [Min(.01f)] public float ZoomDuration = .2f;
        public bool ShakeOnHit = true, ShakeOnComboSuccess = true;
        [Min(0)] public float HitShakeStrength = .06f, ComboShakeStrength = .12f;
        [Min(.01f)] public float HitShakeDuration = .12f, ComboShakeDuration = .2f;
        public NativeParticleEffect Particles;
        public NativeCameraEffect CameraEffect;
        [Tooltip("Assign the bus presenter to give it exclusive camera ownership.")]
        public NativeScreenPresentation ScreenPresentation;

        void Awake() { EnsureReferences(); }
        void EnsureReferences()
        {
            if (Particles == null)
            {
                var go = new GameObject("Attack image effect");
                go.transform.SetParent(transform, false);
                Particles = go.AddComponent<NativeParticleEffect>();
            }
            if (CameraEffect == null)
            {
                var go = new GameObject("Camera effect");
                go.transform.SetParent(transform, false);
                CameraEffect = go.AddComponent<NativeCameraEffect>();
            }
        }
        public void EmitAttack(Vector3 point, Vector2 direction, double now)
        {
            EmitParticleAttack(point, direction, now);
        }
        // Legacy cast-only fallback. Screen effects consume NativePresentationEvents.
        public void EmitParticleAttack(Vector3 point, Vector2 direction, double now)
        {
            if (!isActiveAndEnabled) return;
            EnsureReferences();
            if (ParticleEnabled && Particles.isActiveAndEnabled)
                Particles.Emit(point, direction, now, ParticleKind, CustomSprite, ParticleScale, ParticleColor, ParticleLifetime);
        }
        public void Hit(double now)
        {
            if (ScreenPresentation != null) return;
            if (!isActiveAndEnabled || !CameraEnabled || !ShakeOnHit) return;
            EnsureReferences();
            if (CameraEffect.isActiveAndEnabled) CameraEffect.Shake(now, HitShakeStrength, HitShakeDuration);
        }
        public void ComboSuccess(double now)
        {
            if (ScreenPresentation != null) return;
            if (!isActiveAndEnabled || !CameraEnabled || !ShakeOnComboSuccess) return;
            EnsureReferences();
            if (CameraEffect.isActiveAndEnabled) CameraEffect.Shake(now, ComboShakeStrength, ComboShakeDuration);
        }
        public void Tick(double now)
        {
            if (!isActiveAndEnabled) return;
            EnsureReferences();
            if (ParticleEnabled) Particles.Tick(now); else Particles.Clear();
            // A bus presenter exclusively owns the camera when assigned by integration.
            if (ScreenPresentation != null) return;
            if (CameraEnabled)
            {
                if (ZoomMode == NativeZoomMode.Off) CameraEffect.CancelZoom();
                if (!ShakeOnHit && !ShakeOnComboSuccess) CameraEffect.CancelShake();
                CameraEffect.Tick(now);
            }
            else CameraEffect.Clear();
        }
        void OnValidate()
        {
            if (!Application.isPlaying) return;
            if (!ParticleEnabled && Particles != null) Particles.Clear();
            if (CameraEffect == null) return;
            if (ScreenPresentation != null)
            {
                if (!CameraEnabled) CameraEffect.Clear();
                return;
            }
            if (!CameraEnabled) CameraEffect.Clear();
            else
            {
                if (ZoomMode == NativeZoomMode.Off) CameraEffect.CancelZoom();
                if (!ShakeOnHit && !ShakeOnComboSuccess) CameraEffect.CancelShake();
            }
        }
        void OnDisable()
        {
            if (Particles != null) Particles.Clear();
            if (CameraEffect != null) CameraEffect.Clear();
            if (ScreenPresentation != null) ScreenPresentation.Clear();
        }
    }
}
