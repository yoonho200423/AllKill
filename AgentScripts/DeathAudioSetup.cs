using UnityEngine;
using UnityEditor;
public static class DeathAudioSetup
{
    public static string Run(){
        if(Application.isPlaying)throw new System.InvalidOperationException("Edit mode required");
        foreach(var path in new[]{"Assets/Prefabs/Player.prefab","Assets/Prefabs/BasicRangedEnemy.prefab"}){
            var root=PrefabUtility.LoadPrefabContents(path);
            try{
                bool player=root.GetComponent<PlayerHealth>()!=null;var audio=root.GetComponent<CharacterDeathAudio>();if(!audio)audio=root.AddComponent<CharacterDeathAudio>();
                audio.voiceClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/NPC or Player/Effort Sounds/"+(player?"15":"04")+". Effort Grunt (Male).wav");audio.voiceVolume=player?.75f:.65f;audio.spatialVoice=!player;audio.minDistance=2;audio.maxDistance=20;
                if(!audio.voiceSource){var child=new GameObject("Death Voice Audio");child.transform.SetParent(root.transform,false);audio.voiceSource=child.AddComponent<AudioSource>();}Configure(audio.voiceSource,audio.voiceVolume,!player);
                if(!player){audio.bodyImpactClip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RegularImpactsSFX/ImpactPunchBag01/SFX_impactpunchbag04.wav");audio.bodyImpactVolume=.45f;audio.deathAnimation=root.GetComponent<EnemyDeathAnimation>();audio.contactTimingClip=audio.deathAnimation.deathClip;audio.contactNormalizedTime=.31f;audio.bodyContactBone=audio.deathAnimation.animator.GetBoneTransform(HumanBodyBones.Hips);
                    if(!audio.bodyImpactSource){var child=new GameObject("Death Body Impact Audio");child.transform.SetParent(root.transform,false);audio.bodyImpactSource=child.AddComponent<AudioSource>();}Configure(audio.bodyImpactSource,.45f,true);
                }
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }finally{PrefabUtility.UnloadPrefabContents(root);}
        }AssetDatabase.SaveAssets();return "Configured separate player/enemy death voices and measured enemy body contact sound";
    }
    static void Configure(AudioSource source,float volume,bool spatial){source.playOnAwake=false;source.loop=false;source.volume=volume;source.spatialBlend=spatial?1:0;source.minDistance=2;source.maxDistance=20;source.rolloffMode=AudioRolloffMode.Linear;source.pitch=1;source.dopplerLevel=0;source.priority=128;}
}
