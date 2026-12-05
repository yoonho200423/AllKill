#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
public sealed class HitMarkerFinalVerification : MonoBehaviour
{
    Mouse mouse; GameObject target; GameObject authored;
    PlayerWeapon weapon; AimReticleUI aim; HitMarkerUI marker;
    readonly List<string> log = new List<string>();
    int hits; float hitTime;
    void Check(string label,bool ok,string detail="") { log.Add((ok?"PASS ":"FAIL ")+label+" "+detail); System.IO.File.WriteAllLines("Logs/HitMarkerFinalVerification.txt",log); }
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
        var child = new GameObject("Test child collider"); child.transform.SetParent(target.transform,false);
        var shape = child.AddComponent<CapsuleCollider>(); shape.center = new Vector3(0,1,0); shape.height=2; shape.radius=.6f;
        foreach(var c in target.GetComponents<Collider>()) c.enabled=false;
        Physics.SyncTransforms();
        point=(Vector2)Camera.main.WorldToScreenPoint(shape.bounds.center);
        yield return Shot("childCollider",point,enemy,true);
        Check("actual child collider",weapon.LastShot.collider==shape);
        enemy.enabled=false;
        yield return Shot("disabledDamageReceiver",point,enemy,false);
        enemy.enabled=true;
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube); block.name="Test muzzle obstruction";
        block.transform.position=weapon.muzzle.position; block.transform.localScale=Vector3.one*.3f; Physics.SyncTransforms();
        yield return Shot("muzzleObstruction",point,enemy,false);
        Check("actual muzzle blocker",weapon.LastShot.collider==block.GetComponent<Collider>());
        Destroy(block);yield return Wait(.1f);
        var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Test wall";
        wall.transform.position=new Vector3(-28,2,-35);wall.transform.localScale=new Vector3(6,4,.4f);Physics.SyncTransforms();
        yield return Shot("wall",point,enemy,false);
        Check("actual wall collider",weapon.LastShot.collider==wall.GetComponent<Collider>());
        Destroy(wall);yield return Wait(.1f);
        yield return Shot("floor",new Vector2(Screen.width*.5f,Screen.height*.1f),enemy,false);
        Check("floor collider",weapon.LastShot.collider!=null,weapon.LastShot.collider!=null?weapon.LastShot.collider.name:"none");
        var keys=InputSystem.AddDevice<Keyboard>();
        Pointer(new Vector2(Screen.width*.7f,Screen.height*.6f));
        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Q));yield return Wait(.1f);InputSystem.QueueStateEvent(keys,new KeyboardState());yield return Wait(.5f);
        point=(Vector2)Camera.main.WorldToScreenPoint(shape.bounds.center);
        yield return Shot("QRotation",point,enemy,true);
        Pointer(point+new Vector2(10,5));yield return Wait(.1f);
        yield return Shot("movingPointer",point,enemy,true);
        InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Right));yield return Wait(.1f);Pointer(point);yield return Wait(.3f);
        var cam=Camera.main;
        target.transform.position=cam.transform.position+cam.transform.forward*9-Vector3.up;
        Physics.SyncTransforms();yield return Wait(.2f);
        yield return Shot("shoulderAfterSwitch",new Vector2(Screen.width/2,Screen.height/2),enemy,true);
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));yield return Wait(.1f);Pointer(point);yield return Wait(.3f);
        point=(Vector2)Camera.main.WorldToScreenPoint(shape.bounds.center);
        yield return Shot("topAfterSwitch",point,enemy,true);
        // Burst through real input, with existing 5 shots/s unchanged.
        var beforeHits=hits;var beforeShots=weapon.TotalShots;
        Pointer(point,true);yield return Wait(.45f);Pointer(point);yield return Wait(.05f);
        Check("burst one event per shot",hits-beforeHits==weapon.TotalShots-beforeShots && hits-beforeHits>=2);
        Check("burst single marker",aim.reticle.Find("Hit marker").childCount==4);
        yield return Wait(.3f);
        if(!enemy.IsDead) enemy.TakeDamage(enemy.CurrentHealth-10,Vector3.zero,Vector3.forward);
        yield return Shot("kill",point,enemy,true);
        yield return Shot("corpse",point,enemy,false);
        InputSystem.RemoveDevice(keys);
        // Test marker suppression using the existing callback, without pretending this is a fired shot.
        var confirm=typeof(HitMarkerUI).GetMethod("Confirm",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        confirm.Invoke(marker,new object[]{true});
        confirm.Invoke(marker,new object[]{false});
        var images=aim.reticle.Find("Hit marker").GetComponentsInChildren<UnityEngine.UI.Image>(true);
        Check("kill priority callback",marker.IsVisible&&images[0].color==Color.red);
        weapon.GetComponent<PlayerHealth>().TakeDamage(1000,Vector3.zero,Vector3.forward);
        yield return new WaitForEndOfFrame();
        Check("death hides active marker",!marker.IsVisible);
        confirm.Invoke(marker,new object[]{false});
        Check("GameOver rejects callback",!marker.IsVisible);
        Check("Completed",true);
    }    void OnDestroy(){if(weapon!=null)weapon.EnemyHitConfirmed-=Hit;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(target!=null)Destroy(target);}
}
#endif
