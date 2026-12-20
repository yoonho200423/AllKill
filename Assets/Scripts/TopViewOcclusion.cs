using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// AllKillCameraRig moves the rendering camera in LateUpdate at order -200.
[DefaultExecutionOrder(100), DisallowMultipleComponent]
[RequireComponent(typeof(Camera), typeof(AllKillCameraRig))]
public sealed class TopViewOcclusion : MonoBehaviour
{
    [SerializeField] private StageManager stage;
    [SerializeField] private BoxCollider[] structures = System.Array.Empty<BoxCollider>();
    [SerializeField, Range(0, 1)] private float alpha = .25f;
    [SerializeField, Min(0)] private float fadeSeconds = .15f;
    [SerializeField, Min(1)] private int sampleEveryFrames = 1;
    [Tooltip("Head, torso and lower body heights above the player pivot (metres).")]
    [SerializeField] private Vector3 heights = new(1.65f, 1f, .35f);
    [SerializeField, Min(0)] private float torsoHalfWidth = .18f;

    private sealed class Surface
    {
        public MeshRenderer renderer;
        public Material[] original, temporary;
        public bool obstructing;
        public float fade, appliedAlpha;
    }

    private AllKillCameraRig rig;
    private Camera view;
    private readonly List<Surface> surfaces = new();
    private readonly Ray[] rays = new Ray[5];
    private readonly float[] lengths = new float[5];
    private readonly Dictionary<Material, Stack<Material>> available = new();
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    private int untilSample;
    private bool tracking;

    private void Awake()
    {
        rig = GetComponent<AllKillCameraRig>();
        view = GetComponent<Camera>();
        // Only authored static obstacles. Ground, actors and trigger volumes are excluded.
        var seen = new HashSet<MeshRenderer>();
        foreach (var box in structures)
        {
            if (!box || box.isTrigger) continue;
            foreach (var mesh in box.GetComponentsInChildren<MeshRenderer>(true))
            {
                // Stage02 keeps the disabled primitive and the visible modules together.
                if (!mesh.enabled || !seen.Add(mesh)) continue;
                var materials = mesh.sharedMaterials;
                surfaces.Add(new Surface { renderer = mesh, original = materials,
                    temporary = new Material[materials.Length] });
            }
        }
    }

    private void LateUpdate()
    {
        if (!view || !view.enabled || !rig || !rig.isActiveAndEnabled || rig.IsShoulderView ||
            rig.IsGameOver || !rig.target || !rig.target.gameObject.activeInHierarchy ||
            !stage || !stage.isActiveAndEnabled || !stage.IsPlaying)
        {
            if (tracking) RestoreAll();
            return;
        }

        tracking = true;
        bool sample = untilSample-- <= 0;
        if (sample)
        {
            untilSample = sampleEveryFrames - 1;
            var pivot = rig.target.position;
            var chest = pivot + Vector3.up * heights.y;
            var side = transform.right * torsoHalfWidth;
            SetRay(0, chest);
            SetRay(1, pivot + Vector3.up * heights.x);
            SetRay(2, pivot + Vector3.up * heights.z);
            SetRay(3, chest - side);
            SetRay(4, chest + side);
        }
        float step = fadeSeconds > 0 ? Time.unscaledDeltaTime / fadeSeconds : 1;
        foreach (var surface in surfaces)
        {
            var mesh = surface.renderer;
            if (!mesh || !mesh.enabled || !mesh.gameObject.activeInHierarchy || mesh.forceRenderingOff ||
                (view.cullingMask & (1 << mesh.gameObject.layer)) == 0)
            {
                Restore(surface);
                continue;
            }
            if (sample) surface.obstructing = ObscuresPlayer(mesh.bounds);
            if (!surface.obstructing && surface.fade == 0) continue;
            float next = Mathf.MoveTowards(surface.fade, surface.obstructing ? 1 : 0, step);
            if (next == 0) { Restore(surface); continue; }
            if (next == surface.fade && alpha == surface.appliedAlpha) continue;
            if (surface.fade == 0) Apply(surface);
            surface.fade = next;
            surface.appliedAlpha = alpha;
            for (int i = 0; i < surface.temporary.Length; i++)
            {
                var color = surface.original[i].GetColor(BaseColor);
                color.a = Mathf.Lerp(color.a, alpha, next);
                surface.temporary[i].SetColor(BaseColor, color);
            }
        }
    }

    private bool ObscuresPlayer(Bounds bounds)
    {
        for (int i = 0; i < rays.Length; i++)
            if (lengths[i] > 0 && bounds.IntersectRay(rays[i], out float distance)
                && distance < lengths[i]) return true;
        return false;
    }

    private void SetRay(int index, Vector3 point)
    {
        // Test from the player to the near plane so a camera inside a wall still works.
        var offset = transform.position - point;
        float depth = -Vector3.Dot(offset, transform.forward);
        rays[index] = new Ray(point, offset);
        lengths[index] = depth > view.nearClipPlane
            ? offset.magnitude * (1 - view.nearClipPlane / depth) : 0;
    }

    private void Apply(Surface surface)
    {
        for (int i = 0; i < surface.original.Length; i++)
        {
            var source = surface.original[i];
            if (!available.TryGetValue(source, out var pool))
                available.Add(source, pool = new Stack<Material>());
            surface.temporary[i] = pool.Count > 0 ? pool.Pop() : TransparentCopy(source);
        }
        surface.renderer.sharedMaterials = surface.temporary;
    }

    private static Material TransparentCopy(Material source)
    {
        var copy = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
        copy.SetFloat("_Surface", 1);
        copy.SetOverrideTag("RenderType", "Transparent");
        copy.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        copy.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        copy.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        copy.SetInt("_SrcBlendAlpha", (int)BlendMode.One);
        copy.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
        copy.SetInt("_ZWrite", 0);
        // An opaque shadow under a faded wall still hides the player's silhouette.
        copy.SetShaderPassEnabled("ShadowCaster", false);
        copy.renderQueue = (int)RenderQueue.Transparent;
        return copy;
    }

    private void Restore(Surface surface)
    {
        surface.obstructing = false;
        if (surface.fade == 0) return;
        if (surface.renderer) surface.renderer.sharedMaterials = surface.original;
        for (int i = 0; i < surface.temporary.Length; i++)
        {
            available[surface.original[i]].Push(surface.temporary[i]);
            surface.temporary[i] = null;
        }
        surface.fade = 0;
    }

    private void RestoreAll()
    {
        foreach (var surface in surfaces) Restore(surface);
        tracking = false;
        untilSample = 0;
    }

    private void OnDisable()
    {
        RestoreAll();
        foreach (var pool in available.Values)
            foreach (var copy in pool) Destroy(copy);
        available.Clear();
    }
}
