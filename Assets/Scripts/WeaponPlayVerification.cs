#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Explicit Play Mode integration test. Never stored on the player/scene or included in builds.
public sealed class WeaponPlayVerification : MonoBehaviour
{
    private Keyboard keyboard;
    private Mouse mouse;
    private PlayerWeapon weapon;
    private WeaponStats original, working;
    private PlayerMovement player;
    private AllKillCameraRig rig;
    private Camera cam;
    private Vector2 pointer;
    private readonly List<string> results = new List<string>();
    private readonly List<double> shotTimes = new List<double>();
    private readonly List<GameObject> temporary = new List<GameObject>();
    private int emptyEvents, reloadStarts, reloadEnds, firingStarts, firingEnds;
    private int previousFrameRate, previousVSync;
    private bool previousLogging;
    private void Check(string name, bool success, string detail = "") => results.Add($"{(success ? "PASS" : "FAIL")} {name}: {detail}");
    private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    private void Mouse(bool left = false, bool right = false)
    {
        var state = new MouseState { position = pointer };
        if(left) state = state.WithButton(MouseButton.Left);
        if(right) state = state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse,state);
    }
    private IEnumerator Wait(float seconds)
    {
        var end = Time.realtimeSinceStartupAsDouble + seconds;
        while(Time.realtimeSinceStartupAsDouble < end) yield return null;
    }
    private GameObject Cube(string name, Vector3 position, Vector3 size, bool health = false)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube); go.name=name;
        go.transform.position=position; go.transform.localScale=size;
        if(health) { var hp=go.AddComponent<TargetHealth>(); hp.debugLogging=false; }
        Physics.SyncTransforms();
        temporary.Add(go); return go;
    }
    private void OnShot(PlayerWeapon.ShotRecord shot) => shotTimes.Add(shot.scheduledTime);
    private void Empty() => emptyEvents++;
    private void ReloadStart() => reloadStarts++;
    private void ReloadEnd() => reloadEnds++;
    private void FiringStart() => firingStarts++;
    private void FiringEnd() => firingEnds++;
    private IEnumerator Start()
    {
        weapon=FindAnyObjectByType<PlayerWeapon>(); player=weapon.GetComponent<PlayerMovement>();
        rig=player.cameraRig; cam=rig.GetComponent<Camera>();
        original=weapon.stats; working=Instantiate(original); weapon.stats=working;
        previousLogging=weapon.debugLogging; weapon.debugLogging=false;
        previousFrameRate=Application.targetFrameRate; previousVSync=QualitySettings.vSyncCount;
        weapon.ShotFired+=OnShot; weapon.ammoDepleted.AddListener(Empty);
        weapon.reloadStarted.AddListener(ReloadStart); weapon.reloadCompleted.AddListener(ReloadEnd);
        weapon.firingStarted.AddListener(FiringStart); weapon.firingStopped.AddListener(FiringEnd);
        keyboard=InputSystem.AddDevice<Keyboard>(); mouse=InputSystem.AddDevice<Mouse>();
        Cube("VerificationFloor",new Vector3(200,-.5f,200),new Vector3(80,1,80));
        var cc=player.GetComponent<CharacterController>(); cc.enabled=false; player.transform.SetPositionAndRotation(new Vector3(200,.05f,200),Quaternion.identity); cc.enabled=true;
        yield return Wait(.15f);
        if(rig.CursorReleased) { Mouse(true); yield return Wait(.03f); Mouse(); yield return Wait(.03f); }
        Check("Gameplay focus ready",rig.GameplayInputAllowed,$"focused={Application.isFocused}");
        var target=Cube("VerificationTarget",new Vector3(204,1,208),new Vector3(2,2,2),true);
        var hp=target.GetComponent<TargetHealth>();
        pointer=cam.WorldToScreenPoint(target.transform.position); Mouse(); yield return Wait(.05f);
        var before=weapon.TotalShots;
        Keys(Key.Enter); yield return Wait(.08f); Keys(); yield return Wait(.03f);
        Check("Enter is not bound to Attack",weapon.TotalShots==before);
        var coneOk=true; var maxAngle=0f;
        for(var i=0;i<2000;i++)
        {
            var sample=PlayerWeapon.ApplySpread(Vector3.forward,working.walkingSpread);
            var angle=Vector3.Angle(Vector3.forward,sample); maxAngle=Mathf.Max(maxAngle,angle);
            coneOk &= float.IsFinite(sample.x) && Mathf.Abs(sample.magnitude-1)<.0001f && angle<=working.walkingSpread+.001f;
        }
        Check("Spread samples stay in solid-angle cone",coneOk,$"max={maxAngle:F3} / {working.walkingSpread:F3}");
        var first=weapon.TotalShots;
        Mouse(true); yield return Wait(.45f); Mouse(); yield return Wait(.05f);
        var shots=weapon.TotalShots-first;
        Check("Top cursor hit and damage",weapon.LastShot.collider==target.GetComponent<Collider>() && Mathf.Approximately(hp.CurrentHealth,100-shots*10),$"shots={shots}, health={hp.CurrentHealth}");
        Check("Hold automatic and ammo",shots==3 && weapon.Ammo==27,$"shots={shots}, ammo={weapon.Ammo}");
        var cadence=shotTimes.Count>=3;
        for(var i=1;i<shotTimes.Count;i++) cadence &= System.Math.Abs(shotTimes[i]-shotTimes[i-1]-.2)<.00001;
        Check("5 per second scheduled cadence",cadence,string.Join(",",shotTimes));
        Check("Own collider excluded",weapon.LastShot.collider!=cc);
        Keys(Key.R); yield return Wait(.05f); Keys();
        Check("R reload start",weapon.IsReloading && reloadStarts==1);
        before=weapon.TotalShots; Mouse(true); yield return Wait(.15f);
        Check("No shooting while reloading",weapon.TotalShots==before);
        Mouse(); yield return Wait(1.9f);
        Check("2 second reload completion",!weapon.IsReloading && weapon.Ammo==30 && reloadEnds==1,$"ammo={weapon.Ammo}");
        var wall=Cube("VerificationCover",Vector3.Lerp(weapon.muzzle.position,target.transform.position,.5f),new Vector3(2,3,.5f));
        var healthBefore=hp.CurrentHealth; Mouse(true); yield return Wait(.05f); Mouse(); yield return Wait(.05f);
        Check("Cover stops first-hit damage",weapon.LastShot.collider==wall.GetComponent<Collider>() && hp.CurrentHealth==healthBefore,weapon.LastShot.collider!=null?weapon.LastShot.collider.name:"miss");
        wall.SetActive(false);
        var embedded=Cube("VerificationBarrelCover",weapon.muzzle.position,Vector3.one*.15f);
        yield return Wait(.2f); embedded.transform.position=weapon.muzzle.position; Physics.SyncTransforms();
        Mouse(true); yield return Wait(.05f); Mouse(); yield return Wait(.05f);
        Check("Embedded muzzle cannot penetrate",weapon.LastShot.collider==embedded.GetComponent<Collider>() && hp.CurrentHealth==healthBefore);
        embedded.SetActive(false);
        var oldMask=working.hitMask; working.hitMask=0;
        var fallback=weapon.ResolveAimPoint();
        Check("No-hit fallback finite",float.IsFinite(fallback.x) && float.IsFinite(fallback.y) && float.IsFinite(fallback.z));
        working.hitMask=oldMask;
        // Exhaust the actual default magazine at its default fire rate.
        before=weapon.TotalShots; var ammoBefore=weapon.Ammo;
        Mouse(true); yield return Wait(ammoBefore/working.fireRate+.25f);
        Check("Magazine exhausts exactly once",weapon.Ammo==0 && weapon.TotalShots-before==ammoBefore && emptyEvents==1,$"fired={weapon.TotalShots-before}, emptyEvents={emptyEvents}");
        before=weapon.TotalShots; yield return Wait(.25f);
        Check("Empty trigger cannot fire",weapon.TotalShots==before);
        Mouse(); Keys(Key.R); yield return Wait(.05f); Keys(); yield return Wait(2.05f);
        working.automatic=false; before=weapon.TotalShots;
        Mouse(true); yield return Wait(.5f);
        Check("Semi automatic one press one shot",weapon.TotalShots-before==1);
        Mouse(); yield return Wait(.25f); Mouse(true); yield return Wait(.05f); Mouse(); yield return Wait(.05f);
        Check("Semi automatic new press",weapon.TotalShots-before==2);
        // Force a non-divisible render cadence, then require multiple scheduled shots per frame.
        working.automatic=true; working.fireRate=40;
        Application.targetFrameRate=15; QualitySettings.vSyncCount=0;
        yield return Wait(.3f); before=weapon.TotalShots; var index=shotTimes.Count;
        Mouse(true); yield return Wait(.35f); Mouse(); yield return Wait(.1f);
        cadence=weapon.TotalShots-before>=10;
        for(var i=index+1;i<shotTimes.Count;i++) cadence &= System.Math.Abs(shotTimes[i]-shotTimes[i-1]-.025)<.00001;
        Check("Low fps catch-up no cadence drift",cadence,$"shots={weapon.TotalShots-before}, scheduled interval=.025s at target 15fps");
        working.fireRate=original.fireRate;
        Application.targetFrameRate=previousFrameRate; QualitySettings.vSyncCount=previousVSync;
        Keys(Key.R); yield return Wait(.05f); Keys(); yield return Wait(2.05f);
        target.SetActive(false);
        Mouse(false,true); yield return Wait(.05f); Mouse(); yield return Wait(.05f);
        var centerRay=cam.ScreenPointToRay(cam.pixelRect.center);
        // The existing shoulder camera pitches down: place the target before the
        // center ray meets the floor, rather than below the ground at 12 metres.
        var shoulderTarget=Cube("VerificationShoulderTarget",centerRay.GetPoint(6),Vector3.one,true);
        // Resolve synchronously so camera collision cannot conceal a bad aim filter.
        var behind = Cube("VerificationCameraSideObstacle", centerRay.GetPoint(.5f), Vector3.one * .2f);
        Physics.SyncTransforms();
        Check("Shoulder ignores camera-side obstacle", shoulderTarget.GetComponent<Collider>().bounds.Contains(weapon.ResolveAimPoint()));
        behind.SetActive(false);
        var ahead = Cube("VerificationForwardObstacle", centerRay.GetPoint(4f), Vector3.one * .4f);
        Physics.SyncTransforms();
        Check("Shoulder keeps forward cover selectable", ahead.GetComponent<Collider>().bounds.Contains(weapon.ResolveAimPoint()));
        ahead.SetActive(false);
        yield return Wait(.05f); before=weapon.TotalShots;
        Mouse(true); yield return Wait(.05f); Mouse(); yield return Wait(.05f);
        Check("Shoulder center hit",rig.IsShoulderView && weapon.TotalShots==before+1 && weapon.LastShot.collider==shoulderTarget.GetComponent<Collider>(),weapon.LastShot.collider!=null?weapon.LastShot.collider.name:"miss");
        Check("Shoulder cursor locked",Cursor.lockState==CursorLockMode.Locked && !Cursor.visible);
        Check("Actual ray starts at muzzle",Vector3.Distance(weapon.LastShot.origin,weapon.muzzle.position)<.01f);
        Mouse(true,true); yield return Wait(.3f); Mouse(); yield return Wait(.05f);
        Check("View switching while held stable",!rig.IsShoulderView && weapon.Ammo>=0 && weapon.Ammo<30);
        shoulderTarget.SetActive(false);
        target.SetActive(true);
        pointer=cam.WorldToScreenPoint(target.transform.position); Mouse(); Keys(Key.Q);
        yield return Wait(rig.stats.topRotationTime+.1f); Keys();
        pointer=cam.WorldToScreenPoint(target.transform.position); Mouse(); yield return Wait(.1f);
        var qYaw=rig.CurrentYaw; before=weapon.TotalShots;
        Mouse(true); yield return Wait(.05f); Mouse(); yield return Wait(.05f);
        Check("Post-Q cursor shot",weapon.TotalShots==before+1 && weapon.LastShot.collider==target.GetComponent<Collider>(),$"yaw={qYaw:F3}");
        before=weapon.TotalShots; Keys(Key.Escape); Mouse(true); yield return Wait(.15f);
        Check("ESC blocks firing",rig.CursorReleased && weapon.TotalShots==before);
        Keys(); Mouse(); yield return Wait(.05f); Mouse(true); yield return Wait(.1f);
        Check("Resume capture click consumed",weapon.TotalShots==before);
        Mouse(); yield return Wait(.05f); Mouse(true); yield return Wait(.05f); Mouse(); yield return Wait(.05f);
        Check("Fresh click after capture fires",weapon.TotalShots==before+1);
        before=weapon.TotalShots; Time.timeScale=0; Mouse(true); yield return Wait(.15f);
        Check("Pause blocks firing",weapon.TotalShots==before && rig.CursorReleased);
        Time.timeScale=1; Mouse(); yield return Wait(.05f);
        if(rig.CursorReleased) { Mouse(true); yield return Wait(.05f); Mouse(); yield return Wait(.05f); }
        var sceneTargets=FindObjectsByType<TargetHealth>(FindObjectsInactive.Exclude);
        var preserved=0;
        foreach(var sceneTarget in sceneTargets)
            if(sceneTarget.name=="TestTarget" && sceneTarget.transform.parent!=null && sceneTarget.transform.parent.name=="Stage01_TestTargets" && Mathf.Approximately(sceneTarget.CurrentHealth,100)) preserved++;
        var expectedTargets = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path == "Assets/Scenes/WeaponTestScene.unity" ? 3 : 0;
        Check("Authored targets match scene policy",preserved==expectedTargets,$"count={preserved}, expected={expectedTargets}");
        pointer=cam.WorldToScreenPoint(target.transform.position); Mouse();
        player.transform.rotation=Quaternion.LookRotation(-Vector3.ProjectOnPlane(target.transform.position-player.transform.position,Vector3.up),Vector3.up);
        before=weapon.TotalShots; Mouse(true); yield return Wait(.08f);
        Check("Rotation gate blocks early shot",weapon.TotalShots==before,$"angle={Vector3.Angle(player.transform.forward,Vector3.ProjectOnPlane(target.transform.position-player.transform.position,Vector3.up)):F1}");
        yield return Wait(.3f);
        Check("Held trigger fires after alignment",weapon.TotalShots>before,$"shots={weapon.TotalShots-before}");
        Mouse(); yield return Wait(.05f);
        Check("Animation lifecycle events",firingStarts>0 && firingStarts==firingEnds && reloadStarts==reloadEnds && emptyEvents==1,$"fire={firingStarts}/{firingEnds}, reload={reloadStarts}/{reloadEnds}");
        Check("PlayerStats preserved",player.stats.walkSpeed==4 && player.stats.runSpeed==6.5f && player.stats.aimMoveSpeed==2.5f && player.stats.accelerationTime==.1f && player.stats.decelerationTime==.1f && player.stats.rotationSpeed==720 && player.stats.gravity==-20 && !player.stats.canJump);
        System.IO.File.WriteAllLines("Logs/WeaponVerification.txt",results);
        Debug.Log(string.Join("\n",results));
        Cleanup();
    }
    private void Cleanup()
    {
        Time.timeScale=1;
        if(weapon!=null)
        {
            weapon.stats=original; weapon.debugLogging=previousLogging;
            weapon.ShotFired-=OnShot; weapon.ammoDepleted.RemoveListener(Empty);
            weapon.reloadStarted.RemoveListener(ReloadStart); weapon.reloadCompleted.RemoveListener(ReloadEnd);
            weapon.firingStarted.RemoveListener(FiringStart); weapon.firingStopped.RemoveListener(FiringEnd);
        }
        if(working!=null) { Destroy(working); working=null; }
        if(keyboard!=null) { InputSystem.RemoveDevice(keyboard); keyboard=null; }
        if(mouse!=null) { InputSystem.RemoveDevice(mouse); mouse=null; }
        Application.targetFrameRate=previousFrameRate; QualitySettings.vSyncCount=previousVSync;
        foreach(var go in temporary) if(go!=null) Destroy(go);
        temporary.Clear();
    }
    private void OnDestroy() => Cleanup();
}
#endif
