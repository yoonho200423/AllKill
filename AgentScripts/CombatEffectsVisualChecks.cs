using System;
using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;

public sealed class CombatEffectsVisualChecks:MonoBehaviour
{
    StageManager stage;PlayerWeapon weapon;Mouse mouse;GameObject wall,target;bool capture;string label;
    public static string Run(){new GameObject("FX visual verification temporary").AddComponent<CombatEffectsVisualChecks>();return "Started";}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);stage=FindAnyObjectByType<StageManager>();if(stage.IsPlaying)stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);var old=stage;stage.RestartStage();while((stage=FindAnyObjectByType<StageManager>())==old)yield return null;yield return null;
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        weapon=stage.player.GetComponent<PlayerWeapon>();mouse=InputSystem.AddDevice<Mouse>();
        var cc=stage.player.GetComponent<CharacterController>();cc.enabled=false;stage.player.transform.position=new Vector3(-28,.05f,-29);cc.enabled=true;Physics.SyncTransforms();yield return new WaitForSeconds(.4f);
        var pos=new Vector2(Screen.width/2,Screen.height/2);InputSystem.QueueStateEvent(mouse,new MouseState{position=pos}.WithButton(MouseButton.Right));yield return new WaitForSeconds(.05f);InputSystem.QueueStateEvent(mouse,new MouseState{position=pos});yield return new WaitForSeconds(.5f);
        weapon.ShotFired+=Shot;
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Visual wall temporary";wall.transform.position=Camera.main.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(7);wall.transform.localScale=new Vector3(3,3,.3f);Physics.SyncTransforms();yield return new WaitForSeconds(.3f);
        label="Wall_Visible";yield return Fire();Destroy(wall);wall=null;yield return new WaitForSeconds(.4f);
        target=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab"),stage.player.transform.position+Vector3.forward*5,Quaternion.identity);target.GetComponent<EnemyAI>().enabled=false;yield return new WaitForSeconds(.2f);
        var collider=target.GetComponentInChildren<Collider>();target.transform.position+=Camera.main.ViewportPointToRay(new Vector3(.5f,.5f,0)).GetPoint(7)-collider.bounds.center;Physics.SyncTransforms();yield return new WaitForSeconds(.3f);
        label="Enemy_Hit_Visible";yield return Fire();var health=target.GetComponent<EnemyHealth>();health.TakeDamage(health.CurrentHealth-10,target.transform.position,Vector3.forward);yield return new WaitForSeconds(.3f);label="Enemy_Kill_Visible";yield return Fire();
        File.AppendAllText("Logs/CombatEffects/VisualChecks.txt","DONE\n");Destroy(gameObject);
    }
    IEnumerator Fire(){capture=true;int before=weapon.TotalShots;InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width/2,Screen.height/2)}.WithButton(MouseButton.Left));float deadline=Time.realtimeSinceStartup+3;while(before==weapon.TotalShots&&Time.realtimeSinceStartup<deadline)yield return null;yield return new WaitForSeconds(.3f);}
    void Shot(PlayerWeapon.ShotRecord shot)
    {
        InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width/2,Screen.height/2)});
        if(!capture)return;capture=false;
        File.AppendAllText("Logs/CombatEffects/VisualChecks.txt",label+" collider="+(shot.collider?shot.collider.name:"none")+" damaged="+shot.damageApplied+" originError="+Vector3.Distance(shot.origin,weapon.muzzle.position)+"\n");
        StartCoroutine(Capture(label));
    }
    IEnumerator Capture(string name){yield return new WaitForSecondsRealtime(.035f);yield return new WaitForEndOfFrame();var tex=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes("Logs/CombatEffects/"+name+".png",tex.EncodeToPNG());Destroy(tex);}
    void OnDestroy(){if(weapon)weapon.ShotFired-=Shot;if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(wall)Destroy(wall);if(target)Destroy(target);}
}
