using System;

namespace BattleImpactLab
{
    // Bounds added presentation motion without changing native collision or depth policy.
    public static class NativeCommandMotionPolicy
    {
        static float Positive(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 0 : Math.Max(0, value);
        public static float Distance(float requested, float limit) => Math.Min(Positive(requested), Positive(limit));
        public static float PoseHold(float requested, bool untilNextCommand, float maximum)
        {
            float hold = Positive(requested);
            return untilNextCommand && hold > 0 ? Math.Max(hold, Positive(maximum)) : hold;
        }
        public static float Step(float remaining, float speed, float pendingSeconds, float maxTickSeconds) =>
            Math.Min(Positive(remaining), Positive(speed) * Math.Min(Positive(pendingSeconds), Positive(maxTickSeconds)));
        public static double Deadline(double at, float distance, float speed) =>
            at + (Positive(speed) > 0 ? Positive(distance) / Positive(speed) : 0) + .25;
    }
}
