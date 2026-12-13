using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public sealed class CombatEffectsEnemyChecks : MonoBehaviour
{
    readonly List<string> log=new List<string>();StageManager stage;
    public static string Run(){new GameObject("FX enemy focused checks temporary").AddComponent<CombatEffectsEnemyChecks>();return "Started";}
    void Check(string name,bool ok,string detail=""){log.Add((ok?"PASS ":"FAIL ")+name+" "+detail);File.WriteAllLines("Logs/CombatEffects/EnemyChecks.txt",log);}
    IEnumerator Reset()
    {
        stage=FindAnyObjectByType<StageManager>();if(stage.IsPlaying)stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);
        var old=stage;stage.RestartStage();while((stage=FindAnyObjectByType<StageManager>())==old)yield return null;yield return null;
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();yield return new WaitForSeconds(.4f);
    }
    void Place(EnemyHealth h,Vector3 p)
    {
        var nav=h.GetComponent<NavMeshAgent>();nav.enabled=true;nav.Warp(p);
        h.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(stage.player.transform.position-h.transform.position,Vector3.up));
        Physics.SyncTransforms();
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);yield return Reset();
        var h=stage.enemies[0];var ai=h.GetComponent<EnemyAI>();var fx=h.GetComponent<WeaponCombatEffects>();Place(h,new Vector3(-28,.05f,-35));
        var times=new List<double>();ai.ShotDischarged+=t=>times.Add(t);ai.enabled=true;
        float deadline=Time.realtimeSinceStartup+5;while(times.Count<2&&Time.realtimeSinceStartup<deadline)yield return null;
        Check("Real AI interval 1 second",times.Count==2&&times[1]-times[0]>=.999&&times[1]-times[0]<1.15,times.Count==2?"interval="+(times[1]-times[0]):"shots="+times.Count);
        ai.enabled=false;
        // A thin obstacle intersecting only the visual-barrel ray exercises the real surface-hit branch.
        yield return new WaitForSeconds(.5f);
        var surface=GameObject.CreatePrimitive(PrimitiveType.Cube);surface.name="Visual-ray cover temporary";
        surface.transform.position=ai.muzzle.position+(stage.player.AimPosition-ai.muzzle.position).normalized*.8f;
        surface.transform.localScale=Vector3.one*.025f;Physics.SyncTransforms();
        int surfaceBefore=fx.SurfaceBursts;float surfaceHP=stage.player.CurrentHealth;ai.enabled=true;
        yield return new WaitForSeconds(1.25f);
        Check("Enemy authoritative wall impact",fx.SurfaceBursts>surfaceBefore&&stage.player.CurrentHealth==surfaceHP,"surface="+(fx.SurfaceBursts-surfaceBefore)+", collider="+(ai.LastShot.collider?ai.LastShot.collider.name:"none"));
        ai.enabled=false;Destroy(surface);yield return null;
        // A muzzle obstruction must not discharge or generate fake impacts.
        var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.name="Blocked muzzle test temporary";cube.transform.position=ai.muzzle.position;cube.transform.localScale=Vector3.one*.15f;Physics.SyncTransforms();
        int before=fx.MuzzleBursts,impact=fx.CharacterBursts+fx.SurfaceBursts;float hp=stage.player.CurrentHealth;ai.enabled=true;yield return new WaitForSeconds(1.3f);
        Check("Blocked pistol no flash or fake hit",fx.MuzzleBursts==before&&fx.CharacterBursts+fx.SurfaceBursts==impact&&stage.player.CurrentHealth==hp);ai.enabled=false;Destroy(cube);
        h.TakeDamage(1000,h.transform.position,Vector3.forward);before=fx.MuzzleBursts;ai.enabled=true;yield return new WaitForSeconds(1.2f);Check("Dead enemy cannot flash",fx.MuzzleBursts==before&&!ai.tracer.enabled);
        yield return Reset();
        var frameCounts=new Dictionary<int,int>();int count=0;bool captured=false;
        for(int i=0;i<7;i++)
        {
            h=stage.enemies[i];Place(h,new Vector3(-31+i,.05f,-35));ai=h.GetComponent<EnemyAI>();
            var current=ai;
            ai.ShotDischarged+=t=>{count++;if(!frameCounts.ContainsKey(Time.frameCount))frameCounts[Time.frameCount]=0;frameCounts[Time.frameCount]++;if(!captured){captured=true;StartCoroutine(Capture());}};
            ai.enabled=true;
        }
        deadline=Time.realtimeSinceStartup+5;while(count<7&&Time.realtimeSinceStartup<deadline)yield return null;
        Check("Seven enemies real volley",count>=7&&stage.enemies.All(e=>e.GetComponent<WeaponCombatEffects>().MuzzleBursts>=1),"shots="+count+", peak same frame="+(frameCounts.Count>0?frameCounts.Values.Max():0));
        Check("All volley origins zero cm",stage.enemies.All(e=>e.GetComponent<WeaponCombatEffects>().MaximumOriginError==0));
        stage.player.TakeDamage(1000,stage.player.AimPosition,Vector3.forward);int stopped=count;yield return new WaitForSeconds(1.2f);
        Check("Game over stops future shots and tracer",count==stopped&&stage.enemies.All(e=>!e.GetComponent<EnemyAI>().tracer.enabled)&&FindObjectsByType<CombatParticleEffect>().Length==0);
        yield return Reset();
        h=stage.enemies[0];Place(h,new Vector3(-28,.05f,-35));ai=h.GetComponent<EnemyAI>();ai.enabled=true;deadline=Time.realtimeSinceStartup+4;while(h.GetComponent<WeaponCombatEffects>().MuzzleBursts==0&&Time.realtimeSinceStartup<deadline)yield return null;
        Check("Restart enemy firing resumes once",h.GetComponent<WeaponCombatEffects>().MuzzleBursts==1&&stage.player.CurrentHealth==90);ai.enabled=false;
        Check("DONE",true);Destroy(gameObject);
    }
    IEnumerator Capture(){yield return new WaitForEndOfFrame();var tex=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes("Logs/CombatEffects/Seven_Volley.png",tex.EncodeToPNG());Destroy(tex);}
}

