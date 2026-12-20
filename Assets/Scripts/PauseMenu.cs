using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

[DefaultExecutionOrder(-1000)]
public sealed class PauseMenu : MonoBehaviour
{
    public static bool IsPaused { get; private set; }
    public static int ResumeFrame { get; private set; } = -1;
    StageManager manager;
    AllKillCameraRig rig;
    GameObject panel;
    TMP_FontAsset font;
    TMP_Text error;
    bool oldAudioPause;
    bool oldReleased;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetState() { IsPaused = false; ResumeFrame = -1; }
    void Start()
    {
        manager = GetComponent<StageManager>();
        rig = manager.player != null ? manager.player.GetComponent<PlayerMovement>()?.cameraRig : null;
        font = GetComponent<StageHUD>()?.hudFont;
        Build();
    }
    void Update()
    {
        if (IsPaused && !manager.IsPlaying) { Resume(); return; }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && manager.IsPlaying)
        { if (IsPaused) Resume(); else Pause(); }
    }
    public void Pause()
    {
        if (IsPaused || !manager.IsPlaying) return;
        oldReleased = rig != null && rig.CursorReleased;
        oldAudioPause = AudioListener.pause;
        IsPaused = true; Time.timeScale = 0; AudioListener.pause = true;
        panel.SetActive(true); Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
    }
    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false; ResumeFrame = Time.frameCount; Time.timeScale = 1; AudioListener.pause = oldAudioPause;
        if (panel != null) panel.SetActive(false);
        if (rig != null) rig.RestoreAfterPause(oldReleased);
        GameSoundSettings.Save();
    }
    void Restart()
    {
        Resume(); manager.RestartStage();
        if (!manager.IsLoading) { Pause(); error.text = manager.RestartError; }
    }
    void Title()
    {
        const string path = "Assets/Scenes/MainMenu.unity";
        if (!Application.CanStreamedLevelBeLoaded(path)) { error.text = "타이틀 씬을 불러올 수 없습니다."; return; }
        Resume();
        try { SceneManager.LoadSceneAsync(path); }
        catch (System.Exception) { Pause(); error.text = "타이틀 씬을 불러올 수 없습니다."; }
    }
    void OnDisable() { Resume(); }
    RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform)); var r = go.GetComponent<RectTransform>();
        r.SetParent(parent, false); r.anchorMin = r.anchorMax = new Vector2(.5f,.5f); r.sizeDelta = size; r.anchoredPosition = position; return r;
    }
    TMP_Text Text(Transform parent, string value, Vector2 position, Vector2 size, int point = 28)
    {
        var t = Rect(parent, value, position, size).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = value; t.fontSize = point; t.color = Color.white; t.alignment = TextAlignmentOptions.Center; t.raycastTarget = false; return t;
    }
    void Button(Transform parent, string label, float y, UnityEngine.Events.UnityAction action)
    {
        var r = Rect(parent,label,new Vector2(0,y),new Vector2(420,58));
        var image = r.gameObject.AddComponent<Image>(); image.color = Color.white;
        var b = r.gameObject.AddComponent<Button>(); b.targetGraphic = image;
        var colors = b.colors; colors.normalColor = new Color(.18f,.18f,.2f); colors.highlightedColor = new Color(.65f,.1f,.14f); colors.pressedColor = new Color(.9f,.15f,.2f); colors.selectedColor = colors.highlightedColor; b.colors = colors;
        b.onClick.AddListener(action); Text(r,label,Vector2.zero,new Vector2(420,58));
    }
    void Volume(Transform parent,string label,float y,float value,UnityEngine.Events.UnityAction<float> changed)
    {
        Text(parent,label,new Vector2(-175,y),new Vector2(130,40),24);
        var percent = Text(parent,"",new Vector2(220,y),new Vector2(90,40),24);
        var r = Rect(parent,label+" slider",new Vector2(30,y),new Vector2(240,30));
        var bg = r.gameObject.AddComponent<Image>(); bg.color = new Color(.3f,.3f,.32f);
        var slider = r.gameObject.AddComponent<Slider>(); slider.minValue = 0; slider.maxValue = 1;
        var handle = Rect(r,"Handle",Vector2.zero,new Vector2(18,36)); var hi = handle.gameObject.AddComponent<Image>(); hi.color = new Color(.9f,.15f,.2f);
        slider.handleRect = handle; slider.targetGraphic = hi; slider.direction = Slider.Direction.LeftToRight;
        slider.SetValueWithoutNotify(value); percent.text = Mathf.RoundToInt(value*100)+"%";
        slider.onValueChanged.AddListener(v => { changed(v); percent.text = Mathf.RoundToInt(v*100)+"%"; });
    }
    void Build()
    {
        panel = new GameObject("Pause Canvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster)); panel.transform.SetParent(transform,false);
        var canvas = panel.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var scale = panel.GetComponent<CanvasScaler>(); scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scale.referenceResolution = new Vector2(1920,1080); scale.matchWidthOrHeight = .5f;
        var overlay = Rect(panel.transform,"Dim",Vector2.zero,Vector2.zero); overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one; overlay.offsetMin = overlay.offsetMax = Vector2.zero; overlay.gameObject.AddComponent<Image>().color = new Color(0,0,0,.65f);
        var body = Rect(overlay,"Pause panel",Vector2.zero,new Vector2(620,680)); body.gameObject.AddComponent<Image>().color = new Color(.055f,.055f,.065f,.98f);
        Text(body,"PAUSE",new Vector2(0,265),new Vector2(500,65),48).color = new Color(.9f,.15f,.2f);
        Button(body,"계속하기",170,Resume); Button(body,"다시 시작",95,Restart);
        Text(body,"사운드 설정",new Vector2(0,10),new Vector2(500,40));
        Volume(body,"전체 음량",-55,GameSoundSettings.Master,GameSoundSettings.SetMaster); Volume(body,"효과음",-115,GameSoundSettings.Sfx,GameSoundSettings.SetSfx);
        Button(body,"타이틀로",-215,Title); error = Text(body,"",new Vector2(0,-290),new Vector2(570,60),20);
        panel.SetActive(false);
    }
}
