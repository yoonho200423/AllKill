using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class VerifyStage02 {
    static List<string> rows=new List<string>();
    static StageManager M => UnityEngine.Object.FindAnyObjectByType<StageManager>();
    static void Check(string name,bool pass,string detail="") {rows.Add((pass?"PASS ":"FAIL ")+name+" "+detail);System.IO.File.WriteAllLines("Stage02PlayModeEvidence.txt",rows);}
    static async Task Wait(int ms=300) {await Task.Delay(ms);}
    static void Move(Vector3 p) {var cc=M.player.GetComponent<CharacterController>();cc.enabled=false;M.player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    static async Task Fresh(string scene) {SceneManager.LoadScene(scene);await Wait(800);}
    static void KillAll() {foreach(var e in M.enemies)e.TakeDamage(1000,e.transform.position,Vector3.forward);}
    static void Quiet() {foreach(var e in M.enemies)e.GetComponent<EnemyAI>().enabled=false;}
    public static async Task<string> Main() {
        if(!Application.isPlaying)throw new Exception("Play Mode required");
        rows.Clear();await Fresh("Stage02");
        var m=M;var hud=m.GetComponent<StageHUD>();m.player.BlockDamage();
        Check("Stage02 initial player/camera/HUD/ten enemies",m.enemies.Length==10 && m.RemainingEnemies==10 && Camera.main!=null && hud.CountText.Contains("10 / 10") && !m.player.IsDead,hud.CountText);
        Check("AI stats unchanged",m.enemies.All(e=>e.stats.maxHealth==100 && e.stats.patrolRadius==5 && e.stats.fieldOfView==50 && e.stats.attackRange==8 && e.stats.attackDamage==10 && e.stats.attackInterval==1));
        var start=m.player.transform.position;
        Check("Initial two guards not simultaneously attacking",m.enemies.Take(2).Count(e=>e.GetComponent<EnemyAI>().State==EnemyAI.AIState.Attack)<2);
        await Wait(5500);
        foreach(var e in m.enemies) {
            var ai=e.GetComponent<EnemyAI>();var a=e.GetComponent<NavMeshAgent>();var path=new NavMeshPath();
            Check(e.name+" patrol and connected path",a.isOnNavMesh && ai.PatrolPathSelections>0 && NavMesh.CalculatePath(start,e.transform.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete,"patrol selections="+ai.PatrolPathSelections);
        }
        foreach(var p in new[]{new Vector3(-24,0,-17),new Vector3(-23,0,10),new Vector3(6,0,12),new Vector3(24,0,4),new Vector3(14,0,-8),new Vector3(25,0,-17)}) {
            var path=new NavMeshPath();Check("A-E route "+p,NavMesh.CalculatePath(start,p,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete);
        }
        Quiet();Move(new Vector3(-28,0,-16));var controller=m.player.GetComponent<CharacterController>();
        for(int i=0;i<25;i++){controller.Move(Vector3.left*.2f);await Wait(10);}
        Check("CharacterController blocked by west wall",m.player.transform.position.x>-29.5f,m.player.transform.position.ToString());
        var cover=GameObject.Find("ReceptionDesk").GetComponent<Collider>();
        Check("Cover blocks bullet ray at chest height",Physics.Linecast(new Vector3(-17,1.2f,-14),new Vector3(-17,1.2f,-8),out var hit, m.player.GetComponent<PlayerWeapon>().stats.hitMask,QueryTriggerInteraction.Ignore)&&hit.collider==cover);
        Move(m.goal.transform.position+Vector3.down*.9f);await Wait();Check("Living enemies prevent physical exit clear",!m.IsCleared && m.RemainingEnemies==10);
        Move(new Vector3(-24,0,-17));
        foreach(var e in m.enemies) {
            var ai=e.GetComponent<EnemyAI>();ai.enabled=true;
            var pos=e.transform.position;NavMeshHit h=default;bool found=false;
            for(int angle=0;angle<360;angle+=30) {
                var target=pos+Quaternion.Euler(0,angle,0)*Vector3.forward*3;
                if(NavMesh.SamplePosition(target,out h,.4f,NavMesh.AllAreas) && !Physics.Linecast(pos+Vector3.up*1.2f,h.position+Vector3.up*1.2f,ai.Stats.obstructionMask,QueryTriggerInteraction.Ignore)) {found=true;break;}
            }
            if(!found) { h.position=pos+Vector3.forward*2; }
            Move(h.position);e.transform.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(h.position-pos,Vector3.up));
            int shots=ai.TotalShots;await Wait(1800);
            Check(e.name+" detect/attack",ai.TotalShots>shots,"shots="+ai.TotalShots+", state="+ai.State);
            e.TakeDamage(10,e.transform.position,Vector3.forward);Check(e.name+" damaged",e.CurrentHealth==90);
            e.TakeDamage(1000,e.transform.position,Vector3.forward);await Wait(100);
            Check(e.name+" dead",e.IsDead && ai.State==EnemyAI.AIState.Dead);
        }
        await Wait();Check("Ten deaths switch objective",m.IsGoalReady && m.RemainingEnemies==0 && hud.CountText.Contains("00 / 10") && m.goal.Ready,hud.ObjectiveText);
        int clears=0;m.stageCleared.AddListener(()=>clears++);
        Move(m.goal.transform.position+new Vector3(-6,-.9f,0));await Wait();Move(m.goal.transform.position+Vector3.down*.9f);await Wait();
        Check("Physical exit displays STAGE CLEAR",m.IsCleared && hud.ClearVisible && clears==1);
        m.RequestGoalEntry(m.goal,m.player);await Wait();Check("Clear once only",clears==1);
        hud.RestartButton.onClick.Invoke();await Wait(1000);Check("Clear restart restores ten and progress",M.RemainingEnemies==10 && M.State==StageManager.StageState.Fighting && !M.goal.Ready && !M.GetComponent<StageHUD>().ResultVisible);
        Quiet();KillAll();M.RequestGoalEntry(M.goal,M.player);M.player.TakeDamage(1000,Vector3.zero,Vector3.forward);await Wait();
        Check("GAME OVER wins same-frame clear",M.State==StageManager.StageState.PlayerDead && M.GetComponent<StageHUD>().GameOverVisible);
        M.GetComponent<StageHUD>().RestartButton.onClick.Invoke();await Wait(1000);Check("Game over restart restores ten",M.RemainingEnemies==10 && !M.player.IsDead && M.State==StageManager.StageState.Fighting);
        await Fresh("SampleScene");Quiet();Check("Stage01 seven and HUD",M.enemies.Length==7 && M.RemainingEnemies==7 && M.GetComponent<StageHUD>().CountText.Contains("07 / 07"));
        Move(M.goal.transform.position+Vector3.down*.9f);await Wait();Check("Stage01 early goal blocked",!M.IsCleared);
        Move(M.goal.transform.position+new Vector3(0,-.9f,-8));await Wait();KillAll();await Wait();Check("Stage01 goal unlock",M.IsGoalReady);
        Move(M.goal.transform.position+Vector3.down*.9f);await Wait();Check("Stage01 physical clear",M.IsCleared && M.GetComponent<StageHUD>().ClearVisible);
        M.RestartStage();await Wait(1000);Check("Stage01 restart seven",M.RemainingEnemies==7 && M.State==StageManager.StageState.Fighting);
        await Fresh("Stage02");
        return string.Join("\n",rows);
    }
}
