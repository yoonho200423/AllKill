using UnityEngine;

[CreateAssetMenu(menuName = "AllKill/Camera Stats")]
public sealed class CameraStats : ScriptableObject
{
    public Vector3 topOffset = new Vector3(0, 16, -10);
    public Vector3 shoulderOffset = new Vector3(0.7f, 1.8f, -3);
    public float initialYaw;
    [Min(0)] public float topRotationTime = 0.3f;
    public float shoulderPitch = 12;
    [Range(-89, 89)] public float shoulderMinPitch = -45;
    [Range(-89, 89)] public float shoulderMaxPitch = 65;
    [Min(0)] public float mouseSensitivity = 0.12f;
    [Min(0.01f)] public float collisionRadius = 0.2f;
    [Min(0)] public float collisionPadding = 0.03f;
    public LayerMask collisionMask = Physics.DefaultRaycastLayers;
}
