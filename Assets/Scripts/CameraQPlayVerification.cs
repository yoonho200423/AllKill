#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Add only to a temporary object in Play Mode. Not included in player builds.
public sealed class CameraQPlayVerification : MonoBehaviour
{
    private Keyboard keyboard;
    private Mouse mouse;
    private PlayerMovement player;
    private readonly List<string> results = new List<string>();
    private void Check(string name, bool pass, string detail = "") => results.Add($"{(pass ? "PASS" : "FAIL")} {name}: {detail}");
    private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    private void Pointer(Vector2 position, bool right = false)
    {
        var state = new MouseState { position = position };
        if (right) state = state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse, state);
    }
    private IEnumerator Wait(float seconds)
    {
        var time = 0f;
        while (time < seconds) { yield return null; time += Time.deltaTime; }
    }
    private IEnumerator Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        if (player == null || player.cameraRig == null || player.stats == null)
        {
            Debug.LogError("CameraQPlayVerification needs a PlayerMovement with PlayerStats and AllKillCameraRig.", this);
            yield break;
        }
        var rig = player.cameraRig;
        var cam = rig.GetComponent<Camera>();
        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();
        yield return Wait(.15f);
        if (rig.CursorReleased)
        {
            InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
            yield return Wait(.05f);
            InputSystem.QueueStateEvent(mouse,new MouseState());
            yield return Wait(.05f);
        }
        Check("Gameplay input precondition",rig.GameplayInputAllowed,$"focused={Application.isFocused}");
        var initialYaw = rig.CurrentYaw;
        var offset = cam.transform.position - player.transform.position;
        var pitch = cam.transform.eulerAngles.x;
        var screen = (Vector2)cam.WorldToScreenPoint(player.transform.position + Vector3.right * 5);
        Pointer(screen); Keys(Key.Q);
        yield return Wait(.08f);
        Check("Cursor snapshot target", Mathf.Abs(Mathf.DeltaAngle(rig.TargetYaw, 90)) < .1f, $"target={rig.TargetYaw:F3}");
        Check("Smooth intermediate rotation", Mathf.Abs(Mathf.DeltaAngle(initialYaw,rig.CurrentYaw))>0 && Mathf.Abs(Mathf.DeltaAngle(rig.CurrentYaw,90))>1, $"yaw={rig.CurrentYaw:F3}");
        Pointer(new Vector2(Screen.width*.1f,Screen.height*.3f));
        yield return Wait(rig.stats.topRotationTime+.05f);
        Check("Q hold samples once", Mathf.Abs(Mathf.DeltaAngle(rig.CurrentYaw,90))<.1f, $"yaw={rig.CurrentYaw:F3}");
        var currentOffset=cam.transform.position-player.transform.position;
        Check("Height distance pitch preserved", Mathf.Abs(currentOffset.y-offset.y)<.001f && Mathf.Abs(currentOffset.magnitude-offset.magnitude)<.001f && Mathf.Abs(Mathf.DeltaAngle(cam.transform.eulerAngles.x,pitch))<.01f);
        Keys(); yield return Wait(.05f);
        Check("Release retains yaw", Mathf.Abs(Mathf.DeltaAngle(rig.CurrentYaw,90))<.1f);
        var cc=player.GetComponent<CharacterController>();
        cc.enabled=false; player.transform.position+=Vector3.right; cc.enabled=true;
        yield return Wait(.05f);
        Check("Player centered follow", Vector3.Distance(cam.transform.position,player.transform.position+Quaternion.Euler(0,rig.CurrentYaw,0)*rig.stats.topOffset)<.001f);
        screen=cam.WorldToScreenPoint(player.transform.position+Vector3.back*5);
        Pointer(screen); Keys(Key.Q); yield return Wait(rig.stats.topRotationTime+.05f);
        Check("Second press captures new heading", Mathf.Abs(Mathf.DeltaAngle(rig.CurrentYaw,180))<.1f,$"yaw={rig.CurrentYaw:F3}");
        Keys(); Pointer(screen,true); yield return Wait(.04f);
        Pointer(screen); yield return Wait(.04f);
        var shoulderYaw=rig.CurrentYaw;
        Keys(Key.Q); yield return Wait(.1f);
        Check("Shoulder Q disabled", rig.IsShoulderView && Mathf.Abs(Mathf.DeltaAngle(shoulderYaw,rig.CurrentYaw))<.01f);
        var fireRay=rig.GetFireRay(new Vector2(Screen.width*.5f,Screen.height*.5f));
        Check("Shoulder fire ray",Vector3.Angle(fireRay.direction,cam.transform.forward)<.01f);
        Keys(); Pointer(screen,true); yield return Wait(.04f);
        Pointer(screen); yield return Wait(.04f);
        Check("View toggle retains yaw",!rig.IsShoulderView && Mathf.Abs(Mathf.DeltaAngle(shoulderYaw,rig.CurrentYaw))<.01f);
        Keys(Key.W); yield return Wait(.15f);
        var before=player.transform.position; yield return null;
        var velocity=Vector3.ProjectOnPlane(player.transform.position-before,Vector3.up)/Time.deltaTime;
        Check("Movement follows rotated view",Mathf.Abs(velocity.magnitude-4)<.05f && Vector3.Angle(velocity,rig.PlanarForward)<.1f,$"speed={velocity.magnitude:F3}");
        player.SetAiming(true); Keys(Key.D,Key.LeftShift); yield return Wait(.3f);
        // The integrated weapon owns facing toward its resolved aim point; without
        // a weapon, movement owns facing toward the camera's planar heading.
        var weapon = player.GetComponent<PlayerWeapon>();
        var facing = weapon != null && weapon.isActiveAndEnabled
            ? Vector3.ProjectOnPlane(weapon.AimPoint-player.transform.position,Vector3.up) : rig.PlanarForward;
        var facingError = Vector3.Angle(player.transform.forward,facing);
        Check("Aiming follows current rotation owner",facingError<.2f && Mathf.Abs(player.HorizontalSpeed-2.5f)<.01f,$"error={facingError:F3}, speed={player.HorizontalSpeed:F3}");
        Keys(); player.SetAiming(false);
        fireRay=rig.GetFireRay(new Vector2(Screen.width*.5f,Screen.height*.5f));
        Check("Top fire ray stays centered",Vector3.Angle(fireRay.direction,cam.transform.forward)<.01f);
        Check("PlayerStats unchanged",player.stats.walkSpeed==4 && player.stats.runSpeed==6.5f && player.stats.aimMoveSpeed==2.5f && player.stats.rotationSpeed==720);
        System.IO.Directory.CreateDirectory("Logs");
        System.IO.File.WriteAllLines("Logs/CameraQVerification.txt",results);
        Debug.Log(string.Join("\n",results));
        Cleanup();
    }
    private void Cleanup()
    {
        if(keyboard!=null) { InputSystem.RemoveDevice(keyboard); keyboard=null; }
        if(mouse!=null) { InputSystem.RemoveDevice(mouse); mouse=null; }
        if(player!=null) player.SetAiming(false);
    }
    private void OnDestroy() => Cleanup();
}
#endif
