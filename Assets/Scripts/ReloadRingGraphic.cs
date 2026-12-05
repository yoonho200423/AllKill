using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class ReloadRingGraphic : MaskableGraphic
{
    float fill;
    public float radius = 39, thickness = 2;
    public float Fill { get => fill; set { if (fill == value) return; fill = Mathf.Clamp01(value); SetVerticesDirty(); } }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (fill <= 0) return;
        int segments = Mathf.Max(1, Mathf.CeilToInt(96 * fill));
        for (int i=0;i<=segments;i++)
        {
            float angle = (90 - 360 * fill * i / segments) * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            vh.AddVert(direction * (radius-thickness), color, Vector2.zero);
            vh.AddVert(direction * radius, color, Vector2.zero);
            if (i == 0) continue;
            int k = i*2;
            vh.AddTriangle(k-2,k-1,k); vh.AddTriangle(k-1,k+1,k);
        }
    }
}
