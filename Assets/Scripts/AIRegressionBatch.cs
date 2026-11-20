#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

// Explicit Play Mode runner: reload the fixture between suites, never save runtime changes.
public sealed class AIRegressionBatch : MonoBehaviour
{
    public int firstSuite;
    public int lastSuite = 9;
    public string reportPath = "Logs/AIRegressionBatch.txt";
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        var scene = SceneManager.GetActiveScene().path;
        var suites = new[] {
            typeof(AIStabilityPlayVerification), typeof(EnemyPatrolPlayVerification),
            typeof(EnemyDamageAwarenessPlayVerification), typeof(EnemyPlayVerification),
            typeof(EnemyVisionPlayVerification), typeof(IntegratedAimPlayVerification),
            typeof(WeaponPlayVerification), typeof(TopVerticalAimPlayVerification),
            typeof(MovementPlayVerification), typeof(CameraQPlayVerification)
        };
        var files = new[] { "AIStabilityVerification", "EnemyPatrolVerification", "EnemyDamageAwarenessVerification",
            "EnemyVerification", "EnemyVisionVerification", "IntegratedAimVerification", "WeaponVerification",
            "TopVerticalAimVerification", "MovementVerification", "CameraQVerification" };
        File.WriteAllText(reportPath, "START actual Play Mode regression\n");
        for (int i = Mathf.Max(0,firstSuite); i < suites.Length && i <= lastSuite; i++)
        {
            EditorSceneManager.LoadSceneInPlayMode(scene,new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var file = "Logs/" + files[i] + ".txt";
            var before = File.Exists(file) ? File.GetLastWriteTimeUtc(file) : DateTime.MinValue;
            new GameObject(suites[i].Name + " (runtime)").AddComponent(suites[i]);
            var deadline = Time.realtimeSinceStartup + 150;
            while ((!File.Exists(file) || File.GetLastWriteTimeUtc(file) == before) && Time.realtimeSinceStartup < deadline) yield return null;
            // Stability suite streams its assertions; wait for its completion flag.
            if (i == 0)
            {
                var test = FindAnyObjectByType<AIStabilityPlayVerification>();
                var field = typeof(AIStabilityPlayVerification).GetField("finished",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
                while (test != null && !(bool)field.GetValue(test) && Time.realtimeSinceStartup < deadline) yield return null;
            }
            yield return null;
            var done = File.Exists(file) && File.GetLastWriteTimeUtc(file) != before && Time.realtimeSinceStartup < deadline;
            var content = done ? File.ReadAllText(file) : "TIMEOUT";
            var status = done && !content.Contains("FAIL") && !content.Contains("BLOCKED") ? "PASS" : "FAIL";
            File.AppendAllText(reportPath,$"{status} {suites[i].Name}: {(done ? file : "TIMEOUT")}\n");
        }
        File.AppendAllText(reportPath, "COMPLETE\n");
        Debug.Log("AI regression batch complete. See " + reportPath);
    }
}
#endif
