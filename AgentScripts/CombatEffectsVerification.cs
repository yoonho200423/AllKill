using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;

[DefaultExecutionOrder(500)]
public sealed class CombatEffectsVerification : MonoBehaviour
{
    StageManager stage; PlayerWeapon weapon; WeaponCombatEffects fx; PlayerMovement move; AllKillCameraRig rig;
    Mouse mouse; Keyboard keyboard; Gamepad pad; Vector2 cursor; bool fire, moving; string capture;
    readonly List<string> log=new List<string>(); GameObject ground, target, wall;
    int hitEvents; float finalError; bool track; bool markerAtShot; bool single; int shotFrame=-1;
    public static string Run(){Directory.CreateDirectory("Logs/CombatEffects");new GameObject("Combat FX verification temporary").AddComponent<CombatEffectsVerification>();return "Started";}
    void Check(string name,bool ok,string detail=""){log.Add((ok?"PASS ":"FAIL ")+name+" "+detail);File.WriteAllLines("Logs/CombatEffects/Verification.txt",log);}
    void Bind(){stage=FindAnyObjectByType<StageManager>();weapon=stage.player.GetComponent<PlayerWeapon>();fx=weapon.GetComponent<WeaponCombatEffects>();move=weapon.GetComponent<PlayerMovement>();rig=move.cameraRig;foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;}
    void Update(){if(!track)return;var state=new MouseState{position=cursor};if(fire)state=state.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,state);InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=moving?new Vector2(.3f,0):Vector2.zero});}
    void LateUpdate(){if(weapon&&shotFrame==Time.frameCount)finalError=Mathf.Max(finalError,Vector3.Distance(weapon.LastShot.origin,weapon.muzzle.position));if(stage!=null)foreach(var h in stage.enemies){var ai=h.GetComponent<EnemyAI>();if(ai.LastShotFrame==Time.frameCount)finalError=Mathf.Max(finalError,Vector3.Distance(ai.LastShotOrigin,ai.muzzle.position));}}
    void OnShot(PlayerWeapon.ShotRecord shot){shotFrame=Time.frameCount;if(single){fire=false;InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});}markerAtShot=FindAnyObjectByType<HitMarkerUI>().IsVisible;if(capture!=null){StartCoroutine(Capture(capture));capture=null;}}
    IEnumerator Capture(string name){yield return new WaitForEndOfFrame();var tex=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes("Logs/CombatEffects/"+name+".png",tex.EncodeToPNG());Destroy(tex);}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    IEnumerator One(string image=null){int n=weapon.TotalShots;capture=image;single=true;fire=true;float end=Time.realtimeSinceStartup+3;while(weapon.TotalShots==n&&Time.realtimeSinceStartup<end)yield return null;fire=false;single=false;yield return Wait(.05f);}
    IEnumerator Reload(){fire=false;weapon.BeginReload();yield return Wait(2.15f);}
    void Position(Vector3 p){var cc=move.GetComponent<CharacterController>();cc.enabled=false;move.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    void TargetAt(Vector3 p){if(target)Destroy(target);target=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),p,Quaternion.identity);target.GetComponent<EnemyAI>().enabled=false;}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Bind();mouse=InputSystem.AddDevice<Mouse>();keyboard=InputSystem.AddDevice<Keyboard>();pad=InputSystem.AddDevice<Gamepad>();track=true;
        ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.name="FX test floor temporary";ground.transform.position=new Vector3(-100,-.5f,-100);ground.transform.localScale=new Vector3(80,1,80);
        Position(new Vector3(-100,.05f,-100));yield return Wait(.7f);
        weapon.ShotFired+=OnShot;weapon.EnemyHitConfirmed+=k=>hitEvents++;
        cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return Wait(.2f);
        int n=weapon.TotalShots,b=fx.MuzzleBursts;yield return One("Top_Single");
        Check("Single shot one muzzle",weapon.TotalShots==n+1&&fx.MuzzleBursts==b+1);
        Check("Air no impact",weapon.LastShot.collider==null&&fx.SurfaceBursts==0&&fx.CharacterBursts==0);
        n=weapon.TotalShots;b=fx.MuzzleBursts;fire=true;yield return Wait(1.03f);fire=false;yield return Wait(.08f);
        Check("Automatic 5 per second",weapon.TotalShots-n>=5&&weapon.TotalShots-n<=6&&fx.MuzzleBursts-b==weapon.TotalShots-n,$"shots={weapon.TotalShots-n} bursts={fx.MuzzleBursts-b}");
        n=weapon.TotalShots;weapon.BeginReload();fire=true;yield return Wait(1.8f);Check("Reload suppresses fire",weapon.IsReloading&&weapon.TotalShots==n);fire=false;yield return Wait(.4f);
        cursor=new Vector2(Screen.width*.5f,Screen.height*.1f);yield return Wait(.2f);b=fx.SurfaceBursts;yield return One("Floor_Impact");
        Check("Floor point and normal",fx.SurfaceBursts==b+1&&weapon.LastShot.collider==ground.GetComponent<Collider>()&&Vector3.Dot(weapon.LastShot.normal,Vector3.up)>.99f);
        cursor=new Vector2(Screen.width*.5f,Screen.height*.5f);yield return Wait(.3f);
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="FX test wall temporary";wall.transform.position=weapon.muzzle.position+(weapon.AimPoint-weapon.muzzle.position).normalized*4;wall.transform.localScale=new Vector3(3,4,3);Physics.SyncTransforms();
        b=fx.SurfaceBursts;yield return One("Wall_Impact");Check("Wall surface burst",fx.SurfaceBursts==b+1&&weapon.LastShot.collider==wall.GetComponent<Collider>());
        TargetAt(new Vector3(wall.transform.position.x,move.transform.position.y,wall.transform.position.z)+(wall.transform.position-weapon.muzzle.position).normalized*3);yield return Wait(.2f);float hp=target.GetComponent<EnemyHealth>().CurrentHealth;b=fx.CharacterBursts;
        yield return One();Check("Cover no fake character hit",target.GetComponent<EnemyHealth>().CurrentHealth==hp&&fx.CharacterBursts==b);Destroy(wall);wall=null;Destroy(target);target=null;yield return Wait(.2f);
        TargetAt(move.transform.position+rig.PlanarForward*7);yield return Wait(.3f);cursor=Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);yield return Wait(.3f);
        var eh=target.GetComponent<EnemyHealth>();hp=eh.CurrentHealth;b=fx.CharacterBursts;int hits=hitEvents;yield return One("Enemy_Hit");Check("Enemy damage 10 and hit burst",eh.CurrentHealth==hp-10&&fx.CharacterBursts==b+1,$"hp={hp}->{eh.CurrentHealth}");Check("Hit marker event",hitEvents==hits+1);Check("Hit marker visible",markerAtShot);
        eh.TakeDamage(eh.CurrentHealth-10,eh.transform.position,Vector3.forward);b=fx.CharacterBursts;yield return One("Enemy_Kill");Check("Kill hit burst",eh.IsDead&&fx.CharacterBursts==b+1);b=fx.CharacterBursts;yield return One();Check("Dead no duplicate hit",fx.CharacterBursts==b);
        Destroy(target);target=null;
        cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return Reload();fire=true;float deadline=Time.realtimeSinceStartup+8;while(weapon.Ammo>0&&Time.realtimeSinceStartup<deadline)yield return null;n=weapon.TotalShots;b=fx.MuzzleBursts;yield return Wait(.45f);fire=false;Check("Empty suppresses muzzle",weapon.Ammo==0&&weapon.TotalShots==n&&fx.MuzzleBursts==b);yield return Reload();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Q));yield return Wait(.1f);InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return Wait(.5f);b=fx.MuzzleBursts;yield return One("After_Q");Check("Q shot",fx.MuzzleBursts==b+1);
        moving=true;b=fx.MuzzleBursts;yield return One("Moving_Shot");moving=false;Check("Moving shot",fx.MuzzleBursts==b+1);
        track=false;InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Right));yield return Wait(.08f);InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});yield return Wait(.4f);track=true;cursor=new Vector2(Screen.width*.5f,Screen.height*.5f);b=fx.MuzzleBursts;yield return One("Shoulder_Shot");Check("Shoulder shot",rig.IsShoulderView&&fx.MuzzleBursts==b+1);
        Check("Muzzle shot position 0cm",finalError==0,$"errorCm={finalError*100}");
        yield return Wait(.4f);Check("Lifetime cleanup",FindObjectsByType<CombatParticleEffect>().Length==0);
        track=false;InputSystem.QueueStateEvent(mouse,new MouseState());weapon.ShotFired-=OnShot;
        Destroy(ground);ground=null;
        // Each authored enemy shoots using its real AI and post-pose resolver.
        Position(new Vector3(-28,.05f,-29));yield return Wait(.4f);int index=0;
        foreach(var h in stage.enemies)
        {
            var ai=h.GetComponent<EnemyAI>();var ef=h.GetComponent<WeaponCombatEffects>();var nav=h.GetComponent<NavMeshAgent>();var pos=h.transform.position;var rot=h.transform.rotation;
            nav.enabled=true;nav.Warp(new Vector3(-28,.05f,-35));h.transform.rotation=Quaternion.identity;Physics.SyncTransforms();
            n=ai.TotalShots;b=ef.MuzzleBursts;hp=stage.player.CurrentHealth;int hb=ef.CharacterBursts;
            bool tracerAtShot=false; Action<double> shot=t=>{tracerAtShot=ai.tracer.enabled&&ai.tracer.GetPosition(0)==ai.LastShotOrigin;if(index==0)StartCoroutine(Capture("Enemy_Shot_Player_Hit"));};ai.ShotDischarged+=shot;ai.enabled=true;
            deadline=Time.realtimeSinceStartup+4;while(ef.MuzzleBursts==b&&Time.realtimeSinceStartup<deadline)yield return null;yield return new WaitForEndOfFrame();
            Check("Enemy "+index+" actual shot",ai.TotalShots==n+1&&ef.MuzzleBursts==b+1&&ef.CharacterBursts==hb+1&&stage.player.CurrentHealth==hp-10&&ef.MaximumOriginError==0,$"shots={ai.TotalShots-n},flash={ef.MuzzleBursts-b},damage={hp-stage.player.CurrentHealth}");
            Check("Enemy "+index+" tracer",tracerAtShot);
            ai.enabled=false;ai.ShotDischarged-=shot;nav.Warp(pos);h.transform.rotation=rot;index++;
        }
        stage.player.TakeDamage(1000,stage.player.AimPosition,Vector3.forward);yield return Wait(.1f);
        Check("Game over clears effects and tracers",!stage.IsPlaying&&FindObjectsByType<CombatParticleEffect>().Length==0&&stage.enemies.All(h=>!h.GetComponent<EnemyAI>().tracer.enabled));
        var old=stage;stage.RestartStage();deadline=Time.realtimeSinceStartup+8;while(FindAnyObjectByType<StageManager>()==old&&Time.realtimeSinceStartup<deadline)yield return null;yield return Wait(.5f);Bind();
        Check("Restart fresh 8 subscriptions/pools",FindObjectsByType<WeaponCombatEffects>().Length==8&&fx.MuzzleBursts==0&&FindObjectsByType<CombatParticleEffect>().Length==0);
        foreach(var h in stage.enemies)h.TakeDamage(1000,h.transform.position,Vector3.forward);
        stage.RequestGoalEntry(stage.goal,stage.player);yield return Wait(.1f);Check("Stage clear no residue",stage.IsCleared&&FindObjectsByType<CombatParticleEffect>().Length==0);Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);if(ground)Destroy(ground);if(target)Destroy(target);if(wall)Destroy(wall);}
}



