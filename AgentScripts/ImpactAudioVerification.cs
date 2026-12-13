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
public sealed class ImpactAudioVerification:MonoBehaviour
{
    StageManager stage;PlayerWeapon weapon;ImpactAudioPool pool;Mouse mouse;Vector2 cursor;bool feed,fire,one,meter;float pcm,mix;readonly float[] data=new float[2048];readonly List<string> log=new List<string>();GameObject ground,wall;bool positionOK=true,particleOK=true;
    public static string Run(){new GameObject("Impact audio checks temporary").AddComponent<ImpactAudioVerification>();return "Started";}
    void Check(string n,bool ok,string d=""){log.Add((ok?"PASS ":"FAIL ")+n+" "+d);File.WriteAllLines("ImpactAudioEvidence/Checks.txt",log);}
    void Update()
    {
        if(feed){var s=new MouseState{position=cursor};if(fire)s=s.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,s);}
        if(meter){if(pool&&pool.LastSource){pool.LastSource.GetOutputData(data,0);foreach(float x in data)pcm=Mathf.Max(pcm,Mathf.Abs(x));}for(int c=0;c<2;c++){AudioListener.GetOutputData(data,c);foreach(float x in data)mix=Mathf.Max(mix,Mathf.Abs(x));}}
    }
    void Meter(){pcm=mix=0;meter=true;}
    void Shot(PlayerWeapon.ShotRecord shot)
    {
        if(one){fire=false;InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});}
        if(shot.hasSurfaceHit&&shot.collider&&!shot.collider.GetComponentInParent<EnemyHealth>()&&!shot.collider.GetComponentInParent<PlayerHealth>())
        {positionOK&=pool.LastSurfacePosition==shot.end&&pool.LastSource.transform.position==shot.end;particleOK&=FindObjectsByType<CombatParticleEffect>().Any(p=>p.name.StartsWith("SurfaceImpact")&&p.EmissionPosition==shot.end);}
    }
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    IEnumerator Reset()
    {
        feed=fire=false;if(weapon)weapon.ShotFired-=Shot;stage=FindAnyObjectByType<StageManager>();if(stage.IsPlaying)stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);var old=stage;stage.RestartStage();while((stage=FindAnyObjectByType<StageManager>())==old)yield return null;yield return null;
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;weapon=stage.player.GetComponent<PlayerWeapon>();pool=FindAnyObjectByType<ImpactAudioPool>();weapon.ShotFired+=Shot;
        EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return Wait(.3f);
        var rig=weapon.GetComponent<PlayerMovement>().cameraRig;if(rig.CursorReleased){InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Left));yield return Wait(.05f);InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});yield return Wait(.1f);}feed=true;
    }
    void Position(Vector3 p){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    void Place(EnemyHealth h,Vector3 p){var nav=h.GetComponent<NavMeshAgent>();nav.enabled=true;nav.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-h.transform.position,Vector3.up));Physics.SyncTransforms();}
    IEnumerator One(){int n=weapon.TotalShots;one=true;fire=true;float deadline=Time.realtimeSinceStartup+3;while(n==weapon.TotalShots&&Time.realtimeSinceStartup<deadline)yield return null;fire=false;one=false;yield return Wait(.1f);}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);mouse=InputSystem.AddDevice<Mouse>();yield return Reset();Position(new Vector3(-28,.05f,-29));yield return Wait(.4f);
        Check("Scene subscriptions and listener",FindObjectsByType<DamageImpactAudio>().Length==8&&FindObjectsByType<ShotSurfaceAudio>().Length==8&&FindObjectsByType<AudioListener>().Count(x=>x.enabled)==1);
        var target=stage.enemies[0];Place(target,new Vector3(-28,.05f,-22));yield return Wait(.2f);cursor=Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);yield return Wait(.2f);
        var damage=target.GetComponent<DamageImpactAudio>();var fx=weapon.GetComponent<WeaponCombatEffects>();var gun=weapon.GetComponent<PlayerWeaponAudio>();var anim=target.GetComponent<EnemyHitAnimation>();int requests=damage.Requests,surfaces=pool.WallRequests+pool.FloorRequests,particles=fx.CharacterBursts,shots=gun.ShotPlays;float hp=target.CurrentHealth;
        Meter();yield return One();Check("Actual rifle hit one damage sound",damage.Requests==requests+1&&target.CurrentHealth==hp-10);Check("Character not duplicate surface",pool.WallRequests+pool.FloorRequests==surfaces);Check("Hit FX, gun sound, marker retained",fx.CharacterBursts==particles+1&&gun.ShotPlays==shots+1&&FindAnyObjectByType<HitMarkerUI>().IsVisible);Check("Enemy impact PCM",pcm>.0001f,"peak="+pcm);meter=false;
        requests=damage.Requests;hp=target.CurrentHealth;int merged=anim.CoalescedRequests;fire=true;yield return Wait(1.03f);fire=false;yield return Wait(.08f);
        int hits=(int)((hp-target.CurrentHealth)/10);Check("5Hz damage requests all retained",hits>=5&&hits<=6&&damage.Requests-requests==hits,"hits="+hits+", sounds="+(damage.Requests-requests));Check("Audio independent of hit animation suppression",anim.CoalescedRequests>merged);
        fire=true;float deadline=Time.realtimeSinceStartup+3;while(!target.IsDead&&Time.realtimeSinceStartup<deadline)yield return null;fire=false;yield return Wait(.05f);Check("Lethal rifle hit sound retained",target.IsDead&&damage.Requests==10&&damage.LastDamage==10);requests=damage.Requests;target.TakeDamage(10,target.transform.position,Vector3.forward);yield return One();Check("Dead enemy no duplicate sound",damage.Requests==requests);
        yield return Reset();Position(new Vector3(-28,.05f,-29));yield return Wait(.3f);Meter();foreach(var h in stage.enemies){h.TakeDamage(10,h.transform.position,Vector3.forward);}yield return Wait(.1f);Check("Seven independent simultaneous damage requests",stage.enemies.All(h=>h.GetComponent<DamageImpactAudio>().Requests==1)&&pool.Requests==7);Check("Seven voices no steal",pool.PeakVoices>=7&&pool.VoiceSteals==0);meter=false;
        // Actual shot surfaces on an isolated temporary floor, carrying the same explicit marker as stage floors.
        ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.transform.position=new Vector3(-100,-.5f,-100);ground.transform.localScale=new Vector3(60,1,60);ground.AddComponent<ImpactAudioSurface>().kind=ImpactAudioSurface.Kind.Floor;Position(new Vector3(-100,.05f,-100));yield return Wait(.5f);
        cursor=new Vector2(Screen.width*.5f,Screen.height*.1f);yield return Wait(.25f);requests=pool.FloorRequests;Meter();yield return One();Check("Actual floor shot",pool.FloorRequests==requests+1&&weapon.LastShot.collider==ground.GetComponent<Collider>());Check("Floor PCM and requested volume",pcm>.0001f&&pool.LastSource.volume==.4f&&pool.LastSource.spatialBlend==1,"peak="+pcm);meter=false;
        cursor=new Vector2(Screen.width*.5f,Screen.height*.5f);yield return Wait(.25f);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=weapon.muzzle.position+(weapon.AimPoint-weapon.muzzle.position).normalized*4;wall.transform.localScale=new Vector3(3,4,3);Physics.SyncTransforms();requests=pool.WallRequests;int floors=pool.FloorRequests;Meter();yield return One();Check("Unclassified actual cover defaults wall",pool.WallRequests==requests+1&&pool.FloorRequests==floors&&weapon.LastShot.collider==wall.GetComponent<Collider>());Check("Wall PCM and requested volume",pcm>.0001f&&pool.LastSource.volume==.45f,"peak="+pcm);
        requests=pool.WallRequests;int before=weapon.TotalShots;fire=true;yield return Wait(1.03f);fire=false;yield return Wait(.05f);Check("Wall burst one request per shot",pool.WallRequests-requests==weapon.TotalShots-before&&weapon.TotalShots-before>=5);Check("Surface position equals ray and particle",positionOK&&particleOK);Check("Pool no cuts in continuous fire",pool.VoiceSteals==0);meter=false;Destroy(wall);wall=null;
        cursor=new Vector2(Screen.width*.5f,Screen.height*.9f);yield return Wait(.3f);requests=pool.Requests;yield return One();Check("Air shot no impact audio",weapon.LastShot.collider==null&&pool.Requests==requests);
        var unknown=GameObject.CreatePrimitive(PrimitiveType.Cube);unknown.transform.rotation=Quaternion.Euler(35,0,0);Check("Normal not used to classify tilted cover",!ImpactAudioPool.IsFloor(unknown.GetComponent<Collider>()));unknown.AddComponent<ImpactAudioSurface>().kind=ImpactAudioSurface.Kind.Floor;Check("Explicit ramp metadata supported",ImpactAudioPool.IsFloor(unknown.GetComponent<Collider>()));Destroy(unknown);
        Check("Authored stage floors marked",new[]{"Floor","SpawnPlatform","ExitZone_Visual"}.All(n=>ImpactAudioPool.IsFloor(GameObject.Find("Stage01_Prototype").transform.Find(n).GetComponent<Collider>())));
        var oldSound=gun;gun=weapon.GetComponent<PlayerWeaponAudio>();int cues=gun.ReloadCuePlays;weapon.BeginReload();yield return Wait(2.4f);Check("Original reload four cues retained",gun.ReloadCuePlays==cues+4&&weapon.Ammo==30);Check("Original weapon volumes and gains retained",gun.shotVolume==.8f&&gun.reloadVolume==.7f&&gun.mixGain==.5f&&stage.enemies.All(h=>h.GetComponent<EnemyWeaponAudio>().volume==.6f&&h.GetComponent<EnemyWeaponAudio>().mixGain==.09f));
        Check("Rifle and enemy stats retained",weapon.stats.damage==10&&weapon.stats.fireRate==5&&weapon.stats.range==100&&weapon.stats.reloadTime==2&&weapon.stats.magazineSize==30&&stage.enemies.All(h=>h.stats.attackDamage==10&&h.stats.attackInterval==1&&h.stats.attackRange==8));
        yield return Reset();Position(new Vector3(-28,.05f,-29));yield return Wait(.3f);var playerSound=stage.player.GetComponent<DamageImpactAudio>();
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        // Seven authored AIs use the unmodified late pose/shot pipeline.
        for(int i=0;i<7;i++){Place(stage.enemies[i],new Vector3(-31+i,.05f,-35));stage.enemies[i].GetComponent<EnemyAI>().enabled=true;}
        Meter();deadline=Time.realtimeSinceStartup+4;while(playerSound.Requests<7&&Time.realtimeSinceStartup<deadline)yield return null;yield return Wait(.15f);
        Check("Seven actual pistol hits one sound each",playerSound.Requests==7&&stage.player.CurrentHealth==30);Check("Player impact 2D PCM",pcm>.0001f&&pool.LastSource.spatialBlend==0&&pool.LastSource.volume==.75f,"peak="+pcm);Check("Pistol audio and flash retained",stage.enemies.All(h=>h.GetComponent<EnemyWeaponAudio>().ShotPlays==1&&h.GetComponent<WeaponCombatEffects>().MuzzleBursts==1));Check("Combined gun and new impact headroom",mix<.98f&&mix>0,"peak="+mix);meter=false;
        deadline=Time.realtimeSinceStartup+3;while(!stage.player.IsDead&&Time.realtimeSinceStartup<deadline)yield return null;requests=playerSound.Requests;Check("Lethal player impact once",stage.player.IsDead&&requests==10);yield return Wait(1.3f);stage.player.TakeDamage(10,Vector3.zero,Vector3.forward);Check("Game over no new impacts",playerSound.Requests==requests&&stage.State==StageManager.StageState.PlayerDead);Check("Audio tails expire independently",!pool.GetComponentsInChildren<AudioSource>().Any(s=>s.isPlaying));
        yield return Reset();Check("Restart one fresh scene pool",FindObjectsByType<ImpactAudioPool>().Length==1&&pool.Requests==0&&pool.GetComponentsInChildren<AudioSource>().Length==64&&FindObjectsByType<AudioListener>().Count(s=>s.enabled)==1);
        playerSound=stage.player.GetComponent<DamageImpactAudio>();stage.player.TakeDamage(10,stage.player.AimPosition,Vector3.forward);Check("Restart player damage restored",playerSound.Requests==1);foreach(var h in stage.enemies)h.TakeDamage(1000,h.transform.position,Vector3.forward);Check("Restart enemy lethal damage restored",stage.enemies.All(h=>h.GetComponent<DamageImpactAudio>().Requests==1));stage.RequestGoalEntry(stage.goal,stage.player);yield return Wait(.1f);requests=pool.Requests;stage.player.TakeDamage(10,Vector3.zero,Vector3.forward);fire=true;yield return Wait(.3f);fire=false;Check("Stage clear no new damage or collision audio",stage.IsCleared&&pool.Requests==requests);
        yield return Reset();Position(new Vector3(-28,.05f,-29));var first=stage.enemies[0];Place(first,new Vector3(-28,.05f,-35));stage.player.BlockDamage();playerSound=stage.player.GetComponent<DamageImpactAudio>();first.GetComponent<EnemyAI>().enabled=true;yield return Wait(2.4f);Check("Ignored damage produces no hit or surface audio",first.GetComponent<EnemyAI>().TotalShots>=1&&stage.player.CurrentHealth==100&&playerSound.Requests==0&&pool.Requests==0);
        first.GetComponent<EnemyAI>().enabled=false;Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(weapon)weapon.ShotFired-=Shot;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(ground)Destroy(ground);if(wall)Destroy(wall);}
}
