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
    public bool debugLogging = true;
    public bool showHud = true;
    public UnityEvent firingStarted = new UnityEvent();
    public UnityEvent firingStopped = new UnityEvent();
    public UnityEvent reloadStarted = new UnityEvent();
    public UnityEvent reloadCompleted = new UnityEvent();
    public UnityEvent ammoDepleted = new UnityEvent();
    public event Action<ShotRecord> ShotFired;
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
    private PlayerMovement movement;
    private AllKillCameraRig rig;
    private InputActionAsset boundInputs;
    private InputAction attack, reload, point;
    private bool held, pressed, wasHeld, initialized;
    private double nextShotTime, reloadEnd;
    private Light flash;
    private float flashEnd;

    private void Awake() => movement = GetComponent<PlayerMovement>();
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
        if (held && !wasHeld) nextShotTime = Math.Max(nextShotTime, now);
        wasHeld = held;
        var firing = held && Ammo > 0 && !IsReloading;
        SetFiring(firing);
        movement.SetWeaponIntent(firing, true);
    }
    private void LateUpdate()
    {
        if (!EnsureReady() || !rig.GameplayInputAllowed) return;
        var aim = ResolveAimPoint();
        movement.RotateForWeapon(rig.IsShoulderView ? rig.PlanarForward : aim-transform.position);
        if (aimPivot != null && aimPivot != transform && muzzle.IsChildOf(aimPivot))
        {
            var barrelDirection = aim-aimPivot.position;
            if (barrelDirection.sqrMagnitude > .0001f)
                aimPivot.rotation = Quaternion.LookRotation(barrelDirection, Vector3.up);
        }
        if (rig.ViewChangedThisFrame)
        {
            nextShotTime = Math.Max(nextShotTime, Time.timeAsDouble);
            return; // Never fire with a cursor sample taken before cursor capture changed.
        }
        if (IsReloading || Ammo <= 0 || !held || stats.fireRate <= 0) return;
        if (!stats.automatic && !pressed) return;
        var now = Time.timeAsDouble;
        var interval = 1.0 / stats.fireRate;
        // Keep a scheduled clock, carrying fractional-frame time forward. Catch up only
        // while the trigger stayed held, bounded by available magazine ammunition.
        while (Ammo > 0 && now + 0.0000001 >= nextShotTime)
        {
            Fire(nextShotTime);
            nextShotTime += interval;
            if (!stats.automatic) break;
        }
    }
    public bool BeginReload()
    {
        if (!EnsureReady() || !rig.GameplayInputAllowed || IsReloading || Ammo >= Mathf.Max(1, stats.magazineSize)) return false;
        IsReloading = true;
        reloadEnd = Time.timeAsDouble + Mathf.Max(0, stats.reloadTime);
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
        if (Cast(ray.origin, ray.direction, distance, out var hit, true)) AimPoint = hit.point;
        else
        {
            var plane = new Plane(Vector3.up, transform.position + Vector3.up * stats.aimPlaneHeight);
            if (!rig.IsShoulderView && plane.Raycast(ray, out var enter) && enter <= distance) AimPoint = ray.GetPoint(enter);
            else AimPoint = ray.GetPoint(distance);
        }
        return AimPoint;
    }
    private bool OwnCollider(Collider collider) => collider.transform.IsChildOf(transform);
    private bool Cast(Vector3 origin, Vector3 direction, float distance, out RaycastHit nearest, bool aimSelection = false)
    {
        nearest = default;
        var best = float.PositiveInfinity;
        foreach (var hit in Physics.RaycastAll(origin, direction, distance, aimSelection ? stats.aimMask : stats.hitMask, QueryTriggerInteraction.Ignore))
        {
            if (OwnCollider(hit.collider) || hit.distance >= best) continue;
            nearest = hit; best = hit.distance;
        }
        return !float.IsPositiveInfinity(best);
    }
    private void Fire(double scheduledTime)
    {
        var aim = ResolveAimPoint();
        var origin = muzzle.position;
        var direction = (aim - origin).normalized;
        if (direction.sqrMagnitude < .0001f) direction = rig.PlanarForward;
        var end = origin + direction * stats.range;
        Collider collider = null;
        // If the barrel is inside geometry, do not allow a ray to start past it.
        foreach (var overlap in Physics.OverlapSphere(origin, stats.muzzleClearanceRadius, stats.hitMask, QueryTriggerInteraction.Ignore))
        {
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
            damageable?.TakeDamage(stats.damage, end, direction);
            ShowImpact(end);
            if (debugLogging) Debug.Log($"[Hit] {collider.name} at {end}; damageable={damageable != null}", collider);
        }
        ShowMuzzleFlash();
        Debug.DrawLine(origin, end, collider != null ? Color.red : Color.yellow, .25f);
        if (debugLogging) Debug.Log($"[Shot] {TotalShots}, ammo={Ammo}, scheduled={scheduledTime:F3}", this);
        ShotFired?.Invoke(LastShot);
        if (Ammo == 0) { ammoDepleted.Invoke(); SetFiring(false); }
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
        var marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        marker.name = "HitEffect (runtime)";
        var collision = marker.GetComponent<Collider>(); collision.enabled = false; Destroy(collision);
        marker.transform.position = position;
        marker.transform.localScale = Vector3.one * stats.impactSize;
        Destroy(marker, stats.impactLifetime);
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
        nextShotTime = Time.timeAsDouble;
        if (flash != null) flash.enabled = false;
    }
    private void OnGUI()
    {
        if (!showHud || rig == null || !rig.GameplayInputAllowed || stats == null) return;
        GUI.Label(new Rect(16,16,300,28), $"Ammo {Ammo}/{stats.magazineSize}" + (IsReloading ? "  RELOADING" : "  [R] Reload"));
    }
}
