using UnityEngine;

// Humanoid clip samples retargeted to the enemy Avatar, relative to its aiming pose.
public sealed class EnemyPistolMotion : ScriptableObject
{
    public AnimationClip sourceClip;
    public Avatar avatar;
    public float duration;
    public Sample[] samples;
    [System.Serializable]
    public struct Sample
    {
        public Vector3 hand, rightElbow, leftElbow;
        public Quaternion rotation;
    }
    public Sample Evaluate(float time)
    {
        if (samples == null || samples.Length < 2 || duration <= 0)
            return new Sample { rotation = Quaternion.identity };
        float cursor = Mathf.Clamp01(time / duration) * (samples.Length - 1);
        int first = Mathf.FloorToInt(cursor), next = Mathf.Min(first + 1, samples.Length - 1);
        float t = cursor - first;
        return new Sample {
            hand = Vector3.Lerp(samples[first].hand, samples[next].hand, t),
            rightElbow = Vector3.Lerp(samples[first].rightElbow, samples[next].rightElbow, t),
            leftElbow = Vector3.Lerp(samples[first].leftElbow, samples[next].leftElbow, t),
            rotation = Quaternion.Slerp(samples[first].rotation, samples[next].rotation, t)
        };
    }
}
