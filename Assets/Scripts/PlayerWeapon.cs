using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-100), DisallowMultipleComponent, RequireComponent(typeof(PlayerMovement))]
public sealed class PlayerWeapon : MonoBehaviour
{
    public WeaponStats stats;
    public Transform muzzle;
    [Tooltip("Optional weapon socket; rotates the barrel toward the same target used by hitscan.")]
    public Transform aimPivot;
    [Header("Top View Vertical Aim")]
    [Range(0, 89)] public float topAimUpLimit = 45f;
    [Range(-89, 0)] public float topAimDownLimit = -30f;
    [Min(0), Tooltip("Shots are released only when the body is this close to the planar aim direction.")]
    public float firingAlignmentTolerance = 10f;
    [Min(0), Tooltip("Maximum time a semi-automatic press may wait for body alignment.")]
    public float semiAutomaticInputBuffer = 0.2f;
    public bool debugLogging = false;
    public bool showHud = true;
    public UnityEvent firingStarted = new UnityEvent();
    public UnityEvent firingStopped = new UnityEvent();
    public UnityEvent reloadStarted = new UnityEvent();
    public UnityEvent reloadCompleted = new UnityEvent();
    public UnityEvent ammoDepleted = new UnityEvent();
    public event Action<ShotRecord> ShotFired;
    public event Action<bool> EnemyHitConfirmed;
    public struct ShotRecord
    {
        public Vector3 origin, direction, end;
        public Collider collider;
        public double scheduledTime;
    }
    public int Ammo { get; private set; }
    public bool IsReloading { get; private set; }
    public bool IsFiring { get; private set; }
    public int TotalShots { get; private set; }
    public ShotRecord LastShot { get; private set; }
    public Vector3 AimPoint { get; private set; }
    public float CurrentTopAimPitch { get; private set; }
    private PlayerMovement movement;
    private PlayerRiflePose riflePose;
    private AllKillCameraRig rig;
    private InputActionAsset boundInputs;
    private InputAction attack, reload, point;
    private bool held, pressed, wasHeld, initialized, semiShotPending;
    private double semiShotExpiry;
    private double nextShotTime, reloadEnd;
    private float activeReloadDuration;
    public float ReloadRemainingFraction => IsReloading && activeReloadDuration > 0
        ? Mathf.Clamp01((float)((reloadEnd - Time.timeAsDouble) / activeReloadDuration)) : 0;
    private Light flash;
    private float flashEnd;
    private readonly RaycastHit[] castHits = new RaycastHit[32];
    private readonly Collider[] muzzleOverlaps = new Collider[16];
    private readonly GameObject[] impactPool = new GameObject[16];
    private readonly float[] impactExpiry = new float[16];
    private int nextImpact;
    private Transform impactRoot;
    private Vector3 lastPlanarAim = Vector3.forward;

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        riflePose = GetComponent<PlayerRiflePose>();
    }
    private void OnEnable() => boundInputs = null;
    private bool EnsureReady()
    {
        if (stats == null || muzzle == null || movement == null || !movement.isActiveAndEnabled) return false;
        rig = movement.cameraRig;
        if (rig == null) return false;
        if (!initialized) { Ammo = Mathf.Max(1, stats.magazineSize); initialized = true; }
        if (boundInputs != movement.RuntimeInputs)
        {
            boundInputs = movement.RuntimeInputs;
            if (boundInputs == null) return false;
            attack = boundInputs.FindAction("Player/Attack");
            reload = boundInputs.FindAction("Player/Reload");
            point = boundInputs.FindAction("Player/Point");
            attack?.Enable(); reload?.Enable(); point?.Enable();
        }
        return attack != null && reload != null && point != null;
    }
    private void Update()
    {
        held = pressed = false;
        if (!EnsureReady()) { ClearIntent(); return; }
        var now = Time.timeAsDouble;
        if (IsReloading && now >= reloadEnd)
        {
            Ammo = Mathf.Max(1, stats.magazineSize);
            IsReloading = false;
            nextShotTime = Math.Max(nextShotTime, now);
            reloadCompleted.Invoke();
            if (debugLogging) Debug.Log($"[Reload] complete: {Ammo}", this);
        }
        if (flash != null && Time.time >= flashEnd) flash.enabled = false;
        if (!rig.GameplayInputAllowed)
        {
            nextShotTime = Math.Max(nextShotTime, now);
            wasHeld = false;
            ClearIntent();
            return;
        }
        if (reload.WasPressedThisFrame()) BeginReload();
        held = attack.IsPressed();
        pressed = attack.WasPressedThisFrame();
        if (pressed && !stats.automatic)
        {
            semiShotPending = true;
            semiShotExpiry = now + Mathf.Max(0, semiAutomaticInputBuffer);
        }
        if (semiShotPending && now > semiShotExpiry) semiShotPending = false;
        if (held && !wasHeld) nextShotTime = Math.Max(nextShotTime, now);
        wasHeld = held;
        var firing = held && Ammo > 0 && !IsReloading;
        SetFiring(firing);
        movement.SetWeaponIntent(firing, true);
    }
    private void LateUpdate()
    {
        if (!EnsureReady() || !rig.GameplayInputAllowed) return;
        // Animator has evaluated already. Start aiming from the held rifle, not
        // the uncorrected animated hand; refresh again after body/pivot rotation.
        if (riflePose != null) riflePose.EvaluatePose();
        var aim = ResolveAimPoint();
        // Rotate and gate against the same resolved target. In shoulder view this
        // includes camera/muzzle parallax, which matters for nearby obstacles.
        movement.RotateForWeapon(aim-transform.position);
        if (aimPivot != null && aimPivot != transform &&
            (muzzle.IsChildOf(aimPivot) || (riflePose != null && riflePose.visualMuzzle == muzzle)))
        {
            var barrelDirection = aim-aimPivot.position;
            if (barrelDirection.sqrMagnitude > .0001f)
            {
                var desired = Quaternion.LookRotation(barrelDirection, Vector3.up);
                aimPivot.rotation = Quaternion.RotateTowards(aimPivot.rotation, desired,
                    Mathf.Max(0, movement.stats.rotationSpeed) * Time.deltaTime);
            }
        }
        if (riflePose != null) riflePose.EvaluatePose();
        // Re-resolve camera/muzzle parallax and top pitch limits at the final
        // rendered barrel position. Fire() uses this same finalized transform.
        aim = ResolveAimPoint();
        if (rig.ViewChangedThisFrame)
        {
            nextShotTime = Math.Max(nextShotTime, Time.timeAsDouble);
            return; // Never fire with a cursor sample taken before cursor capture changed.
        }
        if (IsReloading || Ammo <= 0 || !held || stats.fireRate <= 0) return;
        if (!stats.automatic && !semiShotPending) return;
        var now = Time.timeAsDouble;
        var planarAim = Vector3.ProjectOnPlane(aim - transform.position, Vector3.up);
        if (planarAim.sqrMagnitude < .0001f || !IsFinite(planarAim)) planarAim = lastPlanarAim;
        if (Vector3.Angle(transform.forward, planarAim) > firingAlignmentTolerance)
        {
            // Do not accumulate an automatic-fire burst while alignment is blocked.
            nextShotTime = Math.Max(nextShotTime, now);
            return;
        }
        var interval = 1.0 / stats.fireRate;
        // Keep a scheduled clock, carrying fractional-frame time forward. Catch up only
        // while the trigger stayed held, bounded by available magazine ammunition.
        while (Ammo > 0 && now + 0.0000001 >= nextShotTime)
        {
            Fire(nextShotTime);
            semiShotPending = false;
            nextShotTime += interval;
            if (!stats.automatic) break;
        }
    }
    public bool BeginReload()
    {
        if (!EnsureReady() || !rig.GameplayInputAllowed || IsReloading || Ammo >= Mathf.Max(1, stats.magazineSize)) return false;
        IsReloading = true;
        reloadEnd = Time.timeAsDouble + Mathf.Max(0, stats.reloadTime);
        activeReloadDuration = Mathf.Max(0, stats.reloadTime);
        SetFiring(false);
        reloadStarted.Invoke();
        if (debugLogging) Debug.Log("[Reload] started", this);
        return true;
    }
    public Vector3 ResolveAimPoint()
    {
        var cam = rig.GetComponent<Camera>();
        var screen = rig.IsShoulderView ? new Vector2(cam.pixelRect.center.x, cam.pixelRect.center.y) : point.ReadValue<Vector2>();
        var ray = rig.GetFireRay(screen);
        // Include camera-to-player distance so the selectable world distance covers the weapon range.
        var distance = Mathf.Max(0, stats.range) + Vector3.Distance(cam.transform.position, muzzle.position);
        // Ignore camera-side geometry behind the player's aiming plane. Actual
        // cover remains authoritative in the body-to-muzzle and muzzle casts.
        if (rig.IsShoulderView)
        {
            var anchor = transform.position + Vector3.up * stats.aimPlaneHeight;
            var start = Mathf.Max(0, Vector3.Dot(anchor - ray.origin, ray.direction));
            ray.origin += ray.direction * start;
            distance = Mathf.Max(0, distance - start);
        }
        var hasHit = Cast(ray.origin, ray.direction, distance, out var hit, true);
        if (rig.IsShoulderView)
            AimPoint = hasHit ? hit.point : ray.GetPoint(distance);
        else
        {
            var plane = new Plane(Vector3.up, transform.position + Vector3.up * stats.aimPlaneHeight);
            Vector3 cursorPoint;
            if (hasHit && hit.collider.GetComponentInParent<IDamageable>() != null)
            {
                var targetDirection = ClampTopPitch(hit.point - muzzle.position, out var targetPitch);
                CurrentTopAimPitch = targetPitch;
                var targetDistance = Vector3.Distance(muzzle.position, hit.point);
                return AimPoint = muzzle.position + targetDirection * Mathf.Max(.01f, targetDistance);
            }
            if (plane.Raycast(ray, out var enter) && enter >= 0 && enter <= distance) cursorPoint = ray.GetPoint(enter);
            else cursorPoint = hasHit ? hit.point : ray.GetPoint(distance);
            var planar = Vector3.ProjectOnPlane(cursorPoint - transform.position, Vector3.up);
            if (planar.sqrMagnitude < .0001f || !IsFinite(planar)) planar = lastPlanarAim;
            if (planar.sqrMagnitude < .0001f || !IsFinite(planar)) planar = rig.PlanarForward;
            lastPlanarAim = planar.normalized;
            // Ground selects heading, never a vertical world target. Screen Y supplies
            // an explicit pitch, so a nearby floor sample cannot recreate the old
            // near-vertical floor shot.
            CurrentTopAimPitch = TopPitchFromScreen(screen, cam);
            var radians = CurrentTopAimPitch * Mathf.Deg2Rad;
            var direction = lastPlanarAim * Mathf.Cos(radians) + Vector3.up * Mathf.Sin(radians);
            AimPoint = muzzle.position + direction.normalized * Mathf.Max(0.01f, stats.range);
        }
        if (!IsFinite(AimPoint)) AimPoint = muzzle.position + rig.PlanarForward * Mathf.Max(0.01f, stats.range);
        return AimPoint;
    }
    public float TopPitchFromScreen(Vector2 screen, Camera cam)
    {
        if (cam == null) return 0;
        var rect = cam.pixelRect;
        var halfHeight = Mathf.Max(1f, rect.height * .5f);
        var normalized = Mathf.Clamp((screen.y - rect.center.y) / halfHeight, -1f, 1f);
        return normalized >= 0
            ? normalized * Mathf.Max(0, topAimUpLimit)
            : -normalized * Mathf.Min(0, topAimDownLimit);
    }
    private Vector3 ClampTopPitch(Vector3 direction, out float pitch)
    {
        if (!IsFinite(direction) || direction.sqrMagnitude < .0001f) direction = lastPlanarAim;
        var planar = Vector3.ProjectOnPlane(direction, Vector3.up);
        if (planar.sqrMagnitude < .0001f) planar = lastPlanarAim.sqrMagnitude > .0001f ? lastPlanarAim : rig.PlanarForward;
        var rawPitch = Mathf.Atan2(direction.y, planar.magnitude) * Mathf.Rad2Deg;
        pitch = Mathf.Clamp(rawPitch, Mathf.Min(topAimDownLimit, topAimUpLimit), Mathf.Max(topAimDownLimit, topAimUpLimit));
        var radians = pitch * Mathf.Deg2Rad;
        return (planar.normalized * Mathf.Cos(radians) + Vector3.up * Mathf.Sin(radians)).normalized;
    }
    private static bool IsFinite(Vector3 value) => float.IsFinite(value.x) && float.IsFinite(value.y) && float.IsFinite(value.z);
    private bool OwnCollider(Collider collider) => collider.transform.IsChildOf(transform);
    private bool Cast(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest, bool aimSelection = false)
    {
        nearest = default;
        var best = float.PositiveInfinity;
        if (!IsFinite(direction) || direction.sqrMagnitude < .0001f) return false;
        var count = Physics.RaycastNonAlloc(origin, direction, castHits, distance,
            aimSelection ? stats.aimMask : stats.hitMask, QueryTriggerInteraction.Ignore);
        // A full NonAlloc buffer may omit the closest collider. Allocate only
        // on overflow, preserving first-hit cover in dense scenes.
        var hits = castHits;
        if (count == castHits.Length)
        {
            hits = Physics.RaycastAll(origin, direction, distance,
                aimSelection ? stats.aimMask : stats.hitMask, QueryTriggerInteraction.Ignore);
            count = hits.Length;
        }
        for (var i = 0; i < count; i++)
        {
            var hit = hits[i];
            if (OwnCollider(hit.collider) || hit.distance >= best) continue;
            nearest = hit; best = hit.distance;
        }
        return !float.IsPositiveInfinity(best);
    }
    private void Fire(double scheduledTime)
    {
        var attackerPosition = transform.position;
        var aim = ResolveAimPoint();
        var origin = muzzle.position;
        var direction = aim - origin;
        if (!IsFinite(direction) || direction.sqrMagnitude < .0001f) direction = rig.PlanarForward;
        direction = ApplySpread(direction.normalized, CurrentSpread());
        var end = origin + direction * stats.range;
        Collider collider = null;
        // If the barrel is inside geometry, do not allow a ray to start past it.
        var overlapCount = Physics.OverlapSphereNonAlloc(origin, stats.muzzleClearanceRadius, muzzleOverlaps, stats.hitMask, QueryTriggerInteraction.Ignore);
        for (var i = 0; i < overlapCount; i++)
        {
            var overlap = muzzleOverlaps[i];
            if (OwnCollider(overlap)) continue;
            collider = overlap; end = overlap.ClosestPoint(origin); break;
        }
        // Also catch thin cover crossed between the player's body and barrel tip.
        var anchor = transform.position + Vector3.up * stats.aimPlaneHeight;
        var toMuzzle = origin - anchor;
        if (collider == null && Cast(anchor, toMuzzle.normalized, toMuzzle.magnitude, out var obstruction))
        { collider = obstruction.collider; end = obstruction.point; }
        if (collider == null && Cast(origin, direction, stats.range, out var hit))
        { collider = hit.collider; end = hit.point; }

        Ammo--; TotalShots++;
        LastShot = new ShotRecord { origin = origin, direction = direction, end = end, collider = collider, scheduledTime = scheduledTime };
        if (collider != null)
        {
            var damageable = collider.GetComponentInParent<IDamageable>();
            var enemy = damageable as EnemyHealth;
            var healthBefore = enemy != null ? enemy.CurrentHealth : 0;
            if (damageable is ISourceDamageable sourced)
                sourced.TakeDamage(new DamageInfo(transform, stats.damage, end, direction, attackerPosition));
            else
                damageable?.TakeDamage(stats.damage, end, direction);
            if (enemy != null && healthBefore > 0 && enemy.CurrentHealth < healthBefore)
                EnemyHitConfirmed?.Invoke(enemy.IsDead);
            ShowImpact(end);
            if (debugLogging) Debug.Log($"[Hit] {collider.name} at {end}; damageable={damageable != null}", collider);
        }
        ShowMuzzleFlash();
        Debug.DrawLine(origin, end, collider != null ? Color.red : Color.yellow, .25f);
        if (debugLogging) Debug.Log($"[Shot] {TotalShots}, ammo={Ammo}, scheduled={scheduledTime:F3}", this);
        ShotFired?.Invoke(LastShot);
        if (Ammo == 0) { ammoDepleted.Invoke(); SetFiring(false); }
    }
    public float CurrentSpread()
    {
        if (movement.IsAiming) return stats.aimingSpread;
        if (movement.HorizontalSpeed < 0.05f) return stats.stationarySpread;
        return movement.IsSprinting ? stats.runningSpread : stats.walkingSpread;
    }
    public static Vector3 ApplySpread(Vector3 forward, float halfAngleDegrees)
    {
        if (!IsFinite(forward) || forward.sqrMagnitude < .0001f) forward = Vector3.forward;
        forward.Normalize();
        var maxRadians = Mathf.Clamp(halfAngleDegrees, 0, 179f) * Mathf.Deg2Rad;
        if (maxRadians <= 0) return forward;
        // Uniform over the cone's solid angle: cos(theta) is uniform.
        var cosTheta = Mathf.Lerp(1f, Mathf.Cos(maxRadians), UnityEngine.Random.value);
        var sinTheta = Mathf.Sqrt(Mathf.Max(0, 1f - cosTheta * cosTheta));
        var phi = UnityEngine.Random.value * Mathf.PI * 2f;
        var tangent = Vector3.Cross(Mathf.Abs(forward.y) < .999f ? Vector3.up : Vector3.right, forward).normalized;
        var bitangent = Vector3.Cross(forward, tangent);
        return (forward * cosTheta + tangent * (Mathf.Cos(phi) * sinTheta) + bitangent * (Mathf.Sin(phi) * sinTheta)).normalized;
    }
    private void ShowMuzzleFlash()
    {
        if (stats.muzzleFlashTime <= 0) return;
        if (flash == null)
        {
            var go = new GameObject("MuzzleFlash (runtime)"); go.transform.SetParent(muzzle, false);
            flash = go.AddComponent<Light>(); flash.color = new Color(1,.65f,.15f); flash.range = 2; flash.intensity = 3;
        }
        flash.enabled = true; flashEnd = Time.time + stats.muzzleFlashTime;
    }
    private void ShowImpact(Vector3 position)
    {
        if (stats.impactLifetime <= 0 || stats.impactSize <= 0) return;
        var slot = nextImpact++ % impactPool.Length;
        var marker = impactPool[slot];
        if (marker == null)
        {
            marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "HitEffect (pooled)";
            if (impactRoot == null) impactRoot = new GameObject("Weapon impacts (runtime)").transform;
            marker.transform.SetParent(impactRoot, true);
            var collision = marker.GetComponent<Collider>(); collision.enabled = false; Destroy(collision);
            impactPool[slot] = marker;
        }
        marker.transform.position = position;
        marker.transform.localScale = Vector3.one * stats.impactSize;
        marker.SetActive(true);
        impactExpiry[slot] = Time.time + stats.impactLifetime;
    }
    private void SetFiring(bool value)
    {
        if (IsFiring == value) return;
        IsFiring = value;
        if (value) firingStarted.Invoke(); else firingStopped.Invoke();
    }
    private void ClearIntent() { SetFiring(false); if (movement != null) movement.SetWeaponIntent(false, false); }
    private void OnDisable()
    {
        ClearIntent(); wasHeld = held = pressed = false; IsReloading = false;
        nextShotTime = Time.timeAsDouble; semiShotPending = false;
        if (flash != null) flash.enabled = false;
    }
    private void OnDestroy() { if (impactRoot != null) Destroy(impactRoot.gameObject); }
    private void FixedUpdate()
    {
        for (var i = 0; i < impactPool.Length; i++)
            if (impactPool[i] != null && impactPool[i].activeSelf && Time.time >= impactExpiry[i]) impactPool[i].SetActive(false);
    }
    private void OnGUI()
    {
        if (!showHud || rig == null || !rig.GameplayInputAllowed || stats == null) return;
        GUI.Label(new Rect(16,16,300,28), $"Ammo {Ammo}/{stats.magazineSize}" + (IsReloading ? "  RELOADING" : "  [R] Reload"));
    }
}
