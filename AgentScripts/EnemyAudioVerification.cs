using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(500)]
public sealed class EnemyAudioVerification:MonoBehaviour
{
    StageManager stage;readonly List<string> log=new List<string>();readonly float[] output=new float[2048];bool measure;float peak,error;double squares;int sampleCount;GameObject cover,probe;
    public static string Run(){new GameObject("Enemy audio verification temporary").AddComponent<EnemyAudioVerification>();return "Started";}
    void Check(string s,bool ok,string d=""){log.Add((ok?"PASS ":"FAIL ")+s+" "+d);File.WriteAllLines("Logs/WeaponAudio/EnemyChecks.txt",log);}
    void Meter(){peak=0;squares=0;sampleCount=0;measure=true;}
    void Update(){if(!measure)return;for(int c=0;c<2;c++){AudioListener.GetOutputData(output,c);foreach(float x in output){peak=Mathf.Max(peak,Mathf.Abs(x));squares+=(double)x*x;sampleCount++;}}}
    void LateUpdate(){if(!stage)return;foreach(var h in stage.enemies){var ai=h.GetComponent<EnemyAI>();if(ai.LastShotFrame==Time.frameCount)error=Mathf.Max(error,Vector3.Distance(ai.LastShotOrigin,ai.muzzle.position));}}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    IEnumerator Reset()
    {
        stage=FindAnyObjectByType<StageManager>();if(stage.IsPlaying)stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);var old=stage;stage.RestartStage();while((stage=FindAnyObjectByType<StageManager>())==old)yield return null;yield return null;
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();yield return Wait(.4f);
    }
    void Place(EnemyHealth h,Vector3 p){var nav=h.GetComponent<NavMeshAgent>();nav.enabled=true;nav.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-h.transform.position,Vector3.up));Physics.SyncTransforms();}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);yield return Reset();
        int index=0;
        foreach(var h in stage.enemies)
        {
            var ai=h.GetComponent<EnemyAI>();var a=h.GetComponent<EnemyWeaponAudio>();var fx=h.GetComponent<WeaponCombatEffects>();var nav=h.GetComponent<NavMeshAgent>();var original=h.transform.position;
            Place(h,new Vector3(-28,.05f,-35));int before=ai.TotalShots,plays=a.ShotPlays,flashes=fx.MuzzleBursts,hits=fx.CharacterBursts;float hp=stage.player.CurrentHealth;bool sameFrame=false,trace=false;
            Action<double> shot=t=>{sameFrame=a.LastShotFrame==Time.frameCount;trace=ai.tracer.enabled;};ai.ShotDischarged+=shot;Meter();ai.enabled=true;float deadline=Time.realtimeSinceStartup+4;while(a.ShotPlays==plays&&Time.realtimeSinceStartup<deadline)yield return null;yield return Wait(.2f);
            Check("Enemy "+index+" actual shot audio/flash/damage",a.ShotPlays==plays+1&&ai.TotalShots==before+1&&fx.MuzzleBursts==flashes+1&&fx.CharacterBursts==hits+1&&hp-stage.player.CurrentHealth==10&&sameFrame&&trace&&a.shotSource.isPlaying);
            Check("Enemy "+index+" rendered PCM",peak>.001f,"peak="+peak);measure=false;ai.enabled=false;ai.ShotDischarged-=shot;nav.Warp(original);index++;yield return Wait(.1f);
        }
        yield return Reset();var first=stage.enemies[0];var enemy=first.GetComponent<EnemyAI>();var sound=first.GetComponent<EnemyWeaponAudio>();Place(first,new Vector3(-28,.05f,-35));var times=new List<double>();enemy.ShotDischarged+=t=>times.Add(t);enemy.enabled=true;
        float until=Time.realtimeSinceStartup+5;while(times.Count<2&&Time.realtimeSinceStartup<until)yield return null;Check("Attack interval and values preserved",times.Count==2&&times[1]-times[0]>=.999&&times[1]-times[0]<1.15&&enemy.Stats.attackDamage==10&&enemy.Stats.attackRange==8,"interval="+(times.Count==2?times[1]-times[0]:-1));enemy.enabled=false;yield return Wait(.5f);
        cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.transform.position=enemy.muzzle.position;cover.transform.localScale=Vector3.one*.15f;Physics.SyncTransforms();int n=sound.ShotPlays;enemy.enabled=true;yield return Wait(1.3f);Check("Blocked muzzle has no audio",sound.ShotPlays==n);enemy.enabled=false;Destroy(cover);cover=null;
        first.TakeDamage(1000,first.transform.position,Vector3.forward);enemy.enabled=true;yield return Wait(1.1f);Check("Dead enemy no new audio",sound.ShotPlays==n&&!sound.shotSource.isPlaying);
        yield return Reset();var frameCounts=new Dictionary<int,int>();int count=0;
        for(int i=0;i<7;i++){var h=stage.enemies[i];Place(h,new Vector3(-31+i,.05f,-35));var ai=h.GetComponent<EnemyAI>();ai.ShotDischarged+=t=>{count++;if(!frameCounts.ContainsKey(Time.frameCount))frameCounts[Time.frameCount]=0;frameCounts[Time.frameCount]++;};ai.enabled=true;}
        Meter();until=Time.realtimeSinceStartup+5;while(count<7&&Time.realtimeSinceStartup<until)yield return null;yield return Wait(.25f);
        Check("Seven simultaneous voices",count==7&&frameCounts.Values.Max()==7&&stage.enemies.All(h=>h.GetComponent<EnemyWeaponAudio>().ShotPlays==1&&h.GetComponent<EnemyWeaponAudio>().shotSource.isPlaying),"sameFrame="+frameCounts.Values.Max());
        Check("Volley output has headroom",peak>0&&peak<.95f,"peak="+peak+", rms="+Math.Sqrt(squares/Math.Max(1,sampleCount))+", gain="+stage.enemies[0].GetComponent<EnemyWeaponAudio>().mixGain);measure=false;
        Check("Post-pose muzzle zero cm",error==0,"cm="+error*100);
        stage.player.TakeDamage(1000,stage.player.AimPosition,Vector3.forward);int stopped=count;yield return Wait(1.2f);Check("Game over stops new and active audio",count==stopped&&stage.enemies.All(h=>!h.GetComponent<EnemyWeaponAudio>().shotSource.isPlaying&&!h.GetComponent<EnemyAI>().tracer.enabled));
        yield return Reset();first=stage.enemies[0];Place(first,new Vector3(-28,.05f,-35));enemy=first.GetComponent<EnemyAI>();sound=first.GetComponent<EnemyWeaponAudio>();enemy.enabled=true;until=Time.realtimeSinceStartup+4;while(sound.ShotPlays==0&&Time.realtimeSinceStartup<until)yield return null;Check("Restart one audio per first shot",sound.ShotPlays==1&&stage.player.CurrentHealth==90);enemy.enabled=false;yield return Wait(.2f);
        // Isolated acoustic probe using authored settings; this does not invoke an AI attack.
        probe=new GameObject("Distance audio probe temporary");var source=probe.AddComponent<AudioSource>();source.playOnAwake=false;source.volume=sound.volume;source.spatialBlend=1;source.minDistance=sound.minDistance;source.maxDistance=sound.maxDistance;source.rolloffMode=sound.rolloff;source.dopplerLevel=0;
        var levels=new List<float>();foreach(float distance in new[]{3f,12f,24f,26f})
        {
            var listener=FindAnyObjectByType<AudioListener>();probe.transform.position=listener.transform.position+listener.transform.forward*distance;yield return Wait(.1f);Meter();source.PlayOneShot(sound.shotClip,sound.mixGain);yield return Wait(.45f);levels.Add(peak);measure=false;source.Stop();yield return Wait(.1f);
        }
        Check("3D distance rolloff measured",levels[0]>.001f&&levels[0]>levels[1]&&levels[1]>levels[2]&&levels[3]<.00001f,"3/12/24/26m peaks="+string.Join(",",levels));
        Check("Inspector defaults",sound.volume==.6f&&sound.minDistance==3&&sound.maxDistance==25&&sound.shotSource.spatialBlend==1);
        Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(cover)Destroy(cover);if(probe)Destroy(probe);}
}
