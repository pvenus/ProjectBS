using UnityEngine;

namespace BattleImpactLab
{
    /// <summary>Host character boundary. No ProjectBS types are required.</summary>
    public abstract class BattleActorBridge : MonoBehaviour
    {
        public virtual bool IsAlive => isActiveAndEnabled;
        public virtual Transform VisualRoot => transform;
        public virtual bool CanAct => isActiveAndEnabled;
        public virtual bool CanMove => CanAct;
        public virtual bool ExternalMovementActive => false;
        public virtual bool IsBoss => false;
        public virtual bool IsPlayer => false;
        public virtual Vector2 Position => transform.position;
        // Return the actual displacement after the host's collision/bounds check.
        public abstract Vector2 SweepMove(Vector2 requestedDisplacement);
        public abstract void Stagger(float seconds, double now);
        public virtual void Tick(double now) { }
    }
}
