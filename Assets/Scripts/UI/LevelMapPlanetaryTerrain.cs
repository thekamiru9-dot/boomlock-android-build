using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// İlk Köprü (Biyom 0) ve Buzul Dağı (Biyom 1) için 2.5D gezegensel zemin ve çevre prop varlıkları.
/// </summary>
[System.Serializable]
public struct PlanetaryMapAssets
{
    public Sprite terrainB0Meadow;
    public Sprite terrainB0ToB1Transition;
    public Sprite terrainB1Glacier;

    public Sprite propB0Bridge;
    public Sprite propB0Trees;
    public Sprite propB0Rocks;
    public Sprite propB0Cottage;

    public Sprite propB1Mountains;
    public Sprite propB1IceRocks;
    public Sprite propB1Pines;
    public Sprite propB1PassStructure;

    // Bütünleşik 3B izometrik dünya panelleri (5 adet: y=0..8000, 1200x1600 1:1 koordinat kilitli)
    public Sprite[] worldPanels;
}

/// <summary>
/// Alt ve üst kenarları yumuşak (smoothstep) tepe noktası alfası ile eriyen,
/// yatay dikiş çizgisi bırakmayan hafif zemin şeridi grafiği.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PlanetaryTerrainStripGraphic : MaskableGraphic
{
    private const int FadeSlices = 4;

    [SerializeField] private Sprite sprite;
    [SerializeField, Range(0f, 1f)] private float bottomFadeFraction;
    [SerializeField, Range(0f, 1f)] private float topFadeFraction;
    [SerializeField] private bool flipX;
    [SerializeField] private Color fallbackColor = Color.white;

    public override Texture mainTexture =>
        (sprite != null && sprite.texture != null) ? sprite.texture : s_WhiteTexture;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    public void Configure(
        Sprite stripSprite,
        float bottomFade,
        float topFade,
        bool horizontalFlip,
        Color tint,
        Color fallbackTint)
    {
        sprite = stripSprite;
        bottomFadeFraction = Mathf.Clamp01(bottomFade);
        topFadeFraction = Mathf.Clamp01(topFade);
        flipX = horizontalFlip;
        fallbackColor = fallbackTint;
        raycastTarget = false;
        color = tint;
        SetAllDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f)
        {
            return;
        }

        bool textured = sprite != null && sprite.texture != null;
        Vector4 uv = textured
            ? UnityEngine.Sprites.DataUtility.GetOuterUV(sprite)
            : new Vector4(0f, 0f, 1f, 1f);

        if (flipX)
        {
            float temp = uv.x;
            uv.x = uv.z;
            uv.z = temp;
        }

        Color tint = textured ? color : fallbackColor;
        float bottom = Mathf.Clamp01(bottomFadeFraction);
        float top = Mathf.Clamp01(topFadeFraction);

        // Geçiş bantlarının birbirinin üzerine taşmasını önle.
        float total = bottom + top;
        if (total > 1f)
        {
            bottom /= total;
            top = 1f - bottom;
        }

        AddRow(vh, rect, uv, tint, 0f, bottom > 0f ? 0f : 1f);

        if (bottom > 0f)
        {
            for (int i = 1; i <= FadeSlices; i++)
            {
                float t = i / (float)FadeSlices;
                AddRow(vh, rect, uv, tint, bottom * t, Mathf.SmoothStep(0f, 1f, t));
            }
        }

        if (1f - top > bottom)
        {
            AddRow(vh, rect, uv, tint, 1f - top, 1f);
        }

        if (top > 0f)
        {
            for (int i = 1; i <= FadeSlices; i++)
            {
                float t = i / (float)FadeSlices;
                AddRow(vh, rect, uv, tint, 1f - top * (1f - t), Mathf.SmoothStep(1f, 0f, t));
            }
        }
    }

    private static void AddRow(
        VertexHelper vh,
        Rect rect,
        Vector4 uv,
        Color tint,
        float fraction,
        float opacity)
    {
        int index = vh.currentVertCount;
        float y = Mathf.LerpUnclamped(rect.yMin, rect.yMax, fraction);
        float v = Mathf.LerpUnclamped(uv.y, uv.w, fraction);
        tint.a *= opacity;

        vh.AddVert(new Vector3(rect.xMin, y), tint, new Vector2(uv.x, v));
        vh.AddVert(new Vector3(rect.xMax, y), tint, new Vector2(uv.z, v));

        if (index == 0)
        {
            return;
        }

        vh.AddTriangle(index - 2, index, index + 1);
        vh.AddTriangle(index + 1, index - 1, index - 2);
    }
}

/// <summary>
/// L1..L30 arasında (ve L31 devir geçişine kadar) tek çizim çağrısında (1 draw call)
/// Catmull-Rom kıvrımlı yol şeridi, zemin gölgesi, taş/kar bordürü ve ilerleme taşlarını çizer.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PlanetaryCurvedRoadGraphic : MaskableGraphic
{
    private const int Steps = 10;
    private const int MaxNodes = 31;
    private const int MaxSamples = (MaxNodes - 1) * Steps + 1;
    private const int FadeStart = 29 * Steps;

    private static readonly Color ShadowColor = new Color32(48, 38, 52, 88);
    private static readonly Color MeadowCurbColor = new Color32(190, 148, 100, 255);
    private static readonly Color GlacierCurbColor = new Color32(137, 170, 194, 255);
    private static readonly Color MeadowPathColor = new Color32(255, 241, 206, 255);
    private static readonly Color GlacierPathColor = new Color32(234, 248, 255, 255);
    private static readonly Color StoneGoldColor = new Color32(231, 169, 61, 255);
    private static readonly Color StoneEmeraldColor = new Color32(45, 167, 124, 255);
    private static readonly Color StoneMutedColor = new Color32(128, 130, 135, 76);

    private readonly List<Vector2> samples = new List<Vector2>(MaxSamples);
    private readonly List<Vector2> normals = new List<Vector2>(MaxSamples);

    private int unlockedLevel = 1;
    private float transitionGateY = 3955f;
    private float handoffGateY = 7639f;

    public int SampledPointCount => samples.Count;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    /// <summary>
    /// Seviye düğüm konumlarından kıvrımlı Catmull-Rom yol omurgasını oluşturur.
    /// </summary>
    public void SetPath(
        IReadOnlyList<Vector2> positions,
        int unlockedLevelValue,
        float biome1GateY,
        float biome2GateY)
    {
        raycastTarget = false;
        unlockedLevel = Mathf.Max(1, unlockedLevelValue);
        transitionGateY = biome1GateY;
        handoffGateY = biome2GateY;
        samples.Clear();
        normals.Clear();

        int count = positions == null ? 0 : Mathf.Min(positions.Count, MaxNodes);

        // Uç noktaları yansıtarak eğrinin başlangıç ve bitiş yönünü doğal koru.
        for (int i = 0; i < count - 1; i++)
        {
            Vector2 b = positions[i];
            Vector2 c = positions[i + 1];
            Vector2 a = i > 0 ? positions[i - 1] : 2f * b - c;
            Vector2 d = i + 2 < count ? positions[i + 2] : 2f * c - b;

            Vector2 k1 = 0.5f * (c - a);
            Vector2 k2 = 0.5f * (2f * a - 5f * b + 4f * c - d);
            Vector2 k3 = 0.5f * (3f * (b - c) + d - a);

            for (int j = 0; j < Steps; j++)
            {
                float t = j / (float)Steps;
                samples.Add(b + t * (k1 + t * (k2 + t * k3)));
            }
        }

        if (count > 0)
        {
            samples.Add(positions[count - 1]);
        }

        Vector2 normal = Vector2.left;
        for (int i = 0; i < samples.Count; i++)
        {
            Vector2 direction = samples[Mathf.Min(i + 1, samples.Count - 1)]
                - samples[Mathf.Max(0, i - 1)];

            if (direction.sqrMagnitude > 0.000001f)
            {
                normal = new Vector2(-direction.y, direction.x).normalized;
            }

            normals.Add(normal);
        }

        SetVerticesDirty();
    }

    /// <summary>
    /// Açılan seviye değiştiğinde yalnızca yol taşlarının görünümünü sıfır tahsisatla yeniler.
    /// </summary>
    public void SetUnlockedLevel(int unlockedLevelValue)
    {
        int safe = Mathf.Max(1, unlockedLevelValue);
        if (unlockedLevel == safe)
        {
            return;
        }

        unlockedLevel = safe;
        SetVerticesDirty();
    }

    /// <summary>
    /// Verilen noktanın kıvrımlı yol merkez çizgisine olan en kısa mesafesini döndürür (sıfır GC).
    /// </summary>
    public float GetMinDistanceToRoad(Vector2 point)
    {
        if (samples.Count == 0)
        {
            return float.PositiveInfinity;
        }

        float bestSq = (point - samples[0]).sqrMagnitude;
        for (int i = 1; i < samples.Count; i++)
        {
            Vector2 a = samples[i - 1];
            Vector2 edge = samples[i] - a;
            float lengthSq = edge.sqrMagnitude;
            if (lengthSq <= 0f)
            {
                continue;
            }

            float t = Mathf.Clamp01(Vector2.Dot(point - a, edge) / lengthSq);
            float distSq = (point - (a + edge * t)).sqrMagnitude;
            if (distSq < bestSq)
            {
                bestSq = distSq;
            }
        }

        return Mathf.Sqrt(bestSq);
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (samples.Count < 2)
        {
            return;
        }

        // Katman A: 76px yumuşak kenarlı temas gölgesi
        DrawRibbon(vh, 38f, -6f, ShadowColor, ShadowColor, true);
        // Katman B: 60px kabartmalı taş / kar kenar bordürü
        DrawRibbon(vh, 30f, -2f, MeadowCurbColor, GlacierCurbColor, false);
        // Katman C: 44px güneşli kumtaşı -> buzul karı iç yol yüzeyi
        DrawRibbon(vh, 22f, 0f, MeadowPathColor, GlacierPathColor, false);
        // Katman D: İlerleme durumuna duyarlı adım taşları
        DrawSteppingStones(vh);
    }

    private float EvaluateHandoffFade(float sampleIndex, float sampleY)
    {
        float indexFade = Mathf.SmoothStep(1f, 0f, (sampleIndex - FadeStart) / Steps);
        float yFade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(handoffGateY - 120f, handoffGateY + 260f, sampleY));
        return Mathf.Min(indexFade, yFade);
    }

    private void DrawRibbon(
        VertexHelper vh,
        float halfWidth,
        float yOffset,
        Color meadow,
        Color glacier,
        bool featheredSkirt)
    {
        int stride = featheredSkirt ? 4 : 2;
        Color tint = color;

        for (int i = 0; i < samples.Count; i++)
        {
            Vector2 center = samples[i];
            float biomeBlend = Mathf.SmoothStep(0f, 1f, (center.y - transitionGateY + 320f) / 600f);
            float fade = EvaluateHandoffFade(i, center.y);
            Vector2 side = normals[i] * (halfWidth * fade);
            center.y += yOffset;

            Color fill = Color.LerpUnclamped(meadow, glacier, biomeBlend) * tint;
            fill.a *= fade;
            Color edge = fill;
            if (featheredSkirt)
            {
                edge.a = 0f;
            }

            int index = vh.currentVertCount;
            vh.AddVert(center + side, edge, Vector2.zero);
            if (featheredSkirt)
            {
                vh.AddVert(center + side * 0.68f, fill, Vector2.zero);
                vh.AddVert(center - side * 0.68f, fill, Vector2.zero);
            }
            vh.AddVert(center - side, edge, Vector2.zero);

            if (i > 0)
            {
                JoinRows(vh, index, stride);
            }
        }
    }

    private void DrawSteppingStones(VertexHelper vh)
    {
        Color gold = StoneGoldColor * color;
        Color emerald = StoneEmeraldColor * color;
        Color muted = StoneMutedColor * color;

        // Adım taşlarını eğri yay uzunluğu boyunca eşit aralıklarla yerleştir.
        for (int start = 0; start + Steps < samples.Count; start += Steps)
        {
            float length = 0f;
            for (int i = start; i < start + Steps; i++)
            {
                length += Vector2.Distance(samples[i], samples[i + 1]);
            }

            if (length < 8f)
            {
                continue;
            }

            bool isUnlockedSegment = (start / Steps + 2) <= unlockedLevel;
            int stoneCount = Mathf.Clamp(Mathf.RoundToInt(length / 32f), 1, 24);
            float spacing = length / stoneCount;
            float target = spacing * 0.5f;
            float traveled = 0f;

            for (int i = start; i < start + Steps; i++)
            {
                Vector2 delta = samples[i + 1] - samples[i];
                float span = delta.magnitude;
                if (span <= 0f)
                {
                    continue;
                }

                while (target <= traveled + span && target < length)
                {
                    float t = (target - traveled) / span;
                    Vector2 center = samples[i] + delta * t;
                    Vector2 forward = delta / span;
                    float fade = EvaluateHandoffFade(i + t, center.y);
                    if (fade > 0.02f)
                    {
                        float size = Mathf.Min(1f, spacing / 22f) * fade;
                        AddStone(vh, center, forward, size, isUnlockedSegment ? gold : muted, fade);
                        if (isUnlockedSegment)
                        {
                            AddStone(vh, center, forward, size * 0.68f, emerald, fade);
                        }
                    }

                    target += spacing;
                }

                traveled += span;
            }
        }
    }

    private static void AddStone(
        VertexHelper vh,
        Vector2 center,
        Vector2 forward,
        float size,
        Color tint,
        float fade)
    {
        Vector2 side = new Vector2(-forward.y, forward.x) * size;
        forward *= size;
        tint.a *= fade;

        for (int i = 0; i < 4; i++)
        {
            float y = i == 0 ? -7f : i == 1 ? -4f : i == 2 ? 4f : 7f;
            Vector2 row = center + forward * y;
            Vector2 width = side * (i == 0 || i == 3 ? 2f : 4.5f);
            int index = vh.currentVertCount;
            vh.AddVert(row + width, tint, Vector2.zero);
            vh.AddVert(row - width, tint, Vector2.zero);
            if (i > 0)
            {
                JoinRows(vh, index, 2);
            }
        }
    }

    private static void JoinRows(VertexHelper vh, int index, int stride)
    {
        for (int j = 0; j < stride - 1; j++)
        {
            int k = index + j;
            vh.AddTriangle(k - stride, k, k + 1);
            vh.AddTriangle(k + 1, k - stride + 1, k - stride);
        }
    }
}

/// <summary>
/// Ekranın üst ve alt kenarlarında dev küresel gezegen ufuk kavisi ve atmosfer ışığı çizer.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PlanetaryHorizonDomeGraphic : MaskableGraphic
{
    private const int Segments = 24;
    private const float Threshold = 0.002f;

    private Color skyTint;
    private Color rimTint;
    private Color bottomTint;
    private float visibility;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    public void SetDomeStyle(
        Color topSkyTint,
        Color topRimTint,
        Color bottomCurveTint,
        float visibilityValue)
    {
        raycastTarget = false;
        float clampedVis = Mathf.Clamp01(visibilityValue);

        if (Near(skyTint, topSkyTint)
            && Near(rimTint, topRimTint)
            && Near(bottomTint, bottomCurveTint)
            && Mathf.Abs(visibility - clampedVis) <= Threshold)
        {
            return;
        }

        skyTint = topSkyTint;
        rimTint = topRimTint;
        bottomTint = bottomCurveTint;
        visibility = clampedVis;
        SetVerticesDirty();
    }

    private static bool Near(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) <= Threshold
            && Mathf.Abs(a.g - b.g) <= Threshold
            && Mathf.Abs(a.b - b.b) <= Threshold
            && Mathf.Abs(a.a - b.a) <= Threshold;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect rect = rectTransform.rect;
        if (visibility <= 0f || rect.width <= 0f || rect.height <= 0f)
        {
            return;
        }

        Color tint = color;
        tint.a *= visibility;
        Color sky = skyTint * tint;
        Color rim = rimTint * tint;
        Color bottom = bottomTint * tint;
        float depth = Mathf.Min(rect.height * 0.24f, rect.width * 0.28f);

        for (int i = 0; i <= Segments; i++)
        {
            float u = i / (float)Segments;
            float t = 2f * u - 1f;
            float curve = t * t;
            float x = Mathf.LerpUnclamped(rect.xMin, rect.xMax, u);
            float limb = rect.yMax - depth * (0.24f + 0.76f * curve);
            float arc = rect.yMin + depth * (0.12f + 0.38f * curve);
            int index = vh.currentVertCount;

            // Üst atmosfer kubbesi ve aydınlık gezegen ufuk çizgisi.
            AddPoint(vh, x, rect.yMax, sky, 1f);
            AddPoint(vh, x, limb + depth * 0.12f, sky, 0.72f);
            AddPoint(vh, x, limb + depth * 0.035f, rim, 0.62f);
            AddPoint(vh, x, limb, rim, 1f);
            AddPoint(vh, x, limb - depth * 0.045f, rim, 0.32f);
            AddPoint(vh, x, limb - depth * 0.22f, rim, 0f);

            // Alt kenarda küre kavisini destekleyen yumuşak gölgelenme.
            AddPoint(vh, x, arc + depth * 0.18f, bottom, 0f);
            AddPoint(vh, x, arc, bottom, 0.65f);
            AddPoint(vh, x, rect.yMin, bottom, 1f);

            if (i == 0)
            {
                continue;
            }

            for (int j = 0; j < 8; j++)
            {
                if (j == 5)
                {
                    continue;
                }

                int k = index + j;
                vh.AddTriangle(k - 9, k, k + 1);
                vh.AddTriangle(k + 1, k - 8, k - 9);
            }
        }
    }

    private static void AddPoint(VertexHelper vh, float x, float y, Color tint, float opacity)
    {
        tint.a *= opacity;
        vh.AddVert(new Vector3(x, y), tint, Vector2.zero);
    }
}

/// <summary>
/// BoomLock Mobil seviye haritasında Biyom 0 (İlk Köprü, L1-15) ve Biyom 1 (Buzul Dağı, L16-30)
/// boyunca kesintisiz 2.5D gezegensel zemin, organik kıvrımlı yol, çarpışmasız yerleşimli çevre
/// objeleri, yaşayan su/buz parıltıları ve küresel yüzey dönüşü (spherical roll) sağlar.
/// Biyom 2-6 (L31-100) düzenine dokunmadan yumuşakça devreder.
/// </summary>
public class LevelMapPlanetaryTerrain : MonoBehaviour
{
    [Header("2.5D Gezegensel Zemin ve Çevre Varlıkları")]
    [SerializeField] private PlanetaryMapAssets assets;

    private const float TerrainWidth = 1260f;
    private const float UnifiedWorldPanelWidth = 1200f;
    private const float UnifiedWorldPanelHeight = 1600f;

    private readonly List<GameObject> worldPanelObjects = new List<GameObject>(16);
    private readonly List<RectTransform> worldPanelRects = new List<RectTransform>(16);
    private float lastSyncedPanelWidth = -1f;

    public int ValidUnifiedPanelCount
    {
        get
        {
            if (assets.worldPanels == null) return 0;
            int count = 0;
            for (int i = 0; i < assets.worldPanels.Length; i++)
            {
                if (assets.worldPanels[i] != null) count++;
                else break;
            }
            return count;
        }
    }

    public bool HasUnifiedWorldPanels => ValidUnifiedPanelCount >= 5;
    public bool HasFullWorldPanels => ValidUnifiedPanelCount >= 16;
    private const float NodeClearance = 132f;
    private const float GateClearance = 165f;
    private const float RoadClearance = 48f;
    private const float EdgeLimit = 515f;
    private const int PlanetaryLevelCount = 30;
    private const int RoadNodeCount = 31;
    private const int TargetPropCount = 21;
    private const int SparkleCount = 12;

    private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);

    // Yedek zemin ve atmosfer ufuk tonları
    private static readonly Color MeadowFallbackTint = new Color(0.52f, 0.78f, 0.45f, 1f);
    private static readonly Color TransitionFallbackTint = new Color(0.68f, 0.79f, 0.74f, 1f);
    private static readonly Color GlacierFallbackTint = new Color(0.79f, 0.91f, 0.98f, 1f);

    private static readonly Color DomeSkyB0 = new Color(0.66f, 0.88f, 0.99f, 0.36f);
    private static readonly Color DomeRimB0 = new Color(0.96f, 0.99f, 1.00f, 0.28f);
    private static readonly Color DomeBottomB0 = new Color(0.09f, 0.27f, 0.23f, 0.22f);

    private static readonly Color DomeSkyB1 = new Color(0.58f, 0.83f, 0.98f, 0.40f);
    private static readonly Color DomeRimB1 = new Color(0.91f, 0.98f, 1.00f, 0.34f);
    private static readonly Color DomeBottomB1 = new Color(0.08f, 0.21f, 0.36f, 0.24f);

    private sealed class PropEntry
    {
        public RectTransform rect;
        public Vector2 position;
        public Sprite sprite;
        public float size;
        public float sign = 1f;
        public bool isHeroBridge;
        public int biomeIndex;
    }

    private sealed class PedestalEntry
    {
        public RectTransform rect;
        public Vector2 position;
        public int levelIndex;
        public bool hasModifiedTransform;
    }

    private struct SparkleEntry
    {
        public RectTransform rect;
        public CanvasRenderer renderer;
        public Vector2 position;
        public float phase;
        public float speed;
    }

    private readonly List<Vector2> roadNodes = new List<Vector2>(RoadNodeCount);
    private readonly List<float> gates = new List<float>(8);
    private readonly List<PropEntry> props = new List<PropEntry>(48);
    private readonly List<PedestalEntry> pedestals = new List<PedestalEntry>(100);
    private readonly SparkleEntry[] sparkles = new SparkleEntry[SparkleCount];

    private RectTransform terrainRoot;
    private RectTransform roadRoot;
    private RectTransform propsRoot;
    private PlanetaryCurvedRoadGraphic roadGraphic;
    private PlanetaryHorizonDomeGraphic domeGraphic;

    private Sprite diamondSprite;
    private Sprite shadowSprite;
    private Texture2D diamondTexture;
    private Texture2D shadowTexture;

    private int unlockedLevel = 1;
    private float elapsed;
    private float lastBottom;
    private float lastHeight;
    private float lastProbe;
    private bool surfaceDirty = true;

    public bool IsInitialized => terrainRoot != null && propsRoot != null && (HasUnifiedWorldPanels || roadGraphic != null);

    public bool HasAnyTerrainAssets =>
        HasUnifiedWorldPanels
        || assets.terrainB0Meadow != null
        || assets.terrainB0ToB1Transition != null
        || assets.terrainB1Glacier != null;

    public int ActiveTerrainStripCount { get; private set; }
    public int PlacedBiome0PropCount { get; private set; }
    public int PlacedBiome1PropCount { get; private set; }
    public float PlanetaryCoverageMaxY => gates.Count >= 3 ? gates[2] + 260f : 7899f;

    /// <summary>
    /// Gezegensel zemin, kıvrımlı yol, 2.5D çevre objeleri ve ufuk kubbesi katmanlarını kurar.
    /// </summary>
    public void Initialize(
        Transform contentParent,
        Transform horizonOverlayParent,
        PlanetaryMapAssets mapAssets,
        IReadOnlyList<Vector2> nodePositions,
        IReadOnlyList<float> biomeGateYFromBottom,
        int initialUnlockedLevel = 1)
    {
        ClearRegisteredPedestals();
        ReleaseLayers();
        roadNodes.Clear();
        gates.Clear();

        assets = mapAssets;
        unlockedLevel = Mathf.Clamp(initialUnlockedLevel, 1, 100);

        if (nodePositions != null)
        {
            int copyCount = Mathf.Min(RoadNodeCount, nodePositions.Count);
            for (int i = 0; i < copyCount; i++)
            {
                roadNodes.Add(nodePositions[i]);
            }
        }

        if (biomeGateYFromBottom != null)
        {
            for (int i = 0; i < biomeGateYFromBottom.Count; i++)
            {
                gates.Add(biomeGateYFromBottom[i]);
            }
        }

        if (gates.Count == 0) gates.Add(270f);
        if (gates.Count == 1) gates.Add(3955f);
        if (gates.Count == 2) gates.Add(7639f);

        if (contentParent != null)
        {
            BuildLayers(contentParent, horizonOverlayParent);
        }
    }

    /// <summary>
    /// Gezegensel varlık paketini günceller ve harita kurulmuşsa zemin/prop katmanlarını yeniler.
    /// </summary>
    public void SetAssets(PlanetaryMapAssets mapAssets)
    {
        assets = mapAssets;
        if (!IsInitialized)
        {
            return;
        }

        Transform contentParent = terrainRoot.parent;
        Transform overlayParent = domeGraphic != null ? domeGraphic.transform.parent : null;
        ReleaseLayers();
        if (contentParent != null)
        {
            BuildLayers(contentParent, overlayParent);
        }
    }

    /// <summary>
    /// Geniş ekran/tablet oranlarında sağdan ve soldan arka plan boşluğu oluşmaması için
    /// 16 panelli bütünleşik haritanın yatay genişliğini görünüm alanına göre kilitler (Y koordinatları değişmez, sıfır GC).
    /// </summary>
    public void SyncPanelWidthToViewport(float viewportWidth)
    {
        if (worldPanelRects.Count == 0 || viewportWidth <= 10f)
        {
            return;
        }

        float targetWidth = Mathf.Max(UnifiedWorldPanelWidth, viewportWidth + 24f);
        if (Mathf.Abs(targetWidth - lastSyncedPanelWidth) <= 0.5f)
        {
            return;
        }

        lastSyncedPanelWidth = targetWidth;
        for (int i = 0; i < worldPanelRects.Count; i++)
        {
            RectTransform rt = worldPanelRects[i];
            if (rt != null)
            {
                rt.sizeDelta = new Vector2(targetWidth, UnifiedWorldPanelHeight);
            }
        }
    }

    /// <summary>
    /// Açılan seviye değiştiğinde kıvrımlı yol üzerindeki adım taşlarını sıfır tahsisatla günceller.
    /// </summary>
    public void SetUnlockedLevel(int level)
    {
        int clamped = Mathf.Clamp(level, 1, 100);
        if (unlockedLevel == clamped)
        {
            return;
        }

        unlockedLevel = clamped;
        if (roadGraphic != null)
        {
            roadGraphic.SetUnlockedLevel(unlockedLevel);
        }
    }

    /// <summary>
    /// Kayıtlı seviye kaidelerini orijinal konum ve ölçeğine döndürüp listeyi temizler.
    /// </summary>
    public void ClearRegisteredPedestals()
    {
        for (int i = 0; i < pedestals.Count; i++)
        {
            PedestalEntry entry = pedestals[i];
            if (entry.rect != null && entry.hasModifiedTransform)
            {
                entry.rect.anchoredPosition = entry.position;
                entry.rect.localScale = Vector3.one;
            }
        }

        pedestals.Clear();
        surfaceDirty = true;
    }

    /// <summary>
    /// Küresel yüzey dönüşü (spherical roll) uygulanacak seviye kaidesini kaydeder.
    /// </summary>
    public void RegisterLevelPedestal(int levelIndex, RectTransform rt, Vector2 basePos)
    {
        if (rt == null)
        {
            return;
        }

        for (int i = 0; i < pedestals.Count; i++)
        {
            PedestalEntry entry = pedestals[i];
            if (entry.rect != rt && entry.levelIndex != levelIndex)
            {
                continue;
            }

            if (entry.rect != null && entry.rect != rt && entry.hasModifiedTransform)
            {
                entry.rect.anchoredPosition = entry.position;
                entry.rect.localScale = Vector3.one;
            }

            entry.rect = rt;
            entry.levelIndex = levelIndex;
            entry.position = basePos;
            entry.hasModifiedTransform = false;
            surfaceDirty = true;
            return;
        }

        pedestals.Add(new PedestalEntry
        {
            rect = rt,
            levelIndex = levelIndex,
            position = basePos,
            hasModifiedTransform = false
        });
        surfaceDirty = true;
    }

    /// <summary>
    /// Verilen harita noktası için küresel gezegen kavis pozisyonu ve ölçeğini sıfır GC ile hesaplar.
    /// Biyom 2 ve sonrası için dönüş etkisi pürüzsüzce 0'a iner.
    /// </summary>
    public bool EvaluatePlanetaryTransform(
        Vector2 basePos,
        float currentBottom,
        float viewH,
        out Vector2 curvedPos,
        out float scale)
    {
        curvedPos = basePos;
        scale = 1f;
        float maxCoverageY = HasFullWorldPanels ? (ValidUnifiedPanelCount * UnifiedWorldPanelHeight) : PlanetaryCoverageMaxY;
        if (viewH <= 0f || gates.Count < 3 || basePos.y >= maxCoverageY)
        {
            return false;
        }

        float crestY = currentBottom + viewH * 0.43f;
        float u = Mathf.Clamp((basePos.y - crestY) / (viewH * 0.58f), -1.15f, 1.15f);
        float u2 = u * u;
        float u2Clamped = Mathf.Clamp01(u2);

        float weight = 1f;
        if (!HasFullWorldPanels)
        {
            float fade = Mathf.InverseLerp(gates[2] - 220f, gates[2] + 260f, basePos.y);
            weight = 1f - Mathf.SmoothStep(0f, 1f, fade);
        }

        if (HasUnifiedWorldPanels)
        {
            // Bütünleşik 3B izometrik dünya panellerinde taş platformlar 3B yol yuvalarına 1:1 kilitli kalır.
            curvedPos = basePos;
            scale = Mathf.LerpUnclamped(1f, 1f - 0.055f * u2Clamped, weight);
            return weight > 0f;
        }

        float rawScale = 1f - 0.115f * u2Clamped;
        float rawX = basePos.x * (1f - 0.085f * u2Clamped);
        float rawY = basePos.y - u * u2 * 26f;

        curvedPos = Vector2.LerpUnclamped(basePos, new Vector2(rawX, rawY), weight);
        scale = Mathf.LerpUnclamped(1f, rawScale, weight);
        return weight > 0f;
    }

    /// <summary>
    /// Her kare görünür kaide ve çevre objelerine küresel gezegen dönüşü uygular,
    /// ekran dışı objeleri kapatır, ortam parıltılarını ve ufuk kubbesini günceller (sıfır GC).
    /// </summary>
    public void UpdatePlanetarySurface(
        float currentBottom,
        float viewH,
        float probeY,
        float dt,
        bool force = false)
    {
        if (!IsInitialized || viewH <= 0f)
        {
            return;
        }

        float rollLow = currentBottom - 400f;
        float rollHigh = currentBottom + viewH + 400f;
        float cullHalfSpan = viewH * 1.35f;

        bool cameraMoved = force
            || surfaceDirty
            || !Mathf.Approximately(currentBottom, lastBottom)
            || !Mathf.Approximately(viewH, lastHeight)
            || !Mathf.Approximately(probeY, lastProbe);

        if (cameraMoved)
        {
            float coverageMaxY = HasFullWorldPanels ? (ValidUnifiedPanelCount * UnifiedWorldPanelHeight) : PlanetaryCoverageMaxY;

            // 16 panelli bütünleşik dünyada yalnızca ekrana yakın 2-3 paneli aktif tut (mobil 60 FPS).
            if (worldPanelObjects.Count > 0)
            {
                float panelCullHalf = viewH + UnifiedWorldPanelHeight * 1.15f;
                for (int p = 0; p < worldPanelObjects.Count; p++)
                {
                    GameObject panelObj = worldPanelObjects[p];
                    if (panelObj == null) continue;
                    float panelCenterY = (p + 0.5f) * UnifiedWorldPanelHeight;
                    bool vis = Mathf.Abs(panelCenterY - probeY) <= panelCullHalf;
                    if (panelObj.activeSelf != vis)
                    {
                        panelObj.SetActive(vis);
                    }
                }
            }

            // Görünür seviye kaidelerine küresel kavis uygula; Biyom 2-6 kaidelerine hiç dokunma.
            for (int i = 0; i < pedestals.Count; i++)
            {
                PedestalEntry entry = pedestals[i];
                if (entry.rect == null)
                {
                    continue;
                }

                bool inPlanetaryRegion = entry.position.y < coverageMaxY;
                bool inRollBand = inPlanetaryRegion && entry.position.y >= rollLow && entry.position.y <= rollHigh;

                if (inRollBand)
                {
                    EvaluatePlanetaryTransform(entry.position, currentBottom, viewH, out Vector2 pos, out float scale);
                    entry.rect.anchoredPosition = pos;
                    entry.rect.localScale = new Vector3(scale, scale, 1f);
                    entry.hasModifiedTransform = true;
                }
                else if (entry.hasModifiedTransform)
                {
                    entry.rect.anchoredPosition = entry.position;
                    entry.rect.localScale = Vector3.one;
                    entry.hasModifiedTransform = false;
                }
            }

            // Çevre objelerinde görünüm alanı kırpması (culling) ve küresel dönüş.
            for (int i = 0; i < props.Count; i++)
            {
                PropEntry entry = props[i];
                if (entry.rect == null)
                {
                    continue;
                }

                bool visible = Mathf.Abs(entry.position.y - probeY) <= cullHalfSpan;
                if (entry.rect.gameObject.activeSelf != visible)
                {
                    entry.rect.gameObject.SetActive(visible);
                }

                if (!visible)
                {
                    continue;
                }

                Vector2 pos = entry.position;
                float scale = 1f;
                if (entry.position.y >= rollLow && entry.position.y <= rollHigh)
                {
                    EvaluatePlanetaryTransform(entry.position, currentBottom, viewH, out pos, out scale);
                }

                entry.rect.anchoredPosition = pos;
                entry.rect.localScale = new Vector3(scale * entry.sign, scale, 1f);
            }

            // Gezegen ufuk kubbesi: İlk Köprü -> Buzul Dağı renk geçişi ve Biyom 2'de yumuşak sönme.
            if (domeGraphic != null)
            {
                float biomeBlend = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(gates[1] - 480f, gates[1] + 480f, probeY));
                float domeVisibility = HasFullWorldPanels
                    ? 0.85f
                    : (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(gates[2] - 340f, gates[2] + 380f, probeY)));

                Color sky = Color.LerpUnclamped(DomeSkyB0, DomeSkyB1, biomeBlend);
                Color rim = Color.LerpUnclamped(DomeRimB0, DomeRimB1, biomeBlend);
                Color bottom = Color.LerpUnclamped(DomeBottomB0, DomeBottomB1, biomeBlend);
                domeGraphic.SetDomeStyle(sky, rim, bottom, domeVisibility);
            }

            lastBottom = currentBottom;
            lastHeight = viewH;
            lastProbe = probeY;
            surfaceDirty = false;
        }

        // Yaşayan nehir ve buz kristali parıltıları (sıfır tahsisat).
        elapsed = Mathf.Repeat(elapsed + Mathf.Max(0f, dt), Mathf.PI * 100f);
        for (int i = 0; i < SparkleCount; i++)
        {
            ref SparkleEntry sparkle = ref sparkles[i];
            if (sparkle.rect == null || sparkle.renderer == null)
            {
                continue;
            }

            bool visible = Mathf.Abs(sparkle.position.y - probeY) <= cullHalfSpan;
            if (sparkle.rect.gameObject.activeSelf != visible)
            {
                sparkle.rect.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                continue;
            }

            EvaluatePlanetaryTransform(sparkle.position, currentBottom, viewH, out Vector2 pos, out float scale);
            float wave = 0.5f + 0.5f * Mathf.Sin(elapsed * sparkle.speed + sparkle.phase);
            float pulse = wave * wave;
            float glintScale = scale * (0.82f + 0.32f * pulse);

            sparkle.rect.anchoredPosition = pos;
            sparkle.rect.localScale = new Vector3(glintScale, glintScale, 1f);
            sparkle.rect.localRotation = Quaternion.Euler(0f, 0f, 19f * Mathf.Sin(elapsed * 0.4f + sparkle.phase));
            sparkle.renderer.SetAlpha(0.08f + 0.82f * pulse);
        }
    }

    /// <summary>
    /// Aktif zemin şeritlerini, biyom başına çevre objesi sayılarını, kahraman köprüsünü
    /// ve düğüm/kapı/kenar açıklıklarını doğrulayan teşhis özetini döndürür.
    /// </summary>
    public string RunSelfAudit(IReadOnlyList<Vector2> nodePositions)
    {
        if (HasUnifiedWorldPanels)
        {
            int expected = ValidUnifiedPanelCount;
            bool unifiedOk = IsInitialized && ActiveTerrainStripCount == expected && props.Count == 0;
            return $"PlanetaryTerrain | unifiedWorldPanels={ActiveTerrainStripCount}/{expected} | floatingStickers={props.Count} | {(unifiedOk ? "PASS" : "WARN")}";
        }

        IReadOnlyList<Vector2> positions = nodePositions != null ? nodePositions : roadNodes;
        int checkNodeCount = Mathf.Min(PlanetaryLevelCount, positions.Count);

        float minNodeDist = float.PositiveInfinity;
        float minNodeMargin = float.PositiveInfinity;
        float minNodeRequiredAtClosest = 0f;
        float minGateDist = float.PositiveInfinity;
        float maxOuterEdge = 0f;
        bool heroBridgePlaced = false;
        bool allNonHeroValid = true;

        for (int i = 0; i < props.Count; i++)
        {
            PropEntry entry = props[i];
            Vector2 pos = entry.position;

            if (entry.isHeroBridge)
            {
                heroBridgePlaced = checkNodeCount >= 6
                    && HeroBridgeFits(pos, positions)
                    && (pos - (positions[4] + positions[5]) * 0.5f).sqrMagnitude < 0.01f;
                continue;
            }

            if (roadGraphic == null || !FitsZeroCollision(pos, entry.size, positions, entry))
            {
                allNonHeroValid = false;
            }

            float outerEdge = Mathf.Abs(pos.x) + entry.size * 0.42f;
            if (outerEdge > maxOuterEdge)
            {
                maxOuterEdge = outerEdge;
            }

            float requiredForProp = NodeClearance + entry.size * 0.16f;
            for (int j = 0; j < checkNodeCount; j++)
            {
                float dist = Vector2.Distance(pos, positions[j]);
                float margin = dist - requiredForProp;
                if (margin < minNodeMargin)
                {
                    minNodeMargin = margin;
                }
                if (dist < minNodeDist)
                {
                    minNodeDist = dist;
                    minNodeRequiredAtClosest = requiredForProp;
                }
            }

            for (int j = 0; j < gates.Count; j++)
            {
                float gDist = Mathf.Abs(pos.y - (gates[j] + 102f));
                if (gDist < minGateDist)
                {
                    minGateDist = gDist;
                }
            }
        }

        bool expectsHeroBridge = assets.propB0Bridge != null;
        bool valid = IsInitialized
            && checkNodeCount == PlanetaryLevelCount
            && ActiveTerrainStripCount == 5
            && PlacedBiome0PropCount >= 18 && PlacedBiome0PropCount <= 24
            && PlacedBiome1PropCount >= 18 && PlacedBiome1PropCount <= 24
            && allNonHeroValid
            && (!expectsHeroBridge || heroBridgePlaced)
            && minNodeMargin >= 0f
            && minGateDist >= GateClearance
            && maxOuterEdge <= EdgeLimit;

        int roadSamples = roadGraphic != null ? roadGraphic.SampledPointCount : 0;

        return System.FormattableString.Invariant(
            $"PlanetaryTerrain | strips={ActiveTerrainStripCount}/5 | roadSamples={roadSamples} | B0={PlacedBiome0PropCount} | B1={PlacedBiome1PropCount} | heroBridge={heroBridgePlaced} | minNode={minNodeDist:F1} (req={minNodeRequiredAtClosest:F1}, minMargin={minNodeMargin:F1}) | minGate={minGateDist:F1} (req={GateClearance:F0}) | maxEdge={maxOuterEdge:F1}/{EdgeLimit:F0} | {(valid ? "PASS" : "WARN")}");
    }

    private void BuildLayers(Transform contentParent, Transform horizonOverlayParent)
    {
        // Katmanlar Content içinde en arkaya (0, 1, 2) yerleşir: Zemin -> Kıvrımlı Yol -> 2.5D Objeler.
        terrainRoot = CreateLayer("WorldTerrainLayer", contentParent, 0);
        roadRoot = CreateLayer("WorldRoadLayer", contentParent, 1);
        propsRoot = CreateLayer("PlanetaryPropsLayer", contentParent, 2);

        if (HasUnifiedWorldPanels)
        {
            worldPanelObjects.Clear();
            worldPanelRects.Clear();
            lastSyncedPanelWidth = -1f;
            int panelCount = ValidUnifiedPanelCount;
            bool isFullWorld = panelCount >= 16;
            // Tek parça bütünleşik 3B Blender dünyasından 1:1 kilitli, ek-izsiz izometrik paneller.
            for (int p = 0; p < panelCount; p++)
            {
                float yMin = p * UnifiedWorldPanelHeight;
                float yMax = (p + 1) * UnifiedWorldPanelHeight;
                float topFade = (!isFullWorld && p == panelCount - 1) ? 0.22f : 0f;
                AddUnifiedWorldPanel(p, assets.worldPanels[p], yMin, yMax, topFade);
            }

            BuildPlanetaryHorizonDome(horizonOverlayParent);
            EnsureProceduralSprites();
            BuildAmbientSparkles();

            elapsed = 0f;
            surfaceDirty = true;
            return;
        }

        if (HasAnyTerrainAssets)
        {
            AddTerrainStrip(0, assets.terrainB0Meadow, -180f, 2050f, false, 0.08f, 0.02f, MeadowFallbackTint);
            AddTerrainStrip(1, assets.terrainB0Meadow, 1850f, 3880f, true, 0.09f, 0.02f, MeadowFallbackTint);
            AddTerrainStrip(3, assets.terrainB1Glacier, 4260f, 6080f, false, 0.02f, 0.02f, GlacierFallbackTint);
            // Geçiş şeridi Strip 1 ve Strip 3 üzerinde çizilir; böylece birleşik alfa her noktada %100 kalır.
            AddTerrainStrip(2, assets.terrainB0ToB1Transition, 3540f, 4560f, false, 0.28f, 0.26f, TransitionFallbackTint);
            AddTerrainStrip(4, assets.terrainB1Glacier, 5880f, 7760f, true, 0.095f, 0.14f, GlacierFallbackTint);
        }

        RectTransform roadRt = CreateRect(
            "PlanetaryCurvedRoad",
            roadRoot,
            Vector2.zero,
            new Vector2(TerrainWidth, gates[2] + 450f),
            BottomCenter);
        roadGraphic = roadRt.gameObject.AddComponent<PlanetaryCurvedRoadGraphic>();
        roadGraphic.SetPath(roadNodes, unlockedLevel, gates[1], gates[2]);

        BuildPlanetaryHorizonDome(horizonOverlayParent);

        EnsureProceduralSprites();
        BuildPlanetaryProps();
        BuildAmbientSparkles();

        elapsed = 0f;
        surfaceDirty = true;
    }

    private void BuildPlanetaryHorizonDome(Transform horizonOverlayParent)
    {
        if (horizonOverlayParent == null)
        {
            return;
        }

        RectTransform overlayRt = CreateLayer("PlanetaryHorizonDomeOverlay", horizonOverlayParent, -1);
        domeGraphic = overlayRt.gameObject.AddComponent<PlanetaryHorizonDomeGraphic>();
        domeGraphic.SetDomeStyle(DomeSkyB0, DomeRimB0, DomeBottomB0, 1f);
    }

    private void AddTerrainStrip(
        int stripIndex,
        Sprite stripSprite,
        float yMin,
        float yMax,
        bool flipX,
        float bottomFade,
        float topFade,
        Color fallbackTint)
    {
        RectTransform rt = CreateRect(
            "TerrainStrip_" + stripIndex,
            terrainRoot,
            new Vector2(0f, yMin),
            new Vector2(TerrainWidth, yMax - yMin),
            BottomCenter);

        PlanetaryTerrainStripGraphic strip = rt.gameObject.AddComponent<PlanetaryTerrainStripGraphic>();
        strip.Configure(stripSprite, bottomFade, topFade, flipX, Color.white, fallbackTint);
        ActiveTerrainStripCount++;
    }

    private void AddUnifiedWorldPanel(int panelIndex, Sprite panelSprite, float yMin, float yMax, float topFade)
    {
        RectTransform rt = CreateRect(
            "UnifiedWorldPanel_" + panelIndex,
            terrainRoot,
            new Vector2(0f, yMin),
            new Vector2(UnifiedWorldPanelWidth, yMax - yMin),
            BottomCenter);

        PlanetaryTerrainStripGraphic strip = rt.gameObject.AddComponent<PlanetaryTerrainStripGraphic>();
        strip.Configure(panelSprite, 0f, topFade, false, Color.white, panelIndex < 2 ? MeadowFallbackTint : GlacierFallbackTint);
        worldPanelObjects.Add(rt.gameObject);
        worldPanelRects.Add(rt);
        ActiveTerrainStripCount++;
    }

    private void BuildPlanetaryProps()
    {
        Sprite bridge = assets.propB0Bridge;
        Sprite trees = assets.propB0Trees;
        Sprite rocks = assets.propB0Rocks;
        Sprite cottage = assets.propB0Cottage;
        Sprite mountains = assets.propB1Mountains;
        Sprite iceRocks = assets.propB1IceRocks;
        Sprite pines = assets.propB1Pines;
        Sprite passStructure = assets.propB1PassStructure;

        // 1. İlk Köprü Kahraman Köprü Anı: L5 ile L6 arasındaki nehir geçişi ortasında.
        if (bridge != null && roadNodes.Count >= 6)
        {
            Vector2 bridgeMid = (roadNodes[4] + roadNodes[5]) * 0.5f;
            if (HeroBridgeFits(bridgeMid, roadNodes))
            {
                props.Add(new PropEntry
                {
                    position = bridgeMid,
                    sprite = bridge,
                    size = 235f,
                    sign = 1f,
                    isHeroBridge = true,
                    biomeIndex = 0
                });
            }
        }

        // İlk Köprü seçkin odak objeleri (üst vadi köprüsü, kır evi, ağaç ve kaya kümeleri).
        OfferProp(bridge, 0, 265f, 2950f, 218f, 395f);
        OfferProp(cottage, 0, -325f, 985f, 248f, 280f);
        OfferProp(cottage, 0, 335f, 3440f, 224f, 270f);
        OfferProp(trees, 0, 355f, 685f, 265f, 150f);
        OfferProp(trees, 0, -330f, 1920f, 252f, 220f);
        OfferProp(rocks, 0, 365f, 2160f, 196f, 200f);
        FillBiomeProps(0, 0, trees, rocks, cottage);
        PlacedBiome0PropCount = props.Count;

        // 2. Buzul Dağı seçkin odak objeleri (L22-24 ve L29-30 geçit yapıları + dış sırt dağları).
        float lowerPassY = roadNodes.Count >= 24 ? (roadNodes[21].y + roadNodes[23].y) * 0.5f : 5766f;
        float upperPassY = roadNodes.Count >= 30 ? (roadNodes[28].y + roadNodes[29].y) * 0.5f : 7184f;
        OfferProp(passStructure, 1, -315f, lowerPassY, 246f, 260f);
        OfferProp(passStructure, 1, 315f, upperPassY, 232f, 230f);
        OfferProp(mountains, 1, -380f, 6920f, 312f, 270f);
        OfferProp(mountains, 1, 380f, 6540f, 300f, 290f);
        OfferProp(mountains, 1, -375f, 5160f, 286f, 275f);
        OfferProp(mountains, 1, 370f, 4580f, 276f, 255f);
        FillBiomeProps(1, PlacedBiome0PropCount, pines, iceRocks, mountains);
        PlacedBiome1PropCount = props.Count - PlacedBiome0PropCount;

        // Yüksek Y değerindeki objeler önce çizilir (arkada), alçak Y önde kalır (2.5D derinlik sırası).
        props.Sort((a, b) => b.position.y.CompareTo(a.position.y));
        for (int i = 0; i < props.Count; i++)
        {
            InstantiatePropVisual(props[i], i);
        }
    }

    private void FillBiomeProps(int biomeIndex, int biomeStartIndex, Sprite primary, Sprite secondary, Sprite accent)
    {
        if (primary == null && secondary == null && accent == null)
        {
            return;
        }

        float low = gates[biomeIndex] + 275f;
        float high = gates[biomeIndex + 1] - 75f;

        // İlk geçiş: organik yarı-rastgele (golden ratio) dağılım ile dengeli yerleştirme.
        for (int i = 0; i < 96 && props.Count - biomeStartIndex < TargetPropCount; i++)
        {
            float y = Mathf.Lerp(low, high, Mathf.Repeat(0.047f + i * 0.381966f, 1f));
            float x = (i % 2 == 0 ? -1f : 1f) * (230f + 155f * Mathf.Repeat(i * 0.754878f, 1f));
            Sprite art = SelectBiomePropSprite(i, primary, secondary, accent);
            if (art == null)
            {
                continue;
            }

            bool isCompact = art == secondary;
            float size = (isCompact ? 162f : 192f) + 74f * Mathf.Repeat(i * 0.56984f, 1f);
            OfferProp(art, biomeIndex, x, y, size, 235f);
        }

        // Yedek deterministik ızgara taraması: her biyomun en az 18-21 objeye ulaşmasını garanti eder.
        int gridIndex = 0;
        for (float candY = low; candY <= high && props.Count - biomeStartIndex < TargetPropCount; candY += 82f)
        {
            Sprite art = SelectBiomePropSprite(gridIndex + 1, primary, secondary, accent);
            if (art == null)
            {
                gridIndex++;
                continue;
            }

            float size = (art == secondary) ? 166f : 190f;
            float maxX = EdgeLimit - size * 0.42f;
            float sideSign = (gridIndex % 2 == 0) ? -1f : 1f;

            if (!TryPlaceAtCandidate(art, biomeIndex, sideSign * maxX, candY, size))
            {
                if (!TryPlaceAtCandidate(art, biomeIndex, -sideSign * maxX, candY, size))
                {
                    TryPlaceAtCandidate(art, biomeIndex, sideSign * (maxX * 0.55f), candY, 160f);
                }
            }

            gridIndex++;
        }
    }

    private static Sprite SelectBiomePropSprite(int index, Sprite primary, Sprite secondary, Sprite accent)
    {
        int slot = index % 7;
        Sprite chosen = slot == 1 || slot == 4
            ? secondary
            : (slot == 6 && accent != null ? accent : primary);

        if (chosen != null) return chosen;
        if (primary != null) return primary;
        if (secondary != null) return secondary;
        return accent;
    }

    private bool TryPlaceAtCandidate(Sprite sprite, int biomeIndex, float x, float y, float size)
    {
        float clampedSize = Mathf.Clamp(size, 155f, 315f);
        float maxEdge = EdgeLimit - clampedSize * 0.42f;
        Vector2 pos = new Vector2(Mathf.Clamp(x, -maxEdge, maxEdge), y);
        if (!FitsZeroCollision(pos, clampedSize, roadNodes, null))
        {
            return false;
        }

        props.Add(new PropEntry
        {
            sprite = sprite,
            position = pos,
            size = clampedSize,
            sign = (props.Count % 5 == 2 || props.Count % 7 == 4) ? -1f : 1f,
            isHeroBridge = false,
            biomeIndex = biomeIndex
        });
        return true;
    }

    private void OfferProp(Sprite sprite, int biomeIndex, float x, float y, float size, float searchReach)
    {
        if (sprite == null)
        {
            return;
        }

        float low = Mathf.Max(gates[biomeIndex] + 102f + GateClearance, y - searchReach);
        float high = Mathf.Min(gates[biomeIndex + 1] + 102f - GateClearance, y + searchReach);
        if (low > high)
        {
            return;
        }

        float preferredSign = x < 0f ? -1f : 1f;

        for (int i = 0; i < 64; i++)
        {
            float candidateSize = Mathf.Clamp(size - (i / 20) * 16f, 155f, 315f);
            float maxEdge = EdgeLimit - candidateSize * 0.42f;
            float minInnerX = (i % 3 == 0) ? 28f : 138f;
            float sideSign = (i % 4 == 0) ? -preferredSign : preferredSign;

            float px = i == 0
                ? x
                : Mathf.Lerp(minInnerX, maxEdge, Mathf.Repeat(i * 0.618034f, 1f)) * sideSign;
            float py = i == 0
                ? Mathf.Clamp(y, low, high)
                : Mathf.Lerp(low, high, Mathf.Repeat(i * 0.414214f, 1f));

            Vector2 pos = new Vector2(Mathf.Clamp(px, -maxEdge, maxEdge), py);
            if (!FitsZeroCollision(pos, candidateSize, roadNodes, null))
            {
                continue;
            }

            props.Add(new PropEntry
            {
                sprite = sprite,
                position = pos,
                size = candidateSize,
                sign = (props.Count % 5 == 2 || props.Count % 7 == 4) ? -1f : 1f,
                isHeroBridge = false,
                biomeIndex = biomeIndex
            });
            return;
        }
    }

    private static bool HeroBridgeFits(Vector2 pos, IReadOnlyList<Vector2> positions)
    {
        int count = Mathf.Min(PlanetaryLevelCount, positions.Count);
        for (int i = 0; i < count; i++)
        {
            Vector2 d = positions[i] - pos;
            // Köprü kaide merkezinin tıklanabilir çekirdeğine taşmamalı.
            if (Mathf.Abs(d.x) <= 117.5f && Mathf.Abs(d.y) <= 98.7f)
            {
                return false;
            }
        }

        return true;
    }

    private bool FitsZeroCollision(
        Vector2 pos,
        float size,
        IReadOnlyList<Vector2> positions,
        PropEntry ignoreEntry)
    {
        if (Mathf.Abs(pos.x) + size * 0.42f > EdgeLimit)
        {
            return false;
        }

        float nodeRequired = NodeClearance + size * 0.16f;
        float nodeRequiredSq = nodeRequired * nodeRequired;
        int nodeCount = Mathf.Min(PlanetaryLevelCount, positions.Count);
        for (int i = 0; i < nodeCount; i++)
        {
            if ((positions[i] - pos).sqrMagnitude < nodeRequiredSq)
            {
                return false;
            }
        }

        for (int i = 0; i < gates.Count; i++)
        {
            float gateCenterY = gates[i] + 102f;
            if (Mathf.Abs(pos.y - gateCenterY) < GateClearance)
            {
                return false;
            }
        }

        if (roadGraphic != null && roadGraphic.GetMinDistanceToRoad(pos) < RoadClearance + size * 0.24f)
        {
            return false;
        }

        for (int i = 0; i < props.Count; i++)
        {
            PropEntry other = props[i];
            if (other == ignoreEntry)
            {
                continue;
            }

            float minSpacing = Mathf.Max(142f, (size + other.size) * 0.43f);
            if ((other.position - pos).sqrMagnitude < minSpacing * minSpacing)
            {
                return false;
            }
        }

        return true;
    }

    private void InstantiatePropVisual(PropEntry entry, int orderIndex)
    {
        float s = entry.size;
        string objName = entry.isHeroBridge
            ? "HeroBridge"
            : $"Prop_B{entry.biomeIndex}_{orderIndex}";

        entry.rect = CreateRect(objName, propsRoot, entry.position, new Vector2(s, s), new Vector2(0.5f, 0.5f));
        entry.rect.localScale = new Vector3(entry.sign, 1f, 1f);

        // Kahraman köprü altında nehir yansıma gölgesi; diğer objelerde yumuşak eliptik temas gölgesi.
        Color shadowTint = entry.isHeroBridge
            ? new Color(0.015f, 0.135f, 0.195f, 0.72f)
            : new Color(0.055f, 0.115f, 0.165f, 0.44f);

        AddImage(
            "Shadow",
            entry.rect,
            shadowSprite,
            new Vector2(0f, s * (entry.isHeroBridge ? 0.30f : 0.115f)),
            new Vector2(s * (entry.isHeroBridge ? 1.16f : 0.88f), s * (entry.isHeroBridge ? 0.42f : 0.25f)),
            shadowTint);

        Image art = AddImage(
            "Art",
            entry.rect,
            entry.sprite,
            new Vector2(0f, s * 0.5f),
            new Vector2(s, entry.isHeroBridge ? s * 0.84f : s),
            Color.white);
        art.preserveAspect = true;
    }

    private void BuildAmbientSparkles()
    {
        Vector2 heroRiverPos = roadNodes.Count >= 6
            ? (roadNodes[4] + roadNodes[5]) * 0.5f + new Vector2(-42f, -48f)
            : new Vector2(-20f, 1485f);

        for (int i = 0; i < SparkleCount; i++)
        {
            bool isIce = i >= 6;
            int k = i % 6;
            Vector2 pos;

            if (!isIce && k == 1)
            {
                // Kahraman köprünün hemen yanında nehir yansıması parıltısı.
                pos = heroRiverPos;
            }
            else
            {
                float y = isIce ? 4440f + k * 535f : 710f + k * 527f;
                float x = isIce ? Mathf.Sin(k * 2.35f + 0.8f) * 345f : Mathf.Sin(k * 1.63f + 0.4f) * 218f;
                pos = new Vector2(x, y);
            }

            Color tint = isIce
                ? new Color(0.78f, 0.96f, 1.00f, 1f)
                : new Color(1.00f, 0.985f, 0.80f, 1f);

            Image image = AddImage(
                isIce ? "IceGlint_" + k : "RiverGlint_" + k,
                propsRoot,
                diamondSprite,
                pos,
                new Vector2(12f + (k % 3) * 3f, 23f + (k % 3) * 4f),
                tint);

            sparkles[i] = new SparkleEntry
            {
                rect = image.rectTransform,
                renderer = image.canvasRenderer,
                position = pos,
                phase = i * 2.39996f,
                speed = 1.2f + (i % 5) * 0.2f
            };
            image.canvasRenderer.SetAlpha(0f);
        }
    }

    private void EnsureProceduralSprites()
    {
        if (diamondSprite == null)
        {
            diamondSprite = CreateProceduralSprite(32, true, out diamondTexture);
        }

        if (shadowSprite == null)
        {
            shadowSprite = CreateProceduralSprite(64, false, out shadowTexture);
        }
    }

    private static Sprite CreateProceduralSprite(int size, bool isDiamond, out Texture2D texture)
    {
        string label = isDiamond ? "PlanetaryDiamond" : "PlanetaryShadow";
        texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = label,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) * 2f / size - 1f;
                float v = (y + 0.5f) * 2f / size - 1f;
                float a = isDiamond
                    ? Mathf.Clamp01((1f - Mathf.Abs(u) - Mathf.Abs(v)) * 1.65f)
                    : Mathf.Clamp01(1f - u * u - v * v);
                float alpha = isDiamond ? a : a * a;
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255f * alpha));
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0f, 0f, size, size),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect);
        sprite.name = label;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static RectTransform CreateRect(
        string objectName,
        Transform parent,
        Vector2 position,
        Vector2 size,
        Vector2 pivot)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = BottomCenter;
        rt.anchorMax = BottomCenter;
        rt.pivot = pivot;
        rt.sizeDelta = size;
        rt.anchoredPosition = position;
        return rt;
    }

    private static RectTransform CreateLayer(string objectName, Transform parent, int siblingIndex)
    {
        RectTransform rt = CreateRect(objectName, parent, Vector2.zero, Vector2.zero, BottomCenter);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        if (siblingIndex >= 0)
        {
            rt.SetSiblingIndex(siblingIndex);
        }
        return rt;
    }

    private static Image AddImage(
        string objectName,
        Transform parent,
        Sprite sprite,
        Vector2 position,
        Vector2 size,
        Color tint)
    {
        RectTransform rt = CreateRect(objectName, parent, position, size, new Vector2(0.5f, 0.5f));
        Image image = rt.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = tint;
        image.raycastTarget = false;
        return image;
    }

    private static void ReleaseObject(UnityEngine.Object target)
    {
        if (target == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Destroy(target);
        }
        else
        {
            DestroyImmediate(target);
        }
    }

    private static void ReleaseRoot(RectTransform root)
    {
        if (root == null)
        {
            return;
        }

        if (root.gameObject.activeSelf)
        {
            root.gameObject.SetActive(false);
        }

        ReleaseObject(root.gameObject);
    }

    private void ReleaseLayers()
    {
        ReleaseRoot(terrainRoot);
        ReleaseRoot(roadRoot);
        ReleaseRoot(propsRoot);
        if (domeGraphic != null)
        {
            ReleaseRoot(domeGraphic.rectTransform);
        }

        terrainRoot = null;
        roadRoot = null;
        propsRoot = null;
        roadGraphic = null;
        domeGraphic = null;
        props.Clear();
        worldPanelObjects.Clear();
        worldPanelRects.Clear();
        lastSyncedPanelWidth = -1f;
        System.Array.Clear(sparkles, 0, sparkles.Length);
        ActiveTerrainStripCount = 0;
        PlacedBiome0PropCount = 0;
        PlacedBiome1PropCount = 0;
        surfaceDirty = true;
    }

    private void OnDestroy()
    {
        ClearRegisteredPedestals();
        ReleaseLayers();
        ReleaseObject(diamondSprite);
        ReleaseObject(shadowSprite);
        ReleaseObject(diamondTexture);
        ReleaseObject(shadowTexture);
        diamondSprite = null;
        shadowSprite = null;
        diamondTexture = null;
        shadowTexture = null;
    }
}
