using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(320)]
public sealed class EnemyHitVerification:MonoBehaviour
{
 readonly List<string> results=new List<string>();
 StageManager stage;EnemyHealth target;Mouse mouse;Camera inspect;
 float maxShotError,maxTracerError,maxReach,maxWrist;int alignedShots;
 bool observe=true;
 public static string Run(){var g=new GameObject("Enemy hit verification temporary");DontDestroyOnLoad(g);g.AddComponent<EnemyHitVerification>();return "Started";}
 void Check(string name,bool ok,string detail=""){results.Add((ok?"PASS ":"FAIL ")+name+" "+detail);System.IO.File.WriteAllLines("Logs/EnemyHit/PlayMode.txt",results);}
 IEnumerator Until(Func<bool> p,float seconds){float end=Time.realtimeSinceStartup+seconds;while(!p()&&Time.realtimeSinceStartup<end)yield return null;}
 void Pointer(Vector2 p,bool fire=false){var state=new MouseState{position=p};if(fire)state=state.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,state);}
 void MovePlayer(Vector3 p){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
 void Warp(EnemyHealth h,Vector3 p,Quaternion r){var n=h.GetComponent<NavMeshAgent>();if(!n.enabled)n.enabled=true;n.Warp(p);h.transform.rotation=r;Physics.SyncTransforms();}
 Camera PlayerCamera=>stage.player.GetComponent<PlayerMovement>().cameraRig.GetComponent<Camera>();
 Vector2 Aim(EnemyHealth h)=>(Vector2)PlayerCamera.WorldToScreenPoint(h.GetComponentInChildren<Collider>().bounds.center);
 IEnumerator Fire(EnemyHealth h,int count,Vector3 offset=default)
 {
  var weapon=stage.player.GetComponent<PlayerWeapon>();int before=weapon.TotalShots;
  var p=(Vector2)PlayerCamera.WorldToScreenPoint(h.GetComponentInChildren<Collider>().bounds.center+offset);Pointer(p);yield return new WaitForSeconds(.25f);
  float end=Time.realtimeSinceStartup+3;
  while(weapon.TotalShots<before+count&&Time.realtimeSinceStartup<end){p=(Vector2)PlayerCamera.WorldToScreenPoint(h.GetComponentInChildren<Collider>().bounds.center+offset);Pointer(p,true);yield return null;}
  Pointer(p);yield return new WaitForEndOfFrame();
 }
 void SetupMonitors(){foreach(var h in stage.enemies){h.gameObject.AddComponent<HitBeforeProbe>();h.gameObject.AddComponent<HitAfterProbe>();}}
 void LateUpdate()
 {
  if(!observe||stage==null)return;
  foreach(var h in stage.enemies)
  {
   if(h==null)continue;var ai=h.GetComponent<EnemyAI>();var p=h.GetComponent<EnemyPistolPose>();
   if(!h.IsDead){maxReach=Mathf.Max(maxReach,p.RightReachError,p.LeftReachError);maxWrist=Mathf.Max(maxWrist,p.RightWristBend,p.LeftWristBend);}
   if(ai.LastShotFrame==Time.frameCount){alignedShots++;maxShotError=Mathf.Max(maxShotError,Vector3.Distance(ai.LastShotOrigin,p.visualMuzzle.position));if(ai.tracer.enabled)maxTracerError=Mathf.Max(maxTracerError,Vector3.Distance(ai.tracer.GetPosition(0),p.visualMuzzle.position));}
  }
 }
 void Capture(string name)
 {
  if(inspect==null)return;var rt=new RenderTexture(1280,900,24);var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);var old=RenderTexture.active;
  try{inspect.targetTexture=rt;inspect.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();System.IO.File.WriteAllBytes("Logs/EnemyHit/"+name+".png",tex.EncodeToPNG());}
  finally{RenderTexture.active=old;inspect.targetTexture=null;rt.Release();Destroy(rt);Destroy(tex);}
  ScreenCapture.CaptureScreenshot("Logs/EnemyHit/GameView_"+name+".png");
 }
 IEnumerator Start()
 {
  stage=FindAnyObjectByType<StageManager>();SetupMonitors();mouse=InputSystem.AddDevice<Mouse>();
  Check("Seven valid Damage01 motions, 21 bones, one hit component",stage.enemies.Length==7&&stage.enemies.All(h=>h.GetComponents<EnemyHitAnimation>().Length==1&&h.GetComponent<EnemyHitAnimation>().motion.sourceClip.isHumanMotion&&h.GetComponent<EnemyHitAnimation>().motion.sourceClip.name=="HumanM@Damage01"&&h.GetComponentInChildren<SkinnedMeshRenderer>().bones.Length==21));
  foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
  target=stage.enemies.First(h=>h.name=="Enemy_A1");var hit=target.GetComponent<EnemyHitAnimation>();var ai=target.GetComponent<EnemyAI>();var pose=target.GetComponent<EnemyPistolPose>();
  MovePlayer(new Vector3(-28,.05f,-40));Warp(target,new Vector3(-28,.05f,-32),Quaternion.Euler(0,180,0));
  yield return new WaitForSeconds(.4f);
  var rig=stage.player.GetComponent<PlayerMovement>().cameraRig;
  if(rig.CursorReleased){Pointer(PlayerCamera.pixelRect.center,true);yield return new WaitForSeconds(.1f);Pointer(PlayerCamera.pixelRect.center);yield return new WaitForSeconds(.2f);}
  var cameraObject=new GameObject("Hit Game View inspection temporary");inspect=cameraObject.AddComponent<Camera>();inspect.depth=100;inspect.fieldOfView=32;inspect.nearClipPlane=.02f;
  inspect.transform.position=target.transform.position+new Vector3(-1.4f,1.8f,-2.4f);inspect.transform.LookAt(target.transform.position+new Vector3(0,1.35f,-.15f));
  float hp=target.CurrentHealth;int requests=hit.DamageRequests,starts=hit.ReactionStarts;
  yield return Fire(target,1);Capture("HitStart");
  Check("Real PlayerWeapon hit reduces HP and requests reaction",target.CurrentHealth==hp-10&&hit.DamageRequests==requests+1&&hit.ReactionStarts==starts+1&&hit.IsReacting,$"HP={hp}->{target.CurrentHealth},requests={hit.DamageRequests}");
  yield return Until(()=>hit.HeadAngle>6&&target.GetComponent<HitAfterProbe>().changedVertices>50,1);yield return new WaitForEndOfFrame();Capture("HitPeak");
  Check("Actual upper-body bones and skin deform",target.GetComponent<HitAfterProbe>().maxHead>5&&target.GetComponent<HitAfterProbe>().changedVertices>50,$"headDegrees={target.GetComponent<HitAfterProbe>().maxHead},vertices={target.GetComponent<HitAfterProbe>().changedVertices}");
  yield return new WaitForSeconds(.7f);Capture("HitReturned");
  Check("Returns to existing hold",!hit.IsReacting&&hit.HeadAngle==0&&hit.ChestAngle==0&&pose.RightReachError<.015f&&pose.LeftReachError<.015f);
  Destroy(cameraObject);inspect=null;yield return null;
  requests=hit.DamageRequests;hp=target.CurrentHealth;
  var weapon=stage.player.GetComponent<PlayerWeapon>();int shots=weapon.TotalShots;
  yield return Fire(target,1,Vector3.right*3);yield return new WaitForSeconds(.1f);
  Check("Real missed rifle shot has no hit reaction",weapon.TotalShots==shots+1&&target.CurrentHealth==hp&&hit.DamageRequests==requests&&weapon.LastShot.collider?.GetComponentInParent<EnemyHealth>()!=target);
  var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Hit obstruction temporary";wall.transform.position=new Vector3(-28,1.4f,-36);wall.transform.localScale=new Vector3(3,3,.2f);Physics.SyncTransforms();
  shots=weapon.TotalShots;yield return Fire(target,1);
  Check("Real wall-blocked rifle shot has no hit reaction",weapon.TotalShots==shots+1&&target.CurrentHealth==hp&&hit.DamageRequests==requests&&weapon.LastShot.collider==wall.GetComponent<Collider>());
  Destroy(wall);yield return new WaitForSeconds(.7f);
  var scheduled=new List<double>();var damageTimes=new List<double>();Action<PlayerWeapon.ShotRecord> shotRecord=s=>scheduled.Add(s.scheduledTime);Action<DamageInfo> damageRecord=d=>damageTimes.Add(Time.timeAsDouble);
  weapon.ShotFired+=shotRecord;target.SurvivedDamage+=damageRecord;
  hp=target.CurrentHealth;requests=hit.DamageRequests;starts=hit.ReactionStarts;int coalesced=hit.CoalescedRequests;
  yield return Fire(target,5);weapon.ShotFired-=shotRecord;target.SurvivedDamage-=damageRecord;
  var intervals=scheduled.Zip(scheduled.Skip(1),(a,b)=>b-a).ToArray();
  Check("Actual rifle 5Hz burst keeps all five damage applications",target.CurrentHealth==hp-50&&hit.DamageRequests==requests+5&&damageTimes.Count==5&&intervals.Length==4&&intervals.All(x=>Math.Abs(x-.2)<.00001),$"HP={hp}->{target.CurrentHealth},scheduledIntervals={string.Join(",",intervals)},actualTimes={string.Join(",",damageTimes)}");
  Check("Five hits coalesce without stacking or restarting current clip",hit.ReactionStarts==starts+2&&hit.CoalescedRequests==coalesced+3,$"starts={hit.ReactionStarts-starts},coalesced={hit.CoalescedRequests-coalesced}");
  yield return new WaitForSeconds(.75f);
  Check("Final burst hit returns without a queued extra reaction",!hit.IsReacting&&hit.ReactionStarts==starts+2);
  // Turn away so this real hit, rather than forward vision, grants awareness.
  Warp(target,new Vector3(-28,.05f,-32),Quaternion.identity);ai.enabled=true;
  bool awareAtEvent=false;Action<DamageInfo> aware=d=>awareAtEvent=ai.Target==stage.player&&ai.IsDamageAlerted;target.SurvivedDamage+=aware;
  yield return Fire(target,1);target.SurvivedDamage-=aware;
  Check("Real damage still grants immediate attacker awareness",awareAtEvent&&ai.Target==stage.player&&target.CurrentHealth==30);
  ai.enabled=false;
  // Controlled nonlethal damage on a naturally patrolling enemy does not add awareness.
  var patrol=stage.enemies.First(h=>h.name=="Enemy_B1");var patrolAI=patrol.GetComponent<EnemyAI>();MovePlayer(new Vector3(0,.05f,-42));patrolAI.enabled=true;
  Vector3 patrolStart=patrol.transform.position;Quaternion patrolRotation=patrol.transform.rotation;float turn=0;int patrolShots=patrolAI.TotalShots;
  for(int i=0;i<5;i++){patrol.TakeDamage(1,patrol.transform.position,Vector3.forward);yield return new WaitForSeconds(.2f);turn=Mathf.Max(turn,Quaternion.Angle(patrolRotation,patrol.transform.rotation));}
  Check("Hit during patrol preserves NavMesh motion and AI rotation",Vector3.Distance(patrolStart,patrol.transform.position)>.2f&&turn>1&&patrol.GetComponent<NavMeshAgent>().isOnNavMesh&&patrolAI.TotalShots==patrolShots,$"travel={Vector3.Distance(patrolStart,patrol.transform.position)},turn={turn}");
  patrolAI.enabled=false;
  // Moving chase; use real damage callbacks but small controlled amounts to keep the fixture alive.
  Warp(target,new Vector3(-28,.05f,-35),Quaternion.identity);MovePlayer(new Vector3(-28,.05f,-21));ai.enabled=true;
  yield return Until(()=>pose.animator.GetCurrentAnimatorStateInfo(0).IsName("Run"),4);
  var runStart=target.transform.position;
  for(int i=0;i<4;i++){target.TakeDamage(new DamageInfo(stage.player.transform,1,target.transform.position,Vector3.back,stage.player.transform.position));yield return new WaitForSeconds(.2f);}
  Check("Hit during Run does not stun or knock back",pose.animator.GetCurrentAnimatorStateInfo(0).IsName("Run")&&ai.State==EnemyAI.AIState.Chase&&Vector3.Distance(runStart,target.transform.position)>1&&target.GetComponent<NavMeshAgent>().speed==3);
  ai.enabled=false;yield return new WaitForSeconds(.7f);
  // Continuous hit requests through several actual enemy firing frames.
  Warp(target,new Vector3(-28,.05f,-35),Quaternion.Euler(0,15,0));MovePlayer(new Vector3(-28,.05f,-29));ai.enabled=true;
  var fireTimes=new List<double>();int fireDuringHit=0,hitsDuringRecoil=0;var recoil=target.GetComponent<EnemyPistolAnimation>();
  Action<double> enemyShot=t=>{fireTimes.Add(t);if(hit.IsReacting)fireDuringHit++;};
  Action<DamageInfo> hitDuring=d=>{if(recoil.IsRecoiling)hitsDuringRecoil++;};ai.ShotDischarged+=enemyShot;target.SurvivedDamage+=hitDuring;
  int recoilBefore=recoil.AnimationStarts;float playerHP=stage.player.CurrentHealth;
  for(int i=0;i<12;i++){target.TakeDamage(new DamageInfo(stage.player.transform,1,target.transform.position,Vector3.back,stage.player.transform.position));yield return new WaitForSeconds(.2f);}
  yield return Until(()=>fireTimes.Count>=3,3);yield return new WaitForEndOfFrame();
  ai.ShotDischarged-=enemyShot;target.SurvivedDamage-=hitDuring;
  Check("Hit and shooting recoil overlap in both directions",fireDuringHit>=2&&hitsDuringRecoil>=2,$"shotsDuringHit={fireDuringHit},hitsDuringRecoil={hitsDuringRecoil}");
  Check("Continuous hits do not cancel shots or alter cadence/damage",fireTimes.Count==3&&recoil.AnimationStarts==recoilBefore+3&&stage.player.CurrentHealth==playerHP-30&&fireTimes.Zip(fireTimes.Skip(1),(a,b)=>b-a).All(t=>t>=.999&&t<1.1),$"times={string.Join(",",fireTimes)},HP={playerHP}->{stage.player.CurrentHealth}");
  Check("Attack locks torso while preserving visible head reaction",target.GetComponent<HitAfterProbe>().attackFrames>0&&target.GetComponent<HitAfterProbe>().maxAttackChest==0&&target.GetComponent<HitAfterProbe>().maxAttackMuzzle==0&&target.GetComponent<HitAfterProbe>().maxAttackHead>5);
  Check("Exact final shot and tracer origin during hits",alignedShots>=3&&maxShotError==0&&maxTracerError==0,$"shots={alignedShots},originCm={maxShotError*100},tracerCm={maxTracerError*100}");
  Check("Two-hand IK and wrist limits preserved",maxReach<.015f&&maxWrist<45.2f,$"reachCm={maxReach*100},wrist={maxWrist}");
  var probes=stage.enemies.Select(h=>h.GetComponent<HitAfterProbe>()).ToArray();
  Check("Hit modifier never writes root or lower body",probes.All(p=>p.maxRootPosition==0&&p.maxRootRotation==0&&p.maxLeg==0));
  Check("Bounded non-accumulating hit rotation",probes.All(p=>p.maxChest<=3.05f&&p.maxNeck<=4.05f&&p.maxHead<=11.05f));
  int beforeCount=stage.RemainingEnemies;requests=hit.DamageRequests;starts=hit.ReactionStarts;
  target.TakeDamage(1000,target.transform.position,Vector3.forward);int deadShots=ai.TotalShots;target.TakeDamage(10,target.transform.position,Vector3.forward);
  yield return new WaitForSeconds(1.1f);
  Check("Lethal damage prioritizes death without an extra hit reaction",target.IsDead&&!hit.IsReacting&&hit.DamageRequests==requests&&hit.ReactionStarts==starts);
  Check("Death preserves collider, AI, navigation, HUD behavior",ai.State==EnemyAI.AIState.Dead&&ai.TotalShots==deadShots&&!ai.tracer.enabled&&!target.GetComponent<NavMeshAgent>().enabled&&target.GetComponentsInChildren<Collider>().All(c=>!c.enabled)&&stage.RemainingEnemies==beforeCount-1&&stage.GetComponent<StageHUD>().CountText.Contains("06"));
  var metrics=probes.Select(p=>new{p.name,p.maxChest,p.maxNeck,p.maxHead,p.changedVertices,p.maxVertexDelta,p.maxAttackChest,p.maxAttackMuzzle,p.maxAttackHead,p.maxRootPosition,p.maxRootRotation,p.maxLeg}).ToArray();
  System.IO.File.WriteAllText("Logs/EnemyHit/Metrics.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{alignedShots,maxShotErrorCm=maxShotError*100,maxTracerErrorCm=maxTracerError*100,maxReachCm=maxReach*100,maxWrist,metrics},Newtonsoft.Json.Formatting.Indented));
  stage.player.TakeDamage(1000,stage.player.transform.position,Vector3.forward);yield return new WaitForSeconds(2);
  Check("GAME OVER stops reactions and leaves no tracers",stage.State==StageManager.StageState.PlayerDead&&stage.enemies.All(h=>!h.GetComponent<EnemyHitAnimation>().IsReacting&&!h.GetComponent<EnemyAI>().tracer.enabled));
  var previous=stage;stage.RestartStage();yield return Until(()=>FindAnyObjectByType<StageManager>()!=previous,8);yield return null;stage=FindAnyObjectByType<StageManager>();SetupMonitors();
  Check("Restart restores 7 clean hit/Animator/IK instances",stage.RemainingEnemies==7&&stage.enemies.All(h=>h.CurrentHealth==100&&h.GetComponent<EnemyHitAnimation>().DamageRequests==0&&h.GetComponent<EnemyHitAnimation>().ReactionStarts==0&&h.GetComponents<EnemyHitAnimation>().Length==1&&h.GetComponentsInChildren<Animator>().Length==1&&h.GetComponents<EnemyPistolPose>().Length==1));
  foreach(var h in stage.enemies)h.TakeDamage(1,h.transform.position,Vector3.forward);
  yield return new WaitForSeconds(.28f);
  Check("All seven first hits animate actual head bones and skin",stage.enemies.All(h=>h.CurrentHealth==99&&h.GetComponent<EnemyHitAnimation>().ReactionStarts==1&&h.GetComponent<EnemyHitAnimation>().DamageRequests==1&&h.GetComponent<HitAfterProbe>().maxHead>5&&h.GetComponent<HitAfterProbe>().changedVertices>50));
  yield return new WaitForSeconds(.5f);
  Check("All seven recover after final hit",stage.enemies.All(h=>!h.GetComponent<EnemyHitAnimation>().IsReacting));
  foreach(var h in stage.enemies){var v=h.GetComponent<EnemyHitAnimation>();v.enabled=false;v.enabled=true;h.TakeDamage(1,h.transform.position,Vector3.forward);}
  Check("Re-enable has no duplicate subscriptions",stage.enemies.All(h=>h.GetComponent<EnemyHitAnimation>().DamageRequests==2&&h.GetComponent<EnemyHitAnimation>().ReactionStarts==2));
  yield return new WaitForSeconds(.7f);
  foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
  target=stage.enemies.First(h=>h.name=="Enemy_A1");hit=target.GetComponent<EnemyHitAnimation>();MovePlayer(new Vector3(-28,.05f,-40));Warp(target,new Vector3(-28,.05f,-32),Quaternion.Euler(0,180,0));yield return new WaitForSeconds(.4f);
  rig=stage.player.GetComponent<PlayerMovement>().cameraRig;if(rig.CursorReleased){Pointer(PlayerCamera.pixelRect.center,true);yield return new WaitForSeconds(.1f);Pointer(PlayerCamera.pixelRect.center);yield return new WaitForSeconds(.2f);}
  hp=target.CurrentHealth;requests=hit.DamageRequests;yield return Fire(target,1);
  Check("Restarted real rifle hit triggers exactly once",target.CurrentHealth==hp-10&&hit.DamageRequests==requests+1&&hit.IsReacting);
  Pointer(Vector2.zero);InputSystem.RemoveDevice(mouse);mouse=null;observe=false;Check("Completed",true);
 }
 void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);}
}

[DefaultExecutionOrder(170)]
public sealed class HitBeforeProbe:MonoBehaviour
{
 public Quaternion chest,neck,head,rootRotation;public Vector3 rootPosition,muzzle;public Quaternion[] legs;public Vector3[] mesh;
 public static Quaternion[] Legs(Animator a)=>new[]{HumanBodyBones.Hips,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}.Select(b=>a.GetBoneTransform(b).localRotation).ToArray();
 public static Vector3[] MeshVertices(GameObject go){var m=new Mesh();go.GetComponentInChildren<SkinnedMeshRenderer>().BakeMesh(m);var v=m.vertices;Destroy(m);return v;}
 void LateUpdate()
 {
  var p=GetComponent<EnemyPistolPose>();var a=p.animator;chest=a.GetBoneTransform(HumanBodyBones.Chest).localRotation;neck=a.GetBoneTransform(HumanBodyBones.Neck).localRotation;head=a.GetBoneTransform(HumanBodyBones.Head).localRotation;rootPosition=transform.position;rootRotation=transform.rotation;muzzle=p.visualMuzzle.position;legs=Legs(a);
  mesh=null;if(GetComponent<EnemyHitAnimation>().IsReacting&&GetComponent<EnemyHitAnimation>().HeadAngle>5&&GetComponent<HitAfterProbe>().changedVertices==0)mesh=MeshVertices(gameObject);
 }
}
[DefaultExecutionOrder(200)]
public sealed class HitAfterProbe:MonoBehaviour
{
 public float maxChest,maxNeck,maxHead,maxRootPosition,maxRootRotation,maxLeg,maxVertexDelta,maxAttackChest,maxAttackMuzzle,maxAttackHead;public int changedVertices,attackFrames;
 void LateUpdate()
 {
  var hit=GetComponent<EnemyHitAnimation>();if(!hit.IsReacting)return;var before=GetComponent<HitBeforeProbe>();var p=GetComponent<EnemyPistolPose>();var a=p.animator;
  float c=Quaternion.Angle(before.chest,a.GetBoneTransform(HumanBodyBones.Chest).localRotation),n=Quaternion.Angle(before.neck,a.GetBoneTransform(HumanBodyBones.Neck).localRotation),h=Quaternion.Angle(before.head,a.GetBoneTransform(HumanBodyBones.Head).localRotation);
  maxChest=Mathf.Max(maxChest,c);maxNeck=Mathf.Max(maxNeck,n);maxHead=Mathf.Max(maxHead,h);maxRootPosition=Mathf.Max(maxRootPosition,Vector3.Distance(before.rootPosition,transform.position));maxRootRotation=Mathf.Max(maxRootRotation,Quaternion.Angle(before.rootRotation,transform.rotation));maxLeg=Mathf.Max(maxLeg,before.legs.Zip(HitBeforeProbe.Legs(a),Quaternion.Angle).Max());
  if(hit.AttackTorsoLocked){attackFrames++;maxAttackChest=Mathf.Max(maxAttackChest,c);maxAttackMuzzle=Mathf.Max(maxAttackMuzzle,Vector3.Distance(before.muzzle,p.visualMuzzle.position));maxAttackHead=Mathf.Max(maxAttackHead,h);}
  if(before.mesh!=null){var vertices=HitBeforeProbe.MeshVertices(gameObject);var changes=vertices.Zip(before.mesh,Vector3.Distance).ToArray();changedVertices=changes.Count(d=>d>.0001f);maxVertexDelta=changes.Max();}
 }
}
