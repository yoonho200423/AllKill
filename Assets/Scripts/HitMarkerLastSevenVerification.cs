#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public sealed class HitMarkerLastSevenVerification : MonoBehaviour
{
    StageManager manager; PlayerWeapon weapon; AimReticleUI aim; HitMarkerUI marker;
    Mouse mouse; GameObject target;
    readonly List<string> log=new List<string>();
    int events; bool moving; float maxOffset; int movingFrames;
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    void Check(string name,bool pass,string detail=""){log.Add((pass?"PASS ":"FAIL ")+name+" "+detail);System.IO.File.WriteAllLines("Logs/HitMarkerLastSeven.txt",log);}
    void Bind(){manager=FindAnyObjectByType<StageManager>();weapon=manager.player.GetComponent<PlayerWeapon>();aim=FindAnyObjectByType<AimReticleUI>();marker=aim.GetComponent<HitMarkerUI>();weapon.EnemyHitConfirmed+=Hit;}
    void Hit(bool killed){events++;}
    void Pointer(Vector2 p,bool down=false){var s=new MouseState{position=p};if(down)s=s.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,s);}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    void Move(Vector3 p){var cc=manager.player.GetComponent<CharacterController>();cc.enabled=false;manager.player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    void Confirm(bool kill)=>typeof(HitMarkerUI).GetMethod("Confirm",Flags).Invoke(marker,new object[]{kill});
    IEnumerator Setup()
    {
        foreach(var e in manager.enemies)e.GetComponent<EnemyAI>().enabled=false;
        Move(new Vector3(-28,.05f,-40));
        target=Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),new Vector3(-28,.05f,-30),Quaternion.identity);
        target.GetComponent<EnemyAI>().enabled=false;
        yield return Wait(.3f);
        if(aim.cameraRig.CursorReleased){Pointer(Vector2.one*300,true);yield return Wait(.1f);Pointer(Vector2.one*300);yield return Wait(.1f);}
    }
    IEnumerator OneShot(string name)
    {
        var e=target.GetComponent<EnemyHealth>();var hp=e.CurrentHealth;var before=events;var shots=weapon.TotalShots;
        var p=(Vector2)Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);
        Pointer(p);yield return Wait(.2f);Pointer(p,true);
        float deadline=Time.realtimeSinceStartup+2;
        while(weapon.TotalShots==shots&&Time.realtimeSinceStartup<deadline)yield return null;
        Pointer(p);
        yield return new WaitForEndOfFrame();
        Check(name,weapon.TotalShots==shots+1&&events==before+1&&e.CurrentHealth==hp-10&&marker.IsVisible,$"HP {hp}->{e.CurrentHealth}, events {events-before}");
        ScreenCapture.CaptureScreenshot("Screenshots/LastSeven_"+name+".png");
        yield return Wait(.3f);
    }
    void LateUpdate()
    {
        if(!moving||!marker.IsVisible)return;
        var a=RectTransformUtility.WorldToScreenPoint(null,aim.reticle.position);
        var b=RectTransformUtility.WorldToScreenPoint(null,aim.reticle.Find("Hit marker").position);
        maxOffset=Mathf.Max(maxOffset,Vector2.Distance(a,b));movingFrames++;
    }
    IEnumerator Restart()
    {
        var oldMarker=marker;var oldWeapon=weapon;
        var h=FindAnyObjectByType<StageHUD>();var p=RectTransformUtility.WorldToScreenPoint(null,h.RestartButton.transform.position);
        weapon.EnemyHitConfirmed-=Hit;
        Pointer(p);yield return Wait(.1f);Pointer(p,true);yield return Wait(.1f);Pointer(p);
        var deadline=Time.realtimeSinceStartup+6;
        while(oldMarker!=null&&Time.realtimeSinceStartup<deadline)yield return null;
        yield return Wait(.3f);Bind();
        Check("restart reset",oldMarker==null&&oldWeapon==null&&manager.RemainingEnemies==7&&manager.player.CurrentHealth==100&&!marker.IsVisible);
        var subscribers=(System.Delegate)typeof(PlayerWeapon).GetField("EnemyHitConfirmed",Flags).GetValue(weapon);
        int ui=0;foreach(var d in subscribers.GetInvocationList())if(d.Target is HitMarkerUI)ui++;
        Check("one UI subscriber after reload",ui==1&&FindObjectsByType<HitMarkerUI>().Length==1,$"UI subscribers={ui}");
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);mouse=InputSystem.AddDevice<Mouse>();Bind();yield return Setup();
        var p=(Vector2)Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);
        var before=events;moving=true;
        for(int i=0;i<100;i++){Pointer(p+new Vector2(Mathf.Sin(i*.15f)*6,Mathf.Cos(i*.15f)*4),true);yield return null;}
        Pointer(p);moving=false;
        Check("moving pointer actual firing",events>before&&movingFrames>0&&maxOffset<.01f,$"hits={events-before} visibleFrames={movingFrames} screenDelta={maxOffset}");
        yield return Wait(.3f);
        Confirm(false);yield return Wait(.06f);Confirm(false);
        var expiry=(float)typeof(HitMarkerUI).GetField("expires",Flags).GetValue(marker);var second=Time.unscaledTime;
        yield return Wait(.07f);Check("refresh survives first expiry",marker.IsVisible&&Mathf.Abs(expiry-second-.12f)<.01f);
        yield return Wait(.07f);Check("refresh expires after second",!marker.IsVisible);
        // Real normal/kill shots preserve the production fire interval.
        var enemy=target.GetComponent<EnemyHealth>();
        if(enemy.CurrentHealth>20)enemy.TakeDamage(enemy.CurrentHealth-20,Vector3.zero,Vector3.forward);
        yield return OneShot("normalBeforeKill");yield return OneShot("killAfterNormal");
        var images=aim.reticle.Find("Hit marker").GetComponentsInChildren<Image>(true);
        Check("actual kill red",images[0].color==Color.red);
        Confirm(false);Confirm(true);Confirm(false);yield return Wait(.13f);
        Check("overlap priority event test",marker.IsVisible&&images[0].color==Color.red);
        yield return Wait(.1f);
        for(int cycle=0;cycle<2;cycle++){
            manager.player.TakeDamage(1000,Vector3.zero,Vector3.forward);yield return Wait(.1f);
            yield return Restart();yield return Setup();yield return OneShot("firstHitAfterReload"+cycle);
        }
        foreach(var e in manager.enemies)e.TakeDamage(1000,Vector3.zero,Vector3.forward);
        Move(manager.goal.transform.position+new Vector3(0,-.7f,-10));yield return Wait(.1f);
        Confirm(true);Move(manager.goal.transform.position+new Vector3(0,-.7f,0));
        yield return Wait(.08f);Check("clear hides marker",manager.IsCleared&&!marker.IsVisible);
        var count=events;Confirm(false);Pointer(p,true);yield return Wait(.1f);Pointer(p);
        Check("clear rejects feedback and shooting",!marker.IsVisible&&events==count);
        ScreenCapture.CaptureScreenshot("Screenshots/LastSeven_Clear.png");
        Check("DONE",true);
    }
    void OnDestroy(){if(weapon!=null)weapon.EnemyHitConfirmed-=Hit;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(target!=null)Destroy(target);}
}
#endif
