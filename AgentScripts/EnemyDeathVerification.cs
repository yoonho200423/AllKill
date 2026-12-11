using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class EnemyDeathVerification:MonoBehaviour
{
 readonly List<string> results=new List<string>(); StageManager stage; Mouse mouse;
 public static string Run(){var g=new GameObject("Death verification temporary");DontDestroyOnLoad(g);g.AddComponent<EnemyDeathVerification>();return "Started";}
 void Check(string n,bool b,string detail=""){results.Add((b?"PASS ":"FAIL ")+n+" "+detail);System.IO.File.WriteAllLines("Logs/EnemyDeath/PlayMode.txt",results);}
 IEnumerator Until(Func<bool> p,float t=5){float end=Time.realtimeSinceStartup+t;while(!p()&&Time.realtimeSinceStartup<end)yield return null;}
 void MovePlayer(Vector3 p){var c=stage.player.GetComponent<CharacterController>();c.enabled=false;stage.player.transform.position=p;c.enabled=true;Physics.SyncTransforms();}
 void Warp(EnemyHealth h,Vector3 p){var n=h.GetComponent<NavMeshAgent>();n.enabled=true;n.Warp(p);h.transform.rotation=Quaternion.Euler(0,180,0);Physics.SyncTransforms();}
 void Pointer(Vector2 p,bool fire=false){var s=new MouseState{position=p};if(fire)s=s.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,s);}
 Camera PlayerCamera=>stage.player.GetComponent<PlayerMovement>().cameraRig.GetComponent<Camera>();
 Vector3[] Skin(EnemyHealth h){var m=new Mesh();h.GetComponentInChildren<SkinnedMeshRenderer>().BakeMesh(m);var v=m.vertices;Destroy(m);return v;}
 void Capture(EnemyHealth h,string name){var g=new GameObject("Death inspection temporary");var c=g.AddComponent<Camera>();c.enabled=false;c.fieldOfView=38;c.nearClipPlane=.02f;c.transform.position=h.transform.position+new Vector3(2,2.5f,-3);c.transform.LookAt(h.transform.position+new Vector3(0,.4f,.3f));var rt=new RenderTexture(1280,900,24);var t=new Texture2D(1280,900,TextureFormat.RGB24,false);var old=RenderTexture.active;c.targetTexture=rt;c.Render();RenderTexture.active=rt;t.ReadPixels(new Rect(0,0,1280,900),0,0);t.Apply();System.IO.File.WriteAllBytes("Logs/EnemyDeath/"+name+".png",t.EncodeToPNG());RenderTexture.active=old;rt.Release();Destroy(rt);Destroy(t);Destroy(g);}
 IEnumerator KillAndObserve(EnemyHealth h,string scenario,bool alreadyDead=false)
 {
  var d=h.GetComponent<EnemyDeathAnimation>();var ai=h.GetComponent<EnemyAI>();var p=h.GetComponent<EnemyPistolPose>();var r=h.transform.position;var q=h.transform.rotation;var gunParent=p.weaponSocket.parent;int shots=ai.TotalShots;int remaining=stage.RemainingEnemies;var alive=Skin(h);
  if(!alreadyDead)ai.enabled=true; if(!alreadyDead)h.TakeDamage(1000,r,Vector3.forward);
  Check(scenario+" immediate death, AI/NavMesh/Collider and count",h.IsDead&&ai.State==EnemyAI.AIState.Dead&&!h.GetComponent<NavMeshAgent>().enabled&&h.GetComponentsInChildren<Collider>().All(c=>!c.enabled)&&d.Started&&!d.Finished&&(alreadyDead||stage.RemainingEnemies==remaining-1));
  float maxLift=0,minBody=100,minGun=100;int frames=0;
  while(!d.Finished&&frames<2000){yield return new WaitForEndOfFrame();maxLift=Mathf.Max(maxLift,d.VisualLift);minBody=Mathf.Min(minBody,d.BodyClearance);minGun=Mathf.Min(minGun,d.GunClearance);frames++;if(frames==70)Capture(h,scenario+"_fall");}
  yield return new WaitForEndOfFrame();Capture(h,scenario+"_final");var corpse=Skin(h);int changed=alive.Zip(corpse,Vector3.Distance).Count(x=>x>.001f);
  Check(scenario+" actual full body skin, one completion and retained weapon",d.Finished&&d.PlayCount==1&&changed>1000&&p.weaponSocket.parent==gunParent&&h.GetComponentInChildren<SkinnedMeshRenderer>().enabled,$"vertices={changed}; frames={frames}; liftMaxCm={maxLift*100:F3}; bodyMinCm={minBody*100:F3}; gunMinCm={minGun*100:F3}");
  Check(scenario+" root fixed, no postdeath attack, IK/recoil/hit stopped",Vector3.Distance(r,h.transform.position)<.00001f&&Quaternion.Angle(q,h.transform.rotation)<.001f&&ai.TotalShots==shots&&!ai.tracer.enabled&&!h.GetComponent<EnemyPistolAnimation>().IsRecoiling&&!h.GetComponent<EnemyHitAnimation>().IsReacting&&minBody>=-.001f&&minGun>=-.001f);
  var bones=h.GetComponentInChildren<SkinnedMeshRenderer>().bones;var positions=bones.Select(b=>b.position).ToArray();var rotations=bones.Select(b=>b.rotation).ToArray();
  yield return new WaitForSeconds(2);var after=Skin(h);float drift=corpse.Zip(after,Vector3.Distance).Max();
  Check(scenario+" final bones and skin held for 2 seconds",drift<.00001f&&bones.Select((b,i)=>Vector3.Distance(b.position,positions[i])).Max()<.00001f&&bones.Select((b,i)=>Quaternion.Angle(b.rotation,rotations[i])).Max()<.05f&&!d.animator.enabled,$"skinDrift={drift}");
 }
 IEnumerator Start()
 {
  stage=FindAnyObjectByType<StageManager>();var initialId=stage.GetEntityId();stage.player.TakeDamage(1000,stage.player.transform.position,Vector3.forward);stage.RestartStage();yield return Until(()=>FindAnyObjectByType<StageManager>()!=null&&FindAnyObjectByType<StageManager>().GetEntityId()!=initialId);yield return new WaitForSeconds(.2f);stage=FindAnyObjectByType<StageManager>();mouse=InputSystem.AddDevice<Mouse>();foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
  Check("Seven valid nonlooping Humanoid Death02 references",stage.enemies.Length==7&&stage.enemies.All(h=>h.GetComponents<EnemyDeathAnimation>().Length==1&&h.GetComponent<EnemyDeathAnimation>().CanPlay&&!h.GetComponent<EnemyDeathAnimation>().deathClip.isLooping&&!h.GetComponent<EnemyDeathAnimation>().animator.applyRootMotion));
  MovePlayer(new Vector3(0,.05f,-42));var es=stage.enemies;var a=es[0];a.GetComponent<EnemyAI>().enabled=true;yield return Until(()=>a.GetComponent<NavMeshAgent>().velocity.magnitude>.2f,8);Check("Death starts during moving patrol",a.GetComponent<EnemyAI>().State==EnemyAI.AIState.Patrol&&a.GetComponent<NavMeshAgent>().velocity.magnitude>.2f);yield return KillAndObserve(a,"Patrol");
  var b=es[1];Warp(b,new Vector3(-28,.05f,-25));MovePlayer(new Vector3(-28,.05f,-38));b.GetComponent<EnemyAI>().enabled=true;yield return Until(()=>b.GetComponent<EnemyAI>().State==EnemyAI.AIState.Chase&&b.GetComponent<NavMeshAgent>().velocity.magnitude>2);Check("Death starts during running chase",b.GetComponent<EnemyAI>().State==EnemyAI.AIState.Chase&&b.GetComponent<NavMeshAgent>().velocity.magnitude>2);yield return KillAndObserve(b,"Chase");
  var c=es[2];Warp(c,new Vector3(-18,.05f,-30));MovePlayer(new Vector3(-18,.05f,-36));c.GetComponent<EnemyAI>().enabled=true;yield return Until(()=>c.GetComponent<EnemyPistolAnimation>().IsRecoiling);Check("Death starts during actual discharged recoil",c.GetComponent<EnemyPistolAnimation>().IsRecoiling&&c.GetComponent<EnemyAI>().TotalShots>0);yield return KillAndObserve(c,"Recoil");
  var e=es[3];e.GetComponent<EnemyAI>().enabled=true;e.TakeDamage(1,e.transform.position,Vector3.forward);yield return new WaitForSeconds(.15f);Check("Death starts during nonlethal hit reaction",e.GetComponent<EnemyHitAnimation>().IsReacting);yield return KillAndObserve(e,"HitReaction");
  var f=es[4];Warp(f,new Vector3(-8,.05f,-30));MovePlayer(new Vector3(-8,.05f,-38));yield return new WaitForSeconds(.5f);var rig=stage.player.GetComponent<PlayerMovement>().cameraRig;if(rig.CursorReleased){Pointer(PlayerCamera.pixelRect.center,true);yield return new WaitForSeconds(.1f);Pointer(PlayerCamera.pixelRect.center);yield return new WaitForSeconds(.2f);}
  f.GetComponent<EnemyAI>().enabled=true;var weapon=stage.player.GetComponent<PlayerWeapon>();int before=weapon.TotalShots;var times=new List<double>();Action<PlayerWeapon.ShotRecord> record=s=>times.Add(s.scheduledTime);weapon.ShotFired+=record;
  float end=Time.realtimeSinceStartup+4;while(!f.IsDead&&Time.realtimeSinceStartup<end){Pointer(PlayerCamera.WorldToScreenPoint(f.transform.position+Vector3.up),true);yield return null;}Pointer(Vector2.zero);weapon.ShotFired-=record;
  Check("Actual 5Hz rifle burst kills once",f.IsDead&&weapon.TotalShots-before==10&&times.Count==10&&times.Zip(times.Skip(1),(x,y)=>y-x).All(x=>Math.Abs(x-.2)<.00001),$"shots={weapon.TotalShots-before},HP={f.CurrentHealth}");
  if(f.IsDead)yield return KillAndObserve(f,"RifleBurst",true);else yield return KillAndObserve(f,"RifleFallback");
  before=weapon.TotalShots;end=Time.realtimeSinceStartup+1;var aim=PlayerCamera.WorldToScreenPoint(f.transform.position+Vector3.up);while(weapon.TotalShots==before&&Time.realtimeSinceStartup<end){Pointer(aim,true);yield return null;}Pointer(aim);yield return new WaitForEndOfFrame();
  Check("Shooting corpse causes no health change, hitmarker or second death",f.CurrentHealth==0&&f.GetComponent<EnemyDeathAnimation>().PlayCount==1&&!FindAnyObjectByType<HitMarkerUI>().IsVisible&&weapon.LastShot.collider?.GetComponentInParent<EnemyHealth>()!=f);
  var j=es[5];Warp(j,new Vector3(8,.05f,-30));MovePlayer(new Vector3(8,.05f,-36));var pending=j.gameObject.AddComponent<DeathPendingProbe>();j.GetComponent<EnemyAI>().enabled=true;yield return Until(()=>j.IsDead);Check("Same-frame queued attack cancelled before finalizer",pending.fired&&j.IsDead&&j.GetComponent<EnemyAI>().TotalShots==0);yield return KillAndObserve(j,"PendingShot",true);
  var k=es[6];yield return KillAndObserve(k,"FinalEnemy");k.died.Invoke();k.TakeDamage(1000,k.transform.position,Vector3.forward);Check("Duplicate death notification cannot replay or recount",k.GetComponent<EnemyDeathAnimation>().PlayCount==1&&stage.RemainingEnemies==0);
  Check("Seven retained corpses and immediate goal transition",stage.IsGoalReady&&stage.enemies.All(h=>h.IsDead&&h.GetComponent<EnemyDeathAnimation>().Finished)&&FindObjectsByType<EnemyHealth>().Length==7);
  MovePlayer(stage.goal.transform.position+Vector3.back*8);yield return new WaitForSeconds(.2f);MovePlayer(stage.goal.transform.position+Vector3.up*.1f);yield return new WaitForSeconds(.4f);Check("Physical goal entry clears with seven corpses",stage.IsCleared&&FindObjectsByType<EnemyHealth>().Length==7);
  var id=stage.GetEntityId();stage.RestartStage();yield return Until(()=>FindAnyObjectByType<StageManager>()!=null&&FindAnyObjectByType<StageManager>().GetEntityId()!=id);yield return new WaitForSeconds(.3f);stage=FindAnyObjectByType<StageManager>();
  Check("Restart restores seven live enemies, one Animator/IK/death component each",stage.RemainingEnemies==7&&stage.enemies.All(h=>h.CurrentHealth==100&&!h.GetComponent<EnemyDeathAnimation>().Started&&h.GetComponent<EnemyDeathAnimation>().PlayCount==0&&h.GetComponentsInChildren<Animator>().Length==1&&h.GetComponents<EnemyPistolPose>().Length==1&&h.GetComponents<EnemyDeathAnimation>().Length==1));
  foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;var fresh=stage.enemies[0];fresh.GetComponent<EnemyAI>().enabled=true;fresh.TakeDamage(1000,fresh.transform.position,Vector3.forward);stage.player.TakeDamage(1000,stage.player.transform.position,Vector3.forward);yield return new WaitForSeconds(2);
  Check("GAME OVER during death finishes corpse and leaves zero tracers",stage.State==StageManager.StageState.PlayerDead&&fresh.GetComponent<EnemyDeathAnimation>().Finished&&fresh.GetComponent<EnemyDeathAnimation>().PlayCount==1&&stage.enemies.All(h=>!h.GetComponent<EnemyAI>().tracer.enabled));
  id=stage.GetEntityId();stage.RestartStage();yield return Until(()=>FindAnyObjectByType<StageManager>()!=null&&FindAnyObjectByType<StageManager>().GetEntityId()!=id);yield return new WaitForSeconds(.3f);stage=FindAnyObjectByType<StageManager>();Check("GAME OVER restart resets all death presentation",stage.RemainingEnemies==7&&stage.enemies.All(h=>!h.IsDead&&!h.GetComponent<EnemyDeathAnimation>().Started&&h.GetComponent<EnemyDeathAnimation>().animator.enabled));
  InputSystem.RemoveDevice(mouse);mouse=null;Check("Completed",true);
 }
 void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);}
}
[DefaultExecutionOrder(250)] public sealed class DeathPendingProbe:MonoBehaviour
{
 public bool fired;
 void LateUpdate(){if(fired)return;var a=GetComponent<EnemyAI>();var field=typeof(EnemyAI).GetField("pendingShotFrame",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);if((int)field.GetValue(a)==Time.frameCount){fired=true;GetComponent<EnemyHealth>().TakeDamage(1000,transform.position,Vector3.forward);}}
}


