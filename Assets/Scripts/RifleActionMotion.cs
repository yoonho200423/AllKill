using UnityEngine;

// Retargeted samples of the imported Humanoid clip, limited to the rifle arms.
public sealed class RifleActionMotion : ScriptableObject
{
    public AnimationClip sourceClip;
    public Avatar avatar;
    public Sample[] samples;
    [System.Serializable]
    public struct Sample
    {
        public Vector3 right, left, leftElbow;
        public Quaternion rightRotation, leftRotation;
    }
    public Sample Evaluate(float normalizedTime)
    {
        if (samples == null || samples.Length == 0) return default;
        float cursor = Mathf.Clamp01(normalizedTime) * (samples.Length - 1);
        int first = Mathf.FloorToInt(cursor), next = Mathf.Min(first + 1, samples.Length - 1);
        float t = cursor - first;
        return new Sample {
            right = Vector3.Lerp(samples[first].right, samples[next].right, t),
            left = Vector3.Lerp(samples[first].left, samples[next].left, t),
            leftElbow = Vector3.Lerp(samples[first].leftElbow, samples[next].leftElbow, t),
            rightRotation = Quaternion.Slerp(samples[first].rightRotation, samples[next].rightRotation, t),
            leftRotation = Quaternion.Slerp(samples[first].leftRotation, samples[next].leftRotation, t)
        };
    }
}
