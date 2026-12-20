#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
public sealed class PauseFinalVerification : MonoBehaviour
{
    const string Log = "Logs/PauseFinalVerification.txt";
    void Check(string name,bool pass,string detail="") { File.AppendAllText(Log,(pass?"PASS ":"FAIL ")+name+" "+detail+"\n"); }
    IEnumerator Wait(float t=.15f) { yield return new WaitForSecondsRealtime(t); }
    IEnumerator Escape() { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Escape)); yield return null; yield return null; InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); yield return null; }
    IEnumerator Load(string name) { SceneManager.LoadScene(name); yield return null; float end=Time.realtimeSinceStartup+10; while((FindAnyObjectByType<PauseMenu>()==null || FindAnyObjectByType<StageManager>().RemainingEnemies==0)&&Time.realtimeSinceStartup<end)yield return null; yield return Wait(); }
    Button Button(PauseMenu p,string label) => p.GetComponentsInChildren<Button>(true).First(x=>x.name==label);
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject); Application.runInBackground=true; Directory.CreateDirectory("Logs"); File.WriteAllText(Log,"Automated Play Mode; queued InputSystem events and Button.onClick, not physical clicks.\n");
        foreach(var scene in new[]{"SampleScene","Stage02"})
        {
            yield return Load(scene); var m=FindAnyObjectByType<StageManager>(); var p=FindAnyObjectByType<PauseMenu>(); var w=m.player.GetComponent<PlayerWeapon>();
            Check(scene+" initial",m.RemainingEnemies==(scene=="SampleScene"?7:10)&&w.Ammo==30&&m.player.CurrentHealth==100);
            yield return Escape(); Check(scene+" ESC opens",PauseMenu.IsPaused&&Time.timeScale==0&&Cursor.visible&&Cursor.lockState==CursorLockMode.None);
            var position=m.player.transform.position; var hp=m.player.CurrentHealth; var shots=w.TotalShots; var enemies=m.enemies.Select(x=>x.transform.position).ToArray();
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W,Key.LeftShift,Key.R,Key.Q));
            InputSystem.QueueStateEvent(Mouse.current,new MouseState{buttons=3,delta=new Vector2(120,80),position=new Vector2(600,400)}); yield return Wait(.7f);
            Check(scene+" paused inputs and AI",position==m.player.transform.position&&hp==m.player.CurrentHealth&&shots==w.TotalShots&&m.enemies.Select((e,i)=>e.transform.position==enemies[i]).All(x=>x));
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); InputSystem.QueueStateEvent(Mouse.current,new MouseState()); yield return Wait();
            yield return Escape(); Check(scene+" ESC resumes",!PauseMenu.IsPaused&&Time.timeScale==1);
            for(int i=0;i<4;i++)yield return Escape(); Check(scene+" repeated ESC",!PauseMenu.IsPaused);
            p.Pause(); Button(p,"계속하기").onClick.Invoke(); Check(scene+" continue callback",!PauseMenu.IsPaused&&Time.timeScale==1);
            p.Pause(); var sliders=p.GetComponentsInChildren<Slider>(true); sliders[0].value=.4f; sliders[1].value=.7f;
            Check(scene+" slider events",Mathf.Approximately(GameSoundSettings.Master,.4f)&&Mathf.Approximately(GameSoundSettings.Sfx,.7f));
            Button(p,"다시 시작").onClick.Invoke(); yield return Wait(.7f); m=FindAnyObjectByType<StageManager>(); p=FindAnyObjectByType<PauseMenu>();
            Check(scene+" restart",m!=null&&m.RemainingEnemies==(scene=="SampleScene"?7:10)&&m.player.CurrentHealth==100&&m.player.GetComponent<PlayerWeapon>().Ammo==30&&!PauseMenu.IsPaused&&Time.timeScale==1);
            Check(scene+" prefs retained",GameSoundSettings.Master==.4f&&GameSoundSettings.Sfx==.7f);
            p.Pause(); p.enabled=false; Check(scene+" disable restores",!PauseMenu.IsPaused&&Time.timeScale==1&&!AudioListener.pause); p.enabled=true;
            p.Pause(); Button(p,"타이틀로").onClick.Invoke(); yield return Wait(.7f); Check(scene+" title callback",SceneManager.GetActiveScene().name=="MainMenu"&&Time.timeScale==1&&Cursor.visible);
        }
        yield return Load("SampleScene");
        var filterGo=new GameObject("DSP verification"); var source=filterGo.AddComponent<AudioSource>(); GameSoundSettings.Register(source); GameSoundSettings.Register(source);
        Check("filter registration idempotent",filterGo.GetComponents<SfxVolumeFilter>().Length==1&&filterGo.GetComponents<AudioSource>().Length==1);
        var filter=filterGo.GetComponent<SfxVolumeFilter>(); var process=typeof(SfxVolumeFilter).GetMethod("OnAudioFilterRead",BindingFlags.Instance|BindingFlags.NonPublic);
        foreach(float gain in new[]{0f,.5f,1f}) { GameSoundSettings.SetSfx(gain); var data=new[]{-.8f,.4f,0f,1f}; process.Invoke(filter,new object[]{data,2}); Check("DSP exact gain "+gain,data.SequenceEqual(new[]{-.8f*gain,.4f*gain,0f,gain})); }
        Destroy(filterGo);
        var read=typeof(GameSoundSettings).GetMethod("Read",BindingFlags.Static|BindingFlags.NonPublic);
        foreach(float bad in new[]{-1f,2f,float.NaN,float.PositiveInfinity}) { PlayerPrefs.SetFloat("SFXVolume",bad); Check("invalid prefs "+bad,(float)read.Invoke(null,new object[]{"SFXVolume"})==1); }
        GameSoundSettings.SetMaster(.4f); GameSoundSettings.SetSfx(.7f);
        Check("limiter present",FindAnyObjectByType<MasterOutputLimiter>()!=null);
        File.AppendAllText(Log,"COMPLETE\n");
    }
}
#endif
