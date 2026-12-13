using UnityEngine;
using UnityEditor;
public static class FootstepSetup
{
    public static string Run(){
        if(Application.isPlaying)throw new System.InvalidOperationException("Edit mode required");
        foreach(var path in new[]{"Assets/Prefabs/Player.prefab","Assets/Prefabs/BasicRangedEnemy.prefab"}){
            var root=PrefabUtility.LoadPrefabContents(path);
            try{
                bool player=root.GetComponent<PlayerHealth>()!=null;
                var foot=root.GetComponent<CharacterFootstepAudio>();if(!foot)foot=root.AddComponent<CharacterFootstepAudio>();
                foot.animator=root.GetComponentInChildren<Animator>();foot.volume=player?.45f:.35f;foot.spatial=!player;foot.minDistance=2;foot.maxDistance=15;
                foot.clips=new AudioClip[5];int[] indices={0,1,4,18,20};for(int i=0;i<indices.Length;i++)foot.clips[i]=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Classic Footstep SFX/Floor/Floor_step"+indices[i]+".wav");
                if(!foot.source){var child=new GameObject("Footstep Audio");child.transform.SetParent(root.transform,false);foot.source=child.AddComponent<AudioSource>();}
                var s=foot.source;s.playOnAwake=false;s.loop=false;s.volume=foot.volume;s.spatialBlend=player?0:1;s.minDistance=2;s.maxDistance=15;s.rolloffMode=AudioRolloffMode.Linear;s.dopplerLevel=0;s.priority=180;
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }AssetDatabase.SaveAssets();return "Player and enemy footstep components and independent sources configured";
    }
}
