using UnityEngine;

// Local upper-body rotation deltas retargeted from the existing Humanoid damage clip.
public sealed class EnemyHitMotion : ScriptableObject
{
    public AnimationClip sourceClip;
    public Avatar avatar;
    public float duration;
    public Sample[] samples;
    [System.Serializable]
    public struct Sample { public Quaternion chest, neck, head; }
    public static Sample Neutral => new Sample { chest = Quaternion.identity, neck = Quaternion.identity, head = Quaternion.identity };
    public Sample Evaluate(float time)
    {
        if (samples == null || samples.Length < 2 || duration <= 0) return Neutral;
        float cursor = Mathf.Clamp01(time / duration) * (samples.Length - 1);
        int first = Mathf.FloorToInt(cursor), next = Mathf.Min(first + 1, samples.Length - 1);
        float t = cursor - first;
        return new Sample {
            chest = Quaternion.Slerp(samples[first].chest, samples[next].chest, t),
            neck = Quaternion.Slerp(samples[first].neck, samples[next].neck, t),
            head = Quaternion.Slerp(samples[first].head, samples[next].head, t)
        };
    }
}
