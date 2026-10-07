using System;
using System.Collections.Generic;
using UnityEngine;

namespace BattleImpactLab
{
    // Contact owns no combat decisions. All animation time comes from the supplied lab clock.
    public sealed class HitFeedbackPresenter : MonoBehaviour, IHitFeedback
    {
        public HitFeedbackProfile Profile;
        public Font FontOverride;
        public Sprite SlashOverride;
        public Sprite InkOverride;
        public int SortingOrder = 30;
        public int ActiveCount { get { int n = 0; foreach (var v in pool) if (v.Active) n++; return n; } }
        public int RetainedContactCount { get { return seen.Count; } }
        public int AcceptedContactCount { get; private set; }
        public int DuplicateContactCount { get; private set; }

        struct Key : IEquatable<Key>
        {
            public string Execution, Target;
            public int SubHit;
            public bool Equals(Key other) { return Execution == other.Execution && Target == other.Target && SubHit == other.SubHit; }
            public override bool Equals(object obj) { return obj is Key && Equals((Key)obj); }
            public override int GetHashCode() { unchecked { return ((Execution.GetHashCode() * 397) ^ Target.GetHashCode()) * 397 ^ SubHit; } }
        }
        sealed class Visual
        {
            public GameObject Root;
            public TextMesh Text;
            public SpriteRenderer Symbol, Slash;
            public SpriteRenderer[] Dots;
            public double Started;
            public float Lifetime;
            public float EffectHold, EffectOpacity;
            public bool Active;
        }
        readonly List<Visual> pool = new List<Visual>();
        readonly HashSet<Key> seen = new HashSet<Key>();
        readonly Queue<Key> order = new Queue<Key>();
        Sprite square, dot;
        Texture2D squareTexture, dotTexture;
        Font fallbackFont;

        public void Contact(HitContact contact)
        {
            if (!isActiveAndEnabled || string.IsNullOrEmpty(contact.ExecutionId) || string.IsNullOrEmpty(contact.TargetRootId) || double.IsNaN(contact.At) || double.IsInfinity(contact.At)) return;
            var key = new Key { Execution = contact.ExecutionId, Target = contact.TargetRootId, SubHit = contact.SubHitIndex };
            if (!seen.Add(key)) { DuplicateContactCount++; return; }
            order.Enqueue(key);
            int historyCap = Profile ? Mathf.Clamp(Profile.DedupCapacity, 16, 4096) : 256;
            while (order.Count > historyCap) seen.Remove(order.Dequeue());
            AcceptedContactCount++;
            int cap = Profile ? Mathf.Clamp(Profile.PoolCapacity, 1, 64) : 16;
            // A changed cap takes effect on the next contact; never allocate above that cap.
            while (pool.Count > cap) { Destroy(pool[pool.Count - 1].Root); pool.RemoveAt(pool.Count - 1); }
            Visual v = null;
            foreach (var candidate in pool) if (!candidate.Active) { v = candidate; break; }
            if (v == null && pool.Count < cap) { v = CreateVisual(); pool.Add(v); }
            if (v == null) { v = pool[0]; foreach (var candidate in pool) if (candidate.Started < v.Started) v = candidate; }
            v.Active = true;
            v.Started = contact.At;
            v.Lifetime = Profile ? Mathf.Max(.05f, Profile.Lifetime) : .48f;
            v.EffectHold = Profile ? Mathf.Clamp(Profile.EffectHoldSeconds, 0, v.Lifetime) : 0;
            v.EffectOpacity = Profile ? Mathf.Clamp01(Profile.EffectOpacity) : 1;
            v.Root.SetActive(true);
            v.Root.transform.position = new Vector3(contact.Point.x, contact.Point.y, 0);
            v.Root.transform.localScale = Vector3.one;
            var symbol = string.IsNullOrEmpty(contact.Symbol) ? "덩" : contact.Symbol;
            var art = Profile ? Profile.FindSymbol(symbol) : null;
            v.Symbol.sprite = art;
            v.Symbol.gameObject.SetActive(art != null);
            v.Text.gameObject.SetActive(art == null);
            v.Text.text = symbol;
            var font = FontOverride ? FontOverride : Profile && Profile.Font ? Profile.Font : FallbackFont();
            v.Text.font = font;
            if (font) v.Text.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            v.Text.characterSize = Profile ? Mathf.Max(.1f, Profile.TextSize) : .25f;
            Vector2 offset = Profile ? Profile.TextOffset : new Vector2(0, .48f);
            v.Text.transform.localPosition = offset;
            v.Symbol.transform.localPosition = offset;
            v.Symbol.transform.localScale = Vector3.one * .8f;
            var direction = contact.Direction.sqrMagnitude > .0001f ? contact.Direction.normalized : Vector2.right;
            v.Slash.sprite = SlashOverride ? SlashOverride : Profile && Profile.SlashSprite ? Profile.SlashSprite : square;
            v.Slash.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 32f);
            v.Slash.transform.localScale = new Vector3(Profile ? Profile.SlashLength : 1.1f, Profile ? Profile.SlashWidth : .035f, 1);
            int dotCount = Profile ? Mathf.Clamp(Profile.InkDotCount, 0, 8) : 5;
            for (int i = 0; i < v.Dots.Length; i++)
            {
                v.Dots[i].gameObject.SetActive(i < dotCount);
                v.Dots[i].sprite = InkOverride ? InkOverride : Profile && Profile.InkSprite ? Profile.InkSprite : dot;
                float angle = (i * 137.5f + contact.SubHitIndex * 29f) * Mathf.Deg2Rad;
                float radius = .16f + .07f * (i % 3);
                v.Dots[i].transform.localPosition = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
                v.Dots[i].transform.localScale = Vector3.one * (Profile ? Mathf.Max(.01f, Profile.InkRadius) : .065f) * (i % 2 == 0 ? 1 : .65f);
            }
            Apply(v, 0);
        }

        public void Tick(double now)
        {
            if (double.IsNaN(now) || double.IsInfinity(now)) return;
            foreach (var v in pool)
            {
                if (!v.Active) continue;
                float t = Mathf.Clamp01((float)((now - v.Started) / v.Lifetime));
                if (t >= 1) { v.Active = false; v.Root.SetActive(false); }
                else Apply(v, t);
            }
        }
        void Apply(Visual v, float t)
        {
            float alpha = 1 - t * t;
            Color text = Profile ? Profile.TextColor : new Color(.97f, .86f, .54f);
            Color ink = Profile ? Profile.InkColor : new Color(.12f, .08f, .13f);
            Color slashColor = text;
            float effectAlpha = v.EffectOpacity * (v.EffectHold > 0
                ? EffectOpacityEnvelope.Evaluate(t * v.Lifetime, v.EffectHold, v.Lifetime - v.EffectHold) : alpha);
            text.a *= alpha; slashColor.a *= effectAlpha; ink.a *= effectAlpha;
            v.Text.color = text; v.Symbol.color = text; v.Slash.color = slashColor;
            foreach (var d in v.Dots) d.color = ink;
            v.Root.transform.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * .12f);
        }
        Visual CreateVisual()
        {
            EnsureSprites();
            var v = new Visual { Root = new GameObject("Pooled Rhythm Hit"), Dots = new SpriteRenderer[8] };
            v.Root.transform.SetParent(transform, false);
            var textObject = new GameObject("Rhythm Symbol"); textObject.transform.SetParent(v.Root.transform, false);
            v.Text = textObject.AddComponent<TextMesh>(); v.Text.anchor = TextAnchor.MiddleCenter; v.Text.alignment = TextAlignment.Center; v.Text.fontSize = 64;
            textObject.GetComponent<MeshRenderer>().sortingOrder = SortingOrder + 2;
            v.Symbol = CreateSprite(v.Root.transform, "Replaceable Symbol", SortingOrder + 2);
            v.Slash = CreateSprite(v.Root.transform, "Directional Slash", SortingOrder + 1);
            for (int i = 0; i < v.Dots.Length; i++) v.Dots[i] = CreateSprite(v.Root.transform, "Ink " + i, SortingOrder);
            return v;
        }
        static SpriteRenderer CreateSprite(Transform parent, string name, int sorting)
        {
            var obj = new GameObject(name); obj.transform.SetParent(parent, false);
            var renderer = obj.AddComponent<SpriteRenderer>(); renderer.sortingOrder = sorting; return renderer;
        }
        Font FallbackFont() { if (!fallbackFont) fallbackFont = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 64); return fallbackFont; }
        void EnsureSprites()
        {
            if (square) return;
            squareTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false); squareTexture.SetPixel(0, 0, Color.white); squareTexture.Apply();
            square = Sprite.Create(squareTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, 1);
            dotTexture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float a = Mathf.Clamp01(7.5f - Vector2.Distance(new Vector2(x, y), new Vector2(7.5f, 7.5f))); dotTexture.SetPixel(x, y, new Color(1, 1, 1, a)); }
            dotTexture.Apply(); dot = Sprite.Create(dotTexture, new Rect(0, 0, 16, 16), Vector2.one * .5f, 16);
        }
        void OnDisable() { foreach (var v in pool) { v.Active = false; if (v.Root) v.Root.SetActive(false); } seen.Clear(); order.Clear(); }
        void OnDestroy() { if (square) Destroy(square); if (dot) Destroy(dot); if (squareTexture) Destroy(squareTexture); if (dotTexture) Destroy(dotTexture); if (fallbackFont) Destroy(fallbackFont); }
    }
}
