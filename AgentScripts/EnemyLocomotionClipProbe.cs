using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEditor;

public static class EnemyLocomotionClipProbe
{
    public static AnimationClip Clip(string gait)
    {
        var suffix = gait == "Idle" ? "Idles/HumanM@Idle01.fbx" : "Movement/" + gait + "/HumanM@" + gait + "01_Forward.fbx";
        return AssetDatabase.LoadAllAssetsAtPath("Assets/Kevin Iglesias/Human Animations/Animations/Male/" + suffix).OfType<AnimationClip>().Single(c => !c.name.StartsWith("__"));
    }
    public static string Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab");
        var root = UnityEngine.Object.Instantiate(prefab);
        root.name = "Locomotion clip inspection temporary";
        root.transform.SetPositionAndRotation(new Vector3(0, .05f, -35), Quaternion.identity);
        var a = root.GetComponentInChildren<Animator>();
        a.applyRootMotion = false; a.runtimeAnimatorController = null; a.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        var r = root.GetComponentInChildren<SkinnedMeshRenderer>();
        var mesh = new Mesh();
        var rows = new List<object>();
        try
        {
            foreach (var gait in new[] { "Idle", "Walk", "Run" })
            {
                var clip = Clip(gait);
                var graph = PlayableGraph.Create("Enemy clip probe");
                try
                {
                    graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    var playable = AnimationClipPlayable.Create(graph, clip); playable.SetApplyFootIK(true);
                    AnimationPlayableOutput.Create(graph, "pose", a).SetSourcePlayable(playable); graph.Play();
                    float low = float.PositiveInfinity, high = float.NegativeInfinity, heightMin = 99, heightMax = 0;
                    for (int k = 0; k < 60; k++)
                    {
                        playable.SetTime(clip.length * k / 60); graph.Evaluate(0);
                        r.BakeMesh(mesh);
                        var vertices = mesh.vertices.Select(v => r.transform.TransformPoint(v)).ToArray();
                        var min = vertices.Min(v => v.y); var max = vertices.Max(v => v.y);
                        low = Mathf.Min(low, min); high = Mathf.Max(high, min);
                        heightMin = Mathf.Min(heightMin, max-min); heightMax = Mathf.Max(heightMax, max-min);
                    }
                    rows.Add(new {gait, clip=clip.name, minFootY=low, maxLowestVertexY=high, heightMin, heightMax, humanScale=a.humanScale, modelScale=a.transform.lossyScale.ToString("F7")});
                }
                finally { graph.Destroy(); }
            }
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(rows, Newtonsoft.Json.Formatting.Indented);
            System.IO.File.WriteAllText("Logs/EnemyLocomotion/ClipProbe.json", json);
            return json;
        }
        finally { UnityEngine.Object.DestroyImmediate(mesh); UnityEngine.Object.DestroyImmediate(root); }
    }
}
