#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public sealed class HitMarkerPlayVerification : MonoBehaviour
{
    Mouse mouse; GameObject target; GameObject authored;
    PlayerWeapon weapon; AimReticleUI aim; HitMarkerUI marker;
    readonly List<string> log = new List<string>();
    int hits; float hitTime;
    void Check(string label,bool ok,string detail="") { log.Add((ok?"PASS ":"FAIL ")+label+" "+detail); System.IO.File.WriteAllLines("Logs/HitMarkerVerification.txt",log); }
    void Hit(bool kill) { hits++; hitTime=Time.unscaledTime; }
    void Pointer(Vector2 p,bool down=false) { var s=new MouseState{position=p}; if(down)s=s.WithButton(MouseButton.Left); InputSystem.QueueStateEvent(mouse,s); }
    IEnumerator Wait(float t) { yield return new WaitForSecondsRealtime(t); }
    IEnumerator Capture(string name) { yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot("Screenshots/HitMarker_"+name+".png"); }
    IEnumerator Shot(string name,Vector2 point,EnemyHealth enemy,bool expected)
    {
        yield return Wait(.3f); var hp=enemy.CurrentHealth; var before=hits; var shots=weapon.TotalShots;
        Pointer(point); yield return Wait(.3f); Pointer(point,true);
        var deadline=Time.realtimeSinceStartup+2;
        while(weapon.TotalShots==shots && Time.realtimeSinceStartup<deadline) yield return null;
        Pointer(point);
        yield return new WaitForEndOfFrame();
        Check(name+" fired",weapon.TotalShots==shots+1);
        Check(name+" damage and feedback",expected ? enemy.CurrentHealth<hp && hits==before+1 && marker.IsVisible : enemy.CurrentHealth==hp && hits==before && !marker.IsVisible,$"HP {hp}->{enemy.CurrentHealth}, events={hits-before}");
        Check(name+" reticle center",Vector3.Distance(aim.reticle.position,aim.reticle.Find("Hit marker").position)<.01f);
        ScreenCapture.CaptureScreenshot("Screenshots/HitMarker_"+name+".png");
        while(marker.IsVisible && Time.realtimeSinceStartup<deadline) yield return null;
        if(expected) Check(name+" visible duration",Mathf.Abs(Time.unscaledTime-hitTime-(enemy.IsDead?.2f:.12f))<.06f,$"{Time.unscaledTime-hitTime:F3}s");
        yield return Capture(name+"_hidden");
    }
    IEnumerator Start()
    {
        weapon=FindAnyObjectByType<PlayerWeapon>(); aim=FindAnyObjectByType<AimReticleUI>(); marker=aim.GetComponent<HitMarkerUI>();
        authored=GameObject.Find("Stage01_Enemies"); authored.SetActive(false);
        var player=weapon.GetComponent<PlayerMovement>(); var cc=player.GetComponent<CharacterController>(); cc.enabled=false; player.transform.position=new Vector3(-28,.05f,-40); cc.enabled=true;
        target=Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),new Vector3(-28,.05f,-30),Quaternion.identity);
        target.GetComponent<EnemyAI>().enabled=false;
        mouse=InputSystem.AddDevice<Mouse>(); weapon.EnemyHitConfirmed+=Hit;
        yield return Wait(.5f);
        var enemy=target.GetComponent<EnemyHealth>();
        var point=(Vector2)Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);
        if(aim.cameraRig.CursorReleased){Pointer(point,true);yield return Wait(.1f);Pointer(point);yield return Wait(.2f);}
        yield return Shot("normal",point,enemy,true);
        enemy.TakeDamage(enemy.CurrentHealth-10,Vector3.zero,Vector3.forward);
        yield return Shot("kill",point,enemy,true);
        yield return Shot("corpse",point,enemy,false);
        yield return Shot("miss",new Vector2(20,20),enemy,false);
        weapon.GetComponent<PlayerHealth>().TakeDamage(1000,Vector3.zero,Vector3.forward);
        yield return Wait(.1f); Check("GameOver hidden",!marker.IsVisible);
        Check("One marker instance",aim.reticle.Find("Hit marker").childCount==4);
        Check("Completed",true);
    }
    void OnDestroy(){if(weapon!=null)weapon.EnemyHitConfirmed-=Hit;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(target!=null)Destroy(target);if(authored!=null)authored.SetActive(true);}
}
#endif
