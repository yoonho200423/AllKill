using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent, RequireComponent(typeof(EnemyAI))]
public sealed class EnemyVisionDisplay : MonoBehaviour
{
    public bool showVision = true;
    [Range(0, 1)] public float opacity = .25f;
    [Range(12, 180)] public int segments = 60;
    [Min(.01f)] public float groundOffset = .07f;
    public Material material;
    public Color idleColor = new Color(1, .82f, .08f, 1);
    public Color detectedColor = new Color(1, .12f, .08f, 1);
    public MeshRenderer DisplayRenderer { get; private set; }
    public Mesh DisplayMesh => mesh;
    public Color DisplayColor { get; private set; }
    public int MeshBuildCount { get; private set; }
    public bool IsVisible => DisplayRenderer != null && DisplayRenderer.enabled;
    private EnemyAI ai;
    private EnemyHealth health;
    private GameObject display;
    private Mesh mesh;
    private Vector3[] vertices;
    private int[] triangles;
    private MaterialPropertyBlock properties;
    private float nextBuild, lastRange = -1, lastAngle = -1;
    private void Awake()
    {
        ai = GetComponent<EnemyAI>(); health = GetComponent<EnemyHealth>();
        display = new GameObject("Vision sector (runtime)");
        display.layer = 2; // Ignore Raycast. No Collider, NavMeshAgent or obstacle.
        display.transform.SetParent(transform, false);
        mesh = new Mesh { name = "Enemy vision sector" }; mesh.MarkDynamic();
        display.AddComponent<MeshFilter>().sharedMesh = mesh;
        DisplayRenderer = display.AddComponent<MeshRenderer>();
        DisplayRenderer.sharedMaterial = material;
        DisplayRenderer.shadowCastingMode = ShadowCastingMode.Off;
        DisplayRenderer.receiveShadows = false;
        DisplayRenderer.lightProbeUsage = LightProbeUsage.Off;
        properties = new MaterialPropertyBlock();
    }
    private void LateUpdate()
    {
        var stats = ai.Stats;
        DisplayRenderer.enabled = showVision && opacity > 0 && ai.isActiveAndEnabled &&
            !health.IsDead && stats != null && material != null;
        if (!DisplayRenderer.enabled) return;
        DisplayColor = (ai.HasLineOfSight || ai.IsDamageAlerted) ? detectedColor : idleColor;
        var color = DisplayColor; color.a = Mathf.Clamp01(opacity); DisplayColor = color;
        properties.SetColor("_BaseColor", color); DisplayRenderer.SetPropertyBlock(properties);
        var count = Mathf.Clamp(segments, 12, 180);
        if (vertices == null || vertices.Length != count + 2)
        {
            vertices = new Vector3[count + 2]; triangles = new int[count * 3];
            for (int i = 0; i < count; i++) { triangles[i * 3] = 0; triangles[i * 3 + 1] = i + 1; triangles[i * 3 + 2] = i + 2; }
            lastRange = -1;
        }
        // Movement must not bypass the budget. Detection has its own sensing clock.
        if (Time.time < nextBuild && lastRange == stats.detectionRange && lastAngle == stats.fieldOfView) return;
        nextBuild = Time.time + Mathf.Max(.05f, stats.senseInterval);
        lastRange = stats.detectionRange; lastAngle = stats.fieldOfView;
        vertices[0] = Vector3.up * groundOffset;
        for (int i = 0; i <= count; i++)
        {
            var angle = Mathf.Lerp(-Mathf.Clamp(stats.fieldOfView, 0, 360) * .5f, Mathf.Clamp(stats.fieldOfView, 0, 360) * .5f, i / (float)count);
            var localDirection = Quaternion.Euler(0, angle, 0) * Vector3.forward;
            var worldDirection = transform.TransformDirection(localDirection);
            // Ground projection of sampled horizontal sight rays. Occluders shorten
            // the footprint; exact detection still tests the player's actual aim height.
            var distance = ai.VisionFootprintDistance(worldDirection, Mathf.Max(0, stats.detectionRange));
            vertices[i + 1] = localDirection * distance + Vector3.up * groundOffset;
        }
        var topologyChanged = mesh.vertexCount != vertices.Length;
        if (topologyChanged) mesh.Clear();
        mesh.vertices = vertices;
        if (topologyChanged) mesh.triangles = triangles;
        mesh.RecalculateBounds();
        MeshBuildCount++;
    }
    private void OnDisable() { if (DisplayRenderer != null) DisplayRenderer.enabled = false; }
    private void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
        if (display != null) Destroy(display);
    }
}
