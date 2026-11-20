using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class StageManager : MonoBehaviour
{
    public enum StageState { Fighting, ReachGoal, Cleared, PlayerDead }
    public PlayerHealth player;
    public EnemyHealth[] enemies = System.Array.Empty<EnemyHealth>();
    public StageGoalTrigger goal;
    public UnityEvent allEnemiesDefeated = new UnityEvent();
    public UnityEvent stageCleared = new UnityEvent();
    public StageState State { get; private set; } = StageState.Fighting;
    public int RemainingEnemies => living.Count;
    public bool IsCleared => State == StageState.Cleared;
    public bool IsGoalReady => State == StageState.ReachGoal;
    readonly HashSet<EnemyHealth> living = new HashSet<EnemyHealth>();
    readonly Dictionary<EnemyHealth, UnityAction> listeners = new Dictionary<EnemyHealth, UnityAction>();
    bool initialized, completionRequested;

    // Start runs after all active EnemyHealth.Awake calls initialize health.
    void Start() { initialized = true; Subscribe(); }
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
    }
    void LateUpdate()
    {
        if (!completionRequested) return;
        completionRequested = false;
        // A death in the same physics/update frame takes precedence over reaching the goal.
        if (!IsGoalReady || RemainingEnemies != 0 || player == null || player.IsDead || !player.isActiveAndEnabled) return;
        State = StageState.Cleared;
        stageCleared.Invoke();
    }
    void PlayerDied()
    {
        completionRequested = false;
        if (!IsCleared) State = StageState.PlayerDead;
        goal?.SetReady(false);
    }
    void Unsubscribe()
    {
        foreach (var pair in listeners) if (pair.Key != null) pair.Key.died.RemoveListener(pair.Value);
        listeners.Clear();
        if (player != null) player.died.RemoveListener(PlayerDied);
    }
    void OnDisable() { completionRequested = false; Unsubscribe(); }
}
