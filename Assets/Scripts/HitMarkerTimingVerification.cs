#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
[DefaultExecutionOrder(300)]
public sealed class HitMarkerTimingVerification : MonoBehaviour
{
    Mouse mouse; Keyboard keyboard; GameObject authored,target;
    PlayerWeapon weapon; AimReticleUI aim; HitMarkerUI marker;
    readonly List<string> rows=new List<string>();
    int events; float startU,startT,previousU; bool measuring,capture; string label;
    void Hit(bool killed) { events++; if(!measuring){startU=Time.unscaledTime;startT=Time.time;previousU=startU;measuring=true;} }
    void LateUpdate()
    {
        if(!measuring)return;
        if(marker.IsVisible){previousU=Time.unscaledTime;return;}
        rows.Add($"{label},{events},{startT:F6},{Time.time:F6},{startU:F6},{Time.unscaledTime:F6},{Time.unscaledTime-startU:F6},{previousU-startU:F6},{Time.unscaledDeltaTime:F6}");
        measuring=false; Flush();
    }
    void Flush()=>System.IO.File.WriteAllLines("Logs/HitMarkerTiming.csv",rows);
    void Pointer(Vector2 p,bool down=false,bool right=false){var s=new MouseState{position=p};if(down)s=s.WithButton(MouseButton.Left);if(right)s=s.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,s);}
    IEnumerator Wait(float s){yield return new WaitForSecondsRealtime(s);}
    IEnumerator Shoot(string name,bool kill,bool screenshot)
    {
        if(target!=null)Destroy(target);
        target=Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),new Vector3(-28,.05f,-30),Quaternion.identity);
        target.GetComponent<EnemyAI>().enabled=false;
        yield return Wait(.1f);
        var health=target.GetComponent<EnemyHealth>();
        if(kill)health.TakeDamage(90,Vector3.zero,Vector3.forward);
        var p=(Vector2)Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);
        Pointer(p);yield return Wait(.25f);
        label=name;events=0;var shots=weapon.TotalShots;var hp=health.CurrentHealth;
        Pointer(p,true);float deadline=Time.realtimeSinceStartup+2;
        while(weapon.TotalShots==shots&&Time.realtimeSinceStartup<deadline)yield return null;
        Pointer(p);
        if(screenshot){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot("Screenshots/Timing_"+name+".png");}
        yield return Wait(.4f);
        rows.Add($"CHECK {name} shots={weapon.TotalShots-shots} hp={hp}->{health.CurrentHealth} events={events} center={Vector3.Distance(aim.reticle.position,aim.reticle.Find("Hit marker").position)}");Flush();
    }
    IEnumerator Start()
    {
        rows.Add("case,events,startTime,endTime,startUnscaled,endUnscaled,elapsed,lastVisibleElapsed,hideFrameDelta");
        weapon=FindAnyObjectByType<PlayerWeapon>();aim=FindAnyObjectByType<AimReticleUI>();marker=aim.GetComponent<HitMarkerUI>();
        authored=GameObject.Find("Stage01_Enemies");authored.SetActive(false);
        var cc=weapon.GetComponent<CharacterController>();cc.enabled=false;weapon.transform.position=new Vector3(-28,.05f,-40);cc.enabled=true;
        mouse=InputSystem.AddDevice<Mouse>();keyboard=InputSystem.AddDevice<Keyboard>();weapon.EnemyHitConfirmed+=Hit;
        yield return Wait(.5f);
        if(aim.cameraRig.CursorReleased){Pointer(new Vector2(Screen.width/2,Screen.height/2),true);yield return Wait(.1f);Pointer(Vector2.zero);yield return Wait(.2f);}
        for(int group=0;group<4;group++){
            for(int i=0;i<10;i++){
                if(weapon.Ammo<2){InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return Wait(.1f);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Wait(2.2f);}
                yield return Shoot((group%2==0?"normal":"kill")+(group<2?"_nocapture_":"_capture_")+i,group%2==1,group>=2);
            }
        }
        rows.Add("DONE");Flush();
    }
    void OnDestroy(){if(weapon!=null)weapon.EnemyHitConfirmed-=Hit;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(target!=null)Destroy(target);if(authored!=null)authored.SetActive(true);}
}
#endif
