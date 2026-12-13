using UnityEngine;

/// <summary>Keep the single listener at the player, independent of top/shoulder camera distance.</summary>
[DefaultExecutionOrder(450), DisallowMultipleComponent, RequireComponent(typeof(AudioListener))]
public sealed class PlayerAudioListenerFollow : MonoBehaviour
{
    public PlayerHealth player;
    public Transform view;
    void OnEnable() => LateUpdate();
    void LateUpdate()
    {
        if (player != null) transform.position = player.AimPosition;
        if (view != null) transform.rotation = Quaternion.Euler(0, view.eulerAngles.y, 0);
    }
}
