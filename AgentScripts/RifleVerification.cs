using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;

public class RifleVerification : MonoBehaviour
{
 PlayerMovement move; PlayerRiflePose pose; PlayerWeapon weapon; AllKillCameraRig rig; StageManager stage;
 Gamepad pad;Keyboard keyboard;Mouse mouse;GameObject ground,target;
 bool moving,run,track=true;float angle; readonly List<string> log=new List<string>();
 public static string Run(){new GameObject("Rifle runtime verification").AddComponent<RifleVerification>();return "started";}
 void Check(string label,bool ok,string detail=""){log.Add((ok?"PASS ":"FAIL ")+label+" "+detail);File.WriteAllLines("Logs/Rifle/Verification.txt",log);}
 void Bind(){stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();pose=move.GetComponent<PlayerRiflePose>();weapon=move.GetComponent<PlayerWeapon>();rig=move.cameraRig;foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;}
 void Update(){if(!track||!move)return;var world=move.transform.TransformDirection(Quaternion.Euler(0,angle,0)*Vector3.forward);var right=Vector3.Cross(Vector3.up,rig.PlanarForward);InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=moving?new Vector2(Vector3.Dot(world,right),Vector3.Dot(world,rig.PlanarForward)):Vector2.zero});Keys(run&&moving?new[]{Key.LeftShift}:new Key[0]);if(!rig.IsShoulderView)Pointer(Camera.main.WorldToScreenPoint(move.transform.position+rig.PlanarForward*15));}
 void Keys(params Key[] k)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(k));
 void Pointer(Vector2 p,bool fire=false,bool shoulder=false){var s=new MouseState{position=p};if(fire)s=s.WithButton(MouseButton.Left);if(shoulder)s=s.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,s);}
 void ResetPosition(){var cc=move.GetComponent<CharacterController>();cc.enabled=false;move.transform.position=new Vector3(-100,.05f,-100);cc.enabled=true;Physics.SyncTransforms();}
 IEnumerator Wait(float s){yield return new WaitForSecondsRealtime(s);}
 void Capture(string name)
 {
  ScreenCapture.CaptureScreenshot("Logs/Rifle/Game_"+name+".png");
  var go=new GameObject("inspection camera");var cam=go.AddComponent<Camera>();
  var focus=move.transform.TransformPoint(new Vector3(0,1.1f,.15f));cam.transform.position=focus+move.transform.TransformDirection(new Vector3(1.4f,.3f,1.3f));cam.transform.LookAt(focus);cam.fieldOfView=40;cam.nearClipPlane=.03f;
  var rt=new RenderTexture(800,800,24);cam.targetTexture=rt;cam.Render();var prev=RenderTexture.active;RenderTexture.active=rt;var tex=new Texture2D(800,800,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,800,800),0,0);tex.Apply();File.WriteAllBytes("Logs/Rifle/Pose_"+name+".png",tex.EncodeToPNG());RenderTexture.active=prev;cam.targetTexture=null;Destroy(go);Destroy(rt);Destroy(tex);
 }
 IEnumerator Start()
 {
  DontDestroyOnLoad(gameObject);Bind();pad=InputSystem.AddDevice<Gamepad>();keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
  ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.transform.position=new Vector3(-100,-.5f,-100);ground.transform.localScale=new Vector3(60,1,60);
  ResetPosition();yield return Wait(.6f);
  Check("Idle attached",pose.enabled&&pose.weaponSocket.parent==pose.animator.GetBoneTransform(HumanBodyBones.RightHand));
  Capture("Top_Idle");
  var modelPos=pose.animator.transform.localPosition;var modelRot=pose.animator.transform.localRotation;var modelScale=pose.animator.transform.localScale;
  foreach(var view in new[]{"Top","Shoulder"}){
   if(view=="Shoulder"){track=false;Pointer(new Vector2(Screen.width/2,Screen.height/2),false,true);yield return Wait(.06f);Pointer(new Vector2(Screen.width/2,Screen.height/2));yield return Wait(.4f);track=true;}
   Check(view+" actual view",rig.IsShoulderView==(view=="Shoulder"));
   foreach(var sprint in new[]{false,true})foreach(var deg in new[]{0,180,90,-90}){
    moving=false;yield return Wait(.2f);ResetPosition();angle=deg;run=sprint;moving=true;yield return Wait(.5f);
    var start=move.transform.position;float now=Time.time;float gap=0,minMuzzle=999,maxMuzzle=0;float lengthDelta=0;var a=pose.animator;var u=a.GetBoneTransform(HumanBodyBones.LeftUpperArm);var l=a.GetBoneTransform(HumanBodyBones.LeftLowerArm);var h=a.GetBoneTransform(HumanBodyBones.LeftHand);float arm=Vector3.Distance(u.position,l.position)+Vector3.Distance(l.position,h.position);var bone=a.GetBoneTransform(HumanBodyBones.LeftUpperLeg);var initial=bone.localRotation;float boneChange=0;
    for(int i=0;i<24;i++){yield return new WaitForEndOfFrame();gap=Mathf.Max(gap,Vector3.Distance(h.position,pose.leftHandGrip.position));float m=Vector3.Distance(pose.visualMuzzle.position,weapon.muzzle.position);minMuzzle=Mathf.Min(minMuzzle,m);maxMuzzle=Mathf.Max(maxMuzzle,m);lengthDelta=Mathf.Max(lengthDelta,Mathf.Abs(arm-Vector3.Distance(u.position,l.position)-Vector3.Distance(l.position,h.position)));boneChange=Mathf.Max(boneChange,Quaternion.Angle(initial,bone.localRotation));}
    float speed=Vector3.ProjectOnPlane(move.transform.position-start,Vector3.up).magnitude/(Time.time-now);var state=sprint?"Run":"Walk";var label=view+"_"+state+"_"+deg;
    Check(label,Mathf.Abs(speed-(sprint?6.5f:4))<.05f&&gap<.015f&&lengthDelta<.0001f&&boneChange>.1f&&a.GetCurrentAnimatorStateInfo(0).IsName(state),$"speed={speed:F3} leftGap={gap:F4} armLengthDelta={lengthDelta:F6} legRotation={boneChange:F2} muzzle={minMuzzle:F3}..{maxMuzzle:F3}");Capture(label);moving=false;yield return Wait(.9f);Check(label+" Idle return",a.GetCurrentAnimatorStateInfo(0).IsName("Idle"));
   }
  }
  Check("model preserved",pose.animator.transform.localPosition==modelPos&&pose.animator.transform.localRotation==modelRot&&pose.animator.transform.localScale==modelScale&&!pose.animator.applyRootMotion);
  track=false;Pointer(new Vector2(Screen.width/2,Screen.height/2),false,true);yield return Wait(.05f);Pointer(new Vector2(Screen.width/2,Screen.height/2));yield return Wait(.4f);ResetPosition();
  var pt=(Vector2)Camera.main.WorldToScreenPoint(move.transform.position+Vector3.right*10);Pointer(pt);yield return Wait(.2f);float yaw=rig.transform.eulerAngles.y;Keys(Key.Q);yield return Wait(.1f);Keys();yield return Wait(.6f);Check("Q rotates camera",Mathf.Abs(Mathf.DeltaAngle(yaw,rig.transform.eulerAngles.y))>20);Check("Q rifle follows player",Vector3.Angle(Vector3.ProjectOnPlane(pose.weaponSocket.forward,Vector3.up),move.transform.forward)<1);Capture("AfterQ");
  target=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),move.transform.position+rig.PlanarForward*8,Quaternion.identity);target.GetComponent<EnemyAI>().enabled=false;yield return Wait(.4f);
  pt=Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);Pointer(pt);yield return Wait(.3f);var enemy=target.GetComponent<EnemyHealth>();float health=enemy.CurrentHealth;Pointer(pt,true);float end=Time.realtimeSinceStartup+2;while(enemy.CurrentHealth==health&&Time.realtimeSinceStartup<end)yield return null;yield return new WaitForEndOfFrame();
  Check("shot damages enemy",enemy.CurrentHealth<health,$"health {health}->{enemy.CurrentHealth}");Check("hit marker",FindAnyObjectByType<HitMarkerUI>().IsVisible);Pointer(pt);Keys(Key.R);yield return Wait(.08f);Keys();yield return new WaitForEndOfFrame();Check("reload ring",weapon.IsReloading&&FindAnyObjectByType<ReloadRingUI>().IsVisible);yield return Wait(2.2f);Check("reload completes",!weapon.IsReloading&&weapon.Ammo==weapon.stats.magazineSize);
  Check("rifle no collider",pose.weaponSocket.GetComponentsInChildren<Collider>(true).Length==0);
  Pointer(new Vector2(Screen.width/2,Screen.height/2),false,true);yield return Wait(.06f);Pointer(new Vector2(Screen.width/2,Screen.height/2));yield return Wait(.5f);
  var targetCollider=target.GetComponentInChildren<Collider>();target.transform.position+=Camera.main.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(10)-targetCollider.bounds.center;Physics.SyncTransforms();yield return Wait(.5f);
  health=enemy.CurrentHealth;Pointer(new Vector2(Screen.width/2,Screen.height/2),true);end=Time.realtimeSinceStartup+2;while(enemy.CurrentHealth==health&&Time.realtimeSinceStartup<end)yield return null;yield return new WaitForEndOfFrame();Check("Shoulder shot damages enemy",rig.IsShoulderView&&enemy.CurrentHealth<health,$"health {health}->{enemy.CurrentHealth}");Pointer(new Vector2(Screen.width/2,Screen.height/2));
  var pitchField=typeof(AllKillCameraRig).GetField("pitch",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);float originalPitch=(float)pitchField.GetValue(rig);
  foreach(float testPitch in new[]{-45f,65f}){pitchField.SetValue(rig,testPitch);yield return Wait(.7f);float g=Vector3.Distance(pose.leftHandGrip.position,pose.animator.GetBoneTransform(HumanBodyBones.LeftHand).position);Check("Shoulder pitch "+testPitch,g<.015f,$"leftGap={g:F4}");Capture("Pitch_"+testPitch);}
  pitchField.SetValue(rig,originalPitch);yield return Wait(.3f);
  stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);yield return Wait(.3f);Check("death rifle single",move.GetComponentsInChildren<PlayerRiflePose>().Length==1&&move.GetComponentsInChildren<Transform>().Count(t=>t.name=="RifleModel")==1);Capture("Death");
  var old=pose;FindAnyObjectByType<StageHUD>().RestartButton.onClick.Invoke();yield return Wait(.8f);Bind();Check("restart rifle/IK single",old==null&&FindObjectsByType<PlayerRiflePose>().Length==1&&move.GetComponentsInChildren<Transform>().Count(t=>t.name=="RifleModel")==1&&pose.enabled);yield return Wait(.4f);Check("restart hand restored",Vector3.Distance(pose.leftHandGrip.position,pose.animator.GetBoneTransform(HumanBodyBones.LeftHand).position)<.015f);Capture("Restart");Check("DONE",true);Destroy(gameObject);
 }
 void OnDestroy(){if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(ground)Destroy(ground);if(target)Destroy(target);}
}
