using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Seviye haritası için opsiyonel sprite ve yazı tipi referansları.
/// Herhangi bir sprite boş ise yerleşik yumuşak yuvarlatılmış yedek sprite kullanılır.
/// </summary>
[System.Serializable]
public struct LevelMapVisualAssets
{
    public Sprite nodeUnlockedSprite;
    public Sprite nodeActiveSprite;
    public Sprite nodeCompletedSprite;
    public Sprite nodeLockedSprite;
    public Sprite nodeMilestoneSprite;

    public Sprite iconLockSprite;
    public Sprite iconStarFilledSprite;
    public Sprite iconStarEmptySprite;

    public Sprite pinFrameSprite;
    public Sprite bridgeDividerSprite;
    public Sprite propCrystalSprite;

    public Sprite hudPillSprite;
    public Sprite btnEmeraldSprite;
    public Sprite btnBlueSprite;
    public Sprite btnAmberSprite;
    public Sprite iconBackSprite;
    public Sprite iconTargetSprite;
    public Sprite iconPlaySprite;

    public TMP_FontAsset fontAsset;
}

/// <summary>
/// Tüm ekran boyunca kesintisiz dikey gradyan arka plan çizen hafif UI grafiği.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class LevelMapBiomeBackdropGraphic : MaskableGraphic
{
    private Color topColor = new Color(0.84f, 0.92f, 0.98f, 1f);
    private Color midColor = new Color(0.73f, 0.86f, 0.96f, 1f);
    private Color bottomColor = new Color(0.58f, 0.76f, 0.90f, 1f);

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    public void SetGradient(Color top, Color mid, Color bottom)
    {
        topColor = top;
        midColor = mid;
        bottomColor = bottom;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        float midY = Mathf.Lerp(r.yMin, r.yMax, 0.46f);

        AddQuad(vh, r.xMin, r.xMax, r.yMin, midY, bottomColor, midColor);
        AddQuad(vh, r.xMin, r.xMax, midY, r.yMax, midColor, topColor);
    }

    private static void AddQuad(VertexHelper vh, float x0, float x1, float y0, float y1, Color cBottom, Color cTop)
    {
        int i = vh.currentVertCount;
        vh.AddVert(new Vector3(x0, y0, 0f), cBottom, Vector2.zero);
        vh.AddVert(new Vector3(x0, y1, 0f), cTop, Vector2.up);
        vh.AddVert(new Vector3(x1, y1, 0f), cTop, Vector2.one);
        vh.AddVert(new Vector3(x1, y0, 0f), cBottom, Vector2.right);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }
}

/// <summary>
/// Ekranın en üst ve en alt kenarlarında çentik/home-bar boşluğunu tamamen yok eden
/// yumuşak, doku ayırmayan (zero-GC) dikey alfa geçiş katmanı.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class LevelMapEdgeFadeGraphic : MaskableGraphic
{
    private Color bottomColor = new Color(0.95f, 0.98f, 1f, 0f);
    private Color topColor = new Color(0.95f, 0.98f, 1f, 0.45f);

    public void SetFade(Color bottom, Color top)
    {
        bottomColor = bottom;
        topColor = top;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        int i = vh.currentVertCount;
        vh.AddVert(new Vector3(r.xMin, r.yMin, 0f), bottomColor, Vector2.zero);
        vh.AddVert(new Vector3(r.xMin, r.yMax, 0f), topColor, Vector2.up);
        vh.AddVert(new Vector3(r.xMax, r.yMax, 0f), topColor, Vector2.one);
        vh.AddVert(new Vector3(r.xMax, r.yMin, 0f), bottomColor, Vector2.right);
        vh.AddTriangle(i, i + 1, i + 2);
        vh.AddTriangle(i, i + 2, i + 3);
    }
}

/// <summary>
/// Haritanın en alt kenarında (Seviye 1 altı) keskin sınırı ve arka plan boşluğunu tamamen
/// yok eden, doku ayırmayan (zero-GC) çok katmanlı pofuduk pastel bulut silikleşme grafiği.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class LevelMapBottomCloudGraphic : MaskableGraphic
{
    private const int Segments = 64;

    protected override void Awake()
    {
        base.Awake();
        raycastTarget = false;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        if (r.width <= 1f || r.height <= 1f)
        {
            return;
        }

        // 4 katmanlı pofuduk pastel bulut örtüsü (arkadan öne: sis -> açık gök -> krem -> yoğun beyaz)
        AddCloudLayer(vh, r, 0.72f, 0.24f, 3.0f, 0.35f, new Color(0.92f, 0.965f, 1.00f, 0.44f));
        AddCloudLayer(vh, r, 0.56f, 0.25f, 4.5f, 1.25f, new Color(0.945f, 0.978f, 1.00f, 0.70f));
        AddCloudLayer(vh, r, 0.42f, 0.23f, 6.0f, 2.40f, new Color(0.980f, 0.992f, 1.00f, 0.88f));
        AddCloudLayer(vh, r, 0.28f, 0.19f, 7.5f, 0.85f, new Color(1.000f, 1.000f, 1.000f, 0.98f));
    }

    private static void AddCloudLayer(
        VertexHelper vh,
        Rect r,
        float baseHeightRatio,
        float billowAmpRatio,
        float lobeCycles,
        float phase,
        Color tint)
    {
        int baseVert = vh.currentVertCount;
        float y0 = r.yMin;
        float h = r.height;

        Color c0 = tint;
        Color c1 = new Color(tint.r, tint.g, tint.b, tint.a * 0.88f);
        Color c2 = new Color(tint.r, tint.g, tint.b, tint.a * 0.38f);
        Color c3 = new Color(tint.r, tint.g, tint.b, 0f);

        for (int i = 0; i <= Segments; i++)
        {
            float u = i / (float)Segments;
            float x = Mathf.LerpUnclamped(r.xMin, r.xMax, u);

            // Yumuşak pofuduk bulut tepeleri (birden fazla harmoniğin pürüzsüz birleşimi)
            float primary = Mathf.Abs(Mathf.Sin(u * Mathf.PI * lobeCycles + phase));
            float secondary = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * (lobeCycles * 0.5f + 1f) - phase * 0.7f);
            float billow = primary * 0.72f + secondary * 0.28f;
            float crestH = h * Mathf.Clamp01(baseHeightRatio + billowAmpRatio * billow);

            vh.AddVert(new Vector3(x, y0, 0f), c0, Vector2.zero);
            vh.AddVert(new Vector3(x, y0 + crestH * 0.45f, 0f), c1, Vector2.zero);
            vh.AddVert(new Vector3(x, y0 + crestH * 0.80f, 0f), c2, Vector2.zero);
            vh.AddVert(new Vector3(x, y0 + crestH, 0f), c3, Vector2.zero);

            if (i == 0)
            {
                continue;
            }

            int colPrev = baseVert + (i - 1) * 4;
            int colCurr = baseVert + i * 4;
            for (int band = 0; band < 3; band++)
            {
                int a = colPrev + band;
                int b = colCurr + band;
                vh.AddTriangle(a, b, b + 1);
                vh.AddTriangle(b + 1, a + 1, a);
            }
        }
    }
}

/// <summary>
/// Oyuncu parmağıyla kaydırmaya veya PC'de fare tekerleğiyle gezinmeye başladığında
/// otomatik odaklanma animasyonunu durdurur.
/// </summary>
public class LevelMapScrollDragRelay : MonoBehaviour, IBeginDragHandler, IScrollHandler
{
    private LevelMapController owner;

    public void Init(LevelMapController controller)
    {
        owner = controller;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (owner != null)
        {
            owner.CancelAutoScroll();
        }
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (owner != null)
        {
            owner.CancelAutoScroll();
        }
    }
}

/// <summary>
/// BoomLock Prizma Atölyesi kimliğine uygun, alttan yukarı tırmanan
/// 3D perspektifli, paralaks derinlikli ve seramik kaideli seviye haritası yöneticisi.
/// </summary>
public class LevelMapController : MonoBehaviour
{
    // Yerleşim sabitleri (1080px referans dikey ekran — büyük ve ergonomik harita oranları)
    private const float ContentWidth = 980f;
    private const float BottomStartPadding = 270f;
    private const float TopSummitPadding = 755f;
    private const float FullWorldMinTotalHeight = 25600f;
    private const float NodeStepY = 218f;
    private const float BiomeGateGapY = 286f;
    private const float PathAmplitudeX = 255f;

    // 3D seramik kaide ölçüleri (hafif perspektif basıklığı)
    private const float PadWidth = 176f;
    private const float PadHeight = 124f;
    private const float PadExtrudeY = 15f;
    private const float PadShadowOffsetX = 7f;
    private const float PadShadowOffsetY = -23f;

    // Köprü ölçüleri
    private const float BridgeShadowWidth = 60f;
    private const float BridgeSideWidth = 52f;
    private const float BridgeDeckWidth = 42f;
    private const float BridgeStripeWidth = 10f;

    // Paralaks arka plan sabitleri
    private const float ParallaxFactor = 0.32f;
    private const float ParallaxTileHeight = 1600f;

    private const float AutoScrollSharpness = 9f;

    // Renk paleti (güneşli Prizma Atölyesi seramik tonları)
    private static readonly Color SlateDark = new Color(0.11f, 0.19f, 0.30f, 1f);
    private static readonly Color SlateMuted = new Color(0.36f, 0.45f, 0.57f, 1f);
    private static readonly Color LockedFace = new Color(0.87f, 0.91f, 0.95f, 1f);
    private static readonly Color LockedSide = new Color(0.67f, 0.74f, 0.82f, 1f);
    private static readonly Color ActiveEmerald = new Color(0.13f, 0.75f, 0.53f, 1f);
    private static readonly Color ActiveEmeraldDeep = new Color(0.06f, 0.49f, 0.35f, 1f);
    private static readonly Color ActiveGold = new Color(0.98f, 0.73f, 0.18f, 1f);
    private static readonly Color ActiveGoldDeep = new Color(0.76f, 0.49f, 0.08f, 1f);
    private static readonly Color BridgeShadowColor = new Color(0.08f, 0.16f, 0.28f, 0.20f);
    private static readonly Color BridgeLockedDeck = new Color(0.84f, 0.89f, 0.94f, 0.96f);
    private static readonly Color BridgeLockedSide = new Color(0.66f, 0.74f, 0.83f, 1f);
    private static readonly Color PadShadowColor = new Color(0.07f, 0.14f, 0.26f, 0.26f);

    // 3B biyom manzara (landmark) ayarları — sıfır taşma ve sıfır çakışma çözücüsü
    private const float LandmarkMinX = 285f;
    private const float LandmarkMaxX = 325f;
    private const float LandmarkMaxOuterEdgeX = 463f;
    private const float LandmarkMinSize = 235f;
    private const float LandmarkMaxSize = 275f;
    private const float LandmarkCandidateStepY = 120f;
    private const float LandmarkMinNodeDist = 235f;
    private const float LandmarkMinBridgeMidDist = 195f;
    private const float LandmarkGateClearanceY = 225f;
    private const float LandmarkMinSpacing = 340f;
    private const float LandmarkBobAmplitude = 5f;
    private const float LandmarkMaxTiltDeg = 3f;
    private static readonly Color LandmarkShadowColor = new Color(0.07f, 0.15f, 0.27f, 0.18f);

    private struct LandmarkBobEntry
    {
        public GameObject rootObject;
        public RectTransform rect;
        public float baseY;
        public float artBaseX;
        public float artBaseY;
        public float phase;
        public float speed;
    }

    private struct LandmarkCandidate
    {
        public Vector2 pos;
        public float sideSign;
        public float minClearance;
    }

    // Paralaks biyom dünya arka planı ve süzülen bulut ayarları (çok yumuşak, kademeli eriyen geçiş)
    private const float BackdropTargetAlpha = 0.94f;
    private const float BackdropBlendHalfSpanY = 640f;
    private const float BackdropSmoothDampSpeed = 1.65f;
    private const float BackdropParallaxShiftRatio = 0.045f;
    private const float BackdropVeilAlpha = 0.12f;
    private const float CloudWrapHalfWidth = 740f;

    private struct CloudDriftEntry
    {
        public RectTransform rect;
        public float x;
        public float speed;
    }

    [Header("Pofuduk 3B UI Sprite'ları (BoomLockPuffyUISetupTool ile atanır)")]
    [SerializeField] private Sprite puffyEmeraldSprite;
    [SerializeField] private Sprite puffyBlueSprite;
    [SerializeField] private Sprite puffyAmberSprite;
    [SerializeField] private Sprite puffyHudPillSprite;

    [Header("3B Biyom Manzaraları (14 adet: 7 biyom × 2 varyant)")]
    [SerializeField] private Sprite[] biomeLandmarkSprites;

    [Header("3B Ekstra Biyom Manzaraları - 3. Varyant (7 adet: biyom 0..6)")]
    [SerializeField] private Sprite[] biomeExtraLandmarkSprites;

    [Header("Biyom Dünya Arka Planları (7 adet: biyom 0..6)")]
    [SerializeField] private Sprite[] biomeBackdropSprites;

    [Header("2.5D Orta Plan Silüetleri (7 adet: biyom 0..6)")]
    [SerializeField] private Sprite[] biomeMidgroundSprites;

    [Header("2.5D Gezegen Dünya Prototipi (İlk Köprü & Buzul Dağı)")]
    [SerializeField] private PlanetaryMapAssets planetaryMapAssets;

    [Header("Yuvarlak Oyma Taş Seviye Platformları")]
    [SerializeField] private Sprite stonePadUnlockedSprite;
    [SerializeField] private Sprite stonePadCompletedSprite;
    [SerializeField] private Sprite stonePadActiveSprite;
    [SerializeField] private Sprite stonePadLockedSprite;

    private LevelMapVisualAssets visualAssets;
    private GameManager gameManager;

    private bool isBuilt;
    private ScrollRect scrollRect;
    private RectTransform viewportRect;
    private RectTransform contentRect;
    private RectTransform bottomCloudBankRect;
    private float lastSyncedBottomCloudWidth = -1f;
    private RectTransform parallaxContent;
    private Transform landmarksLayerTransform;
    private LevelMapBiomeBackdropGraphic backdropGraphic;
    private LevelMapAtmosphereLayer atmosphereLayer;
    private LevelMapPlanetaryTerrain planetaryTerrain;

    public LevelMapPlanetaryTerrain PlanetaryTerrain => planetaryTerrain;

    /// <summary>
    /// Haritada açık bir seviye düğümüne veya alt "OYNA · X" butonuna tıklandığında tetiklenir.
    /// Dinleyici varsa seviye başlangıç onay pop-up'ı açılır; yoksa doğrudan seviye başlatılır.
    /// </summary>
    public event Action<int> OnLevelStartRequested;

    // Çapraz geçişli (cross-fade) paralaks biyom dünya arka planı ve okunabilirlik tülü
    private Image backdropImageA;
    private Image backdropImageB;
    private RectTransform backdropRectA;
    private RectTransform backdropRectB;
    private Image backdropVeilImage;
    private Color veilCurrentColor = new Color(0.92f, 0.96f, 1f, BackdropVeilAlpha);
    private readonly List<CloudDriftEntry> cloudDriftEntries = new List<CloudDriftEntry>(4);

    // Sabit üst ve alt HUD bileşenleri
    private TextMeshProUGUI topStarsLabel;
    private TextMeshProUGUI topBiomeLabel;
    private Image topBiomeDotImage;
    private TextMeshProUGUI bottomPlayLabel;
    private Button bottomPlayButton;
    private Button focusButton;

    // Aktif seviye vurgusu (halo + süzülen elmas işaretçi)
    private RectTransform activeHaloRect;
    private Image activeHaloImage;
    private RectTransform activeBeaconRect;
    private Vector2 activeBeaconBasePos;

    // Harita veri ve görünüm önbellekleri (Update içinde sıfır tahsisat)
    private readonly List<Vector2> nodePositions = new List<Vector2>(LevelProgressionData.TotalLevels);
    private readonly List<float> biomeGateYFromBottom = new List<float>(LevelProgressionData.BiomeCount);
    private readonly List<TextMeshProUGUI> biomeStarLabels = new List<TextMeshProUGUI>(LevelProgressionData.BiomeCount);

    private readonly List<Image> bridgeDeckImages = new List<Image>(LevelProgressionData.TotalLevels);
    private readonly List<Image> bridgeSideImages = new List<Image>(LevelProgressionData.TotalLevels);
    private readonly List<Image> bridgeStripeImages = new List<Image>(LevelProgressionData.TotalLevels);

    private readonly List<Image> nodeSideImages = new List<Image>(LevelProgressionData.TotalLevels);
    private readonly List<Image> nodeFaceImages = new List<Image>(LevelProgressionData.TotalLevels);
    private readonly List<Image> nodeRimImages = new List<Image>(LevelProgressionData.TotalLevels);
    private readonly List<RectTransform> nodeRootRects = new List<RectTransform>(LevelProgressionData.TotalLevels);
    private readonly List<TextMeshProUGUI> nodeNumberTexts = new List<TextMeshProUGUI>(LevelProgressionData.TotalLevels);
    private readonly List<Image> nodeLockIcons = new List<Image>(LevelProgressionData.TotalLevels);
    private readonly List<Image[]> nodeStarPipLists = new List<Image[]>(LevelProgressionData.TotalLevels);
    private readonly List<LandmarkBobEntry> landmarkBobEntries = new List<LandmarkBobEntry>(40);

    private int currentUnlockedLevel = 1;
    private int lastDisplayedBiomeIndex = -1;
    private float targetBiomeBlendFloat;
    private float smoothedBiomeBlendFloat;
    private bool hasInitializedBiomeBlend;
    private int lastAppliedLowerBiome = -1;
    private int lastAppliedUpperBiome = -1;
    private float lastAppliedBlendT = -1f;
    private bool isAutoScrolling;
    private float targetScrollNormY;
    private int pendingImmediateScrollLevel = -1;
    private float contentTotalHeight;

    // Üretilen yedek dokular ve sprite'lar (OnDestroy içinde temizlenir)
    private Sprite fallbackRoundedSprite;
    private Sprite fallbackCircleSprite;
    private Texture2D fallbackRoundedTex;
    private Texture2D fallbackCircleTex;

    private void OnDestroy()
    {
        if (fallbackRoundedSprite != null) Destroy(fallbackRoundedSprite);
        if (fallbackCircleSprite != null) Destroy(fallbackCircleSprite);
        if (fallbackRoundedTex != null) Destroy(fallbackRoundedTex);
        if (fallbackCircleTex != null) Destroy(fallbackCircleTex);
    }

    public void ConfigureAssets(LevelMapVisualAssets assets, GameManager manager)
    {
        visualAssets = assets;
        if (manager != null)
        {
            gameManager = manager;
        }
    }

    public void ApplyLandmarkSprites(Sprite[] sprites)
    {
        if (sprites == null || sprites.Length == 0)
        {
            return;
        }

        bool isSameRef = ReferenceEquals(biomeLandmarkSprites, sprites);
        biomeLandmarkSprites = sprites;

        if (isBuilt && landmarksLayerTransform != null && (!isSameRef || landmarkBobEntries.Count == 0))
        {
            EnsureFallbackSprites();
            BuildBiomeLandmarks(landmarksLayerTransform);
        }
    }

    public void ApplyBackdropSprites(Sprite[] sprites)
    {
        if (sprites == null || sprites.Length == 0)
        {
            return;
        }

        bool isSameRef = ReferenceEquals(biomeBackdropSprites, sprites);
        biomeBackdropSprites = sprites;

        if (isBuilt && (!isSameRef || (backdropImageA != null && !backdropImageA.enabled && backdropImageB != null && !backdropImageB.enabled)))
        {
            UpdateVisibleBiomeAndParallax(true);
        }
    }

    public void ApplyMidgroundSprites(Sprite[] sprites)
    {
        if (sprites == null || sprites.Length == 0)
        {
            return;
        }

        bool isSameRef = ReferenceEquals(biomeMidgroundSprites, sprites);
        biomeMidgroundSprites = sprites;

        if (atmosphereLayer != null)
        {
            atmosphereLayer.SetMidgroundSprites(biomeMidgroundSprites);
        }

        if (isBuilt && !isSameRef)
        {
            UpdateVisibleBiomeAndParallax(true);
        }
    }

    public void ApplyExtraLandmarkSprites(Sprite[] sprites)
    {
        if (sprites == null || sprites.Length == 0)
        {
            return;
        }

        bool isSameRef = ReferenceEquals(biomeExtraLandmarkSprites, sprites);
        biomeExtraLandmarkSprites = sprites;

        if (isBuilt && landmarksLayerTransform != null && !isSameRef)
        {
            EnsureFallbackSprites();
            BuildBiomeLandmarks(landmarksLayerTransform);
            UpdateVisibleBiomeAndParallax(true);
        }
    }

    public void ApplyPlanetaryMapAssets(PlanetaryMapAssets assets)
    {
        planetaryMapAssets = assets;
        if (planetaryTerrain != null)
        {
            planetaryTerrain.SetAssets(assets);
        }
        if (isBuilt)
        {
            UpdateVisibleBiomeAndParallax(true);
        }
    }

    public void ApplyStonePadSprites(Sprite unlocked, Sprite completed, Sprite active, Sprite locked)
    {
        if (unlocked != null) stonePadUnlockedSprite = unlocked;
        if (completed != null) stonePadCompletedSprite = completed;
        if (active != null) stonePadActiveSprite = active;
        if (locked != null) stonePadLockedSprite = locked;
    }

    private bool HasStonePadSprites()
    {
        return stonePadUnlockedSprite != null &&
               stonePadCompletedSprite != null &&
               stonePadActiveSprite != null &&
               stonePadLockedSprite != null;
    }

    private static bool HasFull16WorldPanels(PlanetaryMapAssets assets)
    {
        return assets.worldPanels != null &&
               assets.worldPanels.Length >= 16 &&
               assets.worldPanels[0] != null &&
               assets.worldPanels[15] != null;
    }

    private static bool HasAnyPlanetarySprite(PlanetaryMapAssets assets)
    {
        return (assets.worldPanels != null && assets.worldPanels.Length >= 5 && assets.worldPanels[0] != null) ||
               assets.terrainB0Meadow != null ||
               assets.terrainB0ToB1Transition != null ||
               assets.terrainB1Glacier != null ||
               assets.propB0Bridge != null ||
               assets.propB0Trees != null ||
               assets.propB0Rocks != null ||
               assets.propB0Cottage != null ||
               assets.propB1Mountains != null ||
               assets.propB1IceRocks != null ||
               assets.propB1Pines != null ||
               assets.propB1PassStructure != null;
    }

    public void BuildOrRefreshMap()
    {
        if (gameManager == null)
        {
            gameManager = FindFirstObjectByType<GameManager>();
        }

        EnsureFallbackSprites();

        if (!isBuilt)
        {
            BuildMapHierarchy();
            isBuilt = true;
        }

        RefreshNodeStatesAndHud();
        Canvas.ForceUpdateCanvases();
        ScrollToLevelImmediate(currentUnlockedLevel);
        if (!gameObject.activeInHierarchy)
        {
            pendingImmediateScrollLevel = currentUnlockedLevel;
        }
        UpdateVisibleBiomeAndParallax(true);
    }

    public void CancelAutoScroll()
    {
        isAutoScrolling = false;
    }

    /// <summary>
    /// PC / Unity Editor'de fiziksel fare tekerleği adımını Input System (Mouse.current.scroll)
    /// veya yedek Legacy Input üzerinden doğrudan, sıfır tahsisatla ve işletim sisteminden bağımsız okur.
    /// Yukarı tekerlek (+), aşağı tekerlek (-) adım döndürür.
    /// </summary>
    public static float ReadMouseWheelSteps()
    {
        float rawY = 0f;
#if ENABLE_INPUT_SYSTEM
        UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
#if UNITY_EDITOR || UNITY_STANDALONE
        // Unity Editor Device Simulator fiziksel Mouse cihazını pasif bırakabildiği için
        // PC/Editor testinde fare tekerleğinin her zaman okunmasını garanti altına al
        if (mouse != null && !mouse.enabled)
        {
            UnityEngine.InputSystem.InputSystem.EnableDevice(mouse);
        }
#endif
        if (mouse != null)
        {
            rawY = mouse.scroll.ReadValue().y;
        }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Mathf.Approximately(rawY, 0f))
        {
            rawY = Input.mouseScrollDelta.y;
        }
#endif
        if (Mathf.Abs(rawY) < 0.001f)
        {
            return 0f;
        }

        // Windows InputSystem tık başına ±120, trackpad/legacy ise ±1..±3 döndürebilir
        return Mathf.Abs(rawY) > 10f
            ? Mathf.Clamp(rawY / 120f, -4f, 4f)
            : Mathf.Clamp(rawY, -4f, 4f);
    }

    /// <summary>
    /// Dikey ScrollRect içeriğini fiziksel fare tekerleği adımıyla (0..1 sınırları içinde) kaydırır.
    /// </summary>
    public static bool ApplyMouseWheelToScrollRect(ScrollRect targetScroll, float pixelsPerNotch)
    {
        if (targetScroll == null || targetScroll.content == null || targetScroll.viewport == null)
        {
            return false;
        }

        float wheelSteps = ReadMouseWheelSteps();
        if (Mathf.Abs(wheelSteps) < 0.001f)
        {
            return false;
        }

        float scrollable = targetScroll.content.rect.height - targetScroll.viewport.rect.height;
        if (scrollable <= 1f)
        {
            return false;
        }

        targetScroll.StopMovement();
        float deltaNorm = (wheelSteps * pixelsPerNotch) / scrollable;
        targetScroll.verticalNormalizedPosition = Mathf.Clamp01(targetScroll.verticalNormalizedPosition + deltaNorm);
        return true;
    }

    private void Update()
    {
        if (!isBuilt)
        {
            return;
        }

        float dt = Time.unscaledDeltaTime;

        if (pendingImmediateScrollLevel > 0 && viewportRect != null && viewportRect.rect.height > 10f)
        {
            ScrollToLevelImmediate(pendingImmediateScrollLevel);
            pendingImmediateScrollLevel = -1;
        }

        // PC / Editor fiziksel fare tekerleği kaydırması (harita açıkken ve üstte modal yokken %100 garantili)
        bool canWheelScroll = scrollRect != null
            && (gameManager == null || gameManager.CurrentState == GameState.LevelMap)
            && (GameUIManager.Instance == null || !GameUIManager.Instance.IsAnyBlockingModalOpen);
        if (canWheelScroll && ApplyMouseWheelToScrollRect(scrollRect, 290f))
        {
            isAutoScrolling = false;
        }

        if (isAutoScrolling && scrollRect != null)
        {
            float current = scrollRect.verticalNormalizedPosition;
            float next = Mathf.Lerp(current, targetScrollNormY, 1f - Mathf.Exp(-AutoScrollSharpness * dt));
            scrollRect.verticalNormalizedPosition = next;

            if (Mathf.Abs(next - targetScrollNormY) < 0.0008f)
            {
                scrollRect.verticalNormalizedPosition = targetScrollNormY;
                isAutoScrolling = false;
            }
        }

        // Aktif seviye etrafında canlı nabız halkası ve süzülen elmas işaretçi
        float t = Time.unscaledTime;
        if (activeHaloRect != null && activeHaloImage != null)
        {
            float pulse = 1f + Mathf.Sin(t * 3.4f) * 0.085f;
            activeHaloRect.localScale = new Vector3(pulse, pulse * 0.78f, 1f);
            Color hc = activeHaloImage.color;
            hc.a = 0.28f + (Mathf.Sin(t * 3.4f) * 0.5f + 0.5f) * 0.26f;
            activeHaloImage.color = hc;
        }

        if (activeBeaconRect != null)
        {
            float bob = Mathf.Sin(t * 3.8f) * 9f;
            activeBeaconRect.anchoredPosition = new Vector2(activeBeaconBasePos.x, activeBeaconBasePos.y + bob);
        }

        // 3B biyom manzaraları için sıfır tahsisatlı yumuşak süzülme animasyonu (yalnızca görünür olanlar)
        for (int i = 0; i < landmarkBobEntries.Count; i++)
        {
            LandmarkBobEntry entry = landmarkBobEntries[i];
            if (entry.rootObject != null && entry.rootObject.activeSelf && entry.rect != null)
            {
                float bob = Mathf.Sin(t * entry.speed + entry.phase) * LandmarkBobAmplitude;
                entry.rect.anchoredPosition = new Vector2(entry.artBaseX, entry.artBaseY + bob);
            }
        }

        // Biyom arka planı çapraz geçişi (0.45 sn) ve süzülen pastel bulutlar (sıfır tahsisat)
        UpdateBackdropCrossfade(dt);
        UpdateDriftingClouds(dt);

        UpdateVisibleBiomeAndParallax(false);
    }

    private void BuildMapHierarchy()
    {
        RectTransform rootRt = GetComponent<RectTransform>();
        if (rootRt == null)
        {
            rootRt = gameObject.AddComponent<RectTransform>();
        }
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // Önceki çocuk nesneleri temizle
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }

        nodePositions.Clear();
        biomeGateYFromBottom.Clear();
        biomeStarLabels.Clear();
        bridgeDeckImages.Clear();
        bridgeSideImages.Clear();
        bridgeStripeImages.Clear();
        nodeSideImages.Clear();
        nodeFaceImages.Clear();
        nodeRimImages.Clear();
        nodeRootRects.Clear();
        nodeNumberTexts.Clear();
        nodeLockIcons.Clear();
        nodeStarPipLists.Clear();
        landmarkBobEntries.Clear();
        cloudDriftEntries.Clear();

        // 1. Kesintisiz güneşli seramik gradyan arka plan (yedek gökyüzü)
        GameObject bgObj = CreateUIObject("Backdrop", transform);
        StretchFull(bgObj.GetComponent<RectTransform>());
        backdropGraphic = bgObj.AddComponent<LevelMapBiomeBackdropGraphic>();
        backdropGraphic.SetGradient(
            new Color(0.84f, 0.93f, 0.99f, 1f),
            new Color(0.71f, 0.86f, 0.96f, 1f),
            new Color(0.57f, 0.77f, 0.91f, 1f));

        // 1b. Katman 0: Çapraz geçişli tam ekran paralaks biyom dünya arka planı + süzülen bulutlar
        BuildBiomeWorldBackdrop(transform);

        // 2. Paralaks derinlik katmanı (0.32x hızda kayar)
        BuildParallaxBackground(transform);

        // 2b. Katman 1 (Midground Silhouettes, %45 paralaks) konteyneri — ScrollView altında
        GameObject midgroundHost = CreateUIObject("MidgroundParallaxHost", transform);
        StretchFull(midgroundHost.GetComponent<RectTransform>());

        // 3. Katman 2: Kaydırılabilir 3D yükseliş haritası (%100 hız)
        GameObject scrollObj = CreateUIObject("ScrollView", transform);
        RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
        StretchFull(scrollRt);

        Image scrollHit = scrollObj.AddComponent<Image>();
        scrollHit.color = new Color(0f, 0f, 0f, 0f);
        scrollHit.raycastTarget = true;

        scrollRect = scrollObj.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.inertia = true;
        scrollRect.decelerationRate = 0.135f;
        // Çift kaymayı önlemek için dahili OnScroll kapatılır; PC tekerleğini Update() doğrudan Mouse.current.scroll ile sürer
        scrollRect.scrollSensitivity = 0f;

        LevelMapScrollDragRelay dragRelay = scrollObj.AddComponent<LevelMapScrollDragRelay>();
        dragRelay.Init(this);

        GameObject viewportObj = CreateUIObject("Viewport", scrollObj.transform);
        viewportRect = viewportObj.GetComponent<RectTransform>();
        StretchFull(viewportRect);
        viewportObj.AddComponent<RectMask2D>();
        scrollRect.viewport = viewportRect;

        // Content alttan yukarı büyür (anchor/pivot Y = 0 -> Seviye 1 en altta, 100 en üstte)
        GameObject contentObj = CreateUIObject("Content", viewportObj.transform);
        contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0.5f, 0f);
        contentRect.anchorMax = new Vector2(0.5f, 0f);
        contentRect.pivot = new Vector2(0.5f, 0f);
        contentRect.anchoredPosition = Vector2.zero;
        scrollRect.content = contentRect;

        // Katmanlar (alttan üste doğru çizim sırası: manzaralar köprülerin ve düğümlerin arkasında)
        GameObject landmarksLayer = CreateUIObject("LandmarksLayer", contentObj.transform);
        StretchFull(landmarksLayer.GetComponent<RectTransform>());
        landmarksLayerTransform = landmarksLayer.transform;

        GameObject bridgesLayer = CreateUIObject("BridgesLayer", contentObj.transform);
        StretchFull(bridgesLayer.GetComponent<RectTransform>());

        GameObject gatesLayer = CreateUIObject("BiomeGatesLayer", contentObj.transform);
        StretchFull(gatesLayer.GetComponent<RectTransform>());

        GameObject haloLayer = CreateUIObject("ActiveHaloLayer", contentObj.transform);
        StretchFull(haloLayer.GetComponent<RectTransform>());

        GameObject nodesLayer = CreateUIObject("NodesLayer", contentObj.transform);
        StretchFull(nodesLayer.GetComponent<RectTransform>());

        GameObject overlayLayer = CreateUIObject("ActiveOverlayLayer", contentObj.transform);
        StretchFull(overlayLayer.GetComponent<RectTransform>());

        // Tüm 100 seviyenin kıvrımlı 3D tırmanış koordinatlarını hesapla
        TMP_FontAsset font = GetSharedFont();
        float cursorY = BottomStartPadding;

        for (int level = 1; level <= LevelProgressionData.TotalLevels; level++)
        {
            LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(level);
            LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(cfg.biomeIndex);

            if (level == biome.startLevel)
            {
                if (level > 1)
                {
                    cursorY += BiomeGateGapY * 0.45f;
                }
                biomeGateYFromBottom.Add(cursorY);
                cursorY += BiomeGateGapY;
            }

            float t = (level - 1) * 0.68f;
            float x = Mathf.Sin(t) * PathAmplitudeX;
            nodePositions.Add(new Vector2(x, cursorY));

            cursorY += NodeStepY;
        }

        bool useFull16World = HasFull16WorldPanels(planetaryMapAssets);
        contentTotalHeight = cursorY + TopSummitPadding;
        if (useFull16World)
        {
            contentTotalHeight = Mathf.Max(contentTotalHeight, FullWorldMinTotalHeight);
        }
        contentRect.sizeDelta = new Vector2(ContentWidth, contentTotalHeight);

        // 3B biyom manzaralarını S-eğrisinin karşı tarafına yerleştir (köprülerin arkasında)
        BuildBiomeLandmarks(landmarksLayerTransform);

        bool usePlanetaryForFirstTwo = HasAnyPlanetarySprite(planetaryMapAssets);

        // 3D köprü segmentlerini oluştur (Bütünleşik 3B dünya panellerinde 3B yol doğrudan arazide yer alır)
        for (int i = 0; i < LevelProgressionData.TotalLevels - 1; i++)
        {
            if (useFull16World || (usePlanetaryForFirstTwo && i < 30))
            {
                bridgeSideImages.Add(null);
                bridgeDeckImages.Add(null);
                bridgeStripeImages.Add(null);
                continue;
            }

            LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(i + 1);
            LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(cfg.biomeIndex);
            BuildBridgeSegment(bridgesLayer.transform, nodePositions[i], nodePositions[i + 1], biome.pathStripe, i);
        }

        // 7 bölge kapı plağını (arch/plaque) oluştur
        for (int b = 0; b < LevelProgressionData.BiomeCount; b++)
        {
            LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(b);
            BuildBiomeGatePlaque(gatesLayer.transform, biome, biomeGateYFromBottom[b], font);
        }

        // Zirve taç kemerini yalnızca 16 panelli 3B şato yoksa ekle (3B final şatosunun önünü kapatmasın)
        if (!useFull16World)
        {
            Vector2 summitPos = nodePositions[nodePositions.Count - 1];
            BuildSummitCrest(gatesLayer.transform, summitPos + new Vector2(0f, 182f), font);
        }

        // Aktif halo halkası (seçili/aktif kaidenin altında parlar)
        GameObject haloObj = CreateUIObject("ActiveHalo", haloLayer.transform);
        activeHaloRect = haloObj.GetComponent<RectTransform>();
        activeHaloRect.anchorMin = new Vector2(0.5f, 0f);
        activeHaloRect.anchorMax = new Vector2(0.5f, 0f);
        activeHaloRect.pivot = new Vector2(0.5f, 0.5f);
        activeHaloRect.sizeDelta = new Vector2(268f, 268f);
        activeHaloImage = haloObj.AddComponent<Image>();
        activeHaloImage.sprite = fallbackCircleSprite;
        activeHaloImage.color = new Color(0.14f, 0.85f, 0.58f, 0.42f);
        activeHaloImage.raycastTarget = false;

        // 3D seramik kaideleri yüksekten alçağa oluştur (öndeki kaideler alttakini doğal örtsün)
        for (int i = 0; i < LevelProgressionData.TotalLevels; i++)
        {
            nodeSideImages.Add(null);
            nodeFaceImages.Add(null);
            nodeRimImages.Add(null);
            nodeRootRects.Add(null);
            nodeNumberTexts.Add(null);
            nodeLockIcons.Add(null);
            nodeStarPipLists.Add(null);
        }

        for (int i = LevelProgressionData.TotalLevels - 1; i >= 0; i--)
        {
            int level = i + 1;
            BuildLevelPedestal(nodesLayer.transform, level, nodePositions[i], font);
        }

        // Aktif seviyenin üzerinde hafifçe süzülen elmas işaretçi
        BuildActiveBeacon(overlayLayer.transform);

        // 3b. Katman 3 (Foreground Atmosphere, %125 paralaks) konteyneri — ScrollView üstünde, MapHudSafeArea altında
        GameObject foregroundHost = CreateUIObject("ForegroundAtmosphereHost", transform);
        StretchFull(foregroundHost.GetComponent<RectTransform>());

        atmosphereLayer = GetComponent<LevelMapAtmosphereLayer>();
        if (atmosphereLayer == null)
        {
            atmosphereLayer = gameObject.AddComponent<LevelMapAtmosphereLayer>();
        }
        atmosphereLayer.Initialize(midgroundHost.transform, foregroundHost.transform, biomeMidgroundSprites);

        // 3c. 2.5D Gezegen Dünya Zemini, Kıvrımlı Yol, Çevre Modelleri ve Ufuk Eğriliği (İlk Köprü & Buzul Dağı)
        if (usePlanetaryForFirstTwo)
        {
            planetaryTerrain = GetComponent<LevelMapPlanetaryTerrain>();
            if (planetaryTerrain == null)
            {
                planetaryTerrain = gameObject.AddComponent<LevelMapPlanetaryTerrain>();
            }
            planetaryTerrain.Initialize(
                contentObj.transform,
                foregroundHost.transform,
                planetaryMapAssets,
                nodePositions,
                biomeGateYFromBottom,
                currentUnlockedLevel);

            planetaryTerrain.ClearRegisteredPedestals();
            int planetaryNodeCount = useFull16World ? nodeRootRects.Count : Mathf.Min(30, nodeRootRects.Count);
            for (int i = 0; i < planetaryNodeCount; i++)
            {
                if (nodeRootRects[i] != null)
                {
                    planetaryTerrain.RegisterLevelPedestal(i, nodeRootRects[i], nodePositions[i]);
                }
            }
        }

        // 3d. Dünya alt sınırında (Seviye 1 altı, y=0..275) pofuduk pastel bulut silikleşme örtüsü
        GameObject bottomCloudObj = CreateUIObject("BottomCloudBank", contentObj.transform);
        bottomCloudBankRect = bottomCloudObj.GetComponent<RectTransform>();
        bottomCloudBankRect.anchorMin = new Vector2(0.5f, 0f);
        bottomCloudBankRect.anchorMax = new Vector2(0.5f, 0f);
        bottomCloudBankRect.pivot = new Vector2(0.5f, 0f);
        bottomCloudBankRect.anchoredPosition = Vector2.zero;
        bottomCloudBankRect.sizeDelta = new Vector2(1200f, 275f);
        lastSyncedBottomCloudWidth = 1200f;
        bottomCloudObj.AddComponent<LevelMapBottomCloudGraphic>();
        // Zemin katmanının üstünde, kapı plakaları ve seviye düğümlerinin altında konumlandır
        int cloudSibling = Mathf.Min(gatesLayer.transform.GetSiblingIndex(), nodesLayer.transform.GetSiblingIndex());
        bottomCloudObj.transform.SetSiblingIndex(cloudSibling);

        // 4. Çentik/home-bar boşluğu olmadan tam ekran yumuşak kenar geçişleri
        BuildEdgeFadeOverlay(transform, true, 260f, 0.42f);
        BuildEdgeFadeOverlay(transform, false, 235f, 0.42f);

        // 5. Safe Area uyumlu yüzen (floating) pofuduk üst ve alt HUD kapsülleri/butonları
        GameObject mapHudSafeObj = CreateUIObject("MapHudSafeArea", transform);
        StretchFull(mapHudSafeObj.GetComponent<RectTransform>());
        mapHudSafeObj.AddComponent<SafeAreaFitter>();

        BuildTopBar(mapHudSafeObj.transform, font);
        BuildBottomBar(mapHudSafeObj.transform, font);
    }

    private void BuildEdgeFadeOverlay(Transform parent, bool isTop, float height, float peakAlpha)
    {
        GameObject fadeObj = CreateUIObject(isTop ? "TopEdgeFade" : "BottomEdgeFade", parent);
        RectTransform rt = fadeObj.GetComponent<RectTransform>();
        rt.anchorMin = isTop ? new Vector2(0f, 1f) : new Vector2(0f, 0f);
        rt.anchorMax = isTop ? new Vector2(1f, 1f) : new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, isTop ? 1f : 0f);
        rt.sizeDelta = new Vector2(0f, height);
        rt.anchoredPosition = Vector2.zero;

        LevelMapEdgeFadeGraphic fade = fadeObj.AddComponent<LevelMapEdgeFadeGraphic>();
        fade.raycastTarget = false;
        Color clearTint = new Color(0.95f, 0.985f, 1f, 0f);
        Color softTint = new Color(0.95f, 0.985f, 1f, peakAlpha);
        if (isTop)
        {
            fade.SetFade(clearTint, softTint);
        }
        else
        {
            fade.SetFade(softTint, clearTint);
        }
    }

    private void BuildBiomeWorldBackdrop(Transform parent)
    {
        GameObject worldRoot = CreateUIObject("BiomeWorldBackdrop", parent);
        StretchFull(worldRoot.GetComponent<RectTransform>());

        // A/B çapraz geçiş konteyneri (dikey %118 boyutlu — paralaks kaymasında boşluk oluşmaz)
        GameObject swapRoot = CreateUIObject("BackdropSwapRoot", worldRoot.transform);
        StretchFull(swapRoot.GetComponent<RectTransform>());

        backdropImageA = CreateOversizedBackdropImage("BiomeBackdropA", swapRoot.transform, out backdropRectA);
        backdropImageB = CreateOversizedBackdropImage("BiomeBackdropB", swapRoot.transform, out backdropRectB);
        hasInitializedBiomeBlend = false;

        // Ön plan kaide/köprü/manzara okunabilirliğini koruyan fısıltı inceliğinde pastel tül
        GameObject veilObj = CreateUIObject("BiomeReadabilityVeil", worldRoot.transform);
        StretchFull(veilObj.GetComponent<RectTransform>());
        backdropVeilImage = veilObj.AddComponent<Image>();
        backdropVeilImage.color = veilCurrentColor;
        backdropVeilImage.raycastTarget = false;

        // Üst gökyüzünde çok yavaş süzülen güneşli pastel bulutlar
        GameObject cloudsObj = CreateUIObject("DriftingCloudsLayer", worldRoot.transform);
        StretchFull(cloudsObj.GetComponent<RectTransform>());

        AddDriftingCloud(cloudsObj.transform, "Cloud_0", -360f, 0.86f, 440f, 126f, 11f, 0.22f);
        AddDriftingCloud(cloudsObj.transform, "Cloud_1", 210f, 0.78f, 360f, 102f, 15f, 0.17f);
        AddDriftingCloud(cloudsObj.transform, "Cloud_2", -80f, 0.69f, 490f, 138f, 8.5f, 0.14f);
        AddDriftingCloud(cloudsObj.transform, "Cloud_3", 480f, 0.91f, 310f, 92f, 13f, 0.19f);
    }

    private static Image CreateOversizedBackdropImage(string name, Transform parent, out RectTransform rt)
    {
        GameObject obj = CreateUIObject(name, parent);
        rt = obj.GetComponent<RectTransform>();
        // Dikeyde %118 yükseklik (-0.09..1.09) -> ±%5 paralaks kaymasında kenar boşluğu sıfır
        rt.anchorMin = new Vector2(0f, -0.09f);
        rt.anchorMax = new Vector2(1f, 1.09f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;

        Image img = obj.AddComponent<Image>();
        img.preserveAspect = false;
        img.raycastTarget = false;
        img.color = new Color(1f, 1f, 1f, 0f);
        img.enabled = false;
        return img;
    }

    private void AddDriftingCloud(
        Transform parent,
        string name,
        float startX,
        float yAnchor,
        float width,
        float height,
        float speed,
        float alpha)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, yAnchor);
        rt.anchorMax = new Vector2(0.5f, yAnchor);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(width, height);
        rt.anchoredPosition = new Vector2(startX, 0f);

        Image img = obj.AddComponent<Image>();
        img.sprite = fallbackCircleSprite;
        img.color = new Color(1f, 1f, 1f, alpha);
        img.raycastTarget = false;

        cloudDriftEntries.Add(new CloudDriftEntry
        {
            rect = rt,
            x = startX,
            speed = speed
        });
    }

    private Sprite GetBiomeBackdropSprite(int biomeIndex)
    {
        if (biomeBackdropSprites == null || biomeBackdropSprites.Length == 0)
        {
            return null;
        }

        if (biomeIndex >= 0 && biomeIndex < biomeBackdropSprites.Length)
        {
            return biomeBackdropSprites[biomeIndex];
        }

        return null;
    }

    private void TransitionBiomeBackdrop(int biomeIndex, LevelProgressionData.BiomeTheme biome, bool immediate)
    {
        // Sürekli kaydırma tabanlı yumuşak geçiş ApplyContinuousBackdropBlend ile yürütülür
        if (immediate)
        {
            targetBiomeBlendFloat = Mathf.Clamp(biomeIndex, 0, LevelProgressionData.BiomeCount - 1);
            smoothedBiomeBlendFloat = targetBiomeBlendFloat;
            hasInitializedBiomeBlend = true;
            ApplyContinuousBackdropBlend(true);
        }
    }

    private void UpdateBackdropCrossfade(float dt)
    {
        if (!hasInitializedBiomeBlend)
        {
            return;
        }

        float diff = targetBiomeBlendFloat - smoothedBiomeBlendFloat;
        if (Mathf.Abs(diff) < 0.0005f)
        {
            if (smoothedBiomeBlendFloat != targetBiomeBlendFloat)
            {
                smoothedBiomeBlendFloat = targetBiomeBlendFloat;
                ApplyContinuousBackdropBlend(false);
            }
            return;
        }

        // Yavaş ve sinematik üstel sönümleme: hızlı kaydırmalarda bile asla ani sıçrama yapmaz
        float k = 1f - Mathf.Exp(-dt * BackdropSmoothDampSpeed);
        smoothedBiomeBlendFloat = Mathf.Lerp(smoothedBiomeBlendFloat, targetBiomeBlendFloat, k);
        ApplyContinuousBackdropBlend(false);
    }

    private void ApplyContinuousBackdropBlend(bool force)
    {
        int maxBiome = LevelProgressionData.BiomeCount - 1;
        float clamped = Mathf.Clamp(smoothedBiomeBlendFloat, 0f, maxBiome);
        int lowerBiome = Mathf.FloorToInt(clamped);
        int upperBiome = Mathf.Min(maxBiome, lowerBiome + 1);
        float rawT = clamped - lowerBiome;
        // Çift yumuşatılmış S-eğrisi (smootherstep): geçişin başı ve sonu ipek gibi akar
        float smoothT = rawT * rawT * rawT * (rawT * (rawT * 6f - 15f) + 10f);

        if (!force && lowerBiome == lastAppliedLowerBiome && upperBiome == lastAppliedUpperBiome && Mathf.Abs(smoothT - lastAppliedBlendT) < 0.001f)
        {
            return;
        }

        lastAppliedLowerBiome = lowerBiome;
        lastAppliedUpperBiome = upperBiome;
        lastAppliedBlendT = smoothT;

        if (backdropImageA != null && backdropImageB != null)
        {
            Sprite lowerSprite = GetBiomeBackdropSprite(lowerBiome);
            Sprite upperSprite = GetBiomeBackdropSprite(upperBiome);

            // Alt katman: önceki biyom (tam görünür); üst katman: sonraki biyom (0 -> 1 kademeli eriyerek)
            if (backdropImageA.sprite != lowerSprite)
            {
                backdropImageA.sprite = lowerSprite;
            }
            bool showLower = lowerSprite != null && smoothT < 0.999f;
            backdropImageA.enabled = showLower;
            if (showLower)
            {
                backdropImageA.color = new Color(1f, 1f, 1f, BackdropTargetAlpha);
            }

            bool showUpper = upperSprite != null && upperBiome != lowerBiome && smoothT > 0.001f;
            if (backdropImageB.sprite != upperSprite)
            {
                backdropImageB.sprite = upperSprite;
            }
            backdropImageB.enabled = showUpper;
            if (showUpper)
            {
                backdropImageB.transform.SetAsLastSibling();
                backdropImageB.color = new Color(1f, 1f, 1f, smoothT * BackdropTargetAlpha);
            }
        }

        LevelProgressionData.BiomeTheme bLower = LevelProgressionData.GetBiome(lowerBiome);
        LevelProgressionData.BiomeTheme bUpper = LevelProgressionData.GetBiome(upperBiome);

        if (backdropVeilImage != null)
        {
            Color skyTop = Color.Lerp(bLower.skyTop, bUpper.skyTop, smoothT);
            veilCurrentColor = new Color(skyTop.r, skyTop.g, skyTop.b, BackdropVeilAlpha);
            backdropVeilImage.color = veilCurrentColor;
        }

        if (backdropGraphic != null)
        {
            Color accent = Color.Lerp(bLower.pathStripe, bUpper.pathStripe, smoothT);
            backdropGraphic.SetGradient(
                Color.Lerp(new Color(0.86f, 0.94f, 0.99f, 1f), accent, 0.10f),
                Color.Lerp(new Color(0.73f, 0.87f, 0.96f, 1f), accent, 0.14f),
                Color.Lerp(new Color(0.58f, 0.77f, 0.90f, 1f), accent, 0.18f));
        }
    }

    private void UpdateDriftingClouds(float dt)
    {
        for (int i = 0; i < cloudDriftEntries.Count; i++)
        {
            CloudDriftEntry entry = cloudDriftEntries[i];
            if (entry.rect == null)
            {
                continue;
            }

            entry.x += entry.speed * dt;
            if (entry.x > CloudWrapHalfWidth)
            {
                entry.x = -CloudWrapHalfWidth;
            }
            entry.rect.anchoredPosition = new Vector2(entry.x, 0f);
            cloudDriftEntries[i] = entry;
        }
    }

    private void BuildParallaxBackground(Transform parent)
    {
        GameObject layerObj = CreateUIObject("ParallaxLayer", parent);
        RectTransform layerRt = layerObj.GetComponent<RectTransform>();
        StretchFull(layerRt);

        GameObject contentObj = CreateUIObject("ParallaxContent", layerObj.transform);
        parallaxContent = contentObj.GetComponent<RectTransform>();
        parallaxContent.anchorMin = new Vector2(0.5f, 0f);
        parallaxContent.anchorMax = new Vector2(0.5f, 0f);
        parallaxContent.pivot = new Vector2(0.5f, 0f);
        parallaxContent.sizeDelta = new Vector2(1400f, ParallaxTileHeight * 3f);
        parallaxContent.anchoredPosition = Vector2.zero;

        // 3 tekrarlı blok ile kesintisiz dikey paralaks döngüsü
        for (int tile = 0; tile < 3; tile++)
        {
            float baseY = tile * ParallaxTileHeight;

            // Yumuşak ufuk şeritleri
            AddParallaxBand(parallaxContent, baseY + 260f, 180f, new Color(1f, 1f, 1f, 0.09f));
            AddParallaxBand(parallaxContent, baseY + 940f, 220f, new Color(0.18f, 0.44f, 0.68f, 0.04f));
            AddParallaxBand(parallaxContent, baseY + 1410f, 120f, new Color(1f, 1f, 1f, 0.07f));

            // Dev mimari prizma elmasları (döndürülmüş yuvarlatılmış kareler)
            AddParallaxDiamond(parallaxContent, new Vector2(-390f, baseY + 220f), 320f, new Color(1f, 1f, 1f, 0.14f));
            AddParallaxDiamond(parallaxContent, new Vector2(420f, baseY + 540f), 400f, new Color(0.12f, 0.42f, 0.66f, 0.07f));
            AddParallaxDiamond(parallaxContent, new Vector2(-240f, baseY + 890f), 250f, new Color(1f, 1f, 1f, 0.11f));
            AddParallaxDiamond(parallaxContent, new Vector2(360f, baseY + 1180f), 280f, new Color(1f, 1f, 1f, 0.12f));
            AddParallaxDiamond(parallaxContent, new Vector2(-430f, baseY + 1440f), 340f, new Color(0.15f, 0.36f, 0.58f, 0.06f));
        }
    }

    private void AddParallaxBand(Transform parent, float y, float height, Color color)
    {
        GameObject band = CreateUIObject("HorizonBand", parent);
        RectTransform rt = band.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(1500f, height);
        rt.anchoredPosition = new Vector2(0f, y);

        Image img = band.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private void AddParallaxDiamond(Transform parent, Vector2 pos, float size, Color color)
    {
        GameObject d = CreateUIObject("PrismDiamond", parent);
        RectTransform rt = d.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = pos;
        rt.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Image img = d.AddComponent<Image>();
        img.sprite = fallbackRoundedSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
    }

    private void BuildBiomeLandmarks(Transform parent)
    {
        if (parent == null)
        {
            return;
        }

        for (int i = parent.childCount - 1; i >= 0; i--)
        {
            Destroy(parent.GetChild(i).gameObject);
        }
        landmarkBobEntries.Clear();

        if (biomeLandmarkSprites == null || biomeLandmarkSprites.Length == 0 || nodePositions.Count == 0 || biomeGateYFromBottom.Count == 0)
        {
            return;
        }

        List<Vector2> placedPositions = new List<Vector2>(40);
        List<LandmarkCandidate> candidates = new List<LandmarkCandidate>(64);
        List<LandmarkCandidate> chosenForBiome = new List<LandmarkCandidate>(6);
        float lastSideSign = 0f;

        bool skipAllLandmarks = HasFull16WorldPanels(planetaryMapAssets);
        bool skipFirstTwoBiomes = HasAnyPlanetarySprite(planetaryMapAssets);

        for (int b = 0; b < LevelProgressionData.BiomeCount; b++)
        {
            if (skipAllLandmarks || (skipFirstTwoBiomes && b < 2))
            {
                continue;
            }

            if (b >= biomeGateYFromBottom.Count)
            {
                break;
            }

            if (GetBiomeLandmarkSprite(b, 0) == null && GetBiomeLandmarkSprite(b, 1) == null && GetBiomeExtraLandmarkSprite(b) == null)
            {
                continue;
            }

            float gateY = biomeGateYFromBottom[b];
            float biomeTopY = (b + 1 < biomeGateYFromBottom.Count)
                ? biomeGateYFromBottom[b + 1]
                : (nodePositions[nodePositions.Count - 1].y + 138f);

            float startY = gateY + 260f;
            float endY = biomeTopY - 120f;
            if (endY <= startY)
            {
                continue;
            }

            // 1. Biyom boyunca ~120px adımlarla sol/sağ aday noktaları topla ve tüm mesafeleri doğrula
            candidates.Clear();
            int stepIndex = 0;
            for (float candY = startY; candY <= endY; candY += LandmarkCandidateStepY)
            {
                if (!HasGatePlaqueClearance(candY))
                {
                    stepIndex++;
                    continue;
                }

                float xJitter = (((b * 7 + stepIndex * 5) % 9) - 4) * 3.5f; // -14..+14px organik çeşitlilik
                float absX = Mathf.Clamp(310f + xJitter, LandmarkMinX, LandmarkMaxX);

                for (int s = 0; s < 2; s++)
                {
                    float sideSign = (s == 0) ? -1f : 1f;
                    Vector2 candPos = new Vector2(sideSign * absX, candY);

                    if (TryEvaluateLandmarkClearance(candPos, out float minClearance))
                    {
                        candidates.Add(new LandmarkCandidate
                        {
                            pos = candPos,
                            sideSign = sideSign,
                            minClearance = minClearance
                        });
                    }
                }

                stepIndex++;
            }

            // 2. En yüksek açıklığa ve dengeli sol/sağ salınıma sahip adayları seç
            int targetCount = (b == LevelProgressionData.BiomeCount - 1) ? 4 : 5;
            chosenForBiome.Clear();

            for (int pick = 0; pick < targetCount; pick++)
            {
                int bestIdx = -1;
                float bestScore = float.NegativeInfinity;

                for (int c = 0; c < candidates.Count; c++)
                {
                    LandmarkCandidate cand = candidates[c];
                    if (!HasPlacedLandmarkSpacing(cand.pos, placedPositions))
                    {
                        continue;
                    }

                    // Sol/sağ dönüşüm bonusu ile haritada dengeli çerçeveleme sağla
                    float score = cand.minClearance;
                    if (lastSideSign != 0f && !Mathf.Approximately(cand.sideSign, lastSideSign))
                    {
                        score += 45f;
                    }

                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestIdx = c;
                    }
                }

                if (bestIdx < 0)
                {
                    break;
                }

                LandmarkCandidate chosen = candidates[bestIdx];
                chosenForBiome.Add(chosen);
                placedPositions.Add(chosen.pos);
                lastSideSign = chosen.sideSign;
            }

            // 3. Alttan üste sırala ki varyantlar (3. varyant varsa 0/1/2, yoksa 0/1) düzenli değişsin
            chosenForBiome.Sort((a, c) => a.pos.y.CompareTo(c.pos.y));
            int variantCount = GetBiomeExtraLandmarkSprite(b) != null ? 3 : 2;

            for (int i = 0; i < chosenForBiome.Count; i++)
            {
                LandmarkCandidate chosen = chosenForBiome[i];
                int variant = i % variantCount;
                Sprite sprite = GetBiomeLandmarkSprite(b, variant);
                if (sprite == null)
                {
                    continue;
                }

                float sizeT = ((b * 5 + i * 3) % 7) / 6f;
                float size = Mathf.Lerp(LandmarkMinSize, LandmarkMaxSize, sizeT);

                // Ekran kenarından taşmayı matematiksel olarak kesin engelle (|x| + size/2 <= 463px)
                float maxSafeAbsX = Mathf.Min(LandmarkMaxX, LandmarkMaxOuterEdgeX - size * 0.5f);
                float clampedAbsX = Mathf.Clamp(Mathf.Abs(chosen.pos.x), LandmarkMinX, maxSafeAbsX);
                float finalX = chosen.sideSign * clampedAbsX;

                float rotZ = Mathf.Lerp(-LandmarkMaxTiltDeg, LandmarkMaxTiltDeg, ((b * 7 + i * 5) % 9) / 8f);
                CreateLandmarkInstance(parent, b, i, sprite, finalX, chosen.pos.y, size, rotZ);
            }
        }
    }

    private bool HasGatePlaqueClearance(float candY)
    {
        for (int i = 0; i < biomeGateYFromBottom.Count; i++)
        {
            float gateCenterY = biomeGateYFromBottom[i] + 102f;
            if (Mathf.Abs(candY - gateCenterY) < LandmarkGateClearanceY)
            {
                return false;
            }
        }
        return true;
    }

    private bool TryEvaluateLandmarkClearance(Vector2 candPos, out float minClearance)
    {
        float minNodeDistSq = LandmarkMinNodeDist * LandmarkMinNodeDist;
        float minBridgeDistSq = LandmarkMinBridgeMidDist * LandmarkMinBridgeMidDist;
        float closestNodeDistSq = float.MaxValue;
        float closestBridgeDistSq = float.MaxValue;

        int nodeCount = nodePositions.Count;
        for (int i = 0; i < nodeCount; i++)
        {
            float dx = candPos.x - nodePositions[i].x;
            float dy = candPos.y - nodePositions[i].y;
            float distSq = dx * dx + dy * dy;
            if (distSq < minNodeDistSq)
            {
                minClearance = 0f;
                return false;
            }
            if (distSq < closestNodeDistSq)
            {
                closestNodeDistSq = distSq;
            }

            if (i + 1 < nodeCount)
            {
                float midX = (nodePositions[i].x + nodePositions[i + 1].x) * 0.5f;
                float midY = (nodePositions[i].y + nodePositions[i + 1].y) * 0.5f;
                float bdx = candPos.x - midX;
                float bdy = candPos.y - midY;
                float bDistSq = bdx * bdx + bdy * bdy;
                if (bDistSq < minBridgeDistSq)
                {
                    minClearance = 0f;
                    return false;
                }
                if (bDistSq < closestBridgeDistSq)
                {
                    closestBridgeDistSq = bDistSq;
                }
            }
        }

        minClearance = Mathf.Min(Mathf.Sqrt(closestNodeDistSq), Mathf.Sqrt(closestBridgeDistSq));
        return true;
    }

    private static bool HasPlacedLandmarkSpacing(Vector2 candPos, List<Vector2> placedPositions)
    {
        float minSpacingSq = LandmarkMinSpacing * LandmarkMinSpacing;
        for (int i = 0; i < placedPositions.Count; i++)
        {
            float dx = candPos.x - placedPositions[i].x;
            float dy = candPos.y - placedPositions[i].y;
            if (dx * dx + dy * dy < minSpacingSq)
            {
                return false;
            }
        }
        return true;
    }

    private Sprite GetBiomeExtraLandmarkSprite(int biomeIndex)
    {
        if (biomeExtraLandmarkSprites == null || biomeExtraLandmarkSprites.Length == 0)
        {
            return null;
        }

        if (biomeIndex >= 0 && biomeIndex < biomeExtraLandmarkSprites.Length)
        {
            return biomeExtraLandmarkSprites[biomeIndex];
        }

        return null;
    }

    private Sprite GetBiomeLandmarkSprite(int biomeIndex, int variant)
    {
        if (variant == 2)
        {
            Sprite extra = GetBiomeExtraLandmarkSprite(biomeIndex);
            if (extra != null)
            {
                return extra;
            }
        }

        if (biomeLandmarkSprites != null && biomeLandmarkSprites.Length > 0)
        {
            int primaryIdx = biomeIndex * 2 + (variant & 1);
            if (primaryIdx >= 0 && primaryIdx < biomeLandmarkSprites.Length && biomeLandmarkSprites[primaryIdx] != null)
            {
                return biomeLandmarkSprites[primaryIdx];
            }

            int fallbackIdx = biomeIndex * 2 + (1 - (variant & 1));
            if (fallbackIdx >= 0 && fallbackIdx < biomeLandmarkSprites.Length && biomeLandmarkSprites[fallbackIdx] != null)
            {
                return biomeLandmarkSprites[fallbackIdx];
            }
        }

        return GetBiomeExtraLandmarkSprite(biomeIndex);
    }

    private void CreateLandmarkInstance(
        Transform parent,
        int biomeIndex,
        int instanceIndex,
        Sprite sprite,
        float xPos,
        float yPos,
        float size,
        float rotZ)
    {
        // Sabit kök: gölge yerde sabit kalır, 3B görsel üstünde hafifçe süzülür
        GameObject anchorObj = CreateUIObject($"Landmark_B{biomeIndex}_{instanceIndex}", parent);
        RectTransform anchorRt = anchorObj.GetComponent<RectTransform>();
        anchorRt.anchorMin = new Vector2(0.5f, 0f);
        anchorRt.anchorMax = new Vector2(0.5f, 0f);
        anchorRt.pivot = new Vector2(0.5f, 0.5f);
        anchorRt.sizeDelta = new Vector2(size, size);
        anchorRt.anchoredPosition = new Vector2(xPos, yPos);

        // Yumuşak eliptik alt gölge (diorama tabanının hemen altında sabit)
        GameObject shadowObj = CreateUIObject("Shadow", anchorObj.transform);
        RectTransform shRt = shadowObj.GetComponent<RectTransform>();
        shRt.anchorMin = new Vector2(0.5f, 0.5f);
        shRt.anchorMax = new Vector2(0.5f, 0.5f);
        shRt.pivot = new Vector2(0.5f, 0.5f);
        shRt.sizeDelta = new Vector2(size * 0.68f, size * 0.22f);
        shRt.anchoredPosition = new Vector2(0f, -size * 0.37f);
        Image shImg = shadowObj.AddComponent<Image>();
        shImg.sprite = fallbackCircleSprite;
        shImg.color = LandmarkShadowColor;
        shImg.raycastTarget = false;

        // 3B diorama görseli (bozulmasız oran, hafif eğim, yumuşak süzülme)
        GameObject artObj = CreateUIObject("Art", anchorObj.transform);
        RectTransform artRt = artObj.GetComponent<RectTransform>();
        artRt.anchorMin = new Vector2(0.5f, 0.5f);
        artRt.anchorMax = new Vector2(0.5f, 0.5f);
        artRt.pivot = new Vector2(0.5f, 0.5f);
        artRt.sizeDelta = new Vector2(size, size);
        artRt.anchoredPosition = Vector2.zero;
        artRt.localScale = Vector3.one;
        artRt.localRotation = Quaternion.Euler(0f, 0f, rotZ);

        Image artImg = artObj.AddComponent<Image>();
        artImg.sprite = sprite;
        artImg.preserveAspect = true;
        artImg.color = Color.white;
        artImg.raycastTarget = false;

        landmarkBobEntries.Add(new LandmarkBobEntry
        {
            rootObject = anchorObj,
            rect = artRt,
            baseY = yPos,
            artBaseX = 0f,
            artBaseY = 0f,
            phase = biomeIndex * 1.17f + instanceIndex * 1.73f,
            speed = 1.15f + ((biomeIndex + instanceIndex) % 4) * 0.12f
        });
    }

    private void BuildBridgeSegment(Transform parent, Vector2 fromPos, Vector2 toPos, Color biomeAccent, int index)
    {
        Vector2 delta = toPos - fromPos;
        float length = delta.magnitude;
        float angleDeg = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        Vector2 mid = (fromPos + toPos) * 0.5f;

        // 1. Alt temas gölgesi
        CreateBridgeBar(parent, $"BridgeShadow_{index}", mid + new Vector2(0f, -15f), length, BridgeShadowWidth, angleDeg, BridgeShadowColor);

        // 2. 3D yan kalınlık gövdesi
        Image sideImg = CreateBridgeBar(parent, $"BridgeSide_{index}", mid + new Vector2(0f, -7f), length, BridgeSideWidth, angleDeg, BridgeLockedSide);
        bridgeSideImages.Add(sideImg);

        // 3. Üst seramik köprü yüzeyi
        Color deckColor = Color.Lerp(Color.white, biomeAccent, 0.22f);
        Image deckImg = CreateBridgeBar(parent, $"BridgeDeck_{index}", mid, length, BridgeDeckWidth, angleDeg, deckColor);
        bridgeDeckImages.Add(deckImg);

        // 4. Orta sinyal çizgisi
        Image stripeImg = CreateBridgeBar(parent, $"BridgeStripe_{index}", mid + new Vector2(0f, 1f), length * 0.78f, BridgeStripeWidth, angleDeg, Color.Lerp(biomeAccent, Color.white, 0.3f));
        bridgeStripeImages.Add(stripeImg);
    }

    private Image CreateBridgeBar(Transform parent, string name, Vector2 center, float length, float thickness, float angleDeg, Color color)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(length, thickness);
        rt.anchoredPosition = center;
        rt.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

        Image img = obj.AddComponent<Image>();
        img.sprite = fallbackRoundedSprite;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private void BuildBiomeGatePlaque(Transform parent, LevelProgressionData.BiomeTheme biome, float bottomY, TMP_FontAsset font)
    {
        const float plaqueWidth = 900f;
        const float plaqueHeight = 152f;
        float centerY = bottomY + plaqueHeight * 0.5f + 26f;
        Color accent = biome.pathStripe;
        Color deepAccent = Color.Lerp(accent, SlateDark, 0.28f);

        // Alt gölge
        GameObject shadow = CreateUIObject($"GateShadow_{biome.index}", parent);
        RectTransform shRt = shadow.GetComponent<RectTransform>();
        shRt.anchorMin = new Vector2(0.5f, 0f);
        shRt.anchorMax = new Vector2(0.5f, 0f);
        shRt.pivot = new Vector2(0.5f, 0.5f);
        shRt.sizeDelta = new Vector2(plaqueWidth + 14f, plaqueHeight);
        shRt.anchoredPosition = new Vector2(4f, centerY - 14f);
        Image shImg = shadow.AddComponent<Image>();
        shImg.sprite = fallbackRoundedSprite;
        shImg.type = Image.Type.Sliced;
        shImg.color = new Color(0.07f, 0.14f, 0.26f, 0.22f);
        shImg.raycastTarget = false;

        // 3D alt kalınlık kenarı
        GameObject baseWall = CreateUIObject($"GateBase_{biome.index}", parent);
        RectTransform bwRt = baseWall.GetComponent<RectTransform>();
        bwRt.anchorMin = new Vector2(0.5f, 0f);
        bwRt.anchorMax = new Vector2(0.5f, 0f);
        bwRt.pivot = new Vector2(0.5f, 0.5f);
        bwRt.sizeDelta = new Vector2(plaqueWidth, plaqueHeight);
        bwRt.anchoredPosition = new Vector2(0f, centerY - 8f);
        Image bwImg = baseWall.AddComponent<Image>();
        bwImg.sprite = fallbackRoundedSprite;
        bwImg.type = Image.Type.Sliced;
        bwImg.color = deepAccent;
        bwImg.raycastTarget = false;

        // Ana seramik kapı plakası
        GameObject plaque = CreateUIObject($"BiomeGate_{biome.index}", parent);
        RectTransform pRt = plaque.GetComponent<RectTransform>();
        pRt.anchorMin = new Vector2(0.5f, 0f);
        pRt.anchorMax = new Vector2(0.5f, 0f);
        pRt.pivot = new Vector2(0.5f, 0.5f);
        pRt.sizeDelta = new Vector2(plaqueWidth, plaqueHeight);
        pRt.anchoredPosition = new Vector2(0f, centerY);
        Image pImg = plaque.AddComponent<Image>();
        pImg.sprite = fallbackRoundedSprite;
        pImg.type = Image.Type.Sliced;
        pImg.color = new Color(0.99f, 0.995f, 1f, 0.97f);
        pImg.raycastTarget = false;

        // Yan mimari elmas süsleri
        AddGateFinial(plaque.transform, new Vector2(-plaqueWidth * 0.5f + 2f, 0f), accent);
        AddGateFinial(plaque.transform, new Vector2(plaqueWidth * 0.5f - 2f, 0f), accent);

        // Sol renkli seviye aralığı rozeti
        GameObject rangePill = CreateUIObject("RangePill", plaque.transform);
        RectTransform rpRt = rangePill.GetComponent<RectTransform>();
        rpRt.anchorMin = new Vector2(0f, 0.5f);
        rpRt.anchorMax = new Vector2(0f, 0.5f);
        rpRt.pivot = new Vector2(0f, 0.5f);
        rpRt.sizeDelta = new Vector2(146f, 84f);
        rpRt.anchoredPosition = new Vector2(30f, 0f);
        Image rpImg = rangePill.AddComponent<Image>();
        rpImg.sprite = fallbackRoundedSprite;
        rpImg.type = Image.Type.Sliced;
        rpImg.color = deepAccent;
        rpImg.raycastTarget = false;

        TextMeshProUGUI rangeTxt = CreateLabel(rangePill.transform, "RangeText", $"{biome.startLevel:00}–{biome.endLevel:00}", font, 31f, Color.white, TextAlignmentOptions.Center);
        StretchFull(rangeTxt.rectTransform);

        // Orta büyük başlık ve alt yazı
        TextMeshProUGUI titleTxt = CreateLabel(plaque.transform, "Title", $"{biome.index + 1}. {biome.name}", font, 42f, SlateDark, TextAlignmentOptions.Left);
        titleTxt.rectTransform.anchorMin = new Vector2(0f, 0.48f);
        titleTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        titleTxt.rectTransform.offsetMin = new Vector2(194f, -4f);
        titleTxt.rectTransform.offsetMax = new Vector2(-216f, -12f);

        TextMeshProUGUI subTxt = CreateLabel(plaque.transform, "Subtitle", GetChapterSubtitle(biome.index), font, 26f, SlateMuted, TextAlignmentOptions.Left);
        subTxt.rectTransform.anchorMin = new Vector2(0f, 0f);
        subTxt.rectTransform.anchorMax = new Vector2(1f, 0.48f);
        subTxt.rectTransform.offsetMin = new Vector2(194f, 12f);
        subTxt.rectTransform.offsetMax = new Vector2(-216f, 2f);

        // Sağ yıldız ilerleme göstergesi (büyük 3B yıldız ikonu ile)
        GameObject starObj = CreateUIObject("StarIcon", plaque.transform);
        RectTransform sRt = starObj.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(1f, 0.5f);
        sRt.anchorMax = new Vector2(1f, 0.5f);
        sRt.pivot = new Vector2(1f, 0.5f);
        sRt.sizeDelta = new Vector2(42f, 42f);
        sRt.anchoredPosition = new Vector2(-30f, 0f);
        Image sImg = starObj.AddComponent<Image>();
        sImg.sprite = visualAssets.iconStarFilledSprite != null ? visualAssets.iconStarFilledSprite : fallbackCircleSprite;
        sImg.preserveAspect = true;
        sImg.color = visualAssets.iconStarFilledSprite != null ? Color.white : ActiveGold;
        sImg.raycastTarget = false;

        int maxStars = (biome.endLevel - biome.startLevel + 1) * 3;
        TextMeshProUGUI starsTxt = CreateLabel(plaque.transform, "StarsText", $"0 / {maxStars}", font, 32f, deepAccent, TextAlignmentOptions.Right);
        starsTxt.rectTransform.anchorMin = new Vector2(1f, 0f);
        starsTxt.rectTransform.anchorMax = new Vector2(1f, 1f);
        starsTxt.rectTransform.offsetMin = new Vector2(-224f, 0f);
        starsTxt.rectTransform.offsetMax = new Vector2(-80f, 0f);
        biomeStarLabels.Add(starsTxt);
    }

    private void AddGateFinial(Transform parent, Vector2 pos, Color color)
    {
        GameObject fin = CreateUIObject("Finial", parent);
        RectTransform rt = fin.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(26f, 26f);
        rt.anchoredPosition = pos;
        rt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image img = fin.AddComponent<Image>();
        img.sprite = fallbackRoundedSprite;
        img.color = color;
        img.raycastTarget = false;
    }

    private void BuildSummitCrest(Transform parent, Vector2 pos, TMP_FontAsset font)
    {
        GameObject crest = CreateUIObject("SummitCrest", parent);
        RectTransform rt = crest.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(440f, 88f);
        rt.anchoredPosition = pos;

        Image img = crest.AddComponent<Image>();
        img.sprite = fallbackRoundedSprite;
        img.type = Image.Type.Sliced;
        img.color = ActiveGoldDeep;
        img.raycastTarget = false;

        GameObject face = CreateUIObject("Face", crest.transform);
        RectTransform fRt = face.GetComponent<RectTransform>();
        fRt.anchorMin = Vector2.zero;
        fRt.anchorMax = Vector2.one;
        fRt.offsetMin = new Vector2(4f, 8f);
        fRt.offsetMax = new Vector2(-4f, -3f);
        Image fImg = face.AddComponent<Image>();
        fImg.sprite = fallbackRoundedSprite;
        fImg.type = Image.Type.Sliced;
        fImg.color = ActiveGold;
        fImg.raycastTarget = false;

        TextMeshProUGUI label = CreateLabel(face.transform, "Text", "PRİZMA ZİRVE", font, 34f, SlateDark, TextAlignmentOptions.Center);
        StretchFull(label.rectTransform);
    }

    private void BuildLevelPedestal(Transform parent, int level, Vector2 pos, TMP_FontAsset font)
    {
        int idx = level - 1;
        LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(level);
        LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(cfg.biomeIndex);
        Color deepAccent = Color.Lerp(biome.pathStripe, SlateDark, 0.28f);

        GameObject root = CreateUIObject($"LevelNode_{level}", parent);
        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.5f, 0f);
        rootRt.anchorMax = new Vector2(0.5f, 0f);
        rootRt.pivot = new Vector2(0.5f, 0.5f);
        rootRt.sizeDelta = new Vector2(PadWidth + 24f, PadHeight + 40f);
        rootRt.anchoredPosition = pos;
        nodeRootRects[idx] = rootRt;

        bool useStonePad = HasStonePadSprites();

        // 1. Yumuşak eliptik alt gölge (yuvarlak taş platformda araziye oturan temas gölgesi)
        GameObject shadowObj = CreateUIObject("Shadow", root.transform);
        RectTransform shRt = shadowObj.GetComponent<RectTransform>();
        shRt.anchorMin = new Vector2(0.5f, 0.5f);
        shRt.anchorMax = new Vector2(0.5f, 0.5f);
        shRt.pivot = new Vector2(0.5f, 0.5f);
        shRt.sizeDelta = useStonePad ? new Vector2(158f, 114f) : new Vector2(PadWidth + 8f, PadHeight + 6f);
        shRt.anchoredPosition = useStonePad ? new Vector2(3f, -15f) : new Vector2(PadShadowOffsetX, PadShadowOffsetY);
        Image shImg = shadowObj.AddComponent<Image>();
        shImg.sprite = useStonePad ? fallbackCircleSprite : fallbackRoundedSprite;
        shImg.type = useStonePad ? Image.Type.Simple : Image.Type.Sliced;
        shImg.color = useStonePad ? new Color(0.05f, 0.12f, 0.20f, 0.36f) : PadShadowColor;
        shImg.raycastTarget = false;

        // 2. 3D ekstrüde yan kaide duvarı (yuvarlak taş platform kullanıldığında gizli)
        GameObject sideObj = CreateUIObject("SideWall", root.transform);
        RectTransform sideRt = sideObj.GetComponent<RectTransform>();
        sideRt.anchorMin = new Vector2(0.5f, 0.5f);
        sideRt.anchorMax = new Vector2(0.5f, 0.5f);
        sideRt.pivot = new Vector2(0.5f, 0.5f);
        sideRt.sizeDelta = new Vector2(PadWidth, PadHeight);
        sideRt.anchoredPosition = new Vector2(0f, -PadExtrudeY);
        Image sideImg = sideObj.AddComponent<Image>();
        sideImg.sprite = fallbackRoundedSprite;
        sideImg.type = Image.Type.Sliced;
        sideImg.color = LockedSide;
        sideImg.raycastTarget = false;
        sideObj.SetActive(!useStonePad);
        nodeSideImages[idx] = sideImg;

        // 3. Dış çerçeve / bevel halkası (yuvarlak taş platform kullanıldığında gizli)
        GameObject rimObj = CreateUIObject("Rim", root.transform);
        RectTransform rimRt = rimObj.GetComponent<RectTransform>();
        rimRt.anchorMin = new Vector2(0.5f, 0.5f);
        rimRt.anchorMax = new Vector2(0.5f, 0.5f);
        rimRt.pivot = new Vector2(0.5f, 0.5f);
        rimRt.sizeDelta = new Vector2(PadWidth, PadHeight);
        rimRt.anchoredPosition = new Vector2(0f, 4f);
        Image rimImg = rimObj.AddComponent<Image>();
        rimImg.sprite = fallbackRoundedSprite;
        rimImg.type = Image.Type.Sliced;
        rimImg.color = Color.white;
        rimImg.raycastTarget = false;
        rimObj.SetActive(!useStonePad);
        nodeRimImages[idx] = rimImg;

        // 4. Üst yüzey: Yuvarlak 3B oyma taş platform (veya yedek seramik yüzey) — tıklama hedefi
        GameObject faceObj = CreateUIObject("Face", root.transform);
        RectTransform faceRt = faceObj.GetComponent<RectTransform>();
        faceRt.anchorMin = new Vector2(0.5f, 0.5f);
        faceRt.anchorMax = new Vector2(0.5f, 0.5f);
        faceRt.pivot = new Vector2(0.5f, 0.5f);
        faceRt.sizeDelta = useStonePad ? new Vector2(166f, 142f) : new Vector2(PadWidth - 10f, PadHeight - 10f);
        faceRt.anchoredPosition = useStonePad ? new Vector2(0f, 0f) : new Vector2(0f, 5f);
        Image faceImg = faceObj.AddComponent<Image>();
        faceImg.sprite = useStonePad ? stonePadUnlockedSprite : fallbackRoundedSprite;
        faceImg.type = useStonePad ? Image.Type.Simple : Image.Type.Sliced;
        faceImg.preserveAspect = useStonePad;
        faceImg.color = Color.white;
        faceImg.raycastTarget = true;
        nodeFaceImages[idx] = faceImg;

        // Üst seramik parlama şeridi (yalnızca yedek modda)
        GameObject glossObj = CreateUIObject("Gloss", faceObj.transform);
        RectTransform gRt = glossObj.GetComponent<RectTransform>();
        gRt.anchorMin = new Vector2(0.12f, 0.56f);
        gRt.anchorMax = new Vector2(0.88f, 0.90f);
        gRt.offsetMin = Vector2.zero;
        gRt.offsetMax = Vector2.zero;
        Image gImg = glossObj.AddComponent<Image>();
        gImg.sprite = fallbackRoundedSprite;
        gImg.type = Image.Type.Sliced;
        gImg.color = new Color(1f, 1f, 1f, 0.24f);
        gImg.raycastTarget = false;
        glossObj.SetActive(!useStonePad);

        Button btn = root.AddComponent<Button>();
        btn.targetGraphic = faceImg;
        btn.transition = Selectable.Transition.None;
        int capturedLevel = level;
        btn.onClick.AddListener(() => OnTileClicked(capturedLevel));
        root.AddComponent<ButtonPressBounce>();

        // Seviye numarası (büyük ve ilk bakışta okunur)
        TextMeshProUGUI numTxt = CreateLabel(faceObj.transform, "Number", level.ToString(), font, 56f, SlateDark, TextAlignmentOptions.Center);
        numTxt.rectTransform.anchorMin = new Vector2(0f, 0.22f);
        numTxt.rectTransform.anchorMax = new Vector2(1f, 0.94f);
        numTxt.rectTransform.offsetMin = Vector2.zero;
        numTxt.rectTransform.offsetMax = Vector2.zero;
        nodeNumberTexts[idx] = numTxt;

        // Kilitli seviye ikonu
        GameObject lockObj = CreateUIObject("LockIcon", faceObj.transform);
        RectTransform lockRt = lockObj.GetComponent<RectTransform>();
        lockRt.anchorMin = new Vector2(0.5f, 0.22f);
        lockRt.anchorMax = new Vector2(0.5f, 0.22f);
        lockRt.sizeDelta = new Vector2(36f, 36f);
        lockRt.anchoredPosition = Vector2.zero;
        Image lockImg = lockObj.AddComponent<Image>();
        lockImg.sprite = visualAssets.iconLockSprite != null ? visualAssets.iconLockSprite : fallbackCircleSprite;
        lockImg.preserveAspect = true;
        lockImg.color = SlateMuted;
        lockImg.raycastTarget = false;
        nodeLockIcons[idx] = lockImg;

        // Alt ön kenarda 3 büyük 3B yıldız ikonu
        Image[] stars = new Image[3];
        for (int s = 0; s < 3; s++)
        {
            GameObject sObj = CreateUIObject($"Star_{s}", root.transform);
            RectTransform sRt = sObj.GetComponent<RectTransform>();
            sRt.anchorMin = new Vector2(0.5f, 0.5f);
            sRt.anchorMax = new Vector2(0.5f, 0.5f);
            float size = s == 1 ? 38f : 31f;
            sRt.sizeDelta = new Vector2(size, size);
            sRt.anchoredPosition = new Vector2((s - 1) * 38f, -44f + (s == 1 ? -4f : 2f));
            Image sImg = sObj.AddComponent<Image>();
            sImg.sprite = visualAssets.iconStarEmptySprite != null ? visualAssets.iconStarEmptySprite : fallbackCircleSprite;
            sImg.preserveAspect = true;
            sImg.raycastTarget = false;
            stars[s] = sImg;
        }
        nodeStarPipLists[idx] = stars;

        // Önemli mekanik başlangıç rozeti (kaidenin hemen altında)
        string badgeText = GetMilestoneTag(level, cfg);
        if (!string.IsNullOrEmpty(badgeText))
        {
            GameObject tagObj = CreateUIObject("MechanicBadge", root.transform);
            RectTransform tagRt = tagObj.GetComponent<RectTransform>();
            tagRt.anchorMin = new Vector2(0.5f, 0.5f);
            tagRt.anchorMax = new Vector2(0.5f, 0.5f);
            tagRt.pivot = new Vector2(0.5f, 0.5f);
            tagRt.sizeDelta = new Vector2(166f, 38f);
            tagRt.anchoredPosition = new Vector2(0f, -88f);
            Image tagImg = tagObj.AddComponent<Image>();
            tagImg.sprite = fallbackRoundedSprite;
            tagImg.type = Image.Type.Sliced;
            tagImg.color = cfg.isMilestone ? ActiveGoldDeep : deepAccent;
            tagImg.raycastTarget = false;

            TextMeshProUGUI tagLabel = CreateLabel(tagObj.transform, "Text", badgeText, font, 22f, Color.white, TextAlignmentOptions.Center);
            StretchFull(tagLabel.rectTransform);
        }
    }

    private void BuildActiveBeacon(Transform parent)
    {
        GameObject beaconObj = CreateUIObject("ActiveBeacon", parent);
        activeBeaconRect = beaconObj.GetComponent<RectTransform>();
        activeBeaconRect.anchorMin = new Vector2(0.5f, 0f);
        activeBeaconRect.anchorMax = new Vector2(0.5f, 0f);
        activeBeaconRect.pivot = new Vector2(0.5f, 0.5f);
        activeBeaconRect.sizeDelta = new Vector2(44f, 44f);
        activeBeaconRect.localRotation = Quaternion.Euler(0f, 0f, 45f);

        Image rimImg = beaconObj.AddComponent<Image>();
        rimImg.sprite = fallbackRoundedSprite;
        rimImg.color = Color.white;
        rimImg.raycastTarget = false;

        GameObject inner = CreateUIObject("Inner", beaconObj.transform);
        RectTransform iRt = inner.GetComponent<RectTransform>();
        iRt.anchorMin = Vector2.zero;
        iRt.anchorMax = Vector2.one;
        iRt.offsetMin = new Vector2(5f, 5f);
        iRt.offsetMax = new Vector2(-5f, -5f);
        Image iImg = inner.AddComponent<Image>();
        iImg.sprite = fallbackRoundedSprite;
        iImg.color = ActiveGold;
        iImg.raycastTarget = false;
    }

    private void BuildTopBar(Transform parent, TMP_FontAsset font)
    {
        GameObject topBar = CreateUIObject("TopBar", parent);
        RectTransform rt = topBar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(0f, 152f);
        rt.anchoredPosition = new Vector2(0f, -6f);

        // Sol: toplam yıldız rozeti (harita üzerinde yüzen büyük pofuduk kapsül)
        GameObject starsPill = CreatePill(topBar.transform, "StarsPill", new Vector2(0.03f, 0.11f), new Vector2(0.37f, 0.89f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
        topStarsLabel = CreateLabel(starsPill.transform, "Text", "0 / 300", font, 38f, SlateDark, TextAlignmentOptions.Center);
        topStarsLabel.rectTransform.offsetMin = new Vector2(70f, 12f);
        topStarsLabel.rectTransform.offsetMax = new Vector2(-14f, -2f);

        GameObject starIconObj = CreateUIObject("StarIcon", starsPill.transform);
        RectTransform siRt = starIconObj.GetComponent<RectTransform>();
        siRt.anchorMin = new Vector2(0f, 0.5f);
        siRt.anchorMax = new Vector2(0f, 0.5f);
        siRt.sizeDelta = new Vector2(54f, 54f);
        siRt.anchoredPosition = new Vector2(40f, 4f);
        Image siImg = starIconObj.AddComponent<Image>();
        siImg.sprite = visualAssets.iconStarFilledSprite != null ? visualAssets.iconStarFilledSprite : fallbackCircleSprite;
        siImg.preserveAspect = true;
        siImg.color = visualAssets.iconStarFilledSprite != null ? Color.white : ActiveGold;
        siImg.raycastTarget = false;

        // Sağ: aktif bölge göstergesi (ergonomik büyük pofuduk kapsül)
        GameObject biomePill = CreatePill(topBar.transform, "BiomePill", new Vector2(0.39f, 0.11f), new Vector2(0.97f, 0.89f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, Color.white);
        GameObject dotObj = CreateUIObject("Dot", biomePill.transform);
        RectTransform dotRt = dotObj.GetComponent<RectTransform>();
        dotRt.anchorMin = new Vector2(0f, 0.5f);
        dotRt.anchorMax = new Vector2(0f, 0.5f);
        dotRt.sizeDelta = new Vector2(30f, 30f);
        dotRt.anchoredPosition = new Vector2(38f, 4f);
        topBiomeDotImage = dotObj.AddComponent<Image>();
        topBiomeDotImage.sprite = fallbackCircleSprite;
        topBiomeDotImage.color = ActiveEmerald;
        topBiomeDotImage.raycastTarget = false;

        topBiomeLabel = CreateLabel(biomePill.transform, "Label", "1. İlk Köprü", font, 38f, SlateDark, TextAlignmentOptions.Center);
        topBiomeLabel.rectTransform.offsetMin = new Vector2(62f, 12f);
        topBiomeLabel.rectTransform.offsetMax = new Vector2(-18f, -2f);
    }

    private void BuildBottomBar(Transform parent, TMP_FontAsset font)
    {
        GameObject bottomBar = CreateUIObject("BottomBar", parent);
        RectTransform rt = bottomBar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(0f, 196f);
        rt.anchoredPosition = new Vector2(0f, 10f);

        // Tek elle ergonomik yüzen alt başparmak çubuğu: solda MENÜ, ortada baskın OYNA, sağda ODAK
        Button backBtn = CreateStyledButton(
            bottomBar.transform,
            "MenuButton",
            "MENÜ",
            new Vector2(0.03f, 0.13f),
            new Vector2(0.25f, 0.87f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero,
            puffyBlueSprite != null ? puffyBlueSprite : visualAssets.btnBlueSprite,
            new Color(0.22f, 0.55f, 0.94f, 1f),
            font,
            35f,
            out _,
            1.65f);
        backBtn.onClick.AddListener(OnBackToMenuClicked);

        bottomPlayButton = CreateStyledButton(
            bottomBar.transform,
            "PlayUnlockedButton",
            "OYNA · 1",
            new Vector2(0.27f, 0.10f),
            new Vector2(0.73f, 0.90f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero,
            puffyEmeraldSprite != null ? puffyEmeraldSprite : visualAssets.btnEmeraldSprite,
            ActiveEmerald,
            font,
            46f,
            out bottomPlayLabel,
            1.50f);
        bottomPlayButton.onClick.AddListener(OnPlayCurrentUnlockedClicked);

        focusButton = CreateStyledButton(
            bottomBar.transform,
            "FocusButton",
            "ODAK",
            new Vector2(0.75f, 0.13f),
            new Vector2(0.97f, 0.87f),
            new Vector2(0.5f, 0.5f),
            Vector2.zero,
            Vector2.zero,
            puffyAmberSprite != null ? puffyAmberSprite : visualAssets.btnAmberSprite,
            ActiveGold,
            font,
            35f,
            out _,
            1.65f);
        focusButton.onClick.AddListener(OnFocusClicked);
    }

    private void RefreshNodeStatesAndHud()
    {
        currentUnlockedLevel = LevelProgressionData.GetUnlockedLevel();
        int totalStars = LevelProgressionData.GetTotalStars();

        if (topStarsLabel != null)
        {
            topStarsLabel.text = $"{totalStars} / {LevelProgressionData.TotalLevels * 3}";
        }

        if (bottomPlayLabel != null)
        {
            bottomPlayLabel.text = $"OYNA · {currentUnlockedLevel}";
        }

        // Bölge yıldız toplamları
        for (int b = 0; b < LevelProgressionData.BiomeCount; b++)
        {
            LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(b);
            int biomeStars = 0;
            int maxStars = (biome.endLevel - biome.startLevel + 1) * 3;
            for (int lvl = biome.startLevel; lvl <= biome.endLevel; lvl++)
            {
                biomeStars += LevelProgressionData.GetStars(lvl);
            }
            if (b < biomeStarLabels.Count && biomeStarLabels[b] != null)
            {
                biomeStarLabels[b].text = $"{biomeStars} / {maxStars}";
            }
        }

        // Köprü renk durumları (açık / kilitli yol ayrımı)
        if (planetaryTerrain != null)
        {
            planetaryTerrain.SetUnlockedLevel(currentUnlockedLevel);
        }

        for (int i = 0; i < bridgeDeckImages.Count; i++)
        {
            if (bridgeDeckImages[i] == null || bridgeSideImages[i] == null || bridgeStripeImages[i] == null)
            {
                continue;
            }

            int fromLevel = i + 1;
            bool isUnlockedEdge = fromLevel < currentUnlockedLevel;
            LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(fromLevel);
            LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(cfg.biomeIndex);

            if (isUnlockedEdge)
            {
                bridgeDeckImages[i].color = Color.Lerp(Color.white, biome.pathStripe, 0.25f);
                bridgeSideImages[i].color = Color.Lerp(biome.pathStripe, SlateDark, 0.30f);
                bridgeStripeImages[i].color = biome.pathStripe;
            }
            else
            {
                bridgeDeckImages[i].color = BridgeLockedDeck;
                bridgeSideImages[i].color = BridgeLockedSide;
                bridgeStripeImages[i].color = new Color(0.75f, 0.81f, 0.88f, 0.70f);
            }
        }

        // 100 yuvarlak taş platform / kaide durumları
        bool useStonePad = HasStonePadSprites();
        for (int i = 0; i < LevelProgressionData.TotalLevels; i++)
        {
            int level = i + 1;
            int stars = LevelProgressionData.GetStars(level);
            bool isLocked = level > currentUnlockedLevel;
            bool isActive = level == currentUnlockedLevel;
            bool isCompleted = stars > 0 && !isActive;

            LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(level);
            LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(cfg.biomeIndex);
            Color deepAccent = Color.Lerp(biome.pathStripe, SlateDark, 0.28f);

            Image sideImg = nodeSideImages[i];
            Image rimImg = nodeRimImages[i];
            Image faceImg = nodeFaceImages[i];
            TextMeshProUGUI numTxt = nodeNumberTexts[i];
            Image lockIcon = nodeLockIcons[i];
            Image[] starPips = nodeStarPipLists[i];

            if (isLocked)
            {
                if (useStonePad)
                {
                    faceImg.sprite = stonePadLockedSprite;
                    faceImg.color = Color.white;
                }
                else
                {
                    sideImg.color = LockedSide;
                    rimImg.color = new Color(0.80f, 0.85f, 0.91f, 1f);
                    faceImg.color = LockedFace;
                }
                numTxt.color = new Color(0.27f, 0.34f, 0.43f, 0.92f);
                lockIcon.gameObject.SetActive(true);
                for (int s = 0; s < 3; s++) starPips[s].gameObject.SetActive(false);
            }
            else if (isActive)
            {
                if (useStonePad)
                {
                    faceImg.sprite = stonePadActiveSprite;
                    faceImg.color = Color.white;
                }
                else
                {
                    sideImg.color = ActiveEmeraldDeep;
                    rimImg.color = ActiveGold;
                    faceImg.color = ActiveEmerald;
                }
                numTxt.color = Color.white;
                BlockBlastButtonLabelStyle.ApplyCrispShadow(numTxt);
                lockIcon.gameObject.SetActive(false);
                for (int s = 0; s < 3; s++)
                {
                    starPips[s].gameObject.SetActive(stars > 0);
                    bool earned = s < stars;
                    starPips[s].sprite = earned && visualAssets.iconStarFilledSprite != null
                        ? visualAssets.iconStarFilledSprite
                        : (visualAssets.iconStarEmptySprite != null ? visualAssets.iconStarEmptySprite : fallbackCircleSprite);
                    starPips[s].color = earned
                        ? (visualAssets.iconStarFilledSprite != null ? Color.white : ActiveGold)
                        : new Color(1f, 1f, 1f, 0.50f);
                }

                // Aktif halo ve elmas işaretçiyi konumlandır
                Vector2 p = nodePositions[i];
                if (activeHaloRect != null)
                {
                    activeHaloRect.anchoredPosition = p + new Vector2(0f, -2f);
                }
                if (activeBeaconRect != null)
                {
                    activeBeaconBasePos = p + new Vector2(0f, 98f);
                    activeBeaconRect.anchoredPosition = activeBeaconBasePos;
                }
            }
            else if (isCompleted)
            {
                if (useStonePad)
                {
                    faceImg.sprite = stonePadCompletedSprite;
                    faceImg.color = Color.white;
                }
                else
                {
                    sideImg.color = cfg.isMilestone ? ActiveGoldDeep : deepAccent;
                    rimImg.color = cfg.isMilestone ? ActiveGold : Color.Lerp(biome.pathStripe, Color.white, 0.35f);
                    faceImg.color = Color.Lerp(Color.white, biome.pathStripe, 0.08f);
                }
                numTxt.color = useStonePad ? SlateDark : deepAccent;
                lockIcon.gameObject.SetActive(false);
                for (int s = 0; s < 3; s++)
                {
                    starPips[s].gameObject.SetActive(true);
                    bool earned = s < stars;
                    starPips[s].sprite = earned && visualAssets.iconStarFilledSprite != null
                        ? visualAssets.iconStarFilledSprite
                        : (visualAssets.iconStarEmptySprite != null ? visualAssets.iconStarEmptySprite : fallbackCircleSprite);
                    starPips[s].color = earned
                        ? (visualAssets.iconStarFilledSprite != null ? Color.white : ActiveGold)
                        : new Color(0.74f, 0.80f, 0.88f, 0.72f);
                }
            }
            else
            {
                if (useStonePad)
                {
                    faceImg.sprite = stonePadUnlockedSprite;
                    faceImg.color = Color.white;
                }
                else
                {
                    sideImg.color = deepAccent;
                    rimImg.color = biome.pathStripe;
                    faceImg.color = Color.white;
                }
                numTxt.color = SlateDark;
                lockIcon.gameObject.SetActive(false);
                for (int s = 0; s < 3; s++) starPips[s].gameObject.SetActive(false);
            }
        }
    }

    private void OnTileClicked(int level)
    {
        if (level > currentUnlockedLevel)
        {
            AudioFeedbackManager.Instance?.PlayTap();
            if (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled)
            {
                HapticsManager.PlayWarning();
            }
            return;
        }

        AudioFeedbackManager.Instance?.PlayTap();
        if (AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled)
        {
            HapticsManager.PlayLight();
        }
        if (OnLevelStartRequested != null)
        {
            OnLevelStartRequested.Invoke(level);
        }
        else
        {
            gameManager?.StartLevel(level);
        }
    }

    private void OnPlayCurrentUnlockedClicked()
    {
        if (OnLevelStartRequested != null)
        {
            AudioFeedbackManager.Instance?.PlayTap();
            OnLevelStartRequested.Invoke(currentUnlockedLevel);
        }
        else
        {
            gameManager?.StartLevel(currentUnlockedLevel);
        }
    }

    private void OnFocusClicked()
    {
        AudioFeedbackManager.Instance?.PlayTap();
        targetScrollNormY = ComputeNormalizedScrollForLevel(currentUnlockedLevel);
        isAutoScrolling = true;
    }

    private void OnBackToMenuClicked()
    {
        gameManager?.ReturnToMainMenu();
    }

    private void ScrollToLevelImmediate(int level)
    {
        if (scrollRect == null)
        {
            return;
        }

        isAutoScrolling = false;
        scrollRect.StopMovement();
        scrollRect.verticalNormalizedPosition = ComputeNormalizedScrollForLevel(level);
    }

    private float ComputeNormalizedScrollForLevel(int level)
    {
        if (viewportRect == null || nodePositions.Count == 0)
        {
            return 0f;
        }

        float viewH = viewportRect.rect.height;
        float scrollable = contentTotalHeight - viewH;
        if (scrollable <= 1f)
        {
            return 0f;
        }

        int idx = Mathf.Clamp(level - 1, 0, nodePositions.Count - 1);
        float centerFromBottom = nodePositions[idx].y;
        float desiredBottom = Mathf.Clamp(centerFromBottom - viewH * 0.42f, 0f, scrollable);
        // Alttan yukarı içerik: 0 = en alt (Seviye 1), 1 = en üst (Seviye 100)
        return desiredBottom / scrollable;
    }

    private void UpdateVisibleBiomeAndParallax(bool force)
    {
        if (scrollRect == null || viewportRect == null || biomeGateYFromBottom.Count == 0)
        {
            return;
        }

        float viewW = viewportRect.rect.width;
        float viewH = viewportRect.rect.height;
        float scrollable = Mathf.Max(0f, contentTotalHeight - viewH);
        float normY = Mathf.Clamp01(scrollRect.verticalNormalizedPosition);
        float currentBottom = normY * scrollable;

        // Harita ölçeğini her zaman tam 1.00 tut (sıçrama ve sağ/sol arka plan boşluğu asla oluşmaz)
        if (contentRect != null && !Mathf.Approximately(contentRect.localScale.x, 1f))
        {
            contentRect.localScale = Vector3.one;
        }

        // Geniş ekranlarda harita panelleri ve alt bulut örtüsü tam genişlik kaplasın (sıfır GC)
        if (planetaryTerrain != null && planetaryTerrain.IsInitialized)
        {
            planetaryTerrain.SyncPanelWidthToViewport(viewW);
        }

        if (bottomCloudBankRect != null && viewW > 10f)
        {
            float targetCloudW = Mathf.Max(1200f, viewW + 24f);
            if (Mathf.Abs(targetCloudW - lastSyncedBottomCloudWidth) > 0.5f)
            {
                lastSyncedBottomCloudWidth = targetCloudW;
                bottomCloudBankRect.sizeDelta = new Vector2(targetCloudW, 275f);
            }
        }

        // Paralaks katmanını 0.32x hızında kaydır (sıfır tahsisat, kesintisiz döngü)
        if (parallaxContent != null)
        {
            float parallaxOffset = (currentBottom * ParallaxFactor) % ParallaxTileHeight;
            parallaxContent.anchoredPosition = new Vector2(0f, -parallaxOffset);
        }

        float probeY = currentBottom + viewH * 0.45f;
        int foundBiome = 0;
        for (int i = 0; i < biomeGateYFromBottom.Count; i++)
        {
            if (probeY >= biomeGateYFromBottom[i])
            {
                foundBiome = i;
            }
        }

        // Kesintisiz dikey paralaks derinliği (biyom geçişlerinde asla sıçrama yapmaz)
        if (backdropRectA != null && backdropRectB != null)
        {
            float shiftY = Mathf.Sin(currentBottom * 0.00042f) * viewH * BackdropParallaxShiftRatio;
            Vector2 shiftPos = new Vector2(0f, shiftY);
            backdropRectA.anchoredPosition = shiftPos;
            backdropRectB.anchoredPosition = shiftPos;
        }

        // Biyom sınırlarında geniş (1280px) kademeli erime hedefini hesapla (0..6 sürekli değer)
        float continuousBiome = 0f;
        for (int b = 1; b < biomeGateYFromBottom.Count; b++)
        {
            float gateY = biomeGateYFromBottom[b];
            continuousBiome += Mathf.InverseLerp(gateY - BackdropBlendHalfSpanY, gateY + BackdropBlendHalfSpanY, probeY);
        }
        targetBiomeBlendFloat = continuousBiome;

        if (force || !hasInitializedBiomeBlend)
        {
            smoothedBiomeBlendFloat = targetBiomeBlendFloat;
            hasInitializedBiomeBlend = true;
            ApplyContinuousBackdropBlend(true);
        }

        // 2.5D Katman 1 (%45 orta plan silüetleri) ve Katman 3 (%125 ön plan atmosferi)
        if (atmosphereLayer != null)
        {
            atmosphereLayer.UpdateParallaxAndBiome(
                currentBottom,
                viewH,
                smoothedBiomeBlendFloat,
                force ? 0f : Time.unscaledDeltaTime,
                force);
        }

        // 2.5D Gezegen Yüzeyi eğriliği, nehir/buz parıltıları ve görünüm alanı kırpması
        if (planetaryTerrain != null && planetaryTerrain.IsInitialized)
        {
            planetaryTerrain.UpdatePlanetarySurface(
                currentBottom,
                viewH,
                probeY,
                force ? 0f : Time.unscaledDeltaTime,
                force);

            int activeIdx = Mathf.Clamp(currentUnlockedLevel - 1, 0, nodePositions.Count - 1);
            if ((planetaryTerrain.HasFullWorldPanels || activeIdx < 30) && planetaryTerrain.EvaluatePlanetaryTransform(
                    nodePositions[activeIdx],
                    currentBottom,
                    viewH,
                    out Vector2 rolledActivePos,
                    out float _))
            {
                if (activeHaloRect != null)
                {
                    activeHaloRect.anchoredPosition = rolledActivePos + new Vector2(0f, -2f);
                }
                activeBeaconBasePos = rolledActivePos + new Vector2(0f, 98f);
            }
        }

        // Mobil 60 FPS için 3B biyom manzaralarında görünüm alanı kırpması (viewport culling)
        if (viewH > 10f && landmarkBobEntries.Count > 0)
        {
            float cullHalfSpan = viewH * 1.45f;
            for (int i = 0; i < landmarkBobEntries.Count; i++)
            {
                LandmarkBobEntry entry = landmarkBobEntries[i];
                if (entry.rootObject != null)
                {
                    bool shouldBeVisible = Mathf.Abs(entry.baseY - probeY) <= cullHalfSpan;
                    if (entry.rootObject.activeSelf != shouldBeVisible)
                    {
                        entry.rootObject.SetActive(shouldBeVisible);
                    }
                }
            }
        }

        if (!force && foundBiome == lastDisplayedBiomeIndex)
        {
            return;
        }

        lastDisplayedBiomeIndex = foundBiome;
        LevelProgressionData.BiomeTheme biome = LevelProgressionData.GetBiome(foundBiome);
        if (topBiomeLabel != null)
        {
            topBiomeLabel.text = $"{biome.index + 1}. {biome.name}";
        }
        if (topBiomeDotImage != null)
        {
            topBiomeDotImage.color = biome.pathStripe;
        }
    }

    private static string GetChapterSubtitle(int biomeIndex)
    {
        switch (biomeIndex)
        {
            case 0: return "Yeşil çayır ve nehir";
            case 1: return "Karlı dağ geçidi";
            case 2: return "Sütunlu yollar";
            case 3: return "Portal geçişi";
            case 4: return "Kısa süre";
            case 5: return "Zorlu düzen";
            default: return "Son etap";
        }
    }

    private static string GetMilestoneTag(int level, LevelProgressionData.LevelConfig cfg)
    {
        if (level == 5) return "ADIM";
        if (level == 10) return "7×7 +10s";
        if (level == 16) return "BUZUL";
        if (level == 31) return "SÜTUN";
        if (level == 46) return "PORTAL";
        if (level == LevelProgressionData.TotalLevels) return "ZİRVE";
        return string.Empty;
    }

    private TMP_FontAsset GetSharedFont()
    {
        return visualAssets.fontAsset != null ? visualAssets.fontAsset : TMP_Settings.defaultFontAsset;
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static TextMeshProUGUI CreateLabel(
        Transform parent,
        string name,
        string text,
        TMP_FontAsset font,
        float fontSize,
        Color color,
        TextAlignmentOptions alignment)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rt = obj.GetComponent<RectTransform>();
        StretchFull(rt);

        TextMeshProUGUI tmp = obj.AddComponent<TextMeshProUGUI>();
        if (font != null) tmp.font = font;
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.fontStyle = font != null ? FontStyles.Normal : FontStyles.Bold;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = Mathf.Max(13f, fontSize * 0.62f);
        tmp.fontSizeMax = fontSize;
        tmp.raycastTarget = false;
        return tmp;
    }

    private GameObject CreatePill(
        Transform parent,
        string name,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 pos,
        Vector2 size,
        Color color)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        Sprite pill = puffyHudPillSprite != null ? puffyHudPillSprite : (visualAssets.hudPillSprite != null ? visualAssets.hudPillSprite : fallbackRoundedSprite);
        img.sprite = pill;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = puffyHudPillSprite != null ? 1.65f : 1f;
        img.color = color;
        img.raycastTarget = false;
        return obj;
    }

    private Button CreateStyledButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        Vector2 pivot,
        Vector2 pos,
        Vector2 size,
        Sprite bgSprite,
        Color fallbackColor,
        TMP_FontAsset font,
        float fontSize,
        out TextMeshProUGUI labelText,
        float slicedPpuMultiplier = 1f)
    {
        GameObject obj = CreateUIObject(name, parent);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = obj.AddComponent<Image>();
        if (bgSprite != null)
        {
            img.sprite = bgSprite;
            bool isSliced = bgSprite.border.sqrMagnitude > 0f;
            img.type = isSliced ? Image.Type.Sliced : Image.Type.Simple;
            if (isSliced)
            {
                img.pixelsPerUnitMultiplier = slicedPpuMultiplier;
            }
            img.color = Color.white;
        }
        else
        {
            img.sprite = fallbackRoundedSprite;
            img.type = Image.Type.Sliced;
            img.color = fallbackColor;
        }
        img.raycastTarget = true;

        Button btn = obj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.transition = Selectable.Transition.None;
        obj.AddComponent<ButtonPressBounce>();

        labelText = CreateLabel(obj.transform, "Text", label, font, fontSize, Color.white, TextAlignmentOptions.Center);
        labelText.rectTransform.offsetMin = new Vector2(14f, 10f);
        labelText.rectTransform.offsetMax = new Vector2(-14f, -4f);
        BlockBlastButtonLabelStyle.ApplyCrispShadow(labelText);

        return btn;
    }

    private void EnsureFallbackSprites()
    {
        if (fallbackRoundedSprite == null)
        {
            const int size = 64;
            const float radius = 20f;
            fallbackRoundedTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius));
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius));
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(radius - d + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            fallbackRoundedTex.SetPixels(pixels);
            fallbackRoundedTex.Apply();
            fallbackRoundedSprite = Sprite.Create(
                fallbackRoundedTex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
        }

        if (fallbackCircleSprite == null)
        {
            const int size = 48;
            fallbackCircleTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - half;
                    float dy = y + 0.5f - half;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01(half - d);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            fallbackCircleTex.SetPixels(pixels);
            fallbackCircleTex.Apply();
            fallbackCircleSprite = Sprite.Create(fallbackCircleTex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
