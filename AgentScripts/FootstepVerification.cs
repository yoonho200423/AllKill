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
public sealed class FootstepVerification:MonoBehaviour
{
    StageManager stage;PlayerMovement move;CharacterFootstepAudio foot;Keyboard keyboard;Mouse mouse;
    Key[] keys=Array.Empty<Key>();bool firing,right,feed,meter;Vector2 cursor;float peak;double squares;long samples;AudioSource measured;float[] pcm=new float[2048];
    List<string> results=new List<string>();List<string> contacts=new List<string>();int lastStep;GameObject wall;
    public static string Run(){new GameObject("Temporary footstep verification").AddComponent<FootstepVerification>();return "Started";}
    void Check(string title,bool ok,string detail=""){results.Add((ok?"PASS ":"FAIL ")+title+" "+detail);File.WriteAllLines("FootstepEvidence/Checks.txt",results);}
    void Update(){if(feed){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));var m=new MouseState{position=cursor};if(firing)m=m.WithButton(MouseButton.Left);if(right)m=m.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,m);}if(meter)for(int c=0;c<2;c++){if(measured)measured.GetOutputData(pcm,c);else AudioListener.GetOutputData(pcm,c);foreach(var x in pcm){peak=Mathf.Max(peak,Mathf.Abs(x));squares+=(double)x*x;samples++;}}}
    void LateUpdate(){if(foot&&foot.StepCount!=lastStep){lastStep=foot.StepCount;contacts.Add(Time.time+","+foot.LastFoot+","+foot.LastContactHeight+","+foot.ActualSpeed+","+foot.LastClipIndex+","+(Time.frameCount-foot.LastStepFrame));File.WriteAllLines("FootstepEvidence/Contacts.csv",contacts);}}
    void Meter(AudioSource source=null){measured=source;peak=0;squares=0;samples=0;meter=true;}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    void PlacePlayer(){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();}
    void PlaceEnemy(EnemyHealth h,Vector3 p){var a=h.GetComponent<NavMeshAgent>();a.enabled=true;a.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-p,Vector3.up));}
    IEnumerator Bind(){stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();foot=stage.player.GetComponent<CharacterFootstepAudio>();lastStep=foot.StepCount;cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();feed=true;yield return Wait(.2f);if(move.cameraRig.CursorReleased){firing=true;yield return Wait(.05f);firing=false;yield return Wait(.15f);}}
    IEnumerator Reset(){keys=Array.Empty<Key>();firing=right=feed=meter=false;var op=SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);while(!op.isDone)yield return null;yield return null;yield return Bind();}
    IEnumerator Travel(string label,Key[] input,bool aim,bool shoot,float expected){
        keys=Array.Empty<Key>();firing=false;yield return Wait(.2f);PlacePlayer();if(move.cameraRig.IsShoulderView!=aim){right=true;yield return Wait(.08f);right=false;yield return Wait(.3f);}move.SetAiming(aim);int shots=stage.player.GetComponent<PlayerWeapon>().TotalShots;int n=foot.StepCount;keys=input;firing=shoot;Meter(foot.source);yield return Wait(2.2f);float speed=foot.ActualSpeed;keys=Array.Empty<Key>();firing=false;move.SetAiming(false);meter=false;Check(label,foot.StepCount>n&&peak>0&&Mathf.Abs(speed-expected)<.25f&&move.cameraRig.IsShoulderView==aim&&(!shoot||stage.player.GetComponent<PlayerWeapon>().TotalShots>shots),"steps="+(foot.StepCount-n)+", speed="+speed+", peak="+peak+", RMS="+Math.Sqrt(squares/Math.Max(1,samples)));yield return Wait(.3f);n=foot.StepCount;yield return Wait(.4f);Check(label+" stop no further requests",foot.StepCount==n&&!foot.source.isPlaying);}
    IEnumerator Start(){
        DontDestroyOnLoad(gameObject);keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();yield return Reset();stage.player.BlockDamage();
        Meter();yield return Wait(5);meter=false;Check("Seven independently patrolling footsteps",stage.enemies.All(e=>e.GetComponent<CharacterFootstepAudio>().StepCount>0),"counts="+string.Join(",",stage.enemies.Select(e=>e.GetComponent<CharacterFootstepAudio>().StepCount))+", mixedPeak="+peak);
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;PlacePlayer();yield return Wait(.3f);int n=foot.StepCount;yield return Wait(.7f);Check("Player idle silent",foot.StepCount==n&&!foot.source.isPlaying);
        yield return Travel("Player walk top view",new[]{Key.W},false,false,4);
        yield return Travel("Player run",new[]{Key.W,Key.LeftShift},false,false,6.5f);
        yield return Travel("Player aim shoulder move",new[]{Key.W},true,false,2.5f);
        yield return Travel("Player shooting move",new[]{Key.W},false,true,4);
        PlacePlayer();yield return Wait(.2f);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Temporary footstep blocking wall";wall.transform.position=stage.player.transform.position+move.cameraRig.PlanarForward*1.2f+Vector3.up;wall.transform.rotation=Quaternion.LookRotation(move.cameraRig.PlanarForward);wall.transform.localScale=new Vector3(5,3,.5f);Physics.SyncTransforms();keys=new[]{Key.W};yield return Wait(1);n=foot.StepCount;yield return Wait(.8f);Check("Player blocked wall silent",foot.StepCount==n&&foot.ActualSpeed<.1f);keys=Array.Empty<Key>();Destroy(wall);wall=null;
        var enemy=stage.enemies[0];PlacePlayer();PlaceEnemy(enemy,new Vector3(-28,.05f,-42));var ai=enemy.GetComponent<EnemyAI>();var ef=enemy.GetComponent<CharacterFootstepAudio>();n=ef.StepCount;ai.enabled=true;enemy.TakeDamage(1,enemy.transform.position,Vector3.forward);Meter(ef.source);yield return Wait(1.8f);meter=false;Check("Enemy actual chase footsteps",ef.StepCount>n&&peak>0,"steps="+(ef.StepCount-n)+", peak="+peak+", state="+ai.State);ai.enabled=false;yield return Wait(.3f);n=ef.StepCount;yield return Wait(.6f);Check("Enemy stopped nav silent",ef.StepCount==n&&!ef.source.isPlaying);
        ai.enabled=true;enemy.TakeDamage(1000,enemy.transform.position,Vector3.forward);yield return Wait(.2f);n=ef.StepCount;yield return Wait(.5f);Check("Enemy dead silent",ef.StepCount==n&&!ef.source.isPlaying);
        Check("One independent source each",FindObjectsByType<CharacterFootstepAudio>().Length==8&&FindObjectsByType<CharacterFootstepAudio>().Select(f=>f.source).Distinct().Count()==8);
        Check("Existing audio settings",stage.player.GetComponent<PlayerWeaponAudio>().shotVolume==.6f&&stage.enemies.All(e=>e.GetComponent<EnemyWeaponAudio>().volume==.75f)&&Mathf.Abs(stage.player.GetComponent<DamageImpactAudio>().gain-.905995f)<.00001f&&FindAnyObjectByType<ImpactAudioPool>().mixGain==.1f);
        yield return Reset();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;keys=new[]{Key.W};yield return Wait(1);stage.player.TakeDamage(1000,stage.player.AimPosition,Vector3.forward);yield return Wait(.2f);n=foot.StepCount;yield return Wait(.4f);Check("Game over stops footsteps",stage.State==StageManager.StageState.PlayerDead&&foot.StepCount==n&&!foot.source.isPlaying&&stage.enemies.All(e=>!e.GetComponent<CharacterFootstepAudio>().source.isPlaying));
        keys=Array.Empty<Key>();var old=stage;stage.RestartStage();while(FindAnyObjectByType<StageManager>()==old)yield return null;yield return Bind();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;PlacePlayer();keys=new[]{Key.W};yield return Wait(1.5f);keys=Array.Empty<Key>();Check("Restart player steps and no duplicate sources",foot.StepCount>0&&FindObjectsByType<CharacterFootstepAudio>().Length==8&&FindObjectsByType<CharacterFootstepAudio>().All(f=>f.GetComponentsInChildren<AudioSource>().Count(s=>s==f.source)==1));
        foreach(var e in stage.enemies)e.TakeDamage(1000,e.transform.position,Vector3.forward);stage.RequestGoalEntry(stage.goal,stage.player);yield return Wait(.3f);n=foot.StepCount;yield return Wait(.4f);Check("Stage clear stops footsteps",stage.IsCleared&&foot.StepCount==n&&!foot.source.isPlaying);Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(wall)Destroy(wall);}
}
