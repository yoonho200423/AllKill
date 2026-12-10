using UnityEngine;

/// <summary>Clip-driven upper-body actions. Gameplay timers remain owned by PlayerWeapon.</summary>
[DefaultExecutionOrder(150), DisallowMultipleComponent]
public sealed class PlayerRifleAnimation : MonoBehaviour
{
    public PlayerWeapon weapon;
    public RifleActionMotion shooting;
    public RifleActionMotion reloading;
    public enum ActionState { Hold, Shoot, Reload }
    public ActionState State { get; private set; }
    public float ReloadProgress { get; private set; }
    public float LeftGripWeight { get; private set; } = 1;
    public Vector3 RightOffset { get; private set; }
    public Quaternion RightRotation { get; private set; } = Quaternion.identity;
    public Vector3 LeftOffset { get; private set; }
    public Vector3 LeftElbowOffset { get; private set; }
    public Quaternion LeftRotation { get; private set; } = Quaternion.identity;
    public int ShotAnimationStarts { get; private set; }
    public int ReloadAnimationStarts { get; private set; }
    double shotTime = double.NegativeInfinity;

    void OnEnable()
    {
        if (!weapon) weapon = GetComponent<PlayerWeapon>();
        if (!weapon) return;
        weapon.ShotFired += OnShot;
        weapon.reloadStarted.AddListener(OnReload);
    }
    void OnDisable()
    {
        if (weapon) { weapon.ShotFired -= OnShot; weapon.reloadStarted.RemoveListener(OnReload); }
        shotTime = double.NegativeInfinity;
        ResetPose();
    }
    void OnShot(PlayerWeapon.ShotRecord shot)
    {
        if (!weapon.isActiveAndEnabled || weapon.IsReloading) return;
        // Queue the reaction for the next evaluation. Never move the already-fired
        // muzzle from a ShotFired callback in the current rendering frame.
        shotTime = Time.timeAsDouble;
        ShotAnimationStarts++;
    }
    void OnReload()
    {
        shotTime = double.NegativeInfinity;
        ReloadAnimationStarts++;
    }
    void ResetPose()
    {
        State = ActionState.Hold; ReloadProgress = 0; LeftGripWeight = 1;
        RightOffset = LeftOffset = LeftElbowOffset = Vector3.zero;
        RightRotation = LeftRotation = Quaternion.identity;
    }
    void Update()
    {
        ResetPose();
        if (!weapon || !weapon.isActiveAndEnabled)
        { shotTime = double.NegativeInfinity; return; }
        if (weapon.IsReloading && reloading)
        {
            State = ActionState.Reload;
            ReloadProgress = Mathf.Clamp01(1 - weapon.ReloadRemainingFraction);
            float weight = Mathf.SmoothStep(0, 1, ReloadProgress / .08f) *
                           Mathf.SmoothStep(0, 1, (1 - ReloadProgress) / .15f);
            LeftGripWeight = 1 - weight;
            var reference = reloading.Evaluate(0);
            var sample = reloading.Evaluate(ReloadProgress);
            RightOffset = Vector3.ClampMagnitude(sample.right - reference.right, .12f) * (.35f * weight);
            RightRotation = Quaternion.Slerp(Quaternion.identity,
                Quaternion.RotateTowards(Quaternion.identity, sample.rightRotation * Quaternion.Inverse(reference.rightRotation), 15), weight);
            LeftOffset = ((sample.left - sample.right) - (reference.left - reference.right)) * (.7f * weight);
            LeftElbowOffset = ((sample.leftElbow - sample.right) - (reference.leftElbow - reference.right)) * (.7f * weight);
            LeftRotation = Quaternion.Slerp(Quaternion.identity, sample.leftRotation * Quaternion.Inverse(reference.leftRotation), weight);
            return;
        }
        float duration = weapon.stats != null && weapon.stats.fireRate > 0 ? 1 / weapon.stats.fireRate : .2f;
        float phase = (float)((Time.timeAsDouble - shotTime) / duration);
        if (!shooting || phase < 0 || phase >= 1) return;
        State = ActionState.Shoot;
        var start = shooting.Evaluate(0);
        var recoil = shooting.Evaluate(phase);
        RightOffset = Vector3.ClampMagnitude(recoil.right - start.right, .055f);
        RightRotation = Quaternion.RotateTowards(Quaternion.identity, recoil.rightRotation * Quaternion.Inverse(start.rightRotation), 6);
    }
}
