using UnityEngine;
using UnityEngine.Events;

// Explicit test-target component; no enemy AI or spawn marker behavior is replaced.
public sealed class TargetHealth : MonoBehaviour, IDamageable
{
    [Min(1)] public float maxHealth = 100;
    public bool debugLogging = true;
    public UnityEvent damaged = new UnityEvent();
    public UnityEvent died = new UnityEvent();
    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;
    private void Awake() => CurrentHealth = maxHealth;
    public void TakeDamage(float amount, Vector3 point, Vector3 direction)
    {
        if (IsDead || amount <= 0) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        if (debugLogging) Debug.Log($"[Damage] {name}: -{amount}, HP {CurrentHealth}/{maxHealth}", this);
        damaged.Invoke();
        if (IsDead) died.Invoke();
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Application.isPlaying && IsDead ? Color.gray : Color.red;
        Gizmos.DrawWireSphere(transform.position, .6f);
    }
}
