using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

[DisallowMultipleComponent]
public sealed class StageHUD : MonoBehaviour
{
    public StageManager manager;
    public string stageTitle = "STAGE 01";
    public string ObjectiveText { get; private set; }
    public string CountText { get; private set; }
    public bool ClearVisible => ResultVisible && resultTitle.text == "STAGE CLEAR";
    public bool GameOverVisible => ResultVisible && resultTitle.text == "GAME OVER";
    public bool ResultVisible => resultPanel != null && resultPanel.activeSelf;
    public Button RestartButton { get; private set; }
    public Button NextStageButton { get; private set; }
    Text objective, count, goalMarker, resultTitle, restartError;
    GameObject resultPanel;
    Canvas canvas;
    RectTransform objectivePanel;
    readonly System.Collections.Generic.HashSet<EnemyHealth> registered = new System.Collections.Generic.HashSet<EnemyHealth>();
    Font font;
    Text hpText, ammoText;
    Image hpFill;
    float lastHP = -1, lastMax = -1;
    int lastAmmo = -1, lastCapacity = -1, lastRemaining = -1, lastTotal = -1;
    bool lastReload;
    Text Corner(Transform parent, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        var text = MakeText(parent, "", 28, offset, size);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = text.rectTransform.pivot = anchor;
        text.alignment = anchor.x > .5f ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        return text;
    }
    void RefreshVitals()
    {
        var player = manager != null ? manager.player : null;
        var weapon = player != null ? player.GetComponent<PlayerWeapon>() : null;
        if (player != null)
        {
            player.showHud = false;
            var max = Mathf.Max(0, player.maxHealth);
            var hp = Mathf.Clamp(player.CurrentHealth, 0, max);
            if (hp != lastHP || max != lastMax) {
                hpText.text = $"HP  {hp:0} / {max:0}";
                hpFill.rectTransform.anchorMax = new Vector2(max > 0 ? hp / max : 0, 1);
                lastHP = hp; lastMax = max;
            }
        } else hpText.text = "HP  —";
        if (weapon != null && weapon.stats != null)
        {
            weapon.showHud = false;
            if (weapon.Ammo != lastAmmo || weapon.stats.magazineSize != lastCapacity || weapon.IsReloading != lastReload) {
                ammoText.text = $"{weapon.Ammo:00} / {weapon.stats.magazineSize:00}" + (weapon.IsReloading ? "\nRELOADING" : "");
                lastAmmo = weapon.Ammo; lastCapacity = weapon.stats.magazineSize; lastReload = weapon.IsReloading;
            }
        } else ammoText.text = "AMMO  —";
    }
    void Awake()
    {
        // Use installed Korean fonts without adding/distributing a system font asset.
        font = Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Apple SD Gothic Neo", "Noto Sans CJK KR", "Arial" }, 24);
        var root = new GameObject("Stage HUD (runtime)",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        root.transform.SetParent(transform,false);
        canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 30;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
        var panel = new GameObject("Stage objective panel",typeof(RectTransform),typeof(Image));
        panel.transform.SetParent(root.transform,false);
        var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
        objectivePanel = rect;
        rect.anchoredPosition = new Vector2(24,-24); rect.sizeDelta = new Vector2(490,150);
        var image = panel.GetComponent<Image>(); image.color = new Color(.025f,.04f,.055f,.86f); image.raycastTarget = false;
        MakeText(panel.transform,stageTitle,22,new Vector2(16,-12),new Vector2(460,30));
        objective = MakeText(panel.transform,"",22,new Vector2(16,-48),new Vector2(460,64));
        count = Corner(root.transform, new Vector2(1,1), new Vector2(-24,-24), new Vector2(320,48));
        hpText = Corner(root.transform, Vector2.zero, new Vector2(24,48), new Vector2(350,48));
        ammoText = Corner(root.transform, new Vector2(1,0), new Vector2(-24,24), new Vector2(350,90));
        var bar = new GameObject("HP bar", typeof(RectTransform), typeof(Image));
        bar.transform.SetParent(root.transform,false);
        var br = bar.GetComponent<RectTransform>(); br.anchorMin = br.anchorMax = br.pivot = Vector2.zero;
        br.anchoredPosition = new Vector2(24,24); br.sizeDelta = new Vector2(300,14);
        bar.GetComponent<Image>().color = new Color(.05f,.08f,.09f,.85f); bar.GetComponent<Image>().raycastTarget = false;
        var fill = new GameObject("HP fill",typeof(RectTransform),typeof(Image)); fill.transform.SetParent(bar.transform,false);
        hpFill = fill.GetComponent<Image>(); hpFill.color = new Color(.2f,.85f,.4f); hpFill.raycastTarget = false;
        hpFill.rectTransform.anchorMin = Vector2.zero; hpFill.rectTransform.anchorMax = Vector2.one;
        hpFill.rectTransform.offsetMin = hpFill.rectTransform.offsetMax = Vector2.zero;
        goalMarker = MakeText(root.transform,"",22,Vector2.zero,new Vector2(380,82));
        goalMarker.alignment = TextAnchor.MiddleCenter;
        goalMarker.rectTransform.pivot = new Vector2(.5f,.5f);
        goalMarker.color = new Color(.3f,1,.65f);
        goalMarker.gameObject.SetActive(false);
        CreateResultPanel(root.transform);
        // The input module owns its UI actions, independent of disabled player actions.
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var events = new GameObject("Stage EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(transform, false);
        }
    }
    void CreateResultPanel(Transform parent)
    {
        resultPanel = new GameObject("Stage result panel", typeof(RectTransform), typeof(Image));
        resultPanel.transform.SetParent(parent, false);
        var rect = resultPanel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        resultPanel.GetComponent<Image>().color = new Color(0, 0, 0, .72f);
        resultTitle = MakeText(resultPanel.transform, "", 64, new Vector2(0, 60), new Vector2(900, 120));
        Center(resultTitle.rectTransform);
        resultTitle.alignment = TextAnchor.MiddleCenter;
        var button = new GameObject("Restart Stage", typeof(RectTransform), typeof(Image), typeof(Button));
        button.transform.SetParent(resultPanel.transform, false);
        var buttonRect = button.GetComponent<RectTransform>(); Center(buttonRect);
        buttonRect.anchoredPosition = new Vector2(0, -100); buttonRect.sizeDelta = new Vector2(300, 76);
        button.GetComponent<Image>().color = new Color(.18f, .3f, .4f);
        RestartButton = button.GetComponent<Button>();
        RestartButton.targetGraphic = button.GetComponent<Image>();
        RestartButton.onClick.AddListener(Restart);
        var label = MakeText(button.transform, "다시 하기", 30, Vector2.zero, new Vector2(300, 76));
        Center(label.rectTransform); label.alignment = TextAnchor.MiddleCenter;
        var next = new GameObject("Next Stage", typeof(RectTransform), typeof(Image), typeof(Button));
        next.transform.SetParent(resultPanel.transform, false);
        var nextRect = next.GetComponent<RectTransform>(); Center(nextRect);
        nextRect.anchoredPosition = new Vector2(165, -100); nextRect.sizeDelta = new Vector2(300, 76);
        next.GetComponent<Image>().color = new Color(.18f, .4f, .3f);
        NextStageButton = next.GetComponent<Button>();
        NextStageButton.targetGraphic = next.GetComponent<Image>();
        NextStageButton.onClick.AddListener(NextStage);
        var nextLabel = MakeText(next.transform, "다음 스테이지", 30, Vector2.zero, new Vector2(300, 76));
        Center(nextLabel.rectTransform); nextLabel.alignment = TextAnchor.MiddleCenter;
        next.SetActive(false);
        restartError = MakeText(resultPanel.transform, "", 22, new Vector2(0, -200), new Vector2(1000, 100));
        Center(restartError.rectTransform); restartError.alignment = TextAnchor.MiddleCenter;
        resultPanel.SetActive(false);
    }
    static void Center(RectTransform rect) => rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
    void Restart() => manager?.RestartStage();
    void NextStage() => manager?.LoadNextStage();
    public void RefreshResult()
    {
        if (manager == null || resultPanel == null) return;
        var visible = !manager.IsPlaying;
        resultPanel.SetActive(visible);
        if (!visible) return;
        if (!manager.IsLoading)
            resultTitle.text = manager.IsCleared ? "STAGE CLEAR" : "GAME OVER";
        var showNext = manager.HasNextStage && (manager.IsCleared || manager.State == StageManager.StageState.LoadingNextStage);
        NextStageButton.gameObject.SetActive(showNext);
        RestartButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(showNext ? -165 : 0, -100);
        RestartButton.interactable = NextStageButton.interactable = !manager.IsLoading;
        restartError.text = manager.RestartError ?? "";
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
        RefreshVitals(); if (manager == null) return;
        ObjectiveText = manager.State == StageManager.StageState.Fighting ? "목표: 모든 적 처치" :
            manager.State == StageManager.StageState.PlayerDead ? "플레이어 사망" :
            manager.IsCleared ? "최종 도착 지점 도달 완료" : "목표: 최종 도착 지점으로 이동";
        var total = 0;
        var unique = registered; unique.Clear();
        foreach (var enemy in manager.enemies) if (enemy != null && unique.Add(enemy)) total++;
        if (lastRemaining != manager.RemainingEnemies || lastTotal != total) {
            CountText = $"남은 적  {manager.RemainingEnemies:00} / {total:00}";
            lastRemaining = manager.RemainingEnemies; lastTotal = total;
        }
        objective.text = ObjectiveText; count.text = CountText;
        RefreshResult();
        var showGoal = manager.IsGoalReady && manager.goal != null && manager.player != null;
        goalMarker.gameObject.SetActive(showGoal);
        if (!showGoal) return;
        var cam = Camera.main;
        if (cam == null) { goalMarker.gameObject.SetActive(false); return; }
        var position = manager.goal.transform.position;
        var point = cam.WorldToViewportPoint(position + Vector3.up * 2);
        if (point.z < 0) { point.x = 1-point.x; point.y = 1-point.y; }
        var rect = goalMarker.rectTransform;
        // Include the label's extents and the actual scaled HUD bounds. Fixed
        // viewport margins alone overlap the top panel on ultrawide displays.
        var area = ((RectTransform)canvas.transform).rect;
        var half = rect.rect.size * .5f;
        const float gap = 12f;
        float minX = Mathf.Max(.12f, (half.x + gap) / area.width);
        float maxX = Mathf.Min(.88f, 1 - (half.x + gap) / area.width);
        float minY = Mathf.Max(.17f, (half.y + gap) / area.height);
        float maxY = Mathf.Min(.79f, 1 - (half.y + gap) / area.height);
        // Reserve horizontal bands occupied by the corner HUDs, including text
        // rectangles, so the marker remains visible even at offscreen corners.
        var corners = new Vector3[4];
        foreach (var top in new[] { objectivePanel, count.rectTransform }) {
            top.GetWorldCorners(corners);
            float bottom = ((RectTransform)canvas.transform).InverseTransformPoint(corners[0]).y - area.yMin;
            maxY = Mathf.Min(maxY, (bottom - half.y - gap) / area.height);
        }
        foreach (var bottom in new[] { hpText.rectTransform, ammoText.rectTransform }) {
            bottom.GetWorldCorners(corners);
            float top = ((RectTransform)canvas.transform).InverseTransformPoint(corners[1]).y - area.yMin;
            minY = Mathf.Max(minY, (top + half.y + gap) / area.height);
        }
        rect.anchorMin = rect.anchorMax = new Vector2(Mathf.Clamp(point.x,minX,maxX),Mathf.Clamp(point.y,minY,maxY));
        rect.anchoredPosition = Vector2.zero;
        goalMarker.text = manager.goal.RequiresExit ? "밖으로 나간 뒤 다시 진입하세요" :
            $"▼ 최종 도착 지점\n{Vector3.Distance(manager.player.transform.position,position):0} m";
    }
    void OnDisable() { if(canvas != null) canvas.enabled = false; }
    void OnEnable() { if(canvas != null) canvas.enabled = true; }
    void OnDestroy()
    {
        if (RestartButton != null) RestartButton.onClick.RemoveListener(Restart);
        if (NextStageButton != null) NextStageButton.onClick.RemoveListener(NextStage);
        if(font != null) Destroy(font);
    }
}
