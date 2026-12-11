using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(320)]
public sealed class EnemyPistolAnimationVerification:MonoBehaviour
{
 readonly List<string> results=new List<string>();
 StageManager stage;EnemyAI enemy;EnemyPistolPose pose;EnemyPistolAnimation action;Camera inspectCamera;
 float maxReach,maxWrist,maxLegChange,maxShotOrigin,maxShotOffset,maxTracerError,maxHandMotion,maxPitch,maxReturnOffset;
 int discharges,sampleFrames,changedVertices;double firstShot=-1;Vector3[] startVertices;Quaternion[] startArms;float armMotion;bool captureDone;
 readonly List<double> times=new List<double>();readonly HashSet<string> gaits=new HashSet<string>();
 readonly HashSet<string> captured=new HashSet<string>();
 bool observing=true;
 public static string Run(){var g=new GameObject("Pistol animation verification temporary");DontDestroyOnLoad(g);g.AddComponent<EnemyPistolAnimationVerification>();return "Started";}
 void Check(string name,bool ok,string detail=""){results.Add((ok?"PASS ":"FAIL ")+name+" "+detail);System.IO.File.WriteAllLines("Logs/EnemyPistolAnimation/PlayMode.txt",results);}
 IEnumerator Until(Func<bool> f,float seconds){float end=Time.realtimeSinceStartup+seconds;while(!f()&&Time.realtimeSinceStartup<end)yield return null;}
 void MovePlayer(Vector3 p){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
 void Watch(EnemyAI ai)
 {
  ai.ShotDischarged+=t=>{
   var a=ai.GetComponent<EnemyPistolAnimation>();var p=ai.GetComponent<EnemyPistolPose>();discharges++;times.Add(t);
   maxShotOrigin=Mathf.Max(maxShotOrigin,Vector3.Distance(ai.LastShotOrigin,p.visualMuzzle.position));
   maxShotOffset=Mathf.Max(maxShotOffset,a.HandOffset.magnitude,Quaternion.Angle(a.HandRotation,Quaternion.identity));
   if(ai.tracer.enabled)maxTracerError=Mathf.Max(maxTracerError,Vector3.Distance(ai.tracer.GetPosition(0),p.visualMuzzle.position));
   if(firstShot<0){firstShot=t;startVertices=Vertices(ai);startArms=Arms(p.animator);Capture("ShotFrame");}
  };
 }
 Vector3[] Vertices(EnemyAI a){var m=new Mesh();a.GetComponentInChildren<SkinnedMeshRenderer>().BakeMesh(m);var v=m.vertices;Destroy(m);return v;}
 Quaternion[] Arms(Animator a)=>new[]{HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand}.Select(b=>a.GetBoneTransform(b).localRotation).ToArray();
 void Prepare(float distance,float angle=0)
 {
  foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
  var nav=enemy.GetComponent<NavMeshAgent>();if(!nav.enabled)nav.enabled=true;nav.Warp(new Vector3(-28,.05f,-35));enemy.transform.rotation=Quaternion.Euler(0,angle,0);
  MovePlayer(new Vector3(-28,.05f,-35+distance));enemy.enabled=true;
 }
 void LateUpdate()
 {
  if(!observing||stage==null)return;
  foreach(var h in stage.enemies)
  {
   if(h==null)continue;
   var p=h.GetComponent<EnemyPistolPose>();var a=h.GetComponent<EnemyPistolAnimation>();var ai=h.GetComponent<EnemyAI>();
   var pre=h.GetComponent<EnemyPistolPrePose>();
   if(pre!=null&&pre.frame==Time.frameCount)maxLegChange=Mathf.Max(maxLegChange,pre.rotations.Zip(EnemyPistolPrePose.Legs(p.animator),Quaternion.Angle).Max());
   if(!h.IsDead){maxReach=Mathf.Max(maxReach,p.RightReachError,p.LeftReachError);maxWrist=Mathf.Max(maxWrist,p.RightWristBend,p.LeftWristBend);}
   foreach(var gait in new[]{"Idle","Walk","Run"})if(p.animator.GetCurrentAnimatorStateInfo(0).IsName(gait))gaits.Add(gait);
   if(ai.LastShotFrame==Time.frameCount)maxShotOrigin=Mathf.Max(maxShotOrigin,Vector3.Distance(ai.LastShotOrigin,p.visualMuzzle.position));
   if(a.IsRecoiling){sampleFrames++;maxHandMotion=Mathf.Max(maxHandMotion,a.HandOffset.magnitude);maxPitch=Mathf.Max(maxPitch,Vector3.Angle(p.visualMuzzle.forward,h.transform.forward));}
  }
  if(firstShot>=0&&!captureDone&&enemy!=null)
  {
   float elapsed=(float)(Time.timeAsDouble-firstShot);
   armMotion=Mathf.Max(armMotion,Arms(pose.animator).Zip(startArms,Quaternion.Angle).Max());
   if(elapsed>=.10f&&!captured.Contains("RecoilPeak")){Capture("RecoilPeak");changedVertices=Vertices(enemy).Zip(startVertices,(a,b)=>(a-b).sqrMagnitude>.000001f).Count(x=>x);}
   if(elapsed>=.4f&&!captured.Contains("Recovering"))Capture("Recovering");
   if(elapsed>=.83f&&!captured.Contains("Returned")){Capture("Returned");maxReturnOffset=action.HandOffset.magnitude;captureDone=true;}
  }
 }
 void Capture(string name)
 {
  if(inspectCamera==null)return;captured.Add(name);
  var rt=new RenderTexture(1280,900,24);var tex=new Texture2D(1280,900,TextureFormat.RGB24,false);var old=RenderTexture.active;
  try{inspectCamera.targetTexture=rt;inspectCamera.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1280,900),0,0);tex.Apply();System.IO.File.WriteAllBytes("Logs/EnemyPistolAnimation/"+name+".png",tex.EncodeToPNG());}
  finally{RenderTexture.active=old;inspectCamera.targetTexture=null;rt.Release();Destroy(rt);Destroy(tex);}
  // The inspection camera is active in the actual Game View during this test.
  ScreenCapture.CaptureScreenshot("Logs/EnemyPistolAnimation/GameView_"+name+".png");
 }
 void SetupMonitors()
 {
  foreach(var h in stage.enemies){h.gameObject.AddComponent<EnemyPistolPrePose>();Watch(h.GetComponent<EnemyAI>());}
 }
 IEnumerator Start()
 {
  stage=FindAnyObjectByType<StageManager>();SetupMonitors();
  enemy=stage.enemies.First(h=>h.name=="Enemy_A1").GetComponent<EnemyAI>();pose=enemy.GetComponent<EnemyPistolPose>();action=enemy.GetComponent<EnemyPistolAnimation>();
  Check("Seven reaction components and valid retargeted motion",stage.enemies.Length==7&&stage.enemies.All(h=>h.GetComponents<EnemyPistolAnimation>().Length==1&&h.GetComponent<EnemyPistolAnimation>().shooting.sourceClip.isHumanMotion&&h.GetComponent<EnemyPistolAnimation>().shooting.avatar==h.GetComponent<EnemyPistolPose>().animator.avatar));
  Check("Source clip 0.8s, 49 samples, locomotion controller and root motion preserved",Mathf.Abs(action.shooting.duration-.8f)<.0001f&&action.shooting.samples.Length==49&&stage.enemies.All(h=>{var a=h.GetComponent<EnemyPistolPose>().animator;return !a.applyRootMotion&&a.runtimeAnimatorController.name=="EnemyLocomotion";}));
  MovePlayer(new Vector3(0,.05f,-42));yield return new WaitForSeconds(4);
  Check("Patrol does not trigger recoil",stage.enemies.All(h=>h.GetComponent<EnemyPistolAnimation>().AnimationStarts==0));
  Prepare(14);yield return Until(()=>pose.animator.GetCurrentAnimatorStateInfo(0).IsName("Run"),5);
  Check("Detection and Run chase without early recoil",enemy.Target==stage.player&&action.AnimationStarts==0&&pose.animator.GetCurrentAnimatorStateInfo(0).IsName("Run"));
  yield return Until(()=>enemy.State==EnemyAI.AIState.Attack,6);
  var co=new GameObject("Recoil Game View camera temporary");inspectCamera=co.AddComponent<Camera>();inspectCamera.depth=100;inspectCamera.fieldOfView=32;inspectCamera.nearClipPlane=.02f;
  inspectCamera.transform.position=enemy.transform.position+new Vector3(1.3f,1.7f,2.2f);inspectCamera.transform.LookAt(enemy.transform.position+new Vector3(0,1.3f,.3f));
  float hp=stage.player.CurrentHealth;
  yield return Until(()=>action.AnimationStarts==3,5);yield return new WaitForSeconds(.83f);yield return new WaitForEndOfFrame();
  Check("One reaction per real shot",action.AnimationStarts==3&&discharges==3&&enemy.TotalShots==3,$"starts={action.AnimationStarts},discharges={discharges},attempts={enemy.TotalShots}");
  // GPU readback and Game View PNG encoding can stall the capture frame. Measure
  // cadence separately after the four visual captures have finished.
  yield return Until(()=>action.AnimationStarts==5,3);yield return new WaitForSeconds(.83f);
  var stableIntervals=times.Skip(2).Zip(times.Skip(3),(x,y)=>y-x).ToArray();
  Check("Cadence and damage unchanged outside capture stalls",stage.player.CurrentHealth==hp-50&&stableIntervals.Length==2&&stableIntervals.All(d=>d>=.999&&d<1.1),$"HP={hp}->{stage.player.CurrentHealth},intervals={string.Join(",",stableIntervals)}");
  Check("Actual arms and skinned mesh recoil",sampleFrames>10&&armMotion>3&&changedVertices>100&&maxHandMotion>.02f&&maxPitch>3,$"armDegrees={armMotion},vertices={changedVertices},handCm={maxHandMotion*100},barrelDegrees={maxPitch}");
  Check("Recoil returns before next shot without accumulation",!action.IsRecoiling&&action.HandOffset==Vector3.zero&&maxReturnOffset==0);
  Check("Shot frame unchanged, reaction begins later",maxShotOffset==0&&maxShotOrigin==0&&action.LastReactionFrame>enemy.LastShotFrame,$"shotOffset={maxShotOffset},originCm={maxShotOrigin*100}");
  Check("Real Game View capture sequence produced",captured.Count==4);
  // Disable while a later reaction is in progress; re-enable the component too to check subscriptions.
  yield return Until(()=>action.IsRecoiling,2);enemy.enabled=false;
  Check("AI disable cancels recoil immediately",!action.IsRecoiling&&action.HandOffset==Vector3.zero);
  action.enabled=false;action.enabled=true;int priorStarts=action.AnimationStarts;enemy.enabled=true;
  yield return Until(()=>action.AnimationStarts>priorStarts,2);
  Check("Component re-enable does not double-subscribe",action.AnimationStarts==priorStarts+1);
  yield return new WaitForSeconds(.12f);
  int deathStarts=action.AnimationStarts;enemy.GetComponent<EnemyHealth>().TakeDamage(1000,enemy.transform.position,Vector3.forward);
  yield return new WaitForSeconds(1.1f);
  Check("Death cancels recoil and further reactions",!action.IsRecoiling&&action.HandOffset==Vector3.zero&&action.AnimationStarts==deathStarts&&!pose.animator.enabled&&!enemy.tracer.enabled);
  Destroy(co);inspectCamera=null;
  stage.player.TakeDamage(1000,stage.player.transform.position,Vector3.forward);
  var oldStage=stage;stage.RestartStage();yield return Until(()=>FindAnyObjectByType<StageManager>()!=oldStage,8);yield return null;
  stage=FindAnyObjectByType<StageManager>();SetupMonitors();
  Check("Restart resets all 7 actions and preserves IK",stage.RemainingEnemies==7&&stage.enemies.All(h=>h.GetComponent<EnemyPistolAnimation>().AnimationStarts==0&&!h.GetComponent<EnemyPistolAnimation>().IsRecoiling&&h.GetComponents<EnemyPistolAnimation>().Length==1&&h.GetComponent<EnemyPistolPose>().enabled));
  foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
  foreach(var h in stage.enemies)
  {
   enemy=h.GetComponent<EnemyAI>();pose=h.GetComponent<EnemyPistolPose>();action=h.GetComponent<EnemyPistolAnimation>();
   var original=h.transform.position;var originalRotation=h.transform.rotation;
   Prepare(6,15);float oldHP=stage.player.CurrentHealth;int oldStarts=action.AnimationStarts;int oldShots=enemy.TotalShots;
   yield return Until(()=>action.AnimationStarts>oldStarts,3);yield return new WaitForSeconds(.12f);yield return new WaitForEndOfFrame();
   Check(h.name+" real shot and visible recoil",action.AnimationStarts==oldStarts+1&&enemy.TotalShots==oldShots+1&&stage.player.CurrentHealth==oldHP-10&&action.IsRecoiling&&action.HandOffset.magnitude>.02f&&pose.RightReachError<.015f&&pose.LeftReachError<.015f);
   yield return new WaitForSeconds(.72f);enemy.enabled=false;enemy.GetComponent<NavMeshAgent>().Warp(original);h.transform.rotation=originalRotation;
  }
  Check("Two-hand reach, wrist limits, lower-body preserved",maxReach<.015f&&maxWrist<45.15f&&maxLegChange<.001f,$"reachCm={maxReach*100},wristDegrees={maxWrist},legDifference={maxLegChange}");
  Check("Idle Walk Run observed",new[]{"Idle","Walk","Run"}.All(gaits.Contains));
  Check("Tracer and final shot origins remain exact",maxTracerError==0&&maxShotOrigin==0,$"tracerCm={maxTracerError*100},originCm={maxShotOrigin*100}");
  Prepare(6);yield return Until(()=>stage.player.IsDead,5);
  Check("Actual lethal enemy shot stops all reactions and tracers",stage.State==StageManager.StageState.PlayerDead&&stage.enemies.All(h=>!h.GetComponent<EnemyPistolAnimation>().IsRecoiling&&!h.GetComponent<EnemyAI>().tracer.enabled));
  int total=stage.enemies.Sum(h=>h.GetComponent<EnemyPistolAnimation>().AnimationStarts);yield return new WaitForSeconds(2);
  Check("GAME OVER 2 seconds: no residual recoil, tracer or new event",stage.enemies.All(h=>!h.GetComponent<EnemyPistolAnimation>().IsRecoiling&&!h.GetComponent<EnemyAI>().tracer.enabled)&&stage.enemies.Sum(h=>h.GetComponent<EnemyPistolAnimation>().AnimationStarts)==total);
  System.IO.File.WriteAllText("Logs/EnemyPistolAnimation/Metrics.json",Newtonsoft.Json.JsonConvert.SerializeObject(new{discharges,sampleFrames,changedVertices,armMotion,maxReachCm=maxReach*100,maxWrist,maxLegChange,maxShotOriginCm=maxShotOrigin*100,maxShotOffset,maxTracerErrorCm=maxTracerError*100,maxHandMotionCm=maxHandMotion*100,maxPitch,maxReturnOffset},Newtonsoft.Json.Formatting.Indented));
  observing=false;Check("Completed",true);
 }
}
[DefaultExecutionOrder(210)]
public sealed class EnemyPistolPrePose:MonoBehaviour
{
 public Quaternion[] rotations;public int frame;
 public static Quaternion[] Legs(Animator a)=>new[]{HumanBodyBones.Hips,HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.LeftFoot,HumanBodyBones.RightFoot}.Select(b=>a.GetBoneTransform(b).localRotation).ToArray();
 void LateUpdate(){rotations=Legs(GetComponent<EnemyPistolPose>().animator);frame=Time.frameCount;}
}
