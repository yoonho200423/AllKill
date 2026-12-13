using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
public sealed class DeathAudioFinalChecks:MonoBehaviour
{
 StageManager stage;List<string> checks=new List<string>();
 public static string Run(){new GameObject("Temporary final death checks").AddComponent<DeathAudioFinalChecks>();return "Started";}
 void Check(string name,bool ok,string detail=""){checks.Add((ok?"PASS ":"FAIL ")+name+" "+detail);File.WriteAllLines("DeathAudioEvidence/FinalChecks.txt",checks);}
 IEnumerator Reset(){var op=SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);while(!op.isDone)yield return null;yield return null;stage=FindAnyObjectByType<StageManager>();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;yield return new WaitForSecondsRealtime(.2f);}
 void KillAll(){foreach(var e in stage.enemies)e.TakeDamage(1000,e.transform.position,Vector3.forward);}
 IEnumerator Start(){DontDestroyOnLoad(gameObject);yield return Reset();var e=stage.enemies[0];var d=e.GetComponent<CharacterDeathAudio>();var listener=FindAnyObjectByType<AudioListener>();d.voiceSource.mute=true;var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=e.transform.position+Vector3.back*2;cc.enabled=true;yield return null;e.TakeDamage(1000,e.transform.position,Vector3.forward);float peak=0;double sum=0;long count=0;float[] buffer=new float[1024];float end=Time.realtimeSinceStartup+1.5f;while(Time.realtimeSinceStartup<end){for(int c=0;c<2;c++){d.bodyImpactSource.GetOutputData(buffer,c);foreach(float x in buffer){peak=Mathf.Max(peak,Mathf.Abs(x));sum+=(double)x*x;count++;}}yield return null;}Check("Full body impact PCM",peak>0&&d.BodyImpactPlays==1,"peak="+peak+", rms="+Math.Sqrt(sum/count));
 yield return Reset();KillAll();stage.RequestGoalEntry(stage.goal,stage.player);stage.player.TakeDamage(1000,stage.player.AimPosition,Vector3.forward);yield return new WaitForSecondsRealtime(.4f);Check("Same-frame death overrides goal",stage.State==StageManager.StageState.PlayerDead);Check("Seven bodies and player voice survive GameOver",stage.enemies.All(x=>x.GetComponent<CharacterDeathAudio>().BodyImpactPlays==1)&&stage.player.GetComponent<CharacterDeathAudio>().voiceSource.isPlaying);
 yield return Reset();KillAll();stage.RequestGoalEntry(stage.goal,stage.player);yield return new WaitForSecondsRealtime(.4f);Check("StageClear preserves seven death voices and impacts",stage.State==StageManager.StageState.Cleared&&stage.enemies.All(x=>{var a=x.GetComponent<CharacterDeathAudio>();return a.VoicePlays==1&&a.BodyImpactPlays==1&&a.voiceSource.isPlaying;}));yield return new WaitForSecondsRealtime(1.2f);Check("StageClear voices end naturally",stage.enemies.All(x=>!x.GetComponent<CharacterDeathAudio>().voiceSource.isPlaying&&!x.GetComponent<CharacterDeathAudio>().bodyImpactSource.isPlaying));Check("DONE",true);Destroy(gameObject);}
}
