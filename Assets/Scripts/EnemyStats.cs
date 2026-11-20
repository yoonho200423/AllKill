using UnityEngine;

[CreateAssetMenu(menuName = "AllKill/Enemy Stats")]
public sealed class EnemyStats : ScriptableObject
{
    [Min(1)] public float maxHealth = 100;
    [Min(0)] public float moveSpeed = 3;
    [Header("Patrol")]
    [Min(0)] public float patrolRadius = 5;
    [Min(0)] public float patrolSpeed = 1.5f;
    [Min(0)] public float patrolWait = 1;
    [Min(.1f)] public float patrolRetryInterval = 1;
    [Range(1, 16)] public int patrolSampleAttempts = 8;
    [Min(.5f)] public float patrolStuckTimeout = 3;
    [Header("Vision and Combat")]
    [Min(0)] public float detectionRange = 15;
    [Range(0, 360)] public float fieldOfView = 50;
    [Min(0)] public float attackRange = 8;
    [Min(0)] public float attackDamage = 10;
    [Min(.05f)] public float attackInterval = 1;
    [Min(.05f)] public float senseInterval = .1f;
    [Min(.05f)] public float pathInterval = .2f;
    [Min(0)] public float memoryDuration = 3;
    [Min(0)] public float rotationSpeed = 360;
    [Range(0, 45)] public float fireAlignment = 5;
    [Min(.1f)] public float spawnSampleRadius = 2;
    public LayerMask obstructionMask = Physics.DefaultRaycastLayers;
}