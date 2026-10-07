using System.Collections.Generic;
using UnityEngine;

namespace BattleImpactLab
{
    // Attack visual only. Native renderer.enabled is never written: native proxy
    // owners use it to capture their own visibility baseline in LateUpdate.
    internal sealed class NativeSpritePoseLease
    {
        readonly List<SpriteRenderer> originals = new List<SpriteRenderer>();
        readonly List<SpriteRenderer> proxies = new List<SpriteRenderer>();
        readonly List<bool> forceOffBefore = new List<bool>();
        GameObject root;
        Transform source;
        bool hidden, spriteMode;
        Vector3 anchor;
        Vector2 offset;
        public bool Active => root != null && hidden;
        public bool SourceActive => source != null && source.gameObject.activeInHierarchy;
        public static SpriteRenderer FindVisibleBody(Transform visualRoot)
        {
            if (visualRoot == null || !visualRoot.gameObject.activeInHierarchy) return null;
            foreach (var renderer in visualRoot.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.enabled && !renderer.forceRenderingOff && renderer.sprite != null && renderer.color.a > 0)
                    return renderer;
            return null;
        }
        public bool Begin(Transform visualRoot, AnimationClip clip, float normalized)
        {
            Clear();
            if (clip == null || FindVisibleBody(visualRoot) == null) return false;
            source = visualRoot;
            try
            {
                root = Copy(visualRoot, null);
                root.name = "ImpactLab sampled attack pose";
                root.transform.SetParent(source.parent, false);
                clip.SampleAnimation(root, clip.length * Mathf.Clamp01(normalized));
                // Root binding is canonical even when a native presentation proxy draws it.
                var sampledBody = root.GetComponent<SpriteRenderer>();
                if (sampledBody != null && sampledBody.sprite != null)
                    foreach (var proxy in proxies) proxy.enabled = proxy == sampledBody;
                FollowTransform();
                if (!HasVisibleProxy()) { Clear(); return false; }
                HideOriginals();
                return true;
            }
            catch (System.Exception exception)
            {
                Clear(); Debug.LogWarning("Attack pose sample failed; native visibility preserved. " + exception.Message);
                return false;
            }
        }
        public bool BeginSprite(Transform visualRoot, NativeAttackPoseSpriteSlot slot, Vector2 direction)
        {
            Clear();
            var body = FindVisibleBody(visualRoot);
            if (body == null || slot == null || !slot.Ready || slot.Sprite.bounds.size.y <= .0001f) return false;
            source = visualRoot; spriteMode = true;
            anchor = source.InverseTransformPoint(body.bounds.center); offset = slot.Offset;
            root = new GameObject("ImpactLab approved attack pose Sprite"); root.layer = body.gameObject.layer;
            var proxy = root.AddComponent<SpriteRenderer>(); proxy.sprite = slot.Sprite;
            proxy.color = Color.white; // Fresh sprite material: no copied hit/dissolve state.
            proxy.flipX = slot.Mirror == NativeAttackPoseMirror.NativeFacing ? body.flipX :
                slot.Mirror == NativeAttackPoseMirror.AttackDirection && (Mathf.Abs(direction.x) > .001f ? direction.x < 0 : body.flipX);
            proxy.sortingLayerID = body.sortingLayerID; proxy.sortingOrder = body.sortingOrder + 1;
            root.transform.localScale = Vector3.one * (slot.WorldHeight / slot.Sprite.bounds.size.y);
            proxies.Add(proxy);
            foreach (var renderer in visualRoot.GetComponentsInChildren<SpriteRenderer>(true)) Capture(renderer);
            FollowTransform();
            if (!HasVisibleProxy()) { Clear(); return false; }
            HideOriginals();
            return true;
        }
        void Capture(SpriteRenderer renderer)
        {
            originals.Add(renderer); forceOffBefore.Add(renderer.forceRenderingOff);
        }
        GameObject Copy(Transform node, Transform parent)
        {
            var clone = new GameObject(node.name); clone.layer = node.gameObject.layer;
            clone.transform.SetParent(parent, false);
            clone.transform.localPosition = node.localPosition; clone.transform.localRotation = node.localRotation;
            clone.transform.localScale = node.localScale;
            var sprite = node.GetComponent<SpriteRenderer>();
            if (sprite != null)
            {
                var proxy = clone.AddComponent<SpriteRenderer>();
                proxy.sprite = sprite.sprite; proxy.color = sprite.color; proxy.sharedMaterial = sprite.sharedMaterial;
                proxy.drawMode = sprite.drawMode; proxy.size = sprite.size; proxy.maskInteraction = sprite.maskInteraction;
                var properties = new MaterialPropertyBlock(); sprite.GetPropertyBlock(properties); proxy.SetPropertyBlock(properties);
                proxy.flipX = sprite.flipX; proxy.flipY = sprite.flipY;
                proxy.sortingLayerID = sprite.sortingLayerID; proxy.sortingOrder = sprite.sortingOrder + 1;
                proxy.enabled = sprite.enabled; proxy.forceRenderingOff = sprite.forceRenderingOff;
                Capture(sprite); proxies.Add(proxy);
            }
            foreach (Transform child in node) Copy(child, clone.transform);
            clone.SetActive(node.gameObject.activeSelf);
            return clone;
        }
        bool HasVisibleProxy()
        {
            foreach (var proxy in proxies)
                if (proxy != null && proxy.enabled && !proxy.forceRenderingOff && proxy.gameObject.activeInHierarchy &&
                    proxy.sprite != null && proxy.color.a > 0 && proxy.transform.lossyScale.sqrMagnitude > .0001f) return true;
            return false;
        }
        void HideOriginals()
        {
            hidden = true;
            foreach (var renderer in originals) if (renderer != null) renderer.forceRenderingOff = true;
        }
        void FollowTransform()
        {
            if (root == null || source == null) return;
            if (spriteMode) root.transform.position = source.TransformPoint(anchor) + (Vector3)offset;
            else
            {
                root.transform.localPosition = source.localPosition; root.transform.localRotation = source.localRotation;
                root.transform.localScale = source.localScale;
            }
        }
        public void Follow()
        {
            if (!SourceActive) { Clear(); return; }
            FollowTransform();
            if (!hidden) return;
            foreach (var renderer in originals) if (renderer != null) renderer.forceRenderingOff = true;
            var body = originals.Find(x => x != null && x.enabled);
            if (body != null) foreach (var proxy in proxies)
                if (proxy != null) { proxy.sortingLayerID = body.sortingLayerID; proxy.sortingOrder = body.sortingOrder + 1; }
        }
        public void Clear()
        {
            if (hidden) for (int i = 0; i < originals.Count; i++)
                if (originals[i] != null) originals[i].forceRenderingOff = forceOffBefore[i];
            originals.Clear(); proxies.Clear(); forceOffBefore.Clear(); source = null; hidden = false; spriteMode = false;
            if (root != null) { root.SetActive(false); Object.Destroy(root); }
            root = null;
        }
    }
}
