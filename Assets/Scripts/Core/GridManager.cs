using UnityEngine;

/// <summary>
/// Grid üzerindeki her bir hücrenin sahip olabileceği türler.
/// </summary>
public enum CellType
{
    Empty,
    Block,
    TargetNode,
    BridgeNode,
    DataNode,
    HazardNode,
    TimeBonusNode,
    LockedDataNode,
    PillarNode,
    PortalNode
}

/// <summary>
/// 2D oyun alanını (grid) oluşturan, hücre verilerini tutan ve
/// dünya-grid koordinat dönüşümlerini yöneten temel yönetici sınıfı.
/// </summary>
public class GridManager : MonoBehaviour
{
    [Header("Grid Boyut Ayarları")]
    [Min(1)]
    [SerializeField] private int width = 5;

    [Min(1)]
    [SerializeField] private int height = 5;

    [Min(0.1f)]
    [SerializeField] private float cellSize = 1f;

    [Min(0f)]
    [SerializeField] private float cellSpacing = 0.1f;

    [Header("Prefab Ayarları")]
    [SerializeField] private GameObject cellPrefab;

    [Header("Hücre Renkleri (Canlı & Modern Tema)")]
    [SerializeField] private Color emptyColor = new Color(0.89f, 0.92f, 0.97f, 1f);
    [SerializeField] private Color blockColor = new Color(0.24f, 0.65f, 0.98f, 1f);
    [SerializeField] private Color targetColor = new Color(0.16f, 0.84f, 0.62f, 1f);
    [SerializeField] private Color bridgeColor = new Color(0.961f, 0.651f, 0.137f, 1f); // #F5A623
    [SerializeField] private Color dataColor = new Color(0.98f, 0.36f, 0.52f, 1f);
    [SerializeField] private Color hazardColor = new Color(0.463f, 0.200f, 0.600f, 1f); // #763399
    [SerializeField] private Color timeBonusColor = new Color(0.14f, 0.78f, 1.0f, 1f);
    [SerializeField] private Color lockedDataColor = new Color(0.55f, 0.88f, 0.98f, 1f);
    [SerializeField] private Color pillarColor = new Color(0.58f, 0.56f, 0.54f, 1f);
    [SerializeField] private Color portalColor = new Color(0.16f, 0.42f, 0.94f, 1f);

    [Header("Özel 2.5D Sprite'lar (Blender Tema - Opsiyonel)")]
    [SerializeField] private bool showBoardTray = false;
    [SerializeField] private Sprite boardFrameSprite;
    [SerializeField] private Sprite emptyCellSprite;
    [SerializeField] private Sprite targetNodeSprite;
    [SerializeField] private Sprite bridgeNodeSprite;
    [SerializeField] private Sprite dataNodeSprite;
    [SerializeField] private Sprite hazardNodeSprite;
    [SerializeField] private Sprite timeBonusNodeSprite;
    [SerializeField] private Sprite lockedDataNodeSprite;
    [SerializeField] private Sprite pillarNodeSprite;
    [SerializeField] private Sprite portalNodeSprite;

    // Hücrelerin mantıksal türlerini tutan 2D veri dizisi
    private CellType[,] gridData;

    // Görsel renk güncellemeleri için önbelleğe alınan SpriteRenderer referansları
    private SpriteRenderer[,] cellRenderers;

    // Yeniden başlatma ve tıklama bileşeni bağlantısı için oluşturulan hücre nesneleri
    private GameObject[,] cellObjects;

    // Özel sprite atanmadığında kullanılacak varsayılan hücre sprite'ı
    private Sprite defaultCellSprite;

    // Tahtanın arkasındaki 9-slice alt tabla bileşeni
    private SpriteRenderer boardTrayRenderer;

    // Aktif bölgeye (biyoma) göre boş hücre yüzey tonu
    private Color emptyCellBiomeTint = Color.white;

    // Aktif bölgeye (biyoma) göre geçici sprite geçersiz kılma (override) referansları
    private Sprite overrideEmptySprite;
    private Sprite overrideTargetSprite;
    private Sprite overrideBridgeSprite;
    private Sprite overrideDataSprite;
    private Sprite overridePortalSprite;

    private const string BoardTrayObjectName = "BoardTray";

    public int Width => width;
    public int Height => height;
    public float CellSize => cellSize;
    public float CellSpacing => cellSpacing;
    public Sprite DataNodeSprite => dataNodeSprite;

    private void Awake()
    {
        InitializeGrid();
    }

    /// <summary>
    /// Grid boyutunu değiştirir; yalnızca boyut gerçekten değiştiyse hücreleri yeniden oluşturur.
    /// </summary>
    public bool ResizeGrid(int newWidth, int newHeight)
    {
        int clampedW = Mathf.Max(1, newWidth);
        int clampedH = Mathf.Max(1, newHeight);
        if (width == clampedW && height == clampedH && cellObjects != null && cellObjects.GetLength(0) == clampedW && cellObjects.GetLength(1) == clampedH)
        {
            return false;
        }

        width = clampedW;
        height = clampedH;
        InitializeGrid();
        UpdateBoardTray();
        return true;
    }

    /// <summary>
    /// Tahtanın arkasındaki 9-slice alt tablayı (BoardTray) boyutlara göre oluşturur veya günceller.
    /// showBoardTray kapalıysa veya boardFrameSprite atanmamışsa tablayı güvenli şekilde gizler.
    /// </summary>
    public void UpdateBoardTray()
    {
        if (boardTrayRenderer == null)
        {
            Transform existingTray = transform.Find(BoardTrayObjectName);
            if (existingTray != null)
            {
                existingTray.TryGetComponent(out boardTrayRenderer);
            }
        }

        if (!showBoardTray || boardFrameSprite == null)
        {
            if (boardTrayRenderer != null)
            {
                boardTrayRenderer.gameObject.SetActive(false);
            }
            return;
        }

        if (boardTrayRenderer == null)
        {
            GameObject trayObj = new GameObject(BoardTrayObjectName);
            trayObj.transform.SetParent(transform, false);
            boardTrayRenderer = trayObj.AddComponent<SpriteRenderer>();
        }

        // Hücre boyutuna orantılı dış çerçeve boşluğu (ResizeGrid sırasında da tutarlı ölçeklenir)
        float padding = cellSize * 0.24f;
        float boardW = width * cellSize + Mathf.Max(0, width - 1) * cellSpacing + padding * 2f;
        float boardH = height * cellSize + Mathf.Max(0, height - 1) * cellSpacing + padding * 2f;

        Transform trayTransform = boardTrayRenderer.transform;
        trayTransform.localPosition = Vector3.zero;
        trayTransform.localRotation = Quaternion.identity;
        trayTransform.localScale = Vector3.one;

        boardTrayRenderer.sprite = boardFrameSprite;
        boardTrayRenderer.drawMode = SpriteDrawMode.Sliced;
        boardTrayRenderer.size = new Vector2(boardW, boardH);
        boardTrayRenderer.sortingOrder = -2;
        boardTrayRenderer.color = Color.white;
        boardTrayRenderer.gameObject.SetActive(true);
    }

    /// <summary>
    /// Grid verilerini sıfırlar ve hücreleri ekranın ortasında düzenli şekilde oluşturur.
    /// </summary>
    public void InitializeGrid()
    {
        ClearExistingGrid();

        gridData = new CellType[width, height];
        cellRenderers = new SpriteRenderer[width, height];
        cellObjects = new GameObject[width, height];

        if (cellPrefab == null)
        {
            Debug.LogError("[GridManager] cellPrefab atanmamış! Lütfen Inspector üzerinden hücre prefabını atayın.");
            UpdateBoardTray();
            return;
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                gridData[x, y] = CellType.Empty;

                Vector3 worldPos = GridToWorldPosition(x, y);
                GameObject cellObj = Instantiate(cellPrefab, worldPos, Quaternion.identity, transform);
                cellObj.name = $"Cell_{x}_{y}";
                cellObj.transform.localScale = new Vector3(cellSize, cellSize, 1f);

                cellObjects[x, y] = cellObj;

                // Performans için SpriteRenderer referansını oluşturma anında önbelleğe al
                if (!cellObj.TryGetComponent(out SpriteRenderer spriteRenderer))
                {
                    spriteRenderer = cellObj.GetComponentInChildren<SpriteRenderer>();
                }

                cellRenderers[x, y] = spriteRenderer;
                if (defaultCellSprite == null && spriteRenderer != null)
                {
                    defaultCellSprite = spriteRenderer.sprite;
                }
                UpdateCellVisual(x, y);
            }
        }

        UpdateBoardTray();
    }

    /// <summary>
    /// Verilen dünya koordinatını en yakın grid hücresi koordinatına (x, y) çevirir.
    /// </summary>
    public Vector2Int WorldToGridPosition(Vector3 worldPosition)
    {
        float step = GetCellStep();
        if (step <= 0f)
        {
            return new Vector2Int(-1, -1);
        }

        Vector3 localPos = worldPosition - (transform.position + GetGridOriginOffset());
        int x = Mathf.RoundToInt(localPos.x / step);
        int y = Mathf.RoundToInt(localPos.y / step);

        return new Vector2Int(x, y);
    }

    /// <summary>
    /// Verilen grid koordinatının (x, y) dünya uzayındaki merkez pozisyonunu döndürür.
    /// </summary>
    public Vector3 GridToWorldPosition(int x, int y)
    {
        float step = GetCellStep();
        Vector3 originOffset = GetGridOriginOffset();

        return transform.position + originOffset + new Vector3(x * step, y * step, 0f);
    }

    /// <summary>
    /// Verilen Vector2Int grid koordinatının dünya uzayındaki merkez pozisyonunu döndürür.
    /// </summary>
    public Vector3 GridToWorldPosition(Vector2Int gridPosition)
    {
        return GridToWorldPosition(gridPosition.x, gridPosition.y);
    }

    /// <summary>
    /// Koordinatın grid sınırları içinde olup olmadığını kontrol eder.
    /// </summary>
    public bool IsValidPosition(int x, int y)
    {
        return x >= 0 && x < width && y >= 0 && y < height;
    }

    /// <summary>
    /// Vector2Int koordinatının grid sınırları içinde olup olmadığını kontrol eder.
    /// </summary>
    public bool IsValidPosition(Vector2Int gridPosition)
    {
        return IsValidPosition(gridPosition.x, gridPosition.y);
    }

    /// <summary>
    /// Belirtilen hücrenin mevcut türünü döndürür. Sınır dışıysa Empty döner.
    /// </summary>
    public CellType GetCellType(int x, int y)
    {
        if (gridData == null || !IsValidPosition(x, y))
        {
            return CellType.Empty;
        }

        return gridData[x, y];
    }

    /// <summary>
    /// Belirtilen Vector2Int hücresinin mevcut türünü döndürür.
    /// </summary>
    public CellType GetCellType(Vector2Int gridPosition)
    {
        return GetCellType(gridPosition.x, gridPosition.y);
    }

    /// <summary>
    /// Belirtilen hücrenin türünü günceller ve görsel rengini buna göre boyar.
    /// </summary>
    public void SetCellType(int x, int y, CellType cellType)
    {
        if (gridData == null || !IsValidPosition(x, y))
        {
            return;
        }

        gridData[x, y] = cellType;
        UpdateCellVisual(x, y);
    }

    /// <summary>
    /// Belirtilen Vector2Int hücresinin türünü günceller ve görsel rengini boyar.
    /// </summary>
    public void SetCellType(Vector2Int gridPosition, CellType cellType)
    {
        SetCellType(gridPosition.x, gridPosition.y, cellType);
    }

    /// <summary>
    /// Çok renkli bloklar veya vurgu efektleri için hücreye özel renk ataması yapılmasını sağlar.
    /// </summary>
    public void SetCellColor(int x, int y, Color color)
    {
        if (cellRenderers == null || !IsValidPosition(x, y))
        {
            return;
        }

        SpriteRenderer renderer = cellRenderers[x, y];
        if (renderer != null)
        {
            renderer.color = color;
        }
    }

    /// <summary>
    /// Çok renkli bloklar veya vurgu efektleri için Vector2Int hücresine özel renk ataması yapılmasını sağlar.
    /// </summary>
    public void SetCellColor(Vector2Int gridPosition, Color color)
    {
        SetCellColor(gridPosition.x, gridPosition.y, color);
    }

    /// <summary>
    /// Hücrenin rengini mevcut CellType değerinin varsayılan rengine döndürür.
    /// </summary>
    public void ResetCellColor(Vector2Int gridPosition)
    {
        UpdateCellVisual(gridPosition.x, gridPosition.y);
    }

    /// <summary>
    /// Belirtilen koordinattaki hücre GameObject referansını döndürür.
    /// </summary>
    public GameObject GetCellObject(int x, int y)
    {
        if (cellObjects == null || !IsValidPosition(x, y))
        {
            return null;
        }

        return cellObjects[x, y];
    }

    /// <summary>
    /// Belirtilen Vector2Int koordinatındaki hücre GameObject referansını döndürür.
    /// </summary>
    public GameObject GetCellObject(Vector2Int gridPosition)
    {
        return GetCellObject(gridPosition.x, gridPosition.y);
    }

    /// <summary>
    /// Belirtilen koordinattaki önbelleğe alınmış SpriteRenderer bileşenini döndürür.
    /// </summary>
    public SpriteRenderer GetCellRenderer(int x, int y)
    {
        if (cellRenderers == null || !IsValidPosition(x, y))
        {
            return null;
        }

        return cellRenderers[x, y];
    }

    /// <summary>
    /// Aktif bölge temasına göre boş hücre ve temel düğüm sprite'larını çalışma zamanında geçersiz kılar.
    /// null gönderilen alanlar Inspector üzerindeki varsayılan sprite'a döner.
    /// </summary>
    public void ApplyBiomeSpriteOverrides(Sprite emptyOverride, Sprite targetOverride, Sprite bridgeOverride, Sprite dataOverride)
    {
        overrideEmptySprite = emptyOverride;
        overrideTargetSprite = targetOverride;
        overrideBridgeSprite = bridgeOverride;
        overrideDataSprite = dataOverride;

        if (gridData == null || cellRenderers == null)
        {
            return;
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (IsValidPosition(x, y))
                {
                    UpdateCellVisual(x, y);
                }
            }
        }
    }

    /// <summary>
    /// Biyom sprite geçersiz kılmalarını temizleyip Inspector'daki varsayılan sprite'lara döner.
    /// </summary>
    public void ClearBiomeSpriteOverrides()
    {
        ApplyBiomeSpriteOverrides(null, null, null, null);
    }

    /// <summary>
    /// Belirtilen hücre türü için özel (Blender) sprite atanmışsa onu döndürür; yoksa null döner.
    /// Biyom override sprite'ı atanmışsa varsayılan Inspector sprite'ına göre önceliklidir.
    /// </summary>
    public Sprite GetCustomSpriteForCellType(CellType cellType)
    {
        // Kuşanılmış kozmetik tema (classic dışı) varsa gerçek 3D Blender kostüm sprite'ını öncelikle kullan
        if (CosmeticSkinSystem.GetActiveSkinId() != "classic"
            && CosmeticSkinSystem.TryGetActiveSkinSprites(out SkinSpriteSet skinSprites))
        {
            switch (cellType)
            {
                case CellType.DataNode:
                    if (skinSprites.dataNode != null) return skinSprites.dataNode;
                    break;
                case CellType.LockedDataNode:
                    if (skinSprites.dataLockedNode != null) return skinSprites.dataLockedNode;
                    break;
                case CellType.BridgeNode:
                    if (skinSprites.bridgeNode != null) return skinSprites.bridgeNode;
                    break;
                case CellType.TargetNode:
                    if (skinSprites.targetNode != null) return skinSprites.targetNode;
                    break;
                case CellType.PortalNode:
                    if (skinSprites.portalNode != null) return skinSprites.portalNode;
                    break;
            }
        }

        return cellType switch
        {
            CellType.Empty => overrideEmptySprite != null ? overrideEmptySprite : emptyCellSprite,
            CellType.TargetNode => overrideTargetSprite != null ? overrideTargetSprite : targetNodeSprite,
            CellType.BridgeNode => overrideBridgeSprite != null ? overrideBridgeSprite : bridgeNodeSprite,
            CellType.DataNode => overrideDataSprite != null ? overrideDataSprite : dataNodeSprite,
            CellType.HazardNode => hazardNodeSprite,
            CellType.TimeBonusNode => timeBonusNodeSprite,
            CellType.LockedDataNode => lockedDataNodeSprite,
            CellType.PillarNode => pillarNodeSprite,
            CellType.PortalNode => overridePortalSprite != null ? overridePortalSprite : portalNodeSprite,
            _ => null
        };
    }

    /// <summary>
    /// Belirtilen hücre türü için özel (Blender) sprite kullanılıp kullanılmadığını döndürür.
    /// </summary>
    public bool HasCustomSprite(CellType cellType)
    {
        return GetCustomSpriteForCellType(cellType) != null;
    }

    /// <summary>
    /// Hücre türüne karşılık gelen Inspector rengini döndürür.
    /// </summary>
    public Color GetColorForCellType(CellType cellType)
    {
        return cellType switch
        {
            CellType.Empty => emptyColor,
            CellType.Block => blockColor,
            CellType.TargetNode => targetColor,
            CellType.BridgeNode => bridgeColor,
            CellType.DataNode => dataColor,
            CellType.HazardNode => hazardColor,
            CellType.TimeBonusNode => timeBonusColor,
            CellType.LockedDataNode => lockedDataColor,
            CellType.PillarNode => pillarColor,
            CellType.PortalNode => portalColor,
            _ => emptyColor
        };
    }

    /// <summary>
    /// Aktif bölge temasına göre boş grid hücrelerinin seramik tonunu günceller.
    /// </summary>
    public void SetEmptyCellBiomeTint(Color tint)
    {
        emptyCellBiomeTint = tint;
        if (gridData == null || cellRenderers == null)
        {
            return;
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (gridData[x, y] == CellType.Empty)
                {
                    SpriteRenderer renderer = cellRenderers[x, y];
                    if (renderer != null)
                    {
                        renderer.color = emptyCellBiomeTint;
                    }
                }
            }
        }
    }

    private void OnEnable()
    {
        CosmeticSkinSystem.OnSkinChanged += HandleCosmeticSkinChanged;
    }

    private void OnDisable()
    {
        CosmeticSkinSystem.OnSkinChanged -= HandleCosmeticSkinChanged;
    }

    private void HandleCosmeticSkinChanged()
    {
        RefreshAllCellVisuals();
    }

    /// <summary>
    /// Aktif bölge teması için PortalNode sprite geçersiz kılmasını uygular.
    /// </summary>
    public void SetPortalSpriteOverride(Sprite portalOverride)
    {
        overridePortalSprite = portalOverride;
        RefreshAllCellVisuals();
    }

    private void RefreshAllCellVisuals()
    {
        if (gridData == null || cellRenderers == null)
        {
            return;
        }

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                UpdateCellVisual(x, y);
            }
        }
    }

    private static Color GetCosmeticTintForCellType(CellType cellType)
    {
        // Özel 3D kostüm sprite'ı atanmışsa renkleri çamurlaştırmamak için saf beyaz döndür
        if (CosmeticSkinSystem.GetActiveSkinId() != "classic"
            && CosmeticSkinSystem.TryGetActiveSkinSprites(out SkinSpriteSet skinSprites))
        {
            bool hasSkinSprite = cellType switch
            {
                CellType.DataNode => skinSprites.dataNode != null,
                CellType.LockedDataNode => skinSprites.dataLockedNode != null,
                CellType.BridgeNode => skinSprites.bridgeNode != null,
                CellType.TargetNode => skinSprites.targetNode != null,
                CellType.PortalNode => skinSprites.portalNode != null,
                _ => false
            };
            if (hasSkinSprite)
            {
                return Color.white;
            }
        }

        bool isCustomSkin = CosmeticSkinSystem.GetActiveSkinId() != "classic";
        CosmeticSkinInfo skin = CosmeticSkinSystem.GetActiveSkin();
        Color rawTint = cellType switch
        {
            CellType.DataNode => skin.dataTint,
            CellType.LockedDataNode => skin.dataTint,
            CellType.BridgeNode => skin.bridgeTint,
            CellType.TargetNode => skin.targetTint,
            CellType.PortalNode => skin.portalTint,
            CellType.HazardNode => skin.hazardTint,
            CellType.PillarNode => skin.pillarTint,
            CellType.TimeBonusNode => skin.timeBonusTint,
            _ => Color.white
        };

        // Özel sprite taşımayan yardımcı düğümlerde kostüm tonunu hafifçe uygula ki taşlar kararmasın
        return isCustomSkin ? Color.Lerp(Color.white, rawTint, 0.25f) : rawTint;
    }

    private void UpdateCellVisual(int x, int y)
    {
        if (cellRenderers == null || !IsValidPosition(x, y))
        {
            return;
        }

        SpriteRenderer renderer = cellRenderers[x, y];
        if (renderer == null)
        {
            return;
        }

        CellType type = gridData[x, y];
        Sprite customSprite = GetCustomSpriteForCellType(type);
        if (customSprite != null)
        {
            renderer.sprite = customSprite;
            renderer.color = type == CellType.Empty ? emptyCellBiomeTint : GetCosmeticTintForCellType(type);
        }
        else
        {
            if (defaultCellSprite != null)
            {
                renderer.sprite = defaultCellSprite;
            }
            renderer.color = type == CellType.Empty
                ? GetColorForCellType(type) * emptyCellBiomeTint
                : GetColorForCellType(type) * GetCosmeticTintForCellType(type);
        }
    }

    private float GetCellStep()
    {
        return cellSize + cellSpacing;
    }

    /// <summary>
    /// Gridin merkezinin bu GameObject'in pozisyonuna oturması için (0,0) hücresinin kaydırma mesafesini hesaplar.
    /// </summary>
    private Vector3 GetGridOriginOffset()
    {
        float step = GetCellStep();
        float offsetX = -((width - 1) * step) * 0.5f;
        float offsetY = -((height - 1) * step) * 0.5f;

        return new Vector3(offsetX, offsetY, 0f);
    }

    private void ClearExistingGrid()
    {
        if (cellObjects != null)
        {
            int lenX = cellObjects.GetLength(0);
            int lenY = cellObjects.GetLength(1);
            for (int x = 0; x < lenX; x++)
            {
                for (int y = 0; y < lenY; y++)
                {
                    GameObject cellObj = cellObjects[x, y];
                    if (cellObj != null)
                    {
                        cellObj.SetActive(false);
                        cellObj.transform.SetParent(null, false);
                        Destroy(cellObj);
                    }
                }
            }
        }

        cellObjects = null;
        cellRenderers = null;
        gridData = null;

        // Sahneye önceden gömülmüş veya yetim kalmış eski Cell_* nesnelerini anında etkisizleştirip temizle
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child == null)
            {
                continue;
            }

            if (child.name == BoardTrayObjectName
                || (boardTrayRenderer != null && child == boardTrayRenderer.transform))
            {
                continue;
            }

            if (!child.name.StartsWith("Cell_", System.StringComparison.Ordinal)
                && !child.TryGetComponent<GridCellPointerHandler>(out _))
            {
                continue;
            }

            GameObject orphanObj = child.gameObject;
            orphanObj.SetActive(false);
            child.SetParent(null, false);
            Destroy(orphanObj);
        }
    }

    /// <summary>
    /// Editörde GridManager seçiliyken grid yerleşimini sahnede önizlemeye yarar.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.24f, 0.65f, 0.98f, 0.5f);
        Vector3 size = new Vector3(cellSize, cellSize, 0.01f);

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                Gizmos.DrawWireCube(GridToWorldPosition(x, y), size);
            }
        }
    }
}
