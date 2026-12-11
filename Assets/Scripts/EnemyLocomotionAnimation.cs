using UnityEngine;
using UnityEngine.AI;

// Presentation only. The AI and NavMeshAgent remain the sole movement/rotation owners.
[DefaultExecutionOrder(100), DisallowMultipleComponent]
[RequireComponent(typeof(EnemyAI), typeof(EnemyHealth), typeof(NavMeshAgent))]
public sealed class EnemyLocomotionAnimation : MonoBehaviour
{
    public Animator animator;
    [Min(.1f)] public float walkReferenceSpeed = 2.01f;
    [Min(.1f)] public float runReferenceSpeed = 4.02f;
    public float ActualSpeed { get; private set; }
    public int Gait { get; private set; } // 0 Idle, 1 Walk, 2 Run
    public float GroundCorrection { get; private set; }
    [System.Serializable]
    public struct SolePoint
    {
        public int bone0, bone1;
        public Vector3 local0, local1;
        public float weight0, weight1;
    }
    // Authored from the existing shoe skin once in the editor; no readable mesh or BakeMesh at runtime.
    [HideInInspector] public Transform[] skinBones;
    [HideInInspector] public SolePoint[] solePoints;

    EnemyAI ai;
    EnemyHealth health;
    EnemyDeathAnimation deathAnimation;
    NavMeshAgent agent;
    Vector3 previousPosition;
    bool frozen;
    Transform hips;
    Matrix4x4[] boneMatrices;
    readonly RaycastHit[] groundHits = new RaycastHit[16];
    static readonly int GaitParameter = Animator.StringToHash("Gait");
    static readonly int WalkRate = Animator.StringToHash("WalkRate");
    static readonly int RunRate = Animator.StringToHash("RunRate");

    void Awake()
    {
        ai = GetComponent<EnemyAI>();
        health = GetComponent<EnemyHealth>();
        deathAnimation = GetComponent<EnemyDeathAnimation>();
        agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null) return;
        animator.applyRootMotion = false;
        animator.keepAnimatorStateOnDisable = true;
        animator.writeDefaultValuesOnDisable = false;
        if (animator.isHuman) hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        if (skinBones != null) boneMatrices = new Matrix4x4[skinBones.Length];
    }

    void OnEnable()
    {
        previousPosition = transform.position;
        health.died.AddListener(Freeze);
        frozen = false;
        if (health.IsDead) { Freeze(); return; }
        if (animator != null) { animator.enabled = true; animator.speed = 1; }
    }

    void Update()
    {
        var delta = Vector3.ProjectOnPlane(transform.position - previousPosition, Vector3.up);
        previousPosition = transform.position;
        if (frozen || animator == null || animator.runtimeAnimatorController == null) return;
        if (health.IsDead) { Freeze(); return; }

        // A chase state alone is not movement: blocked paths, search waits and attacks idle.
        ActualSpeed = 0;
        if (ai.isActiveAndEnabled && agent.enabled && agent.isOnNavMesh && !agent.isStopped && Time.deltaTime > 0)
        {
            float measured = delta.magnitude / Time.deltaTime;
            float navSpeed = Vector3.ProjectOnPlane(agent.velocity, Vector3.up).magnitude;
            // Warp/teleport displacement must not create a locomotion pulse.
            if (measured <= Mathf.Max(1, agent.speed) * 2 + .1f)
                ActualSpeed = Mathf.Min(measured, navSpeed);
        }

        // Hysteresis avoids flickering while the agent accelerates, brakes or avoids a peer.
        float movingThreshold = Gait == 0 ? .10f : .05f;
        if (ActualSpeed < movingThreshold) Gait = 0;
        else if (ActualSpeed > (Gait == 2 ? 1.8f : 2.1f)) Gait = 2;
        else Gait = 1;

        animator.SetInteger(GaitParameter, Gait);
        animator.SetFloat(WalkRate, Mathf.Clamp(ActualSpeed / Mathf.Max(.1f, walkReferenceSpeed), .15f, 1.5f));
        animator.SetFloat(RunRate, Mathf.Clamp(ActualSpeed / Mathf.Max(.1f, runReferenceSpeed), .15f, 1.5f));
    }

    void LateUpdate()
    {
        GroundCorrection = 0;
        if (frozen || animator == null || !animator.enabled || hips == null || solePoints == null || solePoints.Length == 0) return;
        int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * .2f, Vector3.down, groundHits, .5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        float groundY = float.NegativeInfinity;
        for (int i = 0; i < count; i++)
        {
            var hit = groundHits[i];
            if (hit.transform.IsChildOf(transform) || hit.normal.y < .7f || hit.point.y > transform.position.y + .05f) continue;
            groundY = Mathf.Max(groundY, hit.point.y);
        }
        if (!float.IsFinite(groundY)) return;
        float minimum = float.PositiveInfinity;
        for (int i = 0; i < skinBones.Length; i++) boneMatrices[i] = skinBones[i].localToWorldMatrix;
        foreach (var point in solePoints)
        {
            var world = boneMatrices[point.bone0].MultiplyPoint3x4(point.local0) * point.weight0;
            if (point.weight1 > 0) world += boneMatrices[point.bone1].MultiplyPoint3x4(point.local1) * point.weight1;
            minimum = Mathf.Min(minimum, world.y);
        }
        // Idle/Walk have a supporting foot. Run retains its authored aerial phase;
        // compensate only the existing NavMesh-to-floor offset and any penetration.
        float baseline = groundY - (transform.position.y - .05f);
        float runWeight = 0;
        if (animator.GetCurrentAnimatorStateInfo(0).IsName("Run")) runWeight = 1;
        if (animator.IsInTransition(0))
        {
            float next = animator.GetNextAnimatorStateInfo(0).IsName("Run") ? 1 : 0;
            runWeight = Mathf.Lerp(runWeight, next, Mathf.Clamp01(animator.GetAnimatorTransitionInfo(0).normalizedTime));
        }
        float support = groundY + .001f - minimum;
        float flight = Mathf.Max(baseline, support);
        GroundCorrection = Mathf.Clamp(Mathf.Lerp(support, flight, runWeight), -.06f, .03f);
        hips.position += Vector3.up * GroundCorrection;
    }

    void Freeze()
    {
        frozen = true; ActualSpeed = 0; Gait = 0;
        if (animator == null) return;
        // A configured death presentation owns the Animator after lethal damage.
        // Legacy enemies still preserve their current pose immediately.
        if (health != null && health.IsDead && deathAnimation != null && deathAnimation.CanPlay) return;
        animator.speed = 0;
        animator.enabled = false;
    }

    void OnDisable()
    {
        if (health != null) health.died.RemoveListener(Freeze);
        Freeze();
    }
}
