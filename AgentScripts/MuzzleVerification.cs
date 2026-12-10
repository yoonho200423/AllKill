using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;

public class MuzzleVerification : MonoBehaviour
{
 PlayerWeapon w; PlayerRiflePose pose; PlayerMovement move; AllKillCameraRig rig; Camera cam; StageManager stage;
 Keyboard keys; Mouse mouse; Gamepad pad; GameObject floor,target,cover; Collider targetCollider;
 bool fire,toggle,track=true,sprint,single; Vector2 stick,look; Key[] keyState=Array.Empty<Key>();Vector2 pointer;
 string label,current="startup"; readonly List<string> rows=new List<string>();
 readonly List<string> shots=new List<string>{"case,frame,eventOriginVisual_cm,renderedOriginVisual_cm,aimLineError_cm,screenError_px,hit,scheduledTime"};
 readonly List<double> cadenceTimes=new List<double>(); int shotFrame=-1;PlayerWeapon.ShotRecord last;float eventGap,lineGap,pixelGap;string shotCase;double maxRender,sumRender,maxAlign,sumAlign;int renderSamples,alignSamples;bool switchShot;
 public static string Run(string label){var f=new GameObject("Muzzle verification runtime only").AddComponent<MuzzleVerification>();f.label=label;return "started "+label;}
 void Save(){File.WriteAllLines("Logs/Muzzle/"+label+".txt",rows);File.WriteAllLines("Logs/Muzzle/"+label+"_shots.csv",shots);}
 void Check(string n,bool ok,string detail=""){rows.Add((ok?"PASS ":"FAIL ")+n+" "+detail);Save();}
 void Bind(){stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();w=move.GetComponent<PlayerWeapon>();pose=move.GetComponent<PlayerRiflePose>();rig=move.cameraRig;cam=rig.GetComponent<Camera>();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;w.ShotFired+=Shot;}
 void Update(){if(!move)return;InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=stick});InputSystem.QueueStateEvent(keys,new KeyboardState(sprint?new[]{Key.LeftShift}:keyState));if(track&&target&&!rig.IsShoulderView)pointer=cam.WorldToScreenPoint(targetCollider.bounds.center);var s=new MouseState{position=pointer,delta=look};if(fire)s=s.WithButton(MouseButton.Left);if(toggle)s=s.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,s);look=Vector2.zero;}
 void Shot(PlayerWeapon.ShotRecord shot){if(current=="cadence")cadenceTimes.Add(shot.scheduledTime);last=shot;shotFrame=Time.frameCount;shotCase=current;eventGap=Vector3.Distance(shot.origin,pose.visualMuzzle.position)*100;lineGap=Vector3.Cross((w.AimPoint-shot.origin),shot.direction).magnitude*100;var expected=rig.IsShoulderView?cam.pixelRect.center:mouse.position.ReadValue();pixelGap=Vector2.Distance(cam.WorldToScreenPoint(shot.end),expected);switchShot|=rig.ViewChangedThisFrame;if(single)fire=false;}
 IEnumerator Observe(){while(true){yield return new WaitForEndOfFrame();if(!w||!pose)continue;double a=Vector3.Distance(w.muzzle.position,pose.visualMuzzle.position)*100;maxAlign=Math.Max(maxAlign,a);sumAlign+=a;alignSamples++;if(shotFrame==Time.frameCount){double r=Vector3.Distance(last.origin,pose.visualMuzzle.position)*100;maxRender=Math.Max(maxRender,r);sumRender+=r;renderSamples++;shots.Add($"{shotCase},{shotFrame},{eventGap:F6},{r:F6},{lineGap:F6},{pixelGap:F4},{(last.collider?last.collider.name:"none")},{last.scheduledTime:F6}");Save();}}}
 IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
 void Teleport(){var c=move.GetComponent<CharacterController>();c.enabled=false;move.transform.SetPositionAndRotation(new Vector3(200,.05f,200),Quaternion.identity);c.enabled=true;Physics.SyncTransforms();}
 void SpawnTarget(Vector3 center){if(target)Destroy(target);target=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),center,Quaternion.identity);target.GetComponent<EnemyAI>().enabled=false;targetCollider=target.GetComponentsInChildren<Collider>().First(c=>c.enabled);target.transform.position+=center-targetCollider.bounds.center;Physics.SyncTransforms();}
 IEnumerator Toggle(){fire=false;toggle=true;yield return Wait(.06f);toggle=false;yield return Wait(.5f);}
 IEnumerator Pitch(float desired){look=new Vector2(0,(rig.CurrentPitch-desired)/rig.stats.mouseSensitivity);yield return Wait(.5f);}
 IEnumerator Once(string name,bool expectedHit=true){current=name;yield return Wait(.5f);if(!expectedHit){var selected=w.ResolveAimPoint();Check(name+" camera sees target",Vector3.Distance(targetCollider.ClosestPoint(selected),selected)<.02f);}float hp=target.GetComponent<EnemyHealth>().CurrentHealth;int before=w.TotalShots;single=true;fire=true;float until=Time.realtimeSinceStartup+2;while(w.TotalShots==before&&Time.realtimeSinceStartup<until)yield return null;fire=false;single=false;yield return new WaitForEndOfFrame();bool damaged=target.GetComponent<EnemyHealth>().CurrentHealth<hp;Check(name,w.TotalShots==before+1&&damaged==expectedHit,$"damage={hp-target.GetComponent<EnemyHealth>().CurrentHealth:F1}, hit={(w.LastShot.collider?w.LastShot.collider.name:"none")}, lineError_cm={lineGap:F5}, screenError_px={pixelGap:F3}");if(expectedHit){Check(name+" marker",FindAnyObjectByType<HitMarkerUI>().IsVisible);Check(name+" child collider",w.LastShot.collider&&w.LastShot.collider.transform!=target.transform&&w.LastShot.collider.GetComponentInParent<EnemyHealth>()==target.GetComponent<EnemyHealth>());Check(name+" aim precision",lineGap<.02f&&pixelGap<1f);}yield return Wait(.12f);}
 void Capture(string name){ScreenCapture.CaptureScreenshot("Logs/Muzzle/"+label+"_"+name+".png");}
 IEnumerator Start(){
  DontDestroyOnLoad(gameObject);Bind();keys=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();pad=InputSystem.AddDevice<Gamepad>();pointer=new Vector2(Screen.width/2,Screen.height/2);
  floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Muzzle verification floor";floor.transform.position=new Vector3(200,-.5f,200);floor.transform.localScale=new Vector3(250,1,250);Teleport();
  yield return Wait(.3f);if(rig.CursorReleased){fire=true;yield return Wait(.08f);fire=false;yield return Wait(.2f);}Check("input active",rig.GameplayInputAllowed);if(!rig.GameplayInputAllowed)yield break;StartCoroutine(Observe());
  foreach(float d in new[]{3f,8f,15f}){SpawnTarget(move.transform.position+Vector3.forward*d+Vector3.up*1.2f);yield return Wait(.5f);var vp=cam.WorldToViewportPoint(targetCollider.bounds.center);Check("Top target visible "+d,vp.x>=0&&vp.x<=1&&vp.y>=0&&vp.y<=1,$"viewport={vp}");yield return Once("Top_"+d+"m");}
  foreach(float h in new[]{4.5f,.4f}){SpawnTarget(new Vector3(200,h,208));yield return Once("Top_height_"+h);}
  current="Top_Walk";stick=Vector2.up;yield return Wait(.7f);Check("Walk speed",Mathf.Abs(move.HorizontalSpeed-4)<.02f);Capture(current);current="Top_Run";sprint=true;yield return Wait(.7f);Check("Run speed",Mathf.Abs(move.HorizontalSpeed-6.5f)<.02f);Capture(current);stick=Vector2.zero;sprint=false;yield return Wait(.9f);Teleport();
  SpawnTarget(new Vector3(207,1.2f,208));yield return Wait(.5f);keyState=new[]{Key.Q};yield return Wait(.1f);keyState=Array.Empty<Key>();yield return Wait(.5f);yield return Once("Top_after_Q");Capture("Q");
  yield return Toggle();Check("Top to Shoulder",rig.IsShoulderView);track=false;yield return Pitch(0);
  foreach(float d in new[]{3f,15f,60f}){SpawnTarget(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(d+3));yield return Once("Shoulder_"+d+"m");}
  foreach(float pitch in new[]{-20f,8f}){yield return Pitch(pitch);SpawnTarget(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(10));yield return Once("Shoulder_pitch_"+pitch);}
  yield return Pitch(0);SpawnTarget(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(18));yield return Wait(.5f);
  current="Shoulder_Walk";stick=Vector2.up;yield return Wait(.6f);Capture(current);current="Shoulder_Run";sprint=true;yield return Wait(.6f);Capture(current);stick=Vector2.zero;sprint=false;yield return Wait(.9f);
  SpawnTarget(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(15));stick=new Vector2(.1f,0);yield return Once("moving_fire");Check("firing walk capped",move.HorizontalSpeed<=4.01f);stick=Vector2.zero;yield return Wait(.9f);Check("stop while holding rifle",move.HorizontalSpeed<.05f);Capture("Shoulder");
  SpawnTarget(cam.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(15));yield return Wait(.5f);
  // A small body-to-muzzle obstruction remains below the camera sight ray.
  cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.name="thin body-barrel cover";var anchor=move.transform.position+Vector3.up*w.stats.aimPlaneHeight;cover.transform.position=Vector3.Lerp(anchor,w.muzzle.position,.55f);cover.transform.localScale=Vector3.one*.08f;Physics.SyncTransforms();yield return Once("body_barrel_cover",false);Check("body cover selected",w.LastShot.collider==cover.GetComponent<Collider>());cover.SetActive(false);yield return Wait(.15f);
  cover.transform.position=w.muzzle.position;cover.transform.localScale=Vector3.one*.08f;cover.SetActive(true);Physics.SyncTransforms();yield return Once("muzzle_overlap",false);Check("overlap cover selected",w.LastShot.collider==cover.GetComponent<Collider>());cover.SetActive(false);yield return Once("cover_removed");
  // Scheduled cadence is checked without altering weapon stats.
  current="cadence";int count=w.TotalShots;double start=Time.realtimeSinceStartupAsDouble;fire=true;yield return Wait(.65f);fire=false;yield return Wait(.05f);Check("5 per second cadence",cadenceTimes.Count>=3&&cadenceTimes.Zip(cadenceTimes.Skip(1),(a,b)=>Math.Abs(b-a-.2)<.00001).All(x=>x),$"shots={w.TotalShots-count}, intervals="+string.Join("/",cadenceTimes.Zip(cadenceTimes.Skip(1),(a,b)=>(b-a).ToString("F6"))));
  keyState=new[]{Key.R};yield return Wait(.08f);keyState=Array.Empty<Key>();Check("reload ring",w.IsReloading&&FindAnyObjectByType<ReloadRingUI>().IsVisible);count=w.TotalShots;fire=true;yield return Wait(.15f);Check("reload blocks fire",w.TotalShots==count);fire=false;yield return Wait(1.95f);Check("reload 30 rounds",!w.IsReloading&&w.Ammo==30);
  yield return Toggle();Check("Shoulder to Top",!rig.IsShoulderView);Check("no switch-frame shot",!switchShot);track=true;SpawnTarget(move.transform.position+rig.PlanarForward*8+Vector3.up*1.2f);yield return Once("Top_after_switch");
  float ownHealth=stage.player.CurrentHealth;Check("no self damage",ownHealth==100);stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);count=w.TotalShots;fire=true;yield return Wait(.3f);fire=false;Check("gameover stops firing",stage.player.IsDead&&w.TotalShots==count);var old=w;w.ShotFired-=Shot;FindAnyObjectByType<StageHUD>().RestartButton.onClick.Invoke();yield return Wait(.8f);Bind();Check("restart binding",old==null&&w.muzzle!=null&&(label=="before"||w.muzzle==pose.visualMuzzle));yield return Wait(.3f);
  rows.Add($"METRIC EndOfFrame alignment samples={alignSamples}, max_cm={maxAlign:F6}, mean_cm={sumAlign/Math.Max(1,alignSamples):F6}");rows.Add($"METRIC Shot-to-render samples={renderSamples}, max_cm={maxRender:F6}, mean_cm={sumRender/Math.Max(1,renderSamples):F6}");if(label!="before")Check("alignment <=2cm",maxAlign<=2&&maxRender<=2);Check("DONE",true);Save();Destroy(gameObject);
 }
 void OnDestroy(){if(w)w.ShotFired-=Shot;if(keys!=null&&keys.added)InputSystem.RemoveDevice(keys);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);if(floor)Destroy(floor);if(target)Destroy(target);if(cover)Destroy(cover);}
}
