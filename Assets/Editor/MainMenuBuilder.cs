using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

public static class MainMenuBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    static TMP_FontAsset font;
    static readonly Color Red = new Color(.86f,.12f,.17f);
    static readonly Color White = new Color(.94f,.94f,.95f);

    [MenuItem("AllKill/Main Menu/Create Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play Mode first.");
        if (Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
            throw new System.InvalidOperationException("Save open scenes before creating the menu.");
        font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/UI/MainMenu/MainMenu SDF.asset");
        if (font == null)
        {
            var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/UI/MainMenu/NanumGothic-Bold.ttf");
            if (source == null) throw new System.InvalidOperationException("Import the bundled Korean font first.");
            font = TMP_FontAsset.CreateFontAsset(source, 64, 6, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic);
            font.name = "MainMenu SDF";
            AssetDatabase.CreateAsset(font, "Assets/UI/MainMenu/MainMenu SDF.asset");
            AssetDatabase.AddObjectToAsset(font.material, font);
            foreach (var atlas in font.atlasTextures) AssetDatabase.AddObjectToAsset(atlas, font);
            var characters = "ALL KILLTACTICAL ACTIONREADY TO ENGAGEOPERATIONSKEYBOARD / MOUSE0123456789WASDSHIFTRQESC" +
                "게임 시작조작 방법종료뒤로이동방향키달리기마우스좌클릭사격우조준숄더뷰전환재장전탑카메라회커서해제불러오는 중...스테이지를올 수 없습니다. 다시 시도해 주세요.";
            if (!font.TryAddCharacters(characters, out var missing)) throw new System.InvalidOperationException("Missing font glyphs: " + missing);
            EditorUtility.SetDirty(font);
        }
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camera = new GameObject("Menu Camera", typeof(Camera)).GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.025f,.028f,.035f);
        camera.cullingMask = 0;
        var root = new GameObject("Main Menu", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.matchWidthOrHeight = .5f;
        var bg = Box(root.transform,"Background",Vector2.zero,new Vector2(1920,1080),new Color(.025f,.028f,.035f));
        bg.anchorMin=Vector2.zero; bg.anchorMax=Vector2.one; bg.sizeDelta=Vector2.zero;
        Box(root.transform,"Left accent",new Vector2(-790,0),new Vector2(3,760),Red);
        Box(root.transform,"Right rule",new Vector2(790,0),new Vector2(1,760),new Color(.2f,.21f,.24f));
        Label(root.transform,"OPERATIONS / 01",18,new Vector2(-620,440),new Vector2(340,35),new Color(.5f,.52f,.57f));
        Label(root.transform,"TACTICAL ACTION",18,new Vector2(620,-440),new Vector2(340,35),new Color(.5f,.52f,.57f));
        var main = Rect(root.transform,"Main Panel",Vector2.zero,new Vector2(1000,850));
        Label(main,"ALL KILL",148,new Vector2(0,242),new Vector2(960,200),White).fontStyle=FontStyles.Bold;
        Box(main,"Logo underline",new Vector2(0,122),new Vector2(92,6),Red);
        Label(main,"READY TO ENGAGE",20,new Vector2(0,77),new Vector2(700,40),new Color(.6f,.61f,.65f));
        var start = Button(main,"게임 시작",-36,true);
        var controls = Button(main,"조작 방법",-138,false);
        var quit = Button(main,"게임 종료",-240,false);
        var status = Label(main,"",22,new Vector2(0,-340),new Vector2(1000,60),new Color(1,.47f,.47f));
        var panel = Box(root.transform,"Controls Panel",Vector2.zero,new Vector2(1040,850),new Color(.055f,.061f,.075f));
        Box(panel,"Panel accent",new Vector2(0,422),new Vector2(1040,6),Red);
        Label(panel,"조작 방법",48,new Vector2(0,325),new Vector2(850,80),White);
        Label(panel,"KEYBOARD / MOUSE",18,new Vector2(0,263),new Vector2(850,32),new Color(.6f,.61f,.65f));
        string[] names={"이동","달리기","사격","조준 · 숄더뷰 전환","재장전","탑뷰 카메라 회전","커서 해제"};
        string[] keys={"WASD / 방향키","SHIFT","마우스 좌클릭","마우스 우클릭","R","Q","ESC"};
        for(int i=0;i<names.Length;i++)
        {
            float y=175-i*58;
            var a=Label(panel,names[i],25,new Vector2(-205,y),new Vector2(410,48),White); a.alignment=TextAlignmentOptions.MidlineLeft;
            var b=Label(panel,keys[i],25,new Vector2(220,y),new Vector2(390,48),new Color(.83f,.65f,.66f)); b.alignment=TextAlignmentOptions.MidlineRight;
            Box(panel,"Row rule "+i,new Vector2(0,y-28),new Vector2(820,1),new Color(.14f,.15f,.18f));
        }
        var back=Button(panel,"뒤로",-310,true);
        Label(panel,"ESC",18,new Vector2(0,-380),new Vector2(600,28),new Color(.6f,.61f,.65f));
        panel.gameObject.SetActive(false);
        var controller=root.AddComponent<MainMenuController>();
        controller.mainPanel=main.gameObject; controller.controlsPanel=panel.gameObject;
        controller.startButton=start; controller.controlsButton=controls; controller.quitButton=quit; controller.backButton=back; controller.statusLabel=status;
        new GameObject("Menu EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        EditorSceneManager.SaveScene(scene,ScenePath);
        var rest=EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath).ToList();
        rest.Insert(0,new EditorBuildSettingsScene(ScenePath,true));
        EditorBuildSettings.scenes=rest.ToArray();
        AssetDatabase.SaveAssets();
    }
    static RectTransform Rect(Transform parent,string name,Vector2 position,Vector2 size)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false); rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=position; rect.sizeDelta=size; return rect;
    }
    static RectTransform Box(Transform parent,string name,Vector2 position,Vector2 size,Color color)
    {
        var rect=Rect(parent,name,position,size); var image=rect.gameObject.AddComponent<Image>();
        image.color=color; image.raycastTarget=false; return rect;
    }
    static TextMeshProUGUI Label(Transform parent,string text,int size,Vector2 position,Vector2 dimensions,Color color)
    {
        var rect=Rect(parent,text.Length>0?text:"Status",position,dimensions);
        var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
        label.font=font; label.text=text; label.fontSize=size; label.color=color;
        label.alignment=TextAlignmentOptions.Center; label.raycastTarget=false;
        label.textWrappingMode=TextWrappingModes.NoWrap; return label;
    }
    static Button Button(Transform parent,string text,float y,bool primary)
    {
        var rect=Box(parent,text+" Button",new Vector2(0,y),new Vector2(560,82),Color.white);
        var button=rect.gameObject.AddComponent<Button>(); var image=rect.GetComponent<Image>(); image.raycastTarget=true;
        button.targetGraphic=image; var colors=button.colors;
        colors.normalColor=primary?Red:new Color(.11f,.12f,.145f);
        colors.highlightedColor=primary?new Color(1,.24f,.29f):new Color(.28f,.14f,.17f);
        colors.selectedColor=colors.highlightedColor; colors.pressedColor=new Color(.48f,.055f,.09f);
        colors.disabledColor=new Color(.12f,.12f,.13f); colors.fadeDuration=.08f; button.colors=colors;
        Label(rect,text,30,Vector2.zero,new Vector2(500,70),White); return button;
    }
}
