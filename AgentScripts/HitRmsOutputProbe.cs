using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed class HitRmsOutputProbe:MonoBehaviour
{
    AudioSource source;bool capture;double sum;long samples;float peak;float[] data=new float[2048];
    public static string Run(){new GameObject("Temporary RMS probe").AddComponent<HitRmsOutputProbe>();return "Started";}
    void Update(){if(!capture)return;for(int ch=0;ch<2;ch++){source.GetOutputData(data,ch);foreach(var x in data){sum+=(double)x*x;samples++;peak=Mathf.Max(peak,Mathf.Abs(x));}}}
    IEnumerator Start(){
        var stage=FindAnyObjectByType<StageManager>();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;
        foreach(var a in FindObjectsByType<AudioSource>())a.Stop();
        source=gameObject.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=0;source.pitch=1;source.dopplerLevel=0;
        var r=stage.player.GetComponent<PlayerWeaponAudio>();var p=stage.player.GetComponent<DamageImpactAudio>();var eHit=stage.enemies[0].GetComponent<DamageImpactAudio>();
        var clips=new[]{r.shotClip,p.clip,eHit.clip};var volumes=new[]{r.shotVolume,p.volume,eHit.volume};var gains=new[]{r.mixGain,p.gain,eHit.gain};
        var log=new List<string>();
        for(int i=0;i<3;i++) {double total=0;float max=0;for(int trial=0;trial<3;trial++) {source.Stop();yield return new WaitForSecondsRealtime(.25f);sum=0;samples=0;peak=0;source.volume=volumes[i];capture=true;source.PlayOneShot(clips[i],gains[i]);double end=AudioSettings.dspTime+1.5;while(AudioSettings.dspTime<end)yield return null;capture=false;total+=Math.Sqrt(sum/Math.Max(1,samples));max=Mathf.Max(max,peak);}
            log.Add(clips[i].name+" rendered frame-sampled 1.5s RMS (3-trial mean)="+total/3+" Peak="+max+" Volume="+volumes[i]+" Gain="+gains[i]+" SpatialBlend=0 Mixer=none Listener="+AudioListener.volume);
            File.WriteAllLines("HitRmsEvidence/RenderedRms.txt",log);
        } log.Add("DONE");File.WriteAllLines("HitRmsEvidence/RenderedRms.txt",log);Destroy(gameObject);
    }
}
