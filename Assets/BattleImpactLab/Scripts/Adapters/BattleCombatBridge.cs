using System;
using UnityEngine;

namespace BattleImpactLab
{
    [Serializable]
    public sealed class CommandExecutionRequest
    {
        public string Receipt, ParentOpportunityId, Syllable;
        public int StepIndex;
        public Vector2 Direction;
        public double At;
    }

    /// <summary>Only the host adapter admits attacks and reports actual commits/damage.</summary>
    public abstract class BattleCombatBridge : MonoBehaviour
    {
        public abstract BattleActorBridge Actor { get; }
        public abstract bool ReadyForCombat { get; }
        public virtual bool InputAllowed => Application.isFocused;
        public virtual Vector2 Aim => Vector2.right;
        public event Action<NativeAttackCue> BasicCommitted;
        public event Action<NativeDamageCue> DamageApplied;
        // Callback only after the attack really commits; admission is not a hit.
        public abstract bool TryExecuteCommand(CommandExecutionRequest request, Action<NativeAttackCue> committed);
        public virtual void CancelPendingCommands() { }
        public virtual void Tick(double now) { Actor?.Tick(now); }
        protected void ReportBasic(NativeAttackCue cue) => BasicCommitted?.Invoke(cue);
        protected void ReportDamage(NativeDamageCue cue) => DamageApplied?.Invoke(cue);
    }
}
