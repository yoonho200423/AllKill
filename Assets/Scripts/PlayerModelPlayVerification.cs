#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

public sealed class PlayerModelPlayVerification : MonoBehaviour
{
    StageManager stage; PlayerMovement move; PlayerWeapon weapon; AimReticleUI aim;
    Mouse mouse; Keyboard keyboard; GameObject target;
    readonly List<string> log=new List<string>();
    void Check(string name,bool pass,string details="") {log.Add((pass?"PASS ":"FAIL ")+name+" "+details);System.IO.File.WriteAllLines("Logs/PlayerModelVerification.txt",log);}
    IEnumerator Wait(float seconds){yield return new WaitForSecondsRealtime(seconds);}
    void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
    void Pointer(Vector2 p,bool left=false,bool right=false){var s=new MouseState{position=p};if(left)s=s.WithButton(MouseButton.Left);if(right)s=s.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,s);}
    void Bind(){stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();weapon=move.GetComponent<PlayerWeapon>();aim=FindAnyObjectByType<AimReticleUI>();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;}
    void Teleport(Vector3 p){var cc=move.GetComponent<CharacterController>();cc.enabled=false;move.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    void Structure(string phase)
    {
        var model=move.transform.Find("CharacterModel");var animator=model.GetComponent<Animator>();var skin=model.GetComponentInChildren<SkinnedMeshRenderer>();
        Check(phase+" model and valid Humanoid",animator.avatar.isValid&&animator.avatar.isHuman&&skin.enabled&&!skin.forceRenderingOff&&skin.bones.All(b=>b!=null));
        Check(phase+" single Animator, no model physics",move.GetComponentsInChildren<Animator>().Length==1&&model.GetComponentsInChildren<Collider>().Length==0&&model.GetComponentsInChildren<Rigidbody>().Length==0&&!animator.applyRootMotion&&animator.runtimeAnimatorController==null);
        Check(phase+" capsule hidden and camera root unchanged",!move.transform.Find("Visual").GetComponent<Renderer>().enabled&&aim.cameraRig.target==move.transform);
        Check(phase+" muzzle unchanged",weapon.muzzle.localPosition==new Vector3(0,0,.3f)&&weapon.aimPivot.localPosition==new Vector3(.25f,1.2f,.35f));
        var mesh=new Mesh();skin.BakeMesh(mesh,true);var vertices=mesh.vertices.Select(v=>skin.transform.TransformPoint(v)).ToArray();float bottom=vertices.Min(v=>v.y),top=vertices.Max(v=>v.y);Destroy(mesh);
        Check(phase+" height 1.8m and feet aligned",Mathf.Abs(top-bottom-1.8f)<.01f&&Mathf.Abs(bottom-move.transform.position.y)<.01f,$"height={top-bottom:F4}, feet-root={bottom-move.transform.position.y:F4}");
        var forward=Vector3.ProjectOnPlane(animator.GetBoneTransform(HumanBodyBones.LeftToes).position-animator.GetBoneTransform(HumanBodyBones.LeftFoot).position,Vector3.up).normalized;
        Check(phase+" model forward matches root",Vector3.Dot(forward,move.transform.forward)>.99f);
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);mouse=InputSystem.AddDevice<Mouse>();keyboard=InputSystem.AddDevice<Keyboard>();Bind();yield return Wait(.3f);
        var p=new Vector2(Screen.width*.5f,Screen.height*.7f);
        if(aim.cameraRig.CursorReleased){Pointer(p,true);yield return Wait(.1f);Pointer(p);yield return Wait(.1f);}
        Teleport(new Vector3(-28,.05f,-40));yield return Wait(.3f);Structure("initial");
        foreach(var key in new[]{Key.W,Key.A,Key.S,Key.D}){var before=move.transform.position;Keys(key);yield return Wait(.3f);Check("WASD "+key,Vector3.Distance(before,move.transform.position)>.5f&&Mathf.Abs(move.HorizontalSpeed-4)<.01f);Keys();yield return Wait(.15f);}
        Keys(Key.W,Key.LeftShift);yield return Wait(.4f);Check("Shift sprint 6.5",move.IsSprinting&&Mathf.Abs(move.HorizontalSpeed-6.5f)<.01f);Keys();yield return Wait(.15f);
        p=Camera.main.WorldToScreenPoint(move.transform.position+Vector3.forward*10);Pointer(p);yield return Wait(.4f);
        Check("model follows aim rotation",Vector3.Dot(move.transform.forward,Vector3.forward)>.95f);
        ScreenCapture.CaptureScreenshot("Screenshots/PlayerModel_Top.png");yield return Wait(.2f);
        p=Camera.main.WorldToScreenPoint(move.transform.position+Vector3.right*10);Pointer(p);yield return Wait(.15f);var yaw=aim.cameraRig.TargetYaw;Keys(Key.Q);yield return Wait(.05f);Keys();yield return Wait(.4f);Check("Q rotation",Mathf.Abs(Mathf.DeltaAngle(yaw,aim.cameraRig.TargetYaw))>45);ScreenCapture.CaptureScreenshot("Screenshots/PlayerModel_Q.png");yield return Wait(.2f);
        Pointer(p,false,true);yield return Wait(.05f);Pointer(p);yield return Wait(.5f);
        var skin=move.GetComponentInChildren<SkinnedMeshRenderer>();Check("shoulder visible and camera outside model",aim.cameraRig.IsShoulderView&&!skin.forceRenderingOff&&Vector3.Distance(skin.bounds.ClosestPoint(Camera.main.transform.position),Camera.main.transform.position)>Camera.main.nearClipPlane);
        ScreenCapture.CaptureScreenshot("Screenshots/PlayerModel_Shoulder.png");yield return Wait(.3f);
        Pointer(p,false,true);yield return Wait(.05f);Pointer(p);yield return Wait(.5f);
        Teleport(new Vector3(-28,.05f,-40));
        target=Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),new Vector3(-28,.05f,-30),Quaternion.identity);target.GetComponent<EnemyAI>().enabled=false;yield return Wait(.3f);
        p=Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);Pointer(p);yield return Wait(.3f);
        var enemy=target.GetComponent<EnemyHealth>();float hp=enemy.CurrentHealth;int shots=weapon.TotalShots;Pointer(p,true);
        float deadline=Time.realtimeSinceStartup+2;while(shots==weapon.TotalShots&&Time.realtimeSinceStartup<deadline)yield return null;Pointer(p);yield return new WaitForEndOfFrame();
        Check("actual shot damage and hit marker",enemy.CurrentHealth==hp-10&&aim.GetComponent<HitMarkerUI>().IsVisible,$"HP {hp}->{enemy.CurrentHealth}");
        Check("no self hit",weapon.LastShot.collider!=null&&!weapon.LastShot.collider.transform.IsChildOf(move.transform)&&stage.player.CurrentHealth==100);
        Keys(Key.R);yield return Wait(.05f);Keys();yield return new WaitForEndOfFrame();Check("reload ring preserved",weapon.IsReloading&&aim.GetComponent<ReloadRingUI>().IsVisible);
        stage.player.TakeDamage(10,Vector3.zero,Vector3.forward);Check("player damage",stage.player.CurrentHealth==90);
        stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);yield return new WaitForEndOfFrame();Check("GameOver blocks input",stage.player.IsDead&&!move.enabled&&!weapon.enabled&&FindAnyObjectByType<StageHUD>().RestartButton.gameObject.activeInHierarchy);
        ScreenCapture.CaptureScreenshot("Screenshots/PlayerModel_GameOver.png");yield return Wait(.2f);
        var old=move;var button=FindAnyObjectByType<StageHUD>().RestartButton;p=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);Pointer(p);yield return Wait(.1f);Pointer(p,true);yield return Wait(.1f);Pointer(p);
        deadline=Time.realtimeSinceStartup+8;while(old!=null&&Time.realtimeSinceStartup<deadline)yield return null;yield return Wait(.3f);Bind();Structure("restart");
        Check("button restart reset",old==null&&stage.player.CurrentHealth==100&&weapon.Ammo==30&&stage.RemainingEnemies==7);
        ScreenCapture.CaptureScreenshot("Screenshots/PlayerModel_Restart.png");Check("DONE",true);
    }
    void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(target!=null)Destroy(target);}
}
#endif

