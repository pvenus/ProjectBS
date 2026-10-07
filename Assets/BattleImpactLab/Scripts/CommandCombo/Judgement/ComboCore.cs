using System;
using System.Collections.Generic;

namespace BattleImpactLab
{
    /// <summary>Single-caster pilot. Feed Commit, Input and Tick the same simulation clock.</summary>
    public sealed class ComboCore : IComboCore
    {
        private const int ReceiptCapacity = 256;
        private readonly HashSet<string> receipts = new HashSet<string>();
        private readonly Queue<string> receiptOrder = new Queue<string>();
        private readonly CommandProfile profile;
        private long sequence;
        private double lastTime = double.NegativeInfinity;
        public ComboOpportunity Active { get; private set; }
        public event Action<CommandJudgement> Judged;
        public event Action<FollowupRequest> Followup;

        public ComboCore(CommandProfile profile = null)
        {
            this.profile = Snapshot(profile ?? new CommandProfile());
        }

        public bool Commit(AttackCommitted attack)
        {
            if (!ValidTime(attack.At) || string.IsNullOrEmpty(attack.CasterId) ||
                string.IsNullOrEmpty(attack.ExecutionId) || !string.IsNullOrEmpty(attack.ParentOpportunityId)) return false;
            Tick(attack.At);
            // Length prefixes avoid ambiguous IDs; contact/subhit dedup belongs to feedback.
            string key = attack.CasterId.Length + ":" + attack.CasterId + attack.ExecutionId.Length + ":" + attack.ExecutionId + ":" + attack.ActionIndex;
            if (!receipts.Add(key)) return false;
            receiptOrder.Enqueue(key);
            if (receiptOrder.Count > ReceiptCapacity) receipts.Remove(receiptOrder.Dequeue());
            if (Active != null && Active.State == OpportunityState.Active) return false;
            Active = new ComboOpportunity {
                Id = "combo-" + (++sequence), CasterId = attack.CasterId,
                SourceExecutionId = attack.ExecutionId, OpenedAt = attack.At,
                ExpiresAt = profile.InputMode == CommandInputMode.SequenceOnly ? double.PositiveInfinity : attack.At + profile.Steps[profile.Steps.Length - 1].Offset + profile.BadWindow,
                State = OpportunityState.Active, Profile = Snapshot(profile), StepIndex = 0
            };
            return true;
        }

        public void Input(CommandInputIntent input)
        {
            if (!ValidTime(input.At) || Active == null || Active.State != OpportunityState.Active || input.OpportunityId != Active.Id) return;
            Tick(input.At);
            if (Active.State != OpportunityState.Active) return;
            var opportunity = Active;
            int index = opportunity.StepIndex;
            var step = opportunity.Profile.Steps[index];
            double error = Math.Abs(input.At - (opportunity.OpenedAt + step.Offset));
            // Small tolerance accounts only for float profile offsets promoted to double.
            const double epsilon = 0.000001;
            var grade = input.Action != step.Action ? JudgementGrade.Fail
                : opportunity.Profile.InputMode == CommandInputMode.SequenceOnly ? JudgementGrade.Good
                : error <= opportunity.Profile.PerfectWindow + epsilon ? JudgementGrade.Perfect
                : error <= opportunity.Profile.GoodWindow + epsilon ? JudgementGrade.Good
                : error <= opportunity.Profile.BadWindow + epsilon ? JudgementGrade.Bad : JudgementGrade.Fail;
            bool completed = grade == JudgementGrade.Fail || index + 1 == opportunity.Profile.Steps.Length;
            if (grade == JudgementGrade.Fail) opportunity.State = OpportunityState.Failed;
            else { opportunity.StepIndex++; if (completed) opportunity.State = OpportunityState.Success; }
            Judged?.Invoke(new CommandJudgement { OpportunityId = opportunity.Id, StepIndex = index, Grade = grade, Completed = completed && grade != JudgementGrade.Fail });
            if (completed && grade != JudgementGrade.Fail)
                Followup?.Invoke(new FollowupRequest { CasterId = opportunity.CasterId, ParentOpportunityId = opportunity.Id });
        }

        public void Tick(double now)
        {
            if (!ValidTime(now)) return;
            lastTime = now;
            if (Active == null || Active.State != OpportunityState.Active || Active.Profile.InputMode == CommandInputMode.SequenceOnly) return;
            double deadline = Active.OpenedAt + Active.Profile.Steps[Active.StepIndex].Offset + Active.Profile.BadWindow;
            if (now > deadline + 0.000001) End(OpportunityState.Expired);
        }

        public void Cancel()
        {
            if (Active != null && Active.State == OpportunityState.Active) End(OpportunityState.Cancelled);
        }

        private void End(OpportunityState state)
        {
            Active.State = state;
            Judged?.Invoke(new CommandJudgement { OpportunityId = Active.Id, StepIndex = Active.StepIndex, Grade = JudgementGrade.Fail, Completed = false });
        }

        private bool ValidTime(double at) => !double.IsNaN(at) && !double.IsInfinity(at) && at >= lastTime;

        private static CommandProfile Snapshot(CommandProfile source)
        {
            if (source.Steps == null || source.Steps.Length == 0 || float.IsNaN(source.PerfectWindow) || float.IsInfinity(source.PerfectWindow) ||
                float.IsNaN(source.GoodWindow) || float.IsInfinity(source.GoodWindow) || float.IsNaN(source.BadWindow) || float.IsInfinity(source.BadWindow) ||
                source.PerfectWindow < 0 || source.GoodWindow < source.PerfectWindow || source.BadWindow < source.GoodWindow ||
                (source.InputMode != CommandInputMode.SequenceOnly && source.InputMode != CommandInputMode.Rhythm))
                throw new ArgumentException("A command profile requires steps and finite, ordered nonnegative windows.");
            var result = new CommandProfile { Id = source.Id, InputMode = source.InputMode, PerfectWindow = source.PerfectWindow, GoodWindow = source.GoodWindow, BadWindow = source.BadWindow, Steps = new CommandStep[source.Steps.Length] };
            float previous = -1;
            for (int i = 0; i < source.Steps.Length; i++) {
                var step = source.Steps[i];
                if (step == null || string.IsNullOrEmpty(step.Action) || float.IsNaN(step.Offset) || float.IsInfinity(step.Offset) || step.Offset < 0 || step.Offset < previous)
                    throw new ArgumentException("Each command requires an action and finite nonnegative ordered offset.");
                result.Steps[i] = new CommandStep { Symbol = step.Symbol, Action = step.Action, Offset = step.Offset };
                previous = step.Offset;
            }
            return result;
        }
    }
}
