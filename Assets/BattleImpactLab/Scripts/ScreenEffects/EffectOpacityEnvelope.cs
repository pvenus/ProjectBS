using System;

namespace BattleImpactLab
{
    // Hold/fade use the caller's simulation clock, including pause and hitstop.
    public static class EffectOpacityEnvelope
    {
        public static float Evaluate(double age, double hold, double fade)
        {
            if (double.IsNaN(age) || double.IsInfinity(age)) return 0;
            hold = double.IsNaN(hold) || double.IsInfinity(hold) ? 0 : Math.Max(0, hold);
            fade = double.IsNaN(fade) || double.IsInfinity(fade) ? 0 : Math.Max(0, fade);
            if (age < 0 || age < hold) return 1;
            if (fade <= 0) return 0;
            return (float)Math.Max(0, Math.Min(1, 1 - (age - hold) / fade));
        }
    }
}
