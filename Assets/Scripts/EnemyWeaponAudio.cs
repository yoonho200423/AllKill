using UnityEngine;

[DefaultExecutionOrder(400), DisallowMultipleComponent, RequireComponent(typeof(EnemyAI))]
public sealed class EnemyWeaponAudio : MonoBehaviour
{
    public AudioClip shotClip;
    public AudioSource shotSource;
    [Range(0, 1)] public float volume = .75f;
    [Min(.01f)] public float minDistance = 3;
    [Min(.01f)] public float maxDistance = 25;
    public AudioRolloffMode rolloff = AudioRolloffMode.Linear;
    [Range(0, 1), Tooltip("Mix headroom for seven synchronized pistol transients; source volume remains independently adjustable.")]
    public float mixGain = .09f;
    public int ShotPlays { get; private set; }
    public int LastShotFrame { get; private set; } = -1;
    EnemyAI ai;
    EnemyHealth health;
    PlayerHealth player;
    StageManager stage;
    bool finishingShot;
    bool CanPlay => ai != null && ai.isActiveAndEnabled && !health.IsDead &&
        (player == null || !player.IsDead) && (stage == null || stage.IsPlaying);
    void Awake()
    {
        ai = GetComponent<EnemyAI>(); health = GetComponent<EnemyHealth>();
        player = FindAnyObjectByType<PlayerHealth>(); stage = FindAnyObjectByType<StageManager>();
        Configure();
    }
    void Configure()
    {
        if (shotSource == null) return;
        shotSource.playOnAwake = false; shotSource.loop = false; shotSource.spatialBlend = 1;
        shotSource.volume = volume; shotSource.minDistance = Mathf.Max(.01f, minDistance);
        shotSource.maxDistance = Mathf.Max(shotSource.minDistance + .01f, maxDistance);
        shotSource.rolloffMode = rolloff; shotSource.dopplerLevel = 0; shotSource.pitch = 1;
    }
    void OnEnable()
    {
        finishingShot = false;
        ai.ShotDischarged += OnShot; ai.FinishingShotDischarged += OnFinishingShot; ai.AttackStopped += Stop;
        health.died.AddListener(Stop);
        if (player != null) player.died.AddListener(Stop);
        if (stage != null) stage.stageCleared.AddListener(Stop);
    }
    void OnDisable()
    {
        if (ai != null) { ai.ShotDischarged -= OnShot; ai.FinishingShotDischarged -= OnFinishingShot; ai.AttackStopped -= Stop; }
        if (health != null) health.died.RemoveListener(Stop);
        if (player != null) player.died.RemoveListener(Stop);
        if (stage != null) stage.stageCleared.RemoveListener(Stop);
        Stop();
    }
    void OnShot(double time) { if (CanPlay) Play(); }
    // The shot that ends the game is heard to the end; other shots are still cut at GAME OVER.
    void OnFinishingShot(double time) { finishingShot = true; Play(); }
    void Play()
    {
        if (shotSource == null || shotClip == null) return;
        Configure();
        shotSource.transform.position = ai.LastShotOrigin;
        GameSoundSettings.Register(shotSource);shotSource.PlayOneShot(shotClip, mixGain);
        ShotPlays++; LastShotFrame = Time.frameCount;
    }
    void LateUpdate() { if (!CanPlay && (!finishingShot || health.IsDead)) Stop(); }
    void Stop() { if (shotSource != null && shotSource.isPlaying) shotSource.Stop(); }
}
