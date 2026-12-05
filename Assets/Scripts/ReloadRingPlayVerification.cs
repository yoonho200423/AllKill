#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Collections;
using System.Collections.Generic;
public sealed class ReloadRingPlayVerification : MonoBehaviour
{
    Mouse mouse; PlayerWeapon weapon; AimReticleUI aim; ReloadRingUI ring;
    readonly List<string> log=new List<string>();
    void Check(string n,bool pass){log.Add((pass?"PASS ":"FAIL ")+n);System.IO.File.WriteAllLines("Logs/ReloadRingVerification.txt",log);}
    IEnumerator Wait(float t){yield return new WaitForSecondsRealtime(t);}
    void Pointer(bool left=false,bool right=false){var s=new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)};if(left)s=s.WithButton(MouseButton.Left);if(right)s=s.WithButton(MouseButton.Right);InputSystem.QueueStateEvent(mouse,s);}
    IEnumerator Start()
    {
        weapon=FindAnyObjectByType<PlayerWeapon>();aim=FindAnyObjectByType<AimReticleUI>();ring=aim.GetComponent<ReloadRingUI>();mouse=InputSystem.AddDevice<Mouse>();
        yield return Wait(.3f);
        if(aim.cameraRig.CursorReleased){Pointer(true);yield return Wait(.1f);Pointer();yield return Wait(.1f);}
        Check("full magazine no reload",!weapon.BeginReload()&&!ring.IsVisible);
        Pointer(true);yield return Wait(.5f);Pointer();yield return Wait(.1f);
        Check("ammo consumed by actual input",weapon.Ammo<weapon.stats.magazineSize);
        Check("reload starts full",weapon.BeginReload()&&weapon.ReloadRemainingFraction>.99f);
        yield return new WaitForEndOfFrame();
        Check("top ring visible",ring.IsVisible);
        Check("duplicate reload rejected",!weapon.BeginReload());
        yield return Wait(.4f);var first=ring.Fill;
        yield return Wait(.3f);Check("progress decreases",ring.Fill<first&&ring.Fill>0);
        typeof(HitMarkerUI).GetMethod("Confirm",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(aim.GetComponent<HitMarkerUI>(),new object[]{false});
        yield return new WaitForEndOfFrame();
        Check("hit marker coexists",ring.IsVisible&&aim.GetComponent<HitMarkerUI>().IsVisible);
        Check("hit layered above ring",aim.reticle.Find("Hit marker").GetSiblingIndex()>aim.reticle.Find("Reload ring").GetSiblingIndex());
        ScreenCapture.CaptureScreenshot("Screenshots/ReloadRing_Top.png");
        Pointer(false,true);yield return Wait(.05f);Pointer();yield return Wait(.05f);
        Check("shoulder ring centered",aim.cameraRig.IsShoulderView&&ring.IsVisible&&Vector3.Distance(aim.reticle.position,aim.reticle.Find("Reload ring").position)<.001f);
        ScreenCapture.CaptureScreenshot("Screenshots/ReloadRing_Shoulder.png");
        yield return Wait(1.4f);
        Check("completion hidden full ammo",!weapon.IsReloading&&!ring.IsVisible&&weapon.Ammo==weapon.stats.magazineSize);
        Pointer(true);yield return Wait(.3f);Pointer();yield return Wait(.1f);weapon.BeginReload();yield return Wait(.1f);
        weapon.GetComponent<PlayerHealth>().TakeDamage(1000,Vector3.zero,Vector3.forward);yield return new WaitForEndOfFrame();
        Check("death and GameOver hidden",!ring.IsVisible&&!weapon.IsReloading);
        Check("DONE",true);
    }
    void OnDestroy(){if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);}
}
#endif
