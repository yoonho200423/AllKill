using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

// Death presentation only. Health/AI/colliders/stage counts resolve before this LateUpdate.
[DefaultExecutionOrder(350), DisallowMultipleComponent, RequireComponent(typeof(EnemyHealth))]
public sealed class EnemyDeathAnimation : MonoBehaviour
{
    public Animator animator;
    public Transform visualRoot;
    public AnimationClip deathClip;
    [Range(0, .2f)] public float entryBlend = .1f;
    public bool Started { get; private set; }
    public bool Finished { get; private set; }
    public int PlayCount { get; private set; }
    public float VisualLift { get; private set; }
    public float BodyClearance { get; private set; }
    public float GunClearance { get; private set; }
    public bool CanPlay => isActiveAndEnabled && animator != null && animator.isHuman &&
        visualRoot != null && deathClip != null && deathClip.isHumanMotion;
    EnemyHealth health;
    Transform[] bones;
    Vector3[] lastPositions;
    Quaternion[] lastRotations;
    Vector3 baseVisualPosition;
    SkinnedMeshRenderer body;
    Mesh baked;
    readonly List<Vector3> vertices = new List<Vector3>(11000);
    MeshFilter[] gunMeshes;
    Vector3[][] gunVertices;
    readonly RaycastHit[] groundHits = new RaycastHit[32];
    PlayableGraph graph;
    AnimationClipPlayable clip;
    double startedAt;
    float groundY;

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        var pose = GetComponent<EnemyPistolPose>();
        if (animator == null && pose != null) animator = pose.animator;
        if (visualRoot == null) visualRoot = transform.Find("CharacterModel");
        if (!CanPlay) return;
        var list = new List<Transform>();
        for (int i = 0; i < (int)HumanBodyBones.LastBone; i++)
        {
            var bone = animator.GetBoneTransform((HumanBodyBones)i);
            if (bone != null) list.Add(bone);
        }
        bones = list.ToArray(); lastPositions = new Vector3[bones.Length]; lastRotations = new Quaternion[bones.Length];
        baseVisualPosition = visualRoot.localPosition;
        body = GetComponentInChildren<SkinnedMeshRenderer>();
        gunMeshes = pose != null ? pose.weaponSocket.GetComponentsInChildren<MeshFilter>() : new MeshFilter[0];
        gunVertices = new Vector3[gunMeshes.Length][];
        // Imported pistol meshes are not CPU-readable in a player or after scene reload.
        // Bounds corners conservatively protect the whole gun without changing the FBX importer.
        for (int i = 0; i < gunMeshes.Length; i++)
        {
            var bounds = gunMeshes[i].sharedMesh.bounds;
            gunVertices[i] = new Vector3[8];
            for (int j = 0; j < 8; j++)
                gunVertices[i][j] = bounds.center + Vector3.Scale(bounds.extents,
                    new Vector3((j & 1) == 0 ? -1 : 1, (j & 2) == 0 ? -1 : 1, (j & 4) == 0 ? -1 : 1));
        }
        RememberPose();
    }
    void OnEnable() { if (health != null) health.died.AddListener(BeginDeath); }
    void OnDisable()
    {
        if (health != null) health.died.RemoveListener(BeginDeath);
        if (Started && !Finished) HoldPose();
    }
    void BeginDeath()
    {
        if (Started || health == null || !health.IsDead || !CanPlay) return;
        Started = true; PlayCount++; startedAt = Time.timeAsDouble;
        // No wait, pose sampling or graph construction inside the health event.
        // HUD/StageManager listeners run in this same damage call.
    }
    void RememberPose()
    {
        if (bones == null) return;
        for (int i = 0; i < bones.Length; i++) { lastPositions[i] = bones[i].localPosition; lastRotations[i] = bones[i].localRotation; }
    }
    void CreateGraph()
    {
        animator.applyRootMotion = false;
        animator.keepAnimatorStateOnDisable = true;
        animator.writeDefaultValuesOnDisable = false;
        animator.enabled = true; animator.speed = 1;
        graph = PlayableGraph.Create("Enemy death"); graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
        clip = AnimationClipPlayable.Create(graph, deathClip);
        var output = AnimationPlayableOutput.Create(graph, "Full body death", animator); output.SetSourcePlayable(clip);graph.Play();
        baked = new Mesh { name = "Death floor probe" };
        groundY = transform.position.y - .05f;
        int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * .5f, Vector3.down, groundHits, 2, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float best = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = groundHits[i];
            if (hit.normal.y < .5f || hit.point.y > transform.position.y + .15f ||
                hit.collider.GetComponentInParent<EnemyHealth>() != null || hit.collider.GetComponentInParent<PlayerHealth>() != null) continue;
            best = Mathf.Max(best, hit.point.y);
        }
        if (!float.IsNegativeInfinity(best)) groundY = best;
    }
    void LateUpdate()
    {
        if (!Started) { if (health != null && !health.IsDead) RememberPose(); return; }
        if (Finished || !CanPlay) return;
        if (!graph.IsValid()) CreateGraph();
        float time = Mathf.Min((float)(Time.timeAsDouble - startedAt), deathClip.length);
        visualRoot.localPosition = baseVisualPosition;
        clip.SetTime(time); graph.Evaluate(0);
        float blend = entryBlend > 0 ? Mathf.SmoothStep(0, 1, time / entryBlend) : 1;
        if (blend < 1)
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i].localPosition = Vector3.Lerp(lastPositions[i], bones[i].localPosition, blend);
                bones[i].localRotation = Quaternion.Slerp(lastRotations[i], bones[i].localRotation, blend);
            }
        AlignFloor();
        if (time >= deathClip.length) HoldPose();
    }
    void AlignFloor()
    {
        body.BakeMesh(baked); baked.GetVertices(vertices);
        float bodyMin = float.PositiveInfinity, gunMin = float.PositiveInfinity;
        foreach (var v in vertices) bodyMin = Mathf.Min(bodyMin, body.transform.TransformPoint(v).y);
        for (int i = 0; i < gunMeshes.Length; i++)
            foreach (var v in gunVertices[i]) gunMin = Mathf.Min(gunMin, gunMeshes[i].transform.TransformPoint(v).y);
        VisualLift = Mathf.Max(0, groundY + .002f - Mathf.Min(bodyMin, gunMin));
        visualRoot.position += Vector3.up * VisualLift;
        BodyClearance = bodyMin + VisualLift - groundY;
        GunClearance = gunMin + VisualLift - groundY;
    }
    void HoldPose()
    {
        if (graph.IsValid()) graph.Stop();
        if (animator != null)
        {
            animator.keepAnimatorStateOnDisable = true;
            animator.writeDefaultValuesOnDisable = false;
            animator.speed = 0; animator.enabled = false;
        }
        Finished = true;
    }
    void OnDestroy()
    {
        if (graph.IsValid()) graph.Destroy();
        if (baked != null) Destroy(baked);
    }
}
