using UnityEngine;
using UnityEngine.Events;

[DisallowMultipleComponent]
public sealed class PlayerHealth : MonoBehaviour, IDamageable
{
    public static PlayerHealth Active { get; private set; }
    [Min(1)] public float maxHealth = 100;
    public Vector3 aimOffset = new Vector3(0, 1, 0);
    public bool showHud = true;
    public UnityEvent damaged = new UnityEvent();
    public UnityEvent died = new UnityEvent();
    public float CurrentHealth { get; private set; }
    public bool IsDead => CurrentHealth <= 0;
    public Vector3 AimPosition => transform.TransformPoint(aimOffset);
    private bool deathNotified;
    private void Awake() => CurrentHealth = Mathf.Max(1, maxHealth);
    private void OnEnable() { if (Active == null) Active = this; }
    private void OnDisable() { if (Active == this) Active = null; }
    public void TakeDamage(float amount, Vector3 point, Vector3 direction)
    {
        if (!isActiveAndEnabled || IsDead || !float.IsFinite(amount) || amount <= 0) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        damaged.Invoke();
        if (!IsDead || deathNotified) return;
        deathNotified = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        var weapon = GetComponent<PlayerWeapon>();
        if (weapon != null) weapon.enabled = false;
        var movement = GetComponent<PlayerMovement>();
        if (movement != null) movement.enabled = false;
        died.Invoke();
    }
    private void OnGUI()
    {
        if (showHud) GUI.Label(new Rect(16, 46, 300, 28), IsDead ? "GAME OVER" : $"HP {CurrentHealth:0}/{maxHealth:0}");
    }
}
