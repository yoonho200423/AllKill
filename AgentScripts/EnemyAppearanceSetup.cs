using System;
using System.Linq;
using UnityEngine;
using UnityEditor;

public static class EnemyAppearanceSetup
{
    public static string Run()
    {
        if (Application.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
        const string path = "Assets/Prefabs/BasicRangedEnemy.prefab";
        var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Characters/Enemy/AllKill_Enemy_Rigged.fbx");
        if (source == null) throw new InvalidOperationException("Missing imported FBX.");
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            if (root.transform.Find("CharacterModel") != null) throw new InvalidOperationException("Model already applied.");
            var health = root.GetComponent<EnemyHealth>();
            var old = health.bodyRenderer;
            if (old == null || source.GetComponentsInChildren<Collider>(true).Length != 0) throw new InvalidOperationException("Unexpected source structure.");
            var holder = new GameObject("CharacterModel");
            holder.transform.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, holder.transform);
            model.name = "EnemyModel";
            var renderer = model.GetComponentInChildren<SkinnedMeshRenderer>();
            if (renderer == null || renderer.sharedMesh == null || renderer.bones.Any(b => b == null) || renderer.sharedMaterials.Any(m => m == null)) throw new InvalidOperationException("Incomplete mesh, bones or materials.");
            var baked = new Mesh();
            renderer.BakeMesh(baked);
            var points = baked.vertices.Select(v => holder.transform.InverseTransformPoint(renderer.transform.TransformPoint(v))).ToArray();
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var v in points) bounds.Encapsulate(v);
            UnityEngine.Object.DestroyImmediate(baked);
            float scale = 2f / bounds.size.y;
            holder.transform.localScale = Vector3.one * scale;
            // Stage 01 baked navigation stands approximately 5 cm above Floor.
            holder.transform.localPosition = Vector3.up * (-bounds.min.y * scale - .05f);
            old.enabled = false;
            health.bodyRenderer = renderer;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            return $"Applied: scale={scale:F7}, offsetY={holder.transform.localPosition.y:F7}, size={bounds.size * scale}, oldRenderer={old.name}, newRenderer={renderer.name}";
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }
}
