using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
[DefaultExecutionOrder(600)]
public sealed class FootstepAdditionalChecks:MonoBehaviour
{
    StageManager stage;PlayerMovement move;CharacterFootstepAudio foot;Keyboard keyboard;Mouse mouse;
    Key[] keys=Array.Empty<Key>();bool firing,right,feed,meter;Vector2 cursor;float peak;double squares;long samples;AudioSource measured;float[] pcm=new float[2048];
    List<string> results=new List<string>();List<string> contacts=new List<string>();int lastStep;
    public static string Run(){new GameObject("Temporary footstep verification").AddComponent<FootstepAdditionalChecks>();return "Started";}
    void Check(string title,bool ok,string detail=""){results.Add((ok?"PASS ":"FAIL ")+title+" "+detail);File.WriteAllLines("FootstepEvidence/AdditionalChecks.txt",results);}
    void Update(){if(feed){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));var m=new MouseState{position=cursor};if(firing)m=m.WithButton(MouseButton.Left);if(right)m=m.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,m);}if(meter)for(int c=0;c<2;c++){if(measured)measured.GetOutputData(pcm,c);else AudioListener.GetOutputData(pcm,c);foreach(var x in pcm){peak=Mathf.Max(peak,Mathf.Abs(x));squares+=(double)x*x;samples++;}}}
    void LateUpdate(){if(foot&&foot.StepCount!=lastStep){lastStep=foot.StepCount;contacts.Add(Time.time+","+foot.LastFoot+","+foot.LastContactHeight+","+foot.ActualSpeed+","+foot.LastClipIndex+","+(Time.frameCount-foot.LastStepFrame));File.WriteAllLines("FootstepEvidence/AdditionalContacts.csv",contacts);}}
    void Meter(AudioSource source=null){measured=source;peak=0;squares=0;samples=0;meter=true;}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    void PlacePlayer(){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();}
    void PlaceEnemy(EnemyHealth h,Vector3 p){var a=h.GetComponent<NavMeshAgent>();a.enabled=true;a.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-p,Vector3.up));}
    IEnumerator Bind(){stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();foot=stage.player.GetComponent<CharacterFootstepAudio>();lastStep=foot.StepCount;cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();feed=true;yield return Wait(.2f);if(move.cameraRig.CursorReleased){firing=true;yield return Wait(.05f);firing=false;yield return Wait(.15f);}}
    IEnumerator Reset(){keys=Array.Empty<Key>();firing=right=feed=meter=false;var op=SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);while(!op.isDone)yield return null;yield return null;yield return Bind();}
    IEnumerator Travel(string label,Key[] input,bool aim,bool shoot,float expected){
        keys=Array.Empty<Key>();firing=false;yield return Wait(.2f);PlacePlayer();if(move.cameraRig.IsShoulderView!=aim){right=true;yield return Wait(.08f);right=false;yield return Wait(.3f);}move.SetAiming(aim);int shots=stage.player.GetComponent<PlayerWeapon>().TotalShots;int n=foot.StepCount;keys=input;firing=shoot;Meter(foot.source);yield return Wait(2.2f);float speed=foot.ActualSpeed;keys=Array.Empty<Key>();firing=false;move.SetAiming(false);meter=false;Check(label,foot.StepCount>n&&peak>0&&Mathf.Abs(speed-expected)<.25f&&move.cameraRig.IsShoulderView==aim&&(!shoot||stage.player.GetComponent<PlayerWeapon>().TotalShots>shots),"steps="+(foot.StepCount-n)+", speed="+speed+", peak="+peak+", RMS="+Math.Sqrt(squares/Math.Max(1,samples)));yield return Wait(.3f);n=foot.StepCount;yield return Wait(.4f);Check(label+" stop no further requests",foot.StepCount==n&&!foot.source.isPlaying);}
    IEnumerator Start(){
        DontDestroyOnLoad(gameObject);keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();yield return Reset();stage.player.BlockDamage();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;PlacePlayer();
        var counts=new int[7];for(int i=0;i<7;i++){var e=stage.enemies[i];PlaceEnemy(e,new Vector3(-31+i,.05f,-43));counts[i]=e.GetComponent<CharacterFootstepAudio>().StepCount;e.GetComponent<EnemyAI>().enabled=true;e.TakeDamage(1,e.transform.position,Vector3.forward);}
        yield return Wait(.8f);foreach(var s in FindObjectsByType<AudioSource>())if(s.name!="Footstep Audio")s.mute=true;Meter();yield return Wait(1.7f);meter=false;
        Check("Seven nearby moving voices output",stage.enemies.Select((e,i)=>e.GetComponent<CharacterFootstepAudio>().StepCount>counts[i]).All(x=>x)&&peak>0&&peak<.999f,"steps="+string.Join(",",stage.enemies.Select((e,i)=>e.GetComponent<CharacterFootstepAudio>().StepCount-counts[i]))+", peak="+peak+", RMS="+Math.Sqrt(squares/Math.Max(1,samples)));
        var target=stage.enemies[0];var ai=target.GetComponent<EnemyAI>();var nav=target.GetComponent<NavMeshAgent>();var ef=target.GetComponent<CharacterFootstepAudio>();nav.updatePosition=false;var frozen=target.transform.position;yield return Wait(.3f);int n=ef.StepCount;yield return Wait(.7f);Check("No displacement despite nav intent silent",ef.StepCount==n&&Vector3.Distance(frozen,target.transform.position)<.001f);nav.updatePosition=true;
        foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;yield return Wait(.7f);var obj=new GameObject("Temporary distance probe");var src=obj.AddComponent<AudioSource>();src.playOnAwake=false;src.volume=.35f;src.spatialBlend=1;src.rolloffMode=AudioRolloffMode.Linear;src.minDistance=2;src.maxDistance=15;src.dopplerLevel=0;var levels=new List<float>();
        foreach(float d in new[]{2f,8f,14f,16f}){var l=FindAnyObjectByType<AudioListener>();obj.transform.position=l.transform.position+l.transform.forward*d;yield return Wait(.1f);Meter();src.PlayOneShot(ef.clips[0]);yield return Wait(.6f);meter=false;levels.Add(peak);}Check("Footsteps distance 2/8/14/16m",levels[0]>levels[1]&&levels[1]>levels[2]&&levels[2]>levels[3]&&levels[3]<.00001f,string.Join(",",levels));Destroy(obj);
        // Same deterministic one-shot input bus, in Play Mode, compares added footsteps without AI timing variance.
        var sources=new List<AudioSource>();var rifle=stage.player.GetComponent<PlayerWeaponAudio>();var pistol=stage.enemies[0].GetComponent<EnemyWeaponAudio>();var hit=stage.player.GetComponent<DamageImpactAudio>();
        var clips=new List<AudioClip>{rifle.shotClip};var volumes=new List<float>{rifle.shotVolume*rifle.mixGain};for(int i=0;i<7;i++){clips.Add(pistol.shotClip);volumes.Add(pistol.volume*pistol.mixGain);clips.Add(hit.clip);volumes.Add(hit.volume*hit.gain);}for(int i=0;i<8;i++){clips.Add(foot.clips[i%5]);volumes.Add(i==0?.45f:.35f);}
        for(int i=0;i<clips.Count;i++){var go=new GameObject("Temporary fixed mix "+i);var s=go.AddComponent<AudioSource>();s.playOnAwake=false;s.spatialBlend=0;s.clip=clips[i];s.volume=volumes[i];sources.Add(s);}
        foreach(bool includeSteps in new[]{false,true}){yield return Wait(.7f);Meter();double at=AudioSettings.dspTime+.1;for(int i=0;i<(includeSteps?sources.Count:15);i++)sources[i].PlayScheduled(at);yield return Wait(1.7f);meter=false;Check("Controlled combat mix unclipped steps="+includeSteps,peak<.999f,"peak="+peak+", RMS="+Math.Sqrt(squares/Math.Max(1,samples)));}
        foreach(var s in sources)Destroy(s.gameObject);
        Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);}
}