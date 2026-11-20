#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed class EnemyPlayVerification : MonoBehaviour
{
    private readonly List<string> results = new List<string>();
    private readonly List<GameObject> objects = new List<GameObject>();
    private readonly List<EnemyStats> copies = new List<EnemyStats>();
    private readonly List<double> shots = new List<double>();
    private PlayerMovement player;
    private PlayerHealth playerHealth;
    private PlayerWeapon weapon;
    private GameObject sceneEnemies;
    private Mouse mouse;
    private Keyboard keyboard;
    private bool finished;
    private void Check(string name, bool ok, string detail = "") => results.Add($"{(ok ? "PASS" : "FAIL")} {name}: {detail}");
    private IEnumerator Wait(float seconds) { var until = Time.time + seconds; while (Time.time < until) yield return null; }
    private void MovePlayer(Vector3 position)
    {
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false; player.transform.position = position; cc.enabled = true;
        Physics.SyncTransforms();
    }
    private EnemyAI Spawn(string name, Vector3 position)
    {
        var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(AllKillPrefab);
        var go = Instantiate(prefab, position, Quaternion.identity); go.name = name; objects.Add(go);
        var health = go.GetComponent<EnemyHealth>();
        var stats = Instantiate(health.stats); copies.Add(stats); health.stats = stats; stats.patrolRadius = 0; stats.patrolSpeed = 0;
        var ai = go.GetComponent<EnemyAI>(); ai.player = playerHealth;
        return ai;
    }
    private const string AllKillPrefab = "Assets/Prefabs/BasicRangedEnemy.prefab";
    private GameObject Wall(Vector3 position)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "AI verification cover"; go.transform.position = position; go.transform.localScale = new Vector3(8, 4, .5f);
        objects.Add(go); Physics.SyncTransforms(); return go;
    }
    private void Pointer(Vector2 position, bool fire = false)
    {
        var state = new MouseState { position = position };
        if (fire) state = state.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(mouse, state);
    }
    private IEnumerator Start()
    {
        player = FindAnyObjectByType<PlayerMovement>(); playerHealth = player.GetComponent<PlayerHealth>(); weapon = player.GetComponent<PlayerWeapon>();
        sceneEnemies = GameObject.Find("Stage01_Enemies"); sceneEnemies.SetActive(false);
        mouse = InputSystem.AddDevice<Mouse>(); keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        MovePlayer(new Vector3(0, .3f, -42));
        var enemy = Spawn("AI main verification", new Vector3(-28, .05f, -35));
        Check("Initial Patrol", enemy.State == EnemyAI.AIState.Patrol);
        yield return Wait(.25f);
        Check("Far player remains in Patrol", (enemy.State == EnemyAI.AIState.Return || enemy.State == EnemyAI.AIState.Patrol) && enemy.Target == null);
        var blocker = Wall(new Vector3(-28, 2, -28));
        MovePlayer(new Vector3(-28, .05f, -21));
        yield return Wait(.3f);
        Check("Range entry without sight does not acquire", enemy.InDetectionRange && !enemy.HasLineOfSight && enemy.Target == null && enemy.State == EnemyAI.AIState.Patrol);
        blocker.SetActive(false); Physics.SyncTransforms();
        var position = enemy.transform.position;
        yield return Wait(.6f);
        Check("Visible player is real target and Chase moves at 3m/s", enemy.Target == playerHealth && enemy.State == EnemyAI.AIState.Chase && Vector3.Distance(position, enemy.transform.position) > .5f && enemy.GetComponent<NavMeshAgent>().speed == 3);
        enemy.Stats.moveSpeed = 0;
        blocker.SetActive(true); Physics.SyncTransforms();
        var known = enemy.LastKnownPosition;
        MovePlayer(new Vector3(-26, .05f, -21));
        yield return Wait(.3f);
        Check("Occlusion keeps last seen position", !enemy.HasLineOfSight && enemy.LastKnownPosition == known);
        yield return Wait(3.1f);
        Check("Immobile pursuit safety timeout begins return", (enemy.State == EnemyAI.AIState.Return || enemy.State == EnemyAI.AIState.Patrol) && enemy.Target == null);
        blocker.SetActive(false);
        enemy.GetComponent<NavMeshAgent>().Warp(new Vector3(-28, .05f, -35));
        enemy.Stats.moveSpeed = 3;
        MovePlayer(new Vector3(-28, .05f, -29));
        enemy.ShotFired += t => shots.Add(t);
        yield return Wait(.3f);
        Check("Attack stops agent in range", enemy.State == EnemyAI.AIState.Attack && enemy.GetComponent<NavMeshAgent>().isStopped, $"state={enemy.State}, stopped={enemy.GetComponent<NavMeshAgent>().isStopped}, sight={enemy.HasLineOfSight}, distance={Vector3.Distance(enemy.transform.position,player.transform.position)}, time={Time.time}");
        Check("Faces player", Vector3.Angle(enemy.transform.forward, Vector3.ProjectOnPlane(player.transform.position - enemy.transform.position, Vector3.up)) < 5);
        var hp = playerHealth.CurrentHealth;
        yield return Wait(3.1f);
        bool cadence = shots.Count >= 3;
        for (int i = 1; i < shots.Count; i++) cadence &= shots[i] - shots[i - 1] >= .999 && shots[i] - shots[i - 1] < 1.2;
        Check("One second attacks apply ten damage", cadence && playerHealth.CurrentHealth == hp - shots.Count * 10, $"shots={shots.Count}, hp={playerHealth.CurrentHealth}, times={string.Join(",", shots)}");
        blocker.transform.position = new Vector3(-28, 2, -32); blocker.SetActive(true); Physics.SyncTransforms();
        hp = playerHealth.CurrentHealth; var shotCount = enemy.TotalShots;
        yield return Wait(1.3f);
        Check("Wall prevents damage and fire", playerHealth.CurrentHealth == hp && enemy.TotalShots == shotCount);
        blocker.SetActive(false); Physics.SyncTransforms();
        MovePlayer(enemy.transform.position + Vector3.forward * 12);
        yield return Wait(.3f);
        Check("Leaving attack range resumes Chase", enemy.State == EnemyAI.AIState.Chase);
        enemy.enabled = false;
        // The chase fixture is 12m behind the player and can project below the
        // Game view. Use a visible fixture for the independent weapon-hit assertion.
        MovePlayer(enemy.transform.position + Vector3.forward * 6);
        yield return Wait(.15f); // Let the camera follow before projecting the target.
        var cam = player.cameraRig.GetComponent<Camera>();
        var pointer = (Vector2)cam.WorldToScreenPoint(enemy.GetComponentInChildren<Collider>().bounds.center);
        Check("Weapon fixture projects inside camera viewport",cam.pixelRect.Contains(pointer),$"pointer={pointer}");
        if (player.cameraRig.CursorReleased) { Pointer(pointer, true); yield return Wait(.05f); Pointer(pointer); yield return Wait(.05f); }
        Pointer(pointer); yield return Wait(.5f);
        var before = weapon.TotalShots;
        Pointer(pointer, true); yield return Wait(.06f); Pointer(pointer); yield return Wait(.06f);
        var health = enemy.GetComponent<EnemyHealth>();
        Check("PlayerWeapon hits child collider HP100 to90", weapon.TotalShots == before + 1 && health.CurrentHealth == 90 && weapon.LastShot.collider != null && weapon.LastShot.collider.transform.IsChildOf(enemy.transform), $"shots={weapon.TotalShots-before}, hp={health.CurrentHealth}, focused={Application.isFocused}, shoulder={player.cameraRig.IsShoulderView}, pointer={pointer}, current={player.RuntimeInputs.FindAction("Player/Point").ReadValue<Vector2>()}, hit={weapon.LastShot.collider?.name}, origin={weapon.LastShot.origin}, end={weapon.LastShot.end}, target={enemy.transform.position}");
        enemy.enabled = true;
        var deaths = 0; health.died.AddListener(() => deaths++);
        health.TakeDamage(90, enemy.transform.position, Vector3.forward);
        health.TakeDamage(10, enemy.transform.position, Vector3.forward);
        position = enemy.transform.position; shotCount = enemy.TotalShots;
        yield return Wait(1.2f);
        Check("Dead is terminal and death fires once", health.IsDead && enemy.State == EnemyAI.AIState.Dead && deaths == 1 && !enemy.GetComponent<NavMeshAgent>().enabled && enemy.TotalShots == shotCount && enemy.transform.position == position);
        var block = new MaterialPropertyBlock(); health.bodyRenderer.GetPropertyBlock(block);
        Check("Dead model is gray", block.GetColor("_BaseColor") == Color.gray);
        enemy.gameObject.SetActive(false);

        var pathEnemy = Spawn("AI detour verification", new Vector3(-24, .05f, 14));
        pathEnemy.Stats.memoryDuration = 20;
        pathEnemy.transform.rotation = Quaternion.Euler(0, 90, 0);
        pathEnemy.Stats.attackDamage = 0;
        MovePlayer(new Vector3(-19, .05f, 14));
        yield return Wait(.3f);
        pathEnemy.GetComponent<NavMeshAgent>().Warp(new Vector3(-19, .05f, -7));
        yield return Wait(.35f);
        var agent = pathEnemy.GetComponent<NavMeshAgent>();
        Check("Real container requires multi-corner complete path", agent.hasPath && agent.pathStatus == NavMeshPathStatus.PathComplete && agent.path.corners.Length >= 3, $"corners={agent.path.corners.Length}");
        var container = GameObject.Find("Container_W1").GetComponent<Collider>().bounds;
        var start = pathEnemy.transform.position;
        bool crossed = false;
        var deadline = Time.time + 11;
        while (Time.time < deadline)
        {
            crossed |= container.Contains(pathEnemy.transform.position + Vector3.up);
            if (pathEnemy.State == EnemyAI.AIState.Attack) break;
            yield return null;
        }
        Check("Agent walks around actual container without crossing", !crossed && Vector3.Distance(start, pathEnemy.transform.position) > 10 && pathEnemy.State == EnemyAI.AIState.Attack, $"travel={Vector3.Distance(start,pathEnemy.transform.position):F2}, state={pathEnemy.State}");
        var peer = Spawn("AI independent verification", new Vector3(28, .05f, -40));
        yield return Wait(.3f);
        Check("Multiple enemies have independent states", pathEnemy.State == EnemyAI.AIState.Attack && peer.State == EnemyAI.AIState.Patrol);
        var offMesh = Spawn("AI offmesh verification", new Vector3(1000, 0, 1000));
        yield return Wait(1.2f);
        Check("Offmesh spawn safely waits", offMesh.State == EnemyAI.AIState.Patrol && !offMesh.GetComponent<NavMeshAgent>().enabled);
        agent.Warp(new Vector3(28, .05f, 40));
        pathEnemy.Stats.memoryDuration = 3;
        pathEnemy.transform.rotation = Quaternion.Euler(0, 180, 0);
        MovePlayer(new Vector3(28, .05f, 30));
        yield return Wait(.3f);
        // Destination is deliberately outside the baked stage but within detection range.
        MovePlayer(new Vector3(42, .05f, 40));
        yield return Wait(.3f);
        Check("Unreachable target handled without moving through boundary", pathEnemy.transform.position.x < 35);
        MovePlayer(new Vector3(28, .05f, 34));
        yield return Wait(.3f);
        playerHealth.enabled = false;
        yield return Wait(.2f);
        Check("Inactive player clears target", pathEnemy.Target == null && pathEnemy.State == EnemyAI.AIState.Return);
        playerHealth.enabled = true;
        yield return Wait(.2f);
        var playerDeaths = 0; playerHealth.died.AddListener(() => playerDeaths++);
        playerHealth.TakeDamage(1000, player.transform.position, Vector3.forward);
        playerHealth.TakeDamage(1000, player.transform.position, Vector3.forward);
        yield return Wait(.2f);
        Check("Player death clears target and disables gameplay once", playerDeaths == 1 && pathEnemy.Target == null && !player.enabled && !weapon.enabled);
        Check("Production TestTargets removed", FindObjectsByType<TargetHealth>().Length == 0);
        finished = true;
        System.IO.File.WriteAllLines("Logs/EnemyVerification.txt", results);
        Debug.Log(string.Join("\n", results));
        Cleanup();
    }
    private void Cleanup()
    {
        if (mouse != null) { InputSystem.RemoveDevice(mouse); mouse = null; }
        if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        foreach (var go in objects) if (go != null) Destroy(go);
        objects.Clear();
        foreach (var copy in copies) if (copy != null) Destroy(copy);
        copies.Clear();
        if (sceneEnemies != null) sceneEnemies.SetActive(true);
    }
    private void OnDestroy()
    {
        if (!finished && results.Count > 0) { results.Add("BLOCKED Test interrupted before completion."); System.IO.File.WriteAllLines("Logs/EnemyVerification.txt", results); }
        Cleanup();
    }
}
#endif
