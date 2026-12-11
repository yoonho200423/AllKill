using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
[DefaultExecutionOrder(320)] public sealed class EnemyDeathFinalCheck:MonoBehaviour
{
 StageManager s; readonly List<string> lines=new List<string>();int aligned;float error;
 public static string Run(){var g=new GameObject("Death final check temporary");DontDestroyOnLoad(g);g.AddComponent<EnemyDeathFinalCheck>();return "Started";}
 void Check(string n,bool ok,string data=""){lines.Add((ok?"PASS ":"FAIL ")+n+" "+data);System.IO.File.WriteAllLines("Logs/EnemyDeath/FinalPlayMode.txt",lines);}
 void Move(Vector3 p){var c=s.player.GetComponent<CharacterController>();c.enabled=false;s.player.transform.position=p;c.enabled=true;Physics.SyncTransforms();}
 void LateUpdate(){if(s==null)return;foreach(var h in s.enemies){var a=h.GetComponent<EnemyAI>();if(!h.IsDead&&a.LastShotFrame==Time.frameCount){aligned++;error=Mathf.Max(error,Vector3.Distance(a.LastShotOrigin,a.muzzle.position));if(a.tracer.enabled)error=Mathf.Max(error,Vector3.Distance(a.tracer.GetPosition(0),a.muzzle.position));}}}
 IEnumerator Start()
 {
  s=FindAnyObjectByType<StageManager>();var id=s.GetEntityId();s.player.TakeDamage(1000,s.player.transform.position,Vector3.forward);s.RestartStage();while(FindAnyObjectByType<StageManager>()==null||FindAnyObjectByType<StageManager>().GetEntityId()==id)yield return null;s=FindAnyObjectByType<StageManager>();yield return null;
  foreach(var h in s.enemies)h.GetComponent<EnemyAI>().enabled=false;
  var first=s.enemies.First(h=>h.name=="Enemy_A1");var ai=first.GetComponent<EnemyAI>();var n=first.GetComponent<NavMeshAgent>();n.Warp(new Vector3(-28,.05f,-30));first.transform.rotation=Quaternion.Euler(0,180,0);Move(new Vector3(-28,.05f,-36));ai.enabled=true;first.TakeDamage(new DamageInfo(s.player.transform,1,first.transform.position,Vector3.forward,s.player.transform.position));
  var times=new List<double>();Action<double> shot=t=>times.Add(t);ai.ShotDischarged+=shot;float before=s.player.CurrentHealth;float end=Time.realtimeSinceStartup+5;while(times.Count<3&&Time.realtimeSinceStartup<end)yield return null;ai.ShotDischarged-=shot;
  Check("Alive attack remains 1 second / 10 damage with zero muzzle and tracer error",times.Count==3&&times.Zip(times.Skip(1),(x,y)=>y-x).All(d=>d>=.999&&d<1.05)&&before-s.player.CurrentHealth==30&&aligned>=3&&error==0,$"shots={times.Count},damage={before-s.player.CurrentHealth},aligned={aligned},errorCm={error*100},intervals={string.Join(",",times.Zip(times.Skip(1),(x,y)=>y-x))}");
  ai.enabled=false;Move(new Vector3(0,.05f,-43));var turn=s.enemies.First(h=>h.name=="Enemy_B1");turn.GetComponent<EnemyAI>().enabled=true;var q=turn.transform.rotation;end=Time.realtimeSinceStartup+8;while(Quaternion.Angle(q,turn.transform.rotation)<10&&Time.realtimeSinceStartup<end)yield return null;
  Check("Rotation death setup uses actual patrol turning",Quaternion.Angle(q,turn.transform.rotation)>=10,$"yawChange={Quaternion.Angle(q,turn.transform.rotation)}");
  foreach(var h in s.enemies){h.GetComponent<EnemyAI>().enabled=true;h.TakeDamage(1000,h.transform.position,Vector3.forward);}
  Check("Seven same-frame deaths immediately set goal before clips finish",s.RemainingEnemies==0&&s.IsGoalReady&&s.enemies.All(h=>h.GetComponent<EnemyDeathAnimation>().Started&&!h.GetComponent<EnemyDeathAnimation>().Finished));
  yield return new WaitForEndOfFrame();Check("HUD count reflects zero on next render",FindAnyObjectByType<StageHUD>().CountText.Contains("00 / 07"),FindAnyObjectByType<StageHUD>().CountText);
  var cameraObject=new GameObject("Death Game View inspection temporary");var camera=cameraObject.AddComponent<Camera>();camera.depth=100;camera.fieldOfView=38;camera.transform.position=first.transform.position+new Vector3(2,2.5f,-3);camera.transform.LookAt(first.transform.position+new Vector3(0,.4f,.3f));
  yield return new WaitForSeconds(.32f);ScreenCapture.CaptureScreenshot("Logs/EnemyDeath/GameView_Falling.png");yield return new WaitForSeconds(.7f);ScreenCapture.CaptureScreenshot("Logs/EnemyDeath/GameView_Corpse.png");
  Check("Seven simultaneous clips finish independently, stop AI and retain guns",s.enemies.All(h=>h.GetComponent<EnemyDeathAnimation>().Finished&&h.GetComponent<EnemyDeathAnimation>().PlayCount==1&&h.GetComponent<EnemyAI>().State==EnemyAI.AIState.Dead&&!h.GetComponent<NavMeshAgent>().enabled&&h.GetComponent<EnemyPistolPose>().weaponSocket.parent.name=="RightHand"));
  Check("Runtime has no Missing Script or missing presentation references",s.enemies.All(h=>h.GetComponentsInChildren<Transform>(true).All(t=>t.GetComponents<Component>().All(c=>c!=null))&&h.GetComponent<EnemyDeathAnimation>().deathClip!=null&&h.GetComponent<EnemyHitAnimation>().motion!=null&&h.GetComponent<EnemyPistolAnimation>().shooting!=null&&h.GetComponent<EnemyPistolPose>().animator.runtimeAnimatorController!=null));
  yield return new WaitForSeconds(2);Check("Seven corpses persist together with zero tracers",s.enemies.All(h=>h!=null&&h.IsDead&&!h.GetComponent<EnemyDeathAnimation>().animator.enabled&&!h.GetComponent<EnemyAI>().tracer.enabled));Destroy(cameraObject);Check("Completed",true);
 }
}



