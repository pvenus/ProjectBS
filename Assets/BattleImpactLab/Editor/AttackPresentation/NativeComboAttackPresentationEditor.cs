using UnityEditor;
using UnityEngine;

namespace BattleImpactLab.Editor
{
    [CustomEditor(typeof(NativeComboAttackPresentation))]
    public sealed class NativeComboAttackPresentationEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            EditorGUILayout.HelpBox("Command pose and movement: MoveOnCommandCommit ties the Step lunge to a real attack. HoldPoseUntilNextCommand keeps each sampled clip panel until the next actual syllable, with PoseGapHoldSeconds as the gap timeout (the Step/slot hold can be longer). MoveDistance/MoveSpeed stay per Step; MaxCommandMoveDistance and MaxCommandMotionTickSeconds limit added motion. RespectNativeMotion yields to native skill motion/knockback without taking ownership of walking or depth aim.", MessageType.Info);
            EditorGUILayout.HelpBox("Hit image visibility: ParticleScaleMultiplier scales each Step's image. ParticleOpacity multiplies its color alpha. With OverrideParticleTiming enabled, keep that opacity for ParticleHoldSeconds, then fade for ParticleFadeSeconds. Timing is captured per emitted image; it follows the battle clock.", MessageType.Info);
            EditorGUILayout.HelpBox("Attack pose slots: Dung/Gi/Deok/Kung/Deo/Reo map to steps 0/1/2/3/4/5..7. New image mode remains inactive until AttackPoseSpritesApproved is explicitly enabled after user approval. Missing images fall back to native body playback.", MessageType.Info);
            EditorGUILayout.HelpBox("Steps 0..7: 덩 / 기 / 덕 / 쿵 / 더 / 러 / 러 / 러. Basic movement remains native. Hit reactions require positive damage with the exact command receipt. Existing native stun naturally expires when this option is disabled.", MessageType.Info);
            if (GUILayout.Button("Assign generated Ink / ComicSfx impact sprites"))
            {
                var presentation = (NativeComboAttackPresentation)target;
                Undo.RecordObject(presentation, "Assign impact sprite sets");
                const string root = "Assets/BattleImpactLab/Art/ImpactSets/";
                var ink = AssetDatabase.LoadAssetAtPath<Sprite>(root + "Ink/ink-impact-v1.png");
                var inkSlash = AssetDatabase.LoadAssetAtPath<Sprite>(root + "Ink/ink-slash-v1.png");
                var comic = AssetDatabase.LoadAssetAtPath<Sprite>(root + "ComicSfx/comic-impact-v1.png");
                var comicSlash = AssetDatabase.LoadAssetAtPath<Sprite>(root + "ComicSfx/comic-slash-v1.png");
                if (ink != null && inkSlash != null) presentation.InkImpactSprites = new[] { ink, inkSlash };
                if (comic != null && comicSlash != null) presentation.ComicImpactSprites = new[] { comic, comicSlash };
                EditorUtility.SetDirty(presentation);
                if (ink == null || inkSlash == null || comic == null || comicSlash == null) Debug.LogWarning("Some impact set sprites are not imported yet. Their owning integration task must import them as Sprites; incomplete set assignments were preserved.", presentation);
            }
        }
    }
}
