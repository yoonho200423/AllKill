using UnityEngine;

/// <summary>Immutable shot-time context; never reads the attacker's later position.</summary>
public readonly struct DamageInfo
{
    public readonly Transform Attacker;
    public readonly float Amount;
    public readonly Vector3 Point;
    public readonly Vector3 Direction;
    public readonly Vector3 AttackerPosition;

    public DamageInfo(Transform attacker, float amount, Vector3 point, Vector3 direction, Vector3 attackerPosition)
    {
        Attacker = attacker;
        Amount = amount;
        Point = point;
        Direction = direction;
        AttackerPosition = attackerPosition;
    }
}

/// <summary>Optional extension: legacy damage targets keep their existing contract.</summary>
public interface ISourceDamageable : IDamageable
{
    void TakeDamage(DamageInfo damage);
}