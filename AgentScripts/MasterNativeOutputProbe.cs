using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
public sealed class MasterNativeOutputProbe:MonoBehaviour
{
    public static string Run(){new GameObject("Temporary native output probe").AddComponent<MasterNativeOutputProbe>();return "Started native output waveform probe";}
    IEnumerator Start(){
        var l=FindAnyObjectByType<MasterOutputLimiter>();foreach(var a in FindObjectsByType<EnemyAI>())a.enabled=false;foreach(var f in FindObjectsByType<CharacterFootstepAudio>())f.enabled=false;foreach(var s in FindObjectsByType<AudioSource>())s.Stop();
        var source=gameObject.AddComponent<AudioSource>();source.spatialBlend=0;source.playOnAwake=false;source.loop=true;
        var clip=AudioClip.Create("Temporary 1kHz reference",48000,2,48000,false);var d=new float[96000];for(int i=0;i<48000;i++)d[i*2]=d[i*2+1]=.6f*(float)Math.Sin(i*2*Math.PI*1000/48000);clip.SetData(d,0);source.clip=clip;
        var rows=new List<string>();foreach(bool bypass in new[]{true,false}){
            l.bypassForVerification=bypass;source.Stop();yield return new WaitForSecondsRealtime(.5f);l.ResetMeters();source.PlayOneShot(clip);source.PlayOneShot(clip);yield return new WaitForSecondsRealtime(.3f);
            var buffer=new float[2048];AudioListener.GetOutputData(buffer,0);float peak=0;double squares=0;int rail=0,longest=0,run=0;
            for(int i=0;i<buffer.Length;i++){peak=Math.Max(peak,Math.Abs(buffer[i]));squares+=(double)buffer[i]*buffer[i];if(Math.Abs(buffer[i])>=.99999f)rail++;if(i>0&&Math.Abs(buffer[i])>.1f&&Math.Abs(buffer[i]-buffer[i-1])<.000001f)run++;else run=0;longest=Math.Max(longest,run+1);}
            var m=l.ReadMeters();rows.Add("bypass="+bypass+" rawPeak="+m.inputPeak+" listenerPeak="+peak+" listenerRms="+Math.Sqrt(squares/buffer.Length)+" railSamples="+rail+" longestFlatRun="+longest+" gain="+m.minimumGain);File.WriteAllLines("MixOutputEvidence/NativeSine.txt",rows);
        }source.Stop();l.bypassForVerification=false;Destroy(clip);Destroy(gameObject);
    }
}
