#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AllKillVisionSetup
{
    public const string TestScenePath = "Assets/Scenes/WeaponTestScene.unity";
    public static void ConfigurePrefab()
    {
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/EnemyVision.mat");
        if (material == null)
        {
            var shader = Shader.Find("AllKill/EnemyVision");
            if (shader == null) throw new System.InvalidOperationException("EnemyVision shader is not compiled.");
            material = new Material(shader) { name = "EnemyVision" };
            AssetDatabase.CreateAsset(material, "Assets/Materials/EnemyVision.mat");
        }
        var prefab = PrefabUtility.LoadPrefabContents(AllKillEnemySetup.PrefabPath);
        try
        {
            var display = prefab.GetComponent<EnemyVisionDisplay>();
            if (display == null) display = prefab.AddComponent<EnemyVisionDisplay>();
            display.material = material;
            PrefabUtility.SaveAsPrefabAsset(prefab, AllKillEnemySetup.PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }
    [MenuItem("AllKill/Apply Vision And Archive Test Targets")]
    public static void Apply()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play Mode before migration.");
        var main = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (main.path != "Assets/Scenes/SampleScene.unity") throw new System.InvalidOperationException("Open SampleScene before migration.");
        ConfigurePrefab();
        // Archive once; never overwrite an existing test scene.
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TestScenePath) == null)
        {
            var surface = Object.FindAnyObjectByType<Unity.AI.Navigation.NavMeshSurface>();
            var data = surface != null ? surface.navMeshData : null;
            try
            {
                if (surface != null) surface.navMeshData = null;
                if (!EditorSceneManager.SaveScene(main, TestScenePath, true)) throw new System.InvalidOperationException("Test scene archive failed.");
            }
            finally { if (surface != null) surface.navMeshData = data; }
            var test = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (var root in test.GetRootGameObjects())
                    if (root.name == AllKillEnemySetup.RootName) Object.DestroyImmediate(root);
                foreach (var root in test.GetRootGameObjects())
                    foreach (var nav in root.GetComponentsInChildren<Unity.AI.Navigation.NavMeshSurface>(true)) Object.DestroyImmediate(nav);
                EditorSceneManager.SaveScene(test);
            }
            finally { EditorSceneManager.CloseScene(test, true); UnityEngine.SceneManagement.SceneManager.SetActiveScene(main); }
        }
        foreach (var root in main.GetRootGameObjects())
        foreach (var target in root.GetComponentsInChildren<TargetHealth>(true))
        {
            if (target.name != "TestTarget" || target.GetComponentInParent<PlayerMovement>() != null ||
                target.GetComponentInParent<EnemyAI>() != null) continue;
            Undo.DestroyObjectImmediate(target.gameObject);
        }
        foreach (var root in main.GetRootGameObjects())
            if (root.name == "Stage01_TestTargets" && root.transform.childCount == 0) Undo.DestroyObjectImmediate(root);
        var stats = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/Data/BasicEnemyStats.asset");
        EditorUtility.SetDirty(stats);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(main);
        EditorSceneManager.SaveScene(main);
    }
}
#endif