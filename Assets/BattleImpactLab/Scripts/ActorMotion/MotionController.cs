using System;
using UnityEngine;

namespace BattleImpactLab
{
    [Serializable]
    public sealed class SkillMotionProfile
    {
        public float Distance = .65f;
        public float Duration = .18f;
        public bool AllowWalking;
        public AnimationCurve Progress = AnimationCurve.Linear(0, 0, 1, 1);
    }

    [Serializable]
    public sealed class ReactionProfile
    {
        public float Distance = .25f;
        public float ControlDuration = .1f;
        public bool IsBoss;
        public float BossDisplacementCap = .08f;
        public float BossControlCap = .03f;
    }

    // The coordinator supplies the same paused/hitstop-aware clock used by combo.
    public static class EvadeWindow
    {
        public static bool Contains(double now, double startedAt, float start, float end)
        {
            return now >= startedAt + start && now < startedAt + end;
        }
    }

    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class MotionController : MonoBehaviour
    {
        public float WalkSpeed = 3f;
        public float EvadeDuration = .3f;
        public float EvadeSpeed = 7f;
        public float InvulnerableStart = .04f;
        public float InvulnerableEnd = .22f;
        public LayerMask BlockingLayers = ~0;
        public float CollisionSkin = .015f;

        Rigidbody2D body;
        Collider2D shape;
        readonly RaycastHit2D[] hits = new RaycastHit2D[32];
        Vector2 direction;
        SkillMotionProfile skill;
        bool evading;
        double now, evadeStartedAt, controlledUntil;
        float elapsed, appliedProgress;
        float activeEvadeDuration, activeEvadeSpeed, activeIframeStart, activeIframeEnd;

        public bool IsBusy { get { return evading || skill != null || now < controlledUntil; } }
        public bool IsInvulnerable { get { return evading && EvadeWindow.Contains(now, evadeStartedAt, activeIframeStart, activeIframeEnd); } }

        void Awake() { Initialize(); }
        void OnDisable() { Cancel(); }

        public void Initialize()
        {
            body = GetComponent<Rigidbody2D>();
            shape = GetComponent<Collider2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.gravityScale = 0;
            body.freezeRotation = true;
        }

        public void Move(Vector2 input, float dt)
        {
            if (evading || now < controlledUntil || (skill != null && !skill.AllowWalking)) return;
            Translate(Vector2.ClampMagnitude(input, 1) * Mathf.Max(0, WalkSpeed) * Mathf.Max(0, dt));
        }

        public bool BeginSkill(Vector2 aim, SkillMotionProfile profile)
        {
            if (IsBusy || profile == null) return false;
            direction = aim.sqrMagnitude > .0001f ? aim.normalized : Vector2.right;
            // Snapshot: option edits must not reshape an already committed movement.
            skill = new SkillMotionProfile { Distance = profile.Distance, Duration = Mathf.Max(.001f, profile.Duration), AllowWalking = profile.AllowWalking, Progress = profile.Progress == null ? null : new AnimationCurve(profile.Progress.keys) };
            elapsed = appliedProgress = 0;
            return true;
        }

        public bool BeginEvade(Vector2 aim, double at)
        {
            now = at;
            if (evading || now < controlledUntil) return false;
            Cancel(); // Evade may cancel skill movement; never stack both displacements.
            now = at;
            direction = aim.sqrMagnitude > .0001f ? aim.normalized : Vector2.right;
            evadeStartedAt = at;
            activeEvadeDuration = Mathf.Max(.001f, EvadeDuration);
            activeEvadeSpeed = Mathf.Max(0, EvadeSpeed);
            activeIframeStart = Mathf.Clamp(InvulnerableStart, 0, activeEvadeDuration);
            activeIframeEnd = Mathf.Clamp(InvulnerableEnd, activeIframeStart, activeEvadeDuration);
            evading = true;
            return true;
        }

        public void Tick(double at, float simulationDt)
        {
            now = at;
            float dt = Mathf.Max(0, simulationDt);
            if (evading)
            {
                float next = Mathf.Clamp((float)(now - evadeStartedAt), 0, activeEvadeDuration);
                Translate(direction * activeEvadeSpeed * Mathf.Max(0, next - elapsed));
                elapsed = next;
                if (now >= evadeStartedAt + activeEvadeDuration) evading = false;
            }
            else if (skill != null)
            {
                elapsed = Mathf.Min(skill.Duration, elapsed + dt);
                float t = elapsed / skill.Duration;
                float progress = skill.Progress == null ? t : Mathf.Clamp01(skill.Progress.Evaluate(t));
                // No backward jumps from a non-monotonic authoring curve.
                progress = elapsed >= skill.Duration ? 1 : Mathf.Max(appliedProgress, progress);
                Translate(direction * skill.Distance * (progress - appliedProgress));
                appliedProgress = progress;
                if (elapsed >= skill.Duration) skill = null;
            }
        }

        public bool React(HitContact contact, ReactionProfile profile)
        {
            now = contact.At;
            if (profile == null || IsInvulnerable) return false;
            Cancel();
            float distance = Mathf.Max(0, profile.Distance);
            float duration = Mathf.Max(0, profile.ControlDuration);
            if (profile.IsBoss)
            {
                distance = Mathf.Min(distance, Mathf.Max(0, profile.BossDisplacementCap));
                duration = Mathf.Min(duration, Mathf.Max(0, profile.BossControlCap));
            }
            controlledUntil = now + duration;
            Translate(contact.Direction.normalized * distance);
            return true;
        }

        public void Cancel()
        {
            skill = null;
            evading = false;
            elapsed = appliedProgress = 0;
            controlledUntil = now;
        }

        void Translate(Vector2 delta)
        {
            if (body == null || shape == null) Initialize();
            float distance = delta.magnitude;
            if (distance <= .00001f) return;
            var filter = new ContactFilter2D();
            filter.SetLayerMask(BlockingLayers);
            filter.useTriggers = false;
            int count = shape.Cast(delta / distance, filter, hits, distance + Mathf.Max(0, CollisionSkin));
            float allowed = distance;
            // Saturated queries fail closed; do not miss a nearer wall.
            if (count == hits.Length) return;
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider == null || hits[i].rigidbody == body) continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0, hits[i].distance - CollisionSkin));
            }
            body.position += delta / distance * allowed;
        }
    }
}
