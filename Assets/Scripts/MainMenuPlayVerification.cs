#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Explicitly attached to a temporary Play Mode object; never saved into a scene or a build.
public sealed class MainMenuPlayVerification : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    Keyboard keyboard;
    Mouse mouse;
    EditorWindow gameView;
    int previousSize;
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    public bool Finished { get; private set; }
    void Check(string name,bool pass,string detail="")
    {
        results.Add($"{(pass?"PASS":"FAIL")} {name} {detail}");
        System.IO.File.WriteAllLines("Logs/MainMenuVerification.txt",results);
    }
    IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }
    void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
    void MouseStateAt(Vector2 position,bool left=false,bool right=false)
    {
        var state=new MouseState {position=position};
        if(left) state=state.WithButton(MouseButton.Left);
        if(right) state=state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse,state);
    }
    IEnumerator Click(Button button)
    {
        // Raycast in screen pixels, then dispatch the same pointer handlers as the input module.
        // This avoids Editor GameView mouse remapping after switching fixed resolutions.
        var point=RectTransformUtility.WorldToScreenPoint(null,button.transform.position);
        var data=new PointerEventData(EventSystem.current){position=point,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>(); EventSystem.current.RaycastAll(data,hits);
        var target=hits.Count>0?ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject):null;
        Check("UI raycast "+button.name,target==button.gameObject);
        if(target==null) yield break;
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerEnterHandler);yield return Wait(.1f);
        Check("Hover feedback "+button.name,button.targetGraphic.canvasRenderer.GetColor()!=button.colors.normalColor);
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerDownHandler);yield return Wait(.1f);
        Check("Pressed feedback "+button.name,button.targetGraphic.canvasRenderer.GetColor()!=button.colors.normalColor);
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerClickHandler);yield return Wait(.15f);
        if(target!=null) ExecuteEvents.Execute(target,data,ExecuteEvents.pointerExitHandler);
    }
    void Resolution(int width,int height)
    {
        var assembly=typeof(Editor).Assembly;
        var sizesType=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes=singleton.GetProperty("instance",BindingFlags.Static|BindingFlags.Public).GetValue(null);
        var group=sizesType.GetProperty("currentGroup",Flags).GetValue(sizes);
        var groupType=group.GetType();
        var count=(int)groupType.GetMethod("GetTotalCount",Flags).Invoke(group,null);
        int selected=-1;
        for(int i=0;i<count;i++)
        {
            var item=groupType.GetMethod("GetGameViewSize",Flags).Invoke(group,new object[]{i});
            var it=item.GetType();
            if((int)it.GetProperty("width",Flags).GetValue(item)==width && (int)it.GetProperty("height",Flags).GetValue(item)==height) {selected=i;break;}
        }
        if(selected<0)
        {
            var sizeType=assembly.GetType("UnityEditor.GameViewSize");
            var enumType=assembly.GetType("UnityEditor.GameViewSizeType");
            var size=Activator.CreateInstance(sizeType,new object[]{Enum.Parse(enumType,"FixedResolution"),width,height,"AllKill verification"});
            groupType.GetMethod("AddCustomSize",Flags).Invoke(group,new[]{size}); selected=count;
        }
        gameView.GetType().GetProperty("selectedSizeIndex",Flags).SetValue(gameView,selected);
        gameView.Focus(); gameView.Repaint();
    }
    bool LayoutValid(MainMenuController menu)
    {
        Canvas.ForceUpdateCanvases();
        var canvas=menu.GetComponent<Canvas>(); var bounds=canvas.GetComponent<RectTransform>().rect;
        foreach(var graphic in menu.GetComponentsInChildren<Graphic>())
        {
            if(!graphic.gameObject.activeInHierarchy) continue;
            var corners=new Vector3[4]; graphic.rectTransform.GetWorldCorners(corners);
            foreach(var corner in corners)
            {
                var local=canvas.transform.InverseTransformPoint(corner);
                if(local.x<bounds.xMin-1 || local.x>bounds.xMax+1 || local.y<bounds.yMin-1 || local.y>bounds.yMax+1) return false;
            }
            if(graphic is TMP_Text text) {text.ForceMeshUpdate(); if(text.isTextOverflowing) return false;}
        }
        return true;
    }
    IEnumerator Capture(string suffix)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot("Screenshots/MainMenu_"+suffix+".png");
        yield return null;
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        gameView=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        previousSize=(int)gameView.GetType().GetProperty("selectedSizeIndex",Flags).GetValue(gameView);
        gameView.Focus();
        keyboard=InputSystem.AddDevice<Keyboard>(); mouse=InputSystem.AddDevice<Mouse>();
        Time.timeScale=0;
        SceneManager.LoadScene("Assets/Scenes/MainMenu.unity"); yield return null; yield return Wait(.3f);
        var menu=FindAnyObjectByType<MainMenuController>();
        Check("Menu entry from timeScale zero",Time.timeScale==1 && Cursor.visible && Cursor.lockState==CursorLockMode.None);
        Check("Logo, three buttons, TMP",menu.startButton.IsActive() && menu.controlsButton.IsActive() && menu.quitButton.IsActive() && menu.GetComponentsInChildren<TMP_Text>().Any(t=>t.text=="ALL KILL"));
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1600,900),new Vector2Int(1366,768),new Vector2Int(1280,720)})
        {
            Resolution(size.x,size.y); yield return Wait(.3f);
            Check("Main layout "+size,Screen.width==size.x && Screen.height==size.y && LayoutValid(menu),$"actual={Screen.width}x{Screen.height}");
            yield return Capture(size.x+"x"+size.y);
            yield return Click(menu.controlsButton);
            Check("Controls pointer click + layout "+size,menu.controlsPanel.activeSelf && !menu.mainPanel.activeSelf && LayoutValid(menu));
            yield return Capture("Controls_"+size.x+"x"+size.y);
            yield return Click(menu.backButton);
            Check("Back pointer click "+size,menu.mainPanel.activeSelf && !menu.controlsPanel.activeSelf);
        }
        for(int i=0;i<20;i++) {menu.controlsButton.onClick.Invoke();menu.backButton.onClick.Invoke();}
        for(int i=0;i<5;i++) {menu.enabled=false;menu.enabled=true;}
        var calls=typeof(UnityEngine.Events.UnityEventBase).GetField("m_Calls",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(menu.controlsButton.onClick);
        var runtime=calls.GetType().GetField("m_RuntimeCalls",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(calls) as System.Collections.ICollection;
        Check("Repeated panels and enable cycles have one listener",runtime!=null && runtime.Count==1 && menu.mainPanel.activeSelf);
        menu.ShowControls(); Keys(Key.Escape); yield return Wait(.1f); Keys();
        Check("ESC closes controls",!menu.controlsPanel.activeSelf && menu.mainPanel.activeSelf);
        var path=menu.stageScenePath; menu.stageScenePath="Assets/Scenes/MissingVerificationScene.unity";
        menu.startButton.onClick.Invoke();
        Check("Missing scene recovers with readable error",!menu.IsLoading && menu.startButton.interactable && menu.statusLabel.text.Length>0 && LayoutValid(menu));
        menu.stageScenePath=path;
        Time.timeScale=0;
        menu.startButton.onClick.Invoke();
        for(int i=0;i<25;i++) menu.StartGame();
        Check("Repeated start locks all buttons and resets time",menu.IsLoading && !menu.startButton.interactable && !menu.controlsButton.interactable && Time.timeScale==1);
        float deadline=Time.realtimeSinceStartup+15;
        while(SceneManager.GetActiveScene().path!=path && Time.realtimeSinceStartup<deadline) yield return null;
        yield return null; yield return null;
        var manager=FindAnyObjectByType<StageManager>();
        if(manager==null) {Check("Stage01 loaded",false); yield break;}
        var player=manager.player; var movement=player.GetComponent<PlayerMovement>(); var weapon=player.GetComponent<PlayerWeapon>(); var rig=movement.cameraRig;
        Check("Stage01 initial HP / ammo / enemies / HUD",player.CurrentHealth==100 && weapon.Ammo==30 && manager.RemainingEnemies==7 && manager.enemies.Length==7 && FindAnyObjectByType<StageHUD>()!=null,$"HP={player.CurrentHealth}, ammo={weapon.Ammo}, enemies={manager.RemainingEnemies}");
        // Freeze only the test's live enemies so UI automation cannot lose the player to idle time.
        foreach(var enemy in manager.enemies) enemy.GetComponent<EnemyAI>().enabled=false;
        gameView.Focus(); yield return Wait(.1f);
        var center=new Vector2(Screen.width*.5f,Screen.height*.5f);
        if(rig.CursorReleased) {MouseStateAt(center,true);yield return Wait(.08f);MouseStateAt(center);yield return Wait(.08f);}
        Check("Existing gameplay cursor after entry",!Cursor.visible && rig.GameplayInputAllowed,$"focused={Application.isFocused}, released={rig.CursorReleased}");
        var before=player.transform.position; Keys(Key.W); yield return Wait(.35f); Keys();
        Check("W input moves player",Vector3.Distance(before,player.transform.position)>.1f);
        MouseStateAt(center,false,true);yield return Wait(.15f);MouseStateAt(center);yield return Wait(.1f);
        Check("Right click shoulder camera",rig.IsShoulderView && Cursor.lockState==CursorLockMode.Locked);
        var shots=weapon.TotalShots;MouseStateAt(center,true);yield return Wait(.5f);MouseStateAt(center);yield return Wait(.1f);
        Check("Mouse fire consumes ammo",weapon.TotalShots>shots && weapon.Ammo<30,$"shots={weapon.TotalShots}, ammo={weapon.Ammo}");
        Keys(Key.R); yield return Wait(.1f);Keys();yield return Wait(weapon.stats.reloadTime+.3f);
        Check("R reload restores magazine",weapon.Ammo==30 && !weapon.IsReloading);
        MouseStateAt(center,false,true);yield return Wait(.1f);MouseStateAt(center);yield return Wait(.1f);
        MouseStateAt(new Vector2(Screen.width*.8f,Screen.height*.6f));yield return Wait(.1f);
        var yaw=rig.TargetYaw;Keys(Key.Q);yield return Wait(.1f);Keys();yield return Wait(rig.stats.topRotationTime+.2f);
        Check("Q rotates top camera",!rig.IsShoulderView && Mathf.Abs(Mathf.DeltaAngle(yaw,rig.TargetYaw))>1);
        foreach(var enemy in manager.enemies) enemy.TakeDamage(10000,enemy.transform.position,Vector3.forward);
        yield return Wait(.1f);
        Check("Stage01 enemies defeated opens goal (test damage)",manager.IsGoalReady && manager.RemainingEnemies==0);
        var cc=player.GetComponent<CharacterController>(); cc.enabled=false;
        player.transform.position=manager.goal.transform.position+new Vector3(0,-.7f,-8);cc.enabled=true;Physics.SyncTransforms();yield return Wait(.15f);
        cc.enabled=false;player.transform.position=manager.goal.transform.position+new Vector3(0,-.7f,0);cc.enabled=true;Physics.SyncTransforms();yield return Wait(.2f);
        Check("Physical goal entry clears Stage01",manager.IsCleared && FindAnyObjectByType<StageHUD>().ClearVisible);
        var hud=FindAnyObjectByType<StageHUD>();hud.NextStageButton.onClick.Invoke();
        deadline=Time.realtimeSinceStartup+15;
        while(SceneManager.GetActiveScene().path!="Assets/Scenes/Stage02.unity" && Time.realtimeSinceStartup<deadline) yield return null;
        yield return null;yield return null;
        manager=FindAnyObjectByType<StageManager>();
        Check("Stage02 transition and ten enemies",SceneManager.GetActiveScene().path=="Assets/Scenes/Stage02.unity" && manager!=null && manager.RemainingEnemies==10 && manager.enemies.Length==10);
        yield return Capture("Stage02");
        SceneManager.LoadScene("Assets/Scenes/MainMenu.unity");yield return null;yield return Wait(.3f);
        menu=FindAnyObjectByType<MainMenuController>();
        Check("Return to menu restores cursor",Cursor.visible && Cursor.lockState==CursorLockMode.None);
        Check("Suite completed; next action is actual quit button",true);
        Finished=true;
        yield return Click(menu.quitButton);
    }
    void OnDestroy()
    {
        if(keyboard!=null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        if(mouse!=null && mouse.added) InputSystem.RemoveDevice(mouse);
        if(gameView!=null) gameView.GetType().GetProperty("selectedSizeIndex",Flags).SetValue(gameView,previousSize);
    }
}
#endif
