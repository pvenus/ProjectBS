using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleImpactLab
{
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(20000)]
    public sealed class NativeComboAttackPresentation : MonoBehaviour
    {
        public NativePresentationEvents Events;
        public bool Movement = true, Reactions = true, ComicPose = true, Particles = true;
        [Header("Command pose and movement")]
        [Tooltip("Start the added lunge on the actual attack commit, instead of during skill preparation.")]
        public bool MoveOnCommandCommit;
        [Tooltip("Keep the sampled panel until the next actual command, up to the larger of this timeout and the Step/slot hold. Cancel, basic attack and disable restore immediately.")]
        public bool HoldPoseUntilNextCommand;
        [Min(.01f)] public float PoseGapHoldSeconds = .8f;
        [Min(0)] public float MaxCommandMoveDistance = 1.5f;
        [Tooltip("Discard accumulated clock time beyond this amount per physics step; never leap to catch up after a stall.")]
        [Min(.001f)] public float MaxCommandMotionTickSeconds = .05f;
        [Tooltip("Added command movement yields while a native skill move or knockback owns the actor. It expires rather than interrupting that movement.")]
        public bool RespectNativeMotion = true;
        public NativeAttackStepPresentation[] Steps = Defaults();
        public NativeAttackPoseMode PoseMode = NativeAttackPoseMode.Default;
        [Tooltip("Enable only after the user approves the six images. No asset discovery or automatic application.")]
        public bool AttackPoseSpritesApproved;
        public NativeAttackPoseSpriteSlot DungPose = new NativeAttackPoseSpriteSlot();
        public NativeAttackPoseSpriteSlot GiPose = new NativeAttackPoseSpriteSlot();
        public NativeAttackPoseSpriteSlot DeokPose = new NativeAttackPoseSpriteSlot();
        public NativeAttackPoseSpriteSlot KungPose = new NativeAttackPoseSpriteSlot();
        public NativeAttackPoseSpriteSlot DeoPose = new NativeAttackPoseSpriteSlot();
        public NativeAttackPoseSpriteSlot ReoPose = new NativeAttackPoseSpriteSlot();
        public NativeHitSpriteSet SpriteSet = NativeHitSpriteSet.Ink;
        public Sprite[] InkImpactSprites, ComicImpactSprites, CustomImpactSprites;
        [Header("Hit image visibility")]
        [Min(0)] public float ParticleScaleMultiplier = 1;
        [Range(0, 1)] public float ParticleOpacity = 1;
        [Tooltip("Override all Steps particle lifetimes with the hold + fade seconds below.")]
        public bool OverrideParticleTiming;
        [Min(0)] public float ParticleHoldSeconds = .45f;
        [Min(.01f)] public float ParticleFadeSeconds = .35f;
        [Min(1)] public int MaxParticles = 48;
        [Min(.1f)] public float ReceiptLifetime = 8f;
        [Tooltip("Maximum added stun applications per target per combo opportunity. Existing native stun is never cleared.")]
        [Min(0)] public int MaxStaggerApplicationsPerCombo = 3;
        sealed class Receipt { public NativeAttackCue Cue; public NativeAttackStepPresentation Profile; public double Expires; public bool Committed; }
        sealed class Motion { public BattleActorBridge Actor; public Vector2 Direction, Center; public bool Gather, Caster; public float Remaining, Speed, StopRadius, PendingSeconds; public double Expires; }
        sealed class Pose { public BattleActorBridge Actor; public NativeAttackPoseMode Mode; public AnimationClip Clip; public double Start, End; public float Sample; public bool Caster; public readonly NativeSpritePoseLease Lease = new NativeSpritePoseLease(); }
        sealed class Particle { public GameObject Root; public SpriteRenderer Renderer; public Color Color; public double Start, End; public float Hold, Fade; }
        readonly Dictionary<string, Receipt> receipts = new Dictionary<string, Receipt>();
        readonly Dictionary<string, double> contacts = new Dictionary<string, double>();
        readonly Dictionary<string, int> staggerCounts = new Dictionary<string, int>();
        readonly Dictionary<string, double> staggerExpiry = new Dictionary<string, double>();
        readonly List<Motion> motions = new List<Motion>();
        readonly List<Pose> poses = new List<Pose>();
        readonly List<Particle> particles = new List<Particle>();
        NativePresentationEvents subscribed;
        double now, lastTick;
        bool haveClock;
        int particleChoice;
        string activeOpportunity;
        public int ActiveParticleCount => particles.Count;
        public bool UsesComicPose(int stepIndex) => isActiveAndEnabled && ComicPose &&
            PoseMode == NativeAttackPoseMode.Default &&
            Profile(stepIndex) != null && Profile(stepIndex).HoldComicPose && Profile(stepIndex).ComicHold > 0;
        public NativeAttackPoseSpriteSlot PoseSlot(int stepIndex)
        {
            if (!NativeAttackPoseSelection.TryMap(stepIndex, out var key)) return null;
            switch (key)
            {
                case NativeAttackPoseKey.Dung: return DungPose;
                case NativeAttackPoseKey.Gi: return GiPose;
                case NativeAttackPoseKey.Deok: return DeokPose;
                case NativeAttackPoseKey.Kung: return KungPose;
                case NativeAttackPoseKey.Deo: return DeoPose;
                default: return ReoPose;
            }
        }
        public bool UsesPoseReplacement(NativeAttackCue cue)
        {
            var profile = Profile(cue.StepIndex);
            var actor = cue.Caster != null ? cue.Caster.GetComponentInParent<BattleActorBridge>() : null;
            var visualRoot = actor != null ? actor.VisualRoot : null;
            var slot = PoseSlot(cue.StepIndex);
            bool activeLease = poses.Exists(x => x.Actor == actor && x.Caster && x.Lease.Active && x.Lease.SourceActive);
            bool enabled = isActiveAndEnabled && ComicPose && cue.IsCombo && profile != null && profile.HoldComicPose && CanAnimate(actor) && actor.CanAct;
            return NativeAttackPoseSelection.CanReplace(enabled, PoseMode == NativeAttackPoseMode.AttackPoseSprites,
                AttackPoseSpritesApproved, slot != null && slot.Ready,
                cue.BodyClip != null && profile != null && profile.ComicHold > 0,
                visualRoot != null && (activeLease || NativeSpritePoseLease.FindVisibleBody(visualRoot) != null));
        }
        public static NativeAttackStepPresentation[] Defaults()
        {
            var profiles = new NativeAttackStepPresentation[8];
            for (int i = 0; i < profiles.Length; i++) profiles[i] = new NativeAttackStepPresentation();
            profiles[0].MoveDistance = .35f; profiles[1].MoveDistance = .18f;
            profiles[2].MoveDistance = .18f; profiles[3].MoveDistance = .45f;
            for (int i = 4; i < 8; i++) profiles[i].MoveDistance = .08f;
            profiles[7].HoldComicPose = true; profiles[7].KnockbackDistance = .3f;
            return profiles;
        }
        void OnEnable() { Clear(); Subscribe(); }
        void Update()
        {
            if (subscribed != Events || subscribed == null || !subscribed.isActiveAndEnabled)
            { Unsubscribe(); Clear(); Subscribe(); }
            if (!Movement) motions.RemoveAll(x => x.Caster);
            if (!Reactions) { motions.RemoveAll(x => !x.Caster); ClearPoses(false); }
            if (!ComicPose) ClearPoses(true);
            if (!Particles) ClearParticles();
            CullInvalid();
        }
        void LateUpdate() { foreach (var pose in poses) pose.Lease.Follow(); }
        void Subscribe()
        {
            if (Events == null || !Events.isActiveAndEnabled) return;
            subscribed = Events;
            subscribed.ComboStarted += Started; subscribed.BasicCommitted += Basic;
            subscribed.CommandStarting += Starting; subscribed.CommandCommitted += Committed;
            subscribed.DamageApplied += Damaged; subscribed.ComboCompleted += Completed;
            subscribed.Cancelled += Cancelled; subscribed.Ticked += Tick;
        }
        void Unsubscribe()
        {
            if (subscribed == null) return;
            subscribed.ComboStarted -= Started; subscribed.BasicCommitted -= Basic;
            subscribed.CommandStarting -= Starting; subscribed.CommandCommitted -= Committed;
            subscribed.DamageApplied -= Damaged; subscribed.ComboCompleted -= Completed;
            subscribed.Cancelled -= Cancelled; subscribed.Ticked -= Tick; subscribed = null;
        }
        void Started(string id, double at) { now = at; activeOpportunity = id; }
        void Completed(double at) { now = at; activeOpportunity = null; } // Never fabricate a final attack.
        void Cancelled(double at) { Clear(); now = at; }
        void Basic(NativeAttackCue cue)
        {
            // Native basic lunge and body animation retain ownership.
            ClearActor(cue.Caster, true);
        }
        NativeAttackStepPresentation Profile(int index) => Steps != null && index >= 0 && index < Steps.Length ? Steps[index] : null;
        void Starting(NativeAttackCue cue)
        {
            if (!cue.IsCombo || cue.Caster == null) return;
            now = cue.At;
            // Preserve the prior committed panel while the next command prepares.
            // Only the next commit, native basic commit or cancellation releases it early.
            var profile = Profile(cue.StepIndex);
            if (profile == null) return;
            Store(cue, profile);
            if (!MoveOnCommandCommit) BeginCommandMotion(cue, profile);
        }
        void BeginCommandMotion(NativeAttackCue cue, NativeAttackStepPresentation profile)
        {
            var actor = cue.Caster.GetComponentInParent<BattleActorBridge>();
            motions.RemoveAll(x => x.Actor == actor && x.Caster);
            float distance = NativeCommandMotionPolicy.Distance(profile.MoveDistance, MaxCommandMoveDistance);
            if (Movement && CanAnimate(actor) && actor.CanAct && actor.CanMove && profile.MoveDistance > 0 && profile.MoveSpeed > 0)
                motions.Add(new Motion { Actor = actor, Caster = true, Direction = cue.Direction.normalized,
                    Remaining = distance, Speed = profile.MoveSpeed,
                    Expires = NativeCommandMotionPolicy.Deadline(cue.At, distance, profile.MoveSpeed) });
        }
        void Store(NativeAttackCue cue, NativeAttackStepPresentation profile)
        {
            if (string.IsNullOrEmpty(cue.Receipt)) return;
            bool committed = receipts.TryGetValue(cue.Receipt, out var previous) && previous.Committed;
            receipts[cue.Receipt] = new Receipt { Cue = cue, Profile = profile.Snapshot(),
                Expires = cue.At + Math.Max(.1f, ReceiptLifetime), Committed = committed };
        }
        void Committed(NativeAttackCue cue)
        {
            if (!cue.IsCombo || cue.Caster == null) return;
            now = cue.At;
            var profile = Profile(cue.StepIndex); if (profile == null) return;
            if (!string.IsNullOrEmpty(cue.Receipt) && receipts.TryGetValue(cue.Receipt, out var existing) && existing.Committed) return;
            Store(cue, profile);
            if (!string.IsNullOrEmpty(cue.Receipt)) receipts[cue.Receipt].Committed = true;
            if (MoveOnCommandCommit) BeginCommandMotion(cue, profile);
            bool replacePose = UsesPoseReplacement(cue);
            var caster = cue.Caster.GetComponentInParent<BattleActorBridge>();
            // A missing/disabled next slot must release the previous panel too:
            // the adapter's native fallback animation must be visible on this commit.
            for (int i = poses.Count - 1; i >= 0; i--)
                if (poses[i].Actor == caster && poses[i].Caster)
                { poses[i].Lease.Clear(); poses.RemoveAt(i); }
            // Latest contract: one attack per syllable; each body exposes its end pose on commit.
            if (replacePose)
            {
                var actor = cue.Caster.GetComponentInParent<BattleActorBridge>();
                if (CanAnimate(actor) && actor.CanAct)
                {
                    var slot = PoseSlot(cue.StepIndex);
                    bool spriteMode = PoseMode == NativeAttackPoseMode.AttackPoseSprites;
                    var pose = new Pose { Actor = actor, Caster = true, Mode = PoseMode, Clip = cue.BodyClip,
                        Sample = profile.ComicSample, Start = cue.At,
                        End = cue.At + NativeCommandMotionPolicy.PoseHold(spriteMode ? slot.Hold : profile.ComicHold,
                            HoldPoseUntilNextCommand, PoseGapHoldSeconds) };
                    var visualRoot = actor.VisualRoot;
                    bool displayed = visualRoot != null && (spriteMode
                        ? pose.Lease.BeginSprite(visualRoot, slot, cue.Direction)
                        : pose.Lease.Begin(visualRoot, pose.Clip, pose.Sample));
                    if (displayed) poses.Add(pose);
                    else
                    {
                        pose.Lease.Clear();
                        // A failed replacement never leaves the native body skipped or hidden.
                        // The host keeps ordinary animation ownership; clearing the lease restores it.
                    }
                }
            }
        }
        void Damaged(NativeDamageCue cue)
        {
            // Exact receipt only. Never use the most recent command for native/global damage.
            if (cue.Damage <= 0 || float.IsNaN(cue.Damage) || float.IsInfinity(cue.Damage) || cue.Target == null || cue.Attacker == null ||
                string.IsNullOrEmpty(cue.CommandReceipt) || !receipts.TryGetValue(cue.CommandReceipt, out var receipt) ||
                receipt.Cue.Caster == null ||
                cue.Attacker.GetComponentInParent<BattleActorBridge>() == null ||
                receipt.Cue.Caster.GetComponentInParent<BattleActorBridge>() != cue.Attacker.GetComponentInParent<BattleActorBridge>() ||
                cue.At > receipt.Expires) return;
            var actor = cue.Target.GetComponentInParent<BattleActorBridge>();
            if (actor == null) return;
            var key = cue.CommandReceipt + ":target:" + actor.GetInstanceID();
            if (contacts.ContainsKey(key)) return;
            contacts[key] = receipt.Expires;
            now = cue.At; var profile = receipt.Profile;
            bool boss = actor.IsBoss;
            if (Reactions && !cue.TargetDied && actor.IsAlive)
            {
                ClearActor(actor.gameObject, false);
                float hold = Positive(profile.HitStaggerSeconds);
                if (boss) hold = Mathf.Min(hold, Mathf.Max(0, profile.BossStaggerCap));
                string staggerKey = receipt.Cue.ParentOpportunityId + ":target:" + actor.GetInstanceID();
                staggerExpiry[staggerKey] = receipt.Expires;
                staggerCounts.TryGetValue(staggerKey, out int count);
                if (hold > 0 && count < Mathf.Max(0, MaxStaggerApplicationsPerCombo))
                {
                    // Native status owner retains countdown/expiration. Never roll back another source's CC.
                    actor.Stagger(hold, cue.At);
                    staggerCounts[staggerKey] = count + 1;
                    // Enemy visual ownership stays native: no snapshot proxy, no renderer hide.
                }
                float knock = Positive(profile.KnockbackDistance);
                float gather = Positive(profile.GatherDistance);
                if (boss) { knock = Mathf.Min(knock, Mathf.Max(0, profile.BossDistanceCap)); gather = Mathf.Min(gather, Mathf.Max(0, profile.BossDistanceCap) - knock); }
                // Gather and knockback share one ordered motion budget, rather than competing writers.
                var attacker = cue.Attacker.GetComponentInParent<BattleActorBridge>();
                Vector2 center = attacker != null ? attacker.Position : (Vector2)cue.Attacker.transform.position;
                Vector2 away = actor.Position - center;
                if (away.sqrMagnitude < .0001f) away = receipt.Cue.Direction;
                if (knock > 0) motions.Add(new Motion { Actor = actor, Direction = away.normalized, Remaining = knock, Speed = profile.ReactionSpeed });
                if (gather > 0) motions.Add(new Motion { Actor = actor, Gather = true, Center = center,
                    Remaining = gather, Speed = profile.ReactionSpeed, StopRadius = profile.GatherStopRadius });
            }
            if (Particles) Emit(actor, profile, cue.At);
        }
        void Emit(BattleActorBridge actor, NativeAttackStepPresentation profile, double at)
        {
            Sprite sprite = profile.HitSpriteOverride;
            var set = SpriteSet == NativeHitSpriteSet.Ink ? InkImpactSprites : SpriteSet == NativeHitSpriteSet.ComicSfx ? ComicImpactSprites : CustomImpactSprites;
            if (sprite == null && set != null && set.Length > 0) sprite = set[particleChoice++ % set.Length];
            if (sprite == null || profile.ParticleScale <= 0 || ParticleScaleMultiplier <= 0) return;
            while (particles.Count >= Mathf.Max(1, MaxParticles)) RemoveParticle(0);
            var root = new GameObject("ImpactLab confirmed hit sprite");
            root.layer = actor.gameObject.layer;
            root.transform.position = actor.transform.position;
            root.transform.localScale = Vector3.one * profile.ParticleScale * ParticleScaleMultiplier;
            var color = profile.ParticleColor; color.a = Mathf.Clamp01(color.a) * Mathf.Clamp01(ParticleOpacity);
            var renderer = root.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = color;
            var native = actor.VisualRoot != null ? actor.VisualRoot.GetComponentInChildren<SpriteRenderer>() : null;
            if (native != null) { renderer.sortingLayerID = native.sortingLayerID; renderer.sortingOrder = native.sortingOrder + 20; }
            float hold = OverrideParticleTiming ? Mathf.Max(0, ParticleHoldSeconds) : 0;
            float fade = OverrideParticleTiming ? Mathf.Max(.01f, ParticleFadeSeconds) : Mathf.Max(.01f, profile.ParticleLifetime);
            particles.Add(new Particle { Root = root, Renderer = renderer, Color = color,
                Start = at, End = at + hold + fade, Hold = hold, Fade = fade });
        }
        void Tick(double at)
        {
            if (!isActiveAndEnabled) return;
            float dt = haveClock ? (float)Math.Max(0, at - lastTick) : 0;
            if (haveClock && at < lastTick) { Clear(); dt = 0; }
            now = lastTick = at; haveClock = true;
            if (!Movement) motions.RemoveAll(x => x.Caster);
            if (!Reactions) { motions.RemoveAll(x => !x.Caster); ClearPoses(false); }
            if (!ComicPose) ClearPoses(true);
            if (!Particles) ClearParticles();
            CullInvalid();
            for (int i = 0; i < motions.Count; i++)
            {
                if (dt <= 0) { motions[i].PendingSeconds = 0; continue; }
                bool preceding = false;
                for (int j = 0; j < i; j++) if (motions[j].Actor == motions[i].Actor) { preceding = true; break; }
                if (!preceding) motions[i].PendingSeconds += dt;
            }
            TickVisuals(at);
        }
        // Shared clock supplies time budgets. Physics applies each budget only once,
        // after native movement controllers have updated, avoiding lost MovePosition calls at high FPS.
        void FixedUpdate()
        {
            CullInvalid();
            for (int i = motions.Count - 1; i >= 0; i--)
            {
                var motion = motions[i];
                if ((motion.Caster && !Movement) || (!motion.Caster && !Reactions)) { motions.RemoveAt(i); continue; }
                if (motion.Caster && now >= motion.Expires) { motions.RemoveAt(i); continue; }
                if (motion.Speed <= 0 || motion.Remaining <= .0001f) { motions.RemoveAt(i); continue; }
                bool preceding = false;
                for (int j = 0; j < i; j++) if (motions[j].Actor == motion.Actor) { preceding = true; break; }
                if (preceding || motion.PendingSeconds <= 0 || Time.timeScale <= 0) continue;
                if (motion.Caster && RespectNativeMotion && motion.Actor.ExternalMovementActive)
                { motion.PendingSeconds = 0; continue; }
                Vector2 direction = motion.Gather ? motion.Center - motion.Actor.Position : motion.Direction;
                float step = motion.Caster ? NativeCommandMotionPolicy.Step(motion.Remaining, motion.Speed,
                    motion.PendingSeconds, MaxCommandMotionTickSeconds) : Mathf.Min(motion.Remaining, motion.Speed * motion.PendingSeconds);
                motion.PendingSeconds = 0;
                if (motion.Gather) step = Mathf.Min(step, Mathf.Max(0, direction.magnitude - motion.StopRadius));
                if (step <= .0001f || direction.sqrMagnitude < .0001f) { motions.RemoveAt(i); continue; }
                Vector2 requested = direction.normalized * step;
                Vector2 applied = motion.Actor.SweepMove(requested);
                float advanced = float.IsNaN(applied.x) || float.IsNaN(applied.y) || float.IsInfinity(applied.x) || float.IsInfinity(applied.y)
                    ? 0 : Mathf.Clamp(Vector2.Dot(applied, direction.normalized), 0, step);
                if (advanced <= .0001f) motions.RemoveAt(i);
                else motion.Remaining -= advanced;
            }
        }
        void TickVisuals(double at)
        {
            for (int i = poses.Count - 1; i >= 0; i--)
            {
                var pose = poses[i];
                // Poses begin only on an actual commit; an interrupted visual root
                // never restarts an old hold when it is re-enabled.
                if (at >= pose.End || !pose.Lease.Active || !pose.Lease.SourceActive)
                { pose.Lease.Clear(); poses.RemoveAt(i); }
            }
            for (int i = particles.Count - 1; i >= 0; i--)
            {
                var particle = particles[i];
                if (at >= particle.End) RemoveParticle(i);
                else { var color = particle.Color; color.a *= EffectOpacityEnvelope.Evaluate(at - particle.Start, particle.Hold, particle.Fade); particle.Renderer.color = color; }
            }
            var expired = new List<string>();
            foreach (var item in receipts) if (at >= item.Value.Expires) expired.Add(item.Key);
            foreach (var key in expired) receipts.Remove(key);
            expired.Clear(); foreach (var item in contacts) if (at >= item.Value) expired.Add(item.Key);
            foreach (var key in expired) contacts.Remove(key);
            expired.Clear(); foreach (var item in staggerExpiry)
                if (at >= item.Value && (string.IsNullOrEmpty(activeOpportunity) || !item.Key.StartsWith(activeOpportunity + ":target:", StringComparison.Ordinal))) expired.Add(item.Key);
            foreach (var key in expired) { staggerExpiry.Remove(key); staggerCounts.Remove(key); }
        }
        static float Positive(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0 : Mathf.Max(0, value);
        static bool CanAnimate(BattleActorBridge actor) => actor != null && actor.isActiveAndEnabled && actor.IsAlive;
        void CullInvalid()
        {
            motions.RemoveAll(x => !CanAnimate(x.Actor) || (x.Caster && (!x.Actor.CanAct || !x.Actor.CanMove)));
            for (int i = poses.Count - 1; i >= 0; i--)
                if (!CanAnimate(poses[i].Actor) || !poses[i].Lease.Active || !poses[i].Lease.SourceActive ||
                    poses[i].Mode != PoseMode || (poses[i].Mode == NativeAttackPoseMode.AttackPoseSprites && !AttackPoseSpritesApproved) ||
                    (poses[i].Caster && !poses[i].Actor.CanAct))
                { poses[i].Lease.Clear(); poses.RemoveAt(i); }
        }
        void ClearActor(GameObject actor, bool caster)
        {
            var bridge = actor != null ? actor.GetComponentInParent<BattleActorBridge>() : null;
            motions.RemoveAll(x => x.Actor != null && x.Actor == bridge && x.Caster == caster);
            for (int i = poses.Count - 1; i >= 0; i--)
                if (poses[i].Actor != null && poses[i].Actor == bridge && poses[i].Caster == caster)
                { poses[i].Lease.Clear(); poses.RemoveAt(i); }
        }
        void ClearPoses(bool caster)
        {
            for (int i = poses.Count - 1; i >= 0; i--) if (poses[i].Caster == caster)
            { poses[i].Lease.Clear(); poses.RemoveAt(i); }
        }
        void RemoveParticle(int index)
        {
            var root = particles[index].Root; if (root != null) { root.SetActive(false); Destroy(root); }
            particles.RemoveAt(index);
        }
        void ClearParticles() { while (particles.Count > 0) RemoveParticle(particles.Count - 1); }
        public void Clear()
        {
            foreach (var pose in poses) pose.Lease.Clear();
            poses.Clear(); motions.Clear(); receipts.Clear(); contacts.Clear(); staggerCounts.Clear(); staggerExpiry.Clear(); ClearParticles(); haveClock = false; activeOpportunity = null;
        }
        void OnDisable() { Unsubscribe(); Clear(); }
        void OnDestroy() { Unsubscribe(); Clear(); }
    }
}
