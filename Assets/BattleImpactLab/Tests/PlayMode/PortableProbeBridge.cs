#if UNITY_EDITOR
using System;
using UnityEngine;

namespace BattleImpactLab.EditorTools
{
    // Used only by automated verification; never serialized into a sample scene.
    public sealed class PortableProbeBridge : BattleCombatBridge
    {
        public BattleActorBridge Player;
        public bool Allowed = true, Admit = true;
        public int Attempts, CancelCount;
        public CommandExecutionRequest LastRequest;
        public Action<NativeAttackCue> LastCallback;
        double now;
        public override BattleActorBridge Actor => Player;
        public override bool ReadyForCombat => isActiveAndEnabled && Player != null && Player.IsAlive;
        public override bool InputAllowed => Allowed;
        public override bool TryExecuteCommand(CommandExecutionRequest request, Action<NativeAttackCue> committed)
        {
            Attempts++; LastRequest = request; LastCallback = committed; return Admit;
        }
        public override void CancelPendingCommands() { CancelCount++; }
        public NativeAttackCue LastCue => new NativeAttackCue { Caster=Player.gameObject,
            Receipt=LastRequest.Receipt, ParentOpportunityId=LastRequest.ParentOpportunityId,
            StepIndex=LastRequest.StepIndex, Syllable=LastRequest.Syllable, Direction=LastRequest.Direction,
            IsCombo=true, At=now, Point=Player.transform.position };
        public override void Tick(double at) { now=at; base.Tick(at); }
        public void SendBasic(NativeAttackCue cue) { ReportBasic(cue); }
        public void SendDamage(NativeDamageCue cue) { ReportDamage(cue); }
    }
}
#endif
