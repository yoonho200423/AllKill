using UnityEngine;

// Animator/floor correction -> visual hit (180) -> existing pistol IK (220) -> shot (300).
// No root, locomotion, health, AI timer or weapon writes.
[DefaultExecutionOrder(180), DisallowMultipleComponent, RequireComponent(typeof(EnemyHealth))]
public sealed class EnemyHitAnimation : MonoBehaviour
{
    public Animator animator;
    public EnemyHitMotion motion;
    [Range(0, 1)] public float headWeight = .8f;
    public int DamageRequests { get; private set; }
    public int ReactionStarts { get; private set; }
    public int CoalescedRequests { get; private set; }
    public float ChestAngle { get; private set; }
    public float NeckAngle { get; private set; }
    public float HeadAngle { get; private set; }
    public bool AttackTorsoLocked => ai != null && ai.State == EnemyAI.AIState.Attack;
    public bool IsReacting => CanReact && motion != null && Time.timeAsDouble - started < motion.duration;
    EnemyHealth health;
    EnemyAI ai;
    StageManager stage;
    Transform chest, neck, head;
    double started = double.NegativeInfinity;
    bool CanReact => isActiveAndEnabled && health != null && health.isActiveAndEnabled && !health.IsDead &&
        animator != null && animator.enabled && (stage == null || stage.IsPlaying);

    void Awake()
    {
        health = GetComponent<EnemyHealth>(); ai = GetComponent<EnemyAI>();
        stage = FindAnyObjectByType<StageManager>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (animator == null || !animator.isHuman) { enabled = false; return; }
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (chest == null || neck == null || head == null) enabled = false;
    }
    void OnEnable()
    {
        health.SurvivedDamage += OnDamage;
        health.died.AddListener(ResetReaction);
        if (ai != null) ai.AttackStopped += ResetReaction;
    }
    void OnDisable()
    {
        if (health != null) { health.SurvivedDamage -= OnDamage; health.died.RemoveListener(ResetReaction); }
        if (ai != null) ai.AttackStopped -= ResetReaction;
        ResetReaction();
    }
    void OnDamage(DamageInfo damage)
    {
        if (!CanReact || motion == null || motion.sourceClip == null || motion.duration <= 0) return;
        DamageRequests++;
        // Do not stack, restart or queue a second jolt during this clip. Damage is
        // already committed by EnemyHealth; this gate limits presentation only.
        if (IsReacting) { CoalescedRequests++; return; }
        started = Time.timeAsDouble; ReactionStarts++;
    }
    void ResetReaction()
    {
        started = double.NegativeInfinity;
        ChestAngle = NeckAngle = HeadAngle = 0;
    }
    void LateUpdate()
    {
        ChestAngle = NeckAngle = HeadAngle = 0;
        if (!CanReact) { ResetReaction(); return; }
        if (!IsReacting) return;
        var pose = motion.Evaluate((float)(Time.timeAsDouble - started));
        // Attack keeps the entire gun-bearing torso/arm chain exactly as before.
        // Neck/head remain visible and cannot move the right-hand weapon socket.
        var torso = AttackTorsoLocked ? Quaternion.identity : Quaternion.RotateTowards(Quaternion.identity, pose.chest, 3);
        var neckDelta = Quaternion.RotateTowards(Quaternion.identity, pose.neck, 4);
        var headDelta = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Slerp(Quaternion.identity, pose.head, headWeight), 11);
        if (!AttackTorsoLocked) chest.localRotation *= torso;
        neck.localRotation *= neckDelta;
        head.localRotation *= headDelta;
        ChestAngle = Quaternion.Angle(Quaternion.identity, torso);
        NeckAngle = Quaternion.Angle(Quaternion.identity, neckDelta);
        HeadAngle = Quaternion.Angle(Quaternion.identity, headDelta);
    }
}
