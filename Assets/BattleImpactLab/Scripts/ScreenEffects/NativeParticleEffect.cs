using System.Collections.Generic;
using UnityEngine;

namespace BattleImpactLab
{
    public sealed class NativeParticleEffect : MonoBehaviour
    {
        sealed class Image
        {
            public GameObject Root;
            public SpriteRenderer Renderer;
            public double Start;
            public float Lifetime;
            public Color Color;
            public Vector3 Origin;
            public Vector2 Direction;
        }
        readonly List<Image> images = new List<Image>();
        Sprite slash, ink;
        Texture2D slashTexture, inkTexture;

        public void Emit(Vector3 point, Vector2 direction, double now, NativeParticleKind kind, Sprite custom, float scale, Color color, float lifetime)
        {
            if (!isActiveAndEnabled) return;
            if (images.Count >= 24) Remove(0);
            var go = new GameObject("Committed attack image");
            go.transform.SetParent(transform, false);
            go.transform.position = point;
            go.transform.localScale = Vector3.one * Mathf.Max(.01f, scale);
            go.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = custom != null ? custom : GetFallback(kind);
            renderer.color = color;
            renderer.sortingOrder = 12000;
            images.Add(new Image { Root = go, Renderer = renderer, Start = now, Lifetime = Mathf.Max(.01f, lifetime), Color = color, Origin = point, Direction = direction.normalized });
        }
        public void Tick(double now)
        {
            if (!isActiveAndEnabled) return;
            for (int i = images.Count - 1; i >= 0; i--)
            {
                var image = images[i];
                float age = (float)(now - image.Start);
                if (image.Root == null || age >= image.Lifetime) { Remove(i); continue; }
                float t = Mathf.Clamp01(age / image.Lifetime);
                var color = image.Color;
                color.a *= 1 - t;
                image.Renderer.color = color;
                image.Root.transform.position = image.Origin + (Vector3)(image.Direction * .2f * t);
            }
        }
        Sprite GetFallback(NativeParticleKind kind)
        {
            if (kind == NativeParticleKind.Slash && slash != null) return slash;
            if (kind == NativeParticleKind.Ink && ink != null) return ink;
            var texture = new Texture2D(64, 32, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[64 * 32];
            for (int y = 0; y < 32; y++) for (int x = 0; x < 64; x++)
            {
                float dx = (x - 31.5f) / 31.5f, dy = (y - 15.5f) / 15.5f;
                float shape = kind == NativeParticleKind.Slash ? Mathf.Abs(dy) / .12f + dx * dx : dx * dx * 2 + dy * dy;
                pixels[y * 64 + x] = new Color(1, 1, 1, Mathf.Clamp01((1 - shape) * 5));
            }
            texture.SetPixels(pixels); texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 64, 32), new Vector2(.5f, .5f), 64);
            if (kind == NativeParticleKind.Slash) { slash = sprite; slashTexture = texture; } else { ink = sprite; inkTexture = texture; }
            return sprite;
        }
        void Remove(int index)
        {
            if (images[index].Root != null) { images[index].Root.SetActive(false); Destroy(images[index].Root); }
            images.RemoveAt(index);
        }
        public void Clear() { for (int i = images.Count - 1; i >= 0; i--) Remove(i); }
        void OnDisable() { Clear(); }
        void OnDestroy()
        {
            Clear();
            if (slash != null) Destroy(slash);
            if (ink != null) Destroy(ink);
            if (slashTexture != null) Destroy(slashTexture);
            if (inkTexture != null) Destroy(inkTexture);
        }
    }
}
