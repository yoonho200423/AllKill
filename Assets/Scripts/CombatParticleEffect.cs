using UnityEngine;

/// <summary>A replaceable, prewarmed particle burst. Local +Z is the emission direction.</summary>
[DisallowMultipleComponent, RequireComponent(typeof(ParticleSystem))]
public sealed class CombatParticleEffect : MonoBehaviour
{
    public float lifetime = .15f;
    public int particleCount = 10;
    ParticleSystem particles;
    Transform follow;
    float expires;
    public Vector3 EmissionPosition { get; private set; }
    public int Plays { get; private set; }
    void Awake() => particles = GetComponent<ParticleSystem>();
    public void PlayAt(Vector3 point, Vector3 direction, Transform muzzle = null)
    {
        follow = muzzle;
        EmissionPosition = point;
        transform.SetPositionAndRotation(point, Quaternion.LookRotation(direction.sqrMagnitude > .000001f ? direction : Vector3.up));
        gameObject.SetActive(true);
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        particles.Play(true);
        particles.Emit(particleCount);
        // Emit occurs after Unity's particle update in the post-pose shot phase.
        // Refresh bounds/render data now so an 80ms burst is visible this frame.
        particles.Simulate(.016f, true, false, false);
        particles.Play(true);
        expires = Time.unscaledTime + lifetime;
        Plays++;
    }
    public void Tick()
    {
        if (!gameObject.activeSelf) return;
        if (Time.unscaledTime >= expires) { Clear(); return; }
        if (follow != null) transform.SetPositionAndRotation(follow.position, follow.rotation);
    }
    public void Clear()
    {
        if (particles != null) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        follow = null;
        gameObject.SetActive(false);
    }
}
