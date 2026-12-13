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

[DefaultExecutionOrder(500)]
public sealed class HitRmsHeadroomProbe:MonoBehaviour
{
    StageManager stage;PlayerWeapon weapon;PlayerWeaponAudio rifle;ImpactAudioPool pool;Mouse mouse;Vector2 cursor;bool feed,fire,one,meter;AudioSource measured;float peak;readonly float[] data=new float[2048];readonly List<string> log=new List<string>();
    public static string Run(){new GameObject("Audio balance checks temporary").AddComponent<HitRmsHeadroomProbe>();return "Started";}
    void Check(string name,bool ok,string detail=""){log.Add((ok?"PASS ":"FAIL ")+name+" "+detail);File.WriteAllLines("HitRmsEvidence/HeadroomProbe.txt",log);}
    void Update(){if(feed){var state=new MouseState{position=cursor};if(fire)state=state.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,state);}if(meter)for(int c=0;c<2;c++){if(measured)measured.GetOutputData(data,c);else AudioListener.GetOutputData(data,c);foreach(float x in data)peak=Mathf.Max(peak,Mathf.Abs(x));}}
    void Meter(AudioSource source=null){measured=source;peak=0;meter=true;}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    void Shot(PlayerWeapon.ShotRecord shot){if(one){fire=false;InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});}}
    IEnumerator Bind()
    {
        stage=FindAnyObjectByType<StageManager>();pool=FindAnyObjectByType<ImpactAudioPool>();weapon=stage.player.GetComponent<PlayerWeapon>();rifle=weapon.GetComponent<PlayerWeaponAudio>();weapon.ShotFired+=Shot;foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return Wait(.4f);
        if(weapon.GetComponent<PlayerMovement>().cameraRig.CursorReleased){InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Left));yield return Wait(.05f);InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});yield return Wait(.1f);}feed=true;
    }
    IEnumerator Reset(){feed=fire=false;meter=false;if(weapon)weapon.ShotFired-=Shot;var op=SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);while(!op.isDone)yield return null;yield return null;yield return Bind();}
    IEnumerator One(){one=true;int n=weapon.TotalShots;fire=true;float deadline=Time.realtimeSinceStartup+3;while(weapon.TotalShots==n&&Time.realtimeSinceStartup<deadline)yield return null;fire=false;one=false;yield return Wait(.25f);}
    void Place(EnemyHealth h,Vector3 p){var nav=h.GetComponent<NavMeshAgent>();nav.enabled=true;nav.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-h.transform.position,Vector3.up));Physics.SyncTransforms();}
    IEnumerator Start(){
        DontDestroyOnLoad(gameObject);mouse=InputSystem.AddDevice<Mouse>();yield return Reset();float original=AudioListener.volume;AudioListener.volume=.25f;
        for(int i=0;i<7;i++){Place(stage.enemies[i],new Vector3(-31+i,.05f,-35));stage.enemies[i].GetComponent<EnemyAI>().enabled=true;}
        Meter();fire=true;yield return Wait(1.5f);fire=false;meter=false;
        Check("Temporary final listener gain .25 mixed output",peak<.999f,"peak="+peak+", hits="+stage.player.GetComponent<DamageImpactAudio>().Requests);
        foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;AudioListener.volume=original;Check("Restored listener",AudioListener.volume==1);Destroy(gameObject);
    }
    void OnDestroy(){if(weapon)weapon.ShotFired-=Shot;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);}
}