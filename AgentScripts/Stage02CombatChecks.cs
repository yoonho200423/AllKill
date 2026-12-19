using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
public static class Stage02CombatChecks {
    static List<string> rows=new List<string>();
    static void Check(string n,bool p,string d=""){rows.Add((p?"PASS ":"FAIL ")+n+" "+d);System.IO.File.WriteAllLines("Stage02CombatEvidence.txt",rows);}
    static void Move(PlayerHealth p,Vector3 v){var cc=p.GetComponent<CharacterController>();cc.enabled=false;p.transform.position=v;cc.enabled=true;Physics.SyncTransforms();}
    public static async Task<string> Main(){
        rows.Clear();SceneManager.LoadScene("Stage02");await Task.Delay(700);
        var m=UnityEngine.Object.FindAnyObjectByType<StageManager>();var p=m.player;p.BlockDamage();
        Check("Stage02 title",m.GetComponent<StageHUD>().GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text=="STAGE 02"));
        foreach(var e in m.enemies)e.GetComponent<EnemyAI>().enabled=false;
        var cc=p.GetComponent<CharacterController>();var movement=p.GetComponent<PlayerMovement>();movement.enabled=false;
        foreach(var target in new[]{new Vector3(-23,0,10),new Vector3(6,0,12),new Vector3(24,0,4),new Vector3(14,0,-8),new Vector3(25,0,-17)}){
            var path=new NavMeshPath();NavMesh.CalculatePath(p.transform.position,target,NavMesh.AllAreas,path);
            foreach(var corner in path.corners){int steps=0;while(Vector3.Distance(Vector3.ProjectOnPlane(p.transform.position-corner,Vector3.up),Vector3.zero)>.15f && steps++<300){var d=Vector3.ProjectOnPlane(corner-p.transform.position,Vector3.up);cc.Move(Vector3.ClampMagnitude(d,.2f)+Vector3.down*.02f);await Task.Delay(1);}}
            Check("Physical player route "+target,Vector3.ProjectOnPlane(p.transform.position-target,Vector3.up).magnitude<.6f,p.transform.position.ToString());
        }
        var rig=Camera.main.GetComponent<AllKillCameraRig>();var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var resolve=typeof(AllKillCameraRig).GetMethod("ResolveShoulderPosition",flags);
        var pivot=new Vector3(-27,1.7f,-16);var boom=new Vector3(-6,0,0);var resolved=(Vector3)resolve.Invoke(rig,new object[]{pivot,boom});
        Check("Shoulder camera retracts before boundary",resolved.x>-29.5f && Vector3.Distance(pivot,resolved)<6,resolved.ToString());
        var e0=m.enemies[0];e0.GetComponent<NavMeshAgent>().Warp(new Vector3(14,0,-10));Move(p,new Vector3(14,0,-15));p.transform.rotation=Quaternion.identity;
        rig.enabled=false;typeof(AllKillCameraRig).GetField("shoulderView",flags).SetValue(rig,true);
        Camera.main.transform.position=p.transform.position+new Vector3(0,1.6f,0);Camera.main.transform.LookAt(e0.transform.position+Vector3.up*1.1f);
        var weapon=p.GetComponent<PlayerWeapon>();var fire=typeof(PlayerWeapon).GetMethod("Fire",flags);int old=weapon.TotalShots;float hp=e0.CurrentHealth;
        await Task.Delay(300);for(int i=0;i<20&&!e0.IsDead;i++){fire.Invoke(weapon,new object[]{Time.timeAsDouble});await Task.Delay(120);}
        Check("Rifle fire and damage through existing Fire method",weapon.TotalShots>old && e0.CurrentHealth<hp,"shots="+(weapon.TotalShots-old)+" health="+e0.CurrentHealth);
        Check("Rifle kill",e0.IsDead);
        Check("Rifle muzzle/hit effects",p.GetComponent<WeaponCombatEffects>().MuzzleBursts>0 && p.GetComponent<WeaponCombatEffects>().CharacterBursts>0);
        Check("Rifle audio events",p.GetComponent<PlayerWeaponAudio>().ShotPlays>0);
        movement.enabled=true;
        typeof(AllKillCameraRig).GetField("cursorReleased",flags).SetValue(rig,false);
        typeof(AllKillCameraRig).GetField("resumeNeedsRelease",flags).SetValue(rig,false);
        Check("Reload",weapon.BeginReload(),"focused="+Application.isFocused);await Task.Delay(3000);Check("Reload completed",!weapon.IsReloading && weapon.Ammo==weapon.stats.magazineSize);
        SceneManager.LoadScene("Stage02");await Task.Delay(700);m=UnityEngine.Object.FindAnyObjectByType<StageManager>();m.player.BlockDamage();
        var enemy=m.enemies[0];var ai=enemy.GetComponent<EnemyAI>();foreach(var other in m.enemies.Skip(1))other.GetComponent<EnemyAI>().enabled=false;
        enemy.GetComponent<NavMeshAgent>().Warp(new Vector3(14,0,-6));enemy.transform.rotation=Quaternion.Euler(0,180,0);Move(m.player,new Vector3(14,0,-17));var initial=enemy.transform.position;
        await Task.Delay(3000);Check("Chase closes distance on NavMesh",Vector3.Distance(enemy.transform.position,initial)>1 && ai.TotalShots>0,ai.State+" shots="+ai.TotalShots);
        Check("Pistol audio and muzzle effects",enemy.GetComponent<EnemyWeaponAudio>().ShotPlays>0 && enemy.GetComponent<WeaponCombatEffects>().MuzzleBursts>0);
        SceneManager.LoadScene("Stage02");await Task.Delay(500);
        return string.Join("\n",rows);
    }
}
