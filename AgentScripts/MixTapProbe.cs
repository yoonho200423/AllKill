using System;
using System.IO;
using System.Linq;
using System.Collections;
using UnityEngine;
public sealed class MixTapProbe:MonoBehaviour
{
    public float peak;public long above,samples;public double squares;public int callbacks;
    void OnAudioFilterRead(float[] data,int channels){callbacks++;foreach(var x in data){peak=Math.Max(peak,Math.Abs(x));if(Math.Abs(x)>=1)above++;squares+=(double)x*x;samples++;}}
    public static string Run(){var l=UnityEngine.Object.FindAnyObjectByType<AudioListener>();l.gameObject.AddComponent<MixTapProbe>().StartCoroutine(Test());return "Started listener tap";}
    static IEnumerator Test(){
        foreach(var a in UnityEngine.Object.FindObjectsByType<EnemyAI>())a.enabled=false;
        foreach(var s in UnityEngine.Object.FindObjectsByType<AudioSource>())s.Stop();
        var tap=UnityEngine.Object.FindAnyObjectByType<MixTapProbe>();var go=new GameObject("Temporary output probe");var src=go.AddComponent<AudioSource>();src.playOnAwake=false;src.spatialBlend=0;
        var c=AudioClip.Create("Temporary known sine",48000,2,48000,false);var d=new float[96000];for(int n=0;n<48000;n++)d[n*2]=d[n*2+1]=.6f*(float)Math.Sin(2*Math.PI*1000*n/48000);c.SetData(d,0);
        yield return new WaitForSecondsRealtime(.2f);src.PlayOneShot(c);src.PlayOneShot(c);float listenerPeak=0;long clipped=0,count=0;var buffer=new float[2048];float end=Time.realtimeSinceStartup+1.1f;
        while(Time.realtimeSinceStartup<end){AudioListener.GetOutputData(buffer,0);foreach(var x in buffer){listenerPeak=Math.Max(listenerPeak,Math.Abs(x));if(Math.Abs(x)>=.99999f)clipped++;count++;}yield return null;}
        var result="Listener filter callbacks="+tap.callbacks+" rawPeak="+tap.peak+" rawAbove1="+tap.above+" samples="+tap.samples+" GetOutputDataPeak="+listenerPeak+" atRail="+clipped+" sampled="+count;
        File.WriteAllText("MixOutputEvidence/TapProbe.txt",result);Destroy(go);Destroy(c);Destroy(tap);
    }
}
