#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Attach only in Play Mode. All fixture mutations are discarded on leaving Play Mode.
public sealed class AIStabilityPlayVerification : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    readonly List<GameObject> fixtures = new List<GameObject>();
    readonly List<EnemyStats> copies = new List<EnemyStats>();
    PlayerHealth player;
    PlayerMovement movement;
    PlayerWeapon weapon;
    AllKillCameraRig rig;
    Mouse mouse;
    Keyboard keyboard;
    GameObject authored;
    bool finished;
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
    void Check(string label, bool pass, string detail = "")
    {
        results.Add($"{(pass ? "PASS" : "FAIL")} {label}: {detail}");
        System.IO.File.WriteAllLines("Logs/AIStabilityVerification.txt", results);
    }
    IEnumerator Wait(float seconds) { var end = Time.time + seconds; while (Time.time < end) yield return null; }
    void Move(Vector3 position)
    {
        var cc = player.GetComponent<CharacterController>(); cc.enabled = false;
        player.transform.position = position; cc.enabled = true; Physics.SyncTransforms();
    }
    EnemyAI Spawn(Vector3 position)
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/BasicRangedEnemy.prefab");
        var go = Instantiate(prefab, position, Quaternion.identity); fixtures.Add(go);
        var ai = go.GetComponent<EnemyAI>(); ai.player = player;
        var stats = Instantiate(ai.Stats); copies.Add(stats); go.GetComponent<EnemyHealth>().stats = stats;
        stats.attackDamage = 0; stats.patrolSpeed = 0;
        return ai;
    }
    void Hit(EnemyAI ai, Vector3 snapshot, float amount = 1) => ai.GetComponent<EnemyHealth>().TakeDamage(
        new DamageInfo(player.transform, amount, ai.transform.position + Vector3.up, Vector3.forward, snapshot));
    void Pointer(Vector2 point, bool down = false)
    {
        var state = new MouseState { position = point };
        if (down) state = state.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(mouse, state);
    }
    IEnumerator Start()
    {
        movement = FindAnyObjectByType<PlayerMovement>(); player = movement.GetComponent<PlayerHealth>();
        weapon = movement.GetComponent<PlayerWeapon>(); rig = movement.cameraRig;
        authored = GameObject.Find("Stage01_Enemies"); authored.SetActive(false);
        mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>();
        Move(new Vector3(-28, .05f, -40));
        var corpse = Spawn(new Vector3(-28, .05f, -34));
        var behind = Spawn(new Vector3(-28, .05f, -30)); behind.Stats.moveSpeed = 0;
        yield return Wait(.3f);
        var deaths = 0; corpse.GetComponent<EnemyHealth>().died.AddListener(() => deaths++);
        Hit(corpse, player.transform.position, 1000); Hit(corpse, player.transform.position, 1000);
        var deadPosition = corpse.transform.position;
        Check("Corpse colliders disabled, peer collider retained", corpse.GetComponentsInChildren<Collider>(true).All(c => !c.enabled) && behind.GetComponentsInChildren<Collider>().All(c => c.enabled));
        Check("Death emitted once and agent stopped, renderer retained", deaths == 1 && corpse.State == EnemyAI.AIState.Dead && !corpse.GetComponent<NavMeshAgent>().enabled && corpse.GetComponent<EnemyHealth>().bodyRenderer.enabled);
        var cam = rig.GetComponent<Camera>();
        var point = (Vector2)cam.WorldToScreenPoint(behind.GetComponentInChildren<Collider>().bounds.center);
        if (rig.CursorReleased) { Pointer(point, true); yield return Wait(.08f); Pointer(point); yield return Wait(.1f); }
        Pointer(point); yield return Wait(.5f);
        var shots = weapon.TotalShots;
        Pointer(point, true); yield return Wait(.06f); Pointer(point); yield return Wait(.1f);
        Check("Real PlayerWeapon shot reaches living enemy behind corpse", weapon.TotalShots > shots && weapon.LastShot.collider != null && weapon.LastShot.collider.GetComponentInParent<EnemyAI>() == behind && behind.GetComponent<EnemyHealth>().CurrentHealth < 100, $"focused={Application.isFocused}, shots={weapon.TotalShots-shots}");
        behind.transform.rotation = Quaternion.Euler(0, 180, 0); Physics.SyncTransforms(); yield return Wait(.25f);
        Check("Other enemy sees player through corpse", behind.HasLineOfSight);
        Check("Corpse never tracks or receives further damage", corpse.Target == null && corpse.transform.position == deadPosition && corpse.GetComponent<EnemyHealth>().CurrentHealth == 0 && deaths == 1);
        corpse.gameObject.SetActive(false); behind.gameObject.SetActive(false);

        var hunter = Spawn(new Vector3(-28, .05f, -20)); hunter.Stats.rotationSpeed = 0;
        yield return Wait(.2f);
        Hit(hunter, player.transform.position);
        Check("Rear damage immediately alerts without stale sight", hunter.IsDamageAlerted && hunter.Target == player && hunter.State == EnemyAI.AIState.Chase && !hunter.HasLineOfSight && !hunter.InViewAngle);
        Move(new Vector3(25, .05f, -42));
        yield return Wait(.15f);
        Check("Failed scan preserves damage awareness", hunter.IsDamageAlerted && hunter.Target == player);
        var display = hunter.GetComponent<EnemyVisionDisplay>(); var builds = display.MeshBuildCount;
        yield return Wait(1);
        Check("Moving sector updates at bounded cadence", display.MeshBuildCount-builds <= 11 && display.MeshBuildCount-builds >= 3, $"builds/sec={display.MeshBuildCount-builds}, rays/build=122");
        Check("Red sector keeps 50deg and 15m", display.IsVisible && display.DisplayColor.g < .3f && hunter.Stats.fieldOfView == 50 && hunter.Stats.detectionRange == 15);
        yield return Wait(2.2f);
        Check("Far snapshot remains target beyond three seconds", hunter.Target == player && hunter.State == EnemyAI.AIState.Chase && !hunter.IsSearching, $"distance={Vector3.Distance(hunter.transform.position,hunter.LastKnownPosition):F2}");
        Hit(hunter, new Vector3(-28, .05f, -42));
        Check("New damage refreshes snapshot", hunter.LastKnownPosition == new Vector3(-28,.05f,-42));
        var end = Time.time + 15;
        while (!hunter.IsSearching && hunter.Target != null && Time.time < end) yield return null;
        Check("Arrives at distant snapshot before searching", hunter.IsSearching && Vector3.Distance(hunter.transform.position, hunter.LastKnownPosition) < .7f);
        var arrival = hunter.SearchStartedAt;
        yield return Wait(2.7f);
        Check("Search lasts at least 2.7 seconds", hunter.IsSearching && hunter.Target == player);
        yield return Wait(.45f);
        Check("Search expires after three seconds into Return", hunter.Target == null && hunter.State == EnemyAI.AIState.Return, $"elapsed={Time.time-arrival:F2}");
        hunter.Stats.patrolSpeed = 1.5f;
        end = Time.time + 22;
        while (hunter.State != EnemyAI.AIState.Patrol && Time.time < end) yield return null;
        Check("Search failure returns to original patrol zone", hunter.State == EnemyAI.AIState.Patrol && Vector3.Distance(hunter.transform.position,hunter.PatrolCenter) < .5f);
        hunter.gameObject.SetActive(false);

        var failed = Spawn(new Vector3(-28,.05f,-30));
        yield return Wait(.2f); Hit(failed, new Vector3(1000,0,1000));
        yield return Wait(.8f);
        Check("Invalid chase path abandons safely after bounded failures", failed.Target == null && failed.State != EnemyAI.AIState.Chase);
        failed.gameObject.SetActive(false);
        var boundary = Spawn(new Vector3(-28,.05f,-35)); boundary.Stats.patrolSpeed = 1.5f;
        yield return Wait(.2f);
        boundary.GetComponent<NavMeshAgent>().Warp(boundary.PatrolCenter + Vector3.right * 4.9f);
        var selections = boundary.PatrolPathSelections;
        yield return Wait(1.5f);
        Check("Patrol selection works outside inner clearance radius", boundary.PatrolPathSelections > selections || boundary.State == EnemyAI.AIState.Return);
        boundary.GetComponent<NavMeshAgent>().Warp(boundary.PatrolCenter + Vector3.right * 5.02f);
        yield return Wait(.2f);
        Check("Displacement just outside radius begins Return", boundary.State == EnemyAI.AIState.Return);
        // A zero area mask simulates unavailable routes without changing the shared NavMesh.
        boundary.GetComponent<NavMeshAgent>().areaMask = 0;
        yield return Wait(5);
        Check("Return failure leaves Return for bounded recovery wait", boundary.State == EnemyAI.AIState.Patrol && boundary.Target == null);
        boundary.gameObject.SetActive(false);
        var off = Spawn(new Vector3(1000,0,1000)); Hit(off, player.transform.position);
        // Advance only the pursuit clock to exercise the 60-second safety boundary.
        typeof(EnemyAI).GetField("pursuitStarted", Private).SetValue(off, Time.time - 61);
        yield return Wait(.2f);
        Check("Offmesh pursuit timeout clears target without agent errors", off.Target == null && !off.GetComponent<NavMeshAgent>().enabled);
        off.gameObject.SetActive(false);

        // Verify each view with a fresh player health fixture, preserving real movement/input wiring.
        foreach (var shoulder in new[] { false, true })
        {
            if (player.IsDead)
            {
                var old = player.gameObject;
                var fresh = Instantiate(UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"), new Vector3(-28,.05f,-40), Quaternion.identity);
                fixtures.Add(fresh); old.SetActive(false);
                movement = fresh.GetComponent<PlayerMovement>(); player = fresh.GetComponent<PlayerHealth>(); weapon = fresh.GetComponent<PlayerWeapon>();
                movement.cameraRig = rig; movement.movementCamera = rig.transform; rig.target = fresh.transform;
                movement.enabled = false; movement.enabled = true;
            }
            typeof(AllKillCameraRig).GetField("shoulderView", Private).SetValue(rig, shoulder);
            yield return Wait(.2f);
            if (rig.CursorReleased) { Pointer(cam.pixelRect.center,true); yield return Wait(.08f); Pointer(cam.pixelRect.center); yield return Wait(.1f); }
            Check($"{(shoulder ? "Shoulder" : "Top")} live input/cursor precondition", rig.GameplayInputAllowed && Cursor.lockState == (shoulder ? CursorLockMode.Locked : CursorLockMode.None));
            var events = 0; player.died.AddListener(() => events++);
            // Recursive damage listener must not duplicate death.
            player.damaged.AddListener(() => player.TakeDamage(1000,Vector3.zero,Vector3.zero));
            player.TakeDamage(1,Vector3.zero,Vector3.zero);
            var position = player.transform.position; shots = weapon.TotalShots;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift)); Pointer(cam.pixelRect.center,true);
            yield return Wait(.3f);
            var hud = FindAnyObjectByType<AimReticleUI>();
            Check($"{(shoulder ? "Shoulder" : "Top")} death releases OS cursor and hides reticle", Cursor.lockState == CursorLockMode.None && Cursor.visible && !hud.IsVisible && rig.IsGameOver);
            Check($"{(shoulder ? "Shoulder" : "Top")} death blocks movement and fire", !movement.enabled && !weapon.enabled && player.transform.position == position && weapon.TotalShots == shots && !rig.GameplayInputAllowed && events == 1);
            Check($"{(shoulder ? "Shoulder" : "Top")} camera stays enabled with finite pose", rig.enabled && float.IsFinite(rig.transform.position.x));
            Pointer(cam.pixelRect.center); InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        }
        finished = true;
        Debug.Log(string.Join("\n",results));
    }
    void OnDestroy()
    {
        if (!finished) Check("Verification completed",false,"Interrupted");
        if(mouse != null) InputSystem.RemoveDevice(mouse);
        if(keyboard != null) InputSystem.RemoveDevice(keyboard);
        foreach(var go in fixtures) if(go != null) Destroy(go);
        foreach(var stats in copies) if(stats != null) Destroy(stats);
        if(authored != null) authored.SetActive(true);
    }
}
#endif
