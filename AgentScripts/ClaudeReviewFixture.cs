using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class ClaudeReviewFixture : MonoBehaviour
{
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    readonly List<string> lines=new List<string>();
    StageManager stage; StageHUD hud;
    public static string Run(){new GameObject("Claude focused verification").AddComponent<ClaudeReviewFixture>();return "started";}
    void Check(string name,bool pass,string detail=""){lines.Add((pass?"PASS ":"FAIL ")+name+" "+detail);File.WriteAllLines("Logs/ClaudeFocusedVerification.txt",lines);}
    void Bind(){stage=FindAnyObjectByType<StageManager>();hud=stage.GetComponent<StageHUD>();}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        SceneManager.LoadScene(0,LoadSceneMode.Single);
        yield return null;yield return null;Bind();
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        var e=stage.enemies[0].GetComponent<EnemyAI>();Prepare(e);
        stage.player.TakeDamage(stage.player.CurrentHealth-e.Stats.attackDamage,Vector3.zero,Vector3.zero);
        Shoot(e);
        Check("C2 lethal enemy Shoot / GAME OVER / tracer immediately off",stage.player.IsDead&&hud.GameOverVisible&&!e.enabled&&!e.tracer.enabled);
        yield return new WaitForSecondsRealtime(2.1f);
        Check("C2 no tracer after two seconds",stage.enemies.All(h=>!h.GetComponent<EnemyAI>().tracer.enabled));
        hud.RestartButton.onClick.Invoke();yield return new WaitForSecondsRealtime(.6f);Bind();
        Check("C2 restart restored alive player and enabled enemies",!stage.player.IsDead&&stage.enemies.All(h=>h.GetComponent<EnemyAI>().enabled));
        foreach(var h in stage.enemies)h.GetComponent<EnemyAI>().enabled=false;
        e=stage.enemies[0].GetComponent<EnemyAI>();Prepare(e);var hp=stage.player.CurrentHealth;Shoot(e);
        Check("C2 restart shot damage and visible tracer",e.TotalShots==1&&Mathf.Abs(hp-stage.player.CurrentHealth-e.Stats.attackDamage)<.01f&&e.tracer.enabled);
        yield return new WaitForSecondsRealtime(.12f);
        Check("C2 restart tracer expires",!e.tracer.enabled);e.enabled=false;
        foreach(var h in stage.enemies)h.TakeDamage(10000,h.transform.position,Vector3.forward);
        yield return null;yield return null;
        var asm=typeof(Editor).Assembly;
        var gvType=asm.GetType("UnityEditor.GameView");var gv=EditorWindow.GetWindow(gvType);
        var indexProp=gvType.GetProperty("selectedSizeIndex",Flags);int original=(int)indexProp.GetValue(gv);
        var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var instance=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        var group=sizesType.GetProperty("currentGroup",Flags).GetValue(instance);var gt=group.GetType();
        var sizeType=asm.GetType("UnityEditor.GameViewSize");var kind=asm.GetType("UnityEditor.GameViewSizeType");
        var marker=(Text)typeof(StageHUD).GetField("goalMarker",Flags).GetValue(hud);
        var canvas=marker.canvas;
        foreach(var size in new[]{new Vector2Int(640,480),new Vector2Int(1920,1080),new Vector2Int(2520,1080),new Vector2Int(1440,1080)}) {
            int index=(int)gt.GetMethod("GetTotalCount").Invoke(group,null);
            var entry=Activator.CreateInstance(sizeType,new object[]{Enum.Parse(kind,"FixedResolution"),size.x,size.y,"Claude temporary"});
            gt.GetMethod("AddCustomSize").Invoke(group,new[]{entry});indexProp.SetValue(gv,index);gv.Repaint();
            yield return new WaitForSecondsRealtime(.3f);
            bool actual=Screen.width==size.x&&Screen.height==size.y;
            Check("C3 actual resolution "+size,actual,$"Screen={Screen.width}x{Screen.height}");
            foreach(var p in new[]{new Vector3(-.5f,1.5f,25),new Vector3(1.5f,1.5f,25),new Vector3(-.5f,-.5f,25),new Vector3(1.5f,-.5f,25)}) {
                stage.goal.transform.position=Camera.main.ViewportToWorldPoint(p)-Vector3.up*2;
                yield return null;yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();
                var r=Bounds(marker.rectTransform);var screen=new Rect(0,0,Screen.width,Screen.height);
                var rects=new List<RectTransform>{(RectTransform)typeof(StageHUD).GetField("objectivePanel",Flags).GetValue(hud)};
                foreach(var name in new[]{"count","hpText","ammoText"})rects.Add(((Text)typeof(StageHUD).GetField(name,Flags).GetValue(hud)).rectTransform);
                bool inside=r.xMin>=0&&r.yMin>=0&&r.xMax<=Screen.width&&r.yMax<=Screen.height;
                bool overlap=rects.Any(t=>r.Overlaps(Bounds(t)));
                Check("C3 "+size+" offscreen "+p,actual&&marker.gameObject.activeInHierarchy&&inside&&!overlap,$"label={r} overlap={overlap}");
                if(p.y>1)ScreenCapture.CaptureScreenshot($"Screenshots/ClaudeHUD_{size.x}x{size.y}_{(p.x<0?"Left":"Right")}.png");
                yield return null;
            }
            indexProp.SetValue(gv,original);gt.GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});
        }
        Debug.Log(string.Join("\n",lines));Destroy(gameObject);
    }
    static Rect Bounds(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);return Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y);}
    void Prepare(EnemyAI e){e.GetComponent<UnityEngine.AI.NavMeshAgent>().Warp(stage.player.transform.position+Vector3.forward*4);e.transform.LookAt(new Vector3(stage.player.transform.position.x,e.transform.position.y,stage.player.transform.position.z));e.enabled=true;typeof(EnemyAI).GetProperty("Target").SetValue(e,stage.player);Physics.SyncTransforms();}
    static void Shoot(EnemyAI e)=>typeof(EnemyAI).GetMethod("Shoot",Flags).Invoke(e,null);
}
