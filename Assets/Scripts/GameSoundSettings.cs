using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class GameSoundSettings : MonoBehaviour
{
    public static float Master { get; private set; } = 1;
    public static float Sfx { get; private set; } = 1;
    static float listenerBaseline = 1;
    public static volatile float EffectGain = 1;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        listenerBaseline = AudioListener.volume;
        Master = Read("MasterVolume"); Sfx = Read("SFXVolume"); EffectGain = Sfx;
        AudioListener.volume = listenerBaseline * Master;
        var go = new GameObject("Sound settings"); DontDestroyOnLoad(go); go.AddComponent<GameSoundSettings>();
    }
    static float Read(string key) { float v = PlayerPrefs.GetFloat(key, 1); return float.IsNaN(v) || float.IsInfinity(v) || v < 0 || v > 1 ? 1 : v; }
    public static void SetMaster(float value) { Master = Mathf.Clamp01(value); AudioListener.volume = listenerBaseline * Master; Save(); }
    public static void SetSfx(float value) { Sfx = Mathf.Clamp01(value); EffectGain = Sfx; Save(); }
    public static void Save() { PlayerPrefs.SetFloat("MasterVolume", Master); PlayerPrefs.SetFloat("SFXVolume", Sfx); PlayerPrefs.Save(); }
    void OnApplicationQuit() { Save(); AudioListener.volume = listenerBaseline; }
    public static void Register(AudioSource source)
    {
        if (source != null && source.GetComponent<SfxVolumeFilter>() == null) source.gameObject.AddComponent<SfxVolumeFilter>();
    }
}
