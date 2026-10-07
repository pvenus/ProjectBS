namespace BattleImpactLab
{
    // No Unity dependency: the syllable reuse and approval/fallback rule are executable in static regression checks.
    public enum NativeAttackPoseKey { Dung, Gi, Deok, Kung, Deo, Reo }
    public static class NativeAttackPoseSelection
    {
        public static bool TryMap(int step, out NativeAttackPoseKey pose)
        {
            pose = NativeAttackPoseKey.Dung;
            if (step < 0 || step >= 8) return false;
            pose = step >= 5 ? NativeAttackPoseKey.Reo : (NativeAttackPoseKey)step;
            return true;
        }
        public static bool CanReplace(bool enabled, bool spriteMode, bool approved, bool slotReady, bool clipReady, bool visualReady)
            => enabled && visualReady && (spriteMode ? approved && slotReady : clipReady);
    }
}
