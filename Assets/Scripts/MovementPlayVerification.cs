#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Explicitly invoked editor-only integration check, never attached to saved assets.
public sealed class MovementPlayVerification : MonoBehaviour
{
    private readonly List<string> results = new List<string>();
    private Keyboard keyboard;
    private Mouse mouse;
    private PlayerMovement player;
    private PlayerStats originalStats, testStats;
    private GameObject ledge;
    private void Check(string name, bool pass, string detail) => results.Add($"{(pass ? "PASS" : "FAIL")} {name}: {detail}");
    private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    private IEnumerator Wait(float seconds) { var t = 0f; while(t < seconds) { yield return null; t += Time.deltaTime; } }
    private IEnumerator Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        if (player == null || player.stats == null || player.cameraRig == null)
        {
            Debug.LogError("MovementPlayVerification needs a PlayerMovement with PlayerStats and AllKillCameraRig.", this);
            yield break;
        }
        // Work on a runtime copy so the PlayerStats asset is never modified, even if the run aborts.
        originalStats = player.stats;
        testStats = Instantiate(originalStats);
        player.stats = testStats;
        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();
        yield return Wait(.2f);
        // Scene reload/focus loss releases the cursor; resume via the real input path.
        if (player.cameraRig.CursorReleased)
        {
            InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
            yield return Wait(.05f);
            InputSystem.QueueStateEvent(mouse,new MouseState());
            yield return Wait(.05f);
        }
        Check("Gameplay input precondition",player.cameraRig.GameplayInputAllowed,$"focused={Application.isFocused}");
        Keys(Key.W);
        var elapsed = 0f;
        while (player.HorizontalSpeed < 3.999f && elapsed < .3f) { yield return null; elapsed += Time.deltaTime; }
        Check("Walk acceleration", Mathf.Abs(elapsed-.1f) <= Time.deltaTime*2+.005f, $"{elapsed:F4}s / {player.HorizontalSpeed:F3}m/s");
        yield return Wait(.15f);
        var before=player.transform.position;
        yield return null;
        var actual=Vector3.ProjectOnPlane(player.transform.position-before,Vector3.up).magnitude/Time.deltaTime;
        Check("Walk actual displacement", Mathf.Abs(actual-4)<.05f, $"{actual:F3}m/s");
        Keys(Key.W,Key.D,Key.LeftShift); yield return Wait(.15f);
        before=player.transform.position; yield return null;
        actual=Vector3.ProjectOnPlane(player.transform.position-before,Vector3.up).magnitude/Time.deltaTime;
        Check("Diagonal sprint", Mathf.Abs(actual-6.5f)<.05f, $"{actual:F3}m/s");
        player.SetAiming(true); yield return Wait(.15f);
        Check("Aim overrides sprint", Mathf.Abs(player.HorizontalSpeed-2.5f)<.001f, $"{player.HorizontalSpeed:F3}m/s");
        player.SetAiming(false); Keys(Key.W); yield return Wait(.15f);
        Check("Aim exit and Shift release", Mathf.Abs(player.HorizontalSpeed-4)<.001f, $"{player.HorizontalSpeed:F3}m/s");
        player.stats.walkSpeed=3; yield return Wait(.15f);
        Check("Live stats", Mathf.Abs(player.HorizontalSpeed-3)<.001f, $"{player.HorizontalSpeed:F3}m/s");
        player.stats.walkSpeed=4; yield return Wait(.15f);
        Keys(); elapsed=0;
        while(player.HorizontalSpeed>.001f && elapsed<.3f) { yield return null; elapsed+=Time.deltaTime; }
        Check("Deceleration", Mathf.Abs(elapsed-.1f)<=Time.deltaTime*2+.005f, $"{elapsed:F4}s");
        Keys(Key.LeftShift,Key.Space); before=player.transform.position; yield return Wait(.2f);
        Check("Idle Shift and no jump", player.HorizontalSpeed==0 && Mathf.Abs(player.transform.position.y-before.y)<.02f, $"speed={player.HorizontalSpeed}, dy={player.transform.position.y-before.y:F4}");
        Keys(Key.D); var rotation=player.transform.rotation; yield return null;
        var angle=Quaternion.Angle(rotation,player.transform.rotation);
        // With PlayerWeapon present, cursor facing owns rotation even while moving;
        // this check is a cap, while IntegratedAimPlayVerification measures the
        // active weapon-facing rate reaching the configured 720 deg/s.
        Check("Rotation speed cap", angle<=720*Time.deltaTime+.1f, $"{angle:F2}deg, cap={720*Time.deltaTime:F2}deg, dt={Time.deltaTime:F4}s");
        Keys(); yield return Wait(.2f);
        var rig=player.cameraRig;
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right)); yield return null; yield return null;
        Check("Right click shoulder", rig.IsShoulderView && !player.IsAiming, $"shoulder={rig.IsShoulderView}, aim={player.IsAiming}");
        InputSystem.QueueStateEvent(mouse,new MouseState()); yield return null;
        Keys(Key.W); yield return Wait(.15f);
        Check("Shoulder movement", Mathf.Abs(player.HorizontalSpeed-4)<.001f,"speed="+player.HorizontalSpeed);
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right)); yield return null; yield return null;
        InputSystem.QueueStateEvent(mouse,new MouseState());
        Keys(); yield return Wait(.15f);
        var heading=rig.PlanarForward;
        InputSystem.QueueStateEvent(mouse,new MouseState { position=new Vector2(Screen.width*.8f,Screen.height*.6f) });
        Keys(Key.Q); yield return null; yield return null;
        yield return Wait(rig.stats.topRotationTime+.05f);
        Check("Top Q rotates heading", !rig.IsShoulderView && Vector3.Angle(heading,rig.PlanarForward)>1,"angle="+Vector3.Angle(heading,rig.PlanarForward));
        var ray=rig.GetFireRay(new Vector2(Screen.width/2f,Screen.height/2f));
        Check("Fire ray API", ray.direction.sqrMagnitude>.99f,"Top view ray valid");
        // Ledge walk-off: the fall must start from rest (no ground-adhesion speed carried into the air).
        Keys(); var cc=player.GetComponent<CharacterController>();
        ledge=GameObject.CreatePrimitive(PrimitiveType.Cube); ledge.name="Verification_Ledge";
        ledge.transform.position=new Vector3(0,1.5f,-30); ledge.transform.localScale=new Vector3(4,3,4);
        cc.enabled=false; player.transform.position=new Vector3(0,3.05f,-30); cc.enabled=true;
        yield return Wait(.2f);
        Keys(Key.W);
        float firstAirSpeed=0, firstAirDt=0, airTime=0; var airborne=false; var landed=false; elapsed=0;
        while(elapsed<3f)
        {
            yield return null; elapsed+=Time.deltaTime;
            if(!airborne && player.VerticalSpeed<0) { airborne=true; firstAirSpeed=player.VerticalSpeed; firstAirDt=Time.deltaTime; }
            else if(airborne) { if(player.VerticalSpeed==0) { landed=true; break; } airTime+=Time.deltaTime; }
        }
        Keys();
        Check("Ledge fall starts from rest", airborne && firstAirSpeed>=player.stats.gravity*firstAirDt*1.01f-.001f, $"first={firstAirSpeed:F3}m/s, dt={firstAirDt:F4}s");
        var expectedFall=Mathf.Sqrt(2*3f/-player.stats.gravity);
        Check("Ledge fall time", landed && Mathf.Abs(airTime-expectedFall)<.04f+Time.deltaTime*2, $"{airTime:F3}s / expected {expectedFall:F3}s");
        Destroy(ledge); ledge=null;
        yield return null;
        cc.enabled=false; player.transform.position+=Vector3.up*10; cc.enabled=true;
        yield return null; yield return null;
        var vy=player.VerticalSpeed; yield return null;
        var gravity=(player.VerticalSpeed-vy)/Time.deltaTime;
        Check("Airborne gravity",Mathf.Abs(gravity+20)<.05f,$"{gravity:F3}m/s²");
        System.IO.Directory.CreateDirectory("Logs");
        System.IO.File.WriteAllLines("Logs/MovementVerification.txt",results);
        Debug.Log(string.Join("\n",results));
        InputSystem.RemoveDevice(keyboard); keyboard=null;
        InputSystem.RemoveDevice(mouse); mouse=null;
        RestoreStats();
    }
    private void RestoreStats()
    {
        if(player!=null && originalStats!=null) player.stats=originalStats;
        if(testStats!=null) { Destroy(testStats); testStats=null; }
    }
    private void OnDestroy()
    {
        RestoreStats();
        if(ledge!=null) Destroy(ledge);
        if(keyboard!=null) InputSystem.RemoveDevice(keyboard);
        if(mouse!=null) InputSystem.RemoveDevice(mouse);
    }
}
#endif
