#if UNITY_EDITOR
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class AllKillStageProgressionSetup
{
    [MenuItem("AllKill/Apply Stage 01 Progression")]
    public static void Apply()
    {
        if (Application.isPlaying) throw new System.InvalidOperationException("Exit Play Mode first.");
        var stage = GameObject.Find("Stage01_Prototype");
        if (stage == null) throw new System.InvalidOperationException("Stage missing.");
        AllKillEnemySetup.EnsurePlacedEnemies(stage);
        Configure(stage);
        EditorSceneManager.MarkSceneDirty(stage.scene);
        EditorSceneManager.SaveScene(stage.scene);
    }
    public static void Configure(GameObject stage)
    {
        var root = GameObject.Find("Stage01_Progression");
        if (root == null) { root = new GameObject("Stage01_Progression"); Undo.RegisterCreatedObjectUndo(root,"Stage progression"); }
        var manager = root.GetComponent<StageManager>();
        if (manager == null) manager = Undo.AddComponent<StageManager>(root);
        Undo.RecordObject(manager,"Stage progression references");
        manager.player = Object.FindAnyObjectByType<PlayerHealth>();
        // Capture every placed enemy in this scene, not a hardcoded runtime count.
        manager.enemies = Object.FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include)
            .Where(e => e.gameObject.scene == stage.scene).ToArray();
        var goal = manager.goal;
        if (goal == null)
        {
            var marker = stage.transform.Find("StageExit");
            var go = marker != null ? marker.gameObject : new GameObject("GoalPoint");
            if (marker == null) go.transform.position = new Vector3(0,1,44);
            // Preserve the original marker and its identity across stage geometry rebuilds.
            Undo.SetTransformParent(go.transform,root.transform,"Preserve stage goal");
            goal = go.GetComponent<StageGoalTrigger>();
            if (goal == null) goal = Undo.AddComponent<StageGoalTrigger>(go);
        }
        manager.goal = goal; goal.manager = manager;
        var trigger = goal.GetComponent<BoxCollider>(); trigger.isTrigger = true;
        trigger.center = Vector3.zero; trigger.size = new Vector3(10,3,6);
        var body = goal.GetComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
        if (goal.readyIndicator == null)
        {
            var beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder); beacon.name = "Goal ready beacon";
            beacon.transform.SetParent(goal.transform,false);
            beacon.transform.localPosition = new Vector3(0,2.5f,0);
            beacon.transform.localScale = new Vector3(.8f,.15f,.8f);
            Object.DestroyImmediate(beacon.GetComponent<Collider>());
            beacon.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Stage01_Markers.mat");
            goal.readyIndicator = beacon;
        }
        goal.readyIndicator.SetActive(false);
        var hud = root.GetComponent<StageHUD>();
        if (hud == null) hud = Undo.AddComponent<StageHUD>(root);
        hud.manager = manager;
        EditorUtility.SetDirty(manager); EditorUtility.SetDirty(goal); EditorUtility.SetDirty(hud);
        EditorSceneManager.MarkSceneDirty(stage.scene);
    }
}
#endif
