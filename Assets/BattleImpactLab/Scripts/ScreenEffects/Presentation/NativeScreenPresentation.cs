using UnityEngine;

namespace BattleImpactLab
{
    public enum NativeCommandFlashFrequency { EverySubHit, FirstSubHitPerStep }

    [System.Serializable]
    public sealed class NativeCommandScreenStep
    {
        [Tooltip("Display label only; array index maps to 덩 / 기 / 덕 / 쿵 / 더 / 러 / 러 / 러.")]
        public string Syllable;
        public bool Enabled = true;
        [Range(0, 2)] public float FlashAlphaMultiplier = 1;
        [Range(.1f, 3)] public float FlashDurationMultiplier = 1;
        [Tooltip("Visual cast emphasis. This is independent of confirmed-damage shake.")]
        [Min(0)] public float ShakeStrength = .014f;
        [Min(.01f)] public float ShakeDuration = .08f;
        [Tooltip("Relative multiplier of the current combo zoom, restored after the pulse.")]
        [Range(.5f, 1.2f)] public float ZoomPulseScale = .98f;
        [Min(.01f)] public float ZoomAttackSeconds = .035f;
        [Min(0)] public float ZoomHoldSeconds = .01f;
        [Min(.01f)] public float ZoomReleaseSeconds = .1f;

        public static NativeCommandScreenStep[] CreateDefaults()
        {
            return new[] {
                Step("덩", 1, .014f, .975f), Step("기", .65f, .008f, .99f),
                Step("덕", .9f, .012f, .98f), Step("쿵", 1.25f, .022f, .96f),
                Step("더", .65f, .008f, .99f), Step("러", .7f, .009f, .987f),
                Step("러", .8f, .011f, .982f), Step("러", 1.2f, .02f, .955f)
            };
        }
        static NativeCommandScreenStep Step(string syllable, float flash, float shake, float zoom)
        {
            return new NativeCommandScreenStep { Syllable = syllable, FlashAlphaMultiplier = flash,
                ShakeStrength = shake, ZoomPulseScale = zoom };
        }
    }

    [System.Serializable]
    public sealed class NativeFlashSettings
    {
        public bool Enabled = true;
        public Color Color = Color.white;
        [Range(0, 1)] public float Alpha = .16f;
        [Min(.01f)] public float Duration = .08f;
        public void Play(NativeScreenFlashEffect effect, double at)
        {
            if (Enabled && effect != null && effect.isActiveAndEnabled)
                effect.Flash(at, Color, Alpha, Duration);
        }
    }

    // Consumes committed native receipts only. Does not publish gameplay events.
    public sealed class NativeScreenPresentation : MonoBehaviour
    {
        public NativePresentationEvents Events;
        public NativeCameraEffect CameraEffect;
        public NativeScreenFlashEffect FlashEffect;
        [Tooltip("Optional master/legacy Inspector gate. This presenter never emits particles.")]
        public NativeEffectOptions LegacyOptions;
        public bool CameraEnabled = true, FlashEnabled = true;

        [Header("Combo start / restore")]
        public bool ZoomOnComboStart = true;
        [Range(.1f, 1f)] public float ComboZoomScale = .88f;
        [Min(.01f)] public float ComboZoomDuration = .16f, RestoreDuration = .18f;
        public bool ZoomOutOnCompleted;
        [Range(1, 2)] public float CompletedZoomOutScale = 1.06f;
        [Min(.01f)] public float CompletedZoomOutDuration = .22f;

        [Header("Actual positive native damage")]
        public bool ShakeOnDamage = true;
        [Min(0)] public float HitShakeStrength = .06f;
        [Min(.01f)] public float HitShakeDuration = .12f;
        public NativeFlashSettings HitFlash = new NativeFlashSettings { Enabled = false, Alpha = .08f };

        [Header("Committed attacks")]
        public NativeFlashSettings BasicFlash = new NativeFlashSettings { Enabled = false, Alpha = .08f };
        public NativeFlashSettings CommandFlash = new NativeFlashSettings();
        public NativeCommandFlashFrequency CommandFlashFrequency = NativeCommandFlashFrequency.FirstSubHitPerStep;

        [Header("Committed combo syllables (8 attacks)")]
        [Tooltip("Opt in to per-syllable tuning; existing Command Flash stays the base intensity/duration.")]
        public bool UseCommandStepEffects;
        public bool ZoomPulseOnCommand = true, ShakeOnCommand = true;
        public NativeCommandScreenStep[] CommandSteps = NativeCommandScreenStep.CreateDefaults();

        [Header("Combo completed")]
        public bool ShakeOnCompleted = true;
        [Min(0)] public float CompletedShakeStrength = .12f;
        [Min(.01f)] public float CompletedShakeDuration = .2f;

        NativePresentationEvents subscribed;
        bool comboActive;
        string lastComboId;
        bool CanCamera => CameraEnabled && CameraEffect != null && CameraEffect.isActiveAndEnabled
            && (LegacyOptions == null || (LegacyOptions.isActiveAndEnabled && LegacyOptions.CameraEnabled));
        bool CanFlash => FlashEnabled && FlashEffect != null && FlashEffect.isActiveAndEnabled
            && (LegacyOptions == null || LegacyOptions.isActiveAndEnabled);

        void OnEnable() { Bind(); }
        void Update()
        {
            if (subscribed != Events) { Unbind(); Clear(); Bind(); }
            EnforceSwitches();
        }
        void Bind()
        {
            if (Events == null || subscribed != null) return;
            subscribed = Events;
            subscribed.ComboStarted += OnComboStarted;
            subscribed.BasicCommitted += OnBasic;
            subscribed.CommandCommitted += OnCommand;
            subscribed.DamageApplied += OnDamage;
            subscribed.ComboCompleted += OnCompleted;
            subscribed.Cancelled += OnCancelled;
            subscribed.Ticked += OnTick;
        }
        void Unbind()
        {
            if (subscribed == null) return;
            subscribed.ComboStarted -= OnComboStarted;
            subscribed.BasicCommitted -= OnBasic;
            subscribed.CommandCommitted -= OnCommand;
            subscribed.DamageApplied -= OnDamage;
            subscribed.ComboCompleted -= OnCompleted;
            subscribed.Cancelled -= OnCancelled;
            subscribed.Ticked -= OnTick;
            subscribed = null;
        }
        void OnComboStarted(string id, double at)
        {
            if (comboActive && lastComboId == id) return;
            lastComboId = id; comboActive = true;
            if (CanCamera && ZoomOnComboStart)
                CameraEffect.BeginComboZoom(at, ComboZoomScale, ComboZoomDuration);
        }
        void OnBasic(NativeAttackCue cue)
        {
            if (CanFlash) BasicFlash?.Play(FlashEffect, cue.At);
        }
        void OnCommand(NativeAttackCue cue)
        {
            NativeCommandScreenStep step = null;
            if (UseCommandStepEffects && cue.IsCombo && CommandSteps != null
                && cue.StepIndex >= 0 && cue.StepIndex < CommandSteps.Length)
                step = CommandSteps[cue.StepIndex];
            if (step != null && !step.Enabled) return;
            if (CanFlash && (CommandFlashFrequency == NativeCommandFlashFrequency.EverySubHit || cue.SubHitIndex == 0))
            {
                if (step == null) CommandFlash?.Play(FlashEffect, cue.At);
                else if (CommandFlash != null && CommandFlash.Enabled)
                    FlashEffect.Flash(cue.At, CommandFlash.Color,
                        CommandFlash.Alpha * step.FlashAlphaMultiplier,
                        CommandFlash.Duration * step.FlashDurationMultiplier);
            }
            if (step == null || !CanCamera) return;
            if (ZoomPulseOnCommand) CameraEffect.PulseComboZoom(cue.At, step.ZoomPulseScale,
                step.ZoomAttackSeconds, step.ZoomHoldSeconds, step.ZoomReleaseSeconds);
            if (ShakeOnCommand && step.ShakeStrength > 0)
                CameraEffect.ShakeCommand(cue.At, step.ShakeStrength, step.ShakeDuration);
        }
        void OnDamage(NativeDamageCue cue)
        {
            if (cue.Damage <= 0 || float.IsNaN(cue.Damage) || float.IsInfinity(cue.Damage)) return;
            if (CanCamera && ShakeOnDamage) CameraEffect.Shake(cue.At, HitShakeStrength, HitShakeDuration);
            if (CanFlash) HitFlash?.Play(FlashEffect, cue.At);
        }
        void OnCompleted(double at)
        {
            if (!comboActive) return;
            comboActive = false;
            if (!CanCamera) return;
            if (ZoomOutOnCompleted)
                CameraEffect.Zoom(at, NativeZoomMode.Out, CompletedZoomOutScale, CompletedZoomOutDuration);
            else CameraEffect.EndComboZoom(at, RestoreDuration);
            if (ShakeOnCompleted) CameraEffect.Shake(at, CompletedShakeStrength, CompletedShakeDuration);
        }
        void OnCancelled(double at)
        {
            comboActive = false; lastComboId = null;
            if (CameraEffect != null) CameraEffect.Clear();
            if (FlashEffect != null) FlashEffect.Clear();
        }
        void OnTick(double at)
        {
            EnforceSwitches();
            if (CanCamera) CameraEffect.Tick(at);
            if (CanFlash) FlashEffect.Tick(at);
        }
        void EnforceSwitches()
        {
            if (!CanCamera && CameraEffect != null) CameraEffect.Clear();
            else if (CameraEffect != null)
            {
                if (comboActive && !ZoomOnComboStart) CameraEffect.CancelComboZoom();
                if (!UseCommandStepEffects || !ZoomPulseOnCommand) CameraEffect.CancelComboPulse();
                if (!UseCommandStepEffects || !ShakeOnCommand) CameraEffect.CancelCommandShake();
                if (!ShakeOnDamage && !ShakeOnCompleted && (!UseCommandStepEffects || !ShakeOnCommand))
                    CameraEffect.CancelShake();
            }
            if (!CanFlash && FlashEffect != null) FlashEffect.Clear();
        }
        public void Clear()
        {
            comboActive = false; lastComboId = null;
            if (CameraEffect != null) CameraEffect.Clear();
            if (FlashEffect != null) FlashEffect.Clear();
        }
        void OnValidate() { if (Application.isPlaying) EnforceSwitches(); }
        void OnDisable() { Unbind(); Clear(); }
        void OnDestroy() { Unbind(); Clear(); }
    }
}
