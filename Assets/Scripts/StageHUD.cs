using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using TMPro;

[DefaultExecutionOrder(300), DisallowMultipleComponent]
public sealed class StageHUD : MonoBehaviour
{
    public StageManager manager;
    public string stageTitle = "STAGE 01";
    public TMP_FontAsset hudFont;
    public string ObjectiveText { get; private set; }
    public string CountText { get; private set; }
    public bool ClearVisible => ResultVisible && resultTitle.text == "STAGE CLEAR";
    public bool GameOverVisible => ResultVisible && resultTitle.text == "GAME OVER";
    public bool ResultVisible => resultPanel != null && resultPanel.activeSelf;
    public Button RestartButton { get; private set; }
    public Button NextStageButton { get; private set; }
    Text goalMarker, resultTitle, restartError;
    TMP_Text objective, count, hpText, ammoText, reloadText;
    GameObject resultPanel;
    GameObject combatPanel;
    Canvas canvas;
    RectTransform objectivePanel;
    Font font;
    Image hpFill;
    void RefreshVitals()
    {
        var player = manager != null ? manager.player : null;
        var weapon = player != null ? player.GetComponent<PlayerWeapon>() : null;
        if (player != null)
        {
            var max = Mathf.Max(0, player.maxHealth);
            var hp = Mathf.Clamp(player.CurrentHealth, 0, max);
            hpText.SetText("HP  {0:0} / {1:0}", hp, max);
            hpFill.rectTransform.anchorMax = new Vector2(max > 0 ? hp / max : 0, 1);
            player.showHud = false; // Only the legacy HP label; no other IMGUI is changed.
        } else hpText.text = "HP  —";
        if (weapon != null && weapon.stats != null)
        {
            ammoText.SetText("{0:0} / {1:0}", weapon.Ammo, weapon.stats.magazineSize);
            reloadText.text = weapon.IsReloading ? "RELOADING" : "AMMO";
            weapon.showHud = false;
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
        CreateCombatHUD(root.transform);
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
    void CreateCombatHUD(Transform parent)
    {
        combatPanel = new GameObject("Combat HUD",typeof(RectTransform));
        var root=combatPanel.GetComponent<RectTransform>(); root.SetParent(parent,false);
        root.anchorMin=Vector2.zero; root.anchorMax=Vector2.one; root.offsetMin=root.offsetMax=Vector2.zero;
        var stage=InfoPanel(root,"Stage",new Vector2(0,1),new Vector2(32,-32),new Vector2(276,76));
        var title=HUDText(stage,"Stage label",stageTitle,30,new Vector2(0,0),new Vector2(244,64));
        title.alignment=TextAlignmentOptions.Center;
        objectivePanel=InfoPanel(root,"Objective",new Vector2(.5f,1),new Vector2(0,-32),new Vector2(640,76));
        objective=HUDText(objectivePanel,"Objective label","",28,Vector2.zero,new Vector2(596,64));
        objective.alignment=TextAlignmentOptions.Center;
        var enemies=InfoPanel(root,"Enemies",Vector2.one,new Vector2(-32,-32),new Vector2(310,76));
        count=HUDText(enemies,"Enemies label","",30,Vector2.zero,new Vector2(274,64));
        count.alignment=TextAlignmentOptions.Center;
        var health=InfoPanel(root,"Health",Vector2.zero,new Vector2(32,32),new Vector2(380,122));
        hpText=HUDText(health,"HP label","",30,new Vector2(0,20),new Vector2(332,48));
        var bar=new GameObject("HP bar",typeof(RectTransform),typeof(Image));
        bar.transform.SetParent(health,false); var br=bar.GetComponent<RectTransform>(); Center(br);
        br.anchoredPosition=new Vector2(0,-26); br.sizeDelta=new Vector2(332,14);
        bar.GetComponent<Image>().color=new Color(.23f,.24f,.27f); bar.GetComponent<Image>().raycastTarget=false;
        var fill = new GameObject("HP fill",typeof(RectTransform),typeof(Image)); fill.transform.SetParent(bar.transform,false);
        hpFill = fill.GetComponent<Image>(); hpFill.color = new Color(.86f,.12f,.17f); hpFill.raycastTarget = false;
        hpFill.rectTransform.anchorMin = Vector2.zero; hpFill.rectTransform.anchorMax = Vector2.one;
        hpFill.rectTransform.offsetMin = hpFill.rectTransform.offsetMax = Vector2.zero;
        var ammo=InfoPanel(root,"Ammunition",new Vector2(1,0),new Vector2(-32,32),new Vector2(310,122));
        ammoText=HUDText(ammo,"Ammo label","",42,new Vector2(0,14),new Vector2(262,58));
        ammoText.alignment=TextAlignmentOptions.MidlineRight;
        reloadText=HUDText(ammo,"Reload label","AMMO",18,new Vector2(0,-32),new Vector2(262,30));
        reloadText.alignment=TextAlignmentOptions.MidlineRight; reloadText.color=new Color(.8f,.8f,.82f);
    }
    RectTransform InfoPanel(Transform parent,string name,Vector2 anchor,Vector2 position,Vector2 size)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>(); rect.anchorMin=rect.anchorMax=rect.pivot=anchor;
        rect.anchoredPosition=position;rect.sizeDelta=size;
        var image=go.GetComponent<Image>();image.color=new Color(.035f,.04f,.05f,.84f);image.raycastTarget=false;
        var accent=new GameObject("Red accent",typeof(RectTransform),typeof(Image));accent.transform.SetParent(rect,false);
        var ar=accent.GetComponent<RectTransform>();ar.anchorMin=new Vector2(0,1);ar.anchorMax=Vector2.one;ar.pivot=new Vector2(.5f,1);
        ar.sizeDelta=new Vector2(0,3);ar.anchoredPosition=Vector2.zero;
        accent.GetComponent<Image>().color=new Color(.86f,.12f,.17f);accent.GetComponent<Image>().raycastTarget=false;
        return rect;
    }
    TMP_Text HUDText(Transform parent,string name,string value,int size,Vector2 position,Vector2 dimensions)
    {
        var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
        var text=go.AddComponent<TextMeshProUGUI>();text.font=hudFont;text.text=value;text.fontSize=size;
        text.color=new Color(.95f,.95f,.96f);text.raycastTarget=false;text.alignment=TextAlignmentOptions.MidlineLeft;
        text.textWrappingMode=TextWrappingModes.NoWrap;
        Center(text.rectTransform);text.rectTransform.anchoredPosition=position;text.rectTransform.sizeDelta=dimensions;
        return text;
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
        combatPanel.SetActive(!visible);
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
        ObjectiveText = manager.IsGoalReady ? "탈출 지점으로 이동하라" : "모든 적을 처치하라";
        CountText = $"ENEMIES {manager.RemainingEnemies:00}";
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
