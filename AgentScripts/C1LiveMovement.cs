using System;
using System.Linq;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;

// Explicit runtime-only fixture. Uses real input -> PlayerMovement -> CharacterController
// -> animation bridge -> Animator. Does not drive Animator parameters or sample its pose.
public class C1LiveMovement : MonoBehaviour
{
 PlayerMovement move; PlayerLocomotionAnimation bridge; Animator a; AllKillCameraRig rig;
 Gamepad pad;Keyboard keyboard;Mouse mouse;float angle;bool moving,run;string label;GameObject floor;
 readonly List<string> rows=new List<string>{"label,view,state,angle,samples,speed_mps,inputAngleError_deg,footError_deg,worldSlip_mps,boneChange_deg,changedVertices,modelUnchanged,actualState"};
 struct Sample {public Vector3 root,left,right,localLeft,localRight;public float time;public Quaternion facing;}
 public static string Run(string label){var f=new GameObject("C1 real movement fixture").AddComponent<C1LiveMovement>();f.label=label;return "started "+label;}
 void InputFrame(){if(move==null)return;Vector2 stick=Vector2.zero;if(moving){var world=move.transform.TransformDirection(Quaternion.Euler(0,angle,0)*Vector3.forward);var right=Vector3.Cross(Vector3.up,rig.PlanarForward);stick=new Vector2(Vector3.Dot(world,right),Vector3.Dot(world,rig.PlanarForward));}InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=stick});InputSystem.QueueStateEvent(keyboard,new KeyboardState(run&&moving?new[]{Key.LeftShift}:new Key[0]));if(!rig.IsShoulderView)InputSystem.QueueStateEvent(mouse,new MouseState{position=Camera.main.WorldToScreenPoint(move.transform.position+rig.PlanarForward*15)});}
 void Update()=>InputFrame();
 Vector3[] Mesh(){var skin=a.GetComponentInChildren<SkinnedMeshRenderer>();var m=new Mesh();skin.BakeMesh(m,true);var v=m.vertices;Destroy(m);return v;}
 IEnumerator Start(){
  var stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();bridge=move.GetComponent<PlayerLocomotionAnimation>();a=bridge.animator;rig=move.cameraRig;
  foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
  floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="C1 temporary unobstructed ground";floor.transform.position=new Vector3(-100,-.5f,-100);floor.transform.localScale=new Vector3(60,1,60);
  pad=InputSystem.AddDevice<Gamepad>();keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
  EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
  yield return new WaitForSecondsRealtime(.3f);
  if(rig.CursorReleased){InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width/2,Screen.height/2)}.WithButton(MouseButton.Left));yield return null;yield return null;InputSystem.QueueStateEvent(mouse,new MouseState());yield return new WaitForSecondsRealtime(.2f);}
  var modelPos=a.transform.localPosition;var modelRot=a.transform.localRotation;var modelScale=a.transform.localScale;
  foreach(var view in label=="shoulder_retest"?new[]{"Shoulder"}:new[]{"Top","Shoulder"}){
   // Runtime view selection only; camera offsets, tracking, aim and assets remain unchanged.
   typeof(AllKillCameraRig).GetField("shoulderView",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(rig,view=="Shoulder");
   yield return new WaitForSecondsRealtime(.2f);
   foreach(var sprint in new[]{false,true})foreach(var deg in new float[]{0,45,-45,90,-90,95,-95,100,-100,105,-105,120,-120,125,-125,130,-130,135,-135,180,-180}) {
    moving=false;yield return new WaitForSecondsRealtime(.15f);
    var cc=move.GetComponent<CharacterController>();cc.enabled=false;move.transform.position=new Vector3(-100,.3f,-100);cc.enabled=true;Physics.SyncTransforms();
    angle=deg;run=sprint;moving=true;yield return new WaitForSecondsRealtime(.35f);
    var initial=a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).localRotation;var mesh=Mesh();float change=0;var samples=new List<Sample>();
    float end=Time.time+1.1f;
    while(Time.time<end){yield return new WaitForEndOfFrame();var l=a.GetBoneTransform(HumanBodyBones.LeftFoot).position;var r=a.GetBoneTransform(HumanBodyBones.RightFoot).position;samples.Add(new Sample{root=move.transform.position,left=l,right=r,localLeft=move.transform.InverseTransformPoint(l),localRight=move.transform.InverseTransformPoint(r),time=Time.time,facing=move.transform.rotation});change=Mathf.Max(change,Quaternion.Angle(initial,a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).localRotation));}
    float speed=0,angleError=0,footError=0,slip=0;int n=0;
    if(samples.Count>3){var minL=samples.Min(s=>s.localLeft.y);var minR=samples.Min(s=>s.localRight.y);
     for(int i=1;i<samples.Count-1;i++){var before=samples[i-1];var now=samples[i];var after=samples[i+1];float dt=after.time-before.time;if(dt<=0)continue;var rv=Vector3.ProjectOnPlane((after.root-before.root)/dt,Vector3.up);speed+=rv.magnitude;angleError+=Vector3.Angle(rv,now.facing*(Quaternion.Euler(0,deg,0)*Vector3.forward));
      for(int f=0;f<2;f++){var local=f==0?now.localLeft:now.localRight;var fv=Vector3.ProjectOnPlane(((f==0?after.left:after.right)-(f==0?before.left:before.right))/dt,Vector3.up);var relative=fv-rv;if(local.y>(f==0?minL:minR)+.035f||Vector3.Dot(relative,rv)>=0)continue;footError+=Vector3.Angle(-relative,rv);slip+=fv.magnitude;n++;}
     }speed/=samples.Count-2;angleError/=samples.Count-2;
    }
    int changed=Mesh().Zip(mesh,(v,w)=>(v-w).sqrMagnitude>.000001f).Count(v=>v);
    bool preserved=Vector3.Distance(modelPos,a.transform.localPosition)<.00001f&&Quaternion.Angle(modelRot,a.transform.localRotation)<.01f&&modelScale==a.transform.localScale&&!a.applyRootMotion&&a.isHuman;
    rows.Add($"{label},{view},{(run?"Run":"Walk")},{deg},{samples.Count},{speed},{angleError},{footError/Math.Max(1,n)},{slip/Math.Max(1,n)},{change},{changed},{preserved},{a.GetCurrentAnimatorStateInfo(0).IsName(run?"Run":"Walk")}");File.WriteAllLines("Logs/C1/Live_"+label+".csv",rows);
    if(Mathf.Abs(deg)==105||Mathf.Abs(deg)==120){ScreenCapture.CaptureScreenshot($"Screenshots/C1_{label}_{view}_{(run?"Run":"Walk")}_{deg}.png");yield return null;}
   }
  }
  moving=false;InputFrame();File.WriteAllText("Logs/C1/Live_"+label+"_done.txt","Completed "+(rows.Count-1)+" movement cases");Destroy(gameObject);
 }
 void OnDestroy(){if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(floor!=null)Destroy(floor);}
}
