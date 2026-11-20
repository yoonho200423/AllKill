using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class StageHUD : MonoBehaviour
{
    public StageManager manager;
    public string ObjectiveText { get; private set; }
    public string CountText { get; private set; }
    public bool ClearVisible => clear != null && clear.gameObject.activeSelf;
    Text objective, count, clear, goalMarker;
    Canvas canvas;
    Font font;
    void Awake()
    {
        // Use installed Korean fonts without adding/distributing a system font asset.
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 24);
        var root = new GameObject("Stage HUD (runtime)",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler));
        root.transform.SetParent(transform,false);
        canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
        var panel = new GameObject("Stage objective panel",typeof(RectTransform),typeof(Image));
        panel.transform.SetParent(root.transform,false);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
        rect.anchoredPosition = new Vector2(24,-96); rect.sizeDelta = new Vector2(490,150);
        var image = panel.GetComponent<Image>(); image.color = new Color(.025f,.04f,.055f,.86f); image.raycastTarget = false;
        MakeText(panel.transform,"STAGE 01",22,new Vector2(16,-12),new Vector2(460,30));
        objective = MakeText(panel.transform,"",22,new Vector2(16,-48),new Vector2(460,64));
        count = MakeText(panel.transform,"",20,new Vector2(16,-116),new Vector2(460,28));
        clear = MakeText(root.transform,"STAGE CLEAR",56,Vector2.zero,new Vector2(800,120));
        clear.rectTransform.anchorMin = clear.rectTransform.anchorMax = clear.rectTransform.pivot = new Vector2(.5f,.5f);
        clear.alignment = TextAnchor.MiddleCenter; clear.color = new Color(.3f,1,.65f);
        clear.gameObject.SetActive(false);
        goalMarker = MakeText(root.transform,"",22,Vector2.zero,new Vector2(380,82));
        goalMarker.alignment = TextAnchor.MiddleCenter;
        goalMarker.rectTransform.pivot = new Vector2(.5f,.5f);
        goalMarker.color = new Color(.3f,1,.65f);
        goalMarker.gameObject.SetActive(false);
    }
    Text MakeText(Transform parent,string value,int size,Vector2 position,Vector2 dimensions)
    {
        var go = new GameObject("Stage text",typeof(RectTransform),typeof(Text),typeof(Outline)); go.transform.SetParent(parent,false);
        var text = go.GetComponent<Text>(); text.font = font; text.fontSize = size; text.text = value;
        text.color = Color.white; text.raycastTarget = false;
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = new Vector2(0,1);
        text.rectTransform.anchoredPosition = position; text.rectTransform.sizeDelta = dimensions;
        go.GetComponent<Outline>().effectColor = new Color(0,0,0,.8f);
        return text;
    }
    void LateUpdate()
    {
        if (manager == null) return;
        ObjectiveText = manager.State == StageManager.StageState.Fighting ? "목표: 모든 적 처치" :
            manager.State == StageManager.StageState.PlayerDead ? "플레이어 사망" :
            manager.IsCleared ? "최종 도착 지점 도달 완료" : "모든 적 처치 완료\n목표: 최종 도착 지점으로 이동";
        CountText = $"남은 적: {manager.RemainingEnemies}";
        objective.text = ObjectiveText; count.text = CountText;
        clear.gameObject.SetActive(manager.IsCleared);
        var showGoal = manager.IsGoalReady && manager.goal != null && manager.player != null;
        goalMarker.gameObject.SetActive(showGoal);
        if (!showGoal) return;
        var cam = Camera.main;
        if (cam == null) { goalMarker.gameObject.SetActive(false); return; }
        var position = manager.goal.transform.position;
        var point = cam.WorldToViewportPoint(position + Vector3.up * 2);
        if (point.z < 0) { point.x = 1-point.x; point.y = 1-point.y; }
        var rect = goalMarker.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(Mathf.Clamp(point.x,.12f,.88f),Mathf.Clamp(point.y,.1f,.9f));
        rect.anchoredPosition = Vector2.zero;
        goalMarker.text = manager.goal.RequiresExit ? "밖으로 나간 뒤 다시 진입하세요" :
            $"▼ 최종 도착 지점\n{Vector3.Distance(manager.player.transform.position,position):0} m";
    }
    void OnDisable() { if(canvas != null) canvas.enabled = false; }
    void OnEnable() { if(canvas != null) canvas.enabled = true; }
    void OnDestroy() { if(font != null) Destroy(font); }
}
