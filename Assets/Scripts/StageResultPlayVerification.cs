#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Explicit Play Mode fixture only. Never attached to a saved scene or included in builds.
public sealed class StageResultPlayVerification : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    StageManager manager;
    StageHUD hud;
    PlayerMovement movement;
    PlayerWeapon weapon;
    AllKillCameraRig rig;
    Mouse mouse;
    Keyboard keyboard;
    Vector3 spawn;
    Quaternion rotation;
    Vector3 loadedPosition;
    Quaternion loadedRotation;
    int loads;
    bool finished;
    public string Phase { get; private set; }
    void Check(string label, bool pass, string detail = "")
    {
        results.Add($"{(pass ? "PASS" : "FAIL")} {Phase}: {label} {detail}");
        System.IO.File.WriteAllLines("Logs/StageResultVerification.txt", results);
    }
    IEnumerator Wait(float seconds) { var end = Time.realtimeSinceStartup + seconds; while (Time.realtimeSinceStartup < end) yield return null; }
    void Bind()
    {
        manager = FindAnyObjectByType<StageManager>(); hud = FindAnyObjectByType<StageHUD>();
        movement = manager.player.GetComponent<PlayerMovement>(); weapon = manager.player.GetComponent<PlayerWeapon>(); rig = movement.cameraRig;
    }
    void Loaded(Scene scene, LoadSceneMode mode)
    {
        loads++; Bind();
        loadedPosition = manager.player.transform.position; loadedRotation = manager.player.transform.rotation;
        if (loads == 1) { spawn = manager.player.transform.position; rotation = manager.player.transform.rotation; }
    }
    void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    void Pointer(Vector2 position, bool left = false, bool right = false)
    {
        var state = new MouseState { position = position };
        if (left) state = state.WithButton(MouseButton.Left);
        if (right) state = state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse, state);
    }
    Vector2 Center => new Vector2(Screen.width * .5f, Screen.height * .5f);
    void Move(Vector3 position)
    {
        var cc = manager.player.GetComponent<CharacterController>(); cc.enabled = false;
        manager.player.transform.position = position; cc.enabled = true; Physics.SyncTransforms();
    }
    void Kill(EnemyHealth enemy) => enemy.TakeDamage(10000, enemy.transform.position, Vector3.forward);
    IEnumerator Result(bool clear)
    {
        yield return Wait(.15f);
        Check("Exclusive result panel", clear ? hud.ClearVisible && !hud.GameOverVisible : hud.GameOverVisible && !hud.ClearVisible);
        Check("Cursor, reticle, controls and button", Cursor.lockState == CursorLockMode.None && Cursor.visible &&
            !FindAnyObjectByType<AimReticleUI>().IsVisible && !movement.enabled && !weapon.enabled &&
            !rig.GameplayInputAllowed && hud.RestartButton.IsInteractable());
        var position = manager.player.transform.position; var yaw = rig.CurrentYaw; var view = rig.IsShoulderView;
        var shots = manager.enemies.Sum(e => e.GetComponent<EnemyAI>().TotalShots);
        Keys(Key.W, Key.R, Key.Q); Pointer(Center, true, true); yield return Wait(.3f);
        Check("W/fire/R/right mouse/Q blocked", position == manager.player.transform.position && yaw == rig.CurrentYaw &&
            view == rig.IsShoulderView && !weapon.IsReloading && !weapon.IsFiring);
        Check("Enemy attacks stopped", shots == manager.enemies.Sum(e => e.GetComponent<EnemyAI>().TotalShots) && manager.enemies.All(e => !e.GetComponent<EnemyAI>().enabled));
        Keys(); Pointer(Center); yield return Wait(.1f);
        ScreenCapture.CaptureScreenshot("Screenshots/Result_" + Phase + ".png");
    }
    IEnumerator ClickRestart(bool paused = false)
    {
        var old = manager; var oldPlayer = manager.player; var oldEnemies = manager.enemies.ToArray(); var beforeLoads = loads;
        bool clickObserved = false, duplicateBlocked = false;
        var button = hud.RestartButton;
        button.onClick.AddListener(() =>
        {
            clickObserved = true;
            duplicateBlocked = old.State == StageManager.StageState.Restarting && !button.interactable;
            old.RestartStage(); old.RestartStage();
        });
        var rect = (RectTransform)hud.RestartButton.transform;
        var point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var raycasts = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, raycasts);
        Check("UI raycast hits restart button", raycasts.Count > 0 && raycasts[0].gameObject == hud.RestartButton.gameObject);
        if (paused) Time.timeScale = 0;
        Pointer(point); yield return Wait(.1f);
        Pointer(point, true); yield return Wait(.1f);
        Pointer(point); // Release sends the actual InputSystemUIInputModule pointer click.
        var timeout = Time.realtimeSinceStartup + 8;
        while (loads == beforeLoads && Time.realtimeSinceStartup < timeout) yield return null;
        Check("Button click actually reloaded scene once", loads == beforeLoads + 1 && old == null);
        Check("Click immediately disables button and rejects duplicate requests", clickObserved && duplicateBlocked);
        if (loads == beforeLoads) yield break;
        // Repeated API requests after the click may not reload the new Playing scene.
        manager.RestartStage(); manager.RestartStage();
        yield return Wait(.4f);
        Check("No stale scene references", oldPlayer == null && oldEnemies.All(e => e == null) && PlayerHealth.Active == manager.player);
        Check("No duplicate reload or runtime objects", loads == beforeLoads + 1 &&
            FindObjectsByType<StageManager>().Length == 1 &&
            FindObjectsByType<EventSystem>().Length == 1 &&
            FindObjectsByType<EnemyHealth>().Length == 7 &&
            FindObjectsByType<StageHUD>().Length == 1);
        // Check at sceneLoaded, before gravity and the existing pointer-facing weapon update.
        Check("Spawn position and rotation reset", Vector3.Distance(loadedPosition, spawn) < .001f && Quaternion.Angle(rotation, loadedRotation) < .1f,
            $"loaded={loadedPosition}/{loadedRotation.eulerAngles}, original={spawn}/{rotation.eulerAngles}");
        Check("HP/ammo/reload/shot reset", manager.player.CurrentHealth == manager.player.maxHealth && weapon.Ammo == weapon.stats.magazineSize && !weapon.IsReloading && !weapon.IsFiring && weapon.TotalShots == 0);
        Check("Stage/goal/HUD/time reset", manager.State == StageManager.StageState.Fighting && manager.RemainingEnemies == 7 &&
            !manager.goal.Ready && !manager.goal.RequiresExit && !hud.ResultVisible && hud.CountText == "남은 적  07 / 07" &&
            hud.ObjectiveText == "목표: 모든 적 처치" && Time.timeScale == 1);
        Check("Enemy health/colliders/navigation/memory/vision reset", manager.enemies.All(e => !e.IsDead && e.CurrentHealth == e.stats.maxHealth &&
            e.GetComponentsInChildren<Collider>().All(c => c.enabled) && e.GetComponent<NavMeshAgent>().isOnNavMesh &&
            e.GetComponent<EnemyAI>().enabled && e.GetComponent<EnemyAI>().Target == null && !e.GetComponent<EnemyAI>().IsDamageAlerted &&
            e.GetComponent<EnemyVisionDisplay>().IsVisible));
        yield return Wait(.5f);
        Check("Seven enemies resumed patrol paths", manager.enemies.All(e => e.GetComponent<EnemyAI>().State == EnemyAI.AIState.Patrol && e.GetComponent<EnemyAI>().PatrolPathSelections > 0));
        Check("Initial camera and reticle reset", !rig.IsShoulderView && Mathf.Abs(Mathf.DeltaAngle(rig.CurrentYaw, rig.stats.initialYaw)) < .1f &&
            Mathf.Abs(Mathf.DeltaAngle(rig.TargetYaw, rig.stats.initialYaw)) < .1f && movement.enabled && weapon.enabled &&
            rig.GameplayInputAllowed && !Cursor.visible && Cursor.lockState == CursorLockMode.None && FindAnyObjectByType<AimReticleUI>().IsVisible,
            $"focused={Application.isFocused}, input={rig.GameplayInputAllowed}");
    }
    IEnumerator Combat()
    {
        Pointer(Center); Keys(Key.W); yield return Wait(.3f);
        Check("Movement restored at 4m/s", Mathf.Abs(movement.HorizontalSpeed - 4) < .01f);
        Keys(); Pointer(Center, false, true); yield return Wait(.1f); Pointer(Center); yield return Wait(.1f);
        Check("Shoulder input and cursor restored", rig.IsShoulderView && Cursor.lockState == CursorLockMode.Locked && !Cursor.visible);
        Pointer(Center, true); yield return Wait(.7f); Pointer(Center); yield return Wait(.1f);
        Check("Shooting restored", weapon.TotalShots > 0 && weapon.Ammo < weapon.stats.magazineSize);
        Keys(Key.R); yield return null; Keys(); yield return Wait(.1f);
        Check("Reload starts before result", weapon.IsReloading);
    }
    IEnumerator Clear()
    {
        foreach (var enemy in manager.enemies) Kill(enemy);
        Check("All seven dead only opens goal", manager.RemainingEnemies == 0 && manager.IsGoalReady && !manager.IsCleared);
        Move(manager.goal.transform.position + new Vector3(0, -.7f, -10)); yield return Wait(.1f);
        Move(manager.goal.transform.position + new Vector3(0, -.7f, 0)); yield return Wait(.2f);
        Check("Actual final trigger completes stage", manager.IsCleared);
        manager.player.TakeDamage(10000, Vector3.zero, Vector3.forward);
        manager.player.died.Invoke();
        Check("Clear ignores later death notifications", manager.IsCleared && !manager.player.IsDead);
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject); SceneManager.sceneLoaded += Loaded;
        mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>();
        SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
        while (loads == 0) yield return null;
        yield return Wait(.2f);
        Pointer(Center); yield return Wait(.1f);
        if (rig.CursorReleased) { Pointer(Center, true); yield return Wait(.1f); Pointer(Center); yield return Wait(.1f); }
        for (int cycle = 0; cycle < 2; cycle++)
        {
            Phase = "GameOver" + (cycle + 1);
            yield return Combat();
            var deaths = 0; manager.player.died.AddListener(() => deaths++);
            manager.player.TakeDamage(10000, Vector3.zero, Vector3.forward);
            manager.player.TakeDamage(10000, Vector3.zero, Vector3.forward);
            Check("Lethal damage clamped and notified once", manager.player.CurrentHealth == 0 && deaths == 1);
            manager.player.died.Invoke();
            yield return Result(false); yield return ClickRestart(cycle == 1);
        }
        for (int cycle = 0; cycle < 2; cycle++)
        {
            Phase = "Clear" + (cycle + 1); yield return Clear(); yield return Result(true); yield return ClickRestart();
        }
        Phase = "SameFrameDeath";
        foreach (var enemy in manager.enemies) Kill(enemy);
        manager.RequestGoalEntry(manager.goal, manager.player);
        // This fixture's LateUpdate deals lethal damage after the pending goal request.
        lateDeath = true;
        yield return Wait(.2f);
        Check("Death in LateUpdate wins over pending clear", manager.State == StageManager.StageState.PlayerDead && hud.GameOverVisible && !hud.ClearVisible);
        yield return Result(false);
        var stageScene = SceneManager.GetActiveScene();
        var unregistered = SceneManager.CreateScene("Restart registration verification (temporary)");
        SceneManager.MoveGameObjectToScene(manager.gameObject, unregistered);
        SceneManager.SetActiveScene(unregistered);
        manager.RestartStage();
        Check("Unregistered scene fails safely with retry UI", manager.State == StageManager.StageState.PlayerDead &&
            !string.IsNullOrEmpty(manager.RestartError) && hud.RestartButton.IsInteractable() && hud.GameOverVisible);
        SceneManager.MoveGameObjectToScene(manager.gameObject, stageScene);
        SceneManager.SetActiveScene(stageScene);
        yield return SceneManager.UnloadSceneAsync(unregistered);
        yield return ClickRestart();
        Phase = "HeldFireAcrossReload";
        manager.player.TakeDamage(10000, Vector3.zero, Vector3.forward); yield return Wait(.1f);
        Pointer(Center, true); yield return Wait(.1f);
        var before = loads;
        manager.RestartStage(); manager.RestartStage(); manager.RestartStage();
        yield return Wait(1);
        Check("Triple restart request loads once", loads == before + 1);
        Check("Held fire cannot shoot after reload", weapon.TotalShots == 0 && !rig.GameplayInputAllowed);
        Pointer(Center); yield return Wait(.2f);
        Check("Release re-enables input and reticle", rig.GameplayInputAllowed && FindAnyObjectByType<AimReticleUI>().IsVisible);
        ScreenCapture.CaptureScreenshot("Screenshots/Result_Restarted.png");
        var previousYaw = rig.CurrentYaw;
        Pointer(Center + new Vector2(Screen.width * .25f, Screen.height * .1f));
        yield return Wait(.1f); Keys(Key.Q); yield return Wait(.1f); Keys(); yield return Wait(.4f);
        Check("Top-view Q rotation restored", Mathf.Abs(Mathf.DeltaAngle(previousYaw, rig.CurrentYaw)) > 1);
        Phase = "Done"; Check("Suite completed", true); finished = true; Cleanup();
    }
    bool lateDeath;
    void LateUpdate()
    {
        if (!lateDeath) return;
        lateDeath = false;
        manager.player.TakeDamage(10000, Vector3.zero, Vector3.forward);
    }
    void Cleanup()
    {
        SceneManager.sceneLoaded -= Loaded;
        if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        Time.timeScale = 1;
    }
    void OnDestroy() { if (!finished) Check("Suite interrupted", false); Cleanup(); }
}
#endif
