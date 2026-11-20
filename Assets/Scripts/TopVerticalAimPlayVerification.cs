#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[DefaultExecutionOrder(400)]
public sealed class TopVerticalAimPlayVerification : MonoBehaviour
{
    private readonly List<string> results = new List<string>();
    private readonly List<GameObject> temporary = new List<GameObject>();
    private Keyboard keyboard;
    private Mouse mouse;
    private PlayerMovement player;
    private PlayerWeapon weapon;
    private AllKillCameraRig rig;
    private Camera cam;
    private WeaponStats originalStats, workingStats;
    private Vector2 pointer;

    private void Check(string name, bool passed, string detail = "") =>
        results.Add($"{(passed ? "PASS" : "FAIL")} {name}: {detail}");

    private IEnumerator Wait(float seconds)
    {
        var end = Time.realtimeSinceStartupAsDouble + seconds;
        while (Time.realtimeSinceStartupAsDouble < end) yield return null;
    }

    private void Pointer(bool fire = false)
    {
        var state = new MouseState { position = pointer };
        if (fire) state = state.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(mouse, state);
    }

    private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

    private GameObject Cube(string name, Vector3 position, Vector3 scale, bool damageable = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetPositionAndRotation(position, Quaternion.identity);
        go.transform.localScale = scale;
        if (damageable) go.AddComponent<TargetHealth>().debugLogging = false;
        temporary.Add(go);
        return go;
    }

    private float ShotPitch()
    {
        var direction = weapon.LastShot.direction;
        return Mathf.Atan2(direction.y, Vector3.ProjectOnPlane(direction, Vector3.up).magnitude) * Mathf.Rad2Deg;
    }

    private Vector3 PointOnCameraRayAtHeight(Vector2 screen, float height)
    {
        var ray = cam.ScreenPointToRay(screen);
        var denominator = Mathf.Abs(ray.direction.y) < .0001f ? -.0001f : ray.direction.y;
        return ray.GetPoint((height - ray.origin.y) / denominator);
    }

    private IEnumerator AimAndFire(GameObject target, string label, bool expectUp)
    {
        Physics.SyncTransforms();
        pointer = cam.WorldToScreenPoint(target.GetComponent<Collider>().bounds.center);
        Pointer();
        yield return Wait(.35f);
        var selectedPitch = weapon.CurrentTopAimPitch;
        var health = target.GetComponent<TargetHealth>();
        var hp = health.CurrentHealth;
        var before = weapon.TotalShots;
        Pointer(true);
        yield return Wait(.06f);
        Pointer();
        yield return Wait(.08f);
        var pitch = ShotPitch();
        var signOk = expectUp ? pitch > .1f : pitch < -.1f;
        Check(label, weapon.TotalShots == before + 1 && weapon.LastShot.collider == target.GetComponent<Collider>() &&
            health.CurrentHealth == hp - workingStats.damage && signOk,
            $"selected={selectedPitch:F2}, shot={pitch:F2}, hit={(weapon.LastShot.collider != null ? weapon.LastShot.collider.name : "miss")}, hp={health.CurrentHealth}");
    }

    private IEnumerator Start()
    {
        player = FindAnyObjectByType<PlayerMovement>();
        weapon = player != null ? player.GetComponent<PlayerWeapon>() : null;
        rig = player != null ? player.cameraRig : null;
        cam = rig != null ? rig.GetComponent<Camera>() : null;
        if (player == null || weapon == null || rig == null || cam == null)
        {
            results.Add("FAIL Test setup: required player, weapon, rig, or camera was not found.");
            Save(); yield break;
        }
        var focusDeadline = Time.realtimeSinceStartupAsDouble + 30;
        while (!Application.isFocused && Time.realtimeSinceStartupAsDouble < focusDeadline) yield return null;
        if (!Application.isFocused)
        {
            results.Add("BLOCKED Unity Game view is not focused; input-driven tests were not executed.");
            Save(); yield break;
        }

        keyboard = InputSystem.AddDevice<Keyboard>();
        mouse = InputSystem.AddDevice<Mouse>();
        originalStats = weapon.stats;
        workingStats = Instantiate(originalStats);
        weapon.stats = workingStats;
        workingStats.stationarySpread = workingStats.walkingSpread = workingStats.runningSpread = workingStats.aimingSpread = 0;

        Cube("VerticalAimFloor", new Vector3(320, -.5f, 320), new Vector3(80, 1, 80));
        var controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.SetPositionAndRotation(new Vector3(320, .05f, 320), Quaternion.identity);
        controller.enabled = true;
        yield return Wait(.15f);
        if (rig.CursorReleased) { pointer = cam.pixelRect.center; Pointer(true); yield return Wait(.04f); Pointer(); yield return Wait(.04f); }

        Check("Configured pitch limits", Mathf.Approximately(weapon.topAimUpLimit, 45f) && Mathf.Approximately(weapon.topAimDownLimit, -30f),
            $"up={weapon.topAimUpLimit:F1}, down={weapon.topAimDownLimit:F1}");
        var top = weapon.TopPitchFromScreen(new Vector2(cam.pixelRect.center.x, cam.pixelRect.yMax), cam);
        var bottom = weapon.TopPitchFromScreen(new Vector2(cam.pixelRect.center.x, cam.pixelRect.yMin), cam);
        Check("Screen pitch clamps", Mathf.Approximately(top, weapon.topAimUpLimit) && Mathf.Approximately(bottom, weapon.topAimDownLimit), $"top={top:F2}, bottom={bottom:F2}");

        pointer = cam.pixelRect.center; Pointer(); yield return Wait(.1f);
        var centerAim = weapon.ResolveAimPoint() - weapon.muzzle.position;
        var centerPitch = Mathf.Atan2(centerAim.y, Vector3.ProjectOnPlane(centerAim, Vector3.up).magnitude) * Mathf.Rad2Deg;
        Check("Horizontal center aim", Mathf.Abs(centerPitch) < .05f && float.IsFinite(centerAim.x), $"pitch={centerPitch:F3}");

        pointer = cam.WorldToScreenPoint(player.transform.position + rig.PlanarForward * .2f); Pointer(); yield return Wait(.1f);
        var nearAim = weapon.ResolveAimPoint() - weapon.muzzle.position;
        var nearPitch = Mathf.Atan2(nearAim.y, Vector3.ProjectOnPlane(nearAim, Vector3.up).magnitude) * Mathf.Rad2Deg;
        Check("Near floor does not dive vertically", float.IsFinite(nearPitch) && nearPitch >= weapon.topAimDownLimit - .01f && nearPitch <= weapon.topAimUpLimit + .01f,
            $"pitch={nearPitch:F2}");

        var highScreen = cam.pixelRect.center + Vector2.right * cam.pixelRect.width * .18f;
        var lowScreen = cam.pixelRect.center - Vector2.right * cam.pixelRect.width * .18f;
        var high = Cube("VerticalAimHighTarget", PointOnCameraRayAtHeight(highScreen, 2.5f), new Vector3(2, 2, 2), true);
        var low = Cube("VerticalAimLowTarget", PointOnCameraRayAtHeight(lowScreen, .35f), new Vector3(2, .6f, 2), true);
        yield return AimAndFire(high, "High target pitch and damage", true);
        yield return AimAndFire(low, "Low target pitch and damage", false);

        pointer = cam.WorldToScreenPoint(high.GetComponent<Collider>().bounds.center); Pointer();
        Keys(Key.Q); yield return Wait(rig.stats.topRotationTime + .12f); Keys();
        pointer = cam.WorldToScreenPoint(high.GetComponent<Collider>().bounds.center); Pointer(); yield return Wait(.35f);
        var qPitch = weapon.CurrentTopAimPitch;
        Check("Q rotation preserves vertical aim", !rig.IsShoulderView && qPitch > .1f && float.IsFinite(weapon.AimPoint.x), $"pitch={qPitch:F2}");

        Check("Spread remains zero", Mathf.Approximately(weapon.CurrentSpread(), 0f), weapon.CurrentSpread().ToString("F3"));
        Save();
        Cleanup();
    }

    private void Save()
    {
        System.IO.Directory.CreateDirectory("Logs");
        System.IO.File.WriteAllLines("Logs/TopVerticalAimVerification.txt", results);
        Debug.Log(string.Join("\n", results));
    }

    private void Cleanup()
    {
        if (weapon != null && originalStats != null) weapon.stats = originalStats;
        if (workingStats != null) Destroy(workingStats);
        if (keyboard != null) InputSystem.RemoveDevice(keyboard);
        if (mouse != null) InputSystem.RemoveDevice(mouse);
        foreach (var go in temporary) if (go != null) Destroy(go);
        temporary.Clear();
    }

    private void OnDestroy() => Cleanup();
}
#endif
