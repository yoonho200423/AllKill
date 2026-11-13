using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SegmentedCrosshairGraphic : MaskableGraphic
{
    [Header("Ring")]
    [Min(8)] public float diameter = 64f;
    [Min(1)] public float ringThickness = 3f;
    [Range(10, 85)] public float segmentArc = 58f;
    public Color ringColor = new Color(0.05f, 0.95f, 0.85f, 0.95f);
    [Range(2, 24)] public int arcResolution = 10;

    [Header("Center Cross")]
    [Min(2)] public float crossSize = 10f;
    [Min(1)] public float crossThickness = 2f;
    public Color crossColor = Color.white;

    [Header("Outline")]
    [Min(0)] public float outlineThickness = 1.5f;
    public Color outlineColor = new Color(0, 0, 0, 0.75f);

    public override Texture mainTexture => Texture2D.whiteTexture;

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        var radius = diameter * 0.5f;
        for (var quadrant = 0; quadrant < 4; quadrant++)
        {
            var centerAngle = quadrant * 90f;
            AddArc(vh, radius, ringThickness + outlineThickness * 2f, centerAngle, segmentArc, outlineColor);
            AddArc(vh, radius, ringThickness, centerAngle, segmentArc, ringColor);
        }

        AddRect(vh, new Rect(-crossSize * .5f - outlineThickness, -crossThickness * .5f - outlineThickness,
            crossSize + outlineThickness * 2f, crossThickness + outlineThickness * 2f), outlineColor);
        AddRect(vh, new Rect(-crossThickness * .5f - outlineThickness, -crossSize * .5f - outlineThickness,
            crossThickness + outlineThickness * 2f, crossSize + outlineThickness * 2f), outlineColor);
        AddRect(vh, new Rect(-crossSize * .5f, -crossThickness * .5f, crossSize, crossThickness), crossColor);
        AddRect(vh, new Rect(-crossThickness * .5f, -crossSize * .5f, crossThickness, crossSize), crossColor);
    }

    private void AddArc(VertexHelper vh, float radius, float thickness, float centerDegrees, float spanDegrees, Color tint)
    {
        var inner = Mathf.Max(0, radius - thickness * .5f);
        var outer = radius + thickness * .5f;
        var start = centerDegrees - spanDegrees * .5f;
        var steps = Mathf.Max(2, arcResolution);
        for (var i = 0; i < steps; i++)
        {
            var a0 = Mathf.Lerp(start, start + spanDegrees, i / (float)steps) * Mathf.Deg2Rad;
            var a1 = Mathf.Lerp(start, start + spanDegrees, (i + 1f) / steps) * Mathf.Deg2Rad;
            AddQuad(vh,
                new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * inner,
                new Vector2(Mathf.Cos(a0), Mathf.Sin(a0)) * outer,
                new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * outer,
                new Vector2(Mathf.Cos(a1), Mathf.Sin(a1)) * inner, tint);
        }
    }

    private static void AddRect(VertexHelper vh, Rect rect, Color tint)
    {
        AddQuad(vh, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMin, rect.yMax),
            new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMin), tint);
    }

    private static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color tint)
    {
        var index = vh.currentVertCount;
        vh.AddVert(a, tint, Vector2.zero);
        vh.AddVert(b, tint, Vector2.up);
        vh.AddVert(c, tint, Vector2.one);
        vh.AddVert(d, tint, Vector2.right);
        vh.AddTriangle(index, index + 1, index + 2);
        vh.AddTriangle(index, index + 2, index + 3);
    }

#if UNITY_EDITOR
    protected override void OnValidate()
    {
        base.OnValidate();
        rectTransform.sizeDelta = Vector2.one * (diameter + ringThickness + outlineThickness * 2f + 2f);
        SetVerticesDirty();
        SetMaterialDirty();
    }
#endif
}
