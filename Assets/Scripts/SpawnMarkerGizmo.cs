using UnityEngine;
[DisallowMultipleComponent]
public sealed class SpawnMarkerGizmo : MonoBehaviour
{
#if UNITY_EDITOR
    void OnDrawGizmos()
    {
        if (Camera.current != null && Camera.current.cameraType != CameraType.SceneView) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, .5f);
        Gizmos.DrawLine(transform.position, transform.position + Vector3.up * 2);
    }
#endif
}
