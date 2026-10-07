using UnityEngine;

namespace BattleImpactLab
{
    // Remove presentation before native Update code can read the camera baseline.
    [DefaultExecutionOrder(-30000)]
    public sealed class NativeCameraBaselineReset : MonoBehaviour
    {
        public NativeCameraEffect Owner;
        void Update() { if (Owner != null) Owner.RemoveBeforeNativeUpdate(); }
        void FixedUpdate() { if (Owner != null) Owner.RemoveBeforeNativeUpdate(); }
    }
}
