using UnityEngine;

/// <summary>Scene-owned voices for damage and bullet impacts, independent of particle lifetimes.</summary>
[DefaultExecutionOrder(-250), DisallowMultipleComponent]
public sealed class ImpactAudioPool : MonoBehaviour
{
    public AudioClip wallClip, floorClip;
    [Range(0, 1)] public float wallVolume = .45f, floorVolume = .40f;
    [Range(0, 1), Tooltip("Headroom for simultaneous impacts; existing weapon audio is untouched.")]
    public float mixGain = .1f;
    [Min(.01f)] public float minDistance = 2, maxDistance = 20;
    [Range(16, 128)] public int voiceCapacity = 64;
    public int Requests { get; private set; }
    public int WallRequests { get; private set; }
    public int FloorRequests { get; private set; }
    public int VoiceSteals { get; private set; }
    public int PeakVoices { get; private set; }
    public Vector3 LastSurfacePosition { get; private set; }
    public AudioSource LastSource { get; private set; }
    AudioSource[] voices;
    double[] until;
    StageManager stage;
    void Awake()
    {
        stage = FindAnyObjectByType<StageManager>();
        voices = new AudioSource[Mathf.Clamp(voiceCapacity, 16, 128)]; until = new double[voices.Length];
        for (int i = 0; i < voices.Length; i++)
        {
            var child = new GameObject("Impact voice " + i); child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false; source.loop = false; source.pitch = 1; source.dopplerLevel = 0;
            source.rolloffMode = AudioRolloffMode.Linear; source.priority = 160;
            voices[i] = source;
        }
    }
    public static bool IsFloor(Collider collider)
    {
        var surface = collider != null ? collider.GetComponentInParent<ImpactAudioSurface>() : null;
        return surface != null && surface.kind == ImpactAudioSurface.Kind.Floor;
    }
    public bool PlaySurface(PlayerWeapon.ShotRecord shot)
    {
        if (!shot.hasSurfaceHit || shot.collider == null || shot.damageApplied ||
            shot.collider.GetComponentInParent<PlayerHealth>() != null ||
            shot.collider.GetComponentInParent<EnemyHealth>() != null) return false;
        bool floor = IsFloor(shot.collider);
        if (!Play(floor ? floorClip : wallClip, floor ? floorVolume : wallVolume, shot.end, false)) return false;
        if (floor) FloorRequests++; else WallRequests++;
        LastSurfacePosition = shot.end;
        return true;
    }
    public bool Play(AudioClip clip, float volume, Vector3 point, bool twoDimensional, float? gainOverride = null)
    {
        if (!isActiveAndEnabled || voices == null || clip == null || (stage != null && !stage.IsPlaying)) return false;
        double now = AudioSettings.dspTime;
        int slot = -1, oldest = 0, active = 0;
        for (int i = 0; i < voices.Length; i++)
        {
            if (until[i] <= now && !voices[i].isPlaying) { if (slot < 0) slot = i; }
            else active++;
            if (until[i] < until[oldest]) oldest = i;
        }
        // Bounded worst-case fallback: honor the new request, retire only the oldest tail.
        // 64 voices cover all supported 5Hz/7-character cases without this fallback.
        if (slot < 0) { slot = oldest; voices[slot].Stop(); VoiceSteals++; }
        var source = voices[slot]; source.transform.position = point;
        source.spatialBlend = twoDimensional ? 0 : 1;
        source.minDistance = Mathf.Max(.01f, minDistance); source.maxDistance = Mathf.Max(source.minDistance + .01f, maxDistance);
        source.volume = Mathf.Clamp01(volume);
        GameSoundSettings.Register(source);source.PlayOneShot(clip, gainOverride.HasValue ? Mathf.Clamp(gainOverride.Value, 0, 4) : Mathf.Clamp01(mixGain));
        until[slot] = now + clip.length;
        LastSource = source; Requests++; PeakVoices = Mathf.Max(PeakVoices, Mathf.Min(active + 1, voices.Length));
        return true;
    }
    void OnDisable()
    {
        if (voices == null) return;
        for (int i = 0; i < voices.Length; i++) { if (voices[i] != null) voices[i].Stop(); until[i] = 0; }
    }
}
