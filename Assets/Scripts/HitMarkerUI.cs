using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(210), DisallowMultipleComponent]
public sealed class HitMarkerUI : MonoBehaviour
{
    [Min(0)] public float hitDuration = .12f;
    [Min(0)] public float killDuration = .2f;
    AimReticleUI aim;
    PlayerWeapon boundWeapon;
    GameObject marker;
    readonly Image[] pieces = new Image[4];
    float expires;
    bool killing;
    public bool IsVisible => marker != null && marker.activeInHierarchy;
    void Awake() => aim = GetComponent<AimReticleUI>();
    void LateUpdate()
    {
        if (aim == null) return;
        if (boundWeapon != aim.weapon)
        {
            Unsubscribe(); boundWeapon = aim.weapon;
            if (boundWeapon != null) boundWeapon.EnemyHitConfirmed += Confirm;
        }
        if (marker == null && aim.reticle != null && aim.GetComponentInParent<Canvas>() != null) Build();
        if (aim.cameraRig == null || !aim.cameraRig.GameplayInputAllowed || !aim.IsVisible) { Hide(); return; }
        if (marker != null && Time.unscaledTime >= expires) Hide();
    }
    void Build()
    {
        marker = new GameObject("Hit marker", typeof(RectTransform));
        marker.transform.SetParent(aim.reticle, false);
        var root = (RectTransform)marker.transform;
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f,.5f);
        root.anchoredPosition = Vector2.zero; root.sizeDelta = new Vector2(48,48);
        for (int i=0;i<4;i++)
        {
            var go = new GameObject("Hit diagonal", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(root,false);
            pieces[i] = go.GetComponent<Image>(); pieces[i].raycastTarget = false;
            var rect = pieces[i].rectTransform;
            var angle = 45 + i*90;
            var direction = new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f,.5f);
            rect.sizeDelta = new Vector2(11,3); rect.anchoredPosition = direction*13;
            rect.localRotation = Quaternion.Euler(0,0,angle);
        }
        marker.SetActive(false);
    }
    void Confirm(bool killed)
    {
        if (marker == null || aim.cameraRig == null || !aim.cameraRig.GameplayInputAllowed) return;
        if (killing && Time.unscaledTime < expires && !killed) return;
        killing = killed;
        expires = Time.unscaledTime + (killed ? killDuration : hitDuration);
        foreach (var piece in pieces) piece.color = killed ? Color.red : Color.white;
        marker.SetActive(true);
    }
    void Hide() { if (marker != null) marker.SetActive(false); expires = 0; killing = false; }
    void Unsubscribe() { if (boundWeapon != null) boundWeapon.EnemyHitConfirmed -= Confirm; boundWeapon = null; }
    void OnDisable() { Unsubscribe(); Hide(); }
    void OnDestroy() { Unsubscribe(); if (marker != null) Destroy(marker); }
}
