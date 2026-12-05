#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class LocomotionPlayVerification : MonoBehaviour
{
    public bool captureScreenshots=true;
    public bool stopsOnly;
    StageManager stage; PlayerMovement move; PlayerWeapon weapon; AimReticleUI aim; Animator animator; PlayerLocomotionAnimation bridge;
    Keyboard keyboard; Mouse mouse; bool track=true; GameObject target;
    readonly List<string> log=new List<string>();
    void Check(string n,bool ok,string detail=""){log.Add((ok?"PASS ":"FAIL ")+n+" "+detail);System.IO.File.WriteAllLines(stopsOnly?"Logs/LocomotionStopVerification.txt":"Logs/LocomotionVerification.txt",log);}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
    void Pointer(Vector2 p,bool left=false,bool right=false){var s=new MouseState{position=p};if(left)s=s.WithButton(MouseButton.Left);if(right)s=s.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,s);}
    void Bind(){stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();weapon=move.GetComponent<PlayerWeapon>();aim=FindAnyObjectByType<AimReticleUI>();bridge=move.GetComponent<PlayerLocomotionAnimation>();animator=bridge.animator;foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;}
    void Update(){if(track&&move!=null&&aim!=null&&!aim.cameraRig.IsShoulderView)Pointer(Camera.main.WorldToScreenPoint(move.transform.position+aim.cameraRig.PlanarForward*10));}
    void Teleport(){var cc=move.GetComponent<CharacterController>();cc.enabled=false;move.transform.position=new Vector3(-28,.05f,-40);cc.enabled=true;Physics.SyncTransforms();}
    Quaternion[] Pose()=>new[]{HumanBodyBones.LeftUpperLeg,HumanBodyBones.RightUpperLeg,HumanBodyBones.LeftUpperArm,HumanBodyBones.RightUpperArm,HumanBodyBones.Hips}.Select(b=>animator.GetBoneTransform(b).localRotation).ToArray();
    float Difference(Quaternion[] a)=>Pose().Zip(a,(x,y)=>Quaternion.Angle(x,y)).Max();
    Vector3[] Mesh(){var skin=move.GetComponentInChildren<SkinnedMeshRenderer>();var m=new Mesh();skin.BakeMesh(m,true);var v=m.vertices;Destroy(m);return v;}
    IEnumerator Gait(string view,Key key,bool run)
    {
        Teleport();yield return Wait(.2f);Keys(run?new[]{key,Key.LeftShift}:new[]{key});yield return Wait(.4f);
        string state=run?"Run":"Walk";var pose=Pose();var mesh=Mesh();float time=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        var actual=bridge.LocalVelocity;var name=view+" "+state+" "+key;
        var expected=key==Key.W?Vector3.forward:key==Key.S?Vector3.back:key==Key.A?Vector3.left:Vector3.right;
        Check(name+" state/direction/speed",animator.GetCurrentAnimatorStateInfo(0).IsName(state)&&Vector3.Dot(actual.normalized,expected)>.9f&&Mathf.Abs(move.HorizontalSpeed-(run?6.5f:4))<.02f,$"local={actual}, stateTime={time:F3}");
        if(captureScreenshots&&(key==Key.W||(!run&&view=="Shoulder")))ScreenCapture.CaptureScreenshot("Screenshots/Anim_"+view+"_"+state+"_"+key+"_A.png");
        yield return Wait(.11f);var changed=Mesh().Zip(mesh,(x,y)=>(x-y).sqrMagnitude>.000001f).Count(v=>v);
        Check(name+" bones and skinned mesh animate",Difference(pose)>.1f&&changed>100&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime>time,$"boneDelta={Difference(pose):F2} degrees, changedVertices={changed}");
        if(captureScreenshots&&(key==Key.W||(!run&&view=="Shoulder")))ScreenCapture.CaptureScreenshot("Screenshots/Anim_"+view+"_"+state+"_"+key+"_B.png");
        Keys();yield return Wait(.35f);Check(name+" stops to Idle",animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")&&bridge.LocalVelocity.magnitude<.05f);
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();Bind();yield return Wait(.3f);track=false;
        var p=new Vector2(Screen.width*.5f,Screen.height*.7f);if(aim.cameraRig.CursorReleased){Pointer(p,true);yield return Wait(.1f);Pointer(p);yield return Wait(.1f);}track=true;Teleport();yield return Wait(.5f);
        var pose=Pose();var position=move.transform.position;var modelPos=animator.transform.localPosition;var modelRot=animator.transform.localRotation;yield return Wait(.4f);
        Check("Idle actual bone motion without root drift",animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")&&Difference(pose)>.01f&&Vector3.Distance(position,move.transform.position)<.001f&&!animator.applyRootMotion);
        if(stopsOnly){for(int i=0;i<3;i++)yield return Gait("Top",Key.W,true);track=false;Pointer(p,false,true);yield return Wait(.05f);Pointer(p);yield return Wait(.5f);for(int i=0;i<3;i++)yield return Gait("Shoulder",Key.W,true);Check("DONE",true);yield break;}
        foreach(var view in new[]{"Top","Shoulder"}){
            if(view=="Shoulder"){track=false;Pointer(p,false,true);yield return Wait(.05f);Pointer(p);yield return Wait(.5f);}
            foreach(var run in new[]{false,true})foreach(var key in new[]{Key.W,Key.S,Key.A,Key.D})yield return Gait(view,key,run);
        }
        track=false;Pointer(p,false,true);yield return Wait(.05f);Pointer(p);yield return Wait(.4f);Teleport();p=Camera.main.WorldToScreenPoint(move.transform.position+Vector3.right*10);Pointer(p);yield return Wait(.1f);Keys(Key.Q);yield return Wait(.05f);Keys();yield return Wait(.4f);track=true;yield return Gait("TopAfterQ",Key.W,false);
        Check("model transform and physics unchanged",Vector3.Distance(modelPos,animator.transform.localPosition)<.00001f&&Quaternion.Angle(modelRot,animator.transform.localRotation)<.01f&&Mathf.Abs(animator.transform.localScale.x-.969525f)<.00001f&&move.GetComponent<CharacterController>().height==1.8f);
        track=false;Teleport();target=Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),new Vector3(-28,.05f,-30),Quaternion.identity);target.GetComponent<EnemyAI>().enabled=false;yield return Wait(.3f);
        p=Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);Pointer(p);yield return Wait(.3f);var enemy=target.GetComponent<EnemyHealth>();int shots=weapon.TotalShots;Pointer(p,true);float deadline=Time.realtimeSinceStartup+2;while(shots==weapon.TotalShots&&Time.realtimeSinceStartup<deadline)yield return null;yield return new WaitForEndOfFrame();Check("actual shot and hit marker",enemy.CurrentHealth<100&&aim.GetComponent<HitMarkerUI>().IsVisible);
        Keys(Key.W,Key.LeftShift);yield return Wait(.4f);Check("firing movement stays Walk at 4",weapon.IsFiring&&!move.IsSprinting&&Mathf.Abs(move.HorizontalSpeed-4)<.01f&&animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"));Pointer(p);Keys();yield return Wait(.35f);
        Keys(Key.R);yield return Wait(.05f);Keys();yield return new WaitForEndOfFrame();Check("reload ring works",weapon.IsReloading&&aim.GetComponent<ReloadRingUI>().IsVisible);yield return Wait(2.1f);Check("weapon timer independent",!weapon.IsReloading&&weapon.Ammo==30);
        track=true;Keys(Key.W);yield return Wait(.4f);stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);Keys();yield return Wait(.1f);pose=Pose();float stopped=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;yield return Wait(.3f);Check("GameOver freezes locomotion",animator.speed==0&&Difference(pose)<.001f&&animator.GetCurrentAnimatorStateInfo(0).normalizedTime==stopped);track=false;
        var old=animator;p=RectTransformUtility.WorldToScreenPoint(null,FindAnyObjectByType<StageHUD>().RestartButton.transform.position);Pointer(p);yield return Wait(.1f);Pointer(p,true);yield return Wait(.1f);Pointer(p);deadline=Time.realtimeSinceStartup+8;while(old!=null&&Time.realtimeSinceStartup<deadline)yield return null;yield return Wait(.4f);Bind();pose=Pose();yield return Wait(.4f);
        Check("restart one Animator and animated Idle",old==null&&move.GetComponentsInChildren<Animator>().Length==1&&animator.GetCurrentAnimatorStateInfo(0).IsName("Idle")&&animator.speed==1&&Difference(pose)>.01f);Check("DONE",true);
    }
    void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(target!=null)Destroy(target);}
}
#endif
