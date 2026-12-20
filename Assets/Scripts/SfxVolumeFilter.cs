using UnityEngine;
[DisallowMultipleComponent]
public sealed class SfxVolumeFilter : MonoBehaviour
{
    void OnAudioFilterRead(float[] data, int channels)
    {
        float gain = GameSoundSettings.EffectGain;
        for (int i = 0; i < data.Length; i++) data[i] *= gain;
    }
}
