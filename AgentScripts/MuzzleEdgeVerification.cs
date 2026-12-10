using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
public class MuzzleEdgeVerification:MonoBehaviour
{
 PlayerWeapon w;PlayerRiflePose pose;PlayerMovement move;AllKillCameraRig rig;Camera cam;
 Mouse mouse;Keyboard key;Gamepad pad;GameObject floor,target,wall;Collider shape;
 bool fire,toggle,sprint,single;Vector2 stick,look,pointer;int frame=-1,shotCount;Vector3 shotOrigin;float maxGap,maxPixel;bool switchShot;string current;
 readonly List<string> rows=new List<string>();
 public static string Run(){new GameObject("Muzzle edge checks").AddComponent<MuzzleEdgeVerification>();return "started";}
 void Check(string n,bool ok,string detail=""){rows.Add((ok?"PASS ":"FAIL ")+n+" "+detail);File.WriteAllLines("Logs/Muzzle/Edges.txt",rows);}
 void Update(){InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=stick});InputSystem.QueueStateEvent(key,new KeyboardState(sprint?new[]{Key.LeftShift}:Array.Empty<Key>()));if(target&&!rig.IsShoulderView)pointer=cam.WorldToScreenPoint(shape.bounds.center);var s=new MouseState{position=pointer,delta=look};if(fire)s=s.WithButton(MouseButton.Left);if(toggle)s=s.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,s);look=Vector2.zero;}
 void Shot(PlayerWeapon.ShotRecord s){frame=Time.frameCount;shotOrigin=s.origin;shotCount++;switchShot|=rig.ViewChangedThisFrame;if(single)fire=false;var px=Vector2.Distance(cam.WorldToScreenPoint(s.end),rig.IsShoulderView?cam.pixelRect.center:mouse.position.ReadValue());if(current=="moving")maxPixel=Mathf.Max(maxPixel,px);}
 IEnumerator Observe(){while(true){yield return new WaitForEndOfFrame();if(frame==Time.frameCount)maxGap=Mathf.Max(maxGap,100*Vector3.Distance(shotOrigin,pose.visualMuzzle.position));}}
 IEnumerator Wait(float s){yield return new WaitForSecondsRealtime(s);}
 void Spawn(Vector3 center){if(target)Destroy(target);target=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),center,Quaternion.identity);target.GetComponent<EnemyAI>().enabled=false;shape=target.GetComponentInChildren<Collider>();target.transform.position+=center-shape.bounds.center;Physics.SyncTransforms();}
 IEnumerator Once(string name,bool hit=true){yield return Wait(.5f);current=name;var hp=target.GetComponent<EnemyHealth>().CurrentHealth;int count=w.TotalShots;single=true;fire=true;float end=Time.realtimeSinceStartup+2;while(w.TotalShots==count&&Time.realtimeSinceStartup<end)yield return null;fire=false;single=false;yield return new WaitForEndOfFrame();Check(name,w.TotalShots==count+1&&(target.GetComponent<EnemyHealth>().CurrentHealth<hp)==hit,$"damage={hp-target.GetComponent<EnemyHealth>().CurrentHealth}, distance={Vector3.Distance(w.LastShot.origin,w.LastShot.end):F3}m");yield return Wait(.15f);}
 IEnumerator Start(){
  move=FindAnyObjectByType<PlayerMovement>();w=move.GetComponent<PlayerWeapon>();pose=move.GetComponent<PlayerRiflePose>();rig=move.cameraRig;cam=rig.GetComponent<Camera>();foreach(var e in FindObjectsByType<EnemyAI>())e.enabled=false;
  mouse=InputSystem.AddDevice<Mouse>();key=InputSystem.AddDevice<Keyboard>();pad=InputSystem.AddDevice<Gamepad>();pointer=cam.pixelRect.center;w.ShotFired+=Shot;StartCoroutine(Observe());
  floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.transform.position=new Vector3(200,-.5f,200);floor.transform.localScale=new Vector3(250,1,250);var cc=move.GetComponent<CharacterController>();cc.enabled=false;move.transform.position=new Vector3(200,.05f,200);cc.enabled=true;Physics.SyncTransforms();yield return Wait(.5f);
  Spawn(move.transform.position+rig.PlanarForward*8+Vector3.up*1.2f);yield return Once("restart actual shot");
  current="moving";fire=true;sprint=true;stick=Vector2.right;var hp=target.GetComponent<EnemyHealth>().CurrentHealth;yield return Wait(.65f);Check("full input firing speed",Mathf.Abs(move.HorizontalSpeed-4)<.02f&&!move.IsSprinting,$"speed={move.HorizontalSpeed}");Check("moving shots hit",target.GetComponent<EnemyHealth>().CurrentHealth<hp,$"screen max={maxPixel:F4}px");stick=Vector2.zero;sprint=false;yield return Wait(.6f);Check("stop during fire",w.IsFiring&&move.HorizontalSpeed<.05f);fire=false;yield return Wait(.3f);
  toggle=true;fire=true;yield return Wait(.06f);toggle=false;fire=false;yield return Wait(.5f);Check("trigger held on view switch",rig.IsShoulderView&&!switchShot);
  look=new Vector2(0,rig.CurrentPitch/rig.stats.mouseSensitivity);yield return Wait(.5f);
  Spawn(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(98));yield return Once("Shoulder about 95m");
  Spawn(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(110));yield return Once("outside 100m",false);Check("range ends at 100m",Mathf.Abs(Vector3.Distance(w.LastShot.origin,w.LastShot.end)-100)<.001f);
  Spawn(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(13));yield return Wait(.6f);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="wall in front of barrel";wall.transform.position=w.muzzle.position+(w.AimPoint-w.muzzle.position).normalized*.25f;wall.transform.localScale=Vector3.one*.12f;Physics.SyncTransforms();yield return Wait(.3f);var selected=w.ResolveAimPoint();Check("camera sees past near wall",Vector3.Distance(shape.ClosestPoint(selected),selected)<.02f);yield return Once("near forward wall",false);Check("forward wall hit",w.LastShot.collider==wall.GetComponent<Collider>());wall.SetActive(false);yield return Once("near wall removed");
  ScreenCapture.CaptureScreenshot("Logs/Muzzle/after_edge_GameView.png");Check("shot-to-render <=2cm",maxGap<=2,$"max={maxGap:F6}cm shots={shotCount}");Check("stats unchanged",w.stats.damage==10&&w.stats.fireRate==5&&w.stats.range==100&&w.stats.magazineSize==30&&w.stats.reloadTime==2&&w.CurrentSpread()==0);Check("DONE",true);Destroy(gameObject);
 }
 void OnDestroy(){if(w)w.ShotFired-=Shot;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(key!=null&&key.added)InputSystem.RemoveDevice(key);if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);if(floor)Destroy(floor);if(target)Destroy(target);if(wall)Destroy(wall);}
}
