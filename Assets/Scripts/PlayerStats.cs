using UnityEngine;

[CreateAssetMenu(menuName = "AllKill/Player Stats")]
public sealed class PlayerStats : ScriptableObject
{
    [Min(0)] public float walkSpeed = 4f;
    [Min(0)] public float runSpeed = 6.5f;
    [Min(0)] public float aimMoveSpeed = 2.5f;
    [Min(0)] public float accelerationTime = 0.1f;
    [Min(0)] public float decelerationTime = 0.1f;
    [Min(0)] public float rotationSpeed = 720f;
    public float gravity = -20f;
    [Tooltip("Reserved data only. This controller never implements jumping.")]
    public bool canJump = false;
}
