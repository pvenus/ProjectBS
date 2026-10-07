using UnityEngine;

namespace BattleImpactLab
{
    public enum ComboStartCondition { AttackCommitted, Always, Parry, CriticalHit, ManualAction }

    // Snapshot once at startup; mutually exclusive rules never change mid-opportunity.
    public sealed class NativeGameSettings : MonoBehaviour
    {
        [Header("Pre-game settings (restart Play Mode after changing)")]
        public CommandInputMode CommandSystem = CommandInputMode.SequenceOnly;
        [Tooltip("CriticalHit consumes confirmed outgoing positive critical damage, excluding combo child attacks. Parry requires a confirmed producer to call NotifyParry; the current native battle has no parry event.")]
        public ComboStartCondition ComboStart = ComboStartCondition.AttackCommitted;
        [Header("Rhythm acceptance: Bad also activates its attack")]
        [Min(0)] public float PerfectWindow = .18f;
        [Min(0)] public float GoodWindow = .35f;
        [Min(0)] public float BadWindow = .65f;
        [Min(.1f)] public float AlwaysRestartDelay = 1.4f;
        [Tooltip("Minimum spacing between accepted command attacks; does not limit sequence input timing.")]
        [Min(0)] public float MinimumCommandAttackInterval = .12f;

        public CommandProfile CreateProfile()
        {
            var profile = NativeCommandPattern.CreateNativeProfile();
            profile.InputMode = CommandSystem;
            profile.PerfectWindow = PerfectWindow;
            profile.GoodWindow = GoodWindow;
            profile.BadWindow = BadWindow;
            return profile;
        }
        void OnValidate()
        {
            PerfectWindow = Mathf.Max(0, PerfectWindow);
            GoodWindow = Mathf.Max(PerfectWindow, GoodWindow);
            BadWindow = Mathf.Max(GoodWindow, BadWindow);
            AlwaysRestartDelay = Mathf.Max(.1f, AlwaysRestartDelay);
            MinimumCommandAttackInterval = Mathf.Max(0, MinimumCommandAttackInterval);
        }
    }
}
