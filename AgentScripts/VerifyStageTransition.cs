using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
public static class VerifyStageTransition {
    static readonly List<string> rows=new List<string>();
    static StageManager M=>UnityEngine.Object.FindAnyObjectByType<StageManager>();
    static StageHUD H=>M.GetComponent<StageHUD>();
    static void Check(string n,bool p,string d=""){rows.Add((p?"PASS ":"FAIL ")+n+" "+d);System.IO.File.WriteAllLines("StageTransitionEvidence.txt",rows);}
    static async Task Wait(){await Task.Delay(600);}
    static void Move(bool inside){var cc=M.player.GetComponent<CharacterController>();cc.enabled=false;M.player.transform.position=M.goal.transform.position+new Vector3(0,-.9f,inside?0:-8);cc.enabled=true;Physics.SyncTransforms();}
    static void Quiet(){foreach(var e in M.enemies)e.GetComponent<EnemyAI>().enabled=false;}
    static async Task Clear(){Quiet();Move(false);await Wait();foreach(var e in M.enemies)e.TakeDamage(1000,e.transform.position,Vector3.forward);await Wait();Check("All dead unlock goal",M.IsGoalReady);Move(true);await Wait();Check("Physical entry clear and combat locked",M.IsCleared&&H.ClearVisible&&!H.GameOverVisible&&!M.player.GetComponent<PlayerMovement>().enabled&&!M.player.GetComponent<PlayerWeapon>().enabled);}
    static void Initial(string name,int count){
        var p=M.player;var w=p.GetComponent<PlayerWeapon>();var rig=p.GetComponent<PlayerMovement>().cameraRig;
        Check(name+" initial state",SceneManager.GetActiveScene().name==name&&M.RemainingEnemies==count&&M.enemies.Length==count&&M.IsPlaying&&!M.goal.Ready&&!H.ResultVisible&&!H.NextStageButton.gameObject.activeInHierarchy);
        Check(name+" HP ammo camera input reset",p.CurrentHealth==p.maxHealth&&w.Ammo==w.stats.magazineSize&&!w.IsReloading&&w.enabled&&p.GetComponent<PlayerMovement>().enabled&&rig.enabled&&!rig.IsGameOver&&rig.target==p.transform);
        Check(name+" HUD count",H.CountText.Contains($"{count:00} / {count:00}"));
        Check(name+" single runtime owners",UnityEngine.Object.FindObjectsByType<StageManager>(FindObjectsInactive.Include).Length==1&&UnityEngine.Object.FindObjectsByType<StageHUD>(FindObjectsInactive.Include).Length==1&&UnityEngine.Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Include).Length==1&&UnityEngine.Object.FindObjectsByType<MasterOutputLimiter>(FindObjectsInactive.Include).Length==1&&UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include).Length==1);
        var limiter=UnityEngine.Object.FindAnyObjectByType<MasterOutputLimiter>();Check(name+" limiter retained",limiter.enabled&&limiter.ceiling==.89f&&limiter.lookaheadMs==5&&limiter.releaseMs==80&&!limiter.bypassForVerification);
    }
    public static async Task<string> Main(){
        if(!Application.isPlaying)throw new Exception("Play required");rows.Clear();SceneManager.LoadScene("SampleScene");await Wait();Initial("SampleScene",7);
        Quiet();M.LoadNextStage();Move(true);await Wait();Check("Pre-clear no transition or clear",M.IsPlaying&&M.RemainingEnemies==7&&!H.NextStageButton.gameObject.activeInHierarchy);
        await Clear();Check("Stage01 clear two correct labels",H.NextStageButton.gameObject.activeInHierarchy&&H.RestartButton.GetComponentInChildren<UnityEngine.UI.Text>().text=="다시 하기"&&H.NextStageButton.GetComponentInChildren<UnityEngine.UI.Text>().text=="다음 스테이지");
        H.RestartButton.onClick.Invoke();await Wait();Initial("SampleScene",7);
        Quiet();M.player.TakeDamage(1000,Vector3.zero,Vector3.forward);await Wait();Check("Stage01 game over hides next",H.GameOverVisible&&!H.ClearVisible&&!H.NextStageButton.gameObject.activeInHierarchy);M.LoadNextStage();Check("Game over rejects direct next",M.State==StageManager.StageState.PlayerDead);H.RestartButton.onClick.Invoke();await Wait();Initial("SampleScene",7);
        await Clear();var path=M.nextStageScenePath;M.nextStageScenePath="Assets/Scenes/MissingStage.unity";M.LoadNextStage();Check("Missing destination fails without losing result",M.IsCleared&&!string.IsNullOrEmpty(M.RestartError)&&H.RestartButton.interactable);M.nextStageScenePath=path;
        var oldPlayer=M.player;int loads=0;UnityEngine.Events.UnityAction<Scene,LoadSceneMode> loaded=(s,mode)=>loads++;SceneManager.sceneLoaded+=loaded;
        try {var old=M;H.NextStageButton.onClick.Invoke();Check("Loading disables both buttons",old.IsLoading&&!H.RestartButton.interactable&&!H.NextStageButton.interactable);old.LoadNextStage();old.RestartStage();old.LoadNextStage();await Wait();Check("Repeated clicks only one load",loads==1);}
        finally{SceneManager.sceneLoaded-=loaded;}
        Initial("Stage02",10);Check("Stage01 objects destroyed",oldPlayer==null&&GameObject.Find("Stage01_Enemies")==null&&GameObject.Find("Stage01_Prototype")==null);
        Check("Stage02 spawn",Vector3.Distance(M.player.transform.position,new Vector3(-24,.04f,-17))<.3f);
        Quiet();M.player.TakeDamage(1000,Vector3.zero,Vector3.forward);await Wait();Check("Stage02 game over hides next",H.GameOverVisible&&!H.ClearVisible&&!H.NextStageButton.gameObject.activeInHierarchy);H.RestartButton.onClick.Invoke();await Wait();Initial("Stage02",10);
        await Clear();Check("Final stage restart only",!M.HasNextStage&&!H.NextStageButton.gameObject.activeInHierarchy&&H.RestartButton.interactable);M.LoadNextStage();Check("Final stage cannot load next",M.IsCleared);H.RestartButton.onClick.Invoke();await Wait();Initial("Stage02",10);
        Quiet();foreach(var e in M.enemies)e.TakeDamage(1000,e.transform.position,Vector3.forward);M.RequestGoalEntry(M.goal,M.player);M.player.TakeDamage(1000,Vector3.zero,Vector3.forward);await Wait();Check("Same-frame death still wins",H.GameOverVisible&&!H.ClearVisible&&!H.NextStageButton.gameObject.activeInHierarchy);
        SceneManager.LoadScene("SampleScene");await Wait();await Clear();return string.Join("\n",rows);
    }
}
