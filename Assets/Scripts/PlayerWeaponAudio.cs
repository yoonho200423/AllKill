using UnityEngine;

/// <summary>Audio presentation only. Weapon events and reload progress remain authoritative.</summary>
[DefaultExecutionOrder(400), DisallowMultipleComponent, RequireComponent(typeof(PlayerWeapon))]
public sealed class PlayerWeaponAudio : MonoBehaviour
{
    [System.Serializable]
    public struct ReloadCue
    {
        [Range(0, 1)] public float phase;
        public AudioClip clip;
    }
    public AudioClip shotClip;
    [Range(0, 1)] public float shotVolume = .60f;
    [Range(0, 1)] public float reloadVolume = .7f;
    [Range(0, 1), Tooltip("6dB mix headroom for simultaneous rifle and seven pistol shots. Does not change clip pitch or duration.")]
    public float mixGain = .5f;
    public ReloadCue[] reloadCues = System.Array.Empty<ReloadCue>();
    public AudioSource shotSource, reloadSource;
    public int ShotPlays { get; private set; }
    public int ReloadStarts { get; private set; }
    public int ReloadCuePlays { get; private set; }
    public int LastShotFrame { get; private set; } = -1;
    public float LastCueProgress { get; private set; }
    public int LastCueIndex { get; private set; } = -1;
    PlayerWeapon weapon;
    PlayerHealth health;
    StageManager stage;
    bool reloadActive;
    int nextCue;
    bool CanPlay => weapon != null && weapon.isActiveAndEnabled &&
        (health == null || !health.IsDead) && (stage == null || stage.IsPlaying);

    void Awake()
    {
        weapon = GetComponent<PlayerWeapon>(); health = GetComponent<PlayerHealth>();
        stage = FindAnyObjectByType<StageManager>();
        Configure(shotSource); Configure(reloadSource);
    }
    static void Configure(AudioSource source)
    {
        if (source == null) return;
        source.playOnAwake = false; source.loop = false; source.spatialBlend = 0;
        source.pitch = 1; source.dopplerLevel = 0;
    }
    void OnEnable()
    {
        weapon.ShotFired += OnShot;
        weapon.reloadStarted.AddListener(OnReload);
        weapon.reloadCompleted.AddListener(OnReloadCompleted);
        if (health != null) health.died.AddListener(StopAll);
        if (stage != null) stage.stageCleared.AddListener(StopAll);
    }
    void OnDisable()
    {
        if (weapon != null)
        {
            weapon.ShotFired -= OnShot;
            weapon.reloadStarted.RemoveListener(OnReload);
            weapon.reloadCompleted.RemoveListener(OnReloadCompleted);
        }
        if (health != null) health.died.RemoveListener(StopAll);
        if (stage != null) stage.stageCleared.RemoveListener(StopAll);
        StopAll();
    }
    void OnShot(PlayerWeapon.ShotRecord shot)
    {
        if (!CanPlay || shotSource == null || shotClip == null) return;
        shotSource.volume = shotVolume;
        // OneShot voices overlap: a 1.5s tail is not restarted by the next 0.2s shot.
        GameSoundSettings.Register(shotSource);shotSource.PlayOneShot(shotClip, mixGain);
        ShotPlays++; LastShotFrame = Time.frameCount;
    }
    void OnReload()
    {
        if (!CanPlay || !weapon.IsReloading) return;
        if (reloadSource != null) reloadSource.Stop();
        nextCue = 0; reloadActive = true; ReloadStarts++;
        PlayDueCues(0);
    }
    void OnReloadCompleted()
    {
        // Completion leaves the final mechanical reverb tail intact; cancellation stops it.
        reloadActive = false;
    }
    void Update()
    {
        if (!CanPlay) { StopAll(); return; }
        if (!reloadActive) return;
        if (!weapon.IsReloading) { StopReload(); return; }
        PlayDueCues(1 - weapon.ReloadRemainingFraction);
    }
    void PlayDueCues(float progress)
    {
        while (nextCue < reloadCues.Length && progress + .00001f >= reloadCues[nextCue].phase)
        {
            int index = nextCue++;
            var clip = reloadCues[index].clip;
            if (clip == null || reloadSource == null) continue;
            reloadSource.volume = reloadVolume;
            GameSoundSettings.Register(reloadSource);reloadSource.PlayOneShot(clip, mixGain);
            LastCueIndex = index; LastCueProgress = progress; ReloadCuePlays++;
        }
    }
    void StopReload()
    {
        reloadActive = false; nextCue = 0;
        if (reloadSource != null && reloadSource.isPlaying) reloadSource.Stop();
    }
    void StopAll()
    {
        StopReload();
        if (shotSource != null && shotSource.isPlaying) shotSource.Stop();
    }
}
