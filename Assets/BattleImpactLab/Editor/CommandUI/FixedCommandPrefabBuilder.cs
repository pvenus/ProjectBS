using UnityEditor;
using UnityEngine;

namespace BattleImpactLab.Editor
{
    public static class FixedCommandPrefabBuilder
    {
        [MenuItem("Tools/Battle Impact Lab/Create Fixed Command UI Prefab")]
        public static void Create()
        {
            const string folder = "Assets/BattleImpactLab/Prefabs/CommandUI";
            const string path = folder + "/FixedCommandUI.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null)
            {
                Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                return;
            }
            if (!AssetDatabase.IsValidFolder("Assets/BattleImpactLab/Prefabs"))
                throw new System.InvalidOperationException("Coordinator must create the shared Prefabs parent folder first.");
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/BattleImpactLab/Prefabs", "CommandUI");
            var root = new GameObject("FixedCommandUI");
            try
            {
                root.AddComponent<FixedCommandView>();
                Selection.activeObject = PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
