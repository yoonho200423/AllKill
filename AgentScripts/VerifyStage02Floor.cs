using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
public static class VerifyStage02Floor {
    static List<string> rows=new List<string>();
    static StageManager M=>UnityEngine.Object.FindAnyObjectByType<StageManager>();
    static void Check(string n,bool p,string d=""){rows.Add((p?"PASS ":"FAIL ")+n+" "+d);System.IO.File.WriteAllLines("Stage02FloorPlayEvidence.txt",rows);}
    static void Move(Vector3 p){var c=M.player.GetComponent<CharacterController>();c.enabled=false;M.player.transform.position=p;c.enabled=true;Physics.SyncTransforms();}
    static void Kill(){foreach(var e in M.enemies)e.TakeDamage(1000,e.transform.position,Vector3.forward);}
    public static async Task<string> Main(){
        if(!Application.isPlaying)throw new Exception("Play required");rows.Clear();SceneManager.LoadScene("SampleScene");await Task.Delay(500);Kill();M.RequestGoalEntry(M.goal,M.player);await Task.Delay(250);M.GetComponent<StageHUD>().NextStageButton.onClick.Invoke();await Task.Delay(700);
        Check("Stage01 clear button loads Stage02",SceneManager.GetActiveScene().name=="Stage02"&&M.RemainingEnemies==10&&M.player.CurrentHealth==100&&M.player.GetComponent<PlayerWeapon>().Ammo==30);
        var visual=GameObject.Find("FloorVisuals_FBX_4mTiles");Check("150 FBX tiles visible without colliders",visual!=null&&visual.transform.childCount==150&&visual.GetComponentsInChildren<Renderer>().All(r=>r.enabled&&r.sharedMaterials.All(m=>m!=null))&&visual.GetComponentsInChildren<Collider>().Length==0);
        var floor=GameObject.Find("Stage02_Facility_60x40").GetComponentsInChildren<BoxCollider>().Where(c=>c.name=="Floor").ToArray();
        Check("Four original floor colliders intact",floor.Length==4&&floor.All(c=>c.enabled&&!c.isTrigger&&c.size==Vector3.one&&c.center==Vector3.zero&&c.transform.localScale==new Vector3(30,1,20)&&!c.GetComponent<MeshRenderer>().enabled));
        M.player.BlockDamage();await Task.Delay(2500);Check("Player remains on floor",M.player.transform.position.y>-.1f&&M.player.transform.position.y<.3f);
        foreach(var e in M.enemies)Check(e.name+" NavMesh patrol",e.GetComponent<NavMeshAgent>().isOnNavMesh&&e.GetComponent<EnemyAI>().PatrolPathSelections>0);
        foreach(var e in M.enemies)e.GetComponent<EnemyAI>().enabled=false;
        var cc=M.player.GetComponent<CharacterController>();var movement=M.player.GetComponent<PlayerMovement>();movement.enabled=false;
        foreach(var target in new[]{new Vector3(-23,0,10),new Vector3(6,0,12),new Vector3(24,0,4),new Vector3(14,0,-8),new Vector3(25,0,-17)}){
            var path=new NavMeshPath();bool connected=NavMesh.CalculatePath(M.player.transform.position,target,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
            foreach(var corner in path.corners){int limit=0;while(Vector3.ProjectOnPlane(corner-M.player.transform.position,Vector3.up).magnitude>.15f&&limit++<300){cc.Move(Vector3.ClampMagnitude(Vector3.ProjectOnPlane(corner-M.player.transform.position,Vector3.up),.2f)+Vector3.down*.02f);await Task.Delay(1);}}
            Check("Physical traversal "+target,connected&&Vector3.ProjectOnPlane(target-M.player.transform.position,Vector3.up).magnitude<.6f&&M.player.transform.position.y>-.1f);
            Check("Original collider supports "+target,Physics.Raycast(M.player.transform.position+Vector3.up,Vector3.down,out var hit,2)&&floor.Contains(hit.collider));
        }
        movement.enabled=true;var rig=movement.cameraRig;Check("Existing camera bound",Camera.main==rig.GetComponent<Camera>()&&rig.target==M.player.transform&&rig.enabled);
        var weapon=M.player.GetComponent<PlayerWeapon>();int shots=weapon.TotalShots;typeof(PlayerWeapon).GetMethod("Fire",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(weapon,new object[]{Time.timeAsDouble});
        Check("Combat/audio/effect smoke",weapon.TotalShots==shots+1&&M.player.GetComponent<PlayerWeaponAudio>().ShotPlays>0&&M.player.GetComponent<WeaponCombatEffects>().MuzzleBursts>0);
        Move(M.goal.transform.position+Vector3.down*.9f);await Task.Delay(200);Check("Living enemies block clear",!M.IsCleared&&M.RemainingEnemies==10);
        Move(M.goal.transform.position+new Vector3(-6,-.9f,0));await Task.Delay(200);Kill();await Task.Delay(200);Check("All dead unlock goal",M.IsGoalReady);
        Move(M.goal.transform.position+Vector3.down*.9f);await Task.Delay(250);Check("Physical exit clears",M.IsCleared&&M.GetComponent<StageHUD>().ClearVisible);
        M.GetComponent<StageHUD>().RestartButton.onClick.Invoke();await Task.Delay(700);Check("Restart restores floor and state",M.IsPlaying&&M.RemainingEnemies==10&&M.player.CurrentHealth==100&&M.player.GetComponent<PlayerWeapon>().Ammo==30&&GameObject.Find("FloorVisuals_FBX_4mTiles").transform.childCount==150);
        return string.Join("\n",rows);
    }
}
