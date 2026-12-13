using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class MasterClippedComparison:MonoBehaviour
{
    class Cue {public AudioClip clip;public float gain;public double time;public Cue(AudioClip c,float g,double t){clip=c;gain=g;time=t;}}
    class Scenario {public string name;public List<Cue> cues=new List<Cue>();public Scenario(string n){name=n;}}
    MasterOutputLimiter limiter;List<string> rows=new List<string>();List<GameObject> voices=new List<GameObject>();
    public static string Run(){new GameObject("Temporary master mix tests").AddComponent<MasterClippedComparison>();return "Started 17 before/after output scenarios";}
    IEnumerator Start(){
        var stage=FindAnyObjectByType<StageManager>();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;
        foreach(var f in FindObjectsByType<CharacterFootstepAudio>())f.enabled=false;
        foreach(var s in FindObjectsByType<AudioSource>())s.Stop();
        limiter=FindAnyObjectByType<MasterOutputLimiter>();var rifle=stage.player.GetComponent<PlayerWeaponAudio>();var pistol=stage.enemies[0].GetComponent<EnemyWeaponAudio>();var ph=stage.player.GetComponent<DamageImpactAudio>();var eh=stage.enemies[0].GetComponent<DamageImpactAudio>();var foot=stage.player.GetComponent<CharacterFootstepAudio>();
        var all=new List<Scenario>();
        string[] names={"rifle_single","rifle_5Hz","pistol_single","pistol_seven","player_hit","enemy_hit","player_walk","player_run","enemy_seven_move","rifle_enemy_hit","rifle_5Hz_enemy_hits","rifle_pistol_seven","pistol_seven_player_hits","player_walk_rifle_5Hz","enemy_move_pistol_seven","rifle_pistol_seven_hits","rifle_pistol_seven_hits_steps"};
        foreach(var n in names)all.Add(new Scenario(n));
        Action<Scenario,int> guns=(s,count)=>{for(int i=0;i<count;i++)s.cues.Add(new Cue(pistol.shotClip,pistol.volume*pistol.mixGain,0));};
        Action<Scenario,int> hits=(s,count)=>{for(int i=0;i<count;i++)s.cues.Add(new Cue(ph.clip,ph.volume*ph.gain,0));};
        Action<Scenario,int,double> shots=(s,count,interval)=>{for(int i=0;i<count;i++)s.cues.Add(new Cue(rifle.shotClip,rifle.shotVolume*rifle.mixGain,i*interval));};
        Action<Scenario,int,double,float> steps=(s,count,interval,volume)=>{for(int i=0;i<count;i++)s.cues.Add(new Cue(foot.clips[i%foot.clips.Length],volume,i*interval));};
        shots(all[0],1,0);shots(all[1],5,.2);guns(all[2],1);guns(all[3],7);hits(all[4],1);all[5].cues.Add(new Cue(eh.clip,eh.volume*eh.gain,0));steps(all[6],8,.183,foot.volume);steps(all[7],9,.168,foot.volume);
        for(int e=0;e<7;e++)steps(all[8],3,.54,stage.enemies[e].GetComponent<CharacterFootstepAudio>().volume);
        shots(all[9],1,0);all[9].cues.Add(new Cue(eh.clip,eh.volume*eh.gain,0));shots(all[10],5,.2);for(int i=0;i<5;i++)all[10].cues.Add(new Cue(eh.clip,eh.volume*eh.gain,i*.2));
        shots(all[11],1,0);guns(all[11],7);guns(all[12],7);hits(all[12],7);
        shots(all[13],5,.2);steps(all[13],8,.183,foot.volume);guns(all[14],7);for(int i=0;i<7;i++)steps(all[14],3,.54,stage.enemies[i].GetComponent<CharacterFootstepAudio>().volume);
        foreach(int i in new[]{15,16}){shots(all[i],1,0);guns(all[i],7);hits(all[i],7);all[i].cues.Add(new Cue(eh.clip,eh.volume*eh.gain,0));}steps(all[16],1,0,foot.volume);for(int i=0;i<7;i++)all[16].cues.Add(new Cue(foot.clips[i%5],stage.enemies[i].GetComponent<CharacterFootstepAudio>().volume,.03));
        rows.Add("scenario,bypass,cues,samples,inputPeak,inputRms,inputAbove1,outputPeak,outputRms,outputAbove1,outputAboveCeiling,minGain,maxGainStep,reducedFrames,listenerPeak,listenerRailSamples,virtualAtStart,listenerRms");
        foreach(var scenario in all.Where(s=>s.name=="pistol_seven_player_hits"||s.name=="rifle_pistol_seven_hits"||s.name=="rifle_pistol_seven_hits_steps"))foreach(bool bypass in new[]{true,false}){
            limiter.bypassForVerification=bypass;yield return new WaitForSecondsRealtime(.65f);limiter.ResetMeters();yield return new WaitForSecondsRealtime(.03f);
            double at=AudioSettings.dspTime+.1;foreach(var cue in scenario.cues){var go=new GameObject("Temporary scheduled mix voice");voices.Add(go);var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;s.priority=128;s.clip=cue.clip;s.volume=cue.gain;s.PlayScheduled(at+cue.time);}
            double listenerSquares=0;long listenerSamples=0;float peak=0;long rail=0;int virtualCount=0;float end=Time.realtimeSinceStartup+2.65f;var buffer=new float[2048];
            while(Time.realtimeSinceStartup<end){for(int c=0;c<2;c++){AudioListener.GetOutputData(buffer,c);foreach(float x in buffer){listenerSquares+=(double)x*x;listenerSamples++;peak=Math.Max(peak,Math.Abs(x));if(Math.Abs(x)>=.99999f)rail++;}}virtualCount=Math.Max(virtualCount,voices.Count(v=>v.GetComponent<AudioSource>().isPlaying&&v.GetComponent<AudioSource>().isVirtual));yield return null;}
            var m=limiter.ReadMeters();rows.Add(scenario.name+","+bypass+","+scenario.cues.Count+","+m.samples+","+m.inputPeak+","+Math.Sqrt(m.inputSquares/Math.Max(1,m.samples))+","+m.inputOverOne+","+m.outputPeak+","+Math.Sqrt(m.outputSquares/Math.Max(1,m.samples))+","+m.outputOverOne+","+m.outputOverCeiling+","+m.minimumGain+","+m.maximumGainStep+","+m.reducedFrames+","+peak+","+rail+","+virtualCount+","+Math.Sqrt(listenerSquares/Math.Max(1,listenerSamples)));
            File.WriteAllLines("MixOutputEvidence/ClippedComparison.csv",rows);foreach(var go in voices)Destroy(go);voices.Clear();
        }
        limiter.bypassForVerification=false;File.WriteAllText("MixOutputEvidence/ClippedComparisonDone.txt","DONE");Destroy(gameObject);
    }
    void OnDestroy(){if(limiter)limiter.bypassForVerification=false;foreach(var go in voices)if(go)Destroy(go);}
}
