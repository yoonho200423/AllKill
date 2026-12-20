#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
public sealed class PauseAudioVerification : MonoBehaviour
{
    IEnumerator Start()
    {
        var pause=FindAnyObjectByType<PauseMenu>(); if(pause!=null)pause.Resume();
        foreach(var s in FindObjectsByType<AudioSource>())s.Stop();
        var go=new GameObject("Audio measurement fixture"); var src=go.AddComponent<AudioSource>();
        var clip=AudioClip.Create("Verification sine",48000,1,48000,false); var data=new float[48000];
        for(int i=0;i<data.Length;i++)data[i]=.1f*Mathf.Sin(2*Mathf.PI*1000*i/48000);
        clip.SetData(data,0); src.clip=clip; src.loop=true; src.spatialBlend=0; GameSoundSettings.Register(src); src.Play();
        File.WriteAllText("Logs/PauseAudioSignal.txt","Actual AudioSource.GetOutputData measurement; synthetic test signal, not listening.\n");
        foreach(float gain in new[]{1f,.5f,0f,1f})
        {
            GameSoundSettings.SetMaster(1); GameSoundSettings.SetSfx(gain); yield return new WaitForSecondsRealtime(.4f);
            var samples=new float[4096]; src.GetOutputData(samples,0); double sum=0; float peak=0;
            foreach(float v in samples){sum+=v*v;peak=Mathf.Max(peak,Mathf.Abs(v));}
            double rms=System.Math.Sqrt(sum/samples.Length);
            File.AppendAllText("Logs/PauseAudioSignal.txt",$"SFX {gain} RMS={rms:F8} peak={peak:F8}\n");
        }
        src.Stop(); Destroy(go); Destroy(clip); GameSoundSettings.SetMaster(.4f);GameSoundSettings.SetSfx(.7f);
        File.AppendAllText("Logs/PauseAudioSignal.txt","COMPLETE\n");
    }
}
#endif
