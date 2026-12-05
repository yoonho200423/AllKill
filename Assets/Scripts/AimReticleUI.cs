using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(200), DisallowMultipleComponent]
public sealed class AimReticleUI : MonoBehaviour
{
    public AllKillCameraRig cameraRig;
    public PlayerWeapon weapon;
    public RectTransform reticle;
    public SegmentedCrosshairGraphic graphic;

    [Header("Crosshair Parts")]
    public Image top;
    public Image bottom;
    public Image left;
    public Image right;
    public Image centerDot;
    [Tooltip("Legacy aliases retained for existing scene and verification references.")]
    public Image horizontal;
    public Image vertical;

    [Header("Appearance")]
    public Color color = Color.white;
    [Min(1)] public float size = 8f;
    [Min(1)] public float thickness = 2f;
    public bool showCenterDot = true;
    [Min(1)] public float centerDotSize = 2f;

    public bool IsVisible => reticle != null && reticle.gameObject.activeSelf;
    public Vector2 LastScreenPosition { get; private set; }

    private Camera viewCamera;

    private void Awake()
    {
        if (cameraRig != null) viewCamera = cameraRig.GetComponent<Camera>();
        if (weapon == null && cameraRig != null && cameraRig.target != null)
            weapon = cameraRig.target.GetComponent<PlayerWeapon>();
        ResolveLegacyParts();
        SetRaycastTargets(false);
        if (GetComponent<HitMarkerUI>() == null) gameObject.AddComponent<HitMarkerUI>();
        if (GetComponent<ReloadRingUI>() == null) gameObject.AddComponent<ReloadRingUI>();
    }

    private void ResolveLegacyParts()
    {
        if (left == null) left = horizontal;
        if (top == null) top = vertical;
        if (horizontal == null) horizontal = left;
        if (vertical == null) vertical = top;
    }

    private void LateUpdate()
    {
        if (reticle == null || cameraRig == null) return;
        if (viewCamera == null) viewCamera = cameraRig.GetComponent<Camera>();
        if (weapon == null && cameraRig.target != null) weapon = cameraRig.target.GetComponent<PlayerWeapon>();

        var show = cameraRig.GameplayInputAllowed;
        if (reticle.gameObject.activeSelf != show) reticle.gameObject.SetActive(show);
        if (!show) return;

        var screen = cameraRig.IsShoulderView
            ? new Vector2(viewCamera.pixelRect.center.x, viewCamera.pixelRect.center.y)
            : Mouse.current != null ? Mouse.current.position.ReadValue() : LastScreenPosition;
        LastScreenPosition = screen;
        var parent = reticle.parent as RectTransform;
        reticle.anchorMin = reticle.anchorMax = new Vector2(.5f, .5f);
        if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, null, out var local))
            reticle.anchoredPosition = local;
        reticle.localRotation = Quaternion.identity;
        reticle.localScale = Vector3.one;

        if (graphic != null) graphic.raycastTarget = false;
        // Legacy pieces remain disabled; the procedural graphic renders the unified design.
        if (top != null) top.gameObject.SetActive(false);
        if (bottom != null) bottom.gameObject.SetActive(false);
        if (left != null) left.gameObject.SetActive(false);
        if (right != null) right.gameObject.SetActive(false);
        if (centerDot != null) centerDot.gameObject.SetActive(false);
        SetRaycastTargets(false);
    }

    private void Configure(Image image, Vector2 dimensions, Vector2 position)
    {
        if (image == null) return;
        image.color = color;
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dimensions;
        rect.anchoredPosition = position;
        rect.localRotation = Quaternion.identity;
        rect.localScale = Vector3.one;
    }

    private void SetRaycastTargets(bool value)
    {
        if (top != null) top.raycastTarget = value;
        if (bottom != null) bottom.raycastTarget = value;
        if (left != null) left.raycastTarget = value;
        if (right != null) right.raycastTarget = value;
        if (centerDot != null) centerDot.raycastTarget = value;
        if (horizontal != null) horizontal.raycastTarget = value;
        if (vertical != null) vertical.raycastTarget = value;
    }

    private void OnDisable()
    {
        if (reticle != null) reticle.gameObject.SetActive(false);
    }
}
