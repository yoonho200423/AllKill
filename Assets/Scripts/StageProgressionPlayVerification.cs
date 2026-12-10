#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;

public sealed class StageProgressionPlayVerification : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    StageManager manager;
    StageHUD hud;
    string scenePath;
    int clears, defeated;
    public bool Finished { get; private set; }
    public bool hudOnly;
    bool MatchesCount() => hud.CountText == $"남은 적  {manager.RemainingEnemies:00} / {manager.enemies.Where(e=>e!=null).Distinct().Count():00}" &&
        hud.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text==hud.CountText);
    bool MatchesObjective(string expected) => hud.ObjectiveText == expected &&
        hud.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text==expected);
    void Check(string name,bool pass,string detail="")
    {
        results.Add($"{(pass ? "PASS" : "FAIL")} {name}: {detail}");
        System.IO.File.WriteAllLines("Logs/StageProgressionVerification.txt",results);
    }
    IEnumerator Wait(float seconds) { var end=Time.time+seconds; while(Time.time<end) yield return null; }
    IEnumerator PhysicsFrames() { yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate(); yield return null; }
    IEnumerator Fresh()
    {
        EditorSceneManager.LoadSceneInPlayMode(scenePath,new LoadSceneParameters(LoadSceneMode.Single));
        yield return null; yield return null;
        manager=FindAnyObjectByType<StageManager>(); hud=FindAnyObjectByType<StageHUD>();
        clears=defeated=0; manager.stageCleared.AddListener(()=>clears++); manager.allEnemiesDefeated.AddListener(()=>defeated++);
        yield return Wait(.25f);
        foreach(var enemy in manager.enemies) enemy.GetComponent<EnemyAI>().enabled=false;
        Move(false); yield return PhysicsFrames();
    }
    void Move(bool inside)
    {
        var cc=manager.player.GetComponent<CharacterController>(); cc.enabled=false;
        manager.player.transform.position=manager.goal.transform.position+new Vector3(0,-.7f,inside?0:-8);
        cc.enabled=true; Physics.SyncTransforms();
    }
    void Kill(EnemyHealth enemy) => enemy.TakeDamage(1000,enemy.transform.position,Vector3.forward);
    void KillAll() { foreach(var enemy in manager.enemies) Kill(enemy); }
    IEnumerator Capture(string suffix)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot("Screenshots/Stage01_"+suffix+".png");
        yield return null;
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject); scenePath=SceneManager.GetActiveScene().path;
        yield return Fresh();
        Check("Seven authored enemies alive at once and initial objective",manager.enemies.Length==7 && manager.enemies.All(e=>e.gameObject.activeInHierarchy && !e.IsDead) && manager.RemainingEnemies==7 && manager.State==StageManager.StageState.Fighting && MatchesObjective("목표: 모든 적 처치") && MatchesCount());
        if (hudOnly) {
            KillAll(); yield return Wait(.2f);
            Check("All-dead HUD switches objective",manager.IsGoalReady && manager.RemainingEnemies==0 && MatchesObjective("목표: 최종 도착 지점으로 이동") && MatchesCount() && manager.goal.readyIndicator.activeSelf && !hud.ClearVisible);
            Finished=true; Debug.Log(string.Join("\n",results)); yield break;
        }
        Check("All seven spawn on NavMesh with retained AI stats",manager.enemies.All(e=>e.GetComponent<NavMeshAgent>().isOnNavMesh && e.stats.fieldOfView==50 && e.stats.patrolRadius==5));
        Check("Existing StageExit geometry is a non-solid trigger",manager.goal.name=="StageExit" && manager.goal.GetComponent<BoxCollider>().isTrigger && manager.goal.GetComponent<Rigidbody>().isKinematic && !manager.goal.readyIndicator.activeSelf);
        yield return Capture("Start");
        Move(true); yield return PhysicsFrames();
        Check("Early goal entry does not clear",clears==0 && !manager.IsCleared && manager.RemainingEnemies==7);
        manager.enemies[0].died.Invoke();
        Check("Spurious live-enemy death notification cannot decrement",manager.RemainingEnemies==7);
        foreach(var i in new[]{6,2,4,0,5,1}) Kill(manager.enemies[i]);
        Check("Arbitrary kill order updates remaining count",manager.RemainingEnemies==1 && !manager.IsGoalReady && clears==0);
        manager.enemies[6].died.Invoke();
        Check("Duplicate enemy death cannot decrement twice",manager.RemainingEnemies==1);
        Kill(manager.enemies[3]); yield return Wait(.2f);
        Check("Last death inside goal only opens objective",manager.IsGoalReady && manager.RemainingEnemies==0 && clears==0 && defeated==1 && manager.goal.RequiresExit);
        Check("All-dead HUD and goal indicator enabled",MatchesObjective("목표: 최종 도착 지점으로 이동") && MatchesCount() && manager.goal.readyIndicator.activeSelf && !hud.ClearVisible);
        Check("All-dead preserves movement weapon and camera",manager.player.GetComponent<PlayerMovement>().enabled && manager.player.GetComponent<PlayerWeapon>().enabled && manager.player.GetComponent<PlayerMovement>().cameraRig.enabled && Time.timeScale==1);
        yield return Capture("GoalUnlockedInside");
        // A new child Collider entering while the body is still inside must not count as re-entry.
        var child=new GameObject("Extra player collider fixture"); child.transform.SetParent(manager.player.transform,false);
        child.AddComponent<SphereCollider>().isTrigger=true; Physics.SyncTransforms(); yield return PhysicsFrames();
        Check("Compound player collider cannot bypass exit requirement",clears==0 && manager.goal.RequiresExit);
        Move(false); yield return PhysicsFrames();
        Check("Full exit arms fresh goal entry",!manager.goal.RequiresExit && clears==0);
        Move(true); yield return PhysicsFrames();
        Check("Fresh physical player entry clears and shows HUD",manager.IsCleared && clears==1 && hud.ClearVisible);
        yield return Capture("Clear");
        Move(false); yield return PhysicsFrames(); Move(true); yield return PhysicsFrames();
        foreach(var enemy in manager.enemies) enemy.died.Invoke();
        Check("Repeated entry and death events cannot duplicate clear",clears==1 && defeated==1 && manager.RemainingEnemies==0);

        yield return Fresh();
        Move(true); yield return PhysicsFrames(); Move(false); yield return PhysicsFrames();
        KillAll(); yield return Wait(.2f);
        Check("Prior visit followed by all kills outside never auto-clears",manager.IsGoalReady && clears==0 && !manager.goal.RequiresExit);
        var stranger=GameObject.CreatePrimitive(PrimitiveType.Cube); stranger.name="Non-player goal fixture";
        stranger.transform.position=manager.goal.transform.position;
        stranger.AddComponent<Rigidbody>().isKinematic=true; Physics.SyncTransforms(); yield return PhysicsFrames();
        Check("Non-player trigger cannot clear",clears==0 && manager.IsGoalReady);
        var foreignPlayer=new GameObject("Unbound player fixture"); foreignPlayer.transform.position=manager.goal.transform.position;
        foreignPlayer.AddComponent<PlayerHealth>().showHud=false; foreignPlayer.AddComponent<CapsuleCollider>(); foreignPlayer.AddComponent<Rigidbody>().isKinematic=true;
        Physics.SyncTransforms(); yield return PhysicsFrames();
        Check("Only the stage's assigned player can clear",clears==0);
        Destroy(stranger); Destroy(foreignPlayer); yield return null;
        Move(true); yield return PhysicsFrames();
        Check("Return after an early visit clears exactly once",manager.IsCleared && clears==1);

        yield return Fresh(); KillAll();
        manager.player.TakeDamage(1000,Vector3.zero,Vector3.zero);
        Move(true); yield return PhysicsFrames();
        Check("Dead player cannot clear even after all enemies die",manager.State==StageManager.StageState.PlayerDead && clears==0 && !hud.ClearVisible && !manager.goal.readyIndicator.activeSelf);

        yield return Fresh(); KillAll();
        manager.RequestGoalEntry(manager.goal,manager.player);
        manager.player.TakeDamage(1000,Vector3.zero,Vector3.zero);
        yield return null; yield return null;
        Check("Player death cancels a pending same-frame completion",manager.State==StageManager.StageState.PlayerDead && clears==0);

        yield return Fresh();
        Move(true); KillAll(); // Before the next physics Trigger callback.
        yield return PhysicsFrames();
        Check("Overlap before first trigger callback still requires exit",manager.IsGoalReady && manager.goal.RequiresExit && clears==0);
        Move(false); yield return PhysicsFrames(); Move(true); yield return PhysicsFrames();
        Check("Exit and re-entry completes the overlap-order case",manager.IsCleared && clears==1);
        Finished=true;
        Debug.Log(string.Join("\n",results));
    }
    void OnDestroy() { if(!Finished && results.Count>0) Check("Suite completed",false,"Interrupted"); }
}
#endif
