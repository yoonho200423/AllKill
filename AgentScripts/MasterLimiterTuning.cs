using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
public static class MasterLimiterTuning
{
    public static string Run(){
        var r=UnityEngine.Object.FindAnyObjectByType<PlayerWeaponAudio>();var e=UnityEngine.Object.FindAnyObjectByType<EnemyWeaponAudio>();var h=r.GetComponent<DamageImpactAudio>();var eh=e.GetComponent<DamageImpactAudio>();var f=r.GetComponent<CharacterFootstepAudio>();
        var clips=new List<AudioClip>{r.shotClip,eh.clip};var gains=new List<double>{r.shotVolume*r.mixGain,eh.volume*eh.gain};var offsets=new List<double>{0,0};
        for(int i=0;i<7;i++){clips.Add(e.shotClip);gains.Add(e.volume*e.mixGain);offsets.Add(0);clips.Add(h.clip);gains.Add(h.volume*h.gain);offsets.Add(0);}
        for(int i=0;i<8;i++){clips.Add(f.clips[i%5]);gains.Add(i==0?.45:.35);offsets.Add(.03);}
        var input=new float[48000*3*2];
        for(int k=0;k<clips.Count;k++){var c=clips[k];var d=new float[c.samples*c.channels];c.GetData(d,0);for(int n=(int)(offsets[k]*48000);n<input.Length/2;n++){double pos=(n-offsets[k]*48000)*c.frequency/48000;int x=(int)pos;if(x>=c.samples)break;for(int ch=0;ch<2;ch++){int channel=Math.Min(ch,c.channels-1);double a=d[x*c.channels+channel],b=d[Math.Min(x+1,c.samples-1)*c.channels+channel];input[n*2+ch]+=(float)((a+(b-a)*(pos-x))*gains[k]);}}}
        var rows=new List<string>{"lookaheadMs,releaseMs,peak,minGain,maxGainStep,reducedMs,outputRms,overCeiling"};
        foreach(float delay in new[]{1f,3f,5f,10f})foreach(float release in new[]{40f,80f,160f}){var output=(float[])input.Clone();var dsp=new MasterOutputLimiter.LookaheadGainStage(48000,delay,release,.89f);var m=new MasterOutputLimiter.Meter{minimumGain=1};dsp.Process(output,2,false,ref m);rows.Add(delay+","+release+","+m.outputPeak+","+m.minimumGain+","+m.maximumGainStep+","+m.reducedFrames/48.0+","+Math.Sqrt(m.outputSquares/m.samples)+","+m.outputOverCeiling);}
        File.WriteAllLines("MixOutputEvidence/Tuning.csv",rows);return string.Join("\n",rows);
    }
}
