using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-200)]
[DisallowMultipleComponent, RequireComponent(typeof(Camera))]
public sealed class AllKillCameraRig : MonoBehaviour
{
    public Transform target;
    public CameraStats stats;
    [SerializeField] private bool shoulderView;
    public bool IsShoulderView => shoulderView;
    public float CurrentYaw => yaw;
    public float TargetYaw => targetYaw;
    public float CurrentPitch => pitch;
    public bool ViewChangedThisFrame => viewChangedFrame == Time.frameCount;
    public Vector3 PlanarForward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;
    private Camera viewCamera;
    private readonly RaycastHit[] collisionHits = new RaycastHit[32];
    private float yaw, startYaw, targetYaw, rotationElapsed;
    private float pitch;
    private int viewChangedFrame = -1;
    private Renderer[] playerRenderers;
    private bool[] rendererOriginalState;
    private bool rotating, initialized;
    private InputActionAsset boundInputs;
    private InputAction toggleViewAction, rotateViewAction, pointAction, lookAction;
    private InputAction releaseCursorAction, attackAction;
    private bool cursorReleased, resumeNeedsRelease = true, resultBlocked;
    private CursorLockMode previousLock;
    private bool previousVisible;
    private PlayerHealth targetHealth;
    public bool IsGameOver => targetHealth != null && targetHealth.IsDead;
    public bool GameplayInputAllowed => !resultBlocked && !IsGameOver && !cursorReleased && !resumeNeedsRelease && Application.isFocused && Time.timeScale > 0;
    public bool CursorReleased => cursorReleased;

    private void Awake()
    {
        viewCamera = GetComponent<Camera>();
        previousLock = Cursor.lockState;
        previousVisible = Cursor.visible;
        if (!EnsureInitialized()) Debug.LogError("AllKillCameraRig requires CameraStats.", this);
    }

    // Initializes yaw from stats once; also works when stats are assigned after Awake.
    private bool EnsureInitialized()
    {
        if (initialized) return true;
        if (stats == null) return false;
        yaw = startYaw = targetYaw = stats.initialYaw;
        pitch = stats.shoulderPitch;
        initialized = true;
        return true;
    }

    // Called by the player that owns the input instance (PlayerMovement), so camera and
    // movement share one rebindable action set (Player/ToggleView, RotateView, Point, Look).
    public void BindInputs(InputActionAsset actions)
    {
        boundInputs = actions;
        toggleViewAction = actions != null ? actions.FindAction("Player/ToggleView") : null;
        rotateViewAction = actions != null ? actions.FindAction("Player/RotateView") : null;
        pointAction = actions != null ? actions.FindAction("Player/Point") : null;
        lookAction = actions != null ? actions.FindAction("Player/Look") : null;
        releaseCursorAction = actions != null ? actions.FindAction("Player/ReleaseCursor") : null;
        attackAction = actions != null ? actions.FindAction("Player/Attack") : null;
        if (actions == null) return;
        if (toggleViewAction == null || rotateViewAction == null || pointAction == null || lookAction == null)
            Debug.LogError("AllKillCameraRig requires Player/ToggleView, RotateView, Point and Look actions.", this);
        toggleViewAction?.Enable();
        rotateViewAction?.Enable();
        pointAction?.Enable();
        lookAction?.Enable();
        releaseCursorAction?.Enable();
        attackAction?.Enable();
    }

    public void RestoreAfterPause(bool released) { cursorReleased = released; resumeNeedsRelease = true; ApplyCursor(); }
    private void Update()
    {
        if (PauseMenu.IsPaused || PauseMenu.ResumeFrame == Time.frameCount) return;
        BindHealth();
        if (IsGameOver || resultBlocked) { OnPlayerDied(); return; }
        if (!Application.isFocused || Time.timeScale <= 0 || (releaseCursorAction != null && releaseCursorAction.WasPressedThisFrame()))
            cursorReleased = true;
        else if (cursorReleased && attackAction != null && attackAction.WasPressedThisFrame())
        {
            cursorReleased = false;
            resumeNeedsRelease = true; // The capture click never fires a shot.
        }
        if (resumeNeedsRelease && attackAction != null && !attackAction.IsPressed() &&
            (Mouse.current == null || !Mouse.current.leftButton.isPressed)) resumeNeedsRelease = false;
        ApplyCursor();
    }

    private void ApplyCursor()
    {
        Cursor.lockState = shoulderView && !cursorReleased ? CursorLockMode.Locked : CursorLockMode.None;
        // Gameplay uses its own reticle in both views. Show the OS cursor only
        // while input is explicitly released (Escape/focus loss).
        Cursor.visible = cursorReleased;
    }
    private void OnApplicationFocus(bool focused) { if (!focused) cursorReleased = true; }
    private void OnDisable()
    {
        if (targetHealth != null) targetHealth.died.RemoveListener(OnPlayerDied);
        Cursor.lockState = IsGameOver ? CursorLockMode.None : previousLock;
        Cursor.visible = IsGameOver || previousVisible;
        targetHealth = null;
        RestorePlayerRenderers();
    }

    private void OnEnable() => BindHealth();
    private void BindHealth()
    {
        var health = target != null ? target.GetComponentInParent<PlayerHealth>() : null;
        if (health == targetHealth) return;
        if (targetHealth != null) targetHealth.died.RemoveListener(OnPlayerDied);
        targetHealth = health;
        if (targetHealth != null) targetHealth.died.AddListener(OnPlayerDied);
        if (IsGameOver) OnPlayerDied();
    }
    private void OnPlayerDied()
    {
        cursorReleased = true;
        resumeNeedsRelease = false;
        rotating = false;
        ApplyCursor();
    }
    public void BlockForResult()
    {
        resultBlocked = true;
        OnPlayerDied();
    }

    public void UnbindInputs(InputActionAsset actions)
    {
        if (actions != null && actions == boundInputs) BindInputs(null);
    }

    private void CaptureCursorHeading(Vector2 screenPosition)
    {
        var plane = new Plane(Vector3.up, target.position);
        var ray = viewCamera.ScreenPointToRay(screenPosition);
        if (!plane.Raycast(ray, out var distance)) return;
        var direction = Vector3.ProjectOnPlane(ray.GetPoint(distance) - target.position, Vector3.up);
        // The cursor directly over the player has no horizontal direction.
        if (direction.sqrMagnitude < 0.0001f) return;
        startYaw = yaw;
        targetYaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
        rotationElapsed = 0;
        rotating = true;
    }

    private void LateUpdate()
    {
        if (PauseMenu.IsPaused) return;
        if (target == null || !EnsureInitialized()) return;
        if (GameplayInputAllowed && toggleViewAction != null && toggleViewAction.WasPressedThisFrame())
        {
            shoulderView = !shoulderView;
            viewChangedFrame = Time.frameCount;
            // Preserve the displayed heading and cancel a pending top-view turn.
            rotating = false;
            startYaw = targetYaw = yaw;
            ApplyCursor();
        }
        if (shoulderView)
        {
            // Pointer delta is already per-frame, so no deltaTime scaling.
            if (GameplayInputAllowed && !ViewChangedThisFrame && lookAction != null)
            {
                var delta = lookAction.ReadValue<Vector2>();
                yaw = Mathf.Repeat(yaw + delta.x * stats.mouseSensitivity, 360);
                pitch -= delta.y * stats.mouseSensitivity;
            }
            pitch = Mathf.Clamp(pitch, Mathf.Min(stats.shoulderMinPitch, stats.shoulderMaxPitch), Mathf.Max(stats.shoulderMinPitch, stats.shoulderMaxPitch));
            startYaw = targetYaw = yaw;
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            var pivot = target.position + Vector3.up * stats.shoulderOffset.y;
            var boom = rotation * new Vector3(stats.shoulderOffset.x, 0, stats.shoulderOffset.z);
            transform.SetPositionAndRotation(ResolveShoulderPosition(pivot, boom), rotation);
        }
        else
        {
            if (GameplayInputAllowed && rotateViewAction != null && pointAction != null && rotateViewAction.WasPressedThisFrame())
                CaptureCursorHeading(pointAction.ReadValue<Vector2>());
            if (rotating)
            {
                rotationElapsed += Time.deltaTime;
                var t = stats.topRotationTime <= 0 ? 1 : Mathf.Clamp01(rotationElapsed / stats.topRotationTime);
                yaw = Mathf.LerpAngle(startYaw, targetYaw, Mathf.SmoothStep(0, 1, t));
                if (t >= 1) rotating = false;
            }
            var center = target.position;
            var heading = Quaternion.Euler(0, yaw, 0);
            transform.position = center + heading * stats.topOffset;
            var toCenter = center - transform.position;
            if (toCenter.sqrMagnitude > 0.000001f)
            {
                // A purely vertical topOffset is parallel to world up; use the yaw heading as up instead.
                var up = Vector3.Cross(toCenter, Vector3.up).sqrMagnitude < 0.000001f ? heading * Vector3.forward : Vector3.up;
                transform.rotation = Quaternion.LookRotation(toCenter, up);
            }
        }
        UpdatePlayerVisibility();
    }

    private Vector3 ResolveShoulderPosition(Vector3 pivot, Vector3 boom)
    {
        var distance = boom.magnitude;
        if (distance <= 0.0001f) return pivot;
        // Enclose the near clip plane so the camera lens cannot clip through cover.
        var tangent = Mathf.Tan(viewCamera.fieldOfView * .5f * Mathf.Deg2Rad);
        var lensRadius = viewCamera.nearClipPlane * Mathf.Sqrt(1 + tangent*tangent*(1+viewCamera.aspect*viewCamera.aspect));
        var radius = Mathf.Max(stats.collisionRadius, lensRadius);
        var direction = boom / distance;
        var count = Physics.SphereCastNonAlloc(pivot, radius, direction, collisionHits, distance, stats.collisionMask, QueryTriggerInteraction.Ignore);
        var hits = collisionHits;
        if (count == collisionHits.Length)
        {
            hits = Physics.SphereCastAll(pivot, radius, direction, distance, stats.collisionMask, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }
        for (var i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (hit.collider.transform.IsChildOf(target)) continue;
            distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - stats.collisionPadding));
        }
        return pivot + direction * distance;
    }
    private void UpdatePlayerVisibility()
    {
        if (playerRenderers == null)
        {
            playerRenderers = target.GetComponentsInChildren<Renderer>();
            rendererOriginalState = new bool[playerRenderers.Length];
            for (var i=0;i<playerRenderers.Length;i++) rendererOriginalState[i]=playerRenderers[i].forceRenderingOff;
        }
        for (var i=0;i<playerRenderers.Length;i++)
        {
            var renderer = playerRenderers[i];
            if(renderer == null) continue;
            // When a wall retracts the boom into the character, hide only the near
            // character visuals instead of showing the camera inside its own mesh.
            var tooClose = shoulderView && Vector3.Distance(renderer.bounds.ClosestPoint(transform.position), transform.position) < viewCamera.nearClipPlane + .05f;
            renderer.forceRenderingOff = rendererOriginalState[i] || tooClose;
        }
    }
    private void RestorePlayerRenderers()
    {
        if(playerRenderers == null) return;
        for(var i=0;i<playerRenderers.Length;i++) if(playerRenderers[i]!=null) playerRenderers[i].forceRenderingOff=rendererOriginalState[i];
    }
    // Weapons can use this in both views without changing movement/aim state.
    public Ray GetFireRay(Vector2 screenPosition) => viewCamera.ScreenPointToRay(screenPosition);
}
