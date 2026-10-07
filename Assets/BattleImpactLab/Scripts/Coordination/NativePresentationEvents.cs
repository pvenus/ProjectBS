using System;
using UnityEngine;

namespace BattleImpactLab
{
    public struct NativeAttackCue
    {
        public GameObject Caster;
        public string Receipt, ParentOpportunityId, Syllable;
        public int StepIndex, SubHitIndex;
        public bool IsCombo;
        public Vector2 Direction;
        public Vector3 Point;
        public AnimationClip BodyClip;
        public double At;
    }
    public struct NativeDamageCue
    {
        public GameObject Attacker, Target;
        public float Damage;
        public bool Critical, TargetDied;
        public double At;
        // Empty when the native producer has no execution token (for example a non-projectile hit).
        public string CommandReceipt;
    }

    // Scene-local presentation transport. Never decides input, damage or opportunity state.
    public sealed class NativePresentationEvents : MonoBehaviour
    {
        public event Action<string,double> ComboStarted;
        public event Action<NativeAttackCue> BasicCommitted;
        public event Action<NativeAttackCue> CommandStarting;
        public event Action<NativeAttackCue> CommandCommitted;
        public event Action<NativeDamageCue> DamageApplied;
        public event Action<double> ComboCompleted, Cancelled, Ticked;
        double now;
        public void PublishComboStarted(string id,double at) { if(isActiveAndEnabled) ComboStarted?.Invoke(id,at); }
        public void PublishBasic(NativeAttackCue cue) { if(isActiveAndEnabled) BasicCommitted?.Invoke(cue); }
        public void PublishCommandStarting(NativeAttackCue cue) { if(isActiveAndEnabled) CommandStarting?.Invoke(cue); }
        public void PublishCommand(NativeAttackCue cue) { if(isActiveAndEnabled) CommandCommitted?.Invoke(cue); }
        public void PublishDamage(NativeDamageCue cue) { if(isActiveAndEnabled) DamageApplied?.Invoke(cue); }
        public void PublishComboCompleted(double at) { if(isActiveAndEnabled) ComboCompleted?.Invoke(at); }
        public void PublishCancelled(double at) { if(isActiveAndEnabled) Cancelled?.Invoke(at); }
        public void Tick(double at) { if(isActiveAndEnabled) { now=at; Ticked?.Invoke(at); } }
        void OnDisable() { Cancelled?.Invoke(now); }
    }
}
