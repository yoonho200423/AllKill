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
public sealed class WeaponAudioIntegrationChecks:MonoBehaviour
{
    StageManager stage;PlayerWeapon weapon;PlayerWeaponAudio sound;Mouse mouse;Vector2 cursor;bool feed,fire,one,meter;float peak;readonly float[] data=new float[2048];readonly List<string> log=new List<string>();GameObject wall;
    public static string Run(){new GameObject("Weapon audio integration temporary").AddComponent<WeaponAudioIntegrationChecks>();return "Started";}
    void Check(string s,bool ok,string d=""){log.Add((ok?"PASS ":"FAIL ")+s+" "+d);File.WriteAllLines("Logs/WeaponAudio/IntegrationChecks.txt",log);}
    void Update(){if(feed){var state=new MouseState{position=cursor};if(fire)state=state.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,state);}if(meter)for(int c=0;c<2;c++){AudioListener.GetOutputData(data,c);foreach(float x in data)peak=Mathf.Max(peak,Mathf.Abs(x));}}
    void Shot(PlayerWeapon.ShotRecord shot){if(one){fire=false;InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});}}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    IEnumerator Reset()
    {
        feed=fire=false;if(weapon)weapon.ShotFired-=Shot;stage=FindAnyObjectByType<StageManager>();if(stage.IsPlaying)stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);var old=stage;stage.RestartStage();while((stage=FindAnyObjectByType<StageManager>())==old)yield return null;yield return null;
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;weapon=stage.player.GetComponent<PlayerWeapon>();sound=weapon.GetComponent<PlayerWeaponAudio>();weapon.ShotFired+=Shot;
        var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();
        EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return Wait(.3f);var rig=weapon.GetComponent<PlayerMovement>().cameraRig;
        if(rig.CursorReleased){InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Left));yield return Wait(.05f);InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});yield return Wait(.1f);}feed=true;
    }
    IEnumerator One(){one=true;int n=weapon.TotalShots;fire=true;float deadline=Time.realtimeSinceStartup+3;while(weapon.TotalShots==n&&Time.realtimeSinceStartup<deadline)yield return null;fire=false;one=false;yield return Wait(.08f);}
    void Place(EnemyHealth h,Vector3 p){var nav=h.GetComponent<NavMeshAgent>();nav.enabled=true;nav.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-h.transform.position,Vector3.up));Physics.SyncTransforms();}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);mouse=InputSystem.AddDevice<Mouse>();yield return Reset();
        var target=stage.enemies[0];Place(target,new Vector3(-28,.05f,-22));yield return Wait(.2f);cursor=Camera.main.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);yield return Wait(.2f);
        var fx=weapon.GetComponent<WeaponCombatEffects>();int hit=fx.CharacterBursts,b=sound.ShotPlays;float hp=target.CurrentHealth;yield return One();
        Check("Player hit retains damage, FX and audio",target.CurrentHealth==hp-10&&fx.CharacterBursts==hit+1&&sound.ShotPlays==b+1);Check("Hit marker retained",FindAnyObjectByType<HitMarkerUI>().IsVisible);
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=weapon.muzzle.position+(target.transform.position+Vector3.up-weapon.muzzle.position).normalized*3;wall.transform.localScale=new Vector3(2,3,.4f);Physics.SyncTransforms();hit=fx.SurfaceBursts;b=sound.ShotPlays;hp=target.CurrentHealth;yield return One();Check("Cover retains surface FX without fake damage",fx.SurfaceBursts==hit+1&&target.CurrentHealth==hp&&sound.ShotPlays==b+1);Destroy(wall);wall=null;
        weapon.BeginReload();yield return Wait(.3f);int cues=sound.ReloadCuePlays;weapon.enabled=false;yield return Wait(.15f);Check("Disabling weapon cancels reload audio",sound.ReloadCuePlays==cues&&!sound.reloadSource.isPlaying);weapon.enabled=true;
        yield return Reset();
        for(int i=0;i<7;i++){Place(stage.enemies[i],new Vector3(-31+i,.05f,-35));stage.enemies[i].GetComponent<EnemyAI>().enabled=true;}
        cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return Wait(.2f);peak=0;meter=true;fire=true;yield return Wait(1.4f);fire=false;meter=false;
        Check("Combined rifle and seven pistols has headroom",sound.ShotPlays>=5&&stage.enemies.All(h=>h.GetComponent<EnemyWeaponAudio>().ShotPlays>=1)&&peak<.98f,"peak="+peak+", rifle="+sound.ShotPlays+", enemy="+stage.enemies.Sum(h=>h.GetComponent<EnemyWeaponAudio>().ShotPlays));
        Check("No audio virtualization during combined fire",FindObjectsByType<AudioSource>().Where(s=>s.isPlaying).All(s=>!s.isVirtual));
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        Check("Listener follows player in final scene",FindObjectsByType<AudioListener>().Count(l=>l.enabled)==1&&Vector3.Distance(FindAnyObjectByType<AudioListener>().transform.position,stage.player.AimPosition)<.001f);
        Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(weapon)weapon.ShotFired-=Shot;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(wall)Destroy(wall);}
}
