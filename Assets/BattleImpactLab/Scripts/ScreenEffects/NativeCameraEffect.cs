using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace BattleImpactLab
{
    // The early reset removes only our last contribution. Native follow (9000)
    // and skill focus (10000) then run before this component's LateUpdate.
    [DefaultExecutionOrder(20000)]
    public sealed class NativeCameraEffect : MonoBehaviour
    {
        public Camera Target;
        // Integration supplies the native map/zone clamp; this layer owns no bounds.
        public Func<Camera, Vector3, Vector3> ClampPosition;
        double now, shakeStart, zoomStart;
        float shakeDuration, shakeStrength, zoomDuration, zoomFactor = 1;
        Vector3 appliedOffset;
        float baselineSize;
        Camera appliedCamera;
        bool zoomApplied, shaking, zooming;
        bool commandShaking;
        double commandShakeStart;
        float commandShakeDuration, commandShakeStrength;

        bool holdingZoom, restoringZoom;
        float transitionFrom = 1, transitionTo = 1, heldFactor = 1;
        double transitionStart;
        float transitionDuration;
        bool comboPulse;
        double pulseStart;
        float pulseFrom = 1, pulseScale = 1, pulseAttack, pulseHold, pulseRelease;
        Camera observedCamera;
        bool observedCameraAssigned;

        void Awake()
        {
            var reset = gameObject.AddComponent<NativeCameraBaselineReset>();
            reset.Owner = this;
        }
        void OnEnable()
        {
            Camera.onPostRender += OnCameraRendered;
            RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
        }
        void OnCameraRendered(Camera camera)
        {
            if (camera == appliedCamera) RemoveApplied();
        }
        void OnEndCameraRendering(ScriptableRenderContext context, Camera camera) { OnCameraRendered(camera); }

        public void Shake(double at, float strength, float duration)
        {
            if (!isActiveAndEnabled) return;
            now = shakeStart = at; shakeStrength = Mathf.Max(0, strength);
            shakeDuration = Mathf.Max(.01f, duration); shaking = true;
        }
        // Independent cast channel: a miss can emphasize a pose without claiming
        // hit feedback or overwriting the stronger confirmed-damage channel.
        public void ShakeCommand(double at, float strength, float duration)
        {
            if (!isActiveAndEnabled) return;
            now = commandShakeStart = at;
            commandShakeStrength = Mathf.Max(0, strength);
            commandShakeDuration = Mathf.Max(.01f, duration);
            commandShaking = true;
        }
        public void Zoom(double at, NativeZoomMode mode, float scale, float duration)
        {
            if (!isActiveAndEnabled || mode == NativeZoomMode.Off) return;
            now = at;
            transitionFrom = EvaluateZoomFactor();
            comboPulse = false;
            holdingZoom = restoringZoom = false;
            now = zoomStart = at; zoomDuration = Mathf.Max(.01f, duration);
            float magnitude = Mathf.Clamp(scale, .1f, 2f);
            zoomFactor = mode == NativeZoomMode.In ? Mathf.Min(magnitude, 1 / magnitude) : Mathf.Max(magnitude, 1 / magnitude);
            zooming = true;
        }
        public void BeginComboZoom(double at, float scale, float duration)
        {
            if (!isActiveAndEnabled) return;
            now = at;
            transitionFrom = EvaluateZoomFactor();
            comboPulse = false;
            transitionTo = Mathf.Clamp(scale, .1f, 1f);
            transitionStart = at;
            transitionDuration = Mathf.Max(.01f, duration);
            holdingZoom = true; restoringZoom = zooming = false;
        }
        public void EndComboZoom(double at, float restoreDuration)
        {
            if (!isActiveAndEnabled) return;
            now = at;
            // The final committed note may complete the combo in the same tick.
            // Restore the held frame while allowing that last pulse to finish.
            transitionFrom = EvaluateBaseZoomFactor();
            transitionTo = 1;
            transitionStart = at;
            transitionDuration = Mathf.Max(.01f, restoreDuration);
            holdingZoom = zooming = false; restoringZoom = true;
        }
        // Relative cast pulse layered over the native/held combo frame. Repeated
        // notes begin at the live factor; they never capture a permanent baseline.
        public void PulseComboZoom(double at, float scale, float attack, float hold, float release)
        {
            if (!isActiveAndEnabled) return;
            now = at;
            pulseFrom = EvaluateComboPulse();
            pulseScale = Mathf.Clamp(scale, .5f, 1.2f);
            pulseStart = at;
            pulseAttack = Mathf.Max(.01f, attack);
            pulseHold = Mathf.Max(0, hold);
            pulseRelease = Mathf.Max(.01f, release);
            comboPulse = true;
        }
        public void Tick(double at)
        {
            if (!isActiveAndEnabled) return;
            now = at;
            if (now >= shakeStart + shakeDuration) shaking = false;
            if (now >= commandShakeStart + commandShakeDuration) commandShaking = false;
            if (now >= zoomStart + zoomDuration) zooming = false;
            if (restoringZoom && now >= transitionStart + transitionDuration)
                restoringZoom = false;
            if (comboPulse && now >= pulseStart + pulseAttack + pulseHold + pulseRelease)
                comboPulse = false;
        }
        void Update()
        {
            RemoveApplied();
            // A disabled/replaced camera must not retain effects to replay later.
            if (Target != null && !Target.isActiveAndEnabled) Clear();
        }
        void LateUpdate()
        {
            if (!isActiveAndEnabled) return;
            // If Update was skipped, remove the previous contribution before applying.
            RemoveApplied();
            var camera = Target != null ? Target : Camera.main;
            if (camera == null || !camera.isActiveAndEnabled) { Clear(); return; }
            if (observedCameraAssigned && observedCamera != camera) Clear();
            observedCamera = camera; observedCameraAssigned = true;
            appliedCamera = camera;
            var baselinePosition = camera.transform.position;
            if (camera.orthographic)
            {
                baselineSize = camera.orthographicSize;
                heldFactor = EvaluateZoomFactor();
                if (!Mathf.Approximately(heldFactor, 1))
                {
                    camera.orthographicSize = Mathf.Max(.01f, baselineSize * heldFactor);
                    zoomApplied = true;
                }
            }
            if (shaking || commandShaking)
            {
                float age = Mathf.Max(0, (float)(now - shakeStart));
                float strength = shaking ? shakeStrength * Mathf.Clamp01(1 - age / shakeDuration) : 0;
                float commandAge = Mathf.Max(0, (float)(now - commandShakeStart));
                float commandStrength = commandShaking
                    ? commandShakeStrength * Mathf.Clamp01(1 - commandAge / commandShakeDuration) : 0;
                if (commandStrength > strength) { age = commandAge; strength = commandStrength; }
                // Until integration supplies the native clamp, do not move camera
                // outside its native frame. This is presentation, never actor motion.
                if (ClampPosition != null)
                    camera.transform.position += new Vector3(Mathf.Sin(age * 113), Mathf.Cos(age * 97), 0) * strength;
            }
            if (ClampPosition != null && (shaking || commandShaking || zoomApplied))
            {
                camera.transform.position = ClampPosition(camera, camera.transform.position);
            }
            appliedOffset = camera.transform.position - baselinePosition;
        }
        float EvaluateZoomFactor()
        {
            return Mathf.Clamp(EvaluateBaseZoomFactor() * EvaluateComboPulse(), .1f, 2f);
        }
        float EvaluateComboPulse()
        {
            if (!comboPulse) return 1;
            float age = Mathf.Max(0, (float)(now - pulseStart));
            if (age < pulseAttack)
                return Mathf.Lerp(pulseFrom, pulseScale, Mathf.SmoothStep(0, 1, age / pulseAttack));
            if (age < pulseAttack + pulseHold) return pulseScale;
            return Mathf.Lerp(pulseScale, 1,
                Mathf.SmoothStep(0, 1, (age - pulseAttack - pulseHold) / pulseRelease));
        }
        float EvaluateBaseZoomFactor()
        {
            if (holdingZoom || restoringZoom)
            {
                float progress = Mathf.Clamp01((float)(now - transitionStart) / transitionDuration);
                return Mathf.Lerp(transitionFrom, transitionTo, Mathf.SmoothStep(0, 1, progress));
            }
            if (zooming)
            {
                float progress = Mathf.Clamp01((float)(now - zoomStart) / zoomDuration);
                // Ease from any held zoom, reach the requested pulse and restore.
                float restoration = Mathf.Lerp(transitionFrom, 1, progress);
                return Mathf.Lerp(restoration, zoomFactor, Mathf.Sin(progress * Mathf.PI));
            }
            return 1;
        }
        internal void RemoveBeforeNativeUpdate() { RemoveApplied(); }
        void RemoveApplied()
        {
            if (appliedCamera != null)
            {
                appliedCamera.transform.position -= appliedOffset;
                if (zoomApplied) appliedCamera.orthographicSize = baselineSize;
            }
            appliedOffset = Vector3.zero; zoomApplied = false; appliedCamera = null;
        }
        public void Clear()
        {
            RemoveApplied(); shaking = commandShaking = zooming = holdingZoom = restoringZoom = comboPulse = false;
            heldFactor = transitionFrom = transitionTo = 1;
        }
        public void CancelZoom()
        {
            if (appliedCamera != null && zoomApplied) appliedCamera.orthographicSize = baselineSize;
            zoomApplied = false;
            zooming = holdingZoom = restoringZoom = comboPulse = false;
        }
        public void CancelComboZoom()
        {
            RemoveApplied();
            zooming = holdingZoom = restoringZoom = false;
        }
        public void CancelComboPulse()
        {
            if (!comboPulse) return;
            RemoveApplied(); comboPulse = false;
        }
        public void CancelShake()
        {
            if (appliedCamera != null) appliedCamera.transform.position -= appliedOffset;
            appliedOffset = Vector3.zero;
            shaking = commandShaking = false;
        }
        public void CancelCommandShake()
        {
            if (!commandShaking) return;
            RemoveApplied(); commandShaking = false;
        }
        void OnDisable()
        {
            Camera.onPostRender -= OnCameraRendered;
            RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
            Clear();
        }
        void OnDestroy() { Clear(); }
    }
}
