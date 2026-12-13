using UnityEngine;

/// <summary>Same authoritative shot events/results used by WeaponCombatEffects; no additional raycasts.</summary>
[DefaultExecutionOrder(400), DisallowMultipleComponent]
public sealed class ShotSurfaceAudio : MonoBehaviour
{
    PlayerWeapon weapon;
    EnemyAI enemy;
    ImpactAudioPool pool;
    public int Requests { get; private set; }
    public Vector3 LastPosition { get; private set; }
    void Awake()
    {
        weapon = GetComponent<PlayerWeapon>(); enemy = GetComponent<EnemyAI>();
        pool = FindAnyObjectByType<ImpactAudioPool>();
    }
    void OnEnable()
    {
        if (weapon != null) weapon.ShotFired += PlayerShot;
        if (enemy != null) enemy.ShotDischarged += EnemyShot;
    }
    void OnDisable()
    {
        if (weapon != null) weapon.ShotFired -= PlayerShot;
        if (enemy != null) enemy.ShotDischarged -= EnemyShot;
    }
    void PlayerShot(PlayerWeapon.ShotRecord shot) => Show(shot);
    void EnemyShot(double time) => Show(enemy.LastShot);
    void Show(PlayerWeapon.ShotRecord shot)
    {
        if (pool != null && pool.PlaySurface(shot)) { Requests++; LastPosition = shot.end; }
    }
}
