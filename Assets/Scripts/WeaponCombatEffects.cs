using UnityEngine;

/// <summary>Consumes authoritative shot results only; never casts or changes gameplay.</summary>
[DefaultExecutionOrder(400), DisallowMultipleComponent]
public sealed class WeaponCombatEffects : MonoBehaviour
{
    public CombatParticleEffect muzzlePrefab, characterHitPrefab, surfaceHitPrefab;
    public int MuzzleBursts { get; private set; }
    public int CharacterBursts { get; private set; }
    public int SurfaceBursts { get; private set; }
    public float MaximumOriginError { get; private set; }
    PlayerWeapon weapon;
    EnemyAI enemy;
    EnemyHealth health;
    PlayerHealth player;
    StageManager stage;
    Transform poolRoot;
    CombatParticleEffect[][] pools;
    bool finishingShot;
    bool CanShow => (stage == null || stage.IsPlaying) &&
        (player == null || !player.IsDead) &&
        (weapon != null ? weapon.isActiveAndEnabled : enemy != null && enemy.isActiveAndEnabled && !health.IsDead);

    void Awake()
    {
        weapon = GetComponent<PlayerWeapon>();
        enemy = GetComponent<EnemyAI>();
        health = GetComponent<EnemyHealth>();
        stage = FindAnyObjectByType<StageManager>();
        player = FindAnyObjectByType<PlayerHealth>();
        poolRoot = new GameObject(name + " Combat FX Pool").transform;
        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(poolRoot.gameObject, gameObject.scene);
        var prefabs = new[] { muzzlePrefab, characterHitPrefab, surfaceHitPrefab };
        pools = new CombatParticleEffect[3][];
        for (int kind = 0; kind < 3; kind++)
        {
            // A full magazine can catch up in one slow frame without overwriting a burst.
            int capacity = weapon != null ? 30 : 2;
            pools[kind] = new CombatParticleEffect[capacity];
            if (prefabs[kind] == null) continue;
            for (int i = 0; i < capacity; i++)
            {
                pools[kind][i] = Instantiate(prefabs[kind], poolRoot);
                pools[kind][i].Clear();
            }
        }
    }
    void OnEnable()
    {
        if (weapon != null) weapon.ShotFired += PlayerShot;
        finishingShot = false;
        if (enemy != null) { enemy.ShotDischarged += EnemyShot; enemy.FinishingShotDischarged += EnemyFinishingShot; enemy.AttackStopped += Clear; }
        if (health != null) health.died.AddListener(Clear);
        if (player != null) player.died.AddListener(Clear);
        if (stage != null) stage.stageCleared.AddListener(Clear);
    }
    void OnDisable()
    {
        if (weapon != null) weapon.ShotFired -= PlayerShot;
        if (enemy != null) { enemy.ShotDischarged -= EnemyShot; enemy.FinishingShotDischarged -= EnemyFinishingShot; enemy.AttackStopped -= Clear; }
        if (health != null) health.died.RemoveListener(Clear);
        if (player != null) player.died.RemoveListener(Clear);
        if (stage != null) stage.stageCleared.RemoveListener(Clear);
        Clear();
    }
    void PlayerShot(PlayerWeapon.ShotRecord shot) => Show(shot, weapon.muzzle);
    void EnemyShot(double time) => Show(enemy.LastShot, enemy.muzzle);
    // The game-ending shot shows its short bursts even though the result state is already set.
    void EnemyFinishingShot(double time) { finishingShot = true; EnemyShot(time); }
    void Show(PlayerWeapon.ShotRecord shot, Transform muzzle)
    {
        if ((!CanShow && !finishingShot) || muzzle == null) return;
        MaximumOriginError = Mathf.Max(MaximumOriginError, Vector3.Distance(shot.origin, muzzle.position));
        if (Burst(0, shot.origin, muzzle.forward, muzzle)) MuzzleBursts++;
        if (shot.damageApplied)
        {
            if (Burst(1, shot.end, shot.hasSurfaceHit ? shot.normal : -shot.direction)) CharacterBursts++;
        }
        else if (shot.hasSurfaceHit && shot.collider != null &&
                 shot.collider.GetComponentInParent<EnemyHealth>() == null &&
                 shot.collider.GetComponentInParent<PlayerHealth>() == null)
        {
            if (Burst(2, shot.end, shot.normal)) SurfaceBursts++;
        }
    }
    bool Burst(int kind, Vector3 point, Vector3 direction, Transform muzzle = null)
    {
        foreach (var effect in pools[kind])
            if (effect != null && !effect.gameObject.activeSelf)
            { effect.PlayAt(point, direction, muzzle); return true; }
        return false;
    }
    void LateUpdate()
    {
        if (!CanShow && !finishingShot) { Clear(); return; }
        foreach (var pool in pools) foreach (var effect in pool) if (effect != null) effect.Tick();
    }
    public void Clear()
    {
        if (pools == null) return;
        foreach (var pool in pools) foreach (var effect in pool) if (effect != null) effect.Clear();
    }
    void OnDestroy() { if (poolRoot != null) Destroy(poolRoot.gameObject); }
}
