using System;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class BuildStage02
{
    const string ScenePath = "Assets/Scenes/Stage02.unity";
    static Transform Group(string name, Transform parent) { var t = new GameObject(name).transform; t.SetParent(parent); return t; }
    static Material Mat(string name, Color color) {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Stage02_"+name, color=color };
        AssetDatabase.CreateAsset(m,"Assets/Materials/Stage02_"+name+".mat"); return m;
    }
    static GameObject Box(string name, Transform parent, Vector3 p, Vector3 s, Material m, bool solid=true) {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube); g.name=name; g.transform.SetParent(parent);
        g.transform.position=p; g.transform.localScale=s; g.GetComponent<Renderer>().sharedMaterial=m;
        if(solid) g.AddComponent<ImpactAudioSurface>().kind=name=="Floor"?ImpactAudioSurface.Kind.Floor:ImpactAudioSurface.Kind.Wall;
        if(!solid) UnityEngine.Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }
    public static string Main() {
        if(Application.isPlaying) throw new Exception("Exit Play Mode first");
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new Exception("Unsaved scene: preserve before building");
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)!=null) throw new Exception("Stage02 already exists; never overwrite automatically");
        if(!AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity",ScenePath)) throw new Exception("Scene copy failed");
        var scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Single);
        var manager=UnityEngine.Object.FindAnyObjectByType<StageManager>();
        UnityEngine.Object.DestroyImmediate(GameObject.Find("Stage01_Prototype"));
        UnityEngine.Object.DestroyImmediate(GameObject.Find("Stage01_Enemies"));
        manager.name="Stage02_Progression";
        manager.nextStageScenePath="";
        manager.GetComponent<StageHUD>().stageTitle="STAGE 02";
        var root=Group("Stage02_Facility_60x40",null);
        var walls=Mat("Walls",new Color(.38f,.43f,.48f));
        var cover=Mat("Cover",new Color(.29f,.37f,.41f));
        var accent=Mat("Exit",new Color(.15f,.7f,.42f));
        var colors=new[]{new Color(.28f,.32f,.36f),new Color(.27f,.36f,.40f),new Color(.37f,.34f,.27f),new Color(.34f,.29f,.37f)};
        var names=new[]{"A_Lobby","B_Office","C_SecurityCorridor","D_CentralHall"};
        var centers=new[]{new Vector3(-15,-.5f,-10),new Vector3(-15,-.5f,10),new Vector3(15,-.5f,10),new Vector3(15,-.5f,-10)};
        var collision=new Transform[4];
        for(int i=0;i<4;i++) {var zone=Group(names[i],root);collision[i]=Group("Collision_PrimitiveBlockout",zone);Group("Decoration_VisualOnly",zone);Box("Floor",collision[i],centers[i],new Vector3(30,1,20),Mat(names[i],colors[i]));}
        var boundary=Group("Boundary_Collision",root);
        Box("West",boundary,new Vector3(-30,2,0),new Vector3(1,4,40),walls);
        Box("East",boundary,new Vector3(30,2,0),new Vector3(1,4,40),walls);
        Box("North",boundary,new Vector3(0,2,20),new Vector3(60,4,1),walls);
        Box("South",boundary,new Vector3(0,2,-20),new Vector3(60,4,1),walls);
        // Clockwise route A -> B -> C -> D; openings are at least four metres wide.
        Box("AB_West",boundary,new Vector3(-28,2,0),new Vector3(4,4,1),walls);
        Box("AB_East",boundary,new Vector3(-11,2,0),new Vector3(22,4,1),walls);
        Box("CentralDivider_South",boundary,new Vector3(0,2,-6),new Vector3(1,4,28),walls);
        Box("CentralDivider_North",boundary,new Vector3(0,2,18),new Vector3(1,4,4),walls);
        Box("CD_West",boundary,new Vector3(9,2,0),new Vector3(18,4,1),walls);
        Box("CD_East",boundary,new Vector3(27,2,0),new Vector3(6,4,1),walls);
        Box("ReceptionDesk",collision[0],new Vector3(-17,.85f,-11),new Vector3(7,1.7f,2),cover);
        Box("EntryScreen",collision[0],new Vector3(-9,1.6f,-13),new Vector3(1,3.2f,8),walls);
        foreach(float x in new[]{-25f,-5f}) Box("LobbyPillar",collision[0],new Vector3(x,2,-6),new Vector3(1.5f,4,1.5f),walls);
        foreach(float x in new[]{-19f,-9f}) foreach(float z in new[]{5f,15f}) Box("OfficeDesk",collision[1],new Vector3(x,.8f,z),new Vector3(4,1.6f,2),cover);
        Box("OfficePartition",collision[1],new Vector3(-14,1.25f,10),new Vector3(1,2.5f,7),walls);
        Box("CorridorWall",collision[2],new Vector3(12,2,6),new Vector3(16,4,1),walls);
        Box("CorridorPillar",collision[2],new Vector3(13,2,16),new Vector3(1.5f,4,1.5f),walls);
        Box("SidePassageCover",collision[2],new Vector3(10,.8f,2.7f),new Vector3(4,1.6f,1),cover);
        foreach(float x in new[]{7f,20f}) Box("HallPillar",collision[3],new Vector3(x,2,-6),new Vector3(2,4,2),walls);
        Box("HallCoverWest",collision[3],new Vector3(8,.9f,-13),new Vector3(5,1.8f,2),cover);
        Box("HallCoverEast",collision[3],new Vector3(21,.9f,-11),new Vector3(5,1.8f,2),cover);
        var exit=Group("E_Exit",root);var visual=Group("Decoration_VisualOnly",exit);
        Box("ExitFloorMark",visual,new Vector3(25,.025f,-17),new Vector3(6,.05f,4),accent,false);
        manager.goal.transform.position=new Vector3(25,1,-17);manager.goal.name="Stage02_ExitTrigger";
        manager.goal.GetComponent<BoxCollider>().size=new Vector3(6,3,4);
        manager.player.transform.position=new Vector3(-24,.1f,-17);manager.player.transform.rotation=Quaternion.identity;
        PrefabUtility.RecordPrefabInstancePropertyModifications(manager.player.transform);
        var spawn=Group("PlayerSpawn",root);spawn.position=manager.player.transform.position;
        var surface=root.gameObject.AddComponent<NavMeshSurface>();surface.collectObjects=CollectObjects.Children;
        surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;surface.overrideVoxelSize=true;surface.voxelSize=.1f;
        surface.BuildNavMesh();if(surface.navMeshData==null)throw new Exception("Bake failed");
        surface.navMeshData.name="Stage02_NavMesh";AssetDatabase.CreateAsset(surface.navMeshData,"Assets/Data/Stage02_NavMesh.asset");
        var positions=new[]{new Vector3(-21,0,-5),new Vector3(-5,0,-5),new Vector3(-24,0,10),new Vector3(-8,0,10),new Vector3(-5,0,17),new Vector3(6,0,12),new Vector3(19,0,12),new Vector3(24,0,4),new Vector3(10,0,-6),new Vector3(23,0,-7)};
        var ids=new[]{"A1","A2","B1","B2","B3","C1","C2","C3","D1","D2"};
        var enemies=Group("Stage02_Enemies",null);var markers=Group("EnemySpawnMarkers",root);
        manager.enemies=new EnemyHealth[10];var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab");
        for(int i=0;i<positions.Length;i++) {
            if(!NavMesh.SamplePosition(positions[i],out var hit,1,NavMesh.AllAreas))throw new Exception("Bad spawn "+ids[i]);
            var marker=Group("EnemySpawn_"+ids[i],markers);marker.position=hit.position;
            var enemy=(GameObject)PrefabUtility.InstantiatePrefab(prefab);enemy.name="Enemy_"+ids[i];enemy.transform.SetParent(enemies);
            enemy.transform.position=hit.position;enemy.transform.rotation=Quaternion.Euler(0,i<2?0:180,0);
            enemy.GetComponent<EnemyAI>().player=manager.player;manager.enemies[i]=enemy.GetComponent<EnemyHealth>();
            PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.transform);PrefabUtility.RecordPrefabInstancePropertyModifications(enemy.GetComponent<EnemyAI>());
        }
        EditorBuildSettings.scenes=EditorBuildSettings.scenes.Concat(new[]{new EditorBuildSettingsScene(ScenePath,true)}).ToArray();
        EditorUtility.SetDirty(manager);EditorUtility.SetDirty(manager.goal);EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        return "Created Stage02: 60x40, ten enemies, independent baked navigation, build list appended.";
    }
}
