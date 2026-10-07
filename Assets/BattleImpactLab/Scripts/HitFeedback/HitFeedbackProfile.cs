using System;
using UnityEngine;

namespace BattleImpactLab
{
    [CreateAssetMenu(menuName = "Battle Impact Lab/Hit Feedback Profile")]
    public sealed class HitFeedbackProfile : ScriptableObject
    {
        [Serializable] public struct SymbolArt { public string Symbol; public Sprite Sprite; }
        public Font Font;
        public SymbolArt[] Symbols = new SymbolArt[0];
        public Sprite SlashSprite;
        public Sprite InkSprite;
        public Color TextColor = new Color(.97f, .86f, .54f);
        public Color InkColor = new Color(.12f, .08f, .13f);
        [Min(.05f)] public float Lifetime = .48f;
        [Header("Slash and ink visibility (within Lifetime)")]
        [Tooltip("Keep slash and ink at full renderer opacity for this many seconds; then fade until Lifetime. Text keeps its existing fade.")]
        [Min(0)] public float EffectHoldSeconds;
        [Range(0, 1)] public float EffectOpacity = 1;
        [Min(.1f)] public float TextSize = .25f;
        public Vector2 TextOffset = new Vector2(0, .48f);
        public float SlashLength = 1.1f;
        public float SlashWidth = .035f;
        [Range(0, 8)] public int InkDotCount = 5;
        public float InkRadius = .065f;
        [Range(1, 64)] public int PoolCapacity = 16;
        [Range(16, 4096)] public int DedupCapacity = 256;

        public Sprite FindSymbol(string symbol)
        {
            if (Symbols != null)
                foreach (var entry in Symbols)
                    if (entry.Symbol == symbol && entry.Sprite != null) return entry.Sprite;
            return null;
        }
    }
}
