#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AllKillEnemySetup
{
    public const string RootName = "Stage01_Enemies";
    public const string PrefabPath = "Assets/Prefabs/BasicRangedEnemy.prefab";
    private const string NavPath = "Assets/Data/Stage01_NavMesh.asset";

    [MenuItem("AllKill/Setup Stage 1 Basic Enemies")]
    public static void Setup()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play Mode before setup.");
        var stage = GameObject.Find("Stage01_Prototype");
        if (stage == null) throw new System.InvalidOperationException("Stage01_Prototype is missing.");
        var stats = AssetDatabase.LoadAssetAtPath<EnemyStats>("Assets/Data/BasicEnemyStats.asset");
        if (stats == null)
        {
            stats = ScriptableObject.CreateInstance<EnemyStats>();
            AssetDatabase.CreateAsset(stats, "Assets/Data/BasicEnemyStats.asset");
        }
        var material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/BasicEnemy.mat");
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.8f, .45f, .12f) };
            AssetDatabase.CreateAsset(material, "Assets/Materials/BasicEnemy.mat");
        }
        var tracerMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/EnemyTracer.mat");
        if (tracerMaterial == null)
        {
            tracerMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = Color.red };
            AssetDatabase.CreateAsset(tracerMaterial, "Assets/Materials/EnemyTracer.mat");
        }
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            var root = new GameObject("BasicRangedEnemy");
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Body"; body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.up;
            body.transform.localScale = new Vector3(.8f, 1, .8f);
            body.GetComponent<Renderer>().sharedMaterial = material;
            var muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root.transform, false); muzzle.localPosition = new Vector3(0, 1.3f, .5f);
            var health = root.AddComponent<EnemyHealth>(); health.stats = stats; health.bodyRenderer = body.GetComponent<Renderer>();
            var agent = root.AddComponent<NavMeshAgent>();
            agent.enabled = false; // AI binds safely after sampling the NavMesh.
            agent.radius = .4f; agent.height = 2; agent.speed = stats.moveSpeed;
            agent.acceleration = 12; agent.angularSpeed = 360; agent.baseOffset = 0; agent.stoppingDistance = .25f;
            var ai = root.AddComponent<EnemyAI>(); ai.muzzle = muzzle;
            var line = root.AddComponent<LineRenderer>(); line.positionCount = 2;
            line.useWorldSpace = true; line.startWidth = line.endWidth = .035f;
            line.sharedMaterial = tracerMaterial; line.enabled = false; ai.tracer = line;
            prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
        }
        AllKillVisionSetup.ConfigurePrefab();
        var playerPrefab = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");
        try
        {
            if (playerPrefab.GetComponent<PlayerHealth>() == null)
            {
                playerPrefab.AddComponent<PlayerHealth>();
                PrefabUtility.SaveAsPrefabAsset(playerPrefab, "Assets/Prefabs/Player.prefab");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(playerPrefab); }
        var player = Object.FindAnyObjectByType<PlayerMovement>();
        if (player == null) throw new System.InvalidOperationException("Player missing.");
        var playerHealth = player.GetComponent<PlayerHealth>();
        if (playerHealth == null) playerHealth = Undo.AddComponent<PlayerHealth>(player.gameObject);
        RebuildNavigation(stage);
        EnsurePlacedEnemies(stage);
        AllKillStageProgressionSetup.Configure(stage);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(stage.scene);
        EditorSceneManager.SaveScene(stage.scene);
    }

    public static void EnsurePlacedEnemies(GameObject stage)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var playerHealth = Object.FindAnyObjectByType<PlayerHealth>();
        if (prefab == null || playerHealth == null) throw new System.InvalidOperationException("Enemy prefab/player health missing.");
        var enemyRoot = GameObject.Find(RootName);
        if (enemyRoot == null) enemyRoot = new GameObject(RootName);
        foreach (var markerName in new[] { "EnemySpawn_A1", "EnemySpawn_A2", "EnemySpawn_B1", "EnemySpawn_B2", "EnemySpawn_B3", "EnemySpawn_C1", "EnemySpawn_C2" })
        {
            var marker = stage.transform.Find(markerName);
            if (marker == null) continue;
            var name = "Enemy_" + markerName.Substring("EnemySpawn_".Length);
            var existing = enemyRoot.transform.Find(name);
            if (existing != null) continue; // Setup is idempotent; preserve customized enemies.
            if (!NavMesh.SamplePosition(marker.position, out var hit, 3, NavMesh.AllAreas))
                throw new System.InvalidOperationException("No walkable spawn near " + markerName);
            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            enemy.name = name; enemy.transform.SetParent(enemyRoot.transform);
            enemy.transform.position = hit.position;
            enemy.GetComponent<EnemyAI>().player = playerHealth;
            PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.GetComponent<EnemyAI>());
        }
    }

    public static void PreserveEnemies(Transform stage)
    {
        foreach (var enemy in stage.GetComponentsInChildren<EnemyAI>(true))
        {
            var root = GameObject.Find(RootName) ?? new GameObject(RootName);
            Undo.SetTransformParent(enemy.transform, root.transform, "Preserve Stage Enemy");
        }
    }

    public static void RebuildNavigation(GameObject stage)
    {
        var surface = stage.GetComponent<NavMeshSurface>();
        if (surface == null) surface = stage.AddComponent<NavMeshSurface>();
        surface.collectObjects = CollectObjects.Children;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = Physics.DefaultRaycastLayers;
        surface.overrideVoxelSize = true; surface.voxelSize = .1f;
        surface.BuildNavMesh();
        var data = surface.navMeshData;
        if (data == null) throw new System.InvalidOperationException("NavMesh bake failed.");
        data.name = "Stage01_NavMesh";
        var existing = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavPath);
        surface.RemoveData();
        if (existing == null) AssetDatabase.CreateAsset(data, NavPath);
        else if (existing != data)
        {
            EditorUtility.CopySerialized(data, existing);
            surface.navMeshData = existing;
            Object.DestroyImmediate(data);
            EditorUtility.SetDirty(existing);
        }
        surface.AddData();
        EditorUtility.SetDirty(surface);
    }
}
#endif
