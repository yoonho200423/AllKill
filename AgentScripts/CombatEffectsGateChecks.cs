using System.IO;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class CombatEffectsGateChecks:MonoBehaviour
{
    Mouse mouse;StageManager stage;PlayerWeapon weapon;WeaponCombatEffects fx;GameObject cover;
    public static string Run(){new GameObject("FX gates temporary").AddComponent<CombatEffectsGateChecks>();return "Started";}
    void Check(string s,bool ok){File.AppendAllText("Logs/CombatEffects/GateChecks.txt",(ok?"PASS ":"FAIL ")+s+"\n");}
    IEnumerator Start()
    {
        File.WriteAllText("Logs/CombatEffects/GateChecks.txt","");DontDestroyOnLoad(gameObject);stage=FindAnyObjectByType<StageManager>();foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        weapon=stage.player.GetComponent<PlayerWeapon>();fx=weapon.GetComponent<WeaponCombatEffects>();mouse=InputSystem.AddDevice<Mouse>();
        var p=new Vector2(Screen.width*.5f,Screen.height*.7f);InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(MouseButton.Left));yield return new WaitForSeconds(.3f);InputSystem.QueueStateEvent(mouse,new MouseState{position=p});yield return new WaitForSeconds(.1f);
        cover=GameObject.CreatePrimitive(PrimitiveType.Cube);cover.name="Embedded muzzle temporary";cover.transform.position=weapon.muzzle.position;cover.transform.localScale=Vector3.one*.8f;Physics.SyncTransforms();int n=weapon.TotalShots,b=fx.MuzzleBursts,a=weapon.Ammo;
        InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(MouseButton.Left));yield return new WaitForSeconds(.25f);InputSystem.QueueStateEvent(mouse,new MouseState{position=p});yield return new WaitForSeconds(.05f);
        Check("Embedded rifle muzzle preserves ammo/flash policy",weapon.TotalShots>n&&fx.MuzzleBursts-b==weapon.TotalShots-n&&a-weapon.Ammo==weapon.TotalShots-n&&weapon.LastShot.collider==cover.GetComponent<Collider>());
        Destroy(cover);cover=null;stage.player.TakeDamage(1000,Vector3.zero,Vector3.forward);n=weapon.TotalShots;b=fx.MuzzleBursts;InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(MouseButton.Left));yield return new WaitForSeconds(.3f);Check("GAME OVER held rifle input suppressed",weapon.TotalShots==n&&fx.MuzzleBursts==b&&FindObjectsByType<CombatParticleEffect>().Length==0);InputSystem.QueueStateEvent(mouse,new MouseState{position=p});
        var old=stage;stage.RestartStage();while((stage=FindAnyObjectByType<StageManager>())==old)yield return null;yield return null;weapon=stage.player.GetComponent<PlayerWeapon>();fx=weapon.GetComponent<WeaponCombatEffects>();
        foreach(var h in stage.enemies)h.TakeDamage(1000,h.transform.position,Vector3.forward);stage.RequestGoalEntry(stage.goal,stage.player);yield return new WaitForSeconds(.1f);n=weapon.TotalShots;InputSystem.QueueStateEvent(mouse,new MouseState{position=p}.WithButton(MouseButton.Left));yield return new WaitForSeconds(.3f);Check("STAGE CLEAR held rifle input suppressed",stage.IsCleared&&weapon.TotalShots==n&&fx.MuzzleBursts==0&&FindObjectsByType<CombatParticleEffect>().Length==0);Destroy(gameObject);
    }
    void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(cover)Destroy(cover);}
}
