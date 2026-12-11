using UnityEngine;

// Visual two-hand hold only, after Animator evaluation and locomotion's floor correction.
// Never changes AI aiming, the gameplay muzzle, rays, tracers or the lower-body pose.
[DefaultExecutionOrder(220), DisallowMultipleComponent]
public sealed class EnemyPistolPose : MonoBehaviour
{
    public Animator animator;
    public Transform weaponSocket;
    public Transform leftHandGrip;
    public Transform visualMuzzle;
    public Vector3 rightWristFromChest = new Vector3(.06f, .10f, .36f);
    public Vector3 rightElbowFromChest = new Vector3(.40f, -.23f, .04f);
    public Vector3 leftElbowFromChest = new Vector3(-.38f, -.23f, .07f);
    public Vector3 rightHandEuler = new Vector3(85,180,180);
    public Vector3 leftHandEuler = new Vector3(95,0,-25);
    [Range(-90,90)] public float leftPalmRoll = 65;
    [Range(10,60)] public float maximumWristBend = 45;
    public float RightReachError { get; private set; }
    public float LeftReachError { get; private set; }
    public float RightWristBend { get; private set; }
    public float LeftWristBend { get; private set; }

    EnemyHealth health;
    EnemyPistolAnimation shooting;
    Transform chest, rightUpper, rightLower, rightHand, leftUpper, leftLower, leftHand;

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        shooting = GetComponent<EnemyPistolAnimation>();
        if (animator == null || !animator.isHuman || health == null) { enabled = false; return; }
        chest = animator.GetBoneTransform(HumanBodyBones.Chest);
        rightUpper = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        rightLower = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
        leftUpper = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        leftLower = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if (!chest || !rightUpper || !rightLower || !rightHand || !leftUpper || !leftLower || !leftHand || !weaponSocket || !leftHandGrip || !visualMuzzle) enabled = false;
    }

    void LateUpdate()
    {
        // Locomotion preserves the final corpse pose. Do not continue solving dead arms.
        if (health.IsDead || !animator.enabled) return;
        var frame = transform.rotation;
        var offset = shooting != null ? shooting.HandOffset : Vector3.zero;
        var recoil = shooting != null ? shooting.HandRotation : Quaternion.identity;
        var rightHint = shooting != null ? shooting.RightElbowOffset : Vector3.zero;
        var leftHint = shooting != null ? shooting.LeftElbowOffset : Vector3.zero;
        var wrist = chest.position + frame * (rightWristFromChest + offset);
        var rightRotation = frame * recoil * Quaternion.Euler(rightHandEuler);
        SolveArm(rightUpper, rightLower, rightHand, wrist, chest.position + frame * (rightElbowFromChest + rightHint), rightRotation * Vector3.up);
        rightHand.rotation = LimitWrist(rightRotation, rightHand.position - rightLower.position);
        RightReachError = Vector3.Distance(rightHand.position, wrist);
        RightWristBend = Vector3.Angle(rightHand.up, rightHand.position - rightLower.position);

        // The socket follows the solved right hand before the left target is read.
        var support = leftHandGrip.position;
        var leftRotation = frame * recoil * Quaternion.Euler(leftHandEuler) * Quaternion.AngleAxis(leftPalmRoll, Vector3.up);
        SolveArm(leftUpper, leftLower, leftHand, support, chest.position + frame * (leftElbowFromChest + leftHint), leftRotation * Vector3.up);
        leftHand.rotation = LimitWrist(leftRotation, leftHand.position - leftLower.position);
        LeftReachError = Vector3.Distance(leftHand.position, support);
        LeftWristBend = Vector3.Angle(leftHand.up, leftHand.position - leftLower.position);
    }

    Quaternion LimitWrist(Quaternion desired, Vector3 forearm)
    {
        var fingers = Vector3.RotateTowards(forearm.normalized, desired * Vector3.up, maximumWristBend * Mathf.Deg2Rad, 0);
        return Quaternion.FromToRotation(desired * Vector3.up, fingers) * desired;
    }

    void SolveArm(Transform upper, Transform lower, Transform hand, Vector3 target, Vector3 hint, Vector3 handDirection)
    {
        var origin = upper.position;
        float a = Vector3.Distance(origin, lower.position), b = Vector3.Distance(lower.position, hand.position);
        var delta = target - origin;
        if (a < .0001f || b < .0001f || delta.sqrMagnitude < .000001f) return;
        var direction = delta.normalized;
        float distance = Mathf.Clamp(delta.magnitude, Mathf.Abs(a-b)+.001f, a+b-.01f);
        var bend = Vector3.ProjectOnPlane(hint-origin, direction).normalized;
        if (bend.sqrMagnitude < .001f) bend = Vector3.ProjectOnPlane(upper.right, direction).normalized;
        float along = (a*a+distance*distance-b*b)/(2*distance);
        float height = Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        // Preserve the elbow hint whenever possible. If the running shoulder pose would
        // over-flex the wrist, swivel the elbow around its reach circle before limiting the wrist.
        var bestBend = Vector3.ProjectOnPlane(-handDirection, direction).normalized;
        var end = origin + direction*distance;
        if (bestBend.sqrMagnitude > .001f && Vector3.Angle(end-(origin+direction*along+bend*height),handDirection)>maximumWristBend-3)
        {
            float lo=0,hi=1;
            for(int i=0;i<10;i++)
            {
                float mid=(lo+hi)*.5f;
                var candidate=Vector3.Slerp(bend,bestBend,mid).normalized;
                if(Vector3.Angle(end-(origin+direction*along+candidate*height),handDirection)>maximumWristBend-3)lo=mid;
                else hi=mid;
            }
            bend=Vector3.Slerp(bend,bestBend,hi).normalized;
        }
        var elbow = origin + direction*along + bend*height;
        upper.rotation = Quaternion.FromToRotation(lower.position-origin, elbow-origin)*upper.rotation;
        lower.rotation = Quaternion.FromToRotation(hand.position-lower.position, origin+direction*distance-lower.position)*lower.rotation;
    }
}
