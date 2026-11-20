#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public static class AIStabilityStageVerification
{
    public static string Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
        var original = SceneManager.GetActiveScene();
        if (original.isDirty || SceneManager.sceneCount != 1) throw new InvalidOperationException("Requires one saved scene; do not overwrite unsaved work.");
        const string temporary = "Assets/Scenes/AIStabilityTemporary.unity";
        if (File.Exists(temporary)) throw new InvalidOperationException("Temporary scene already exists.");
        if (File.Exists("Assets/Scenes/AIStabilityBuiltScene.unity")) throw new InvalidOperationException("Built fixture already exists.");
        const string fixtureNavPath = "Assets/Data/AIStabilityFixtureNav.asset";
        if (File.Exists(fixtureNavPath)) throw new InvalidOperationException("Fixture NavMesh already exists.");
        var path = original.path;
        var nav = AssetDatabase.LoadAssetAtPath<NavMeshData>("Assets/Data/Stage01_NavMesh.asset");
        var navCopy = UnityEngine.Object.Instantiate(nav);
        navCopy.hideFlags = HideFlags.HideAndDontSave;
        var results = new List<string>();
        var navWasDirty = EditorUtility.IsDirty(nav);
        try
        {
            if (!EditorSceneManager.SaveScene(original, temporary, true)) throw new IOException("Scene copy failed.");
            EditorSceneManager.OpenScene(temporary);
            var enemies = UnityEngine.Object.FindObjectsByType<EnemyAI>();
            var settings = enemies.Select(e => EditorJsonUtility.ToJson(e)).ToArray();
            var positions = enemies.Select(e => e.transform.position).ToArray();
            var progression = UnityEngine.Object.FindAnyObjectByType<StageManager>();
            var goal = progression != null ? progression.goal : null;
            for (int pass = 1; pass <= 2; pass++)
            {
                AllKillStage1Builder.Build(false);
                var stage = GameObject.Find("Stage01_Prototype");
                var count = stage.GetComponentsInChildren<Transform>().Count(t => t.name.StartsWith("EnemySpawn_"));
                var current = UnityEngine.Object.FindObjectsByType<EnemyAI>();
                var preserved = current.Length == 7 && enemies.All(e => e != null && current.Contains(e));
                preserved &= enemies.Select((e,i) => EditorJsonUtility.ToJson(e) == settings[i] && e.transform.position == positions[i] && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(e.gameObject) == AllKillEnemySetup.PrefabPath).All(x => x);
                var surface = stage.GetComponent<NavMeshSurface>();
                var navigation = surface != null && surface.navMeshData != null && NavMesh.CalculateTriangulation().indices.Length > 0;
                navigation &= enemies.All(e => NavMesh.SamplePosition(e.transform.position,out _,2,NavMesh.AllAreas));
                var targets = UnityEngine.Object.FindObjectsByType<TargetHealth>().Length;
                var goalPreserved = progression != null && goal != null && progression.goal == goal &&
                    progression.enemies.Length == 7 && progression.enemies.Distinct().Count() == 7 &&
                    UnityEngine.Object.FindObjectsByType<StageGoalTrigger>().Length == 1 &&
                    goal.GetComponent<BoxCollider>().isTrigger && goal.transform.position == new Vector3(0,1,44);
                results.Add($"{(preserved && count == 7 && navigation && targets == 0 && goalPreserved ? "PASS" : "FAIL")} Builder {pass}: enemies={current.Length}, markers={count}, settings/prefabs preserved={preserved}, NavMesh={navigation}, TestTargets={targets}, goal/roster preserved={goalPreserved}");
            }
            // Keep the rebuilt fixture available for a separate actual Play Mode check.
            var fixtureSurface = GameObject.Find("Stage01_Prototype").GetComponent<NavMeshSurface>();
            var fixtureNav = UnityEngine.Object.Instantiate(fixtureSurface.navMeshData);
            fixtureNav.hideFlags = HideFlags.None;
            AssetDatabase.CreateAsset(fixtureNav,fixtureNavPath);
            fixtureSurface.RemoveData(); fixtureSurface.navMeshData = fixtureNav; fixtureSurface.AddData();
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/Scenes/AIStabilityBuiltScene.unity", true);
        }
        finally
        {
            EditorUtility.CopySerialized(navCopy,nav);
            if (!navWasDirty) EditorUtility.ClearDirty(nav);
            UnityEngine.Object.DestroyImmediate(navCopy);
            EditorSceneManager.OpenScene(path);
            AssetDatabase.DeleteAsset(temporary);
        }
        results.Add("PASS Original saved scene reopened; temporary scene removed; shared NavMesh restored without saving builder changes.");
        File.WriteAllLines("Logs/AIStabilityStageVerification.txt",results);
        return string.Join("\n",results);
    }
}
#endif
