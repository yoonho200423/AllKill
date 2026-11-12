#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(300)]
public sealed class IntegratedAimPlayVerification : MonoBehaviour
{
    private Keyboard keyboard;
    private Mouse mouse;
    private PlayerMovement player;
    private PlayerWeapon weapon;
    private AllKillCameraRig rig;
    private Camera cam;
    private AimReticleUI hud;
    private WeaponStats original, working;
    private Vector2 pointer;
    private readonly List<string> results = new List<string>();
    private readonly List<GameObject> objects = new List<GameObject>();
    private readonly List<double> shotTimes = new List<double>();
    private bool switchedShot, recording, haveRotation, previousLogging;
    private Quaternion lastRotation;
    private float maxRotationRate;
    private void Check(string name, bool ok, string detail="") => results.Add($"{(ok?"PASS":"FAIL")} {name}: {detail}");
    private void Save() { System.IO.Directory.CreateDirectory("Logs"); System.IO.File.WriteAllLines("Logs/IntegratedAimVerification.txt",results); Debug.Log(string.Join("\n",results)); }
    private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
    private void Pointer(bool left=false, bool right=false, Vector2 delta=default)
    {
        var state=new MouseState {position=pointer,delta=delta};
        if(left) state=state.WithButton(MouseButton.Left);
        if(right) state=state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse,state);
    }
    private IEnumerator Wait(float seconds)
    {
        var end=Time.realtimeSinceStartupAsDouble+seconds;
        while(Time.realtimeSinceStartupAsDouble<end) yield return null;
    }
    private GameObject Cube(string name, Vector3 position, Vector3 size, bool health=false)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name; go.transform.position=position; go.transform.localScale=size;
        if(health) go.AddComponent<TargetHealth>().debugLogging=false;
        objects.Add(go); return go;
    }
    private void Shot(PlayerWeapon.ShotRecord shot) { shotTimes.Add(shot.scheduledTime); switchedShot|=rig.ViewChangedThisFrame; }
    private void LateUpdate()
    {
        if(!recording || player==null || Time.deltaTime<=0) return;
        if(haveRotation) maxRotationRate=Mathf.Max(maxRotationRate,Quaternion.Angle(lastRotation,player.transform.rotation)/Time.deltaTime);
        lastRotation=player.transform.rotation; haveRotation=true;
    }
    private IEnumerator Start()
    {
        player=FindFirstObjectByType<PlayerMovement>(); weapon=player.GetComponent<PlayerWeapon>(); rig=player.cameraRig;
        cam=rig.GetComponent<Camera>(); hud=FindFirstObjectByType<AimReticleUI>();
        // Do not bypass production focus/cursor safeguards to make a test pass.
        if(!Application.isFocused) {results.Add("BLOCKED Unity Game view is not focused; no input tests executed."); Save(); yield break;}
        keyboard=InputSystem.AddDevice<Keyboard>(); mouse=InputSystem.AddDevice<Mouse>();
        original=weapon.stats; working=Instantiate(original); weapon.stats=working;
        previousLogging=weapon.debugLogging; weapon.debugLogging=false; weapon.ShotFired+=Shot;
        Cube("AimTestFloor",new Vector3(200,-.5f,200),new Vector3(80,1,80));
        var cc=player.GetComponent<CharacterController>(); cc.enabled=false; player.transform.SetPositionAndRotation(new Vector3(200,.05f,200),Quaternion.identity); cc.enabled=true;
        yield return Wait(.1f);
        if(rig.CursorReleased) {Pointer(true); yield return Wait(.04f); Pointer(); yield return Wait(.04f);}
        Check("Gameplay input active",rig.GameplayInputAllowed);
        var target=Cube("AimTestTarget",new Vector3(205,1,208),Vector3.one*2,true);
        pointer=cam.WorldToScreenPoint(target.transform.position); Pointer();
        recording=true; yield return Wait(.4f);
        var aim=Vector3.ProjectOnPlane(weapon.AimPoint-player.transform.position,Vector3.up);
        Check("Top idle cursor facing",Vector3.Angle(player.transform.forward,aim)<.1f && weapon.TotalShots==0);
        Check("Top cursor visible and Unity UI hidden",Cursor.visible && Cursor.lockState==CursorLockMode.None && !hud.IsVisible);
        var yaw=rig.CurrentYaw; Pointer(delta:new Vector2(80,35)); yield return Wait(.05f);
        Check("Top mouse does not rotate camera",Mathf.Abs(Mathf.DeltaAngle(yaw,rig.CurrentYaw))<.001f);
        Keys(Key.W); yield return Wait(.2f);
        var pos=player.transform.position; yield return null;
        var speed=Vector3.ProjectOnPlane(player.transform.position-pos,Vector3.up).magnitude/Time.deltaTime;
        Check("Walk while aiming remains 4m/s",Mathf.Abs(speed-4)<.05f,$"{speed:F3}");
        Keys(Key.W,Key.LeftShift); yield return Wait(.2f);
        Check("Sprint remains 6.5m/s",Mathf.Abs(player.HorizontalSpeed-6.5f)<.001f);
        Keys(); yield return Wait(.15f);
        pointer=cam.WorldToScreenPoint(target.transform.position); Pointer(); yield return Wait(.3f);
        var before=weapon.TotalShots; var health=target.GetComponent<TargetHealth>(); var hp=health.CurrentHealth;
        Pointer(true); yield return Wait(.45f); Pointer(); yield return Wait(.05f);
        var count=weapon.TotalShots-before;
        Check("Top hitscan damage",count==3 && weapon.LastShot.collider==target.GetComponent<Collider>() && Mathf.Approximately(health.CurrentHealth,hp-count*working.damage),$"shots={count}, HP={health.CurrentHealth}");
        Check("Ammo and 5 per second",weapon.Ammo==27 && shotTimes.Count==3 && System.Math.Abs(shotTimes[2]-shotTimes[0]-.4)<.00001);
        Keys(Key.R); yield return Wait(.05f); Keys(); Pointer(true); before=weapon.TotalShots; yield return Wait(.15f);
        Check("Reload blocks fire",weapon.IsReloading && weapon.TotalShots==before);
        Pointer(); yield return Wait(1.95f);
        Check("R reload replenishes in 2s",!weapon.IsReloading && weapon.Ammo==30);
        pointer=cam.WorldToScreenPoint(target.transform.position); Pointer(); Keys(Key.Q); yield return Wait(rig.stats.topRotationTime+.1f); Keys();
        pointer=cam.WorldToScreenPoint(target.transform.position); Pointer(); yield return Wait(.3f);
        before=weapon.TotalShots; Pointer(true); yield return Wait(.05f); Pointer(); yield return Wait(.05f);
        Check("Q rotation then cursor hit",weapon.TotalShots==before+1 && weapon.LastShot.collider==target.GetComponent<Collider>());
        var cover=Cube("AimTestCover",Vector3.Lerp(weapon.muzzle.position,target.transform.position,.5f),new Vector3(2,3,.6f));
        cover.layer=8; var oldMask=working.aimMask; working.aimMask &= ~(1<<8);
        hp=health.CurrentHealth; yield return Wait(.25f); Pointer(true); yield return Wait(.05f); Pointer(); yield return Wait(.05f);
        Check("Excluded aim layer still blocks bullets",weapon.LastShot.collider==cover.GetComponent<Collider>() && health.CurrentHealth==hp);
        working.aimMask=oldMask; cover.SetActive(false); target.SetActive(false);
        Pointer(right:true,left:true); yield return Wait(.05f); Pointer(); yield return Wait(.25f);
        Check("One right click enters shoulder",rig.IsShoulderView && Cursor.lockState==CursorLockMode.Locked && !Cursor.visible);
        var center=RectTransformUtility.WorldToScreenPoint(null,hud.reticle.position);
        Check("Unity UI centered and nonblocking",hud.IsVisible && Vector2.Distance(center,cam.pixelRect.center)<.5f && !hud.horizontal.raycastTarget && !hud.vertical.raycastTarget && !hud.GetComponent<CanvasGroup>().blocksRaycasts,$"center={center}");
        yaw=rig.CurrentYaw; var pitch=rig.CurrentPitch;
        Pointer(delta:new Vector2(80,35)); yield return Wait(.05f);
        Check("Shoulder mouse yaw and pitch",Mathf.Abs(Mathf.DeltaAngle(yaw,rig.CurrentYaw)-80*rig.stats.mouseSensitivity)<.1f && Mathf.Abs(rig.CurrentPitch-(pitch-35*rig.stats.mouseSensitivity))<.1f);
        center=RectTransformUtility.WorldToScreenPoint(null,hud.reticle.position);
        Check("Mouse does not move reticle",Vector2.Distance(center,cam.pixelRect.center)<.5f);
        Pointer(delta:new Vector2(0,10000)); yield return Wait(.05f);
        Check("Pitch lower clamp",Mathf.Abs(rig.CurrentPitch-rig.stats.shoulderMinPitch)<.01f);
        Pointer(delta:new Vector2(0,-10000)); yield return Wait(.05f);
        Check("Pitch upper clamp",Mathf.Abs(rig.CurrentPitch-rig.stats.shoulderMaxPitch)<.01f);
        Pointer(delta:new Vector2(0,(rig.CurrentPitch-rig.stats.shoulderPitch)/rig.stats.mouseSensitivity)); yield return Wait(.3f);
        var ray=cam.ScreenPointToRay(cam.pixelRect.center);
        var shoulderTarget=Cube("AimTestShoulderTarget",ray.GetPoint(6),Vector3.one,true);
        yield return Wait(.1f); before=weapon.TotalShots; Pointer(true); yield return Wait(.05f); Pointer(); yield return Wait(.05f);
        Check("Shoulder center muzzle hit and damage",weapon.TotalShots==before+1 && weapon.LastShot.collider==shoulderTarget.GetComponent<Collider>() && shoulderTarget.GetComponent<TargetHealth>().CurrentHealth==90,weapon.LastShot.collider!=null?weapon.LastShot.collider.name:"miss");
        Check("Shot begins at muzzle",Vector3.Distance(weapon.LastShot.origin,weapon.muzzle.position)<.01f);
        Check("Barrel forward matches shot direction",weapon.aimPivot!=null && Vector3.Angle(weapon.LastShot.direction,weapon.muzzle.forward)<.1f);
        var pivot=player.transform.position+Vector3.up*rig.stats.shoulderOffset.y;
        var boom=Quaternion.Euler(rig.CurrentPitch,rig.CurrentYaw,0)*new Vector3(rig.stats.shoulderOffset.x,0,rig.stats.shoulderOffset.z);
        var wall=Cube("AimTestCameraWall",pivot+boom*.55f,Vector3.one*.5f);
        yield return Wait(.1f);
        Check("Camera retracts before wall",Vector3.Distance(cam.transform.position,pivot)<boom.magnitude*.5f && Vector3.Distance(wall.GetComponent<Collider>().ClosestPoint(cam.transform.position),cam.transform.position)>=rig.stats.collisionRadius-.01f);
        wall.SetActive(false); yield return Wait(.1f);
        Check("Camera boom restores",Vector3.Distance(cam.transform.position,pivot+boom)<.01f);
        var rect=cam.rect; cam.rect=new Rect(.2f,0,.8f,1); yield return Wait(.05f);
        center=RectTransformUtility.WorldToScreenPoint(null,hud.reticle.position);
        Check("UI follows viewport layout",Vector2.Distance(center,cam.pixelRect.center)<.5f);
        cam.rect=rect;
        yaw=rig.CurrentYaw; Keys(Key.Q); yield return Wait(.05f); Keys();
        Check("Shoulder Q remains disabled",Mathf.Abs(Mathf.DeltaAngle(yaw,rig.CurrentYaw))<.001f);
        Keys(Key.D,Key.LeftShift); Pointer(true); yield return Wait(.25f);
        Check("Firing strafe speed and facing",Mathf.Abs(player.HorizontalSpeed-2.5f)<.001f && Vector3.Angle(player.transform.forward,rig.PlanarForward)<.1f);
        Pointer(); Keys(); yield return Wait(.15f);
        Pointer(right:true); yield return Wait(.05f); Pointer(); yield return Wait(.05f);
        Check("Return top cursor and UI",!rig.IsShoulderView && Cursor.visible && Cursor.lockState==CursorLockMode.None && !hud.IsVisible);
        Check("No shot on switch frame",!switchedShot);
        recording=false;
        Check("Single rotation owner 720deg/sec",maxRotationRate<=721,$"max={maxRotationRate:F3}");
        Check("PlayerStats unchanged",player.stats.walkSpeed==4 && player.stats.runSpeed==6.5f && player.stats.aimMoveSpeed==2.5f && player.stats.accelerationTime==.1f && player.stats.decelerationTime==.1f && player.stats.rotationSpeed==720 && player.stats.gravity==-20 && !player.stats.canJump);
        Save(); Cleanup();
    }
    private void Cleanup()
    {
        recording=false;
        if(weapon!=null && original!=null) {weapon.stats=original;weapon.debugLogging=previousLogging;weapon.ShotFired-=Shot;}
        if(working!=null) {Destroy(working);working=null;}
        if(keyboard!=null) {InputSystem.RemoveDevice(keyboard);keyboard=null;}
        if(mouse!=null) {InputSystem.RemoveDevice(mouse);mouse=null;}
        foreach(var go in objects) if(go!=null) Destroy(go); objects.Clear();
    }
    private void OnDestroy() => Cleanup();
}
#endif
