using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
public sealed class PlayerMovement : MonoBehaviour
{
    public PlayerStats stats;
    public InputActionAsset inputActions;
    public Transform movementCamera;
    public AllKillCameraRig cameraRig;
    [SerializeField] private bool isAiming;
    public bool IsAiming => isAiming;
    public bool IsSprinting { get; private set; }
    public InputActionAsset RuntimeInputs => ownedInputs;
    public float HorizontalSpeed => speed;
    public float VerticalSpeed => verticalSpeed;
    private CharacterController controller;
    private InputActionAsset ownedInputs;
    private InputAction move, sprint;
    private float speed, verticalSpeed, targetSpeed, speedRate;
    private Vector3 lastDirection;
    private bool weaponFiring, weaponFacing;

    public void SetWeaponIntent(bool firing, bool faceTarget)
    {
        weaponFiring = firing;
        weaponFacing = faceTarget;
    }

    // Called once after the camera resolves its current-frame pose. Rotation stays
    // owned here; weapon aiming and movement must never both rotate in one frame.
    public void RotateForWeapon(Vector3 direction)
    {
        if (!weaponFacing || stats == null) return;
        RotateFacing(Vector3.ProjectOnPlane(direction, Vector3.up));
    }
    private void RotateFacing(Vector3 facing)
    {
        if (facing.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(facing, Vector3.up), Mathf.Max(0, stats.rotationSpeed) * Time.deltaTime);
    }

    // Weapon/gameplay state calls this in either camera view. No mouse binding.
    public void SetAiming(bool value) => isAiming = value;

    private void Awake() => controller = GetComponent<CharacterController>();
    private void OnEnable()
    {
        if (stats == null || inputActions == null || GetComponent<Rigidbody>() != null)
        {
            Debug.LogError("PlayerMovement needs PlayerStats/InputActions and must not share a Rigidbody.", this);
            enabled = false;
            return;
        }
        // Clone once per component lifetime; re-enabling reuses the same instance.
        if (ownedInputs == null) ownedInputs = Instantiate(inputActions);
        move = ownedInputs.FindAction("Player/Move");
        sprint = ownedInputs.FindAction("Player/Sprint");
        if (move == null || sprint == null)
        {
            Debug.LogError("PlayerMovement requires Player/Move and Player/Sprint actions.", this);
            enabled = false;
            return;
        }
        move.Enable();
        sprint.Enable(); // Jump and unrelated actions are never enabled here.
        if (movementCamera == null && Camera.main != null) movementCamera = Camera.main.transform;
        if (cameraRig == null && movementCamera != null) cameraRig = movementCamera.GetComponent<AllKillCameraRig>();
        if (cameraRig != null) cameraRig.BindInputs(ownedInputs);
    }
    private void OnDisable()
    {
        if (cameraRig != null) cameraRig.UnbindInputs(ownedInputs);
        if (ownedInputs != null) ownedInputs.Disable();
        speed = verticalSpeed = targetSpeed = speedRate = 0;
    }
    private void OnDestroy()
    {
        if (ownedInputs != null) Destroy(ownedInputs);
    }

    public static Vector3 HorizontalForward(Transform reference)
    {
        if (reference == null) return Vector3.forward;
        var forward = Vector3.ProjectOnPlane(reference.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            forward = Vector3.Cross(reference.right, Vector3.up);
        return forward.normalized;
    }

    private void Update()
    {
        if (PauseMenu.IsPaused) return;
        if (stats == null || !controller.enabled) return;
        var dt = Time.deltaTime;
        var input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
        // Use the displayed camera heading, including the current Q rotation interpolation.
        var forward = cameraRig != null ? cameraRig.PlanarForward : HorizontalForward(movementCamera);
        var direction = forward * input.y + Vector3.Cross(Vector3.up, forward) * input.x;
        var moving = input.sqrMagnitude > 0.0001f;
        // Firing is not an aim state. It keeps walk speed and independently blocks
        // sprint so the run-while-firing policy can be changed without touching aim.
        IsSprinting = moving && !IsAiming && !weaponFiring && sprint.IsPressed();
        var desired = moving ? (IsAiming ? stats.aimMoveSpeed : IsSprinting ? stats.runSpeed : stats.walkSpeed) * input.magnitude : 0;
        UpdateSpeed(Mathf.Max(0, desired), dt);
        if (moving) lastDirection = direction.normalized;

        if (!weaponFacing) RotateFacing(IsAiming ? forward : moving && speed > 0 ? lastDirection : Vector3.zero);

        // Gravity is never smoothed. While grounded the vertical speed stays 0 and ground
        // adhesion is a separate, distance-limited snap so walking off a ledge starts the
        // fall from rest, independent of frame rate.
        var grounded = controller.isGrounded && verticalSpeed <= 0;
        if (grounded) verticalSpeed = 0;
        else verticalSpeed += stats.gravity * dt;
        var flags = controller.Move((lastDirection * speed + Vector3.up * verticalSpeed) * dt);
        if (grounded && (flags & CollisionFlags.Below) == 0 && GroundWithin(Mathf.Max(controller.stepOffset, controller.skinWidth)))
            flags |= controller.Move(Vector3.down * Mathf.Max(controller.stepOffset, controller.skinWidth));
        if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0) verticalSpeed = 0;
        if ((flags & CollisionFlags.Below) != 0) verticalSpeed = 0;
    }

    // Linear blend from the current speed to a new target over the configured time.
    // Small target changes in the same direction (analog stick ramps) keep the running
    // rate instead of restarting, so the blend never stretches beyond the configured time.
    private void UpdateSpeed(float desired, float dt)
    {
        if (!Mathf.Approximately(targetSpeed, desired))
        {
            var continuing = speedRate > 0 && !Mathf.Approximately(speed, targetSpeed) && (desired > speed) == (targetSpeed > speed);
            targetSpeed = desired;
            var time = targetSpeed > speed ? stats.accelerationTime : stats.decelerationTime;
            var rate = time <= 0 ? float.PositiveInfinity : Mathf.Abs(targetSpeed - speed) / time;
            speedRate = continuing ? Mathf.Max(speedRate, rate) : rate;
        }
        speed = Mathf.MoveTowards(speed, targetSpeed, speedRate * dt);
    }

    private bool GroundWithin(float distance)
    {
        var scale = transform.lossyScale.y;
        var radius = controller.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
        var bottom = transform.TransformPoint(controller.center) + Vector3.down * Mathf.Max(0, controller.height * scale * 0.5f - radius);
        return Physics.SphereCast(bottom, radius * 0.95f, Vector3.down, out _, distance + controller.skinWidth,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
    }
}
