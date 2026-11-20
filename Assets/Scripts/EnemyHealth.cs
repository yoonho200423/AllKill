using System;
using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class EnemyHealth : MonoBehaviour, ISourceDamageable
{
    public EnemyStats stats;
    public Renderer bodyRenderer;
    public UnityEvent damaged = new UnityEvent();
    public UnityEvent died = new UnityEvent();
    public event Action<DamageInfo> SurvivedDamage;
    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;
    private bool deathNotified;
    private MaterialPropertyBlock colorBlock;
    private void Awake()
    {
        CurrentHealth = stats != null ? Mathf.Max(1, stats.maxHealth) : 100;
        colorBlock = new MaterialPropertyBlock();
    }
    public void TakeDamage(float amount, Vector3 point, Vector3 direction)
    {
        TakeDamage(new DamageInfo(null, amount, point, direction, Vector3.zero));
    }
    public void TakeDamage(DamageInfo damage)
    {
        if (!isActiveAndEnabled || IsDead || !float.IsFinite(damage.Amount) || damage.Amount <= 0) return;
        var before = CurrentHealth;
        CurrentHealth = Mathf.Max(0, CurrentHealth - damage.Amount);
        if (CurrentHealth >= before) return; // Sub-float-resolution damage is not a real hit.
        damaged.Invoke();
        if (IsDead)
        {
            // A damaged listener may apply more damage; notify death only once.
            if (deathNotified) return;
            deathNotified = true;
            // Keep the corpse renderer, but remove only this enemy's physics shapes.
            foreach (var shape in GetComponentsInChildren<Collider>(true))
                if (shape.GetComponentInParent<EnemyHealth>() == this) shape.enabled = false;
            if (bodyRenderer != null)
            {
                bodyRenderer.GetPropertyBlock(colorBlock);
                colorBlock.SetColor("_BaseColor", Color.gray);
                colorBlock.SetColor("_Color", Color.gray);
                bodyRenderer.SetPropertyBlock(colorBlock);
            }
            died.Invoke();
            return;
        }
        SurvivedDamage?.Invoke(damage);
    }
}
