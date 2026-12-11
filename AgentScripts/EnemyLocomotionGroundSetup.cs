using System;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class EnemyLocomotionGroundSetup
{
    public static string Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Requires Edit Mode.");
        const string path = "Assets/Prefabs/BasicRangedEnemy.prefab";
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var bridge = root.GetComponent<EnemyLocomotionAnimation>();
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            var mesh = skin.sharedMesh; var vertices = mesh.vertices; var weights = mesh.boneWeights; var bind = mesh.bindposes;
            int slot = Array.FindIndex(skin.sharedMaterials, m => m.name == "EN_Shoe");
            if (slot < 0) throw new InvalidOperationException("Missing shoe material.");
            bridge.skinBones = skin.bones;
            // The dark outsole uses EN_Charcoal, separately from the EN_Shoe upper.
            // Include both surfaces: toe roll can put the outsole below the upper.
            var ids = Enumerable.Range(0, mesh.subMeshCount)
                .Where(i => skin.sharedMaterials[i].name == "EN_Shoe" || skin.sharedMaterials[i].name == "EN_Charcoal")
                .SelectMany(i => mesh.GetIndices(i)).Distinct().ToArray();
            if (ids.Length == 0) throw new InvalidOperationException("No sole samples.");
            if (ids.Any(i => weights[i].weight2 > .00001f || weights[i].weight3 > .00001f)) throw new InvalidOperationException("Sole probe expects at most two skin influences.");
            bridge.solePoints = ids.Select(i => new EnemyLocomotionAnimation.SolePoint {
                bone0=weights[i].boneIndex0, bone1=weights[i].boneIndex1,
                weight0=weights[i].weight0, weight1=weights[i].weight1,
                local0=bind[weights[i].boneIndex0].MultiplyPoint3x4(vertices[i]),
                local1=bind[weights[i].boneIndex1].MultiplyPoint3x4(vertices[i])
            }).Distinct().ToArray();
            PrefabUtility.SaveAsPrefabAsset(root,path);
            return "Authored sole samples="+bridge.solePoints.Length+"; CharacterModel, AI root, Collider and navigation unchanged.";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
