using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public static class WeaponAudioSetup
{
    const string Root="Assets/FreeWeaponSFX_v1.1/";
    static AudioClip Clip(string path)=>AssetDatabase.LoadAssetAtPath<AudioClip>(Root+path);
    static AudioSource Source(GameObject root,string name,float volume,float spatial)
    {
        var child=root.transform.Find(name);if(!child){child=new GameObject(name).transform;child.SetParent(root.transform,false);}
        var source=child.GetComponent<AudioSource>();if(!source)source=child.gameObject.AddComponent<AudioSource>();
        source.playOnAwake=false;source.loop=false;source.volume=volume;source.spatialBlend=spatial;source.dopplerLevel=0;source.pitch=1;source.priority=128;
        return source;
    }
    public static string Run()
    {
        if(Application.isPlaying)throw new System.InvalidOperationException("Edit mode required");
        const string pp="Assets/Prefabs/Player.prefab",ep="Assets/Prefabs/BasicRangedEnemy.prefab";
        var root=PrefabUtility.LoadPrefabContents(pp);
        try
        {
            var audio=root.GetComponent<PlayerWeaponAudio>();if(!audio)audio=root.AddComponent<PlayerWeaponAudio>();
            audio.shotClip=Clip("AssaultRifle/Gunshots/sfx_wpn_ar_gunshot_01.wav");audio.shotVolume=.60f;audio.reloadVolume=.7f;audio.mixGain=.5f;
            audio.shotSource=Source(root,"Rifle Shot Audio",.60f,0);audio.reloadSource=Source(root,"Rifle Reload Audio",.7f,0);
            audio.reloadCues=new[]{
                new PlayerWeaponAudio.ReloadCue{phase=.10f,clip=Clip("AssaultRifle/Reload/sfx_wpn_ar_reload_01_magOut.wav")},
                new PlayerWeaponAudio.ReloadCue{phase=.35f,clip=Clip("AssaultRifle/Reload/sfx_wpn_ar_reload_02_magDraw.wav")},
                new PlayerWeaponAudio.ReloadCue{phase=.60f,clip=Clip("AssaultRifle/Reload/sfx_wpn_ar_reload_03_magIn.wav")},
                new PlayerWeaponAudio.ReloadCue{phase=.75f,clip=Clip("AssaultRifle/Reload/sfx_wpn_ar_reload_04_charge.wav")}};
            PrefabUtility.SaveAsPrefabAsset(root,pp);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
        root=PrefabUtility.LoadPrefabContents(ep);
        try
        {
            var audio=root.GetComponent<EnemyWeaponAudio>();if(!audio)audio=root.AddComponent<EnemyWeaponAudio>();
            audio.shotClip=Clip("Handgun/Gunshots/sfx_wpn_hgn_gunshot_01.wav");audio.volume=.75f;audio.mixGain=.09f;audio.minDistance=3;audio.maxDistance=25;audio.rolloff=AudioRolloffMode.Linear;
            audio.shotSource=Source(root,"Pistol Shot Audio",.75f,1);audio.shotSource.minDistance=3;audio.shotSource.maxDistance=25;audio.shotSource.rolloffMode=AudioRolloffMode.Linear;
            PrefabUtility.SaveAsPrefabAsset(root,ep);
        }finally{PrefabUtility.UnloadPrefabContents(root);}
        var camera=Object.FindAnyObjectByType<AllKillCameraRig>();
        var follow=Object.FindAnyObjectByType<PlayerAudioListenerFollow>();
        if(!follow)
        {
            var go=new GameObject("Gameplay Audio Listener");follow=go.AddComponent<PlayerAudioListenerFollow>();
        }
        follow.player=Object.FindAnyObjectByType<PlayerHealth>();follow.view=camera.transform;
        var old=camera.GetComponent<AudioListener>();if(old)Object.DestroyImmediate(old);
        EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);EditorSceneManager.SaveScene(camera.gameObject.scene);AssetDatabase.SaveAssets();
        return "Bound weapon audio clips and sources; moved the sole gameplay listener to player-follow anchor.";
    }
}




