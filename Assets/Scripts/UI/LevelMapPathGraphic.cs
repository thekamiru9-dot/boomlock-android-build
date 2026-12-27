using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// İki düğüm arasındaki yol segmentinin seramik renk paletini tutar.
/// </summary>
[System.Serializable]
public struct LevelMapPathSegmentStyle
{
    public Color baseColor;
    public Color stripeColor;
    public Color borderColor;

    public LevelMapPathSegmentStyle(Color baseColor, Color stripeColor, Color borderColor)
    {
        this.baseColor = baseColor;
        this.stripeColor = stripeColor;
        this.borderColor = borderColor;
    }
}

/// <summary>
/// 100 seviyeyi alttan üste yumuşak S-eğrisi (merkezcil Catmull-Rom) boyunca bağlayan,
/// tek bir UI mesh içinde gölge, dış çerçeve, parlak seramik yol ve eğik şerit desenleri çizen grafik bileşeni.
/// Update() içinde hiçbir işlem veya bellek ayırma (GC) yapmaz.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class LevelMapPathGraphic : MaskableGraphic
{
    [Header("Yol Geometri Ayarları")]
    [SerializeField] private float pathWidth = 34f;
    [SerializeField] private float borderWidth = 8f;
    [SerializeField] private int subdivisionsPerSegment = 12;
    [SerializeField] private float dashCycleLength = 56f;
    [SerializeField] private float dashLength = 22f;
    [SerializeField] private float dashSkewOffset = 9f;
    [SerializeField] private Vector2 shadowOffset = new Vector2(0f, -8f);
    [SerializeField] private float shadowExtraWidth = 8f;
    [SerializeField] private Color shadowColor = new Color(0.10f, 0.16f, 0.30f, 0.16f);
    [SerializeField] private Color specularColor = new Color(1f, 1f, 1f, 0.28f);

    private readonly List<Vector2> nodePoints = new List<Vector2>(100);
    private readonly List<LevelMapPathSegmentStyle> segmentStyles = new List<LevelMapPathSegmentStyle>(99);

    // Yeniden kullanılan örnekleme tamponları
    private readonly List<Vector2> sampledPoints = new List<Vector2>(1280);
    private readonly List<Vector2> sampledTangents = new List<Vector2>(1280);
    private readonly List<Vector2> sampledNormals = new List<Vector2>(1280);
    private readonly List<float> sampledArcLengths = new List<float>(1280);
    private readonly List<Color> sampledBaseColors = new List<Color>(1280);
    private readonly List<Color> sampledStripeColors = new List<Color>(1280);
    private readonly List<Color> sampledBorderColors = new List<Color>(1280);

    private static readonly LevelMapPathSegmentStyle DefaultStyle = new LevelMapPathSegmentStyle(
        new Color(0.99f, 0.98f, 0.95f, 1f),
        new Color(0.84f, 0.91f, 0.99f, 1f),
        new Color(0.68f, 0.78f, 0.92f, 1f));

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    /// <summary>
    /// Yol düğüm noktalarını ve segment renklerini günceller; tek seferde mesh'i yeniden örer.
    /// </summary>
    public void SetPathData(
        IReadOnlyList<Vector2> points,
        IReadOnlyList<LevelMapPathSegmentStyle> styles,
        float newPathWidth = 34f,
        float newBorderWidth = 8f)
    {
        raycastTarget = false;
        pathWidth = Mathf.Max(8f, newPathWidth);
        borderWidth = Mathf.Max(0f, newBorderWidth);

        nodePoints.Clear();
        if (points != null)
        {
            for (int i = 0; i < points.Count; i++)
            {
                nodePoints.Add(points[i]);
            }
        }

        segmentStyles.Clear();
        if (styles != null)
        {
            for (int i = 0; i < styles.Count; i++)
            {
                segmentStyles.Add(styles[i]);
            }
        }

        RebuildSamples();
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        if (sampledPoints.Count < 2)
        {
            RebuildSamples();
        }

        int count = sampledPoints.Count;
        if (count < 2)
        {
            return;
        }

        float innerHalf = pathWidth * 0.5f;
        float outerHalf = innerHalf + borderWidth;
        float shadowHalf = outerHalf + shadowExtraWidth * 0.5f;

        // 1. Yumuşak seramik alt gölge şeridi
        EmitFlatColorRibbon(vh, shadowHalf, shadowOffset, shadowColor);
        EmitRoundCap(vh, sampledPoints[0] + shadowOffset, -sampledTangents[0], shadowHalf, shadowColor, 8);
        EmitRoundCap(vh, sampledPoints[count - 1] + shadowOffset, sampledTangents[count - 1], shadowHalf, shadowColor, 8);

        // 2. Dış renkli yuvarlak çerçeve şeridi
        EmitVertexColorRibbon(vh, outerHalf, Vector2.zero, sampledBorderColors);
        EmitRoundCap(vh, sampledPoints[0], -sampledTangents[0], outerHalf, sampledBorderColors[0], 10);
        EmitRoundCap(vh, sampledPoints[count - 1], sampledTangents[count - 1], outerHalf, sampledBorderColors[count - 1], 10);

        // 3. Parlak krem/beyaz iç yol şeridi
        EmitVertexColorRibbon(vh, innerHalf, Vector2.zero, sampledBaseColors);
        EmitRoundCap(vh, sampledPoints[0], -sampledTangents[0], innerHalf, sampledBaseColors[0], 10);
        EmitRoundCap(vh, sampledPoints[count - 1], sampledTangents[count - 1], innerHalf, sampledBaseColors[count - 1], 10);

        // 4. Yol boyunca düzenli eğik seramik şerit (dash) bantları
        EmitSlantedStripes(vh, innerHalf * 0.94f);

        // 5. İnce üst-sol porselen parlama vurgusu
        EmitSpecularRibbon(vh, innerHalf * 0.24f, innerHalf * 0.36f);
    }

    private void RebuildSamples()
    {
        sampledPoints.Clear();
        sampledTangents.Clear();
        sampledNormals.Clear();
        sampledArcLengths.Clear();
        sampledBaseColors.Clear();
        sampledStripeColors.Clear();
        sampledBorderColors.Clear();

        int n = nodePoints.Count;
        if (n < 2)
        {
            return;
        }

        int steps = Mathf.Clamp(subdivisionsPerSegment, 4, 24);

        for (int i = 0; i < n - 1; i++)
        {
            Vector2 p1 = nodePoints[i];
            Vector2 p2 = nodePoints[i + 1];
            Vector2 p0 = i > 0 ? nodePoints[i - 1] : p1 + (p1 - p2);
            Vector2 p3 = i + 2 < n ? nodePoints[i + 2] : p2 + (p2 - p1);

            LevelMapPathSegmentStyle startStyle = GetStyleForSegment(i);
            LevelMapPathSegmentStyle endStyle = i + 1 < n - 1 ? GetStyleForSegment(i + 1) : startStyle;

            int firstStep = i == 0 ? 0 : 1;
            for (int s = firstStep; s <= steps; s++)
            {
                float t = (float)s / steps;
                Vector2 pt = EvaluateCentripetalCatmullRom(p0, p1, p2, p3, t);

                // İki bölge arasındaki renk geçişini köprü segmentinde yumuşak harmanla
                float colorT = t;
                Color baseCol = Color.Lerp(startStyle.baseColor, endStyle.baseColor, colorT);
                Color stripeCol = Color.Lerp(startStyle.stripeColor, endStyle.stripeColor, colorT);
                Color borderCol = Color.Lerp(startStyle.borderColor, endStyle.borderColor, colorT);

                sampledPoints.Add(pt);
                sampledBaseColors.Add(baseCol);
                sampledStripeColors.Add(stripeCol);
                sampledBorderColors.Add(borderCol);
            }
        }

        int count = sampledPoints.Count;
        float arc = 0f;

        for (int i = 0; i < count; i++)
        {
            if (i > 0)
            {
                arc += Vector2.Distance(sampledPoints[i - 1], sampledPoints[i]);
            }
            sampledArcLengths.Add(arc);

            Vector2 dir;
            if (i == 0)
            {
                dir = sampledPoints[1] - sampledPoints[0];
            }
            else if (i == count - 1)
            {
                dir = sampledPoints[count - 1] - sampledPoints[count - 2];
            }
            else
            {
                dir = sampledPoints[i + 1] - sampledPoints[i - 1];
            }

            if (dir.sqrMagnitude < 0.0001f)
            {
                dir = Vector2.up;
            }
            else
            {
                dir.Normalize();
            }

            sampledTangents.Add(dir);
            sampledNormals.Add(new Vector2(-dir.y, dir.x));
        }
    }

    private LevelMapPathSegmentStyle GetStyleForSegment(int index)
    {
        if (segmentStyles.Count == 0)
        {
            return DefaultStyle;
        }

        int clamped = Mathf.Clamp(index, 0, segmentStyles.Count - 1);
        return segmentStyles[clamped];
    }

    /// <summary>
    /// Farklı düğüm aralıklarında (köprü boşlukları dahil) kıvrılma/düğüm oluşmasını önleyen
    /// merkezcil (alpha = 0.5) Catmull-Rom eğrisi değerlendirmesi.
    /// </summary>
    private static Vector2 EvaluateCentripetalCatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
    {
        const float alpha = 0.5f;
        const float minDelta = 0.001f;

        float t0 = 0f;
        float t1 = t0 + Mathf.Max(minDelta, Mathf.Pow((p1 - p0).sqrMagnitude, alpha * 0.5f));
        float t2 = t1 + Mathf.Max(minDelta, Mathf.Pow((p2 - p1).sqrMagnitude, alpha * 0.5f));
        float t3 = t2 + Mathf.Max(minDelta, Mathf.Pow((p3 - p2).sqrMagnitude, alpha * 0.5f));

        float u = Mathf.Lerp(t1, t2, t);

        Vector2 a1 = LerpSafe(p0, p1, t0, t1, u);
        Vector2 a2 = LerpSafe(p1, p2, t1, t2, u);
        Vector2 a3 = LerpSafe(p2, p3, t2, t3, u);

        Vector2 b1 = LerpSafe(a1, a2, t0, t2, u);
        Vector2 b2 = LerpSafe(a2, a3, t1, t3, u);

        return LerpSafe(b1, b2, t1, t2, u);
    }

    private static Vector2 LerpSafe(Vector2 a, Vector2 b, float ta, float tb, float u)
    {
        float denom = tb - ta;
        if (Mathf.Abs(denom) < 0.0001f)
        {
            return a;
        }

        float w = (u - ta) / denom;
        return a + (b - a) * w;
    }

    private void EmitFlatColorRibbon(VertexHelper vh, float halfWidth, Vector2 offset, Color color)
    {
        int baseIdx = vh.currentVertCount;
        int count = sampledPoints.Count;
        Color32 col32 = color;

        for (int i = 0; i < count; i++)
        {
            Vector2 p = sampledPoints[i] + offset;
            Vector2 nOffset = sampledNormals[i] * halfWidth;

            vh.AddVert(p - nOffset, col32, new Vector2(0f, 0f));
            vh.AddVert(p + nOffset, col32, new Vector2(1f, 0f));
        }

        AddStripTriangles(vh, baseIdx, count);
    }

    private void EmitVertexColorRibbon(VertexHelper vh, float halfWidth, Vector2 offset, List<Color> colors)
    {
        int baseIdx = vh.currentVertCount;
        int count = sampledPoints.Count;

        for (int i = 0; i < count; i++)
        {
            Vector2 p = sampledPoints[i] + offset;
            Vector2 nOffset = sampledNormals[i] * halfWidth;
            Color32 col32 = colors[i];

            vh.AddVert(p - nOffset, col32, new Vector2(0f, 0f));
            vh.AddVert(p + nOffset, col32, new Vector2(1f, 0f));
        }

        AddStripTriangles(vh, baseIdx, count);
    }

    private void EmitSpecularRibbon(VertexHelper vh, float halfWidth, float lateralShift)
    {
        int baseIdx = vh.currentVertCount;
        int count = sampledPoints.Count;
        Color32 col32 = specularColor;

        for (int i = 0; i < count; i++)
        {
            Vector2 n = sampledNormals[i];
            Vector2 center = sampledPoints[i] + n * lateralShift;
            Vector2 nOffset = n * halfWidth;

            vh.AddVert(center - nOffset, col32, new Vector2(0f, 0f));
            vh.AddVert(center + nOffset, col32, new Vector2(1f, 0f));
        }

        AddStripTriangles(vh, baseIdx, count);
    }

    private void EmitSlantedStripes(VertexHelper vh, float halfWidth)
    {
        int count = sampledPoints.Count;
        if (count < 2 || dashCycleLength <= 4f || dashLength <= 2f)
        {
            return;
        }

        float totalLength = sampledArcLengths[count - 1];
        float cycle = dashCycleLength;
        float safeDash = Mathf.Min(dashLength, cycle * 0.72f);
        float maxSkew = Mathf.Min(Mathf.Abs(dashSkewOffset), (cycle - safeDash) * 0.35f);
        float margin = maxSkew + 14f;

        if (totalLength <= margin * 2f + safeDash)
        {
            return;
        }

        int cursor = 0;
        for (float sStart = margin; sStart + safeDash <= totalLength - margin; sStart += cycle)
        {
            float sEnd = sStart + safeDash;

            SampleAtArcLength(sStart, ref cursor, out Vector2 posA, out Vector2 tanA, out Vector2 norA, out Color colA);
            int tempCursor = cursor;
            SampleAtArcLength(sEnd, ref tempCursor, out Vector2 posB, out Vector2 tanB, out Vector2 norB, out Color colB);

            // Eğik seramik şerit dörtgeni
            Vector2 leftA = posA - norA * halfWidth + tanA * maxSkew;
            Vector2 rightA = posA + norA * halfWidth - tanA * maxSkew;
            Vector2 leftB = posB - norB * halfWidth + tanB * maxSkew;
            Vector2 rightB = posB + norB * halfWidth - tanB * maxSkew;

            int v = vh.currentVertCount;
            Color32 cA = colA;
            Color32 cB = colB;

            vh.AddVert(leftA, cA, new Vector2(0f, 0f));
            vh.AddVert(rightA, cA, new Vector2(1f, 0f));
            vh.AddVert(leftB, cB, new Vector2(0f, 1f));
            vh.AddVert(rightB, cB, new Vector2(1f, 1f));

            vh.AddTriangle(v, v + 1, v + 3);
            vh.AddTriangle(v, v + 3, v + 2);
        }
    }

    private void SampleAtArcLength(
        float targetS,
        ref int cursor,
        out Vector2 position,
        out Vector2 tangent,
        out Vector2 normal,
        out Color stripeColor)
    {
        int last = sampledArcLengths.Count - 1;
        while (cursor < last - 1 && sampledArcLengths[cursor + 1] < targetS)
        {
            cursor++;
        }

        float s0 = sampledArcLengths[cursor];
        float s1 = sampledArcLengths[cursor + 1];
        float span = s1 - s0;
        float t = span > 0.0001f ? Mathf.Clamp01((targetS - s0) / span) : 0f;

        position = Vector2.Lerp(sampledPoints[cursor], sampledPoints[cursor + 1], t);
        tangent = Vector2.Lerp(sampledTangents[cursor], sampledTangents[cursor + 1], t).normalized;
        if (tangent.sqrMagnitude < 0.0001f)
        {
            tangent = Vector2.up;
        }
        normal = new Vector2(-tangent.y, tangent.x);
        stripeColor = Color.Lerp(sampledStripeColors[cursor], sampledStripeColors[cursor + 1], t);
    }

    private static void AddStripTriangles(VertexHelper vh, int baseIdx, int sampleCount)
    {
        for (int i = 0; i < sampleCount - 1; i++)
        {
            int v0 = baseIdx + i * 2;
            int v1 = v0 + 1;
            int v2 = v0 + 2;
            int v3 = v0 + 3;

            vh.AddTriangle(v0, v1, v3);
            vh.AddTriangle(v0, v3, v2);
        }
    }

    private static void EmitRoundCap(
        VertexHelper vh,
        Vector2 center,
        Vector2 outwardDir,
        float radius,
        Color color,
        int segments)
    {
        if (radius <= 0.5f || segments < 4)
        {
            return;
        }

        Vector2 dir = outwardDir.sqrMagnitude > 0.0001f ? outwardDir.normalized : Vector2.up;
        Vector2 right = new Vector2(dir.y, -dir.x);

        int centerIdx = vh.currentVertCount;
        Color32 col32 = color;
        vh.AddVert(center, col32, new Vector2(0.5f, 0.5f));

        for (int i = 0; i <= segments; i++)
        {
            float angle = ((float)i / segments - 0.5f) * Mathf.PI;
            Vector2 offset = (dir * Mathf.Cos(angle) + right * Mathf.Sin(angle)) * radius;
            vh.AddVert(center + offset, col32, new Vector2(0.5f, 0.5f));
        }

        for (int i = 0; i < segments; i++)
        {
            vh.AddTriangle(centerIdx, centerIdx + 1 + i, centerIdx + 2 + i);
        }
    }
}
