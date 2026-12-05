#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

public sealed class ReloadRingFinalVerification : MonoBehaviour
{
    StageManager stage; PlayerWeapon weapon; AimReticleUI aim; ReloadRingUI ring;
    Mouse mouse; Keyboard keyboard;
    readonly List<string> log = new List<string>();
    const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic;
    void Check(string name, bool ok) { log.Add((ok ? "PASS " : "FAIL ")+name); System.IO.File.WriteAllLines("Logs/ReloadRingFinalVerification.txt",log); }
    IEnumerator Wait(float t) { yield return new WaitForSecondsRealtime(t); }
    void Bind() { stage=FindAnyObjectByType<StageManager>(); weapon=stage.player.GetComponent<PlayerWeapon>(); aim=FindAnyObjectByType<AimReticleUI>(); ring=aim.GetComponent<ReloadRingUI>(); foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false; }
    void Pointer(Vector2 p,bool down=false) { var s=new MouseState{position=p}; if(down)s=s.WithButton(MouseButton.Left); InputSystem.QueueStateEvent(mouse,s); }
    IEnumerator Reload()
    {
        var p=new Vector2(Screen.width*.5f,Screen.height*.5f);
        if(aim.cameraRig.CursorReleased){Pointer(p,true);yield return Wait(.1f);Pointer(p);yield return Wait(.1f);}
        Pointer(p,true);yield return Wait(.25f);Pointer(p);yield return Wait(.1f);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return Wait(.05f);InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        yield return new WaitForEndOfFrame(); Check("R starts reload with visible ring",weapon.IsReloading&&ring.IsVisible);
    }
    IEnumerator BlockedR(string name)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return Wait(.1f);InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        Check(name+" R ignored",!weapon.IsReloading&&!ring.IsVisible&&!weapon.BeginReload());
    }
    IEnumerator Restart(string name)
    {
        var oldRing=ring; var oldWeapon=weapon; var oldAim=aim;
        var p=RectTransformUtility.WorldToScreenPoint(null,FindAnyObjectByType<StageHUD>().RestartButton.transform.position);
        Pointer(p);yield return Wait(.1f);Pointer(p,true);yield return Wait(.1f);Pointer(p);
        float deadline=Time.realtimeSinceStartup+8;while(oldRing!=null&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return Wait(.3f);Bind();
        Check(name+" button reload resets state",oldRing==null&&oldWeapon==null&&oldAim==null&&stage.RemainingEnemies==7&&stage.player.CurrentHealth==100&&weapon.Ammo==weapon.stats.magazineSize&&!weapon.IsReloading&&!ring.IsVisible&&ring.Fill==0);
        Check(name+" single ring instance",FindObjectsByType<ReloadRingUI>().Length==1&&FindObjectsByType<ReloadRingGraphic>(FindObjectsInactive.Include).Length==1);
        var subscribers=(System.Delegate)typeof(PlayerWeapon).GetField("EnemyHitConfirmed",Flags).GetValue(weapon);int count=0;if(subscribers!=null)foreach(var d in subscribers.GetInvocationList())if(d.Target is HitMarkerUI)count++;
        Check(name+" single hit UI subscription",count==1);
        yield return Reload();Check(name+" first reload uses fresh timer",weapon.ReloadRemainingFraction>.85f);
    }
    void Move(Vector3 p){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);mouse=InputSystem.AddDevice<Mouse>();keyboard=InputSystem.AddDevice<Keyboard>();Bind();yield return Wait(.3f);
        yield return Reload();
        var field=typeof(ReloadRingUI).GetField("aim",Flags);field.SetValue(ring,null);yield return new WaitForEndOfFrame();Check("missing aim hides safely",!ring.IsVisible);field.SetValue(ring,aim);
        var rect=aim.reticle;aim.reticle=null;yield return new WaitForEndOfFrame();Check("missing reticle hides safely",!ring.IsVisible);aim.reticle=rect;
        var camera=aim.cameraRig;aim.cameraRig=null;var w=aim.weapon;aim.weapon=null;yield return new WaitForEndOfFrame();Check("missing weapon and camera hides safely",!ring.IsVisible);aim.cameraRig=camera;aim.weapon=w;
        aim.enabled=false;yield return new WaitForEndOfFrame();Check("disabled aim hides ring",!ring.IsVisible);aim.enabled=true;
        ring.enabled=false;yield return new WaitForEndOfFrame();Check("disabled ring hides",!ring.IsVisible);ring.enabled=true;
        weapon.enabled=false;yield return new WaitForEndOfFrame();Check("disabled weapon cancels and hides",!ring.IsVisible&&!weapon.IsReloading);weapon.enabled=true;
        yield return Reload();stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);yield return new WaitForEndOfFrame();yield return BlockedR("GameOver");
        yield return Restart("GameOver");yield return Wait(2.1f);
        Move(stage.goal.transform.position+new Vector3(0,-.7f,-10));yield return Wait(.1f);
        yield return Reload();foreach(var e in stage.enemies)e.TakeDamage(1000,Vector3.zero,Vector3.forward);
        Check("all seven defeated during reload; not yet clear",stage.RemainingEnemies==0&&!stage.IsCleared&&weapon.IsReloading);
        ScreenCapture.CaptureScreenshot("Screenshots/ReloadRing_BeforeClear.png");yield return Wait(.15f);
        Move(stage.goal.transform.position+new Vector3(0,-.7f,0));
        float timeout=Time.realtimeSinceStartup+1;while(!stage.IsCleared&&Time.realtimeSinceStartup<timeout)yield return null;
        yield return new WaitForEndOfFrame();Check("goal clear immediately hides ring",stage.IsCleared&&!ring.IsVisible&&!weapon.IsReloading);
        ScreenCapture.CaptureScreenshot("Screenshots/ReloadRing_Clear.png");yield return BlockedR("StageClear");
        yield return Restart("StageClear");yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot("Screenshots/ReloadRing_AfterRestart.png");yield return Wait(2.2f);
        Check("fresh reload completes without stale timer",!ring.IsVisible&&!weapon.IsReloading&&weapon.Ammo==weapon.stats.magazineSize);
        Check("DONE",true);
    }
    void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);}
}
#endif

