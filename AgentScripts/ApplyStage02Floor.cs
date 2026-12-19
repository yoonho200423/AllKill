using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ApplyStage02Floor {
    const string Model="Assets/Art/Stage02/Models/AllKill_Floor_4x4.fbx";
    public static string Main(){
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(Application.isPlaying||scene.path!="Assets/Scenes/Stage02.unity"||scene.isDirty)throw new Exception("Open saved Stage02 in Edit Mode first");
        var root=GameObject.Find("Stage02_Facility_60x40");
        if(root.transform.Find("FloorVisuals_FBX_4mTiles")!=null)throw new Exception("Floor visuals already applied");
        var model=AssetDatabase.LoadAssetAtPath<GameObject>(Model);if(model==null)throw new Exception("Floor FBX missing");
        if(model.GetComponentsInChildren<Collider>(true).Length!=0)throw new Exception("Visual asset must not introduce colliders");
        var floors=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Floor").ToArray();
        if(floors.Length!=4)throw new Exception("Unexpected floor count");
        var objects=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Component>(true)).Where(c=>c!=null && !(c is Renderer && floors.Contains(c.transform))).ToArray();
        var before=objects.Select(c=>EditorJsonUtility.ToJson(c)).ToArray();
        var group=new GameObject("FloorVisuals_FBX_4mTiles");group.transform.SetParent(root.transform,false);
        // Separate visuals: no colliders, no NavMeshSurface changes, authored 4m size retained.
        for(int z=0;z<10;z++)for(int x=0;x<15;x++){
            var tile=(GameObject)PrefabUtility.InstantiatePrefab(model);
            tile.name=$"FloorTile_{x:00}_{z:00}";tile.transform.SetParent(group.transform,false);
            tile.transform.localPosition=new Vector3(-28+4*x,0,-18+4*z);
            // Keep FBX's imported -90 X axis conversion and unit scale.
            PrefabUtility.RecordPrefabInstancePropertyModifications(tile.transform);
        }
        foreach(var floor in floors){Undo.RecordObject(floor.GetComponent<MeshRenderer>(),"Stage02 floor visual replacement");floor.GetComponent<MeshRenderer>().enabled=false;}
        Physics.SyncTransforms();
        var checks=new List<string>();
        for(int i=0;i<objects.Length;i++){
            // The map root gains a visual child; all other existing components must remain identical.
            if(objects[i]==root.transform)continue;
            if(before[i]!=EditorJsonUtility.ToJson(objects[i]))throw new Exception("Existing component changed: "+objects[i].name+" "+objects[i].GetType().Name);
        }
        checks.Add("PASS All existing components unchanged except four floor MeshRenderer.enabled and map root child list");
        var rs=group.GetComponentsInChildren<Renderer>();var bounds=rs[0].bounds;foreach(var r in rs)bounds.Encapsulate(r.bounds);
        checks.Add("Visual world bounds size="+bounds.size.ToString("F4")+" min="+bounds.min.ToString("F4")+" max="+bounds.max.ToString("F4"));
        if(Vector3.Distance(bounds.size,new Vector3(60,.2f,40))>.01f||Mathf.Abs(bounds.max.y)>.001f)throw new Exception("Floor visual bounds mismatch");
        checks.Add("PASS 150 unit-scale instances, no colliders, surface aligned to y=0");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        System.IO.File.WriteAllLines("Stage02FloorPreservationEvidence.txt",checks);return string.Join("\n",checks);
    }
}
