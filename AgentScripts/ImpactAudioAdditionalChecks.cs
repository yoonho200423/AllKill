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
public sealed class ImpactAudioAdditionalChecks:MonoBehaviour
{
    StageManager stage;PlayerWeapon weapon;ImpactAudioPool pool;Mouse mouse;GameObject cover;bool fire,feed,meter;Vector2 cursor;float peak;readonly float[] data=new float[2048];readonly List<string> log=new List<string>();
    public static string Run(){new GameObject("Impact extra checks temporary").AddComponent<ImpactAudioAdditionalChecks>();return "Started";}
    void Check(string n,bool ok,string d=""){log.Add((ok?"PASS ":"FAIL ")+n+" "+d);File.WriteAllLines("ImpactAudioEvidence/AdditionalChecks.txt",log);}
    void Update(){if(feed){var s=new MouseState{position=cursor};if(fire)s=s.WithButton(MouseButton.Left);InputSystem.QueueStateEvent(mouse,s);}if(meter)for(int c=0;c<2;c++){AudioListener.GetOutputData(data,c);foreach(float x in data)peak=Mathf.Max(peak,Mathf.Abs(x));}}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    IEnumerator Reset()
    {
        feed=fire=false;var op=SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);while(!op.isDone)yield return null;yield return null;
        stage=FindAnyObjectByType<StageManager>();pool=FindAnyObjectByType<ImpactAudioPool>();weapon=stage.player.GetComponent<PlayerWeapon>();foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();yield return Wait(.4f);
        EditorWindow.GetWindow(System.Type.GetType("UnityEditor.GameView,UnityEditor")).Focus();cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);yield return Wait(.2f);if(weapon.GetComponent<PlayerMovement>().cameraRig.CursorReleased){InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor}.WithButton(MouseButton.Left));yield return Wait(.05f);InputSystem.QueueStateEvent(mouse,new MouseState{position=cursor});yield return Wait(.1f);}feed=true;
    }
    void Place(EnemyHealth h,Vector3 p){var nav=h.GetComponent<NavMeshAgent>();nav.enabled=true;nav.Warp(p);h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-h.transform.position,Vector3.up));Physics.SyncTransforms();}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);mouse=InputSystem.AddDevice<Mouse>();yield return Reset();
        var h=stage.enemies[0];Place(h,new Vector3(-28,.05f,-35));var ai=h.GetComponent<EnemyAI>();ai.enabled=true;yield return Wait(.45f);
        cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.name="Thin visual ray cover temporary";cover.transform.position=ai.muzzle.position+(stage.player.AimPosition-ai.muzzle.position).normalized*.8f;cover.transform.localScale=Vector3.one*.025f;Physics.SyncTransforms();
        bool match=false;ai.ShotDischarged+=t=>{match=ai.LastShot.collider==cover.GetComponent<Collider>()&&pool.LastSource.transform.position==ai.LastShot.end&&FindObjectsByType<CombatParticleEffect>().Any(p=>p.name.StartsWith("SurfaceImpact")&&p.EmissionPosition==ai.LastShot.end);};
        float deadline=Time.realtimeSinceStartup+2;while(pool.WallRequests==0&&Time.realtimeSinceStartup<deadline)yield return null;yield return Wait(.05f);Check("Enemy real wall ray yields one surface sound",pool.WallRequests==1&&stage.player.CurrentHealth==100);Check("Enemy wall sound matches particle and hit point",match);ai.enabled=false;Destroy(cover);cover=null;
        yield return Reset();cursor=Camera.main.WorldToScreenPoint(new Vector3(-34.5f,1.2f,-29));yield return Wait(.3f);int before=weapon.TotalShots;fire=true;deadline=Time.realtimeSinceStartup+2;while(weapon.TotalShots==before&&Time.realtimeSinceStartup<deadline)yield return null;fire=false;yield return Wait(.05f);Check("Authored boundary wall classification",weapon.LastShot.collider&&weapon.LastShot.collider.name=="WestBoundary"&&pool.WallRequests>=1&&pool.FloorRequests==0,"collider="+(weapon.LastShot.collider?weapon.LastShot.collider.name:"none"));
        yield return Reset();for(int i=0;i<7;i++)Place(stage.enemies[i],new Vector3(-31+i,.05f,-35));peak=0;meter=true;foreach(var e in stage.enemies)e.TakeDamage(10,e.transform.position,Vector3.forward);yield return Wait(.15f);meter=false;Check("Seven nearby enemy hits output PCM without clipping",stage.enemies.All(e=>e.GetComponent<DamageImpactAudio>().Requests==1)&&peak>.001f&&peak<.98f,"peak="+peak);yield return Wait(.8f);
        foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=true;cursor=new Vector2(Screen.width*.5f,Screen.height*.8f);peak=0;meter=true;fire=true;yield return Wait(1.5f);fire=false;meter=false;
        Check("Rifle seven pistols and player impacts mixed safely",weapon.TotalShots>=5&&stage.player.GetComponent<DamageImpactAudio>().Requests==7&&peak<.98f,"peak="+peak+", rifle="+weapon.TotalShots);
        Check("No voice loss or virtualization in supported stress",pool.VoiceSteals==0&&pool.GetComponentsInChildren<AudioSource>().Where(s=>s.isPlaying).All(s=>!s.isVirtual),"peak impact voices="+pool.PeakVoices);
        foreach(var e in stage.enemies)e.GetComponent<EnemyAI>().enabled=false;yield return Wait(1.6f);
        // Acoustic probe uses the actual new pool without changing AI range or any weapon setting.
        var listener=FindAnyObjectByType<AudioListener>();var levels=new List<float>();foreach(float distance in new[]{2f,10f,19f,21f})
        {yield return Wait(.1f);peak=0;meter=true;pool.Play(pool.wallClip,pool.wallVolume,listener.transform.position+listener.transform.forward*distance,false);yield return Wait(.3f);levels.Add(peak);meter=false;yield return Wait(.85f);}
        Check("New 3D distance attenuation",levels[0]>levels[1]&&levels[1]>levels[2]&&levels[2]>levels[3]&&levels[3]<.00001f,string.Join(",",levels));Check("DONE",true);Destroy(gameObject);
    }
    void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(cover)Destroy(cover);}
}
