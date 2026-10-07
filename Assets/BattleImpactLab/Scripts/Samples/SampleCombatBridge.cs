using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BattleImpactLab
{
    /// <summary>Standalone demonstration combat, entirely driven by the coordinator's scaled clock.</summary>
    public sealed class SampleCombatBridge : BattleCombatBridge
    {
        public SpriteBattleActor Player;
        public SpriteBattleActor[] Targets = new SpriteBattleActor[0];
        public AimMode DirectionMode = AimMode.SideDepth;
        public bool InputEnabled = true, RequireFocus = true, ControlsLocked;
        public KeyCode BasicAttackKey = KeyCode.F;
        public bool MouseBasicAttack = true;
#if UNITY_EDITOR
        [Tooltip("Only bypass focus checks for explicitly requested editor batch-mode verification.")]
        public bool IgnoreFocusForAutomatedTests;
#endif
        [Min(0)] public float MoveSpeed = 3;
        public KeyCode EvadeKey = KeyCode.LeftControl;
        [Min(0)] public float EvadeDistance = 1.4f;
        [Min(.01f)] public float EvadeSpeed = 7;
        [Min(0)] public float EvadeInvulnerabilitySeconds = .2f, EvadeCooldownSeconds = .45f;
        [Min(0)] public float AttackRange = 2.6f, DepthTolerance = .65f;
        [Min(0)] public float HybridDepthCorrection = .3f;
        [Min(0)] public float BasicDamage = 10, CommandDamage = 16;
        public float[] CommandDamageMultipliers = { 1, .65f, .8f, 1.5f, .45f, .45f, .45f, .6f };
        [Min(0)] public float BasicCooldownSeconds = .3f;
        [Min(0)] public float MaximumMotionDelta = .05f;
        public int CommittedCommandCount { get; private set; }
        public int AppliedDamageCount { get; private set; }
        public override BattleActorBridge Actor => Player;
        public override bool ReadyForCombat => isActiveAndEnabled && Player != null && Player.isActiveAndEnabled && !Player.Dead;
        public override bool InputAllowed
        {
            get
            {
                if (!InputEnabled) return false;
#if UNITY_EDITOR
                if (IgnoreFocusForAutomatedTests && Application.isBatchMode) return true;
#endif
                return !RequireFocus || Application.isFocused;
            }
        }
        public override Vector2 Aim => DirectionMode == AimMode.Free360 ? lastAim : SideDepthPolicy.AttackAim(lastAim, facing);

        readonly HashSet<string> commandReceipts = new HashSet<string>();
        readonly Queue<string> receiptOrder = new Queue<string>();
        readonly HashSet<int> hitTargets = new HashSet<int>();
        Vector2 lastAim = Vector2.right, evadeDirection;
        float facing = 1, evadeRemaining;
        double now, previousTick, nextBasicAt, nextEvadeAt;
        bool hasTick;
        int controlFrame = -1, basicSerial;

        public override void Tick(double at)
        {
            if (!Finite(at) || hasTick && at < now) return;
            float dt = hasTick ? Mathf.Clamp((float)(at - previousTick), 0, Mathf.Max(.001f, MaximumMotionDelta)) : 0;
            now = previousTick = at;
            hasTick = true;
            Player?.Tick(at);
            if (Targets != null) foreach (var target in Targets) if (target != null) target.Tick(at);
            // No input or movement during a paused/frozen clock or a host input block.
            if (dt <= 0 || !ReadyForCombat || !InputAllowed || !Player.CanAct || ControlsLocked)
            { evadeRemaining = 0; return; }
            var move = ReadMove();
            if (move.sqrMagnitude > .0001f)
            {
                lastAim = move.normalized;
                if (Mathf.Abs(move.x) > .0001f) facing = Mathf.Sign(move.x);
            }
            if (controlFrame != Time.frameCount)
            {
                controlFrame = Time.frameCount;
                if (Pressed(EvadeKey) && now >= nextEvadeAt && evadeRemaining <= 0)
                {
                    evadeDirection = DirectionMode == AimMode.Free360 ? lastAim : SideDepthPolicy.EvadeAim(move, lastAim, facing);
                    evadeRemaining = Mathf.Max(0, EvadeDistance);
                    nextEvadeAt = now + Mathf.Max(0, EvadeCooldownSeconds);
                    Player.BeginInvulnerability(EvadeInvulnerabilitySeconds, now);
                }
                if (evadeRemaining <= 0 && (Pressed(BasicAttackKey) || MouseBasicAttack && MousePressed())) TryBasicAttack();
            }
            if (!Player.CanMove) return;
            if (evadeRemaining > 0)
            {
                float amount = Mathf.Min(evadeRemaining, Mathf.Max(.01f, EvadeSpeed) * dt);
                Vector2 actual = Player.SweepMove(evadeDirection.normalized * amount);
                evadeRemaining -= amount; // Never accumulate blocked motion for a future leap.
                Player.MarkExternalMovement(dt * 1.5f, now);
                if (actual.sqrMagnitude <= .000001f) evadeRemaining = 0;
            }
            else Player.SweepMove(Vector2.ClampMagnitude(move, 1) * Mathf.Max(0, MoveSpeed) * dt);
        }

        public bool TryBasicAttack()
        {
            if (!hasTick || !ReadyForCombat || !InputAllowed || !Player.CanAct || ControlsLocked || evadeRemaining > 0 || now < nextBasicAt) return false;
            nextBasicAt = now + Mathf.Max(0, BasicCooldownSeconds);
            string receipt = "sample:" + GetInstanceID() + ":basic:" + (++basicSerial);
            var cue = CreateCue(receipt, null, null, -1, Aim, now, false);
            ReportBasic(cue);
            ApplyDamage(cue, BasicDamage);
            return true;
        }

        public override bool TryExecuteCommand(CommandExecutionRequest request, Action<NativeAttackCue> committed)
        {
            if (!hasTick || !ReadyForCombat || !InputAllowed || !Player.CanAct || request == null || committed == null ||
                string.IsNullOrEmpty(request.Receipt) || string.IsNullOrEmpty(request.ParentOpportunityId) ||
                request.StepIndex < 0 || request.StepIndex >= 8 || !Finite(request.At) || Math.Abs(request.At - now) > .000001 ||
                !Finite(request.Direction.x) || !Finite(request.Direction.y) || commandReceipts.Contains(request.Receipt)) return false;
            commandReceipts.Add(request.Receipt);
            receiptOrder.Enqueue(request.Receipt);
            while (receiptOrder.Count > 256) commandReceipts.Remove(receiptOrder.Dequeue());
            var aim = request.Direction.sqrMagnitude > .0001f ? request.Direction.normalized : Aim;
            if (DirectionMode != AimMode.Free360) aim = SideDepthPolicy.AttackAim(aim, facing);
            var cue = CreateCue(request.Receipt, request.ParentOpportunityId, request.Syllable, request.StepIndex, aim, request.At, true);
            CommittedCommandCount++;
            committed(cue);
            float multiplier = CommandDamageMultipliers != null && request.StepIndex < CommandDamageMultipliers.Length
                ? CommandDamageMultipliers[request.StepIndex] : 1;
            ApplyDamage(cue, CommandDamage * Mathf.Max(0, multiplier));
            return true;
        }

        NativeAttackCue CreateCue(string receipt, string parent, string syllable, int step, Vector2 direction, double at, bool combo)
        {
            return new NativeAttackCue { Caster = Player.gameObject, Receipt = receipt, ParentOpportunityId = parent,
                Syllable = syllable, StepIndex = step, SubHitIndex = 0, IsCombo = combo, Direction = direction,
                Point = Player.transform.position, At = at };
        }

        void ApplyDamage(NativeAttackCue cue, float requestedDamage)
        {
            if (!Finite(requestedDamage) || requestedDamage <= 0 || Targets == null) return;
            hitTargets.Clear();
            Vector2 origin = Player.Position;
            if (DirectionMode == AimMode.HybridDepth) origin.y += SideDepthPolicy.DepthAimCorrection(lastAim, HybridDepthCorrection);
            foreach (var target in Targets)
            {
                if (target == null || target == Player || !target.isActiveAndEnabled || target.Dead || !hitTargets.Add(target.GetInstanceID())) continue;
                var difference = target.Position - origin;
                bool inRange = DirectionMode == AimMode.Free360
                    ? difference.magnitude <= Mathf.Max(0, AttackRange) && Vector2.Dot(difference, cue.Direction) >= -.05f
                    : SideDepthPolicy.CanHit(origin, target.Position, cue.Direction, AttackRange, DepthTolerance);
                if (!inRange || !target.TryReceiveDamage(requestedDamage, cue.Receipt, cue.SubHitIndex, cue.At, out var actual, out var died)) continue;
                AppliedDamageCount++;
                ReportDamage(new NativeDamageCue { Attacker = Player.gameObject, Target = target.gameObject,
                    Damage = actual, Critical = false, TargetDied = died, At = cue.At, CommandReceipt = cue.IsCombo ? cue.Receipt : null });
            }
        }

        public override void CancelPendingCommands() { evadeRemaining = 0; }
        void OnDisable() { evadeRemaining = 0; }

        static Vector2 ReadMove()
        {
            return new Vector2((Held(KeyCode.D) || Held(KeyCode.RightArrow) ? 1 : 0) - (Held(KeyCode.A) || Held(KeyCode.LeftArrow) ? 1 : 0),
                (Held(KeyCode.W) || Held(KeyCode.UpArrow) ? 1 : 0) - (Held(KeyCode.S) || Held(KeyCode.DownArrow) ? 1 : 0));
        }
        static bool Pressed(KeyCode code)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && MapKey(code, out var key) && Keyboard.current[key].wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            return Input.GetKeyDown(code);
#else
            return false;
#endif
        }
        static bool Held(KeyCode code)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && MapKey(code, out var key) && Keyboard.current[key].isPressed) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            return Input.GetKey(code);
#else
            return false;
#endif
        }
        static bool MousePressed()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER || !ENABLE_INPUT_SYSTEM
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }
#if ENABLE_INPUT_SYSTEM
        static bool MapKey(KeyCode code, out Key key)
        {
            string name = code.ToString();
            if (name.StartsWith("Alpha", StringComparison.Ordinal)) name = "Digit" + name.Substring(5);
            else if (name.StartsWith("Keypad", StringComparison.Ordinal) && name.Length == 7 && char.IsDigit(name[6])) name = "Numpad" + name.Substring(6);
            else if (code == KeyCode.Return) name = "Enter";
            else if (code == KeyCode.KeypadEnter) name = "NumpadEnter";
            else if (code == KeyCode.LeftControl) name = "LeftCtrl";
            else if (code == KeyCode.RightControl) name = "RightCtrl";
            return Enum.TryParse(name, true, out key) && key != Key.None;
        }
#endif
        static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
