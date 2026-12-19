using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
public static class VerifyTransitionLayout {
    static Rect Bounds(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);return Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y);}
    public static async Task<string> Main(){
        var rows=new List<string>();var flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
        var asm=typeof(Editor).Assembly;var type=asm.GetType("UnityEditor.GameView");var view=EditorWindow.GetWindow(type);var prop=type.GetProperty("selectedSizeIndex",flags);int original=(int)prop.GetValue(view);
        var sizesType=asm.GetType("UnityEditor.GameViewSizes");var instance=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);var group=sizesType.GetProperty("currentGroup",flags).GetValue(instance);var gt=group.GetType();
        foreach(var scene in new[]{"SampleScene","Stage02"}){
            SceneManager.LoadScene(scene);await Task.Delay(600);var m=UnityEngine.Object.FindAnyObjectByType<StageManager>();
            var weapon=m.player.GetComponent<PlayerWeapon>();int shots=weapon.TotalShots;typeof(PlayerWeapon).GetMethod("Fire",flags).Invoke(weapon,new object[]{Time.timeAsDouble});
            rows.Add((weapon.TotalShots==shots+1&&m.player.GetComponent<PlayerWeaponAudio>().ShotPlays>0&&m.player.GetComponent<WeaponCombatEffects>().MuzzleBursts>0?"PASS ":"FAIL ")+scene+" loaded weapon/audio/effect smoke (Fire API)");
            foreach(var e in m.enemies)e.TakeDamage(1000,e.transform.position,Vector3.forward);m.RequestGoalEntry(m.goal,m.player);await Task.Delay(300);var hud=m.GetComponent<StageHUD>();
            foreach(var size in new[]{new Vector2Int(640,480),new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2520,1080)}){
                int index=(int)gt.GetMethod("GetTotalCount").Invoke(group,null);
                var entry=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),new object[]{Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),size.x,size.y,"Transition verification temporary"});
                gt.GetMethod("AddCustomSize").Invoke(group,new[]{entry});
                try{prop.SetValue(view,index);view.Repaint();await Task.Delay(450);Canvas.ForceUpdateCanvases();
                    var a=Bounds(hud.RestartButton.GetComponent<RectTransform>());var b=Bounds(hud.NextStageButton.GetComponent<RectTransform>());
                    Func<Rect,bool> inside=r=>r.xMin>=0&&r.yMin>=0&&r.xMax<=Screen.width&&r.yMax<=Screen.height;
                    bool next=hud.NextStageButton.gameObject.activeInHierarchy;
                    rows.Add((Screen.width==size.x&&Screen.height==size.y&&inside(a)&&(!next||(inside(b)&&!a.Overlaps(b)))?"PASS ":"FAIL ")+scene+" layout "+size+" next="+next);
                    ScreenCapture.CaptureScreenshot($"Screenshots/Transition_{scene}_{size.x}x{size.y}.png");await Task.Delay(100);
                }finally{prop.SetValue(view,original);gt.GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});view.Repaint();}
            }
        }
        System.IO.File.WriteAllLines("StageTransitionLayoutEvidence.txt",rows);return string.Join("\n",rows);
    }
}
