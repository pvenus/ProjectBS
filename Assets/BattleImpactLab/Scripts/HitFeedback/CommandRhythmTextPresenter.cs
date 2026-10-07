using System.Collections.Generic;
using UnityEngine;

namespace BattleImpactLab
{
    // Prototype-only cast feedback: this is NOT a damage/contact receipt.
    // Call only after the adapter's native command fire path actually succeeded.
    public sealed class CommandRhythmTextPresenter : MonoBehaviour
    {
        [System.Serializable] public struct SyllableGlyph { public string Symbol; public Sprite Sprite; }
        public Font FontOverride;
        public Camera WorldCamera;
        public Color TextColor = new Color(1f, .9f, .5f, 1f);
        public Color OutlineColor = new Color(.04f, .02f, .06f, 1f);
        [Min(.05f)] public float Lifetime = .65f;
        [Range(24, 96)] public int FontSize = 48;
        public Vector2 ScreenOffset = new Vector2(0, -90);
        [Min(0)] public float SyllableSpacing = 48;
        [Header("Rhythm glyph particles")]
        public bool UseGlyphSprites;
        [Tooltip("Enable only after the user approves this glyph image set. Pose approval is a separate decision.")]
        public bool GlyphSpritesApproved;
        public SyllableGlyph[] Glyphs = new[] {
            new SyllableGlyph { Symbol="덩" }, new SyllableGlyph { Symbol="기" }, new SyllableGlyph { Symbol="덕" },
            new SyllableGlyph { Symbol="쿵" }, new SyllableGlyph { Symbol="더" }, new SyllableGlyph { Symbol="러" } };
        [Min(16)] public float GlyphHeight = 96;
        [Min(0)] public float HoldSeconds;
        [Min(0)] public float RiseDistance = 30;
        [Range(0, 1)] public float PopScale;
        public int ShownCount { get; private set; }
        public int DuplicateCount { get; private set; }
        const int Capacity = 12, HistoryCapacity = 256;
        sealed class Label
        {
            public string Symbol;
            public Vector3 WorldPoint;
            public double At;
            public float Duration;
            public float HorizontalOffset;
            public float Hold;
            public Sprite Glyph;
            public bool Active;
        }
        readonly Label[] labels = new Label[Capacity];
        readonly HashSet<string> receipts = new HashSet<string>();
        readonly Queue<string> receiptOrder = new Queue<string>();
        double now;
        Font fallbackFont;
        GUIStyle style;

        public void ShowCommitted(string executionReceipt, string symbol, Vector3 casterWorldPoint, double at,
            int phraseIndex = 0, int phraseLength = 1)
        {
            if (!isActiveAndEnabled || string.IsNullOrEmpty(executionReceipt) || string.IsNullOrEmpty(symbol) ||
                double.IsNaN(at) || double.IsInfinity(at)) return;
            if (!receipts.Add(executionReceipt)) { DuplicateCount++; return; }
            receiptOrder.Enqueue(executionReceipt);
            while (receiptOrder.Count > HistoryCapacity) receipts.Remove(receiptOrder.Dequeue());
            Label label = null;
            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == null) labels[i] = new Label();
                if (!labels[i].Active) { label = labels[i]; break; }
            }
            if (label == null)
            {
                label = labels[0];
                foreach (var candidate in labels) if (candidate.At < label.At) label = candidate;
            }
            label.Symbol = symbol;
            label.WorldPoint = casterWorldPoint;
            label.At = at;
            label.Duration = Mathf.Max(.05f, Lifetime);
            label.Hold = Mathf.Clamp(HoldSeconds, 0, label.Duration);
            label.Glyph = null;
            if (UseGlyphSprites && GlyphSpritesApproved && Glyphs != null)
                foreach (var glyph in Glyphs) if (glyph.Symbol == symbol && glyph.Sprite != null) { label.Glyph = glyph.Sprite; break; }
            label.HorizontalOffset = (phraseIndex - (Mathf.Max(1,phraseLength)-1)*.5f) * SyllableSpacing;
            label.Active = true;
            now = at;
            ShownCount++;
        }

        public void Tick(double simulationNow)
        {
            if (double.IsNaN(simulationNow) || double.IsInfinity(simulationNow)) return;
            now = simulationNow;
            foreach (var label in labels)
                if (label != null && label.Active && now - label.At >= label.Duration) label.Active = false;
        }

        void OnGUI()
        {
            if (!isActiveAndEnabled || Event.current.type != EventType.Repaint) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, clipping = TextClipping.Overflow
            };
            if (!FontOverride && !fallbackFont)
                fallbackFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 64);
            style.font = FontOverride ? FontOverride : fallbackFont;
            float scale = Mathf.Clamp(Screen.height / 900f, .75f, 1.5f);
            style.fontSize = Mathf.RoundToInt(FontSize * scale);
            var camera = WorldCamera ? WorldCamera : Camera.main;
            var oldMatrix = GUI.matrix;
            var oldColor = GUI.color;
            int oldDepth = GUI.depth;
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
            GUI.depth = -1000;
            foreach (var label in labels)
            {
                if (label == null || !label.Active) continue;
                float t = Mathf.Clamp01((float)((now - label.At) / label.Duration));
                Vector3 screen = camera ? camera.WorldToScreenPoint(label.WorldPoint) : new Vector3(Screen.width * .5f, Screen.height * .5f, 1);
                if (screen.z <= 0) continue;
                float width = Mathf.Max(240f, style.CalcSize(new GUIContent(label.Symbol)).x + 32f);
                var rect = new Rect(screen.x - width * .5f + (ScreenOffset.x + label.HorizontalOffset) * scale,
                    Screen.height - screen.y + ScreenOffset.y * scale - t * RiseDistance * scale, width, 80f * scale);
                float alpha = label.Hold > 0 ? EffectOpacityEnvelope.Evaluate(now-label.At, label.Hold, label.Duration-label.Hold) : 1-t*t;
                float pop = 1 + PopScale * Mathf.Max(0, 1-t*6);
                rect = new Rect(rect.center.x-rect.width*pop*.5f,rect.center.y-rect.height*pop*.5f,rect.width*pop,rect.height*pop);
                if (label.Glyph != null && UseGlyphSprites && GlyphSpritesApproved)
                {
                    var spriteRect = label.Glyph.textureRect;
                    float height = Mathf.Max(16, GlyphHeight) * scale * pop;
                    float glyphWidth = height * spriteRect.width / Mathf.Max(1, spriteRect.height);
                    var glyphRect = new Rect(rect.center.x-glyphWidth*.5f,rect.center.y-height*.5f,glyphWidth,height);
                    var texture = label.Glyph.texture;
                    GUI.color = new Color(1,1,1,alpha);
                    GUI.DrawTextureWithTexCoords(glyphRect,texture,new Rect(spriteRect.x/texture.width,spriteRect.y/texture.height,spriteRect.width/texture.width,spriteRect.height/texture.height),true);
                    GUI.color = Color.white;
                    continue;
                }
                var outline = OutlineColor; outline.a *= alpha;
                style.normal.textColor = outline;
                for (int x = -2; x <= 2; x += 2)
                    for (int y = -2; y <= 2; y += 2)
                        if (x != 0 || y != 0) GUI.Label(new Rect(rect.x + x, rect.y + y, rect.width, rect.height), label.Symbol, style);
                var color = TextColor; color.a *= alpha;
                style.normal.textColor = color;
                GUI.Label(rect, label.Symbol, style);
            }
            GUI.matrix = oldMatrix;
            GUI.color = oldColor;
            GUI.depth = oldDepth;
        }
        void OnDisable()
        {
            foreach (var label in labels) if (label != null) label.Active = false;
            receipts.Clear(); receiptOrder.Clear();
        }
        void OnDestroy() { if (fallbackFont) Destroy(fallbackFont); }
    }
}
