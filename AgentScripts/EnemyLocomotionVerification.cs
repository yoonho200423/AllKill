using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;

public sealed class EnemyLocomotionVerification : MonoBehaviour
{
    readonly List<string> results = new List<string>();
    StageManager stage;
    EnemyHealth health;
    EnemyAI ai;
    NavMeshAgent nav;
    EnemyLocomotionAnimation bridge;
    Animator animator;
    EnemyStats originalStats, testStats;
    public bool Finished { get; private set; }
    public static string Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Requires Play Mode.");
        new GameObject("Enemy locomotion verification temporary").AddComponent<EnemyLocomotionVerification>();
        return "Started";
    }
    void Check(string label, bool pass, string detail = "")
    {
        results.Add((pass ? "PASS " : "FAIL ") + label + " " + detail);
        System.IO.File.WriteAllLines("Logs/EnemyLocomotion/PlayMode.txt", results);
    }
    IEnumerator Wait(float t) { yield return new WaitForSecondsRealtime(t); }
    IEnumerator Until(Func<bool> condition, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
    }
    Quaternion[] Pose(Animator a) => new[] {HumanBodyBones.Hips, HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm}.Select(b => a.GetBoneTransform(b).localRotation).ToArray();
    Vector3[] Mesh(EnemyHealth h)
    {
        var m = new Mesh(); ((SkinnedMeshRenderer)h.bodyRenderer).BakeMesh(m);
        var vertices = m.vertices; Destroy(m); return vertices;
    }
    void MovePlayer(Vector3 p)
    {
        var cc = stage.player.GetComponent<CharacterController>(); cc.enabled = false;
        stage.player.transform.position = p; cc.enabled = true; Physics.SyncTransforms();
    }
    IEnumerator Motion(string label, string expected)
    {
        yield return Until(() => animator.GetCurrentAnimatorStateInfo(0).IsName(expected) && !animator.IsInTransition(0), 2);
        var pose = Pose(animator); var vertices = Mesh(health);
        float time = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        yield return Wait(.17f); yield return new WaitForEndOfFrame();
        float angle = Pose(animator).Zip(pose, Quaternion.Angle).Max();
        int changed = Mesh(health).Zip(vertices, (x,y) => (x-y).sqrMagnitude > .000001f).Count(x => x);
        Check(label + " actual bones and mesh", animator.GetCurrentAnimatorStateInfo(0).IsName(expected) && angle > .01f && changed > 100 && animator.GetCurrentAnimatorStateInfo(0).normalizedTime > time,
            $"state={animator.GetCurrentAnimatorStateInfo(0).shortNameHash}, speed={bridge.ActualSpeed:F3}, boneDelta={angle:F3}, changedVertices={changed}");
    }
    IEnumerator Start()
    {
        stage = FindAnyObjectByType<StageManager>();
        MovePlayer(new Vector3(0,.05f,-42));
        Check("Seven unique animators bridges valid avatars", stage.enemies.Length == 7 && stage.enemies.All(h =>
            h.GetComponentsInChildren<Animator>().Length == 1 && h.GetComponents<EnemyLocomotionAnimation>().Length == 1 &&
            h.GetComponentInChildren<Animator>().isHuman && h.GetComponentInChildren<Animator>().avatar.isValid));
        Check("21 bones and original visual transforms", stage.enemies.All(h => ((SkinnedMeshRenderer)h.bodyRenderer).bones.Length == 21 && ((SkinnedMeshRenderer)h.bodyRenderer).bones.All(b => b != null) &&
            Vector3.Distance(h.transform.Find("CharacterModel").localPosition, new Vector3(0,-.050199542f,0)) < .00001f &&
            Vector3.Distance(h.transform.Find("CharacterModel").localScale, Vector3.one * 1.0816699f) < .00001f));
        var walked = new HashSet<string>(); var idled = new HashSet<string>();
        var poses = new Dictionary<string,Quaternion[]>(); var movedBones = new HashSet<string>();
        float maxSpeed = 0, maxNavDelta = 0, minFloor = 99, maxSupportOffset = -99;
        float maxTurnAngle = 0;
        int alignedFrames = 0, movingFrames = 0;
        var prev = stage.enemies.ToDictionary(h => h, h => h.transform.position);
        float deadline = Time.realtimeSinceStartup + 14;
        while (Time.realtimeSinceStartup < deadline)
        {
            yield return new WaitForEndOfFrame();
            foreach (var h in stage.enemies)
            {
                var b = h.GetComponent<EnemyLocomotionAnimation>(); var a = b.animator; var n = h.GetComponent<NavMeshAgent>();
                var state = a.GetCurrentAnimatorStateInfo(0);
                if (state.IsName("Walk") && b.ActualSpeed > 1) walked.Add(h.name);
                if (state.IsName("Idle") && b.ActualSpeed < .05f) idled.Add(h.name);
                var pose = Pose(a);
                if (poses.TryGetValue(h.name, out var old) && pose.Zip(old, Quaternion.Angle).Max() > .01f) movedBones.Add(h.name);
                poses[h.name] = pose;
                maxSpeed = Mathf.Max(maxSpeed, n.velocity.magnitude);
                maxNavDelta = Mathf.Max(maxNavDelta, Vector3.Distance(h.transform.position, n.nextPosition));
                if (n.velocity.magnitude > 1 && n.desiredVelocity.magnitude > 1)
                {
                    float angle = Vector3.Angle(h.transform.forward, Vector3.ProjectOnPlane(n.velocity, Vector3.up));
                    maxTurnAngle = Mathf.Max(maxTurnAngle, angle); movingFrames++;
                    if (angle < 30) alignedFrames++;
                }
                if (Time.frameCount % 10 == 0)
                {
                    var verts = Mesh(h); var r = h.bodyRenderer;
                    float floor = verts.Min(v => r.transform.TransformPoint(v).y);
                    minFloor = Mathf.Min(minFloor, floor);
                    // Subtract the pre-existing NavMesh floor gap to isolate animation support-foot lift.
                    maxSupportOffset = Mathf.Max(maxSupportOffset, floor - (h.transform.position.y - .05f));
                }
                prev[h] = h.transform.position;
            }
        }
        Check("All seven patrol Walk and waiting Idle", walked.Count == 7 && idled.Count == 7, $"Walk={walked.Count} Idle={idled.Count}");
        Check("All seven actual bone movement", movedBones.Count == 7);
        Check("Patrol speed and no root motion displacement", maxSpeed <= 1.55f && maxSpeed > 1.4f && maxNavDelta < .001f && stage.enemies.All(h => !h.GetComponentInChildren<Animator>().applyRootMotion), $"maxSpeed={maxSpeed:F4} navDelta={maxNavDelta:F6}");
        Check("Forward gait follows travel with bounded turning", movingFrames > 0 && (float)alignedFrames/movingFrames > .85f, $"alignedFraction={(float)alignedFrames/Mathf.Max(1,movingFrames):F3}, peakTurnLag={maxTurnAngle:F2}");
        Check("No excessive ground penetration", minFloor > -.02f, $"minFootY={minFloor:F6}, addedSupportLift={maxSupportOffset:F6}");

        health = stage.enemies.First(h => h.name == "Enemy_A1");
        foreach (var h in stage.enemies.Where(h => h != health)) h.GetComponent<EnemyAI>().enabled = false;
        ai = health.GetComponent<EnemyAI>(); nav = health.GetComponent<NavMeshAgent>(); bridge = health.GetComponent<EnemyLocomotionAnimation>(); animator = bridge.animator;
        originalStats = health.stats; testStats = Instantiate(originalStats); health.stats = testStats; testStats.attackDamage = 0;
        nav.Warp(new Vector3(-28,.05f,-35)); health.transform.rotation = Quaternion.identity;
        MovePlayer(new Vector3(-28,.05f,-22));
        yield return Until(() => ai.State == EnemyAI.AIState.Chase && bridge.Gait == 2, 5);
        yield return Motion("Detected Chase Run", "Run");
        Check("Chase speed unchanged", nav.speed == 3 && bridge.ActualSpeed > 2.5f, $"actual={bridge.ActualSpeed:F4}");
        // A runtime-only immobile pursuit fixture verifies velocity gating independently of state.
        testStats.moveSpeed = 0;
        yield return Wait(.5f);
        yield return Motion("Stopped Chase Idle", "Idle");
        Check("Stopped Chase does not run", ai.State == EnemyAI.AIState.Chase && bridge.ActualSpeed < .05f && bridge.Gait == 0);
        testStats.moveSpeed = originalStats.moveSpeed;
        yield return Until(() => ai.State == EnemyAI.AIState.Attack, 6);
        yield return Motion("Attack waiting Idle", "Idle");
        int shots = ai.TotalShots; yield return Wait(1.2f);
        Check("Attack still fires without moving", ai.TotalShots > shots && nav.isStopped && bridge.ActualSpeed == 0);
        MovePlayer(new Vector3(28,.05f,-42));
        yield return Until(() => ai.IsSearching, 8);
        Check("Search reached last known position", ai.IsSearching);
        yield return Motion("Search Idle", "Idle");
        yield return Until(() => ai.State == EnemyAI.AIState.Return && bridge.Gait == 1, 6);
        yield return Motion("Return Walk", "Walk");
        Check("Return uses original patrol speed", nav.speed == 1.5f && bridge.ActualSpeed <= 1.55f);
        health.TakeDamage(new DamageInfo(stage.player.transform, 10, health.transform.position, Vector3.forward, stage.player.transform.position));
        Check("Hit immediately recognizes player", health.CurrentHealth == 90 && ai.State == EnemyAI.AIState.Chase && ai.IsDamageAlerted);
        yield return Until(() => bridge.Gait == 2, 5);
        yield return Motion("Damage alert Run", "Run");
        health.TakeDamage(1000, health.transform.position, Vector3.forward);
        yield return Wait(.1f);
        var deadPose = Pose(animator); var deadMesh = Mesh(health); var deadPosition = health.transform.position; shots = ai.TotalShots;
        yield return Wait(.4f);
        Check("Death freezes actual pose and disables Animator updates", !animator.enabled && animator.speed == 0 && Pose(animator).Zip(deadPose, Quaternion.Angle).Max() < .001f && Mesh(health).Zip(deadMesh, (x,y) => Vector3.Distance(x,y)).Max() < .00001f);
        Check("Death keeps corpse and existing combat semantics", health.IsDead && ai.State == EnemyAI.AIState.Dead && !nav.enabled && health.GetComponentsInChildren<Collider>().All(c => !c.enabled) &&
            health.bodyRenderer.enabled && health.gameObject.activeInHierarchy && health.transform.position == deadPosition && ai.TotalShots == shots && stage.RemainingEnemies == 6);
        Finished = true; Check("Completed", true);
    }
    void OnDestroy()
    {
        if (health != null && originalStats != null) health.stats = originalStats;
        if (testStats != null) Destroy(testStats);
    }
}
