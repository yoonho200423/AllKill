using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
public sealed class AimReticleUI : MonoBehaviour
{
    public AllKillCameraRig cameraRig;
    public RectTransform reticle;
    public Image horizontal;
    public Image vertical;
    public Color color = Color.white;
    [Min(1)] public float size = 16;
    [Min(1)] public float thickness = 2;
    [Min(0)] public float spread;
    public bool IsVisible => reticle != null && reticle.gameObject.activeSelf;
    private void LateUpdate()
    {
        if (reticle == null) return;
        var show = cameraRig != null && cameraRig.IsShoulderView && cameraRig.GameplayInputAllowed;
        reticle.gameObject.SetActive(show);
        if (!show) return;
        // Canvas anchors track the camera viewport as well as resolution changes.
        var viewport = cameraRig.GetComponent<Camera>().rect.center;
        reticle.anchorMin = reticle.anchorMax = viewport;
        reticle.anchoredPosition = Vector2.zero;
        horizontal.raycastTarget = vertical.raycastTarget = false;
        horizontal.color = vertical.color = color;
        horizontal.rectTransform.sizeDelta = new Vector2(size + spread, thickness);
        vertical.rectTransform.sizeDelta = new Vector2(thickness, size + spread);
    }
    private void OnDisable() { if(reticle != null) reticle.gameObject.SetActive(false); }
}
