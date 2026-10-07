using System;
using UnityEngine;

namespace BattleImpactLab
{
    // v1: all timestamps use the coordinator-owned simulation clock.
    public enum OpportunityState { Active, Success, Failed, Cancelled, Expired }
    public enum JudgementGrade { Perfect, Good, Bad, Fail }
    public enum CommandInputMode { SequenceOnly, Rhythm }
    public enum AimMode { Free360, SideDepth, HybridDepth }
    public enum CommandMode { FixedCommand, ApproachingNotes, BeatSweep }
    [Serializable] public class CommandStep { public string Symbol; public string Action; public float Offset; }
    [Serializable] public class CommandProfile
    {
        public string Id = "v1";
        public CommandInputMode InputMode = CommandInputMode.SequenceOnly;
        public float PerfectWindow = .18f, GoodWindow = .35f, BadWindow = .65f;
        public CommandStep[] Steps = {
            new CommandStep { Symbol="덩", Action="J", Offset=.8f },
            new CommandStep { Symbol="기덕", Action="K", Offset=1.4f },
            new CommandStep { Symbol="기덕", Action="K", Offset=1.7f },
            new CommandStep { Symbol="쿵", Action="L", Offset=2.3f },
            new CommandStep { Symbol="더러러러", Action="I", Offset=2.9f },
            new CommandStep { Symbol="더러러러", Action="I", Offset=3.1f },
            new CommandStep { Symbol="더러러러", Action="I", Offset=3.3f } };
    }
    public struct AttackCommitted { public string CasterId, ExecutionId, SkillId, ParentOpportunityId; public int ActionIndex; public Vector2 Aim; public double At; }
    public class ComboOpportunity { public string Id, CasterId, SourceExecutionId; public double OpenedAt, ExpiresAt; public int StepIndex; public OpportunityState State; public CommandProfile Profile; }
    public struct CommandInputIntent { public string OpportunityId, Action; public double At; }
    public struct CommandJudgement { public string OpportunityId; public int StepIndex; public JudgementGrade Grade; public bool Completed; }
    public struct FollowupRequest { public string CasterId, ParentOpportunityId; }
    public struct HitContact { public string ExecutionId, TargetRootId, Symbol; public int SubHitIndex; public Vector2 Point, Direction; public double At; }
    public sealed class LabClock { public double Now { get; private set; } public bool Paused; public float HitstopRemaining; public void Advance(float dt) { if(Paused)return; if(HitstopRemaining>0){HitstopRemaining=Mathf.Max(0,HitstopRemaining-dt);return;} Now+=Mathf.Max(0,dt); } }
    public interface IComboCore { ComboOpportunity Active { get; } event Action<CommandJudgement> Judged; event Action<FollowupRequest> Followup; bool Commit(AttackCommitted attack); void Input(CommandInputIntent input); void Tick(double now); void Cancel(); }
    public interface ICommandView { event Action<string> InputIntent; void Present(ComboOpportunity opportunity, double now); void ShowJudgement(CommandJudgement judgement); }
    public interface IHitFeedback { void Contact(HitContact contact); void Tick(double now); }
}
