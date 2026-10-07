using UnityEngine;

namespace BattleImpactLab
{
    // Virtual depth is the ground plane's Y coordinate, never character height.
    // One policy is consumed by attack, movement, evade, hit admission and sorting.
    public static class SideDepthPolicy
    {
        public static Vector2 AttackAim(Vector2 rawAim, float previousFacing = 1)
        {
            float facing = Mathf.Abs(rawAim.x) > .0001f ? Mathf.Sign(rawAim.x) : Mathf.Sign(previousFacing);
            return new Vector2(facing == 0 ? 1 : facing, 0);
        }

        public static Vector2 EvadeAim(Vector2 moveInput, Vector2 rawAim, float previousFacing = 1)
        {
            Vector2 intent = moveInput.sqrMagnitude > .0001f ? moveInput : rawAim;
            if (Mathf.Abs(intent.y) > Mathf.Abs(intent.x)) return new Vector2(0, Mathf.Sign(intent.y));
            return AttackAim(intent, previousFacing);
        }

        public static bool CanHit(Vector2 origin, Vector2 target, Vector2 attackAim, float range, float depthTolerance)
        {
            Vector2 difference = target - origin;
            float forward = difference.x * AttackAim(attackAim).x;
            return forward >= -.05f && forward <= Mathf.Max(0, range) &&
                Mathf.Abs(difference.y) <= Mathf.Max(0, depthTolerance);
        }

        public static int SortingOrder(float groundDepth, int baseOrder = 100)
        {
            return baseOrder - Mathf.RoundToInt(groundDepth * 100);
        }

        public static float DepthAimCorrection(Vector2 rawAim, float maxCorrection)
        {
            // Optional target-point correction. It does not rotate the horizontal strike.
            return Mathf.Clamp(rawAim.y, -1, 1) * Mathf.Max(0, maxCorrection);
        }
    }
}
