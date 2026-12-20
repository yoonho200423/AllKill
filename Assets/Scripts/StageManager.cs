using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class StageManager : MonoBehaviour
{
    public enum StageState { Fighting, ReachGoal, Cleared, PlayerDead, Restarting, LoadingNextStage }
    public PlayerHealth player;
    public EnemyHealth[] enemies = System.Array.Empty<EnemyHealth>();
    public StageGoalTrigger goal;
    [Tooltip("Full build scene path. Empty means this is the final stage.")]
    public string nextStageScenePath = "";
    public UnityEvent allEnemiesDefeated = new UnityEvent();
    public UnityEvent stageCleared = new UnityEvent();
    public StageState State { get; private set; } = StageState.Fighting;
    public int RemainingEnemies => living.Count;
    public bool IsCleared => State == StageState.Cleared;
    public bool IsGoalReady => State == StageState.ReachGoal;
    public bool IsPlaying => State == StageState.Fighting || State == StageState.ReachGoal;
    public bool IsLoading => State == StageState.Restarting || State == StageState.LoadingNextStage;
    public bool HasNextStage => !string.IsNullOrWhiteSpace(nextStageScenePath);
    public string RestartError { get; private set; }
    readonly HashSet<EnemyHealth> living = new HashSet<EnemyHealth>();
    readonly Dictionary<EnemyHealth, UnityAction> listeners = new Dictionary<EnemyHealth, UnityAction>();
    bool initialized, completionRequested;
    Coroutine completion;

    // Start runs after all active EnemyHealth.Awake calls initialize health.
    void Start() { if (GetComponent<PauseMenu>() == null) gameObject.AddComponent<PauseMenu>(); initialized = true; Subscribe(); }
    void OnEnable() { if (initialized) Subscribe(); }
    void Subscribe()
    {
        Unsubscribe();
        living.Clear();
        foreach (var enemy in enemies)
        {
            if (enemy == null || listeners.ContainsKey(enemy)) continue;
            var captured = enemy;
            UnityAction callback = () => EnemyDied(captured);
            listeners.Add(enemy, callback);
            enemy.died.AddListener(callback);
            if (!enemy.IsDead) living.Add(enemy);
        }
        if (player != null) player.died.AddListener(PlayerDied);
        if (player == null || player.IsDead) { PlayerDied(); return; }
        if (State == StageState.Fighting && listeners.Count > 0 && living.Count == 0) OpenGoal();
    }
    void EnemyDied(EnemyHealth enemy)
    {
        // Duplicate notifications and unrelated enemies cannot change the count.
        if (enemy == null || !enemy.IsDead || !living.Remove(enemy)) return;
        if (State == StageState.Fighting && living.Count == 0 && player != null && !player.IsDead) OpenGoal();
    }
    void OpenGoal()
    {
        State = StageState.ReachGoal;
        goal?.SetReady(true);
        allEnemiesDefeated.Invoke();
    }
    public void RequestGoalEntry(StageGoalTrigger source, PlayerHealth entrant)
    {
        if (!isActiveAndEnabled || !IsGoalReady || RemainingEnemies != 0 || source != goal ||
            entrant != player || entrant == null || entrant.IsDead || !entrant.isActiveAndEnabled) return;
        completionRequested = true;
        if (completion == null) completion = StartCoroutine(CompleteAfterFrame());
    }
    IEnumerator CompleteAfterFrame()
    {
        // Include every Update/LateUpdate damage callback, regardless of script order.
        yield return new WaitForEndOfFrame();
        completion = null;
        if (!completionRequested) yield break;
        completionRequested = false;
        // A death in the same physics/update frame takes precedence over reaching the goal.
        if (!IsGoalReady || RemainingEnemies != 0 || player == null || player.IsDead || !player.isActiveAndEnabled) yield break;
        State = StageState.Cleared;
        LockResult();
        stageCleared.Invoke();
    }
    void PlayerDied()
    {
        if (!IsPlaying || (player != null && !player.IsDead)) return;
        completionRequested = false;
        State = StageState.PlayerDead;
        LockResult();
    }
    void LockResult()
    {
        goal?.SetReady(false);
        if (player != null)
        {
            player.BlockDamage();
            var movement = player.GetComponent<PlayerMovement>();
            var rig = movement != null ? movement.cameraRig : null;
            if (rig != null) rig.BlockForResult();
            var weapon = player.GetComponent<PlayerWeapon>();
            if (weapon != null) weapon.enabled = false;
            if (movement != null) movement.enabled = false;
        }
        // OnDisable already stops paths, tracers and unsubscribes damage awareness.
        foreach (var enemy in enemies)
            if (enemy != null && enemy.TryGetComponent<EnemyAI>(out var ai)) ai.enabled = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        GetComponent<StageHUD>()?.RefreshResult();
    }
    public void RestartStage()
    {
        if (!IsPlaying && State != StageState.PlayerDead && State != StageState.Cleared) return;
        var scene = SceneManager.GetActiveScene();
        RestartError = null;
        if (!scene.IsValid() || !scene.isLoaded || scene != gameObject.scene ||
            scene.buildIndex < 0 || !Application.CanStreamedLevelBeLoaded(scene.buildIndex))
        {
            RestartError = "현재 스테이지가 빌드 Scene List에 등록되지 않았습니다.";
            GetComponent<StageHUD>()?.RefreshResult();
            return;
        }
        LoadStage(scene.buildIndex, StageState.Restarting);
    }
    public void LoadNextStage()
    {
        // Only a completed stage may advance; synchronous state change locks repeat clicks.
        if (!isActiveAndEnabled || !IsCleared || !HasNextStage) return;
        RestartError = null;
        var index = SceneUtility.GetBuildIndexByScenePath(nextStageScenePath);
        if (SceneManager.GetActiveScene() != gameObject.scene || index < 0 ||
            index == gameObject.scene.buildIndex || !Application.CanStreamedLevelBeLoaded(index))
        {
            RestartError = "다음 스테이지를 불러올 수 없습니다. 빌드 Scene List를 확인하세요.";
            GetComponent<StageHUD>()?.RefreshResult();
            return;
        }
        LoadStage(index, StageState.LoadingNextStage);
    }
    void LoadStage(int buildIndex, StageState loadingState)
    {
        var previous = State;
        State = loadingState;
        GetComponent<StageHUD>()?.RefreshResult();
        Time.timeScale = 1;
        try
        {
            // Single load reconstructs authored players, enemies, HUD and baked NavMesh.
            var operation = SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
            if (operation == null) throw new System.InvalidOperationException("Scene load did not start.");
        }
        catch (System.Exception exception)
        {
            State = previous;
            RestartError = "스테이지를 불러오지 못했습니다. 다시 시도하세요.";
            Debug.LogError($"Stage load failed: {exception.Message}", this);
            GetComponent<StageHUD>()?.RefreshResult();
        }
    }
    void Unsubscribe()
    {
        foreach (var pair in listeners) if (pair.Key != null) pair.Key.died.RemoveListener(pair.Value);
        listeners.Clear();
        if (player != null) player.died.RemoveListener(PlayerDied);
    }
    void OnDisable()
    {
        completionRequested = false;
        if (completion != null) StopCoroutine(completion);
        completion = null;
        Unsubscribe();
    }
}
