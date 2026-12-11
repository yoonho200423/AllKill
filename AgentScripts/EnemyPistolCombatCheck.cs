using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Compiled in memory by script run; never imported into the game or saved to a scene.
public class EnemyPistolCombatCheck : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    StageManager manager;
    Mouse mouse;
    public static string Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Requires Play Mode.");
        new GameObject("Enemy appearance verification (temporary)").AddComponent<EnemyPistolCombatCheck>();
        return "Started";
    }
    void Check(string name, bool pass, string detail = "")
    {
        results.Add((pass ? "PASS " : "FAIL ") + name + " " + detail);
        System.IO.File.WriteAllLines("Logs/EnemyPistol/CombatRestart.txt", results);
    }
    IEnumerator Wait(float seconds) { yield return new WaitForSecondsRealtime(seconds); }
    void Pointer(Vector2 point, bool left = false, bool right = false)
    {
        var state = new MouseState { position = point };
        if (left) state = state.WithButton(MouseButton.Left);
        if (right) state = state.WithButton(MouseButton.Right);
        InputSystem.QueueStateEvent(mouse, state);
    }
    void MovePlayer(Vector3 p)
    {
        var cc = manager.player.GetComponent<CharacterController>();
        cc.enabled = false; manager.player.transform.position = p; cc.enabled = true;
        Physics.SyncTransforms();
    }
    void CheckModels(string phase)
    {
        Check(phase + " seven models and unchanged hit shapes", manager.enemies.Length == 7 && manager.enemies.All(e =>
            e.transform.Find("CharacterModel/EnemyModel") != null && e.bodyRenderer is SkinnedMeshRenderer && e.bodyRenderer.enabled &&
            !e.transform.Find("Body").GetComponent<Renderer>().enabled && e.GetComponentsInChildren<Collider>().Length == 1 &&
            e.GetComponentsInChildren<Animator>().Length == 1 && e.GetComponents<EnemyLocomotionAnimation>().Length == 1 && e.GetComponents<EnemyPistolPose>().Length == 1 && e.GetComponent<EnemyPistolPose>().weaponSocket.Find("PistolModel") != null && e.GetComponent<EnemyPistolPose>().weaponSocket.GetComponentsInChildren<Collider>(true).Length == 0 && e.GetComponentInChildren<Animator>().enabled && e.GetComponentInChildren<Animator>().avatar.isValid));
        Check(phase + " materials mesh bones", manager.enemies.All(e => {
            var r = (SkinnedMeshRenderer)e.bodyRenderer;
            return r.sharedMesh.vertexCount == 10596 && r.sharedMaterials.Length == 13 &&
                r.sharedMaterials.All(m => m != null && m.shader.isSupported) && r.bones.Length == 21 && r.bones.All(b => b != null);
        }));
        Check(phase + " original stats", manager.enemies.All(e => e.stats.maxHealth == 100 && e.stats.moveSpeed == 3 &&
            e.stats.patrolRadius == 5 && e.stats.fieldOfView == 50 && e.stats.detectionRange == 15 && e.stats.attackRange == 8 && e.stats.attackInterval == 1));
    }
    IEnumerator CheckRestartMotion(string phase)
    {
        float deadline = Time.realtimeSinceStartup + 8;
        var animated = new System.Collections.Generic.HashSet<string>();
        var previous = manager.enemies.ToDictionary(e => e, e => e.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.LeftUpperLeg).localRotation);
        while (animated.Count < 7 && Time.realtimeSinceStartup < deadline)
        {
            yield return Wait(.12f);
            foreach (var e in manager.enemies)
            {
                var a = e.GetComponentInChildren<Animator>();
                var pose = a.GetBoneTransform(HumanBodyBones.LeftUpperLeg).localRotation;
                if (a.enabled && a.GetCurrentAnimatorStateInfo(0).IsName("Walk") && Quaternion.Angle(previous[e], pose) > .1f) animated.Add(e.name);
                previous[e] = pose;
            }
        }
        Check(phase + " seven restored patrol bone animations", animated.Count == 7, "animated=" + animated.Count);
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        manager = FindAnyObjectByType<StageManager>();
        yield return Wait(.2f);
        CheckModels("Initial");
        Check("Initial HP and navigation", manager.RemainingEnemies == 7 && manager.enemies.All(e => e.CurrentHealth == 100 && e.GetComponent<NavMeshAgent>().isOnNavMesh));
        foreach (var enemy in manager.enemies) enemy.GetComponent<EnemyAI>().enabled = false;
        MovePlayer(new Vector3(-28, .05f, -40));
        var target = manager.enemies[0];
        target.GetComponent<NavMeshAgent>().Warp(new Vector3(-28, .05f, -32));
        target.transform.rotation = Quaternion.Euler(0, 180, 0);
        var movement = manager.player.GetComponent<PlayerMovement>();
        var weapon = manager.player.GetComponent<PlayerWeapon>();
        var rig = movement.cameraRig;
        var cam = rig.GetComponent<Camera>();
        var marker = FindAnyObjectByType<HitMarkerUI>();
        mouse = InputSystem.AddDevice<Mouse>();
        yield return Wait(.4f);
        var center = cam.pixelRect.center;
        if (rig.CursorReleased) { Pointer(center, true); yield return Wait(.1f); Pointer(center); yield return Wait(.2f); }
        foreach (bool shoulder in new[] { false, true })
        {
            if (rig.IsShoulderView != shoulder) { Pointer(center, false, true); yield return Wait(.1f); Pointer(center); yield return Wait(.3f); }
            if (shoulder)
            {
                // Place the original enemy collider on the current camera ray, at its original floor elevation.
                var ray = cam.ScreenPointToRay(center);
                var p = ray.GetPoint(6); p.y = .05f;
                target.GetComponent<NavMeshAgent>().Warp(p);
                Physics.SyncTransforms();
            }
            var pointer = shoulder ? center : (Vector2)cam.WorldToScreenPoint(target.GetComponentInChildren<Collider>().bounds.center);
            Pointer(pointer); yield return Wait(.4f);
            var hp = target.CurrentHealth; var shots = weapon.TotalShots;
            Pointer(pointer, true);
            float deadline = Time.realtimeSinceStartup + 2;
            while (weapon.TotalShots == shots && Time.realtimeSinceStartup < deadline) yield return null;
            Pointer(pointer); yield return new WaitForEndOfFrame();
            Check((shoulder ? "Shoulder" : "Top") + " real rifle hit and marker", rig.IsShoulderView == shoulder && weapon.TotalShots == shots + 1 && target.CurrentHealth == hp - 10 &&
                weapon.LastShot.collider != null && weapon.LastShot.collider.GetComponentInParent<EnemyHealth>() == target && marker.IsVisible,
                $"HP={hp}->{target.CurrentHealth}, hit={weapon.LastShot.collider?.name}, marker={marker.IsVisible}");
            ScreenCapture.CaptureScreenshot("Logs/EnemyPistol/" + (shoulder ? "ShoulderHit.png" : "TopHit.png"));
            yield return Wait(.4f);
        }
        target.GetComponent<EnemyAI>().enabled = true;
        var before = manager.RemainingEnemies;
        target.TakeDamage(1000, target.transform.position, Vector3.forward);
        int shotCount = target.GetComponent<EnemyAI>().TotalShots;
        yield return Wait(1.2f);
        Check("Death HP AI navigation attacks collider corpse", target.CurrentHealth == 0 && target.GetComponent<EnemyAI>().State == EnemyAI.AIState.Dead &&
            !target.GetComponent<NavMeshAgent>().enabled && target.GetComponent<EnemyAI>().TotalShots == shotCount &&
            target.GetComponentsInChildren<Collider>().All(c => !c.enabled) && target.bodyRenderer.enabled && target.bodyRenderer.gameObject.activeInHierarchy);
        Check("HUD count decreases", manager.RemainingEnemies == before - 1 && manager.GetComponent<StageHUD>().CountText.Contains("06"), manager.GetComponent<StageHUD>().CountText);
        foreach (var e in manager.enemies) e.TakeDamage(1000, e.transform.position, Vector3.forward);
        yield return Wait(.2f);
        Check("All seven dead opens goal", manager.RemainingEnemies == 0 && manager.IsGoalReady && !manager.IsCleared, manager.GetComponent<StageHUD>().ObjectiveText);
        MovePlayer(manager.goal.transform.position + Vector3.back * 10);
        yield return Wait(.1f);
        MovePlayer(manager.goal.transform.position + Vector3.down * .7f);
        yield return Wait(.3f);
        Check("Actual goal trigger STAGE CLEAR", manager.IsCleared && manager.GetComponent<StageHUD>().ClearVisible);
        ScreenCapture.CaptureScreenshot("Logs/EnemyPistol/StageClear.png");
        var old = manager;
        manager.RestartStage();
        float timeout = Time.realtimeSinceStartup + 8;
        while (old != null && Time.realtimeSinceStartup < timeout) yield return null;
        yield return Wait(.3f);
        manager = FindAnyObjectByType<StageManager>();
        CheckModels("Clear restart");
        Check("Clear restart HP and roster", old == null && manager.RemainingEnemies == 7 && manager.enemies.All(e => e.CurrentHealth == 100));
        yield return CheckRestartMotion("Clear restart");
        manager.player.TakeDamage(1000, Vector3.zero, Vector3.forward);
        yield return Wait(.2f);
        Check("GAME OVER", manager.State == StageManager.StageState.PlayerDead && manager.GetComponent<StageHUD>().GameOverVisible);
        ScreenCapture.CaptureScreenshot("Logs/EnemyPistol/GameOver.png");
        old = manager; manager.RestartStage(); timeout = Time.realtimeSinceStartup + 8;
        while (old != null && Time.realtimeSinceStartup < timeout) yield return null;
        yield return Wait(.5f);
        manager = FindAnyObjectByType<StageManager>();
        CheckModels("GameOver restart");
        Check("GameOver restart navigation and HP", old == null && manager.RemainingEnemies == 7 && manager.enemies.All(e => e.CurrentHealth == 100 && e.GetComponent<NavMeshAgent>().isOnNavMesh));
        yield return CheckRestartMotion("GameOver restart");
        var attacker = manager.enemies[0];
        foreach (var e in manager.enemies.Where(e => e != attacker)) e.GetComponent<EnemyAI>().enabled = false;
        attacker.GetComponent<NavMeshAgent>().Warp(new Vector3(-28,.05f,-35));
        attacker.transform.rotation = Quaternion.identity;
        MovePlayer(new Vector3(-28,.05f,-29));
        var enemyAI = attacker.GetComponent<EnemyAI>();
        var shotCountAfterRestart = enemyAI.TotalShots;
        var healthAfterRestart = manager.player.CurrentHealth;
        var attackDeadline = Time.realtimeSinceStartup + 4;
        while (enemyAI.TotalShots == shotCountAfterRestart && Time.realtimeSinceStartup < attackDeadline) yield return null;
        Check("Enemy attack restored after restart", enemyAI.TotalShots > shotCountAfterRestart && manager.player.CurrentHealth == healthAfterRestart - 10 && attacker.GetComponent<EnemyPistolPose>().leftPalmRoll == 65);
        Check("Completed", true);
        if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
    }
    void OnDestroy() { if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse); }
}


