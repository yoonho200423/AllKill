using UnityEngine;

/// <summary>Presentation-only rifle hold, evaluated after locomotion and weapon aiming.</summary>
[DefaultExecutionOrder(200), DisallowMultipleComponent]
public sealed class PlayerRiflePose : MonoBehaviour
{
    public Animator animator;
    public PlayerWeapon weapon;
    public Transform weaponSocket;
    public Transform leftHandGrip;
    public Transform visualMuzzle;
    public Vector3 rightWristPosition = new Vector3(.12f, 1.34f, .05f);
    public Vector3 rightElbowHint = new Vector3(.46f, 1.02f, -.12f);
    public Vector3 leftElbowHint = new Vector3(-.36f, 1.03f, .1f);
    public Vector3 rightHandEuler = new Vector3(0, 180, 180);
    public Vector3 leftHandEuler = new Vector3(0, 0, -90);

    Transform spine, rightUpper, rightLower, rightHand, leftUpper, leftLower, leftHand;
    Quaternion spineRest;
    Transform[] upperBody;
    Quaternion[] upperBodyRest;
    int evaluatedFrame = -1;
    PlayerRifleAnimation actions;

    void Awake()
    {
        actions = GetComponent<PlayerRifleAnimation>();
        if (animator == null || !animator.isHuman) { enabled = false; return; }
        spine = animator.GetBoneTransform(HumanBodyBones.Spine);
        rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        rightLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        leftLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if (!spine || !rightUpper || !rightLower || !rightHand || !leftUpper || !leftLower || !leftHand || !weaponSocket || !leftHandGrip)
        { enabled = false; return; }
        spineRest = Quaternion.Inverse(transform.rotation) * spine.rotation;
        var chain = new System.Collections.Generic.List<Transform>();
        foreach (var bone in spine.GetComponentsInChildren<Transform>())
            if (bone != spine && !bone.IsChildOf(rightUpper) && !bone.IsChildOf(leftUpper)) chain.Add(bone);
        upperBody = chain.ToArray();
        upperBodyRest = new Quaternion[upperBody.Length];
        for (int i = 0; i < upperBody.Length; i++) upperBodyRest[i] = upperBody[i].localRotation;
    }

    void LateUpdate()
    {
        // The weapon finalizes this pose before hitscan. Do not move its muzzle
        // again later in the same frame. Keep posing when firing is disabled/dead.
        if (evaluatedFrame != Time.frameCount) EvaluatePose();
    }

    public void EvaluatePose()
    {
        if (!isActiveAndEnabled || spine == null) return;
        evaluatedFrame = Time.frameCount;
        // Never move the model root, hips, or legs.
        spine.rotation = transform.rotation * spineRest;
        // Remove locomotion's compensating neck/shoulder turns from the held upper-body pose.
        for (int i = 0; i < upperBody.Length; i++) upperBody[i].localRotation = upperBodyRest[i];
        var frame = transform.rotation;
        var pitchRotation = Quaternion.identity;
        float downwardAim = 0;
        if (weapon != null && weapon.aimPivot != null)
        {
            var direction = transform.InverseTransformDirection(weapon.aimPivot.forward);
            var pitch = -Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude) * Mathf.Rad2Deg;
            pitchRotation = Quaternion.Euler(pitch, 0, 0);
            downwardAim = Mathf.Clamp01(pitch / 65f);
            frame *= pitchRotation;
        }
        var shoulderPivot = new Vector3(rightWristPosition.x, 1.38f, 0);
        // Keep the hands and stock clear of the vest when looking steeply down.
        var clearance = new Vector3(0, .06f, .18f) * downwardAim;
        var wrist = transform.TransformPoint(shoulderPivot + pitchRotation * (rightWristPosition - shoulderPivot) + clearance);
        if (actions != null) wrist += frame * actions.RightOffset;
        SolveArm(rightUpper, rightLower, rightHand, wrist, transform.TransformPoint(rightElbowHint));
        rightHand.rotation = frame * (actions != null ? actions.RightRotation : Quaternion.identity) * Quaternion.Euler(rightHandEuler);
        // Right hand is solved first, so the left target is the rifle's current-frame pose.
        var leftTarget = leftHandGrip.position;
        var elbowHint = transform.TransformPoint(leftElbowHint);
        if (actions != null)
        {
            leftTarget += frame * actions.LeftOffset;
            elbowHint += frame * actions.LeftElbowOffset;
            // Adapt the imported magazine/pouch reach to this vest without changing
            // the rifle attachment. Grip weight returns smoothly at both clip ends.
            var local = transform.InverseTransformPoint(leftTarget);
            local.z = Mathf.Lerp(local.z, Mathf.Max(local.z, .19f), 1 - actions.LeftGripWeight);
            leftTarget = transform.TransformPoint(local);
        }
        SolveArm(leftUpper, leftLower, leftHand, leftTarget, elbowHint);
        var handRotation = frame * (actions != null ? actions.LeftRotation : Quaternion.identity) * Quaternion.Euler(leftHandEuler);
        if (actions != null && actions.LeftGripWeight < 1)
        {
            // This character has a rigid mitten rather than articulated fingers.
            // Retain the clip's wrist roll but limit flexion relative to the solved forearm.
            var forearm = (leftHand.position - leftLower.position).normalized;
            var fingers = Vector3.RotateTowards(forearm, handRotation * Vector3.up, 35 * Mathf.Deg2Rad, 0);
            var limited = Quaternion.FromToRotation(handRotation * Vector3.up, fingers) * handRotation;
            handRotation = Quaternion.Slerp(handRotation, limited, 1 - actions.LeftGripWeight);
        }
        leftHand.rotation = handRotation;
    }

    static void SolveArm(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 hint)
    {
        var origin = upper.position;
        var a = Vector3.Distance(origin, lower.position);
        var b = Vector3.Distance(lower.position, hand.position);
        var delta = target - origin;
        if (a < .0001f || b < .0001f || delta.sqrMagnitude < .000001f) return;
        var direction = delta.normalized;
        // Clamp reach and retain a bent elbow instead of stretching bones or moving the wrist.
        var distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .001f, a + b - .005f);
        var bend = Vector3.ProjectOnPlane(hint - origin, direction).normalized;
        if (bend.sqrMagnitude < .001f) bend = Vector3.ProjectOnPlane(upper.up, direction).normalized;
        var along = (a * a + distance * distance - b * b) / (2 * distance);
        var elbow = origin + direction * along + bend * Mathf.Sqrt(Mathf.Max(0, a * a - along * along));
        upper.rotation = Quaternion.FromToRotation(lower.position - origin, elbow - origin) * upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position - lower.position, origin + direction * distance - lower.position) * lower.rotation;
    }
}
