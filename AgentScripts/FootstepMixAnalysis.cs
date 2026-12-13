using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
public static class FootstepMixAnalysis {
    public static string Run(){
        var r=UnityEngine.Object.FindAnyObjectByType<PlayerWeaponAudio>();var e=UnityEngine.Object.FindAnyObjectByType<EnemyWeaponAudio>();var h=r.GetComponent<DamageImpactAudio>();var f=r.GetComponent<CharacterFootstepAudio>();
        var clips=new List<AudioClip>{r.shotClip};var gains=new List<double>{r.shotVolume*r.mixGain};
        for(int i=0;i<7;i++){clips.Add(e.shotClip);gains.Add(e.volume*e.mixGain);clips.Add(h.clip);gains.Add(h.volume*h.gain);}
        for(int i=0;i<8;i++){clips.Add(f.clips[i%5]);gains.Add(i==0?.45:.35);}
        double[] baseline=null;var output=new double[44100*3];var rows=new List<string>();
        for(int k=0;k<clips.Count;k++){
            var c=clips[k];var d=new float[c.samples*c.channels];if(!c.GetData(d,0))throw new Exception("Cannot read PCM");
            for(int n=0;n<output.Length/2;n++){
                double position=n*(double)c.frequency/44100;int x=(int)position;if(x>=c.samples)break;
                for(int ch=0;ch<2;ch++){int channel=Math.Min(ch,c.channels-1);double a=d[x*c.channels+channel],b=d[Math.Min(x+1,c.samples-1)*c.channels+channel];output[n*2+ch]+=(a+(b-a)*(position-x))*gains[k];}
            }
            if(k==14)baseline=(double[])output.Clone();if(k==14||k==22)rows.Add("steps="+(k==22)+" raw preclip PCM peak="+output.Max(x=>Math.Abs(x))+" RMS="+Math.Sqrt(output.Sum(x=>x*x)/output.Length)+" samplesAbove1Percent="+100.0*output.Count(x=>Math.Abs(x)>=1)/output.Length);
        }
                double worst=0,worstPercent=0;int worstOffset=0;
        for(int offset=-11025;offset<=11025;offset+=441){double peak=0;int clipped=0;for(int i=0;i<output.Length;i++){int j=i-offset*2;double v=baseline[i]+(j>=0&&j<output.Length?output[j]-baseline[j]:0);peak=Math.Max(peak,Math.Abs(v));if(Math.Abs(v)>=1)clipped++;}if(peak>worst){worst=peak;worstOffset=offset;}worstPercent=Math.Max(worstPercent,100.0*clipped/output.Length);}
        rows.Add("Footstep timing sweep +/-250ms in 10ms increments: worst rawPeak="+worst+", atOffsetMs="+worstOffset/44.1+", maximumAbove1Percent="+worstPercent);
        File.WriteAllLines("FootstepEvidence/PreclipMix.txt",rows);return string.Join("\n",rows);
    }
}
