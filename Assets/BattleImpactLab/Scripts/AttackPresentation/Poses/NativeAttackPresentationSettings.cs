using System;
using UnityEngine;

namespace BattleImpactLab
{
    public enum NativeHitSpriteSet { Ink, ComicSfx, Custom }
    public enum NativeAttackPoseMode { Default, AttackPoseSprites }
    public enum NativeAttackPoseMirror { Off, AttackDirection, NativeFacing }

    [Serializable]
    public sealed class NativeAttackPoseSpriteSlot
    {
        public Sprite Sprite;
        public Vector2 Offset;
        [Min(.01f)] public float WorldHeight = 1.8f;
        public NativeAttackPoseMirror Mirror = NativeAttackPoseMirror.AttackDirection;
        [Min(.01f)] public float Hold = .12f;
        public bool Ready => Sprite != null && Sprite.bounds.size.y > .0001f && WorldHeight > 0 && Hold > 0;
    }

    [Serializable]
    public sealed class NativeAttackStepPresentation
    {
        [Min(0)] public float MoveDistance = .25f;
        [Min(.01f)] public float MoveSpeed = 4f;
        [Tooltip("Positive proven damage only. Uses native resistance and StunDuration; naturally expires through native status tick.")]
        [Min(0)] public float HitStaggerSeconds = .065f;
        [Min(0)] public float KnockbackDistance;
        [Min(0)] public float GatherDistance;
        [Min(.01f)] public float ReactionSpeed = 6f;
        [Min(0)] public float GatherStopRadius = .8f;
        [Min(0)] public float BossDistanceCap = .12f;
        [Min(0)] public float BossStaggerCap = .04f;
        public bool HoldComicPose = true;
        [Range(0, 1)] public float ComicSample = .98f;
        [Min(0)] public float ComicHold = .12f;
        [Min(0)] public float ParticleScale = .15f;
        [Min(.01f)] public float ParticleLifetime = .18f;
        public Color ParticleColor = Color.white;
        public Sprite HitSpriteOverride;
        public NativeAttackStepPresentation Snapshot() => (NativeAttackStepPresentation)MemberwiseClone();
    }
}
