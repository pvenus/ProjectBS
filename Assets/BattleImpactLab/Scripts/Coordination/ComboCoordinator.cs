using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleImpactLab
{
    /// <summary>Owns the simulation clock and connects judgement, host combat and presentation.</summary>
    [DefaultExecutionOrder(-19000)]
    public sealed class ComboCoordinator : MonoBehaviour
    {
        public NativeGameSettings Settings;
        public BattleCombatBridge Combat;
        [Tooltip("A component implementing ICommandView. It only displays commands and reports input.")]
        public MonoBehaviour CommandView;
        public NativePresentationEvents Presentation;
        public CommandRhythmTextPresenter RhythmText;
        public NativeEffectOptions Effects;
        [Min(.1f)] public float CommitTimeoutSeconds = 2;
        public bool ShowDiagnostics = true;
        public bool DriveAutomatically = true;
        public bool Paused;
        public ComboOpportunity ActiveOpportunity => combo?.Active;
        public double ClockNow => clock.Now;
        public bool HasPendingAttacks => pending.Count > 0 || inFlight != null;
        public bool CanAcceptCommands => isActiveAndEnabled && advancing && !Paused &&
            Combat != null && Combat.ReadyForCombat && Combat.InputAllowed &&
            Combat.Actor != null && Combat.Actor.IsAlive && Combat.Actor.CanAct;
        public event Action<CommandJudgement> CommandJudged;

        readonly LabClock clock = new LabClock();
        readonly Queue<CommandExecutionRequest> pending = new Queue<CommandExecutionRequest>();
        readonly HashSet<string> contacts = new HashSet<string>();
        readonly HashSet<string> committedCommands = new HashSet<string>();
        readonly HashSet<string> basics = new HashSet<string>();
        readonly Queue<string> basicOrder = new Queue<string>();
        readonly Queue<string> contactOrder = new Queue<string>();
        ComboCore combo;
        ICommandView view;
        MonoBehaviour boundView;
        BattleCombatBridge boundCombat;
        ComboStartCondition startCondition;
        CommandExecutionRequest inFlight;
        int epoch, serial;
        bool initialized, advancing, wasReady, completionPending, failurePending;
        double nextCommit, deadline, reopenAt;
        float minimumInterval, restartDelay;
        string lastResult = "Waiting for combat adapter";

        void Awake() { Initialize(); }
        public void Initialize()
        {
            if (initialized) return;
            if (Settings == null) Settings = GetComponent<NativeGameSettings>();
            if (Settings == null) throw new InvalidOperationException("Assign a NativeGameSettings component.");
            if (Presentation == null) Presentation = GetComponent<NativePresentationEvents>();
            if (Presentation == null) Presentation = gameObject.AddComponent<NativePresentationEvents>();
            combo = new ComboCore(Settings.CreateProfile());
            combo.Judged += OnJudged;
            startCondition = Settings.ComboStart;
            minimumInterval = Mathf.Max(0, Settings.MinimumCommandAttackInterval);
            restartDelay = Mathf.Max(.1f, Settings.AlwaysRestartDelay);
            initialized = true;
            Bind();
        }

        void Bind()
        {
            if (boundView != CommandView)
            {
                if (view != null) view.InputIntent -= SubmitCommand;
                SetCapture(boundView, false);
                boundView = CommandView;
                view = boundView as ICommandView;
                if (view != null) view.InputIntent += SubmitCommand;
            }
            if (boundCombat != Combat)
            {
                CancelCombo();
                if (boundCombat != null) { boundCombat.BasicCommitted -= OnBasic; boundCombat.DamageApplied -= OnDamage; }
                boundCombat = Combat;
                if (boundCombat != null) { boundCombat.BasicCommitted += OnBasic; boundCombat.DamageApplied += OnDamage; }
            }
        }

        void Update() { if (DriveAutomatically) TickSimulation(Time.deltaTime); }
        // Public for deterministic host stepping and the empty-project verification runner.
        public void TickSimulation(float delta)
        {
            Initialize();
            if (boundView != CommandView || boundCombat != Combat) { CancelCombo(); Bind(); }
            bool ready = Combat != null && Combat.ReadyForCombat;
            advancing = !Paused && ready && Combat.InputAllowed && delta > 0 && !float.IsNaN(delta) && !float.IsInfinity(delta);
            if (wasReady && !ready || !advancing && HasPendingAttacks) CancelCombo();
            wasReady = ready;
            clock.Paused = !advancing;
            clock.Advance(delta);
            LockSampleControls();
            Combat?.Tick(clock.Now);
            if (advancing)
            {
                combo.Tick(clock.Now);
                if (inFlight != null && clock.Now > deadline) { lastResult = "Combat commit timed out"; CancelCombo(); }
                if (startCondition == ComboStartCondition.Always && !HasPendingAttacks &&
                    (combo.Active == null || combo.Active.State != OpportunityState.Active) && clock.Now >= reopenAt)
                    OpenOpportunity("always");
                FlushOne();
                if (completionPending && !HasPendingAttacks)
                {
                    completionPending = false;
                    Presentation.PublishComboCompleted(clock.Now);
                    reopenAt = clock.Now + restartDelay;
                }
                if (failurePending && !HasPendingAttacks)
                {
                    failurePending = false;
                    Presentation.PublishCancelled(clock.Now);
                    reopenAt = clock.Now + restartDelay;
                }
            }
            LockSampleControls();
            SetCapture(boundView, CanAcceptCommands);
            if (boundView != null && boundView.isActiveAndEnabled) view?.Present(combo.Active, clock.Now);
            RhythmText?.Tick(clock.Now);
            Effects?.Tick(clock.Now);
            Presentation.Tick(clock.Now);
        }

        void LockSampleControls()
        {
            if (Combat is SampleCombatBridge sample)
                sample.ControlsLocked = HasPendingAttacks || combo?.Active?.State == OpportunityState.Active;
        }
        static void SetCapture(MonoBehaviour component, bool allow)
        {
            if (component is FixedCommandView fixedView) fixedView.CaptureKeyboard = allow;
            if (component is ApproachingNotesView notes) notes.CaptureKeyboard = allow;
            if (component is InkBeatSweepView sweep) sweep.CaptureKeyboard = allow;
        }
        public void SubmitCommand(string action)
        {
            if (!CanAcceptCommands || view != null && boundView != null && !boundView.isActiveAndEnabled) return;
            combo.Input(new CommandInputIntent { OpportunityId = combo.Active?.Id, Action = action, At = clock.Now });
        }
        public bool TryStartManualAction()
        {
            Initialize();
            return startCondition == ComboStartCondition.ManualAction && CanAcceptCommands && OpenOpportunity("manual");
        }
        public bool NotifyParry(string confirmedReceipt)
        {
            return startCondition == ComboStartCondition.Parry && CanAcceptCommands &&
                !string.IsNullOrEmpty(confirmedReceipt) && OpenOpportunity("parry:" + confirmedReceipt);
        }
        bool OpenOpportunity(string source)
        {
            if (!CanAcceptCommands || HasPendingAttacks || completionPending || failurePending || Combat.Actor == null || !Combat.Actor.CanAct ||
                combo.Active?.State == OpportunityState.Active) return false;
            string receipt = source.StartsWith("parry:", StringComparison.Ordinal) || source.StartsWith("basic:", StringComparison.Ordinal)
                ? source : source + ":" + (++serial);
            bool opened = combo.Commit(new AttackCommitted { CasterId = Combat.Actor.GetInstanceID().ToString(),
                ExecutionId = receipt, Aim = Combat.Aim, At = clock.Now });
            if (opened) { committedCommands.Clear(); Presentation.PublishComboStarted(combo.Active.Id, clock.Now); lastResult = "Combo started"; }
            return opened;
        }
        void OnBasic(NativeAttackCue cue)
        {
            if (!CanAcceptCommands || cue.IsCombo || cue.Caster != Combat.Actor?.gameObject || string.IsNullOrEmpty(cue.Receipt) ||
                double.IsNaN(cue.At) || double.IsInfinity(cue.At) || Math.Abs(cue.At - clock.Now) > .000001 || !basics.Add(cue.Receipt)) return;
            basicOrder.Enqueue(cue.Receipt);
            if (basicOrder.Count > 256) basics.Remove(basicOrder.Dequeue());
            Presentation.PublishBasic(cue); // Starting a combo never emits a jangdan syllable.
            if (startCondition == ComboStartCondition.AttackCommitted) OpenOpportunity("basic:" + cue.Receipt);
        }
        void OnDamage(NativeDamageCue cue)
        {
            if (cue.Damage <= 0 || float.IsNaN(cue.Damage) || float.IsInfinity(cue.Damage) ||
                double.IsNaN(cue.At) || double.IsInfinity(cue.At) || Math.Abs(cue.At - clock.Now) > .000001 ||
                Combat?.Actor == null || cue.Attacker != Combat.Actor.gameObject && cue.Target != Combat.Actor.gameObject) return;
            if (!string.IsNullOrEmpty(cue.CommandReceipt) && cue.CommandReceipt.Contains(":command:") &&
                !committedCommands.Contains(cue.CommandReceipt)) return;
            if (!string.IsNullOrEmpty(cue.CommandReceipt) && cue.Target != null)
            {
                string key = cue.CommandReceipt + ":" + cue.Target.GetInstanceID();
                if (!contacts.Add(key)) return;
                contactOrder.Enqueue(key);
                if (contactOrder.Count > 256) contacts.Remove(contactOrder.Dequeue());
            }
            Presentation.PublishDamage(cue);
            Effects?.Hit(clock.Now);
            if (startCondition == ComboStartCondition.CriticalHit && cue.Attacker == Combat.Actor.gameObject &&
                NativeComboStartPolicy.CriticalMayStart(cue.Damage, cue.Critical, cue.CommandReceipt)) OpenOpportunity("critical");
        }
        void OnJudged(CommandJudgement judgement)
        {
            int generation = epoch;
            view?.ShowJudgement(judgement);
            CommandJudged?.Invoke(judgement);
            if (generation != epoch) return;
            // A failed later key ends input, but earlier accepted attacks still commit.
            if (judgement.Grade == JudgementGrade.Fail) { completionPending = false; failurePending = true; return; }
            pending.Enqueue(new CommandExecutionRequest { Receipt = "lab:"+GetInstanceID()+":"+combo.Active.Id + ":command:" + judgement.StepIndex,
                ParentOpportunityId = combo.Active.Id, StepIndex = judgement.StepIndex,
                Syllable = NativeCommandPattern.Syllable(judgement.StepIndex), Direction = Combat.Aim, At = clock.Now });
            completionPending = judgement.Completed;
        }
        void FlushOne()
        {
            if (inFlight != null || pending.Count == 0 || clock.Now < nextCommit || !CanAcceptCommands) return;
            inFlight = pending.Dequeue();
            var request = inFlight;
            request.At = clock.Now;
            deadline = clock.Now + Mathf.Max(.1f, CommitTimeoutSeconds);
            int generation = epoch;
            var backend = Combat;
            Presentation.PublishCommandStarting(new NativeAttackCue { Caster = Combat.Actor.gameObject,
                Receipt = request.Receipt, ParentOpportunityId = request.ParentOpportunityId,
                Syllable = request.Syllable, StepIndex = request.StepIndex, Direction = request.Direction,
                IsCombo = true, Point = Combat.Actor.transform.position, At = clock.Now });
            if (generation != epoch || inFlight != request || Combat != backend || !CanAcceptCommands) return;
            bool admitted = backend.TryExecuteCommand(request, cue =>
            {
                if (generation != epoch || inFlight != request || !CanAcceptCommands) return;
                if (cue.Receipt != request.Receipt || cue.ParentOpportunityId != request.ParentOpportunityId ||
                    cue.StepIndex != request.StepIndex || cue.Caster != Combat.Actor.gameObject || !cue.IsCombo ||
                    double.IsNaN(cue.At) || double.IsInfinity(cue.At) || Math.Abs(cue.At-clock.Now) > .000001)
                { lastResult = "Invalid combat receipt"; CancelCombo(); return; }
                inFlight = null;
                committedCommands.Add(request.Receipt);
                nextCommit = clock.Now + minimumInterval;
                cue.Syllable = request.Syllable;
                int phraseIndex = request.StepIndex >= 4 ? request.StepIndex - 4 : request.StepIndex == 2 ? 1 : 0;
                int phraseLength = request.StepIndex >= 4 ? 4 : request.StepIndex == 1 || request.StepIndex == 2 ? 2 : 1;
                RhythmText?.ShowCommitted(cue.Receipt, cue.Syllable, cue.Point, clock.Now, phraseIndex, phraseLength);
                Effects?.EmitAttack(cue.Point, cue.Direction, clock.Now);
                Presentation.PublishCommand(cue);
                lastResult = cue.Syllable + " / committed";
            });
            if (!admitted && generation == epoch) { lastResult = "Combat adapter rejected attack"; CancelCombo(); }
        }
        public void CancelCombo()
        {
            epoch++;
            inFlight = null;
            pending.Clear();
            completionPending = false;
            failurePending = false;
            committedCommands.Clear();
            var executingCombat = boundCombat != null ? boundCombat : Combat;
            executingCombat?.CancelPendingCommands();
            if (executingCombat is SampleCombatBridge oldSample) oldSample.ControlsLocked = false;
            // End emits a Fail judgement; suppress recursion before notifying presentation.
            if (combo?.Active?.State == OpportunityState.Active)
            { combo.Judged -= OnJudged; combo.Cancel(); combo.Judged += OnJudged; }
            Presentation?.PublishCancelled(clock.Now);
            reopenAt = clock.Now + restartDelay;
            if (executingCombat == Combat) LockSampleControls();
        }
        void OnDisable()
        {
            advancing = false;
            CancelCombo();
            SetCapture(boundView, false);
            if (view != null) view.InputIntent -= SubmitCommand;
            if (boundCombat != null) { boundCombat.BasicCommitted -= OnBasic; boundCombat.DamageApplied -= OnDamage; }
            boundView = null; boundCombat = null; view = null;
        }
        void OnEnable() { if (initialized) Bind(); }
        void OnGUI()
        {
            if (!ShowDiagnostics) return;
            GUILayout.BeginArea(new Rect(12, 12, 520, 125), GUI.skin.box);
            GUILayout.Label("BattleImpactLab / " + startCondition + " / " + Settings.CommandSystem);
            GUILayout.Label("Space: combo | F / LMB: basic | WASD: move | Left Ctrl: evade | C: cancel");
            GUILayout.Label("J K K L I I I I / " + combo?.Active?.State + " / " + lastResult);
            GUILayout.EndArea();
        }
    }
}
