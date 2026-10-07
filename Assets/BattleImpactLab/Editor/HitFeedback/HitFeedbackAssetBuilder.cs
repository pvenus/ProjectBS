#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace BattleImpactLab.Editor
{
    public static class HitFeedbackAssetBuilder
    {
        const string Root = "Assets/BattleImpactLab/";
        public const string ProfilePath = Root + "Data/visual/RhythmTextPilot.asset";
        public const string PrefabPath = Root + "Prefabs/HitFeedback/RhythmTextPilot.prefab";

        [MenuItem("Tools/Battle Impact Lab/Create Missing Hit Feedback Assets")]
        public static void CreateMissingAssets()
        {
            EnsureFolder(Root + "Data/visual");
            EnsureFolder(Root + "Prefabs/HitFeedback");
            var profile = AssetDatabase.LoadAssetAtPath<HitFeedbackProfile>(ProfilePath);
            if (!profile)
            {
                profile = ScriptableObject.CreateInstance<HitFeedbackProfile>();
                profile.Symbols = new[] {
                    new HitFeedbackProfile.SymbolArt { Symbol = "덩" },
                    new HitFeedbackProfile.SymbolArt { Symbol = "기덕" },
                    new HitFeedbackProfile.SymbolArt { Symbol = "쿵" },
                    new HitFeedbackProfile.SymbolArt { Symbol = "더러러러" }
                };
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath))
            {
                var root = new GameObject("RhythmTextPilot");
                root.AddComponent<HitFeedbackPresenter>().Profile = profile;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            Selection.activeObject = profile;
        }
        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, path.Substring(split + 1));
        }
    }
}
#endif
