using UnityEngine;

/// <summary>One request per actual health decrease, including the lethal hit, independent of animation throttling.</summary>
[DefaultExecutionOrder(400), DisallowMultipleComponent]
public sealed class DamageImpactAudio : MonoBehaviour
{
    public AudioClip clip;
    [Range(0, 1)] public float volume = .65f;
    [Range(0, 4), Tooltip("Character-only gain; replaces rather than multiplies the surface pool gain. Values above one support RMS calibration of quiet clips.")]
    public float gain = .4f;
    public int Requests { get; private set; }
    public float LastDamage { get; private set; }
    PlayerHealth player;
    EnemyHealth enemy;
    ImpactAudioPool pool;
    float previousHealth;
    float Health => player != null ? player.CurrentHealth : enemy != null ? enemy.CurrentHealth : 0;
    void Awake()
    {
        player = GetComponent<PlayerHealth>(); enemy = GetComponent<EnemyHealth>();
        pool = FindAnyObjectByType<ImpactAudioPool>();
    }
    void OnEnable()
    {
        previousHealth = Health;
        if (player != null) player.damaged.AddListener(OnDamaged);
        if (enemy != null) enemy.damaged.AddListener(OnDamaged);
    }
    void OnDisable()
    {
        if (player != null) player.damaged.RemoveListener(OnDamaged);
        if (enemy != null) enemy.damaged.RemoveListener(OnDamaged);
    }
    void OnDamaged()
    {
        float current = Health, delta = previousHealth - current;
        previousHealth = current; // Update before playback, including nested damage notifications.
        if (!(delta > 0) || pool == null) return;
        var point = player != null ? player.AimPosition : transform.position + Vector3.up;
        if (pool.Play(clip, volume, point, player != null, gain)) { Requests++; LastDamage = delta; }
    }
}
