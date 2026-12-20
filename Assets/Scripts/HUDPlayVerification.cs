#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Explicit Play Mode fixture only. Never attached to a saved scene or included in a player.
public sealed class HUDPlayVerification : MonoBehaviour
{
    readonly List<string> rows=new List<string>();
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    Keyboard keyboard; Mouse mouse; EditorWindow view; int originalSize;
    readonly List<InputDevice> isolatedDevices=new List<InputDevice>();
    StageManager stage; StageHUD hud; PlayerHealth player; PlayerWeapon weapon; PlayerMovement movement;
    public bool Finished {get;private set;}
    void Check(string name,bool pass,string detail="")
    {
        rows.Add($"{(pass?"PASS":"FAIL")} {name} {detail}");
        System.IO.File.WriteAllLines("Logs/HUDVerification.txt",rows);
    }
    IEnumerator Wait(float seconds) {yield return new WaitForSecondsRealtime(seconds);}
    TMP_Text Label(string name)=>hud.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name==name);
    Transform Combat=>hud.transform.Find("Stage HUD (runtime)/Combat HUD");
    Image Fill=>Combat.GetComponentsInChildren<Image>(true).Single(i=>i.name=="HP fill");
    void Bind()
    {
        stage=FindAnyObjectByType<StageManager>();hud=stage.GetComponent<StageHUD>();player=stage.player;
        movement=player.GetComponent<PlayerMovement>();weapon=player.GetComponent<PlayerWeapon>();
    }
    void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
    void Mouse(bool left=false,bool right=false,Vector2? position=null)
    {
        var state=new MouseState{position=position??new Vector2(Screen.width*.75f,Screen.height*.6f)};
        if(left)state=state.WithButton(MouseButton.Left);if(right)state=state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse,state);
    }
    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot("Screenshots/HUD_"+name+".png");yield return null;
    }
    void Resolution(int w,int h)
    {
        var a=typeof(Editor).Assembly;var t=a.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(t).GetProperty("instance",BindingFlags.Static|BindingFlags.Public).GetValue(null);
        var group=t.GetProperty("currentGroup",Flags).GetValue(sizes);var gt=group.GetType();
        var count=(int)gt.GetMethod("GetTotalCount",Flags).Invoke(group,null);int index=-1;
        for(int i=0;i<count;i++){var s=gt.GetMethod("GetGameViewSize",Flags).Invoke(group,new object[]{i});
            if((int)s.GetType().GetProperty("width",Flags).GetValue(s)==w && (int)s.GetType().GetProperty("height",Flags).GetValue(s)==h){index=i;break;}}
        if(index<0){var s=Activator.CreateInstance(a.GetType("UnityEditor.GameViewSize"),new object[]{Enum.Parse(a.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),w,h,"AllKill HUD verification"});gt.GetMethod("AddCustomSize",Flags).Invoke(group,new[]{s});index=count;}
        view.GetType().GetProperty("selectedSizeIndex",Flags).SetValue(view,index);view.Focus();view.Repaint();
    }
    bool Layout()
    {
        Canvas.ForceUpdateCanvases();var canvas=Combat.GetComponentInParent<Canvas>();var rect=(RectTransform)canvas.transform;
        foreach(var graphic in Combat.GetComponentsInChildren<Graphic>())
        {
            var corners=new Vector3[4];graphic.rectTransform.GetWorldCorners(corners);
            foreach(var c in corners){var p=rect.InverseTransformPoint(c);if(p.x<rect.rect.xMin-1 || p.x>rect.rect.xMax+1 || p.y<rect.rect.yMin-1 || p.y>rect.rect.yMax+1)return false;}
            if(graphic is TMP_Text text){text.ForceMeshUpdate();if(text.isTextOverflowing)return false;}
        }
        var panels=Combat.Cast<Transform>().Select(t=>ScreenRect((RectTransform)t)).ToArray();
        for(int i=0;i<panels.Length;i++)for(int j=i+1;j<panels.Length;j++)if(panels[i].Overlaps(panels[j]))return false;
        var objective=RectTransformUtility.WorldToScreenPoint(null,Label("Objective label").transform.position);
        var center=new Rect(Screen.width/2f-50,Screen.height/2f-50,100,100);
        return Mathf.Abs(objective.x-Screen.width/2f)<1 && panels.All(p=>!p.Overlaps(center));
    }
    Rect ScreenRect(RectTransform rect)
    {
        var c=new Vector3[4];rect.GetWorldCorners(c);var a=RectTransformUtility.WorldToScreenPoint(null,c[0]);var b=RectTransformUtility.WorldToScreenPoint(null,c[2]);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
    }
    void Move(Vector3 p){var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=p;cc.enabled=true;Physics.SyncTransforms();}
    IEnumerator Resume()
    {
        view.Focus();yield return Wait(.1f);
        if(movement.cameraRig.CursorReleased){Mouse(true);yield return Wait(.08f);Mouse();yield return Wait(.08f);}
        Mouse();yield return Wait(.08f);
    }
    IEnumerator Fresh(string path)
    {
        SceneManager.LoadScene(path);yield return null;yield return null;Bind();yield return Wait(.1f);
    }
    bool Initial(int number)=>Label("Stage label").text=="STAGE 0"+number && player.CurrentHealth==100 && weapon.Ammo==30 && stage.RemainingEnemies==(number==1?7:10) && Label("HP label").text=="HP  100 / 100" && Label("Ammo label").text=="30 / 30" && hud.CountText==(number==1?"ENEMIES 07":"ENEMIES 10") && hud.ObjectiveText=="모든 적을 처치하라" && Combat.gameObject.activeSelf;
    IEnumerator Occlusion(int number)
    {
        var occlusion=Camera.main.GetComponent<TopViewOcclusion>();var origin=player.transform.position;
        var structures=(BoxCollider[])typeof(TopViewOcclusion).GetField("structures",Flags).GetValue(occlusion);
        var surfaces=(IEnumerable)typeof(TopViewOcclusion).GetField("surfaces",Flags).GetValue(occlusion);
        bool faded=false;
        foreach(var box in structures.Take(16))
        {
            if(box==null)continue;var b=box.bounds;var direction=movement.cameraRig.PlanarForward;
            Move(new Vector3(b.center.x,origin.y,b.center.z)+direction*(Mathf.Max(b.extents.x,b.extents.z)+1));
            yield return Wait(.25f);
            foreach(var s in surfaces)if((float)s.GetType().GetField("fade").GetValue(s)>.5f)faded=true;
            if(faded)break;
        }
        Check("Stage"+number+" top-view structures fade",faded);
        yield return Resume();Mouse(false,true);yield return Wait(.15f);Mouse();yield return Wait(.1f);
        bool restored=true;foreach(var s in surfaces)if((float)s.GetType().GetField("fade").GetValue(s)>0)restored=false;
        Check("Stage"+number+" shoulder restores structures",movement.cameraRig.IsShoulderView && restored);
        Mouse(false,true);yield return Wait(.15f);Mouse();Move(origin);yield return Wait(.1f);
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Time.timeScale=1;
        view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));
        originalSize=(int)view.GetType().GetProperty("selectedSizeIndex",Flags).GetValue(view);
        foreach(var device in InputSystem.devices.ToArray())
            if(device.enabled && (device is Keyboard || device is Mouse)){isolatedDevices.Add(device);InputSystem.DisableDevice(device);}
        keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
        foreach(int number in new[]{1,2})
        {
            string path=number==1?"Assets/Scenes/SampleScene.unity":"Assets/Scenes/Stage02.unity";
            yield return Fresh(path);Check("Stage"+number+" initial data and TMP HUD",Initial(number));
            var positions=stage.enemies.Select(e=>e.transform.position).ToArray();yield return Wait(.7f);
            Check("Stage"+number+" live AI and NavMesh",stage.enemies.All(e=>e.GetComponent<EnemyAI>().enabled && e.GetComponent<NavMeshAgent>().isOnNavMesh) && stage.enemies.Where((e,i)=>Vector3.Distance(e.transform.position,positions[i])>.01f).Any());
            foreach(var enemy in stage.enemies)enemy.GetComponent<EnemyAI>().enabled=false;
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1600,900),new Vector2Int(1366,768),new Vector2Int(1280,720)})
            {
                Resolution(size.x,size.y);yield return Wait(.2f);yield return Resume();
                Check("Stage"+number+" layout "+size,Screen.width==size.x && Screen.height==size.y && Layout());
                yield return Capture("Stage"+number+"_"+size.x+"x"+size.y);
            }
            Check("Stage"+number+" no legacy labels / one HUD",!player.showHud && !weapon.showHud && Combat.GetComponentsInChildren<UnityEngine.UI.Text>().Length==0 && FindObjectsByType<StageHUD>().Length==1);
            var hp=player.CurrentHealth;player.TakeDamage(25,player.transform.position,Vector3.forward);yield return null;yield return new WaitForEndOfFrame();
            Check("Stage"+number+" HP number and bar follow real damage",player.CurrentHealth==hp-25 && Label("HP label").text==$"HP  {player.CurrentHealth:0} / 100" && Mathf.Abs(Fill.rectTransform.anchorMax.x-player.CurrentHealth/100)<.001f);
            yield return Capture("Stage"+number+"_Damaged");
            yield return Resume();var before=player.transform.position;Keys(Key.W);yield return Wait(.25f);Keys();
            Check("Stage"+number+" movement",Vector3.Distance(before,player.transform.position)>.1f);
            yield return Occlusion(number);
            yield return Resume();Mouse(false,true);yield return Wait(.2f);Mouse();yield return Wait(.1f);
            var aim=FindAnyObjectByType<AimReticleUI>();Check("Stage"+number+" shoulder reticle preserved",movement.cameraRig.IsShoulderView && aim.IsVisible,$"shoulder={movement.cameraRig.IsShoulderView}, visible={aim.IsVisible}, allowed={movement.cameraRig.GameplayInputAllowed}");
            int shots=weapon.TotalShots;Mouse(true);yield return Wait(.6f);Mouse();yield return Wait(.1f);
            Check("Stage"+number+" shots update ammo HUD",weapon.TotalShots>shots && Label("Ammo label").text==$"{weapon.Ammo} / 30");
            Keys(Key.R);yield return Wait(.15f);Keys();
            Check("Stage"+number+" actual reloading status",weapon.IsReloading && Label("Reload label").text=="RELOADING");
            yield return Capture("Stage"+number+"_Reloading");yield return Wait(weapon.stats.reloadTime+.2f);
            Check("Stage"+number+" reload completes HUD",weapon.Ammo==30 && Label("Ammo label").text=="30 / 30" && Label("Reload label").text=="AMMO");
            Mouse(true);float until=Time.realtimeSinceStartup+30/weapon.stats.fireRate+4;
            while(weapon.Ammo>0 && Time.realtimeSinceStartup<until)yield return null;
            Mouse();yield return Wait(.1f);
            Check("Stage"+number+" empty magazine HUD",weapon.Ammo==0 && Label("Ammo label").text=="0 / 30",$"ammo={weapon.Ammo}");
            Mouse(false,true);yield return Wait(.15f);Mouse();yield return Wait(.1f);
            Check("Stage"+number+" top cursor reticle preserved",!movement.cameraRig.IsShoulderView && aim.IsVisible && Vector2.Distance(aim.LastScreenPosition,new Vector2(Screen.width*.75f,Screen.height*.6f))<5);
            var enemy0=stage.enemies.First(e=>!e.IsDead);int remaining=stage.RemainingEnemies;
            enemy0.TakeDamage(10000,enemy0.transform.position,Vector3.forward);yield return Wait(.15f);
            Check("Stage"+number+" corpse stays while counter decreases",enemy0!=null && enemy0.gameObject.activeInHierarchy && enemy0.IsDead && stage.RemainingEnemies==remaining-1 && hud.CountText==$"ENEMIES {stage.RemainingEnemies:00}");
            player.TakeDamage(10000,player.transform.position,Vector3.forward);yield return Wait(.15f);
            Check("Stage"+number+" HP zero prioritizes unchanged Game Over",player.CurrentHealth==0 && hud.GameOverVisible && !Combat.gameObject.activeSelf && Fill.rectTransform.anchorMax.x==0);
            yield return Capture("Stage"+number+"_GameOver");
            hud.RestartButton.onClick.Invoke();yield return Wait(.6f);Bind();
            Check("Stage"+number+" restart resets HP ammo enemies HUD",Initial(number));
            foreach(var e in stage.enemies)e.TakeDamage(10000,e.transform.position,Vector3.forward);yield return Wait(.1f);
            Check("Stage"+number+" all dead updates objective and count",stage.IsGoalReady && hud.ObjectiveText=="탈출 지점으로 이동하라" && hud.CountText=="ENEMIES 00");
            foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1600,900),new Vector2Int(1366,768),new Vector2Int(1280,720)})
            {Resolution(size.x,size.y);yield return Wait(.15f);Check("Stage"+number+" escape objective layout "+size,Layout());}
            yield return Capture("Stage"+number+"_Escape");
            Move(stage.goal.transform.position+new Vector3(0,-.7f,-8));yield return Wait(.1f);Move(stage.goal.transform.position+new Vector3(0,-.7f,0));yield return Wait(.2f);
            Check("Stage"+number+" physical goal preserves Stage Clear",stage.IsCleared && hud.ClearVisible && !Combat.gameObject.activeSelf);
            yield return Capture("Stage"+number+"_Clear");
            if(number==1){hud.NextStageButton.onClick.Invoke();yield return Wait(.7f);Bind();Check("Stage01 to Stage02 HUD initialization",SceneManager.GetActiveScene().path=="Assets/Scenes/Stage02.unity" && Initial(2));}
        }
        SceneManager.LoadScene("Assets/Scenes/MainMenu.unity");yield return Wait(.5f);
        Check("Title has no in-game HUD",FindAnyObjectByType<StageHUD>()==null && FindAnyObjectByType<MainMenuController>()!=null);
        Finished=true;Check("Suite complete",true);EditorApplication.isPlaying=false;
    }
    void OnDestroy()
    {
        if(keyboard!=null && keyboard.added)InputSystem.RemoveDevice(keyboard);
        if(mouse!=null && mouse.added)InputSystem.RemoveDevice(mouse);
        foreach(var device in isolatedDevices)if(device.added)InputSystem.EnableDevice(device);
        if(view!=null)view.GetType().GetProperty("selectedSizeIndex",Flags).SetValue(view,originalSize);
    }
}
#endif
