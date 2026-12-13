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
public sealed class FootstepBlockedPathProbe:MonoBehaviour
{
    StageManager stage;PlayerMovement move;CharacterFootstepAudio foot;Keyboard keyboard;Mouse mouse;
    Key[] keys=Array.Empty<Key>();bool firing,right,feed,meter;Vector2 cursor;float peak;double squares;long samples;AudioSource measured;float[] pcm=new float[2048];
    List<string> results=new List<string>();List<string> contacts=new List<string>();int lastStep;GameObject wall=null;
    public static string Run(){new GameObject("Temporary footstep verification").AddComponent<FootstepBlockedPathProbe>();return "Started";}
    void Check(string title,bool ok,string detail=""){results.Add((ok?"PASS ":"FAIL ")+title+" "+detail);File.WriteAllLines("FootstepEvidence/BlockedPathChecks.txt",results);}
    void Update(){if(feed){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));var m=new MouseState{position=cursor};if(firing)m=m.WithButton(MouseButton.Left);if(right)m=m.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,m);}if(meter)for(int c=0;c<2;c++){if(measured)measured.GetOutputData(pcm,c);else AudioListener.GetOutputData(pcm,c);foreach(var x in pcm){peak=Mathf.Max(peak,Mathf.Abs(x));squares+=(double)x*x;samples++;}}}
    void LateUpdate(){if(foot&&foot.StepCount!=lastStep){lastStep=foot.StepCount;contacts.Add(Time.time+","+foot.LastFoot+","+foot.LastContactHeight+","+foot.ActualSpeed+","+foot.LastClipIndex+","+(Time.frameCount-foot.LastStepFrame));File.WriteAllLines("FootstepEvidence/BlockedPathContacts.csv",contacts);}}
    void Meter(AudioSource source=null){measured=source;peak=0;squares=0;samples=0;meter=true;}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    void PlacePlayer(){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();}
    void PlaceEnemy(EnemyHealth h,Vector3 p){var a=h.GetComponent<NavMeshAgent>();a.enabled=true;a.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-p,Vector3.up));}
    IEnumerator Bind(){stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();foot=stage.player.GetComponent<CharacterFootstepAudio>();lastStep=foot.StepCount;cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();feed=true;yield return Wait(.2f);if(move.cameraRig.CursorReleased){firing=true;yield return Wait(.05f);firing=false;yield return Wait(.15f);}}
    IEnumerator Reset(){keys=Array.Empty<Key>();firing=right=feed=meter=false;var op=SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);while(!op.isDone)yield return null;yield return null;yield return Bind();}
    IEnumerator Travel(string label,Key[] input,bool aim,bool shoot,float expected){
        keys=Array.Empty<Key>();firing=false;yield return Wait(.2f);PlacePlayer();if(move.cameraRig.IsShoulderView!=aim){right=true;yield return Wait(.08f);right=false;yield return Wait(.3f);}move.SetAiming(aim);int shots=stage.player.GetComponent<PlayerWeapon>().TotalShots;int n=foot.StepCount;keys=input;firing=shoot;Meter(foot.source);yield return Wait(2.2f);float speed=foot.ActualSpeed;keys=Array.Empty<Key>();firing=false;move.SetAiming(false);meter=false;Check(label,foot.StepCount>n&&peak>0&&Mathf.Abs(speed-expected)<.25f&&move.cameraRig.IsShoulderView==aim&&(!shoot||stage.player.GetComponent<PlayerWeapon>().TotalShots>shots),"steps="+(foot.StepCount-n)+", speed="+speed+", peak="+peak+", RMS="+Math.Sqrt(squares/Math.Max(1,samples)));yield return Wait(.3f);n=foot.StepCount;yield return Wait(.4f);Check(label+" stop no further requests",foot.StepCount==n&&!foot.source.isPlaying);}
    IEnumerator Start(){
        DontDestroyOnLoad(gameObject);keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();yield return Reset();stage.player.BlockDamage();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;PlacePlayer();var h=stage.enemies[0];PlaceEnemy(h,new Vector3(-28,.05f,-35));var ef=h.GetComponent<CharacterFootstepAudio>();var nav=h.GetComponent<NavMeshAgent>();var boxes=new List<GameObject>();
        foreach(var d in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right}){var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Temporary nav enclosure";go.transform.position=h.transform.position+d*1.2f+Vector3.up;go.transform.localScale=Mathf.Abs(d.z)>.5f?new Vector3(3,2,.4f):new Vector3(.4f,2,3);var obstacle=go.AddComponent<NavMeshObstacle>();obstacle.carving=true;boxes.Add(go);}
        yield return Wait(1);nav.isStopped=false;nav.SetDestination(stage.player.transform.position);yield return Wait(2);int n=ef.StepCount;var position=h.transform.position;yield return Wait(.8f);Check("Actual carved unreachable path settles silent",ef.StepCount==n&&!ef.source.isPlaying&&Vector3.Distance(position,h.transform.position)<.05f,"path="+nav.pathStatus+", displacement="+Vector3.Distance(position,h.transform.position));foreach(var go in boxes)Destroy(go);
        yield return Reset();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;stage.player.TakeDamage(1000,stage.player.AimPosition,Vector3.forward);yield return Wait(.1f);var old=stage;stage.RestartStage();while(FindAnyObjectByType<StageManager>()==old)yield return null;yield return Bind();stage.player.BlockDamage();yield return Wait(5);Check("Restart all seven enemy footsteps",stage.enemies.All(e=>e.GetComponent<CharacterFootstepAudio>().StepCount>0),string.Join(",",stage.enemies.Select(e=>e.GetComponent<CharacterFootstepAudio>().StepCount)));Check("Restart eight unique footstep sources",FindObjectsByType<CharacterFootstepAudio>().Select(f=>f.source).Distinct().Count()==8);Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(wall)Destroy(wall);}
}