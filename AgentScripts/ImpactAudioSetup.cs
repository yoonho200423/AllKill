using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
public static class ImpactAudioSetup
{
    static AudioClip Clip(string p)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RegularImpactsSFX/"+p);
    public static string Run()
    {
        if(Application.isPlaying)throw new System.InvalidOperationException("Edit Mode required");
        foreach(var path in new[]{"Assets/Prefabs/Player.prefab","Assets/Prefabs/BasicRangedEnemy.prefab"})
        {
            var root=PrefabUtility.LoadPrefabContents(path);
            try
            {
                bool player=root.GetComponent<PlayerHealth>()!=null;
                var damage=root.GetComponent<DamageImpactAudio>();if(!damage)damage=root.AddComponent<DamageImpactAudio>();
                damage.clip=Clip(player?"ImpactPunchBag01/SFX_impactpunchbag02.wav":"ImpactPunchBag01/SFX_impactpunchbag03.wav");damage.volume=player?.75f:.65f;damage.gain=player?.905995f:1.443373f;
                if(!root.GetComponent<ShotSurfaceAudio>())root.AddComponent<ShotSurfaceAudio>();
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        var pool=Object.FindAnyObjectByType<ImpactAudioPool>();if(!pool)pool=new GameObject("Combat Impact Audio").AddComponent<ImpactAudioPool>();
        pool.wallClip=Clip("ImpactHighDry01/SFX_impactdry02.wav");pool.floorClip=Clip("ImpactSimple01/SFX_impactsimple02.wav");
        pool.wallVolume=.45f;pool.floorVolume=.4f;pool.mixGain=.1f;pool.minDistance=2;pool.maxDistance=20;pool.voiceCapacity=64;
        foreach(var name in new[]{"Floor","SpawnPlatform","ExitZone_Visual"})
        {
            var t=GameObject.Find("Stage01_Prototype").transform.Find(name);
            if(!t||!t.GetComponent<Collider>())throw new System.InvalidOperationException("Expected stage collider missing: "+name);
            var surface=t.GetComponent<ImpactAudioSurface>();if(!surface)surface=t.gameObject.AddComponent<ImpactAudioSurface>();surface.kind=ImpactAudioSurface.Kind.Floor;
        }
        EditorSceneManager.MarkSceneDirty(pool.gameObject.scene);EditorSceneManager.SaveScene(pool.gameObject.scene);AssetDatabase.SaveAssets();
        return "Configured 4 impact clips, character subscribers, scene voice pool and 3 explicit floor markers; existing gun audio unchanged.";
    }
}

