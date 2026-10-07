using System;

namespace BattleImpactLab
{
    public static class NativeComboStartPolicy
    {
        // A delayed hit from a prior command must never recursively create an opportunity.
        public static bool CriticalMayStart(float damage, bool critical, string executionToken)
        {
            return critical && damage > 0 && !float.IsNaN(damage) && !float.IsInfinity(damage) &&
                (string.IsNullOrEmpty(executionToken) || executionToken.IndexOf(":command:", StringComparison.Ordinal) < 0);
        }
    }
}
