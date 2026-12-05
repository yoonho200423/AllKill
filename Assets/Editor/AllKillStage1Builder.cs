#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AllKillStage1Builder
{
    const string RootName = "Stage01_Prototype";

    const string MaterialFolder = "Assets/Materials";

    [MenuItem("AllKill/Build Stage 1 Prototype")]
    public static void Build() => Build(true);

    // Explicit automation entry; the menu retains its replacement confirmation.
    public static void Build(bool askBeforeReplacing)
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play Mode before building.");
        var old = GameObject.Find(RootName);
        if (old != null && askBeforeReplacing && !EditorUtility.DisplayDialog("Stage 1", "Rebuild Stage01_Prototype?", "Rebuild", "Cancel")) return;
        // Materials are shared assets; resolve them before touching the scene so a failure aborts cleanly.
        var ground = Mat("Ground", new Color(.24f,.27f,.29f));
        var wall = Mat("Walls", new Color(.43f,.46f,.48f));
        var cover = Mat("Cover", new Color(.33f,.39f,.42f));
        var container = Mat("Containers", new Color(.18f,.35f,.42f));
        var accent = Mat("Markers", new Color(.18f,.7f,.45f));
        var enemy = Mat("EnemyMarkers", new Color(.85f,.25f,.18f));
        if (ground == null || wall == null || cover == null || container == null || accent == null || enemy == null) return;
        if (old != null)
        {

            AllKillEnemySetup.PreserveEnemies(old.transform);
            Undo.DestroyObjectImmediate(old);
        }
        var root = new GameObject(RootName).transform;
        Cube("Floor",new Vector3(0,-.5f,0),new Vector3(70,1,100),ground,root);
        Cube("WestBoundary",new Vector3(-35,2,0),new Vector3(1,4,100),wall,root);
        Cube("EastBoundary",new Vector3(35,2,0),new Vector3(1,4,100),wall,root);
        Cube("NorthBoundary",new Vector3(0,2,50),new Vector3(70,4,1),wall,root);
        Cube("SouthBoundary",new Vector3(0,2,-50),new Vector3(70,4,1),wall,root);
        // Stage flow: south spawn -> north objective. Avoid blocking the central route.
        Cube("SpawnPlatform",new Vector3(0,.12f,-42),new Vector3(12,.24f,9),accent,root);
        Marker("PlayerSpawn",new Vector3(0,1,-42),root);
        // Encounter 1: low barriers and side cover.
        for (int i=0;i<4;i++)
        {
            float x = (i-1.5f)*12;
            Cube("LowCover_A_"+i,new Vector3(x,.8f,-23+(i%2)*7),new Vector3(5,1.6f,1.8f),cover,root);
        }
        Marker("EnemySpawn_A1",new Vector3(-13,1,-12),root,enemy);
        Marker("EnemySpawn_A2",new Vector3(14,1,-10),root,enemy);
        // Central container arena; lanes on both sides and through the center.
        Cube("Container_W1",new Vector3(-19,2,3),new Vector3(7,4,15),container,root);
        Cube("Container_E1",new Vector3(19,2,4),new Vector3(7,4,15),container,root);
        Cube("Container_C1",new Vector3(-6,2,9),new Vector3(7,4,9),container,root);
        Cube("Container_C2",new Vector3(8,2,-1),new Vector3(7,4,9),container,root);
        Marker("EnemySpawn_B1",new Vector3(-24,1,15),root,enemy);
        Marker("EnemySpawn_B2",new Vector3(24,1,15),root,enemy);
        Marker("EnemySpawn_B3",new Vector3(2,1,17),root,enemy);
        // Final open arena and objective.
        Cube("FinalCover_W",new Vector3(-17,1,31),new Vector3(9,2,3),cover,root);
        Cube("FinalCover_E",new Vector3(17,1,31),new Vector3(9,2,3),cover,root);
        Cube("FinalCover_C",new Vector3(0,.8f,27),new Vector3(6,1.6f,2),cover,root);
        Marker("EnemySpawn_C1",new Vector3(-14,1,39),root,enemy);
        Marker("EnemySpawn_C2",new Vector3(14,1,39),root,enemy);
        Cube("ExitZone_Visual",new Vector3(0,.08f,44),new Vector3(10,.16f,6),accent,root);
        if (Object.FindAnyObjectByType<StageGoalTrigger>() == null)
            Marker("StageExit",new Vector3(0,1,44),root);
        // A second directional light becomes a URP additional light (extra cost, overexposure); reuse the scene's.
        if (!SceneHasDirectionalLight(root.gameObject))
        {
            var lightObj = new GameObject("StageDirectionalLight");
            lightObj.transform.SetParent(root); lightObj.transform.rotation = Quaternion.Euler(50,-30,0);
            var light = lightObj.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = 1.2f;
        }
        if (GameObject.Find(AllKillEnemySetup.RootName) != null)
        {
            AllKillEnemySetup.RebuildNavigation(root.gameObject);
            AllKillEnemySetup.EnsurePlacedEnemies(root.gameObject);
            AllKillStageProgressionSetup.Configure(root.gameObject);
        }
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Build Stage 1 Prototype");
        Selection.activeGameObject = root.gameObject;
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("AllKill Stage 1 prototype generated. Save the scene (Ctrl+S). Spawn markers are placeholders, not gameplay logic.");
    }

    static bool SceneHasDirectionalLight(GameObject exclude)
    {
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go == exclude) continue;
            foreach (var l in go.GetComponentsInChildren<Light>(true))
                if (l.type == LightType.Directional) return true;
        }
        return false;
    }

    // Loads Assets/Materials/Stage01_<name>.mat or creates it once (URP Lit only; no Standard fallback).
    static Material Mat(string name, Color color)
    {
        var path = $"{MaterialFolder}/Stage01_{name}.mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("AllKill Stage 1: 'Universal Render Pipeline/Lit' shader not found. Build aborted.");
            return null;
        }
        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets", "Materials");
        var m = new Material(shader) { name = "Stage01_" + name, color = color };
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static GameObject Cube(string name, Vector3 pos, Vector3 size, Material material, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name=name; go.transform.SetParent(parent); go.transform.position=pos; go.transform.localScale=size;
        go.GetComponent<Renderer>().sharedMaterial=material;
        // Level geometry never moves: allow static batching, baked GI and occlusion culling.
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.ContributeGI |
            StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.ReflectionProbeStatic);
        return go;
    }

    static void Marker(string name, Vector3 pos, Transform parent, Material material = null)
    {
        var go = new GameObject(name); go.transform.SetParent(parent); go.transform.position=pos;
        if (material != null)
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name="EditorMarker_VisualOnly"; marker.transform.SetParent(go.transform);
            marker.transform.localPosition=Vector3.zero; marker.transform.localScale=Vector3.one;
            marker.GetComponent<Renderer>().sharedMaterial=material; marker.GetComponent<Renderer>().enabled=false; go.AddComponent<SpawnMarkerGizmo>();
            Object.DestroyImmediate(marker.GetComponent<Collider>());
        }
    }
}
#endif
