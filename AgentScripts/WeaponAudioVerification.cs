using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(500)]
public sealed class WeaponAudioVerification:MonoBehaviour
{
    StageManager stage;PlayerWeapon weapon;PlayerWeaponAudio sound;WeaponCombatEffects fx;PlayerMovement move;AllKillCameraRig rig;
    Mouse mouse;Gamepad pad;Vector2 cursor;bool track,fire,single,moving,measure;float peak;double energy;int samples;
    readonly float[] output=new float[2048];readonly List<string> log=new List<string>();readonly List<float> cuePhases=new List<float>();
    GameObject floor;int lastCueCount,shotFrame;float originError;bool frameMatch=true;
    public static string Run(){Directory.CreateDirectory("Logs/WeaponAudio");new GameObject("Weapon audio verification temporary").AddComponent<WeaponAudioVerification>();return "Started";}
    void Check(string label,bool ok,string detail=""){log.Add((ok?"PASS ":"FAIL ")+label+" "+detail);File.WriteAllLines("Logs/WeaponAudio/PlayerChecks.txt",log);}
    void Bind(){stage=FindAnyObjectByType<StageManager>();foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;weapon=stage.player.GetComponent<PlayerWeapon>();sound=weapon.GetComponent<PlayerWeaponAudio>();fx=weapon.GetComponent<WeaponCombatEffects>();move=weapon.GetComponent<PlayerMovement>();rig=move.cameraRig;weapon.ShotFired+=Shot;}
    void Update()
    {
        if(track){var s=new MouseState{position=cursor};if(fire)s=s.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,s);InputSystem.QueueStateEvent(pad,new GamepadState{leftStick=moving?new Vector2(.4f,0):Vector2.zero});}
        if(measure){for(int channel=0;channel<2;channel++){AudioListener.GetOutputData(output,channel);foreach(float x in output){peak=Mathf.Max(peak,Mathf.Abs(x));energy+=(double)x*x;samples++;}}}
        if(sound&&sound.ReloadCuePlays!=lastCueCount){lastCueCount=sound.ReloadCuePlays;cuePhases.Add(sound.LastCueProgress);}
    }
    void LateUpdate(){if(weapon&&shotFrame==Time.frameCount){originError=Mathf.Max(originError,Vector3.Distance(weapon.LastShot.origin,weapon.muzzle.position));frameMatch&=sound.LastShotFrame==Time.frameCount;}}
    void Shot(PlayerWeapon.ShotRecord shot){shotFrame=Time.frameCount;if(single){fire=false;InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});}}
    void Meter(){peak=0;energy=0;samples=0;measure=true;}
    IEnumerator FocusGame(){UnityEditor.EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();yield return new WaitForSecondsRealtime(.2f);if(rig.CursorReleased){InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Left));yield return new WaitForSecondsRealtime(.05f);InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});yield return new WaitForSecondsRealtime(.1f);}}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    IEnumerator One(){int n=weapon.TotalShots;single=true;fire=true;float until=Time.realtimeSinceStartup+3;while(weapon.TotalShots==n&&Time.realtimeSinceStartup<until)yield return null;fire=false;single=false;yield return Wait(.08f);}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Bind();mouse=InputSystem.AddDevice<Mouse>();pad=InputSystem.AddDevice<Gamepad>();track=true;
        floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Audio test ground temporary";floor.transform.position=new Vector3(-100,-.5f,-100);floor.transform.localScale=new Vector3(80,1,80);
        var cc=move.GetComponent<CharacterController>();cc.enabled=false;move.transform.position=new Vector3(-100,.05f,-100);cc.enabled=true;Physics.SyncTransforms();cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return Wait(.7f);
        track=false;yield return FocusGame();track=true;Check("One active listener at player",FindObjectsByType<AudioListener>().Count(l=>l.enabled)==1&&Vector3.Distance(FindAnyObjectByType<AudioListener>().transform.position,stage.player.AimPosition)<.001f);
        Check("Full magazine reload rejected",!weapon.BeginReload()&&sound.ReloadStarts==0&&sound.ReloadCuePlays==0);
        int n=weapon.TotalShots,b=sound.ShotPlays,f=fx.MuzzleBursts;Meter();yield return One();yield return Wait(.15f);
        Check("Top single exactly one audio and flash",weapon.TotalShots==n+1&&sound.ShotPlays==b+1&&fx.MuzzleBursts==f+1&&sound.shotSource.isPlaying);
        Check("Rendered rifle PCM nonzero",peak>.01f,"peak="+peak);measure=false;yield return Wait(1.5f);
        n=weapon.TotalShots;b=sound.ShotPlays;f=fx.MuzzleBursts;Meter();fire=true;yield return Wait(1.03f);fire=false;yield return Wait(.08f);
        Check("5Hz burst audio equals shots and flashes",weapon.TotalShots-n>=5&&weapon.TotalShots-n<=6&&sound.ShotPlays-b==weapon.TotalShots-n&&fx.MuzzleBursts-f==weapon.TotalShots-n,"shots="+(weapon.TotalShots-n));
        yield return Wait(.45f);Check("Shot tail overlaps instead of restarting/cutting",sound.shotSource.isPlaying&&sound.shotClip.length==1.5f&&sound.shotSource.pitch==1);measure=false;yield return Wait(1.2f);Check("Shot tail ends",!sound.shotSource.isPlaying);
        n=weapon.TotalShots;b=sound.ReloadStarts;int cues=sound.ReloadCuePlays;cuePhases.Clear();Meter();bool accepted=weapon.BeginReload();fire=true;yield return Wait(.1f);
        Check("Reload starts once and animation active",accepted&&sound.ReloadStarts==b+1&&weapon.GetComponent<PlayerRifleAnimation>().State==PlayerRifleAnimation.ActionState.Reload);
        Check("Repeated reload rejected",!weapon.BeginReload()&&sound.ReloadStarts==b+1);yield return Wait(1.75f);fire=false;Check("Reload blocks shots",weapon.TotalShots==n);yield return Wait(.5f);
        Check("Four synchronized reload cues once",sound.ReloadCuePlays==cues+4&&cuePhases.Count==4&&cuePhases.Select((p,i)=>Mathf.Abs(p-sound.reloadCues[i].phase)<.035f).All(x=>x),string.Join(",",cuePhases));
        Check("Reload two seconds completes with natural tail",!weapon.IsReloading&&weapon.Ammo==30&&!sound.reloadSource.isPlaying);
        Check("Rendered reload PCM nonzero",peak>.005f,"peak="+peak);measure=false;
        fire=true;float deadline=Time.realtimeSinceStartup+8;while(weapon.Ammo>0&&Time.realtimeSinceStartup<deadline)yield return null;n=weapon.TotalShots;b=sound.ShotPlays;yield return Wait(.4f);fire=false;Check("Empty magazine no new audio",weapon.Ammo==0&&weapon.TotalShots==n&&sound.ShotPlays==b,"ammo="+weapon.Ammo+", allowed="+rig.GameplayInputAllowed+", focused="+Application.isFocused);
        weapon.BeginReload();yield return Wait(2.4f);moving=true;b=sound.ShotPlays;yield return One();moving=false;Check("Moving shot audio",sound.ShotPlays==b+1);
        track=false;InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Right));yield return Wait(.05f);InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});yield return Wait(.4f);track=true;cursor=new Vector2(Screen.width*.5f,Screen.height*.5f);b=sound.ShotPlays;Meter();yield return One();yield return Wait(.15f);Check("Shoulder 2D audio",rig.IsShoulderView&&sound.ShotPlays==b+1&&sound.shotSource.spatialBlend==0&&peak>.01f);measure=false;
        Check("Same shot frame and muzzle unchanged",frameMatch&&originError==0,"errorCm="+originError*100);
        Check("Rifle configuration preserved",weapon.stats.damage==10&&weapon.stats.fireRate==5&&weapon.stats.magazineSize==30&&weapon.stats.reloadTime==2&&weapon.stats.range==100&&weapon.CurrentSpread()==0);
        weapon.BeginReload();yield return Wait(.3f);int reloadAtDeath=sound.ReloadCuePlays;b=sound.ShotPlays;stage.player.TakeDamage(1000,stage.player.AimPosition,Vector3.forward);fire=true;yield return Wait(.4f);Check("Death cancels reload and blocks firing",sound.ReloadCuePlays==reloadAtDeath&&sound.ShotPlays==b&&!sound.reloadSource.isPlaying&&!sound.shotSource.isPlaying);fire=false;
        track=false;InputSystem.QueueStateEvent(mouse,new MouseState());weapon.ShotFired-=Shot;var old=stage;stage.RestartStage();while(FindAnyObjectByType<StageManager>()==old)yield return null;yield return Wait(.4f);Bind();track=false;yield return FocusGame();track=true;cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return One();Check("Restart first shot one subscription",sound.ShotPlays==1&&FindObjectsByType<PlayerWeaponAudio>().Length==1&&FindObjectsByType<EnemyWeaponAudio>().Length==7&&FindObjectsByType<AudioListener>().Count(l=>l.enabled)==1);
        b=sound.ReloadStarts;weapon.BeginReload();yield return Wait(2.4f);Check("Restart reload cues restored",sound.ReloadStarts==b+1&&sound.ReloadCuePlays==4);
        foreach(var h in stage.enemies)h.TakeDamage(1000,h.transform.position,Vector3.forward);stage.RequestGoalEntry(stage.goal,stage.player);yield return Wait(.1f);b=sound.ShotPlays;fire=true;yield return Wait(.3f);Check("Stage clear blocks and clears audio",stage.IsCleared&&sound.ShotPlays==b&&!sound.shotSource.isPlaying&&!sound.reloadSource.isPlaying);fire=false;Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(weapon)weapon.ShotFired-=Shot;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(pad!=null&&pad.added)InputSystem.RemoveDevice(pad);if(floor)Destroy(floor);}
}

