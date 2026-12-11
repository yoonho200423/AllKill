using UnityEngine;

// Reaction only: AI owns firing. Update prepares offsets for the single pose solve at 220.
[DefaultExecutionOrder(150), DisallowMultipleComponent, RequireComponent(typeof(EnemyAI))]
public sealed class EnemyPistolAnimation : MonoBehaviour
{
    public EnemyPistolMotion shooting;
    [Range(0, 1)] public float strength = .75f;
    public int AnimationStarts { get; private set; }
    public int LastReactionFrame { get; private set; } = -1;
    public bool IsRecoiling => CanAnimate && active;
    public Vector3 HandOffset => CanAnimate ? sample.hand : Vector3.zero;
    public Vector3 RightElbowOffset => CanAnimate ? sample.rightElbow : Vector3.zero;
    public Vector3 LeftElbowOffset => CanAnimate ? sample.leftElbow : Vector3.zero;
    public Quaternion HandRotation => CanAnimate ? sample.rotation : Quaternion.identity;
    EnemyAI ai;
    EnemyHealth health;
    double shotTime = double.NegativeInfinity;
    int shotFrame = -1;
    bool active;
    EnemyPistolMotion.Sample sample;
    bool CanAnimate => isActiveAndEnabled && ai != null && ai.isActiveAndEnabled && health != null && !health.IsDead;

    void Awake() { ai = GetComponent<EnemyAI>(); health = GetComponent<EnemyHealth>(); ResetMotion(); }
    void OnEnable()
    {
        if (ai == null) ai = GetComponent<EnemyAI>();
        if (health == null) health = GetComponent<EnemyHealth>();
        ai.ShotDischarged += OnShot;
        ai.AttackStopped += ResetMotion;
        health.died.AddListener(ResetMotion);
    }
    void OnDisable()
    {
        if (ai != null) { ai.ShotDischarged -= OnShot; ai.AttackStopped -= ResetMotion; }
        if (health != null) health.died.RemoveListener(ResetMotion);
        ResetMotion();
    }
    void OnShot(double time)
    {
        if (!CanAnimate || shooting == null || shooting.sourceClip == null) return;
        // Do not evaluate IK, alter offsets or move the fired muzzle in this callback.
        shotTime = time; shotFrame = Time.frameCount; AnimationStarts++;
    }
    void ResetMotion()
    {
        shotTime = double.NegativeInfinity; shotFrame = -1; active = false;
        sample = new EnemyPistolMotion.Sample { rotation = Quaternion.identity };
    }
    void Update()
    {
        if (!CanAnimate || shooting == null || shooting.sourceClip == null) { ResetMotion(); return; }
        sample = new EnemyPistolMotion.Sample { rotation = Quaternion.identity };
        active = false;
        float time = (float)(Time.timeAsDouble - shotTime);
        if (Time.frameCount <= shotFrame || time < 0 || time >= shooting.duration) return;
        sample = shooting.Evaluate(time);
        sample.hand *= strength; sample.rightElbow *= strength; sample.leftElbow *= strength;
        sample.rotation = Quaternion.Slerp(Quaternion.identity, sample.rotation, strength);
        active = true; LastReactionFrame = Time.frameCount;
    }
}
