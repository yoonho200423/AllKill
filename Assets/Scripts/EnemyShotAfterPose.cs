using UnityEngine;

// Animator -> locomotion floor correction (100) -> pistol pose (220) -> shot (300).
// Keep EnemyAI.Update at its original order; only resolve its scheduled shot here.
[DefaultExecutionOrder(300), DisallowMultipleComponent, RequireComponent(typeof(EnemyAI))]
public sealed class EnemyShotAfterPose : MonoBehaviour
{
    private EnemyAI ai;
    private void Awake() => ai = GetComponent<EnemyAI>();
    private void LateUpdate() => ai.ResolvePendingShot();
}
