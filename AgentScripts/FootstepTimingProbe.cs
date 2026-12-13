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
public sealed class FootstepTimingProbe:MonoBehaviour
{
    StageManager stage;PlayerMovement move;CharacterFootstepAudio foot;Keyboard keyboard;Mouse mouse;
    Key[] keys=Array.Empty<Key>();bool firing,right,feed,meter;Vector2 cursor;float peak;double squares;long samples;AudioSource measured;float[] pcm=new float[2048];
    List<string> results=new List<string>();List<string> contacts=new List<string>();int lastStep;GameObject wall=null;
    public static string Run(){new GameObject("Temporary footstep verification").AddComponent<FootstepTimingProbe>();return "Started";}
    void Check(string title,bool ok,string detail=""){results.Add((ok?"PASS ":"FAIL ")+title+" "+detail);File.WriteAllLines("FootstepEvidence/TimingChecks.txt",results);}
    void Update(){if(feed){InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));var m=new MouseState{position=cursor};if(firing)m=m.WithButton(MouseButton.Left);if(right)m=m.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,m);}if(meter)for(int c=0;c<2;c++){if(measured)measured.GetOutputData(pcm,c);else AudioListener.GetOutputData(pcm,c);foreach(var x in pcm){peak=Mathf.Max(peak,Mathf.Abs(x));squares+=(double)x*x;samples++;}}}
    string phase="";List<string> frames=new List<string>();void LateUpdate(){if(foot&&phase!=""){var a=foot.animator;var l=a.GetBoneTransform(HumanBodyBones.LeftFoot);var r=a.GetBoneTransform(HumanBodyBones.RightFoot);frames.Add(phase+","+Time.time+","+foot.transform.InverseTransformPoint(l.position).y+","+foot.transform.InverseTransformPoint(r.position).y+","+foot.StepCount+","+foot.LastFoot+","+foot.ActualSpeed);File.WriteAllLines("FootstepEvidence/TimingFrames.csv",frames);}if(foot&&foot.StepCount!=lastStep){lastStep=foot.StepCount;contacts.Add(Time.time+","+foot.LastFoot+","+foot.LastContactHeight+","+foot.ActualSpeed+","+foot.LastClipIndex+","+(Time.frameCount-foot.LastStepFrame));File.WriteAllLines("FootstepEvidence/TimingContacts.csv",contacts);}}
    void Meter(AudioSource source=null){measured=source;peak=0;squares=0;samples=0;meter=true;}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    void PlacePlayer(){var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();}
    void PlaceEnemy(EnemyHealth h,Vector3 p){var a=h.GetComponent<NavMeshAgent>();a.enabled=true;a.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-p,Vector3.up));}
    IEnumerator Bind(){stage=FindAnyObjectByType<StageManager>();move=stage.player.GetComponent<PlayerMovement>();foot=stage.player.GetComponent<CharacterFootstepAudio>();lastStep=foot.StepCount;cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();feed=true;yield return Wait(.2f);if(move.cameraRig.CursorReleased){firing=true;yield return Wait(.05f);firing=false;yield return Wait(.15f);}}
    IEnumerator Reset(){keys=Array.Empty<Key>();firing=right=feed=meter=false;var op=SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);while(!op.isDone)yield return null;yield return null;yield return Bind();}
    IEnumerator Travel(string label,Key[] input,bool aim,bool shoot,float expected){
        keys=Array.Empty<Key>();firing=false;yield return Wait(.2f);PlacePlayer();if(move.cameraRig.IsShoulderView!=aim){right=true;yield return Wait(.08f);right=false;yield return Wait(.3f);}move.SetAiming(aim);int shots=stage.player.GetComponent<PlayerWeapon>().TotalShots;int n=foot.StepCount;keys=input;firing=shoot;Meter(foot.source);yield return Wait(2.2f);float speed=foot.ActualSpeed;keys=Array.Empty<Key>();firing=false;move.SetAiming(false);meter=false;Check(label,foot.StepCount>n&&peak>0&&Mathf.Abs(speed-expected)<.25f&&move.cameraRig.IsShoulderView==aim&&(!shoot||stage.player.GetComponent<PlayerWeapon>().TotalShots>shots),"steps="+(foot.StepCount-n)+", speed="+speed+", peak="+peak+", RMS="+Math.Sqrt(squares/Math.Max(1,samples)));yield return Wait(.3f);n=foot.StepCount;yield return Wait(.4f);Check(label+" stop no further requests",foot.StepCount==n&&!foot.source.isPlaying);}
    IEnumerator Start(){
        DontDestroyOnLoad(gameObject);keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();yield return Reset();foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;PlacePlayer();yield return Wait(.3f);
        phase="walk";keys=new[]{Key.W};yield return Wait(3);keys=Array.Empty<Key>();phase="";yield return Wait(.4f);PlacePlayer();yield return Wait(.3f);
        phase="run";keys=new[]{Key.W,Key.LeftShift};yield return Wait(2.5f);keys=Array.Empty<Key>();phase="";yield return Wait(.4f);
        Check("Timing capture complete",frames.Count>100,"frames="+frames.Count);Destroy(gameObject);
    }
    void OnDestroy(){if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(wall)Destroy(wall);}
}