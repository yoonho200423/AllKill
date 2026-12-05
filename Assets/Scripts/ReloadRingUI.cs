using UnityEngine;

[DefaultExecutionOrder(220), DisallowMultipleComponent]
public sealed class ReloadRingUI : MonoBehaviour
{
    AimReticleUI aim;
    ReloadRingGraphic ring;
    public bool IsVisible => ring != null && ring.gameObject.activeInHierarchy;
    public float Fill => ring != null ? ring.Fill : 0;
    void Awake() => aim = GetComponent<AimReticleUI>();
    void LateUpdate()
    {
        if (aim == null || aim.reticle == null) { Hide(); return; }
        if (ring == null && aim.GetComponentInParent<Canvas>() != null)
        {
            var go = new GameObject("Reload ring", typeof(RectTransform), typeof(ReloadRingGraphic));
            go.transform.SetParent(aim.reticle, false);
            go.transform.SetAsFirstSibling(); // Hit marker stays above the ring.
            ring = go.GetComponent<ReloadRingGraphic>(); ring.raycastTarget = false; ring.color = Color.white;
            var rect = ring.rectTransform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(84,84);
        }
        var weapon = aim.weapon;
        if (ring == null || weapon == null || !weapon.isActiveAndEnabled || !weapon.IsReloading ||
            aim.cameraRig == null || !aim.cameraRig.GameplayInputAllowed || !aim.IsVisible) { Hide(); return; }
        ring.radius = aim.graphic != null ? aim.graphic.diameter*.5f+7 : 39;
        ring.Fill = weapon.ReloadRemainingFraction;
        ring.gameObject.SetActive(ring.Fill > 0);
    }
    void Hide() { if (ring != null) { ring.Fill = 0; ring.gameObject.SetActive(false); } }
    void OnDisable() => Hide();
    void OnDestroy() { if (ring != null) Destroy(ring.gameObject); }
}
