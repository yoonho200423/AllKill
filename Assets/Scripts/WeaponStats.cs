using UnityEngine;

[CreateAssetMenu(menuName = "AllKill/Weapon Stats")]
public sealed class WeaponStats : ScriptableObject
{
    [Min(0)] public float damage = 10;
    [Min(0.01f)] public float fireRate = 5;
    [Min(0.01f)] public float range = 100;
    [Min(1)] public int magazineSize = 30;
    [Min(0)] public float reloadTime = 2;
    public bool automatic = true;
    [Header("Accuracy (half-angle degrees)")]
    [Min(0)] public float stationarySpread = 0f;
    [Min(0)] public float walkingSpread = 0f;
    [Min(0)] public float runningSpread = 0f;
    [Min(0)] public float aimingSpread = 0f;
    public LayerMask hitMask = Physics.DefaultRaycastLayers;
    [Tooltip("Camera aim selection. Exclude decorative layers here; keep walls in hitMask so they always stop bullets.")]
    public LayerMask aimMask = Physics.DefaultRaycastLayers;
    [Tooltip("Fallback aim plane and barrel obstruction anchor height above player feet.")]
    public float aimPlaneHeight = 1.2f;
    [Min(0.001f)] public float muzzleClearanceRadius = 0.025f;
    [Min(0)] public float muzzleFlashTime = 0.04f;
    [Min(0)] public float impactLifetime = 0.15f;
    [Min(0)] public float impactSize = 0.08f;
}
