using UnityEngine;

namespace BattleImpactLab
{
    // A separate component/GO switch; no input capture and no gameplay writes.
    public sealed class NativeScreenFlashEffect : MonoBehaviour
    {
        public int GuiDepth = -1000;
        double start;
        float duration, peakAlpha, alpha;
        Color tint;
        bool flashing;

        public void Flash(double at, Color color, float opacity, float seconds)
        {
            if (!isActiveAndEnabled) return;
            start = at; duration = Mathf.Max(.01f, seconds);
            tint = color; peakAlpha = Mathf.Clamp01(opacity) * Mathf.Clamp01(color.a);
            alpha = peakAlpha; flashing = true;
        }
        public void Tick(double at)
        {
            if (!isActiveAndEnabled || !flashing) return;
            float progress = Mathf.Clamp01((float)(at - start) / duration);
            alpha = peakAlpha * (1 - progress);
            if (progress >= 1) Clear();
        }
        void OnGUI()
        {
            if (!flashing || alpha <= 0 || Event.current.type != EventType.Repaint) return;
            var oldColor = GUI.color; int oldDepth = GUI.depth;
            GUI.depth = GuiDepth;
            GUI.color = new Color(tint.r, tint.g, tint.b, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = oldColor; GUI.depth = oldDepth;
        }
        public void Clear() { flashing = false; alpha = 0; }
        void OnDisable() { Clear(); }
        void OnDestroy() { Clear(); }
    }
}
