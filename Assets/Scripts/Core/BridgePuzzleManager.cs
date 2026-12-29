using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 5x5 grid üzerinde merkezdeki TargetNode, 4 yönlü okları olan hareketli BridgeNode
/// ve uzak karelerdeki DataNode taşlarını yöneten ana bulmaca yöneticisi.
/// </summary>
public class BridgePuzzleManager : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private GridManager gridManager;

    [Header("Başlangıç Koordinatları")]
    [SerializeField] private Vector2Int targetStartPosition = new Vector2Int(2, 2);
    [SerializeField] private Vector2Int bridgeStartPosition = new Vector2Int(1, 2);
    [SerializeField] private Vector2Int[] dataNodeStartPositions =
    {
        new Vector2Int(4, 4),
        new Vector2Int(4, 1)
    };

    [Header("Köprü Hareket Kuralları")]
    [Tooltip("İşaretliyse BridgeNode yalnızca bitişik boş karelere taşınabilir; kapalıysa tahtadaki herhangi bir boş kareye taşınabilir.")]
    [SerializeField] private bool onlyMoveToAdjacentCell = false;

    [Tooltip("İşaretliyse oyuncunun koyduğu Block hücreleri de BridgeNode ile TargetNode arasında köprü uzantısı olarak çalışabilir.")]
#pragma warning disable 0414
    [SerializeField] private bool allowBlocksAsExtendedBridge = true;
#pragma warning restore 0414

    [Tooltip("Tüm DataNode taşları merkeze ulaştığında otomatik yeni tur başlatsın mı?")]
    [SerializeField] private bool autoRestartOnComplete = false;

    [Header("Mobil Kontrol Ayarları")]
    [Tooltip("Sürükleme sırasında parmağın taşı kapatmaması için görsel yukarı kaydırma (hücre boyutu oranı).")]
    [Range(0f, 0.6f)]
    [SerializeField] private float dragGhostLiftOffsetFraction = 0.24f;

    [Tooltip("Animasyon adım süresi çarpanı (düşük değer daha seri mobil tepki verir).")]
    [Range(0.45f, 1.0f)]
    [SerializeField] private float mobileStepSpeedFactor = 0.72f;

    [Tooltip("Animasyon sürerken gelen dokunuşun saklanacağı maksimum süre (saniye).")]
    [Range(0.1f, 0.6f)]
    [SerializeField] private float tapBufferDuration = 0.30f;

#pragma warning disable 0414
    [SerializeField] private Color hoveredMoveHintColor = new Color(0.55f, 0.84f, 1.0f, 1f);
#pragma warning restore 0414

    [Header("Animasyon ve Görsel Vurgu Ayarları")]
    [Min(0.05f)]
    [SerializeField] private float moveStepDuration = 0.16f;

    [Min(0.5f)]
    [SerializeField] private float activeDataPulseSpeed = 4.5f;

    [SerializeField] private Color bridgeSelectedColor = new Color(1.0f, 0.88f, 0.35f, 1f);
#pragma warning disable 0414
    [SerializeField] private Color validMoveHintColor = new Color(0.80f, 0.92f, 1.0f, 1f);
#pragma warning restore 0414
    [SerializeField] private Color activeDataGlowColor = new Color(1.0f, 0.72f, 0.82f, 1f);
    [SerializeField] private Color hazardFlashColor = new Color(1.0f, 0.22f, 0.36f, 1f);

    [Range(1.05f, 1.4f)]
    [SerializeField] private float bridgePopScaleMultiplier = 1.18f;

    [Min(0.05f)]
    [SerializeField] private float bridgePopDuration = 0.14f;

    [Min(0.05f)]
    [SerializeField] private float hazardShakeDuration = 0.22f;

    [Min(0.01f)]
    [SerializeField] private float hazardShakeAmplitude = 0.10f;

    [Min(0f)]
    [SerializeField] private float hazardTriggerCooldown = 0.70f;

    [Header("Süre Bonusu Taşı Ayarları (Seviye 10+)")]
    [Min(1f)]
    [SerializeField] private float timeBonusSeconds = 10f;

    [Min(0.5f)]
    [SerializeField] private float timeBonusRespawnDelay = 2.5f;

    [Min(1)]
    [SerializeField] private int timeBonusMinChebyshevFromBridge = 2;

    [Min(1)]
    [SerializeField] private int timeBonusMinChebyshevFromTarget = 2;

    [Min(1)]
    [SerializeField] private int timeBonusPreferredMinSteps = 3;

    [Min(2)]
    [SerializeField] private int timeBonusPreferredMaxSteps = 6;

    [SerializeField] private Color timeBonusBurstColor = new Color(0.16f, 0.78f, 1.0f, 1f);

    [Header("Ekran Uyumu (Responsive Kamera)")]
    [Min(0.1f)]
    [SerializeField] private float boardSidePaddingWorld = 0.85f;

    [Range(0.0f, 0.25f)]
    [SerializeField] private float playableBottomSafeFraction = 0.11f;

    [Range(0.55f, 0.90f)]
    [SerializeField] private float playableTopSafeFraction = 0.84f;

    [Min(0f)]
    [SerializeField] private float hudReservedCanvasUnits = 300f;

    private static readonly Vector2Int[] CardinalDirections =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right
    };

    private static readonly Vector2Int[] EightDirections =
    {
        Vector2Int.up,
        Vector2Int.down,
        Vector2Int.left,
        Vector2Int.right,
        new Vector2Int(1, 1),
        new Vector2Int(-1, 1),
        new Vector2Int(1, -1),
        new Vector2Int(-1, -1)
    };

    private Camera mainCamera;
    private Vector2Int targetPosition;
    private Vector2Int bridgePosition;
    private readonly List<Vector2Int> dataNodePositions = new List<Vector2Int>();
    private readonly List<Vector2Int> activeDataNodes = new List<Vector2Int>();
    private readonly List<Vector2Int> highlightedHintCells = new List<Vector2Int>();

    private bool isBridgeSelected;
    private bool isAnimating;
    private bool isPuzzleCompleted;
    private bool isInputEnabled = true;

    // Performans için bir kez oluşturulup tekrar kullanılan görsel işaretçiler
    private GameObject bridgeArrowsVisual;
    private GameObject targetCoreVisual;
    private GameObject movingTokenVisual;
    private SpriteRenderer movingTokenRenderer;
    private GameObject movingBridgeVisual;
    private SpriteRenderer movingBridgeRenderer;
    private GameObject burstRingVisual;
    private SpriteRenderer burstRingRenderer;
    private Sprite sharedCellSprite;
    private Material sharedCellMaterial;
    private readonly List<Vector2Int> hazardNodePositions = new List<Vector2Int>();
    private readonly List<GameObject> hazardMarkerPool = new List<GameObject>();
    private readonly List<Vector2Int> pillarNodePositions = new List<Vector2Int>();
    private readonly List<GameObject> pillarMarkerPool = new List<GameObject>();
    private sealed class MoveHintFrame
    {
        public GameObject root;
        public SpriteRenderer[] edges;
        public Vector2Int gridPos;
    }

    private readonly List<GameObject> lockedOverlayPool = new List<GameObject>();
    private readonly GameObject[] portalMarkerPool = new GameObject[2];
    private readonly List<MoveHintFrame> moveHintFramePool = new List<MoveHintFrame>();
    private int activeMoveHintFrameCount;
    private readonly List<Vector2Int> timeBonusPositions = new List<Vector2Int>();

    private bool hasPortalPair;
    private Vector2Int portalPosA = new Vector2Int(-1, -1);
    private Vector2Int portalPosB = new Vector2Int(-1, -1);
    private Vector2Int bridgeOnPortalPos = new Vector2Int(-1, -1);

    private Coroutine activePulseCoroutine;
    private Coroutine burstCoroutine;
    private Coroutine bridgePopCoroutine;
    private Coroutine targetPopCoroutine;
    private Coroutine hazardFeedbackCoroutine;
    private Coroutine timeBonusPulseCoroutine;
    private Coroutine timeBonusRespawnCoroutine;
    private int currentLevelIndex = 1;
    private int timeBonusesSpawnedThisLevel;
    private int maxTimeBonusesThisLevel;
    private Vector2Int lastCameraScreenSize = Vector2Int.zero;
    private Rect lastCameraSafeArea = Rect.zero;
    private int lastCameraGridSize;
    private RectTransform cachedCanvasRect;
    private Vector2Int lastPoppedBridgeCell = new Vector2Int(-1, -1);
    private Vector2Int lastHazardPos = new Vector2Int(-1, -1);
    private int lastHazardMarkerIndex = -1;
    private float nextHazardTriggerTime;
    private GameManager gameManager;

    // Mobil sürükleme hayaleti (ghost), hedef önizleme ve dokunuş tamponu (input buffer) durumları
    private bool isDraggingBridge;
    private bool isDraggingData;
    private Vector2Int dragOriginCell = new Vector2Int(-1, -1);
    private Vector2Int hoveredHintCell = new Vector2Int(-1, -1);
    private bool hasQueuedClick;
    private Vector2Int queuedClickCell = new Vector2Int(-1, -1);
    private float queuedClickExpireTime;

    /// <summary>
    /// Tüm DataNode taşları merkeze ulaştığında tetiklenir.
    /// </summary>
    public event Action OnAllDataNodesDelivered;

    /// <summary>
    /// Tek bir DataNode merkez TargetNode içinde imha edildiğinde tetiklenir (konum, kalan adet, uzatılmış köprü kullanıldı mı).
    /// </summary>
    public event Action<Vector2Int, int, bool> OnDataNodeDestroyed;

    /// <summary>
    /// Oyuncu tahtada gerçek bir hamle/sürükleme/etkileşim başlattığında tetiklenir (ilk hamlede süre başlatma).
    /// </summary>
    public event Action OnPlayerBoardAction;

    /// <summary>
    /// Buzul kabuklu bir LockedDataNode ilk vuruşta kırılıp normal DataNode'a dönüştüğünde tetiklenir.
    /// </summary>
    public event Action<Vector2Int> OnLockedDataCracked;

    /// <summary>
    /// Oyuncu bir HazardNode (tehlike taşı) ile etkileşime girdiğinde tetiklenir.
    /// </summary>
    public event Action OnHazardTriggered;

    /// <summary>
    /// Oyuncuya kısa yönlendirme mesajı gösterilmesi gerektiğinde tetiklenir.
    /// </summary>
    public event Action<string> OnHintMessage;

    /// <summary>
    /// Köprü bir kareye hareketini tamamladığında tetiklenir (öğretici adım güncellemesi).
    /// </summary>
    public event Action OnBridgeMoved;

    /// <summary>
    /// Köprü bir portaldan eşleştirilmiş çıkış portalına ışınlandığında tetiklenir.
    /// </summary>
    public event Action OnPortalWarped;

    /// <summary>
    /// Oyuncu bir süre bonusu karesinin (+10 sn) üzerine gittiğinde tetiklenir.
    /// </summary>
    public event Action<Vector2Int, float> OnTimeBonusCollected;

    public bool IsAnimating => isAnimating;
    public bool IsDragging => isDraggingBridge || isDraggingData;
    public bool IsInputEnabled => isInputEnabled;
    public Vector2Int BridgePosition => bridgePosition;
    public Vector2Int TargetPosition => targetPosition;
    public bool HasPortalPair => hasPortalPair;
    public Vector2Int PortalPosA => portalPosA;
    public Vector2Int PortalPosB => portalPosB;
    public int RemainingDataNodeCount => dataNodePositions.Count;
    public int ActiveTimeBonusCount => timeBonusPositions.Count;
    public int TimeBonusesSpawnedThisLevel => timeBonusesSpawnedThisLevel;
    public int MaxTimeBonusesThisLevel => maxTimeBonusesThisLevel;

    private void Awake()
    {
        mainCamera = Camera.main;

        if (gridManager == null)
        {
            gridManager = FindFirstObjectByType<GridManager>();
        }

        gameManager = FindFirstObjectByType<GameManager>();
        ConfigureMobileEventSystemThreshold();
    }

    private void Start()
    {
        ConfigureMobileEventSystemThreshold();
        if (gridManager == null)
        {
            gridManager = FindFirstObjectByType<GridManager>();
            if (gridManager == null)
            {
                Debug.LogError("[BridgePuzzleManager] Sahnede GridManager bulunamadı!");
                return;
            }
        }

        AttachCellPointerHandlers();
        CreateReusableVisualIndicators();

        // GameManager varsa seviye kurulumunu GameManager yönetir; yoksa bağımsız başlat
        if (gameManager == null)
        {
            SetupPuzzle();
        }
    }

    /// <summary>
    /// Giriş (tıklama/sürükleme) durumunu açıp kapatır.
    /// </summary>
    public void SetInputEnabled(bool enabled)
    {
        isInputEnabled = enabled;
        if (!enabled)
        {
            ClearQueuedClick();
            CancelActiveDrag();
            if (isBridgeSelected)
            {
                SetBridgeSelected(false);
            }
        }
    }

    /// <summary>
    /// Öğretici el için mevcut tahta durumundan geçerli ve yasal en iyi yönlendirme adımını hesaplar.
    /// </summary>
    public bool TryGetTutorialStep(int level, out bool isTap, out Vector2Int fromCell, out Vector2Int toCell)
    {
        isTap = false;
        fromCell = bridgePosition;
        toCell = bridgePosition;

        if (gridManager == null || isPuzzleCompleted)
        {
            return false;
        }

        // Seviye 48: Portal öğreticisi (köprüden en yakın ulaşılabilir açık portala doğru yasal adım)
        if (level == 48 && hasPortalPair)
        {
            return TryFindPortalTutorialStep(out fromCell, out toCell);
        }

        bool preferLocked = (level == 18);

        // 1. Hali hazırda hedefe fırlatmaya hazır (köprüye komşu + 3'lü hizalı) bir kristal varsa -> TAP
        for (int pass = 0; pass < 2; pass++)
        {
            bool requireLocked = preferLocked && pass == 0;
            for (int i = 0; i < dataNodePositions.Count; i++)
            {
                Vector2Int pos = dataNodePositions[i];
                if (!gridManager.IsValidPosition(pos))
                {
                    continue;
                }

                CellType type = gridManager.GetCellType(pos);
                if (requireLocked && type != CellType.LockedDataNode)
                {
                    continue;
                }

                if (!IsDataNodeActive(pos))
                {
                    continue;
                }

                PreviewPullPath(pos, out bool reachesTarget, out _);
                if (reachesTarget)
                {
                    isTap = true;
                    fromCell = pos;
                    toCell = pos;
                    return true;
                }
            }

            if (!preferLocked)
            {
                break;
            }
        }

        // 2. Köprüyü 1 hamlede 3'lü hiza kuran geçerli boş kareye sürükle -> DRAG
        for (int pass = 0; pass < 2; pass++)
        {
            bool requireLocked = preferLocked && pass == 0;
            int bestDist = int.MaxValue;
            Vector2Int bestDest = new Vector2Int(-1, -1);

            for (int i = 0; i < dataNodePositions.Count; i++)
            {
                Vector2Int dataPos = dataNodePositions[i];
                if (!gridManager.IsValidPosition(dataPos))
                {
                    continue;
                }

                if (requireLocked && gridManager.GetCellType(dataPos) != CellType.LockedDataNode)
                {
                    continue;
                }

                int dx = targetPosition.x - dataPos.x;
                int dy = targetPosition.y - dataPos.y;
                bool alignedLine = (dx == 0 && dy != 0) || (dy == 0 && dx != 0) || (Mathf.Abs(dx) == Mathf.Abs(dy) && dx != 0);
                if (!alignedLine)
                {
                    continue;
                }

                Vector2Int stepDir = new Vector2Int(
                    dx == 0 ? 0 : (dx > 0 ? 1 : -1),
                    dy == 0 ? 0 : (dy > 0 ? 1 : -1));
                Vector2Int idealBridge = dataPos + stepDir;
                if (idealBridge == targetPosition || !CanMoveBridgeTo(idealBridge))
                {
                    continue;
                }

                // idealBridge ile targetPosition arasında engel (Pillar/Hazard/Data) yoksa geçerli 3'lü hiza
                bool pathClear = true;
                Vector2Int cursor = idealBridge + stepDir;
                while (cursor != targetPosition)
                {
                    if (!gridManager.IsValidPosition(cursor))
                    {
                        pathClear = false;
                        break;
                    }

                    CellType ct = gridManager.GetCellType(cursor);
                    if (ct != CellType.Empty && ct != CellType.TimeBonusNode && ct != CellType.PortalNode)
                    {
                        pathClear = false;
                        break;
                    }
                    cursor += stepDir;
                }

                if (pathClear)
                {
                    int dist = ManhattanDistance(bridgePosition, idealBridge);
                    if (dist < bestDist)
                    {
                        bestDist = dist;
                        bestDest = idealBridge;
                    }
                }
            }

            if (bestDest.x >= 0)
            {
                isTap = false;
                fromCell = bridgePosition;
                toCell = bestDest;
                return true;
            }

            if (!preferLocked)
            {
                break;
            }
        }

        // 2b. Akıllı takas hizalama: Doğrudan hedefle hizalı olmayan kristal için hedefle hizalı bir komşu kareye
        // köprüyü götür veya köprü zaten o karedeyse kristale dokunup takas ettir!
        for (int pass = 0; pass < 2; pass++)
        {
            bool requireLocked = preferLocked && pass == 0;
            int bestSwapDist = int.MaxValue;
            Vector2Int bestSwapCell = new Vector2Int(-1, -1);
            Vector2Int bestSwapData = new Vector2Int(-1, -1);

            for (int i = 0; i < dataNodePositions.Count; i++)
            {
                Vector2Int dataPos = dataNodePositions[i];
                if (!gridManager.IsValidPosition(dataPos))
                {
                    continue;
                }

                if (requireLocked && gridManager.GetCellType(dataPos) != CellType.LockedDataNode)
                {
                    continue;
                }

                // 8 yönlü komşular arasında hedefle (en az 2 adım mesafede) temiz 3'lü hiza kuran kareyi bul
                for (int ox = -1; ox <= 1; ox++)
                {
                    for (int oy = -1; oy <= 1; oy++)
                    {
                        if (ox == 0 && oy == 0) continue;
                        Vector2Int swapCell = new Vector2Int(dataPos.x + ox, dataPos.y + oy);
                        if (!gridManager.IsValidPosition(swapCell) || swapCell == targetPosition)
                        {
                            continue;
                        }

                        if (!IsValidLaunchOriginForTarget(swapCell, dataPos))
                        {
                            continue;
                        }

                        // Köprü zaten bu takas karesindeyse doğrudan kristale dokunup takas yap!
                        if (swapCell == bridgePosition)
                        {
                            isTap = true;
                            fromCell = dataPos;
                            toCell = dataPos;
                            return true;
                        }

                        if (CanMoveBridgeTo(swapCell))
                        {
                            int dist = ManhattanDistance(bridgePosition, swapCell);
                            if (dist < bestSwapDist)
                            {
                                bestSwapDist = dist;
                                bestSwapCell = swapCell;
                                bestSwapData = dataPos;
                            }
                        }
                    }
                }
            }

            if (bestSwapCell.x >= 0)
            {
                isTap = false;
                fromCell = bridgePosition;
                toCell = bestSwapCell;
                return true;
            }

            if (!preferLocked)
            {
                break;
            }
        }

        // 3. Yedek: Köprüyü ilk hedef kristale (veya kilitli kristale) yaklaştıran en iyi geçerli kareye yönlendir
        Vector2Int focusData = new Vector2Int(-1, -1);
        for (int i = 0; i < dataNodePositions.Count; i++)
        {
            Vector2Int p = dataNodePositions[i];
            if (preferLocked && gridManager.GetCellType(p) == CellType.LockedDataNode)
            {
                focusData = p;
                break;
            }
            if (focusData.x < 0)
            {
                focusData = p;
            }
        }

        if (focusData.x >= 0)
        {
            if (IsDataNodeActive(focusData))
            {
                isTap = true;
                fromCell = focusData;
                toCell = focusData;
                return true;
            }

            int bestDist = int.MaxValue;
            Vector2Int bestMove = new Vector2Int(-1, -1);
            for (int x = 0; x < gridManager.Width; x++)
            {
                for (int y = 0; y < gridManager.Height; y++)
                {
                    Vector2Int cand = new Vector2Int(x, y);
                    if (!CanMoveBridgeTo(cand))
                    {
                        continue;
                    }
                    int d = ManhattanDistance(cand, focusData);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        bestMove = cand;
                    }
                }
            }

            if (bestMove.x >= 0)
            {
                isTap = false;
                fromCell = bridgePosition;
                toCell = bestMove;
                return true;
            }
        }

        return false;
    }

    private bool IsValidLaunchOriginForTarget(Vector2Int candidateDataPos, Vector2Int ignoreCurrentDataPos)
    {
        int dx = targetPosition.x - candidateDataPos.x;
        int dy = targetPosition.y - candidateDataPos.y;
        bool alignedLine = (dx == 0 && dy != 0) || (dy == 0 && dx != 0) || (Mathf.Abs(dx) == Mathf.Abs(dy) && dx != 0);
        if (!alignedLine)
        {
            return false;
        }

        int chebyshev = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
        if (chebyshev < 2)
        {
            // Hedefin hemen bitişiğinde köprüyü araya sokacak yer yoktur
            return false;
        }

        Vector2Int stepDir = new Vector2Int(
            dx == 0 ? 0 : (dx > 0 ? 1 : -1),
            dy == 0 ? 0 : (dy > 0 ? 1 : -1));
        Vector2Int cursor = candidateDataPos + stepDir;
        while (cursor != targetPosition)
        {
            if (!gridManager.IsValidPosition(cursor))
            {
                return false;
            }

            if (cursor != ignoreCurrentDataPos && cursor != bridgePosition)
            {
                CellType ct = gridManager.GetCellType(cursor);
                if (ct != CellType.Empty && ct != CellType.TimeBonusNode && ct != CellType.PortalNode)
                {
                    return false;
                }
            }
            cursor += stepDir;
        }

        return true;
    }

    private bool TryFindPortalTutorialStep(out Vector2Int fromCell, out Vector2Int toCell)
    {
        fromCell = bridgePosition;
        toCell = bridgePosition;

        Vector2Int targetPortal = new Vector2Int(-1, -1);
        int bestDirectDist = int.MaxValue;

        // Doğrudan ulaşılabilen açık bir portal varsa doğrudan ona yönlendir
        Vector2Int[] portals = { portalPosA, portalPosB };
        for (int i = 0; i < portals.Length; i++)
        {
            Vector2Int p = portals[i];
            if (!gridManager.IsValidPosition(p) || gridManager.GetCellType(p) != CellType.PortalNode)
            {
                continue;
            }

            if (CanMoveBridgeTo(p))
            {
                int d = ManhattanDistance(bridgePosition, p);
                if (d < bestDirectDist)
                {
                    bestDirectDist = d;
                    targetPortal = p;
                }
            }
        }

        if (targetPortal.x >= 0)
        {
            toCell = targetPortal;
            return true;
        }

        // Adım adım (adjacentOnly) modunda en yakın açık portala giden ilk yasal adımı BFS ile bul
        int w = gridManager.Width;
        int h = gridManager.Height;
        bool[,] visited = new bool[w, h];
        Vector2Int[,] parent = new Vector2Int[w, h];
        Queue<Vector2Int> queue = new Queue<Vector2Int>(w * h);
        visited[bridgePosition.x, bridgePosition.y] = true;
        parent[bridgePosition.x, bridgePosition.y] = new Vector2Int(-1, -1);
        queue.Enqueue(bridgePosition);

        Vector2Int[] dirs =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0),
            new Vector2Int(0, 1), new Vector2Int(0, -1)
        };

        Vector2Int foundPortal = new Vector2Int(-1, -1);
        while (queue.Count > 0)
        {
            Vector2Int cur = queue.Dequeue();
            if (cur != bridgePosition && gridManager.GetCellType(cur) == CellType.PortalNode)
            {
                foundPortal = cur;
                break;
            }

            for (int d = 0; d < dirs.Length; d++)
            {
                Vector2Int nxt = cur + dirs[d];
                if (!gridManager.IsValidPosition(nxt) || visited[nxt.x, nxt.y])
                {
                    continue;
                }

                CellType ct = gridManager.GetCellType(nxt);
                if (ct != CellType.Empty && ct != CellType.TimeBonusNode && ct != CellType.PortalNode)
                {
                    continue;
                }

                visited[nxt.x, nxt.y] = true;
                parent[nxt.x, nxt.y] = cur;
                queue.Enqueue(nxt);
            }
        }

        if (foundPortal.x < 0)
        {
            return false;
        }

        // İlk adımı bul (parent == bridgePosition)
        Vector2Int step = foundPortal;
        while (parent[step.x, step.y] != bridgePosition && parent[step.x, step.y].x >= 0)
        {
            step = parent[step.x, step.y];
        }

        if (CanMoveBridgeTo(step))
        {
            toCell = step;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Belirtilen seviyenin "ADIM ADIM" (yalnızca bitişik kareye hareket) modunda olup olmadığını döndürür.
    /// </summary>
    public bool IsAdjacentOnlyLevel(int level)
    {
        return LevelProgressionData.GetConfig(level).adjacentOnly;
    }

    /// <summary>
    /// Belirtilen seviyede +10 saniye bonus taşlarının aktif olup olmadığını döndürür.
    /// </summary>
    public bool IsTimeBonusEnabledForLevel(int level)
    {
        return LevelProgressionData.GetConfig(level).timeBonusEnabled;
    }

    /// <summary>
    /// Belirtilen seviye için kısa Türkçe zorluk etiketini döndürür.
    /// </summary>
    public string GetDifficultyLabel(int level)
    {
        LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(level);
        if (cfg.gridSize >= 7)
        {
            return cfg.adjacentOnly ? "ZOR: 7×7 ADIM ADIM" : "ORTA: 7×7";
        }

        if (cfg.adjacentOnly)
        {
            return "ZOR: ADIM ADIM";
        }

        if (cfg.biomeIndex == 0)
        {
            return "BAŞLANGIÇ";
        }

        return "ORTA";
    }

    /// <summary>
    /// Belirtilen seviyeye göre tüm gridi temizleyip TargetNode, BridgeNode, DataNode ve HazardNode taşlarını yerleştirir.
    /// </summary>
    public void SetupLevel(int level)
    {
        if (gridManager == null)
        {
            return;
        }

        EnsureInitializedForLevelSetup();

        ResetActiveDataNodeScales();
        ResetTimeBonusScales();
        StopAllCoroutines();
        activePulseCoroutine = null;
        burstCoroutine = null;
        hazardFeedbackCoroutine = null;
        bridgePopCoroutine = null;
        targetPopCoroutine = null;
        timeBonusPulseCoroutine = null;
        timeBonusRespawnCoroutine = null;
        HideMovingToken();
        ResetBridgePopVisualState();
        ResetTargetCellScale();
        ResetHazardVisualState();
        if (burstRingVisual != null) burstRingVisual.SetActive(false);
        ClearMoveHints();
        BoomLockJuiceFX.Instance?.ClearEffects();

        CancelActiveDrag();
        ClearQueuedClick();
        isBridgeSelected = false;
        isAnimating = false;
        isPuzzleCompleted = false;
        nextHazardTriggerTime = 0f;

        // 0. Tahta boyutu ve süre bonusu limitlerini seviye verisinden al (5x5 -> 7x7 geçişi)
        int safeLevel = Mathf.Clamp(level, 1, LevelProgressionData.TotalLevels);
        LevelProgressionData.LevelConfig cfg = LevelProgressionData.GetConfig(safeLevel);
        System.Random levelRng = new System.Random(safeLevel * 7919 + 1337);
        currentLevelIndex = safeLevel;
        timeBonusesSpawnedThisLevel = 0;
        maxTimeBonusesThisLevel = cfg.timeBonusEnabled ? cfg.maxTimeBonuses : 0;
        int desiredSize = cfg.gridSize;
        if (gridManager.ResizeGrid(desiredSize, desiredSize))
        {
            AttachCellPointerHandlers();
        }
        UpdateCameraSizeForGrid(desiredSize);

        // Tüm tahtayı temizle (yeni seviye temiz bir grid ile başlasın)
        ClearEntireBoard();
        dataNodePositions.Clear();
        hazardNodePositions.Clear();
        pillarNodePositions.Clear();
        timeBonusPositions.Clear();
        hasPortalPair = false;
        portalPosA = new Vector2Int(-1, -1);
        portalPosB = new Vector2Int(-1, -1);
        bridgeOnPortalPos = new Vector2Int(-1, -1);
        HideAllHazardMarkers();
        HideAllSpecialMarkers();

        // 1. Ortadaki TargetNode
        targetPosition = ClampToGrid(new Vector2Int(gridManager.Width / 2, gridManager.Height / 2));
        gridManager.SetCellType(targetPosition, CellType.TargetNode);
        UpdateTargetVisualPosition();

        // 2. Merkezin hemen yanındaki BridgeNode (her zaman geçerli ve TargetNode'a komşu)
        bridgePosition = ChooseSafeBridgePosition(targetPosition);

        gridManager.SetCellType(bridgePosition, CellType.BridgeNode);
        UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
        ResetBridgeArrowsScale();

        // 3. Seviye verisine göre DataNode, LockedDataNode, HazardNode, PillarNode, PortalNode ve hareket kuralını belirle
        onlyMoveToAdjacentCell = cfg.adjacentOnly;
        int dataCount = cfg.dataCount;
        int lockedDataCount = Mathf.Clamp(cfg.lockedDataCount, 0, dataCount);
        int hazardCount = cfg.hazardCount;
        int pillarCount = Mathf.Max(0, cfg.pillarCount);

        List<Vector2Int> candidates = CollectOuterCandidateCells();

        // Seviye 1, 18, 26 ve 48 için anlaşılır, sabit tanışma düzenleri
        if (safeLevel == 1)
        {
            if (dataNodeStartPositions != null)
            {
                for (int i = 0; i < dataNodeStartPositions.Length && dataNodePositions.Count < dataCount; i++)
                {
                    Vector2Int pos = ClampToGrid(dataNodeStartPositions[i]);
                    if (pos == targetPosition || pos == bridgePosition || dataNodePositions.Contains(pos))
                    {
                        continue;
                    }

                    gridManager.SetCellType(pos, CellType.DataNode);
                    dataNodePositions.Add(pos);
                }
            }

            if (dataNodePositions.Count < dataCount && candidates.Count > 0)
            {
                ShuffleList(candidates, levelRng);
                for (int i = 0; i < candidates.Count && dataNodePositions.Count < dataCount; i++)
                {
                    Vector2Int pos = candidates[i];
                    if (pos == targetPosition || pos == bridgePosition || dataNodePositions.Contains(pos))
                    {
                        continue;
                    }

                    gridManager.SetCellType(pos, CellType.DataNode);
                    dataNodePositions.Add(pos);
                }
            }
        }
        else if (TryBuildOnboardingLayout(safeLevel, cfg, out List<Vector2Int> obLocked, out List<Vector2Int> obNormal, out List<Vector2Int> obHazards, out List<Vector2Int> obPillars, out bool obPortal, out Vector2Int obPortalA, out Vector2Int obPortalB))
        {
            ApplyGeneratedLayout(obLocked, obNormal, obHazards, obPillars, obPortal, obPortalA, obPortalB);
        }
        else
        {
            List<Vector2Int> chosenData = new List<Vector2Int>(dataCount);
            List<Vector2Int> chosenHazards = new List<Vector2Int>(hazardCount);
            List<Vector2Int> chosenPillars = new List<Vector2Int>(pillarCount);
            bool foundSolvable = false;

            // DataNode ve LockedDataNode hiçbir zaman köşelere yerleşmesin; Hazard/Pillar köşede olabilir
            List<Vector2Int> dataCandidates = new List<Vector2Int>(candidates.Count);
            for (int i = 0; i < candidates.Count; i++)
            {
                if (!IsCornerCell(candidates[i], gridManager.Width, gridManager.Height))
                {
                    dataCandidates.Add(candidates[i]);
                }
            }
            if (dataCandidates.Count < dataCount)
            {
                dataCandidates = new List<Vector2Int>(candidates);
            }

            List<Vector2Int> obstaclePool = new List<Vector2Int>(candidates.Count);
            const int maxAttempts = 250;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                chosenData.Clear();
                chosenHazards.Clear();
                chosenPillars.Clear();
                obstaclePool.Clear();
                ShuffleList(dataCandidates, levelRng);

                for (int i = 0; i < dataCount && i < dataCandidates.Count; i++)
                {
                    chosenData.Add(dataCandidates[i]);
                }

                for (int i = 0; i < candidates.Count; i++)
                {
                    Vector2Int pos = candidates[i];
                    if (!chosenData.Contains(pos))
                    {
                        obstaclePool.Add(pos);
                    }
                }
                ShuffleList(obstaclePool, levelRng);

                int obsCursor = 0;
                for (int i = 0; i < hazardCount && obsCursor < obstaclePool.Count; i++, obsCursor++)
                {
                    chosenHazards.Add(obstaclePool[obsCursor]);
                }

                for (int i = 0; i < pillarCount && obsCursor < obstaclePool.Count; i++, obsCursor++)
                {
                    chosenPillars.Add(obstaclePool[obsCursor]);
                }

                if (IsLayoutSolvable(
                    gridManager.Width,
                    gridManager.Height,
                    targetPosition,
                    bridgePosition,
                    chosenData,
                    chosenHazards,
                    onlyMoveToAdjacentCell,
                    chosenPillars))
                {
                    foundSolvable = true;
                    break;
                }
            }

            // Nadiren 250 denemede geçerli düzen bulunamazsa garantili açık yedek düzen kullan
            if (!foundSolvable)
            {
                BuildFallbackSolvableLayout(candidates, dataCount, hazardCount, pillarCount, chosenData, chosenHazards, chosenPillars);
            }

            List<Vector2Int> chosenLocked = new List<Vector2Int>(lockedDataCount);
            List<Vector2Int> chosenNormal = new List<Vector2Int>(Mathf.Max(0, chosenData.Count - lockedDataCount));
            for (int i = 0; i < chosenData.Count; i++)
            {
                if (i < lockedDataCount)
                {
                    chosenLocked.Add(chosenData[i]);
                }
                else
                {
                    chosenNormal.Add(chosenData[i]);
                }
            }

            bool placedPortals = false;
            Vector2Int pA = new Vector2Int(-1, -1);
            Vector2Int pB = new Vector2Int(-1, -1);
            if (cfg.hasPortalPair)
            {
                placedPortals = TryPickPortalPair(
                    gridManager.Width,
                    gridManager.Height,
                    targetPosition,
                    bridgePosition,
                    chosenData,
                    chosenHazards,
                    chosenPillars,
                    levelRng,
                    out pA,
                    out pB);
            }

            ApplyGeneratedLayout(chosenLocked, chosenNormal, chosenHazards, chosenPillars, placedPortals, pA, pB);
        }

        // Süre bonusu aktif seviyeler için ulaşılabilir ve adil konuma 1 adet +10 sn bonus taşı yerleştir
        if (cfg.timeBonusEnabled)
        {
            TrySpawnTimeBonusNode(false, out _, levelRng);
        }

        RefreshVisualStates();
    }

    /// <summary>
    /// Tahtadaki mevcut düğümleri temizleyip TargetNode, BridgeNode ve DataNode başlangıç yerleşimini kurar.
    /// </summary>
    public void SetupPuzzle()
    {
        if (gridManager == null)
        {
            return;
        }

        ResetActiveDataNodeScales();
        ResetTimeBonusScales();
        StopAllCoroutines();
        activePulseCoroutine = null;
        burstCoroutine = null;
        hazardFeedbackCoroutine = null;
        bridgePopCoroutine = null;
        targetPopCoroutine = null;
        timeBonusPulseCoroutine = null;
        timeBonusRespawnCoroutine = null;
        HideMovingToken();
        ResetBridgePopVisualState();
        ResetTargetCellScale();
        ResetHazardVisualState();
        if (burstRingVisual != null) burstRingVisual.SetActive(false);
        ClearMoveHints();
        BoomLockJuiceFX.Instance?.ClearEffects();

        CancelActiveDrag();
        ClearQueuedClick();
        isBridgeSelected = false;
        isAnimating = false;
        isPuzzleCompleted = false;
        nextHazardTriggerTime = 0f;
        currentLevelIndex = 1;
        timeBonusesSpawnedThisLevel = 0;
        maxTimeBonusesThisLevel = 0;

        // Önce önceki özel düğümleri temizle (oyuncunun koyduğu Block hücrelerine dokunulmaz, sadece çakışanlar temizlenir)
        ClearPreviousPuzzleNodes();
        dataNodePositions.Clear();
        hazardNodePositions.Clear();
        pillarNodePositions.Clear();
        timeBonusPositions.Clear();
        hasPortalPair = false;
        portalPosA = new Vector2Int(-1, -1);
        portalPosB = new Vector2Int(-1, -1);
        bridgeOnPortalPos = new Vector2Int(-1, -1);
        HideAllHazardMarkers();
        HideAllSpecialMarkers();

        // 1. Ortadaki TargetNode
        targetPosition = ClampToGrid(targetStartPosition);
        gridManager.SetCellType(targetPosition, CellType.TargetNode);
        UpdateTargetVisualPosition();

        // 2. Merkezin yanındaki BridgeNode
        bridgePosition = ClampToGrid(bridgeStartPosition);
        if (bridgePosition == targetPosition)
        {
            bridgePosition = ChooseSafeBridgePosition(targetPosition);
        }

        gridManager.SetCellType(bridgePosition, CellType.BridgeNode);
        UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
        ResetBridgeArrowsScale();

        // 3. Uzak karelerdeki DataNode taşları
        if (dataNodeStartPositions != null)
        {
            for (int i = 0; i < dataNodeStartPositions.Length; i++)
            {
                Vector2Int pos = ClampToGrid(dataNodeStartPositions[i]);
                if (pos == targetPosition || pos == bridgePosition || dataNodePositions.Contains(pos))
                {
                    continue;
                }

                gridManager.SetCellType(pos, CellType.DataNode);
                dataNodePositions.Add(pos);
            }
        }

        RefreshVisualStates();
    }

    /// <summary>
    /// Bir hücreye tıklandığında/dokunulduğunda seçim, köprü taşıma veya aktif DataNode çekme işlemini yönetir.
    /// </summary>
    public void HandleCellClicked(Vector2Int clickedPos)
    {
        if (!isInputEnabled || isPuzzleCompleted || gridManager == null || !gridManager.IsValidPosition(clickedPos))
        {
            return;
        }

        // Animasyon sürerken gelen hızlı dokunuşu kaybetme; kısa süreli tampona al
        if (isAnimating)
        {
            QueueClick(clickedPos);
            return;
        }

        ClearQueuedClick();
        CellType clickedType = gridManager.GetCellType(clickedPos);

        // Tehlike taşına dokunulduysa ceza tetikle
        if (clickedType == CellType.HazardNode)
        {
            TriggerHazardFeedback(clickedPos);
            return;
        }

        // Sağlam seramik sütun ceza vermez; nazik dokunma geri bildirimi ve kısa ipucu verir
        if (clickedType == CellType.PillarNode)
        {
            TriggerPillarFeedback(clickedPos);
            return;
        }

        // 1. BridgeNode'a tıklandıysa seçimi aç/kapat
        if (clickedPos == bridgePosition && clickedType == CellType.BridgeNode)
        {
            SetBridgeSelected(!isBridgeSelected);
            return;
        }

        // 2. DataNode/LockedDataNode yalnızca köprüye (düz veya çapraz) komşuysa köprü üzerinden hareket edebilir
        if (IsDataLike(clickedType))
        {
            if (IsDataNodeActive(clickedPos))
            {
                SetBridgeSelected(false);
                StartCoroutine(PullDataNodeThroughBridgeRoutine(clickedPos));
            }
            else
            {
                PlayBridgePop(bridgePosition);
                AudioFeedbackManager.Instance?.PlayTap();
                OnHintMessage?.Invoke("ÖNCE KÖPRÜYÜ YAKLAŞTIR!");
            }
            return;
        }

        // 3. BridgeNode seçiliyken geçerli bir boş kareye tıklandıysa köprüyü oraya taşı
        if (isBridgeSelected && CanMoveBridgeTo(clickedPos))
        {
            SetBridgeSelected(false);
            StartCoroutine(MoveBridgeRoutine(clickedPos));
            return;
        }

        // Başka bir yere tıklandıysa seçimi kaldır
        if (isBridgeSelected)
        {
            SetBridgeSelected(false);
        }
    }

    /// <summary>
    /// Bir hücreden sürükleme başladığında bunun BridgeNode veya aktif DataNode olup olmadığını kontrol eder.
    /// </summary>
    public bool HandleCellDragBegin(Vector2Int startPos)
    {
        if (!isInputEnabled || isAnimating || isPuzzleCompleted || gridManager == null || !gridManager.IsValidPosition(startPos))
        {
            return false;
        }

        CellType startType = gridManager.GetCellType(startPos);
        if (startType == CellType.HazardNode)
        {
            TriggerHazardFeedback(startPos);
            return false;
        }

        if (startType == CellType.PillarNode)
        {
            TriggerPillarFeedback(startPos);
            return false;
        }

        if (startPos == bridgePosition)
        {
            SetBridgeSelected(true);
            isDraggingBridge = true;
            isDraggingData = false;
            dragOriginCell = startPos;

            Vector3 startWorld = gridManager.GridToWorldPosition(startPos);
            ShowMovingBridge(
                ApplyDragGhostOffset(startWorld),
                gridManager.GetColorForCellType(CellType.BridgeNode),
                gridManager.GetCustomSpriteForCellType(CellType.BridgeNode),
                1.10f);
            SetCellDragAlpha(startPos, 0.50f);
            UpdateHoveredHintCell(startPos);
            OnPlayerBoardAction?.Invoke();
            return true;
        }

        if (IsDataLike(startType) && IsDataNodeActive(startPos))
        {
            SetBridgeSelected(false);
            isDraggingBridge = false;
            isDraggingData = true;
            dragOriginCell = startPos;
            // Aktif veri taşını parmakla kavrama anında hafif titreşim ver (BridgeNode zaten SetBridgeSelected içinde çalar).
            if (CanPlayHaptic())
            {
                HapticsManager.PlayLight();
            }

            Vector3 startWorld = gridManager.GridToWorldPosition(startPos);
            ShowMovingToken(
                ApplyDragGhostOffset(startWorld),
                gridManager.GetColorForCellType(startType),
                gridManager.GetCustomSpriteForCellType(startType),
                1.08f);
            SetCellDragAlpha(startPos, 0.50f);
            if (startType == CellType.LockedDataNode)
            {
                SetLockedOverlayVisibleAt(startPos, false);
            }
            OnPlayerBoardAction?.Invoke();
            return true;
        }

        return false;
    }

    /// <summary>
    /// BridgeNode veya aktif DataNode sürüklenirken görsel hayaletin parmağı takip etmesini sağlar.
    /// </summary>
    public void HandleCellDrag(Vector2 screenPosition)
    {
        if (isAnimating || gridManager == null)
        {
            return;
        }

        Vector3 pointerWorld = ScreenToWorldPosition(screenPosition);
        Vector3 ghostWorld = ApplyDragGhostOffset(pointerWorld);

        if (isDraggingBridge && isBridgeSelected)
        {
            if (movingBridgeVisual != null)
            {
                movingBridgeVisual.transform.position = ghostWorld;
            }
            UpdateBridgeArrowsPosition(ghostWorld);

            Vector2Int hoverCell = gridManager.WorldToGridPosition(pointerWorld);
            UpdateHoveredHintCell(hoverCell);
        }
        else if (isDraggingData)
        {
            if (movingTokenVisual != null)
            {
                movingTokenVisual.transform.position = ghostWorld;
            }
        }
    }

    /// <summary>
    /// Hücre sürükleme bırakıldığında BridgeNode'u yeni kareye taşır veya aktif DataNode'u merkeze çeker.
    /// </summary>
    public void HandleCellDragEnd(Vector2Int startPos, Vector2 pressScreenPosition, Vector2 releaseScreenPosition)
    {
        bool wasDraggingBridge = isDraggingBridge;
        bool wasDraggingData = isDraggingData;
        CancelActiveDrag();

        if (!isInputEnabled || isAnimating || isPuzzleCompleted || gridManager == null)
        {
            return;
        }

        Vector3 pressWorld = ScreenToWorldPosition(pressScreenPosition);
        Vector3 dropWorld = ScreenToWorldPosition(releaseScreenPosition);
        Vector2 dragDelta = dropWorld - pressWorld;
        float dragDistance = dragDelta.magnitude;
        float cellSize = gridManager.CellSize;
        Vector2Int dropGridPos = gridManager.WorldToGridPosition(dropWorld);

        // BridgeNode sürüklendiyse bırakılan geçerli boş kareye taşı (küçük kaymada dokunma gibi davran)
        if (wasDraggingBridge && startPos == bridgePosition)
        {
            if (dropGridPos == startPos && dragDistance < cellSize * 0.30f)
            {
                // Kullanıcı aslında dokunmak istedi; seçili bırak ve çık
                UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
                return;
            }

            SetBridgeSelected(false);

            Vector2Int resolvedDest = dropGridPos;
            bool isHazardDrop = gridManager.IsValidPosition(resolvedDest)
                && gridManager.GetCellType(resolvedDest) == CellType.HazardNode;
            bool isPillarDrop = gridManager.IsValidPosition(resolvedDest)
                && gridManager.GetCellType(resolvedDest) == CellType.PillarNode;

            // Adım adım (L40+) modunda veya kenar dışına hızlı kaydırmada baskın yöne yumuşak yakala
            if (!isHazardDrop && !isPillarDrop && !CanMoveBridgeTo(resolvedDest) && dragDistance >= cellSize * 0.28f)
            {
                Vector2Int swipeDir = Mathf.Abs(dragDelta.x) >= Mathf.Abs(dragDelta.y)
                    ? new Vector2Int(dragDelta.x > 0f ? 1 : -1, 0)
                    : new Vector2Int(0, dragDelta.y > 0f ? 1 : -1);

                Vector2Int swipeNeighbor = bridgePosition + swipeDir;
                if (CanMoveBridgeTo(swipeNeighbor))
                {
                    resolvedDest = swipeNeighbor;
                }
            }

            if (gridManager.IsValidPosition(resolvedDest) && gridManager.GetCellType(resolvedDest) == CellType.HazardNode)
            {
                TriggerHazardFeedback(resolvedDest);
                UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
            }
            else if (gridManager.IsValidPosition(resolvedDest) && gridManager.GetCellType(resolvedDest) == CellType.PillarNode)
            {
                TriggerPillarFeedback(resolvedDest);
                UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
            }
            else if (CanMoveBridgeTo(resolvedDest))
            {
                StartCoroutine(MoveBridgeRoutine(resolvedDest));
            }
            else
            {
                UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
            }

            return;
        }

        // Yalnızca köprüye (düz veya çapraz) komşu DataNode/LockedDataNode sürüklenebilir
        if (wasDraggingData && IsDataLike(gridManager.GetCellType(startPos)) && IsDataNodeActive(startPos))
        {
            if (dropGridPos != startPos || dragDistance < cellSize * 0.30f)
            {
                StartCoroutine(PullDataNodeThroughBridgeRoutine(startPos));
            }
        }
    }

    /// <summary>
    /// Aktif sürüklemeyi (Pause/GameOver/Disable) güvenli şekilde iptal edip görselleri eski haline döndürür.
    /// </summary>
    public void CancelActiveDrag()
    {
        if (isDraggingBridge || isDraggingData)
        {
            if (gridManager != null && gridManager.IsValidPosition(dragOriginCell))
            {
                gridManager.ResetCellColor(dragOriginCell);
                if (dragOriginCell == bridgePosition && isBridgeSelected && gridManager.GetCellType(bridgePosition) == CellType.BridgeNode)
                {
                    ApplyBridgeSelectionVisual(true);
                }
                else if (gridManager.GetCellType(dragOriginCell) == CellType.LockedDataNode)
                {
                    SetLockedOverlayVisibleAt(dragOriginCell, true);
                }
            }

            HideMovingToken();
            ClearHoveredHintCell();
            if (gridManager != null)
            {
                UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
            }
        }

        isDraggingBridge = false;
        isDraggingData = false;
        dragOriginCell = new Vector2Int(-1, -1);
    }

    /// <summary>
    /// Tahtaya yeni bir Block yerleştirildiğinde veya taşlar hareket ettiğinde aktif DataNode vurgularını günceller.
    /// </summary>
    public void RefreshVisualStates()
    {
        if (gridManager == null)
        {
            return;
        }

        // Tüm DataNode/LockedDataNode taşlarını önce varsayılan rengine ve ölçeğine döndür
        ResetActiveDataNodeScales();
        for (int i = 0; i < dataNodePositions.Count; i++)
        {
            Vector2Int pos = dataNodePositions[i];
            if (IsDataLike(gridManager.GetCellType(pos)))
            {
                gridManager.ResetCellColor(pos);
            }
        }

        // Yalnızca köprüye (düz/çapraz) komşu olup gerçekten köprü üzerinden geçebilecek taşları parlat
        activeDataNodes.Clear();
        for (int i = 0; i < dataNodePositions.Count; i++)
        {
            Vector2Int pos = dataNodePositions[i];
            if (IsDataNodeActive(pos))
            {
                List<Vector2Int> preview = CalculateDataPullPath(pos, out _, out _, out _);
                if (preview != null && preview.Count >= 2)
                {
                    activeDataNodes.Add(pos);
                }
            }
        }

        // BridgeNode rengini seçim durumuna göre güncelle
        if (gridManager.GetCellType(bridgePosition) == CellType.BridgeNode)
        {
            ApplyBridgeSelectionVisual(isBridgeSelected);
        }

        UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
        UpdateTargetVisualPosition();
        RefreshLockedOverlays();
        RefreshPillarMarkers();
        RefreshPortalMarkers();

        // Aktif DataNode varsa parlama animasyonunu başlat, yoksa durdur
        if (activeDataNodes.Count > 0 && !isAnimating && !isPuzzleCompleted)
        {
            StartActivePulse();
        }
        else
        {
            StopActivePulse();
        }

        // Süre bonusu taşı varsa hafif nefes/parlama animasyonunu sürdür
        if (timeBonusPositions.Count > 0 && !isPuzzleCompleted)
        {
            StartTimeBonusPulse();
        }
        else
        {
            StopTimeBonusPulse();
        }
    }

    private IEnumerator MoveBridgeRoutine(Vector2Int destinationPos, bool isPortalWarpStep = false)
    {
        if (!isPortalWarpStep)
        {
            OnPlayerBoardAction?.Invoke();
        }

        isAnimating = true;
        StopActivePulse();
        AudioFeedbackManager.Instance?.PlayBridgeMove();

        Vector2Int oldPos = bridgePosition;
        Vector3 startWorld = gridManager.GridToWorldPosition(oldPos);
        Vector3 endWorld = gridManager.GridToWorldPosition(destinationPos);
        bool collectedTimeBonus = gridManager.GetCellType(destinationPos) == CellType.TimeBonusNode;
        bool landedOnPortal = !isPortalWarpStep && hasPortalPair && (destinationPos == portalPosA || destinationPos == portalPosB);

        if (oldPos == bridgeOnPortalPos)
        {
            bridgeOnPortalPos = new Vector2Int(-1, -1);
        }
        RestoreUnderlyingEmptyOrPortal(oldPos);
        RefreshPortalMarkers();
        ShowMovingToken(startWorld, gridManager.GetColorForCellType(CellType.BridgeNode), gridManager.GetCustomSpriteForCellType(CellType.BridgeNode));

        float cellSize = gridManager.CellSize;
        float baseTokenScale = cellSize * 0.92f;
        float stepDuration = GetEffectiveStepDuration();
        float elapsed = 0f;
        while (elapsed < stepDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / stepDuration);
            float smoothT = 1f - (1f - t) * (1f - t);
            Vector3 currentPos = Vector3.Lerp(startWorld, endWorld, smoothT);

            // Hareket sırasında kısa scale-pop etkisi
            float arcPop = 1f + Mathf.Sin(t * Mathf.PI) * (bridgePopScaleMultiplier - 1f);
            movingTokenVisual.transform.position = currentPos;
            movingTokenVisual.transform.localScale = new Vector3(baseTokenScale * arcPop, baseTokenScale * arcPop, 1f);

            UpdateBridgeArrowsPosition(currentPos);
            if (bridgeArrowsVisual != null)
            {
                bridgeArrowsVisual.transform.localScale = new Vector3(arcPop, arcPop, 1f);
            }

            yield return null;
        }

        HideMovingToken();
        ResetBridgeArrowsScale();

        bridgePosition = destinationPos;
        if (collectedTimeBonus)
        {
            timeBonusPositions.Remove(destinationPos);
            StopTimeBonusPulse();
            ResetSingleCellScale(destinationPos);
        }
        if (hasPortalPair && (destinationPos == portalPosA || destinationPos == portalPosB))
        {
            bridgeOnPortalPos = destinationPos;
        }
        gridManager.SetCellType(bridgePosition, CellType.BridgeNode);

        // Portal karesine basıldıysa eşleştirilmiş açık portala ışınla
        if (landedOnPortal)
        {
            Vector2Int exitPortal = (destinationPos == portalPosA) ? portalPosB : portalPosA;
            Color portalTint = new Color(0.22f, 0.54f, 1.0f, 1f);
            if (gridManager.IsValidPosition(exitPortal) && gridManager.GetCellType(exitPortal) == CellType.PortalNode)
            {
                Vector3 entryWorld = gridManager.GridToWorldPosition(destinationPos);
                Vector3 exitWorld = gridManager.GridToWorldPosition(exitPortal);

                AudioFeedbackManager.Instance?.PlayPortal();
                BoomLockJuiceFX.Instance?.PlayRingPulse(entryWorld, portalTint, 1.75f, 0.30f);
                BoomLockJuiceFX.Instance?.PlayShardBurst(entryWorld, portalTint, 8);
                BoomLockJuiceFX.Instance?.PlayFloatingText(entryWorld, "IŞINLANDI!", portalTint);

                // Parlak giriş küçülmesi
                GameObject entryCellObj = gridManager.GetCellObject(destinationPos);
                float shrinkDuration = 0.10f;
                elapsed = 0f;
                while (elapsed < shrinkDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / shrinkDuration);
                    float s = Mathf.Lerp(1f, 0.25f, t);
                    if (entryCellObj != null) entryCellObj.transform.localScale = new Vector3(cellSize * s, cellSize * s, 1f);
                    if (bridgeArrowsVisual != null) bridgeArrowsVisual.transform.localScale = new Vector3(s, s, 1f);
                    yield return null;
                }

                if (entryCellObj != null) entryCellObj.transform.localScale = new Vector3(cellSize, cellSize, 1f);

                // Çıkış portalına taşı ve giriş portalını geri aç
                gridManager.SetCellType(destinationPos, CellType.PortalNode);
                bridgePosition = exitPortal;
                bridgeOnPortalPos = exitPortal;
                gridManager.SetCellType(exitPortal, CellType.BridgeNode);
                UpdateBridgeArrowsPosition(exitWorld);
                RefreshPortalMarkers();

                BoomLockJuiceFX.Instance?.PlayRingPulse(exitWorld, portalTint, 1.95f, 0.34f);
                BoomLockJuiceFX.Instance?.PlayShardBurst(exitWorld, portalTint, 8);

                // Parlak çıkış açılması
                GameObject exitCellObj = gridManager.GetCellObject(exitPortal);
                float popDuration = 0.12f;
                elapsed = 0f;
                while (elapsed < popDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / popDuration);
                    float s = Mathf.Lerp(0.30f, 1.0f, 1f - (1f - t) * (1f - t));
                    float bounce = s + Mathf.Sin(t * Mathf.PI) * 0.16f;
                    if (exitCellObj != null) exitCellObj.transform.localScale = new Vector3(cellSize * bounce, cellSize * bounce, 1f);
                    if (bridgeArrowsVisual != null) bridgeArrowsVisual.transform.localScale = new Vector3(bounce, bounce, 1f);
                    yield return null;
                }

                if (exitCellObj != null) exitCellObj.transform.localScale = new Vector3(cellSize, cellSize, 1f);
                ResetBridgeArrowsScale();
                OnPortalWarped?.Invoke();
            }
            else
            {
                BoomLockJuiceFX.Instance?.PlayRingPulse(gridManager.GridToWorldPosition(destinationPos), portalTint, 1.35f, 0.24f);
                OnHintMessage?.Invoke("ÇIKIŞ PORTALI DOLU!");
            }
        }

        isAnimating = false;
        RefreshVisualStates();
        OnBridgeMoved?.Invoke();
        PlayBridgePop(bridgePosition);
        // Süre bonusu varsa başarı titreşimi OnTimeBonusCollected üzerinden çalacağı için çakıştırma.
        if (!landedOnPortal && (!collectedTimeBonus || gameManager == null) && CanPlayHaptic())
        {
            HapticsManager.PlayMedium();
        }

        if (collectedTimeBonus)
        {
            Vector3 bonusWorld = gridManager.GridToWorldPosition(destinationPos);
            PlayTargetBurst(bonusWorld, timeBonusBurstColor);
            BoomLockJuiceFX.Instance?.PlayShardBurst(bonusWorld, timeBonusBurstColor, 8);
            BoomLockJuiceFX.Instance?.PlayRingPulse(bonusWorld, timeBonusBurstColor, 1.85f, 0.34f);
            BoomLockJuiceFX.Instance?.PlayFloatingText(bonusWorld, $"+{timeBonusSeconds:0} SN!", timeBonusBurstColor);
            OnTimeBonusCollected?.Invoke(destinationPos, timeBonusSeconds);

            if (timeBonusesSpawnedThisLevel < maxTimeBonusesThisLevel && dataNodePositions.Count >= 2 && !isPuzzleCompleted)
            {
                StartTimeBonusRespawnTimer();
            }
        }

        TryConsumeQueuedClick();
    }

    private IEnumerator PullDataNodeThroughBridgeRoutine(Vector2Int dataPos)
    {
        List<Vector2Int> pullPath = CalculateDataPullPath(dataPos, out bool reachesTarget, out bool swapWithBridge, out bool usedExtendedBridge);
        if (pullPath == null || pullPath.Count < 2)
        {
            PlayBridgePop(bridgePosition);
            AudioFeedbackManager.Instance?.PlayTap();
            OnHintMessage?.Invoke("ÖNCE KÖPRÜYÜ YAKLAŞTIR!");
            yield break;
        }

        OnPlayerBoardAction?.Invoke();
        isAnimating = true;
        StopActivePulse();

        CellType movingDataType = gridManager.GetCellType(dataPos);
        bool isLockedData = movingDataType == CellType.LockedDataNode;
        Color dataBaseColor = gridManager.GetColorForCellType(movingDataType);
        Sprite dataSprite = gridManager.GetCustomSpriteForCellType(movingDataType);

        if (swapWithBridge)
        {
            // 3'lü hiza yoksa veri taşı (normal veya kilitli) ve BridgeNode 1 adım yumuşak biçimde yer değiştirir
            Vector2Int oldBridgePos = bridgePosition;
            Vector3 dataWorld = gridManager.GridToWorldPosition(dataPos);
            Vector3 bridgeWorld = gridManager.GridToWorldPosition(oldBridgePos);
            Color bridgeBaseColor = gridManager.GetColorForCellType(CellType.BridgeNode);
            Sprite bridgeSprite = gridManager.GetCustomSpriteForCellType(CellType.BridgeNode);

            AudioFeedbackManager.Instance?.PlayBridgeMove();

            RestoreUnderlyingEmptyOrPortal(dataPos);
            gridManager.SetCellType(oldBridgePos, CellType.Empty);
            RefreshLockedOverlays();
            RefreshPortalMarkers();

            ShowMovingToken(dataWorld, dataBaseColor, dataSprite);
            ShowMovingBridge(bridgeWorld, bridgeBaseColor, bridgeSprite);

            float cellSize = gridManager != null ? gridManager.CellSize : 1f;
            float baseTokenScale = cellSize * 0.92f;
            float stepDuration = GetEffectiveStepDuration();
            float elapsed = 0f;

            while (elapsed < stepDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / stepDuration);
                float smoothT = 1f - (1f - t) * (1f - t);
                float arcPop = 1f + Mathf.Sin(t * Mathf.PI) * (bridgePopScaleMultiplier - 1f);

                movingTokenVisual.transform.position = Vector3.Lerp(dataWorld, bridgeWorld, smoothT);
                movingTokenVisual.transform.localScale = new Vector3(baseTokenScale * arcPop, baseTokenScale * arcPop, 1f);

                Vector3 bridgeCurrentPos = Vector3.Lerp(bridgeWorld, dataWorld, smoothT);
                if (movingBridgeVisual != null)
                {
                    movingBridgeVisual.transform.position = bridgeCurrentPos;
                    movingBridgeVisual.transform.localScale = new Vector3(baseTokenScale, baseTokenScale, 1f);
                }

                UpdateBridgeArrowsPosition(bridgeCurrentPos);
                if (bridgeArrowsVisual != null)
                {
                    bridgeArrowsVisual.transform.localScale = new Vector3(arcPop, arcPop, 1f);
                }

                yield return null;
            }

            HideMovingToken();
            ResetBridgeArrowsScale();

            bridgePosition = dataPos;
            bridgeOnPortalPos = (hasPortalPair && (dataPos == portalPosA || dataPos == portalPosB))
                ? dataPos
                : new Vector2Int(-1, -1);

            UpdateDataNodePosition(dataPos, oldBridgePos);
            gridManager.SetCellType(oldBridgePos, movingDataType);
            gridManager.SetCellType(bridgePosition, CellType.BridgeNode);
        }
        else if (reachesTarget && isLockedData)
        {
            // Buzul kabuklu taş köprüye çarpar, kabuğu kırılır ve normal DataNode olarak yerine seker
            Vector3 dataWorld = gridManager.GridToWorldPosition(dataPos);
            Vector3 bridgeWorld = gridManager.GridToWorldPosition(bridgePosition);
            Color iceTint = new Color(0.65f, 0.90f, 1f, 1f);

            RestoreUnderlyingEmptyOrPortal(dataPos);
            RefreshLockedOverlays();
            ShowMovingToken(dataWorld, dataBaseColor, dataSprite);

            float hitDuration = GetEffectiveStepDuration() * 0.72f;
            float elapsed = 0f;
            while (elapsed < hitDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / hitDuration);
                float easeT = t * t;
                movingTokenVisual.transform.position = Vector3.Lerp(dataWorld, bridgeWorld, easeT);
                yield return null;
            }

            // Çarpma ve kabuk kırılma anı
            AudioFeedbackManager.Instance?.PlayCrack();
            BoomLockJuiceFX.Instance?.PlayShardBurst(dataWorld, iceTint, 10);
            BoomLockJuiceFX.Instance?.PlayRingPulse(dataWorld, iceTint, 1.85f, 0.34f);
            BoomLockJuiceFX.Instance?.PlayCameraPunch(0.055f, 0.14f);
            BoomLockJuiceFX.Instance?.PlayFloatingText(dataWorld, "KABUK KIRILDI!", iceTint);
            PlayBridgePop(bridgePosition);

            // Normal DataNode görünümüne geçip güvenli, ulaşılabilir ve biraz uzak bir kareye ışınlan
            Vector2Int destPos = ChooseSafeCrackedTeleportCell(dataPos);
            Vector3 destWorld = gridManager.GridToWorldPosition(destPos);
            Color normalDataColor = gridManager.GetColorForCellType(CellType.DataNode);
            Sprite normalDataSprite = gridManager.GetCustomSpriteForCellType(CellType.DataNode);

            if (destPos != dataPos)
            {
                // Önce köprüde küçülerek kaybol, sonra hedef karede parlayıp büyü
                ShowMovingToken(bridgeWorld, normalDataColor, normalDataSprite, 1.10f);
                float shrinkDur = GetEffectiveStepDuration() * 0.40f;
                elapsed = 0f;
                Vector3 baseScale = movingTokenVisual != null ? movingTokenVisual.transform.localScale : Vector3.one;
                while (elapsed < shrinkDur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / shrinkDur);
                    if (movingTokenVisual != null)
                    {
                        movingTokenVisual.transform.localScale = Vector3.Lerp(baseScale, Vector3.zero, t * t);
                    }
                    yield return null;
                }

                AudioFeedbackManager.Instance?.PlayPortal();
                BoomLockJuiceFX.Instance?.PlayRingPulse(destWorld, normalDataColor, 1.75f, 0.30f);
                BoomLockJuiceFX.Instance?.PlayShardBurst(destWorld, normalDataColor, 6);

                ShowMovingToken(destWorld, normalDataColor, normalDataSprite, 0.25f);
                float popDur = GetEffectiveStepDuration() * 0.48f;
                elapsed = 0f;
                Vector3 targetScale = movingTokenVisual != null ? movingTokenVisual.transform.localScale * 4f : Vector3.one;
                while (elapsed < popDur)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / popDur);
                    float inv = 1f - t;
                    float easeOut = 1f - (inv * inv * inv);
                    if (movingTokenVisual != null)
                    {
                        movingTokenVisual.transform.localScale = Vector3.LerpUnclamped(targetScale * 0.22f, targetScale, easeOut);
                    }
                    yield return null;
                }

                UpdateDataNodePosition(dataPos, destPos);
            }
            else
            {
                ShowMovingToken(bridgeWorld, normalDataColor, normalDataSprite, 1.08f);
                float bounceDuration = GetEffectiveStepDuration() * 0.68f;
                elapsed = 0f;
                while (elapsed < bounceDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / bounceDuration);
                    float smoothT = 1f - (1f - t) * (1f - t);
                    movingTokenVisual.transform.position = Vector3.Lerp(bridgeWorld, dataWorld, smoothT);
                    yield return null;
                }
            }

            HideMovingToken();
            gridManager.SetCellType(destPos, CellType.DataNode);
            OnLockedDataCracked?.Invoke(destPos);
        }
        else
        {
            // Başlangıç hücresini boşalt (portal ise geri koy) ve hareket eden DataNode görselini göster
            RestoreUnderlyingEmptyOrPortal(dataPos);
            RefreshPortalMarkers();
            ShowMovingToken(gridManager.GridToWorldPosition(dataPos), dataBaseColor, dataSprite);

            float legDuration = GetEffectiveStepDuration() * 0.85f;
            for (int i = 0; i < pullPath.Count - 1; i++)
            {
                Vector3 fromWorld = gridManager.GridToWorldPosition(pullPath[i]);
                Vector3 toWorld = gridManager.GridToWorldPosition(pullPath[i + 1]);
                float elapsed = 0f;

                while (elapsed < legDuration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / legDuration);
                    float smoothT = 1f - (1f - t) * (1f - t);
                    movingTokenVisual.transform.position = Vector3.Lerp(fromWorld, toWorld, smoothT);
                    yield return null;
                }

                movingTokenVisual.transform.position = toWorld;
            }

            HideMovingToken();

            if (reachesTarget)
            {
                // DataNode merkeze (TargetNode) ulaştı ve imha edildi
                Vector3 targetWorld = gridManager.GridToWorldPosition(targetPosition);
                dataNodePositions.Remove(dataPos);
                gridManager.SetCellType(targetPosition, CellType.TargetNode);
                PlayTargetBurst(targetWorld, dataBaseColor);
                PlayTargetCellPop();
                OnDataNodeDestroyed?.Invoke(targetPosition, dataNodePositions.Count, usedExtendedBridge);

                string popText = "İMHA!";
                if (gameManager != null && gameManager.LastScoreGained > 0)
                {
                    popText = gameManager.CurrentCombo > 1
                        ? $"x{gameManager.CurrentCombo} +{gameManager.LastScoreGained}"
                        : $"+{gameManager.LastScoreGained}";
                }
                BoomLockJuiceFX.Instance?.PlayShardBurst(targetWorld, dataBaseColor, 10);
                BoomLockJuiceFX.Instance?.PlayRingPulse(targetWorld, dataBaseColor, 1.95f, 0.36f);
                BoomLockJuiceFX.Instance?.PlayCameraPunch(0.075f, 0.16f);
                BoomLockJuiceFX.Instance?.PlayFloatingText(targetWorld, popText, dataBaseColor);
            }
            else
            {
                // DataNode köprüden geçip hedef kareye yerleşti
                Vector2Int landingPos = pullPath[pullPath.Count - 1];
                UpdateDataNodePosition(dataPos, landingPos);
                gridManager.SetCellType(landingPos, movingDataType);
            }
        }

        isAnimating = false;

        if (swapWithBridge)
        {
            RefreshVisualStates();
            OnBridgeMoved?.Invoke();
            PlayBridgePop(bridgePosition);
            // Takas tamamlandığında orta şiddette tok yerleşim titreşimi ver.
            if (CanPlayHaptic())
            {
                HapticsManager.PlayMedium();
            }
        }
        else if (reachesTarget && isLockedData)
        {
            RefreshVisualStates();
        }
        else if (dataNodePositions.Count == 0)
        {
            isPuzzleCompleted = true;
            RefreshVisualStates();
            Debug.Log("BAĞLANTI TAMAMLANDI!");
            OnAllDataNodesDelivered?.Invoke();

            if (autoRestartOnComplete)
            {
                yield return new WaitForSeconds(0.8f);
                SetupPuzzle();
            }
        }
        else
        {
            RefreshVisualStates();
        }

        if (!isPuzzleCompleted)
        {
            TryConsumeQueuedClick();
        }
    }

    /// <summary>
    /// Test botunun aynı canlı yolu sorgulaması için CalculateDataPullPath sarmalayıcısı.
    /// </summary>
    public List<Vector2Int> PreviewPullPath(Vector2Int dataPos, out bool reachesTarget, out bool swapWithBridge)
    {
        return CalculateDataPullPath(dataPos, out reachesTarget, out swapWithBridge, out _);
    }

    /// <summary>
    /// Aktif bir DataNode, BridgeNode ile TargetNode'la tam 3'lü hizadaysa (düz veya çapraz:
    /// opposite == targetPosition) köprü üzerinden geçip imha edilir.
    /// Aksi hâlde (köprüye komşu diğer her durumda) parite kilidini önlemek için
    /// DataNode ile BridgeNode 1 adım yer değiştirir.
    /// </summary>
    private List<Vector2Int> CalculateDataPullPath(Vector2Int dataPos, out bool reachesTarget, out bool swapWithBridge, out bool usedExtendedBridge)
    {
        reachesTarget = false;
        swapWithBridge = false;
        usedExtendedBridge = false;

        // Köprüye komşu (düz veya çapraz) olmayan bir DataNode hareket edemez
        if (!AreEightWayAdjacent(dataPos, bridgePosition))
        {
            return null;
        }

        Vector2Int opposite = bridgePosition + (bridgePosition - dataPos);

        // 1. Durum: Data -> Bridge -> Target tam 3'lü hizadaysa (düz veya çapraz) merkeze fırlat ve imha et
        if (gridManager.IsValidPosition(opposite) && opposite == targetPosition)
        {
            reachesTarget = true;
            return new List<Vector2Int> { dataPos, bridgePosition, targetPosition };
        }

        // 2. Durum: 3'lü hiza yoksa DataNode ve BridgeNode 1 kare yer değiştirir
        swapWithBridge = true;
        return new List<Vector2Int> { dataPos, bridgePosition };
    }

    /// <summary>
    /// BridgeNode'un yalnızca Empty karelerden (HazardNode ve DataNode'lara çarpmadan)
    /// TargetNode'a ulaşıp ulaşamadığını BFS ile kontrol eder.
    /// </summary>
    private bool CanBridgeReachTargetWithoutData()
    {
        if (gridManager == null)
        {
            return false;
        }

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int> { bridgePosition };
        queue.Enqueue(bridgePosition);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int next = current + CardinalDirections[i];
                if (!gridManager.IsValidPosition(next) || visited.Contains(next))
                {
                    continue;
                }

                if (next == targetPosition)
                {
                    return true;
                }

                if (gridManager.GetCellType(next) != CellType.Empty)
                {
                    continue;
                }

                visited.Add(next);
                queue.Enqueue(next);
            }
        }

        return false;
    }

    /// <summary>
    /// Verilen kareden TargetNode'a HazardNode engellerini dolaşarak ulaşan en kısa BFS mesafesini döndürür.
    /// Ulaşılamazsa int.MaxValue döner.
    /// </summary>
    private int CalculateBfsDistanceToTarget(Vector2Int startPos)
    {
        if (gridManager == null || !gridManager.IsValidPosition(startPos))
        {
            return int.MaxValue;
        }

        if (startPos == targetPosition)
        {
            return 0;
        }

        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        Dictionary<Vector2Int, int> distances = new Dictionary<Vector2Int, int>();
        queue.Enqueue(startPos);
        distances[startPos] = 0;

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            int nextDist = distances[current] + 1;

            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int next = current + CardinalDirections[i];
                if (!gridManager.IsValidPosition(next) || distances.ContainsKey(next))
                {
                    continue;
                }

                if (next == targetPosition)
                {
                    return nextDist;
                }

                CellType nextType = gridManager.GetCellType(next);
                if (nextType == CellType.HazardNode || nextType == CellType.PillarNode)
                {
                    continue;
                }

                distances[next] = nextDist;
                queue.Enqueue(next);
            }
        }

        return int.MaxValue;
    }

    /// <summary>
    /// BFS ile BridgeNode'dan başlayıp yalnızca Block hücreleri üzerinden TargetNode'a giden en kısa yolu arar.
    /// </summary>
    private List<Vector2Int> FindBlockPathFromBridgeToTarget()
    {
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
        Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();

        queue.Enqueue(bridgePosition);
        visited.Add(bridgePosition);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            if (current == targetPosition)
            {
                List<Vector2Int> path = new List<Vector2Int>();
                Vector2Int step = targetPosition;
                path.Add(step);

                while (cameFrom.TryGetValue(step, out Vector2Int prev))
                {
                    step = prev;
                    path.Add(step);
                }

                path.Reverse();
                return path;
            }

            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int next = current + CardinalDirections[i];
                if (!gridManager.IsValidPosition(next) || visited.Contains(next))
                {
                    continue;
                }

                CellType type = gridManager.GetCellType(next);
                if (type != CellType.Block && type != CellType.TargetNode)
                {
                    continue;
                }

                visited.Add(next);
                cameFrom[next] = current;
                queue.Enqueue(next);
            }
        }

        return null;
    }

    private void SetBridgeSelected(bool selected)
    {
        isBridgeSelected = selected;
        ClearMoveHints();

        if (isBridgeSelected)
        {
            ShowMoveHints();
            ApplyBridgeSelectionVisual(true);
            PlayBridgePop(bridgePosition);
            AudioFeedbackManager.Instance?.PlayTap();
            // Köprü seçildiğinde veya sürüklemeye başlandığında tek seferlik hafif titreşim ver.
            if (CanPlayHaptic())
            {
                HapticsManager.PlayLight();
            }
        }
        else if (gridManager != null)
        {
            if (gridManager.GetCellType(bridgePosition) == CellType.BridgeNode)
            {
                ApplyBridgeSelectionVisual(false);
            }
            // Sürükleme sırasında duraklatma/bitiş olursa ok göstergesini köprü karesine geri oturt
            UpdateBridgeArrowsPosition(gridManager.GridToWorldPosition(bridgePosition));
        }
    }

    private void ApplyBridgeSelectionVisual(bool selected)
    {
        if (gridManager == null || gridManager.GetCellType(bridgePosition) != CellType.BridgeNode)
        {
            return;
        }

        // Özel 3D köprü sprite'ında sarı tonlama rengi çamurlaştırıp söndürdüğü için saf beyaz korunur
        if (gridManager.HasCustomSprite(CellType.BridgeNode))
        {
            gridManager.ResetCellColor(bridgePosition);
        }
        else
        {
            gridManager.SetCellColor(
                bridgePosition,
                selected ? bridgeSelectedColor : gridManager.GetColorForCellType(CellType.BridgeNode));
        }
    }

    private bool CanMoveBridgeTo(Vector2Int destinationPos)
    {
        if (gridManager == null || !gridManager.IsValidPosition(destinationPos))
        {
            return false;
        }

        if (destinationPos == bridgePosition)
        {
            return false;
        }

        CellType destType = gridManager.GetCellType(destinationPos);
        if (destType != CellType.Empty && destType != CellType.TimeBonusNode && destType != CellType.PortalNode)
        {
            return false;
        }

        if (onlyMoveToAdjacentCell && !AreOrthogonallyAdjacent(bridgePosition, destinationPos))
        {
            return false;
        }

        return true;
    }

    private void GetActiveMoveHintColors(out Color validTint, out Color hoverTint, out Color frameColor, out Color hoverFrameColor)
    {
        int biomeIndex = LevelProgressionData.GetBiomeForLevel(currentLevelIndex).index;
        bool isWarmBiome = biomeIndex == 4 || biomeIndex == 6; // Kemer Hattı, Prizma Zirve

        if (isWarmBiome)
        {
            validTint = new Color(0.56f, 0.96f, 0.80f, 1f);
            hoverTint = new Color(0.18f, 0.86f, 0.64f, 1f);
            frameColor = new Color(0.08f, 0.74f, 0.56f, 0.92f);
            hoverFrameColor = new Color(0.05f, 0.52f, 0.90f, 1.0f);
        }
        else
        {
            // Mavi, buzlu, mor ve yeşil bölgelerde maksimum tamamlayıcı kontrast: sıcak altın-kehribar
            validTint = new Color(1.00f, 0.86f, 0.44f, 1f);
            hoverTint = new Color(1.00f, 0.66f, 0.16f, 1f);
            frameColor = new Color(0.98f, 0.68f, 0.10f, 0.94f);
            hoverFrameColor = new Color(0.98f, 0.36f, 0.12f, 1.0f);
        }
    }

    private void ShowMoveHints()
    {
        ClearMoveHints();
        GetActiveMoveHintColors(out Color validTint, out _, out Color frameColor, out _);

        int poolIndex = 0;
        for (int x = 0; x < gridManager.Width; x++)
        {
            for (int y = 0; y < gridManager.Height; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                if (CanMoveBridgeTo(pos))
                {
                    gridManager.SetCellColor(pos, validTint);
                    highlightedHintCells.Add(pos);
                    ShowMoveHintFrameAt(poolIndex, pos, frameColor);
                    poolIndex++;
                }
            }
        }

        activeMoveHintFrameCount = poolIndex;
    }

    private void ShowMoveHintFrameAt(int poolIndex, Vector2Int pos, Color frameColor)
    {
        if (gridManager == null || sharedCellSprite == null)
        {
            return;
        }

        while (moveHintFramePool.Count <= poolIndex)
        {
            GameObject root = new GameObject($"MoveHintFrame_{moveHintFramePool.Count}");
            root.transform.SetParent(transform, false);
            // Birim uzayında oluşturup hücre boyutuna göre ölçekle (5x5 -> 7x7 geçişinde orantı korunur)
            CreateFrameShape(root.transform, 0.78f, 0.085f, frameColor, 0f, 5);
            SpriteRenderer[] edges = root.GetComponentsInChildren<SpriteRenderer>(true);
            root.SetActive(false);
            moveHintFramePool.Add(new MoveHintFrame
            {
                root = root,
                edges = edges,
                gridPos = new Vector2Int(-1, -1)
            });
        }

        MoveHintFrame frame = moveHintFramePool[poolIndex];
        float cellSize = gridManager.CellSize;
        frame.gridPos = pos;
        frame.root.transform.position = gridManager.GridToWorldPosition(pos);
        frame.root.transform.localScale = new Vector3(cellSize, cellSize, 1f);
        SetMoveHintFrameColor(frame, frameColor);
        frame.root.SetActive(true);
    }

    private void UpdateMoveHintFrameAppearance(Vector2Int pos, Color color, float scaleMultiplier)
    {
        if (gridManager == null)
        {
            return;
        }

        float cellSize = gridManager.CellSize * scaleMultiplier;
        for (int i = 0; i < activeMoveHintFrameCount && i < moveHintFramePool.Count; i++)
        {
            MoveHintFrame frame = moveHintFramePool[i];
            if (frame != null && frame.root != null && frame.root.activeSelf && frame.gridPos == pos)
            {
                SetMoveHintFrameColor(frame, color);
                frame.root.transform.localScale = new Vector3(cellSize, cellSize, 1f);
                return;
            }
        }
    }

    private static void SetMoveHintFrameColor(MoveHintFrame frame, Color color)
    {
        if (frame == null || frame.edges == null)
        {
            return;
        }

        for (int i = 0; i < frame.edges.Length; i++)
        {
            if (frame.edges[i] != null)
            {
                frame.edges[i].color = color;
            }
        }
    }

    private void HideAllMoveHintFrames()
    {
        for (int i = 0; i < moveHintFramePool.Count; i++)
        {
            MoveHintFrame frame = moveHintFramePool[i];
            if (frame != null && frame.root != null)
            {
                frame.root.SetActive(false);
                frame.gridPos = new Vector2Int(-1, -1);
            }
        }

        activeMoveHintFrameCount = 0;
    }

    private void ClearMoveHints()
    {
        HideAllMoveHintFrames();

        if (gridManager == null)
        {
            highlightedHintCells.Clear();
            return;
        }

        for (int i = 0; i < highlightedHintCells.Count; i++)
        {
            Vector2Int pos = highlightedHintCells[i];
            // Yalnızca hâlâ Empty, TimeBonusNode veya PortalNode olan karelerin rengini sıfırla (Block renklerine dokunma)
            CellType cellType = gridManager.GetCellType(pos);
            if (cellType == CellType.Empty || cellType == CellType.TimeBonusNode || cellType == CellType.PortalNode)
            {
                gridManager.ResetCellColor(pos);
            }
        }

        highlightedHintCells.Clear();
    }

    private void StartActivePulse()
    {
        if (activePulseCoroutine != null)
        {
            return;
        }

        activePulseCoroutine = StartCoroutine(PulseActiveDataNodesRoutine());
    }

    private void StopActivePulse()
    {
        if (activePulseCoroutine != null)
        {
            StopCoroutine(activePulseCoroutine);
            activePulseCoroutine = null;
        }

        ResetActiveDataNodeScales();
    }

    private void ResetActiveDataNodeScales()
    {
        if (gridManager == null)
        {
            return;
        }

        float baseCellScale = gridManager.CellSize;
        for (int i = 0; i < dataNodePositions.Count; i++)
        {
            Vector2Int pos = dataNodePositions[i];
            if (pos == lastPoppedBridgeCell)
            {
                continue;
            }

            if (IsDataLike(gridManager.GetCellType(pos)))
            {
                GameObject cellObj = gridManager.GetCellObject(pos);
                if (cellObj != null)
                {
                    cellObj.transform.localScale = new Vector3(baseCellScale, baseCellScale, 1f);
                }
            }
        }
    }

    private IEnumerator PulseActiveDataNodesRoutine()
    {
        bool hasCustomDataSprite = gridManager.HasCustomSprite(CellType.DataNode);
        Color baseDataColor = gridManager.GetColorForCellType(CellType.DataNode);
        Color glowDataColor = activeDataGlowColor;

        bool hasCustomLockedSprite = gridManager.HasCustomSprite(CellType.LockedDataNode);
        Color baseLockedColor = gridManager.GetColorForCellType(CellType.LockedDataNode);
        Color glowLockedColor = new Color(0.84f, 0.97f, 1.0f, 1f);

        float baseCellScale = gridManager.CellSize;

        while (activeDataNodes.Count > 0 && !isAnimating && !isPuzzleCompleted)
        {
            float pulse = (Mathf.Sin(Time.time * activeDataPulseSpeed) + 1f) * 0.5f;
            float scaleFactor = 1f + pulse * 0.055f;
            Vector3 pulsedScale = new Vector3(baseCellScale * scaleFactor, baseCellScale * scaleFactor, 1f);
            Color currentDataColor = Color.Lerp(baseDataColor, glowDataColor, pulse);
            Color currentLockedColor = Color.Lerp(baseLockedColor, glowLockedColor, pulse);

            for (int i = 0; i < activeDataNodes.Count; i++)
            {
                Vector2Int pos = activeDataNodes[i];
                if (isDraggingData && pos == dragOriginCell)
                {
                    continue;
                }

                CellType type = gridManager.GetCellType(pos);
                if (type == CellType.DataNode)
                {
                    // Özel 3D sprite'ları renk karartmasıyla söndürmeden temiz ölçek nefesiyle vurgula
                    if (hasCustomDataSprite)
                    {
                        GameObject cellObj = gridManager.GetCellObject(pos);
                        if (cellObj != null)
                        {
                            cellObj.transform.localScale = pulsedScale;
                        }
                    }
                    else
                    {
                        gridManager.SetCellColor(pos, currentDataColor);
                    }
                }
                else if (type == CellType.LockedDataNode)
                {
                    if (hasCustomLockedSprite)
                    {
                        GameObject cellObj = gridManager.GetCellObject(pos);
                        if (cellObj != null)
                        {
                            cellObj.transform.localScale = pulsedScale;
                        }
                    }
                    else
                    {
                        gridManager.SetCellColor(pos, currentLockedColor);
                    }
                }
            }

            yield return null;
        }

        ResetActiveDataNodeScales();
        activePulseCoroutine = null;
    }

    private void AttachCellPointerHandlers()
    {
        for (int x = 0; x < gridManager.Width; x++)
        {
            for (int y = 0; y < gridManager.Height; y++)
            {
                GameObject cellObj = gridManager.GetCellObject(x, y);
                if (cellObj == null)
                {
                    continue;
                }

                if (!cellObj.TryGetComponent(out BoxCollider2D boxCollider))
                {
                    boxCollider = cellObj.AddComponent<BoxCollider2D>();
                }

                boxCollider.size = Vector2.one;
                boxCollider.offset = Vector2.zero;

                if (!cellObj.TryGetComponent(out GridCellPointerHandler handler))
                {
                    handler = cellObj.AddComponent<GridCellPointerHandler>();
                }

                handler.Initialize(new Vector2Int(x, y), this);
            }
        }
    }

    /// <summary>
    /// BridgeNode üzerindeki 4 yönlü okları, TargetNode merkez simgesini ve hareketli taş önizlemesini oluşturur.
    /// </summary>
    private void CreateReusableVisualIndicators()
    {
        SpriteRenderer sampleRenderer = gridManager.GetCellRenderer(0, 0);
        if (sampleRenderer != null)
        {
            sharedCellSprite = sampleRenderer.sprite;
            sharedCellMaterial = sampleRenderer.sharedMaterial;
        }

        float cellSize = gridManager.CellSize;

        bool hasCustomBridge = gridManager.HasCustomSprite(CellType.BridgeNode);
        bool hasCustomTarget = gridManager.HasCustomSprite(CellType.TargetNode);

        // 1. BridgeNode için 4 yönlü ok göstergesi
        if (bridgeArrowsVisual == null)
        {
            bridgeArrowsVisual = new GameObject("BridgeArrowsVisual");
            bridgeArrowsVisual.transform.SetParent(transform, false);

            CreateArrowTip(bridgeArrowsVisual.transform, "Arrow_Up", new Vector3(0f, cellSize * 0.30f, 0f), 45f, cellSize * 0.18f);
            CreateArrowTip(bridgeArrowsVisual.transform, "Arrow_Down", new Vector3(0f, -cellSize * 0.30f, 0f), 45f, cellSize * 0.18f);
            CreateArrowTip(bridgeArrowsVisual.transform, "Arrow_Left", new Vector3(-cellSize * 0.30f, 0f, 0f), 45f, cellSize * 0.18f);
            CreateArrowTip(bridgeArrowsVisual.transform, "Arrow_Right", new Vector3(cellSize * 0.30f, 0f, 0f), 45f, cellSize * 0.18f);

            // Orta çapraz bağlantı çizgileri
            CreateBar(bridgeArrowsVisual.transform, "Cross_H", new Vector3(cellSize * 0.56f, cellSize * 0.10f, 1f));
            CreateBar(bridgeArrowsVisual.transform, "Cross_V", new Vector3(cellSize * 0.10f, cellSize * 0.56f, 1f));
        }

        // Özel Blender sprite'ı okları zaten içeriyorsa kodla çizilen beyaz okları gizle
        bridgeArrowsVisual.SetActive(!hasCustomBridge);

        // 2. TargetNode için merkez çekirdek göstergesi
        if (targetCoreVisual == null)
        {
            targetCoreVisual = new GameObject("TargetCoreVisual");
            targetCoreVisual.transform.SetParent(transform, false);
            targetCoreVisual.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            targetCoreVisual.transform.localScale = new Vector3(cellSize * 0.42f, cellSize * 0.42f, 1f);

            SpriteRenderer coreRenderer = targetCoreVisual.AddComponent<SpriteRenderer>();
            coreRenderer.sprite = sharedCellSprite;
            coreRenderer.sharedMaterial = sharedCellMaterial;
            coreRenderer.color = new Color(0.92f, 1f, 0.96f, 0.92f);
            coreRenderer.sortingOrder = 5;
        }

        targetCoreVisual.SetActive(!hasCustomTarget);

        // 3. Animasyon sırasında yeniden kullanılan hareketli taş nesneleri
        if (movingTokenVisual == null)
        {
            movingTokenVisual = new GameObject("MovingTokenVisual");
            movingTokenVisual.transform.SetParent(transform, false);
            movingTokenVisual.transform.localScale = new Vector3(cellSize * 0.92f, cellSize * 0.92f, 1f);

            movingTokenRenderer = movingTokenVisual.AddComponent<SpriteRenderer>();
            movingTokenRenderer.sprite = sharedCellSprite;
            movingTokenRenderer.sharedMaterial = sharedCellMaterial;
            movingTokenRenderer.sortingOrder = 10;

            movingTokenVisual.SetActive(false);
        }

        if (movingBridgeVisual == null)
        {
            movingBridgeVisual = new GameObject("MovingBridgeVisual");
            movingBridgeVisual.transform.SetParent(transform, false);
            movingBridgeVisual.transform.localScale = new Vector3(cellSize * 0.92f, cellSize * 0.92f, 1f);

            movingBridgeRenderer = movingBridgeVisual.AddComponent<SpriteRenderer>();
            movingBridgeRenderer.sprite = sharedCellSprite;
            movingBridgeRenderer.sharedMaterial = sharedCellMaterial;
            movingBridgeRenderer.sortingOrder = 9;

            movingBridgeVisual.SetActive(false);
        }

        // 4. DataNode imha edildiğinde merkezde genişleyen halka/parlama efekti
        if (burstRingVisual == null)
        {
            burstRingVisual = new GameObject("TargetBurstVisual");
            burstRingVisual.transform.SetParent(transform, false);
            burstRingVisual.transform.rotation = Quaternion.Euler(0f, 0f, 45f);
            burstRingRenderer = burstRingVisual.AddComponent<SpriteRenderer>();
            burstRingRenderer.sprite = sharedCellSprite;
            burstRingRenderer.sharedMaterial = sharedCellMaterial;
            burstRingRenderer.sortingOrder = 9;
            burstRingVisual.SetActive(false);
        }
    }

    private void EnsureInitializedForLevelSetup()
    {
        if (sharedCellSprite == null)
        {
            AttachCellPointerHandlers();
            CreateReusableVisualIndicators();
        }
    }

    private void ClearEntireBoard()
    {
        for (int x = 0; x < gridManager.Width; x++)
        {
            for (int y = 0; y < gridManager.Height; y++)
            {
                gridManager.SetCellType(x, y, CellType.Empty);
            }
        }
    }

    private List<Vector2Int> CollectOuterCandidateCells()
    {
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int x = 0; x < gridManager.Width; x++)
        {
            for (int y = 0; y < gridManager.Height; y++)
            {
                Vector2Int pos = new Vector2Int(x, y);
                if (pos == targetPosition || pos == bridgePosition)
                {
                    continue;
                }

                // TargetNode'a en az 2 uzaklıkta olsun ki doğrudan yanında başlamasın
                if (ManhattanDistance(pos, targetPosition) >= 2)
                {
                    candidates.Add(pos);
                }
            }
        }

        return candidates;
    }

    private void ShuffleList(List<Vector2Int> list, System.Random rng = null)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = rng != null ? rng.Next(0, i + 1) : UnityEngine.Random.Range(0, i + 1);
            Vector2Int temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    private void TriggerPillarFeedback(Vector2Int pillarPos)
    {
        AudioFeedbackManager.Instance?.PlayTap();
        if (CanPlayHaptic())
        {
            HapticsManager.PlayLight();
        }
        Vector3 worldPos = gridManager.GridToWorldPosition(pillarPos);
        BoomLockJuiceFX.Instance?.PlayRingPulse(worldPos, gridManager.GetColorForCellType(CellType.PillarNode), 1.35f, 0.24f);
        OnHintMessage?.Invoke("SAĞLAM SÜTUN!");
    }

    private void TriggerHazardFeedback(Vector2Int hazardPos)
    {
        if (Time.unscaledTime < nextHazardTriggerTime)
        {
            return;
        }

        nextHazardTriggerTime = Time.unscaledTime + hazardTriggerCooldown;
        OnPlayerBoardAction?.Invoke();
        AudioFeedbackManager.Instance?.PlayHazardHit();
        Vector3 worldPos = gridManager.GridToWorldPosition(hazardPos);
        float penalty = LevelProgressionData.GetConfig(currentLevelIndex).hazardPenalty;
        PlayTargetBurst(worldPos, hazardFlashColor);
        BoomLockJuiceFX.Instance?.PlayCameraPunch(0.09f, 0.18f);
        BoomLockJuiceFX.Instance?.PlayRingPulse(worldPos, hazardFlashColor, 1.65f, 0.30f);
        BoomLockJuiceFX.Instance?.PlayFloatingText(worldPos, $"-{penalty:0} SN", hazardFlashColor);

        if (hazardFeedbackCoroutine != null)
        {
            StopCoroutine(hazardFeedbackCoroutine);
            ResetHazardVisualState();
        }

        hazardFeedbackCoroutine = StartCoroutine(HazardFeedbackRoutine(hazardPos));
        OnHazardTriggered?.Invoke();
    }

    private IEnumerator HazardFeedbackRoutine(Vector2Int hazardPos)
    {
        lastHazardPos = hazardPos;
        lastHazardMarkerIndex = hazardNodePositions.IndexOf(hazardPos);

        GameObject cellObj = gridManager != null ? gridManager.GetCellObject(hazardPos) : null;
        GameObject markerObj = (lastHazardMarkerIndex >= 0 && lastHazardMarkerIndex < hazardMarkerPool.Count)
            ? hazardMarkerPool[lastHazardMarkerIndex]
            : null;

        Vector3 baseWorldPos = gridManager != null ? gridManager.GridToWorldPosition(hazardPos) : Vector3.zero;
        float baseCellScale = gridManager != null ? gridManager.CellSize : 1f;

        if (gridManager != null)
        {
            gridManager.SetCellColor(hazardPos, hazardFlashColor);
        }

        float elapsed = 0f;
        while (elapsed < hazardShakeDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / hazardShakeDuration);
            float damping = 1f - t;
            float offsetX = Mathf.Sin(t * Mathf.PI * 6f) * hazardShakeAmplitude * damping;
            float pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.16f * damping;

            Vector3 shakenPos = new Vector3(baseWorldPos.x + offsetX, baseWorldPos.y, baseWorldPos.z);

            if (cellObj != null)
            {
                cellObj.transform.position = shakenPos;
                cellObj.transform.localScale = new Vector3(baseCellScale * pop, baseCellScale * pop, 1f);
            }

            if (markerObj != null && markerObj.activeSelf)
            {
                markerObj.transform.position = shakenPos;
                markerObj.transform.localScale = new Vector3(pop, pop, 1f);
            }

            yield return null;
        }

        ResetHazardVisualState();
        hazardFeedbackCoroutine = null;
    }

    private void ResetHazardVisualState()
    {
        if (gridManager != null && gridManager.IsValidPosition(lastHazardPos))
        {
            Vector3 baseWorldPos = gridManager.GridToWorldPosition(lastHazardPos);
            float baseCellScale = gridManager.CellSize;

            GameObject cellObj = gridManager.GetCellObject(lastHazardPos);
            if (cellObj != null)
            {
                cellObj.transform.position = baseWorldPos;
                cellObj.transform.localScale = new Vector3(baseCellScale, baseCellScale, 1f);
            }

            if (gridManager.GetCellType(lastHazardPos) == CellType.HazardNode)
            {
                gridManager.ResetCellColor(lastHazardPos);
            }

            if (lastHazardMarkerIndex >= 0 && lastHazardMarkerIndex < hazardMarkerPool.Count)
            {
                GameObject markerObj = hazardMarkerPool[lastHazardMarkerIndex];
                if (markerObj != null)
                {
                    markerObj.transform.position = baseWorldPos;
                    markerObj.transform.localScale = Vector3.one;
                }
            }
        }

        lastHazardPos = new Vector2Int(-1, -1);
        lastHazardMarkerIndex = -1;
    }

    private void PlayBridgePop(Vector2Int bridgeCellPos)
    {
        if (bridgePopCoroutine != null)
        {
            StopCoroutine(bridgePopCoroutine);
            ResetBridgePopVisualState();
        }

        bridgePopCoroutine = StartCoroutine(BridgePopRoutine(bridgeCellPos));
    }

    private IEnumerator BridgePopRoutine(Vector2Int bridgeCellPos)
    {
        lastPoppedBridgeCell = bridgeCellPos;
        GameObject cellObj = gridManager != null ? gridManager.GetCellObject(bridgeCellPos) : null;
        float baseCellScale = gridManager != null ? gridManager.CellSize : 1f;

        float elapsed = 0f;
        while (elapsed < bridgePopDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / bridgePopDuration);
            float pop = 1f + Mathf.Sin(t * Mathf.PI) * (bridgePopScaleMultiplier - 1f);

            if (cellObj != null)
            {
                cellObj.transform.localScale = new Vector3(baseCellScale * pop, baseCellScale * pop, 1f);
            }

            if (bridgeArrowsVisual != null)
            {
                bridgeArrowsVisual.transform.localScale = new Vector3(pop, pop, 1f);
            }

            yield return null;
        }

        ResetBridgePopVisualState();
        bridgePopCoroutine = null;
    }

    private void ResetBridgePopVisualState()
    {
        if (gridManager != null && gridManager.IsValidPosition(lastPoppedBridgeCell))
        {
            GameObject cellObj = gridManager.GetCellObject(lastPoppedBridgeCell);
            if (cellObj != null)
            {
                float baseCellScale = gridManager.CellSize;
                cellObj.transform.localScale = new Vector3(baseCellScale, baseCellScale, 1f);
            }
        }

        ResetBridgeArrowsScale();
        lastPoppedBridgeCell = new Vector2Int(-1, -1);
    }

    private void PlayTargetCellPop()
    {
        if (targetPopCoroutine != null)
        {
            StopCoroutine(targetPopCoroutine);
            ResetTargetCellScale();
        }

        targetPopCoroutine = StartCoroutine(TargetCellPopRoutine());
    }

    private IEnumerator TargetCellPopRoutine()
    {
        GameObject cellObj = gridManager != null ? gridManager.GetCellObject(targetPosition) : null;
        float baseCellScale = gridManager != null ? gridManager.CellSize : 1f;
        float duration = 0.20f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.20f;

            if (cellObj != null)
            {
                cellObj.transform.localScale = new Vector3(baseCellScale * pop, baseCellScale * pop, 1f);
            }

            yield return null;
        }

        ResetTargetCellScale();
        targetPopCoroutine = null;
    }

    private void ResetTargetCellScale()
    {
        if (gridManager != null && gridManager.IsValidPosition(targetPosition))
        {
            GameObject cellObj = gridManager.GetCellObject(targetPosition);
            if (cellObj != null)
            {
                float baseCellScale = gridManager.CellSize;
                cellObj.transform.localScale = new Vector3(baseCellScale, baseCellScale, 1f);
            }
        }
    }

    private void ResetBridgeArrowsScale()
    {
        if (bridgeArrowsVisual != null)
        {
            bridgeArrowsVisual.transform.localScale = Vector3.one;
        }
    }

    private void StopAllFeedbackCoroutines()
    {
        if (burstCoroutine != null)
        {
            StopCoroutine(burstCoroutine);
            burstCoroutine = null;
            if (burstRingVisual != null)
            {
                burstRingVisual.SetActive(false);
            }
        }

        if (bridgePopCoroutine != null)
        {
            StopCoroutine(bridgePopCoroutine);
            bridgePopCoroutine = null;
        }
        ResetBridgePopVisualState();

        if (targetPopCoroutine != null)
        {
            StopCoroutine(targetPopCoroutine);
            targetPopCoroutine = null;
        }
        ResetTargetCellScale();

        if (hazardFeedbackCoroutine != null)
        {
            StopCoroutine(hazardFeedbackCoroutine);
            hazardFeedbackCoroutine = null;
        }
        ResetHazardVisualState();

        if (targetCoreVisual != null && gridManager != null)
        {
            float cellSize = gridManager.CellSize;
            targetCoreVisual.transform.localScale = new Vector3(cellSize * 0.42f, cellSize * 0.42f, 1f);
        }
    }

    private Vector2Int ChooseSafeBridgePosition(Vector2Int safeTargetPos)
    {
        Vector2Int[] preferredOffsets =
        {
            Vector2Int.left,
            Vector2Int.right,
            Vector2Int.down,
            Vector2Int.up
        };

        for (int i = 0; i < preferredOffsets.Length; i++)
        {
            Vector2Int candidate = safeTargetPos + preferredOffsets[i];
            if (gridManager.IsValidPosition(candidate) && candidate != safeTargetPos)
            {
                return candidate;
            }
        }

        return safeTargetPos;
    }

    private void PlayTargetBurst(Vector3 worldPos, Color color)
    {
        if (burstRingVisual == null || burstRingRenderer == null)
        {
            return;
        }

        if (burstCoroutine != null)
        {
            StopCoroutine(burstCoroutine);
        }

        burstCoroutine = StartCoroutine(TargetBurstRoutine(worldPos, color));
    }

    private IEnumerator TargetBurstRoutine(Vector3 worldPos, Color color)
    {
        float cellSize = gridManager != null ? gridManager.CellSize : 1f;
        float duration = 0.32f;
        float elapsed = 0f;
        bool isAtTargetCenter = gridManager != null
            && (worldPos - gridManager.GridToWorldPosition(targetPosition)).sqrMagnitude < 0.0001f;

        burstRingVisual.transform.position = worldPos;
        burstRingVisual.SetActive(true);

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float scale = Mathf.Lerp(cellSize * 0.45f, cellSize * 1.65f, 1f - (1f - t) * (1f - t));
            burstRingVisual.transform.localScale = new Vector3(scale, scale, 1f);

            Color c = color;
            c.a = Mathf.Lerp(0.95f, 0f, t);
            burstRingRenderer.color = c;

            if (targetCoreVisual != null && isAtTargetCenter)
            {
                float corePulse = Mathf.Lerp(cellSize * 0.68f, cellSize * 0.42f, t);
                targetCoreVisual.transform.localScale = new Vector3(corePulse, corePulse, 1f);
            }

            yield return null;
        }

        burstRingVisual.SetActive(false);
        if (targetCoreVisual != null)
        {
            targetCoreVisual.transform.localScale = new Vector3(cellSize * 0.42f, cellSize * 0.42f, 1f);
        }

        burstCoroutine = null;
    }

    private void ShowHazardMarkerAt(int index, Vector2Int gridPos)
    {
        // Özel Blender HazardNode sprite'ı X işaretini zaten içeriyorsa ekstra çizim yapma
        if (gridManager != null && gridManager.HasCustomSprite(CellType.HazardNode))
        {
            return;
        }
        while (hazardMarkerPool.Count <= index)
        {
            float cellSize = gridManager.CellSize;
            GameObject marker = new GameObject($"HazardMarker_{hazardMarkerPool.Count}");
            marker.transform.SetParent(transform, false);

            CreateDiagonalBar(marker.transform, "Bar_A", 45f, cellSize * 0.55f, cellSize * 0.12f);
            CreateDiagonalBar(marker.transform, "Bar_B", -45f, cellSize * 0.55f, cellSize * 0.12f);

            marker.SetActive(false);
            hazardMarkerPool.Add(marker);
        }

        GameObject activeMarker = hazardMarkerPool[index];
        activeMarker.transform.position = gridManager.GridToWorldPosition(gridPos);
        activeMarker.transform.localScale = Vector3.one;
        activeMarker.SetActive(true);
    }

    /// <summary>
    /// Kabuğu kırılan LockedDataNode için köşeden uzak, tuzaksız, ulaşılabilir ve
    /// eski konumundan en az 2 adım uzakta güvenli bir boş kare seçer.
    /// </summary>
    private Vector2Int ChooseSafeCrackedTeleportCell(Vector2Int originPos)
    {
        if (gridManager == null)
        {
            return originPos;
        }

        int width = gridManager.Width;
        int height = gridManager.Height;
        bool InBounds(Vector2Int p) => p.x >= 0 && p.x < width && p.y >= 0 && p.y < height;

        // Köprüden engelleri aşmadan ulaşılabilen kareleri bul (BFS)
        HashSet<Vector2Int> reachable = new HashSet<Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(bridgePosition);
        reachable.Add(bridgePosition);

        while (queue.Count > 0)
        {
            Vector2Int cur = queue.Dequeue();
            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int next = cur + CardinalDirections[i];
                if (!InBounds(next) || reachable.Contains(next) || next == targetPosition)
                {
                    continue;
                }

                CellType t = gridManager.GetCellType(next);
                if (t == CellType.HazardNode || t == CellType.PillarNode)
                {
                    continue;
                }

                reachable.Add(next);
                queue.Enqueue(next);
            }
        }

        List<Vector2Int> preferred = new List<Vector2Int>();
        List<Vector2Int> fallbackSafe = new List<Vector2Int>();

        foreach (Vector2Int p in reachable)
        {
            if (p == originPos || p == bridgePosition || p == targetPosition)
            {
                continue;
            }

            if (gridManager.GetCellType(p) != CellType.Empty)
            {
                continue;
            }

            if (hasPortalPair && (p == portalPosA || p == portalPosB))
            {
                continue;
            }

            if (IsCornerCell(p, width, height))
            {
                continue;
            }

            int blockedAround = 0;
            for (int i = 0; i < EightDirections.Length; i++)
            {
                Vector2Int n = p + EightDirections[i];
                if (!InBounds(n))
                {
                    blockedAround++;
                    continue;
                }

                CellType nt = gridManager.GetCellType(n);
                if (nt == CellType.HazardNode || nt == CellType.PillarNode)
                {
                    blockedAround++;
                }
            }

            if (blockedAround >= 5)
            {
                continue;
            }

            fallbackSafe.Add(p);
            int distOrigin = ManhattanDistance(p, originPos);
            int distBridge = ManhattanDistance(p, bridgePosition);
            if (distOrigin >= 2 && distBridge >= 2)
            {
                preferred.Add(p);
            }
        }

        List<Vector2Int> pool = preferred.Count > 0 ? preferred : fallbackSafe;
        if (pool.Count == 0)
        {
            return originPos;
        }

        return pool[UnityEngine.Random.Range(0, pool.Count)];
    }

    private void HideAllHazardMarkers()
    {
        for (int i = 0; i < hazardMarkerPool.Count; i++)
        {
            if (hazardMarkerPool[i] != null)
            {
                hazardMarkerPool[i].transform.localScale = Vector3.one;
                hazardMarkerPool[i].SetActive(false);
            }
        }
    }

    private void HideAllSpecialMarkers()
    {
        for (int i = 0; i < lockedOverlayPool.Count; i++)
        {
            if (lockedOverlayPool[i] != null) lockedOverlayPool[i].SetActive(false);
        }

        for (int i = 0; i < pillarMarkerPool.Count; i++)
        {
            if (pillarMarkerPool[i] != null) pillarMarkerPool[i].SetActive(false);
        }

        for (int i = 0; i < portalMarkerPool.Length; i++)
        {
            if (portalMarkerPool[i] != null) portalMarkerPool[i].SetActive(false);
        }
    }

    private void RefreshLockedOverlays()
    {
        for (int i = 0; i < lockedOverlayPool.Count; i++)
        {
            if (lockedOverlayPool[i] != null) lockedOverlayPool[i].SetActive(false);
        }

        if (gridManager == null || sharedCellSprite == null || gridManager.HasCustomSprite(CellType.LockedDataNode))
        {
            return;
        }

        float cellSize = gridManager.CellSize;
        int poolIndex = 0;
        for (int i = 0; i < dataNodePositions.Count; i++)
        {
            Vector2Int pos = dataNodePositions[i];
            if (gridManager.GetCellType(pos) != CellType.LockedDataNode)
            {
                continue;
            }

            if (poolIndex >= lockedOverlayPool.Count)
            {
                GameObject overlay = new GameObject($"LockedOverlay_{poolIndex}");
                overlay.transform.SetParent(transform, false);
                CreateFrameShape(overlay.transform, cellSize * 0.62f, cellSize * 0.11f, new Color(0.92f, 0.99f, 1.0f, 0.95f), 45f, 7);
                lockedOverlayPool.Add(overlay);
            }

            GameObject activeOverlay = lockedOverlayPool[poolIndex];
            activeOverlay.name = $"LockedOverlay_{pos.x}_{pos.y}";
            activeOverlay.transform.position = gridManager.GridToWorldPosition(pos);
            activeOverlay.SetActive(true);
            poolIndex++;
        }
    }

    private void SetLockedOverlayVisibleAt(Vector2Int pos, bool visible)
    {
        string expectedName = $"LockedOverlay_{pos.x}_{pos.y}";
        for (int i = 0; i < lockedOverlayPool.Count; i++)
        {
            GameObject overlay = lockedOverlayPool[i];
            if (overlay != null && overlay.name == expectedName)
            {
                overlay.SetActive(visible);
                return;
            }
        }
    }

    private void RefreshPillarMarkers()
    {
        for (int i = 0; i < pillarMarkerPool.Count; i++)
        {
            if (pillarMarkerPool[i] != null) pillarMarkerPool[i].SetActive(false);
        }

        if (gridManager == null || sharedCellSprite == null || gridManager.HasCustomSprite(CellType.PillarNode))
        {
            return;
        }

        float cellSize = gridManager.CellSize;
        for (int i = 0; i < pillarNodePositions.Count; i++)
        {
            Vector2Int pos = pillarNodePositions[i];
            if (gridManager.GetCellType(pos) != CellType.PillarNode)
            {
                continue;
            }

            while (pillarMarkerPool.Count <= i)
            {
                GameObject marker = new GameObject($"PillarMarker_{pillarMarkerPool.Count}");
                marker.transform.SetParent(transform, false);

                GameObject cap = new GameObject("Cap");
                cap.transform.SetParent(marker.transform, false);
                cap.transform.localScale = new Vector3(cellSize * 0.56f, cellSize * 0.56f, 1f);
                SpriteRenderer capSr = cap.AddComponent<SpriteRenderer>();
                capSr.sprite = sharedCellSprite;
                capSr.sharedMaterial = sharedCellMaterial;
                capSr.color = new Color(0.84f, 0.82f, 0.78f, 0.96f);
                capSr.sortingOrder = 6;

                GameObject center = new GameObject("Inset");
                center.transform.SetParent(marker.transform, false);
                center.transform.localScale = new Vector3(cellSize * 0.30f, cellSize * 0.30f, 1f);
                SpriteRenderer centerSr = center.AddComponent<SpriteRenderer>();
                centerSr.sprite = sharedCellSprite;
                centerSr.sharedMaterial = sharedCellMaterial;
                centerSr.color = new Color(0.45f, 0.43f, 0.41f, 0.92f);
                centerSr.sortingOrder = 7;

                pillarMarkerPool.Add(marker);
            }

            pillarMarkerPool[i].transform.position = gridManager.GridToWorldPosition(pos);
            pillarMarkerPool[i].SetActive(true);
        }
    }

    private void RefreshPortalMarkers()
    {
        for (int i = 0; i < portalMarkerPool.Length; i++)
        {
            if (portalMarkerPool[i] != null) portalMarkerPool[i].SetActive(false);
        }

        if (!hasPortalPair || gridManager == null || sharedCellSprite == null || gridManager.HasCustomSprite(CellType.PortalNode))
        {
            return;
        }

        Vector2Int[] pair = { portalPosA, portalPosB };
        float cellSize = gridManager.CellSize;
        for (int i = 0; i < pair.Length; i++)
        {
            Vector2Int pos = pair[i];
            if (!gridManager.IsValidPosition(pos) || gridManager.GetCellType(pos) != CellType.PortalNode)
            {
                continue;
            }

            if (portalMarkerPool[i] == null)
            {
                GameObject marker = new GameObject($"PortalMarker_{i}");
                marker.transform.SetParent(transform, false);

                // Hedef halkalarıyla karışmaması için yedek portal işareti dikey kemer + yarık şeklinde çizilir
                Color archColor = new Color(0.90f, 0.97f, 1.0f, 0.96f);
                CreateMarkerRect(marker.transform, "LeftPillar", new Vector3(-cellSize * 0.22f, -cellSize * 0.03f, 0f), new Vector3(cellSize * 0.11f, cellSize * 0.50f, 1f), archColor, 6);
                CreateMarkerRect(marker.transform, "RightPillar", new Vector3(cellSize * 0.22f, -cellSize * 0.03f, 0f), new Vector3(cellSize * 0.11f, cellSize * 0.50f, 1f), archColor, 6);
                CreateMarkerRect(marker.transform, "TopArch", new Vector3(0f, cellSize * 0.22f, 0f), new Vector3(cellSize * 0.55f, cellSize * 0.12f, 1f), archColor, 6);
                CreateMarkerRect(marker.transform, "VerticalRift", new Vector3(0f, -cellSize * 0.03f, 0f), new Vector3(cellSize * 0.12f, cellSize * 0.34f, 1f), new Color(0.42f, 0.94f, 1.0f, 0.98f), 7);

                portalMarkerPool[i] = marker;
            }

            portalMarkerPool[i].transform.position = gridManager.GridToWorldPosition(pos);
            portalMarkerPool[i].SetActive(true);
        }
    }

    private void CreateMarkerRect(Transform parent, string objName, Vector3 localPos, Vector3 localScale, Color color, int sortingOrder)
    {
        GameObject obj = new GameObject(objName);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = localScale;

        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = sharedCellSprite;
        sr.sharedMaterial = sharedCellMaterial;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
    }

    private void CreateFrameShape(Transform parent, float size, float thickness, Color color, float rotZ, int sortingOrder)
    {
        parent.localRotation = Quaternion.Euler(0f, 0f, rotZ);
        float half = size * 0.5f;
        Vector3[] offsets =
        {
            new Vector3(0f, half, 0f),
            new Vector3(0f, -half, 0f),
            new Vector3(-half, 0f, 0f),
            new Vector3(half, 0f, 0f)
        };
        Vector3[] scales =
        {
            new Vector3(size + thickness, thickness, 1f),
            new Vector3(size + thickness, thickness, 1f),
            new Vector3(thickness, size + thickness, 1f),
            new Vector3(thickness, size + thickness, 1f)
        };

        for (int i = 0; i < 4; i++)
        {
            GameObject edge = new GameObject($"Edge_{i}");
            edge.transform.SetParent(parent, false);
            edge.transform.localPosition = offsets[i];
            edge.transform.localScale = scales[i];
            SpriteRenderer sr = edge.AddComponent<SpriteRenderer>();
            sr.sprite = sharedCellSprite;
            sr.sharedMaterial = sharedCellMaterial;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
        }
    }

    private void CreateDiagonalBar(Transform parent, string objName, float rotationZ, float length, float thickness)
    {
        GameObject barObj = new GameObject(objName);
        barObj.transform.SetParent(parent, false);
        barObj.transform.localPosition = Vector3.zero;
        barObj.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
        barObj.transform.localScale = new Vector3(length, thickness, 1f);

        SpriteRenderer renderer = barObj.AddComponent<SpriteRenderer>();
        renderer.sprite = sharedCellSprite;
        renderer.sharedMaterial = sharedCellMaterial;
        renderer.color = new Color(1f, 0.94f, 0.98f, 0.95f);
        renderer.sortingOrder = 6;
    }

    private void CreateArrowTip(Transform parent, string objName, Vector3 localPos, float rotationZ, float size)
    {
        GameObject tipObj = new GameObject(objName);
        tipObj.transform.SetParent(parent, false);
        tipObj.transform.localPosition = localPos;
        tipObj.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
        tipObj.transform.localScale = new Vector3(size, size, 1f);

        SpriteRenderer renderer = tipObj.AddComponent<SpriteRenderer>();
        renderer.sprite = sharedCellSprite;
        renderer.sharedMaterial = sharedCellMaterial;
        renderer.color = Color.white;
        renderer.sortingOrder = 6;
    }

    private void CreateBar(Transform parent, string objName, Vector3 localScale)
    {
        GameObject barObj = new GameObject(objName);
        barObj.transform.SetParent(parent, false);
        barObj.transform.localPosition = Vector3.zero;
        barObj.transform.localScale = localScale;

        SpriteRenderer renderer = barObj.AddComponent<SpriteRenderer>();
        renderer.sprite = sharedCellSprite;
        renderer.sharedMaterial = sharedCellMaterial;
        renderer.color = Color.white;
        renderer.sortingOrder = 6;
    }

    private void ShowMovingToken(Vector3 worldPos, Color color, Sprite customSprite = null, float scaleMultiplier = 1f)
    {
        if (movingTokenVisual == null || movingTokenRenderer == null)
        {
            return;
        }

        float cellSize = gridManager != null ? gridManager.CellSize : 1f;
        float finalScale = cellSize * 0.92f * scaleMultiplier;
        movingTokenVisual.transform.position = worldPos;
        movingTokenVisual.transform.localScale = new Vector3(finalScale, finalScale, 1f);
        if (customSprite != null)
        {
            movingTokenRenderer.sprite = customSprite;
            movingTokenRenderer.color = Color.white;
        }
        else
        {
            movingTokenRenderer.sprite = sharedCellSprite;
            movingTokenRenderer.color = color;
        }
        movingTokenVisual.SetActive(true);
    }

    private void ShowMovingBridge(Vector3 worldPos, Color color, Sprite customSprite = null, float scaleMultiplier = 1f)
    {
        if (movingBridgeVisual == null || movingBridgeRenderer == null)
        {
            return;
        }

        float cellSize = gridManager != null ? gridManager.CellSize : 1f;
        float finalScale = cellSize * 0.92f * scaleMultiplier;
        movingBridgeVisual.transform.position = worldPos;
        movingBridgeVisual.transform.localScale = new Vector3(finalScale, finalScale, 1f);
        if (customSprite != null)
        {
            movingBridgeRenderer.sprite = customSprite;
            movingBridgeRenderer.color = Color.white;
        }
        else
        {
            movingBridgeRenderer.sprite = sharedCellSprite;
            movingBridgeRenderer.color = color;
        }
        movingBridgeVisual.SetActive(true);
    }

    private void ConfigureMobileEventSystemThreshold()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
        {
            eventSystem = FindFirstObjectByType<EventSystem>();
        }

        if (eventSystem == null)
        {
            return;
        }

        // Yüksek DPI telefon/tablette 10 px çok hassastır; hafif parmak dokunuşunun sürüklemeye dönmesini önle
        float dpi = Screen.dpi;
        int thresholdPx = dpi > 0f
            ? Mathf.Clamp(Mathf.RoundToInt(dpi * 0.08f), 14, 34)
            : 18;
        eventSystem.pixelDragThreshold = thresholdPx;
    }

    private float GetEffectiveStepDuration()
    {
        return Mathf.Max(0.06f, moveStepDuration * mobileStepSpeedFactor);
    }

    private Vector3 ApplyDragGhostOffset(Vector3 worldPos)
    {
        float cellSize = gridManager != null ? gridManager.CellSize : 1f;
        worldPos.y += cellSize * dragGhostLiftOffsetFraction;
        return worldPos;
    }

    private void SetCellDragAlpha(Vector2Int pos, float alpha)
    {
        if (gridManager == null || !gridManager.IsValidPosition(pos))
        {
            return;
        }

        SpriteRenderer renderer = gridManager.GetCellRenderer(pos.x, pos.y);
        if (renderer == null)
        {
            return;
        }

        Color c = renderer.color;
        c.a = alpha;
        renderer.color = c;
    }

    private void UpdateHoveredHintCell(Vector2Int candidate)
    {
        if (candidate == hoveredHintCell)
        {
            return;
        }

        ClearHoveredHintCell();

        if (CanMoveBridgeTo(candidate))
        {
            GetActiveMoveHintColors(out _, out Color hoverTint, out _, out Color hoverFrameColor);
            hoveredHintCell = candidate;
            gridManager.SetCellColor(candidate, hoverTint);
            UpdateMoveHintFrameAppearance(candidate, hoverFrameColor, 1.08f);

            // Sürükleme sırasında yeni bir geçerli kareye girildiğinde ince Block Blast seçim tiki ver.
            if (candidate != dragOriginCell && CanPlayHaptic())
            {
                HapticsManager.PlaySelection();
            }
        }
    }

    private static bool CanPlayHaptic()
    {
        return AudioFeedbackManager.Instance == null || AudioFeedbackManager.Instance.IsHapticsEnabled;
    }

    private void ClearHoveredHintCell()
    {
        if (gridManager != null && gridManager.IsValidPosition(hoveredHintCell))
        {
            CellType type = gridManager.GetCellType(hoveredHintCell);
            if (type == CellType.Empty || type == CellType.TimeBonusNode || type == CellType.PortalNode)
            {
                if (highlightedHintCells.Contains(hoveredHintCell))
                {
                    GetActiveMoveHintColors(out Color validTint, out _, out Color frameColor, out _);
                    gridManager.SetCellColor(hoveredHintCell, validTint);
                    UpdateMoveHintFrameAppearance(hoveredHintCell, frameColor, 1.0f);
                }
                else
                {
                    gridManager.ResetCellColor(hoveredHintCell);
                }
            }
        }

        hoveredHintCell = new Vector2Int(-1, -1);
    }

    private void QueueClick(Vector2Int pos)
    {
        hasQueuedClick = true;
        queuedClickCell = pos;
        queuedClickExpireTime = Time.unscaledTime + tapBufferDuration;
    }

    private void ClearQueuedClick()
    {
        hasQueuedClick = false;
        queuedClickCell = new Vector2Int(-1, -1);
    }

    private void TryConsumeQueuedClick()
    {
        if (!hasQueuedClick)
        {
            return;
        }

        Vector2Int pos = queuedClickCell;
        bool isFresh = Time.unscaledTime <= queuedClickExpireTime;
        ClearQueuedClick();

        if (isFresh && isInputEnabled && !isAnimating && !isPuzzleCompleted && gridManager != null && gridManager.IsValidPosition(pos))
        {
            HandleCellClicked(pos);
        }
    }

    private void HideMovingToken()
    {
        if (movingTokenVisual != null)
        {
            movingTokenVisual.SetActive(false);
        }

        if (movingBridgeVisual != null)
        {
            movingBridgeVisual.SetActive(false);
        }
    }

    private void UpdateBridgeArrowsPosition(Vector3 worldPos)
    {
        if (bridgeArrowsVisual != null)
        {
            bridgeArrowsVisual.transform.position = worldPos;
        }
    }

    private void UpdateTargetVisualPosition()
    {
        if (targetCoreVisual != null && gridManager != null)
        {
            targetCoreVisual.transform.position = gridManager.GridToWorldPosition(targetPosition);
        }
    }

    private void ClearPreviousPuzzleNodes()
    {
        for (int x = 0; x < gridManager.Width; x++)
        {
            for (int y = 0; y < gridManager.Height; y++)
            {
                CellType type = gridManager.GetCellType(x, y);
                if (type == CellType.TargetNode
                    || type == CellType.BridgeNode
                    || type == CellType.DataNode
                    || type == CellType.HazardNode
                    || type == CellType.TimeBonusNode
                    || type == CellType.LockedDataNode
                    || type == CellType.PillarNode
                    || type == CellType.PortalNode)
                {
                    gridManager.SetCellType(x, y, CellType.Empty);
                }
            }
        }
    }

    private void RestoreUnderlyingEmptyOrPortal(Vector2Int pos)
    {
        if (hasPortalPair && (pos == portalPosA || pos == portalPosB))
        {
            gridManager.SetCellType(pos, CellType.PortalNode);
        }
        else
        {
            gridManager.SetCellType(pos, CellType.Empty);
        }
    }

    private static bool IsDataLike(CellType type)
    {
        return type == CellType.DataNode || type == CellType.LockedDataNode;
    }

    private void UpdateDataNodePosition(Vector2Int oldPos, Vector2Int newPos)
    {
        int index = dataNodePositions.IndexOf(oldPos);
        if (index >= 0)
        {
            dataNodePositions[index] = newPos;
        }
        else
        {
            dataNodePositions.Add(newPos);
        }
    }

    private bool IsDataNodeActive(Vector2Int pos)
    {
        return AreEightWayAdjacent(pos, bridgePosition);
    }

    private void LateUpdate()
    {
        if (gridManager == null)
        {
            return;
        }

        if (lastCameraScreenSize.x != Screen.width
            || lastCameraScreenSize.y != Screen.height
            || lastCameraSafeArea != Screen.safeArea
            || lastCameraGridSize != gridManager.Width)
        {
            UpdateCameraSizeForGrid(gridManager.Width);
        }
    }

    /// <summary>
    /// Kamera kadrajını mevcut ekran boyutu, çentik (Safe Area) ve tahta boyutuna göre yeniden hesaplar.
    /// </summary>
    public void RefreshCameraFraming()
    {
        if (gridManager != null)
        {
            UpdateCameraSizeForGrid(gridManager.Width);
        }
    }

    /// <summary>
    /// Verilen ekran boyutu ve Safe Area için gereken orthographicSize değerini hesaplar.
    /// </summary>
    public static float ComputeResponsiveOrthoSize(
        int gridWidth,
        int gridHeight,
        float cellSize,
        float cellSpacing,
        float screenWidth,
        float screenHeight,
        Rect safeArea,
        float sidePaddingWorld = 0.85f,
        float playableBottomSafeFrac = 0.04f,
        float playableTopSafeFrac = 0.84f,
        float hudReservedUnits = 300f,
        float canvasReferenceHeight = 1920f)
    {
        if (screenWidth <= 0f || screenHeight <= 0f)
        {
            return gridWidth > 5 ? 7.9f : 6.0f;
        }

        float aspect = screenWidth / screenHeight;
        float safeWidthFrac = Mathf.Clamp(safeArea.width / screenWidth, 0.2f, 1f);
        float safeHeightFrac = Mathf.Clamp(safeArea.height / screenHeight, 0.2f, 1f);

        float safeHeightCanvas = Mathf.Max(800f, canvasReferenceHeight * safeHeightFrac);
        float hudFracOfSafe = Mathf.Clamp(hudReservedUnits / safeHeightCanvas, 0.08f, 0.32f);
        float effectiveTopSafeFrac = Mathf.Min(playableTopSafeFrac, 1f - hudFracOfSafe);
        float playableHeightFrac = Mathf.Clamp(effectiveTopSafeFrac - playableBottomSafeFrac, 0.3f, 1f);

        float boardWorldW = gridWidth * cellSize + Mathf.Max(0, gridWidth - 1) * cellSpacing;
        float boardWorldH = gridHeight * cellSize + Mathf.Max(0, gridHeight - 1) * cellSpacing;

        float paddedW = boardWorldW + sidePaddingWorld;
        float paddedH = boardWorldH + sidePaddingWorld;

        float minOrthoForWidth = (paddedW * 0.5f) / (aspect * safeWidthFrac);
        float minOrthoForHeight = (paddedH * 0.5f) / (playableHeightFrac * safeHeightFrac);
        float floorOrtho = gridWidth > 5 ? 6.8f : 5.4f;

        return Mathf.Max(floorOrtho, Mathf.Max(minOrthoForWidth, minOrthoForHeight));
    }

    private void UpdateCameraSizeForGrid(int gridSize)
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera == null || !mainCamera.orthographic)
        {
            return;
        }

        int screenW = Screen.width;
        int screenH = Screen.height;
        Rect safeArea = Screen.safeArea;
        if (safeArea.width <= 0f || safeArea.height <= 0f)
        {
            safeArea = new Rect(0f, 0f, screenW, screenH);
        }

        if (cachedCanvasRect == null)
        {
            Canvas mainCanvas = FindFirstObjectByType<Canvas>();
            if (mainCanvas != null)
            {
                cachedCanvasRect = mainCanvas.GetComponent<RectTransform>();
            }
        }

        float canvasH = cachedCanvasRect != null && cachedCanvasRect.rect.height > 100f
            ? cachedCanvasRect.rect.height
            : 1920f;

        int gridW = gridManager != null ? gridManager.Width : gridSize;
        int gridH = gridManager != null ? gridManager.Height : gridSize;
        float cellSize = gridManager != null ? gridManager.CellSize : 1f;
        float cellSpacing = gridManager != null ? gridManager.CellSpacing : 0.1f;

        float orthoSize = ComputeResponsiveOrthoSize(
            gridW,
            gridH,
            cellSize,
            cellSpacing,
            screenW,
            screenH,
            safeArea,
            boardSidePaddingWorld,
            playableBottomSafeFraction,
            playableTopSafeFraction,
            hudReservedCanvasUnits,
            canvasH);

        mainCamera.orthographicSize = orthoSize;

        // Tahtayı HUD altındaki güvenli oyun alanının tam ortasına hizala
        if (gridManager != null && screenW > 0 && screenH > 0)
        {
            float aspect = (float)screenW / screenH;
            float safeMinX = safeArea.xMin / screenW;
            float safeMinY = safeArea.yMin / screenH;
            float safeWidthFrac = Mathf.Clamp(safeArea.width / screenW, 0.2f, 1f);
            float safeHeightFrac = Mathf.Clamp(safeArea.height / screenH, 0.2f, 1f);

            float safeHeightCanvas = Mathf.Max(800f, canvasH * safeHeightFrac);
            float hudFracOfSafe = Mathf.Clamp(hudReservedCanvasUnits / safeHeightCanvas, 0.08f, 0.32f);
            float effectiveTopSafeFrac = Mathf.Min(playableTopSafeFraction, 1f - hudFracOfSafe);

            float safeCenterViewportX = safeMinX + safeWidthFrac * 0.5f;
            float playableCenterViewportY = safeMinY + safeHeightFrac * ((playableBottomSafeFraction + effectiveTopSafeFrac) * 0.5f);

            Vector3 gridCenter = gridManager.transform.position;
            float camX = gridCenter.x + (0.5f - safeCenterViewportX) * (2f * orthoSize * aspect);
            float camY = gridCenter.y + (0.5f - playableCenterViewportY) * (2f * orthoSize);
            mainCamera.transform.position = new Vector3(camX, camY, mainCamera.transform.position.z);
        }

        lastCameraScreenSize = new Vector2Int(screenW, screenH);
        lastCameraSafeArea = safeArea;
        lastCameraGridSize = gridW;
    }

    private static bool AreEightWayAdjacent(Vector2Int a, Vector2Int b)
    {
        int dx = Mathf.Abs(a.x - b.x);
        int dy = Mathf.Abs(a.y - b.y);
        return (dx <= 1 && dy <= 1) && (dx + dy > 0);
    }

    private Vector3 ScreenToWorldPosition(Vector2 screenPosition)
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera == null)
        {
            return Vector3.zero;
        }

        float zDistance = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, zDistance));
        worldPos.z = 0f;
        return worldPos;
    }

    private Vector2Int ClampToGrid(Vector2Int pos)
    {
        int x = Mathf.Clamp(pos.x, 0, gridManager.Width - 1);
        int y = Mathf.Clamp(pos.y, 0, gridManager.Height - 1);
        return new Vector2Int(x, y);
    }

    /// <summary>
    /// Mevcut canlı tahtanın çözülebilir (hiçbir DataNode'un HazardNode duvarına hapsolmadığı) olup olmadığını doğrular.
    /// </summary>
    public bool ValidateCurrentBoardSolvable()
    {
        if (gridManager == null)
        {
            return false;
        }

        return IsLayoutSolvable(
            gridManager.Width,
            gridManager.Height,
            targetPosition,
            bridgePosition,
            dataNodePositions,
            hazardNodePositions,
            onlyMoveToAdjacentCell,
            pillarNodePositions);
    }

    private bool TryBuildOnboardingLayout(
        int safeLevel,
        LevelProgressionData.LevelConfig cfg,
        out List<Vector2Int> lockedList,
        out List<Vector2Int> normalList,
        out List<Vector2Int> hazardList,
        out List<Vector2Int> pillarList,
        out bool usePortal,
        out Vector2Int pA,
        out Vector2Int pB)
    {
        lockedList = new List<Vector2Int>();
        normalList = new List<Vector2Int>();
        hazardList = new List<Vector2Int>();
        pillarList = new List<Vector2Int>();
        usePortal = false;
        pA = new Vector2Int(-1, -1);
        pB = new Vector2Int(-1, -1);

        if (safeLevel == 16 && gridManager.Width == 7 && gridManager.Height == 7)
        {
            // İlk buzul kristal (L16 - Buzul Geçit başı): merkez atış hattında (1,3 -> 2,3 -> 3,3) tek dokunuşta kırılabilir!
            lockedList.Add(new Vector2Int(1, 3));
            normalList.Add(new Vector2Int(5, 5));
            normalList.Add(new Vector2Int(5, 1));
            normalList.Add(new Vector2Int(3, 6));
            normalList.Add(new Vector2Int(3, 0));
            normalList.Add(new Vector2Int(0, 3));
            hazardList.Add(new Vector2Int(0, 6));
            hazardList.Add(new Vector2Int(6, 6));
            hazardList.Add(new Vector2Int(6, 0));
            return true;
        }

        if (safeLevel == 31 && gridManager.Width == 7 && gridManager.Height == 7)
        {
            // İlk seramik sütun (L31 - Sütun Avlu başı): köprünün üstünde anlaşılır basit bir dolanma yolu oluşturur
            lockedList.Add(new Vector2Int(1, 3));
            lockedList.Add(new Vector2Int(5, 3));
            lockedList.Add(new Vector2Int(3, 5));
            normalList.Add(new Vector2Int(4, 0));
            normalList.Add(new Vector2Int(0, 1));
            normalList.Add(new Vector2Int(6, 1));
            normalList.Add(new Vector2Int(2, 6));
            hazardList.Add(new Vector2Int(6, 6));
            hazardList.Add(new Vector2Int(0, 6));
            hazardList.Add(new Vector2Int(0, 0));
            hazardList.Add(new Vector2Int(6, 0));
            pillarList.Add(new Vector2Int(2, 4));
            return true;
        }

        if (safeLevel == 46 && gridManager.Width == 7 && gridManager.Height == 7 && cfg.hasPortalPair)
        {
            // İlk safir portal çifti (L46 - Portal Odası başı): 7x7 tahtada sol <-> sağ hızlı geçiş
            lockedList.Add(new Vector2Int(1, 5));
            lockedList.Add(new Vector2Int(5, 1));
            lockedList.Add(new Vector2Int(0, 2));
            lockedList.Add(new Vector2Int(6, 4));
            normalList.Add(new Vector2Int(6, 3));
            normalList.Add(new Vector2Int(0, 4));
            normalList.Add(new Vector2Int(3, 6));
            normalList.Add(new Vector2Int(3, 0));
            hazardList.Add(new Vector2Int(0, 6));
            hazardList.Add(new Vector2Int(6, 0));
            hazardList.Add(new Vector2Int(0, 0));
            hazardList.Add(new Vector2Int(6, 6));
            pillarList.Add(new Vector2Int(3, 5));
            pillarList.Add(new Vector2Int(3, 1));
            pillarList.Add(new Vector2Int(2, 4));
            usePortal = true;
            pA = new Vector2Int(1, 3);
            pB = new Vector2Int(5, 3);
            return true;
        }

        return false;
    }

    private void ApplyGeneratedLayout(
        List<Vector2Int> lockedList,
        List<Vector2Int> normalList,
        List<Vector2Int> hazardList,
        List<Vector2Int> pillarList,
        bool usePortal,
        Vector2Int pA,
        Vector2Int pB)
    {
        for (int i = 0; i < lockedList.Count; i++)
        {
            Vector2Int pos = lockedList[i];
            gridManager.SetCellType(pos, CellType.LockedDataNode);
            dataNodePositions.Add(pos);
        }

        for (int i = 0; i < normalList.Count; i++)
        {
            Vector2Int pos = normalList[i];
            gridManager.SetCellType(pos, CellType.DataNode);
            dataNodePositions.Add(pos);
        }

        for (int i = 0; i < hazardList.Count; i++)
        {
            Vector2Int pos = hazardList[i];
            gridManager.SetCellType(pos, CellType.HazardNode);
            hazardNodePositions.Add(pos);
            ShowHazardMarkerAt(i, pos);
        }

        for (int i = 0; i < pillarList.Count; i++)
        {
            Vector2Int pos = pillarList[i];
            gridManager.SetCellType(pos, CellType.PillarNode);
            pillarNodePositions.Add(pos);
        }

        if (usePortal && gridManager.IsValidPosition(pA) && gridManager.IsValidPosition(pB) && pA != pB)
        {
            hasPortalPair = true;
            portalPosA = pA;
            portalPosB = pB;
            gridManager.SetCellType(pA, CellType.PortalNode);
            gridManager.SetCellType(pB, CellType.PortalNode);
        }
        else
        {
            hasPortalPair = false;
            portalPosA = new Vector2Int(-1, -1);
            portalPosB = new Vector2Int(-1, -1);
        }
    }

    private bool TryPickPortalPair(
        int width,
        int height,
        Vector2Int targetPos,
        Vector2Int bridgePos,
        List<Vector2Int> dataList,
        List<Vector2Int> hazardList,
        List<Vector2Int> pillarList,
        System.Random rng,
        out Vector2Int outA,
        out Vector2Int outB)
    {
        outA = new Vector2Int(-1, -1);
        outB = new Vector2Int(-1, -1);

        bool InBounds(Vector2Int p) => p.x >= 0 && p.x < width && p.y >= 0 && p.y < height;

        HashSet<Vector2Int> blocked = new HashSet<Vector2Int>();
        for (int i = 0; i < hazardList.Count; i++) blocked.Add(hazardList[i]);
        for (int i = 0; i < pillarList.Count; i++) blocked.Add(pillarList[i]);

        HashSet<Vector2Int> occupied = new HashSet<Vector2Int>(blocked);
        for (int i = 0; i < dataList.Count; i++) occupied.Add(dataList[i]);
        occupied.Add(targetPos);
        occupied.Add(bridgePos);

        HashSet<Vector2Int> openComponent = new HashSet<Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(bridgePos);
        openComponent.Add(bridgePos);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int next = current + CardinalDirections[i];
                if (!InBounds(next) || openComponent.Contains(next) || next == targetPos || blocked.Contains(next))
                {
                    continue;
                }

                openComponent.Add(next);
                queue.Enqueue(next);
            }
        }

        List<Vector2Int> pool = new List<Vector2Int>();
        foreach (Vector2Int p in openComponent)
        {
            if (!occupied.Contains(p))
            {
                pool.Add(p);
            }
        }

        if (pool.Count < 2)
        {
            return false;
        }

        ShuffleList(pool, rng);

        // 1. Öncelik: farklı kadranlarda ve uzak (Manhattan >= 5) anlamlı kısayol çifti
        for (int i = 0; i < pool.Count; i++)
        {
            for (int j = i + 1; j < pool.Count; j++)
            {
                if (ManhattanDistance(pool[i], pool[j]) >= 5 && !AreInSameQuadrant(pool[i], pool[j], targetPos))
                {
                    outA = pool[i];
                    outB = pool[j];
                    return true;
                }
            }
        }

        // 2. Öncelik: farklı kadranlarda ve en az 4 Manhattan mesafe
        for (int i = 0; i < pool.Count; i++)
        {
            for (int j = i + 1; j < pool.Count; j++)
            {
                if (ManhattanDistance(pool[i], pool[j]) >= 4 && !AreInSameQuadrant(pool[i], pool[j], targetPos))
                {
                    outA = pool[i];
                    outB = pool[j];
                    return true;
                }
            }
        }

        // 3. Öncelik: en az 4 Manhattan mesafe
        for (int i = 0; i < pool.Count; i++)
        {
            for (int j = i + 1; j < pool.Count; j++)
            {
                if (ManhattanDistance(pool[i], pool[j]) >= 4)
                {
                    outA = pool[i];
                    outB = pool[j];
                    return true;
                }
            }
        }

        // Çok yakın (< 4) veya aynı kadrandaki gereksiz portal çifti yerine portalı koyma
        return false;
    }

    private static bool AreInSameQuadrant(Vector2Int a, Vector2Int b, Vector2Int origin)
    {
        int ax = a.x >= origin.x ? 1 : -1;
        int ay = a.y >= origin.y ? 1 : -1;
        int bx = b.x >= origin.x ? 1 : -1;
        int by = b.y >= origin.y ? 1 : -1;
        return ax == bx && ay == by;
    }

    /// <summary>
    /// BFS erişilebilirlik, 3'lü hiza atış hattı ve soyma (peeling) simülasyonu ile verilen yerleşimin
    /// %100 çözülebilir olduğunu ve hiçbir DataNode'un HazardNode'lar arasında sıkışmadığını doğrular.
    /// </summary>
    public static bool IsLayoutSolvable(
        int width,
        int height,
        Vector2Int targetPos,
        Vector2Int bridgePos,
        List<Vector2Int> dataList,
        List<Vector2Int> hazardList,
        bool adjacentBridgeOnly = false)
    {
        return IsLayoutSolvable(width, height, targetPos, bridgePos, dataList, hazardList, adjacentBridgeOnly, null);
    }

    /// <summary>
    /// Sütun (PillarNode) engellerini de dikkate alarak BFS erişilebilirlik, 3'lü hiza atış hattı ve
    /// soyma (peeling) simülasyonu ile verilen yerleşimin çözülebilirliğini doğrular.
    /// </summary>
    public static bool IsLayoutSolvable(
        int width,
        int height,
        Vector2Int targetPos,
        Vector2Int bridgePos,
        List<Vector2Int> dataList,
        List<Vector2Int> hazardList,
        bool adjacentBridgeOnly,
        List<Vector2Int> pillarList)
    {
        if (width <= 0 || height <= 0 || dataList == null || hazardList == null)
        {
            return false;
        }

        bool InBounds(Vector2Int p) => p.x >= 0 && p.x < width && p.y >= 0 && p.y < height;

        if (!InBounds(targetPos) || !InBounds(bridgePos) || targetPos == bridgePos)
        {
            return false;
        }

        HashSet<Vector2Int> blockers = new HashSet<Vector2Int>();
        for (int i = 0; i < hazardList.Count; i++)
        {
            Vector2Int h = hazardList[i];
            if (!InBounds(h) || h == targetPos || h == bridgePos || !blockers.Add(h))
            {
                return false;
            }
        }

        if (pillarList != null)
        {
            for (int i = 0; i < pillarList.Count; i++)
            {
                Vector2Int p = pillarList[i];
                if (!InBounds(p) || p == targetPos || p == bridgePos || !blockers.Add(p))
                {
                    return false;
                }
            }
        }

        HashSet<Vector2Int> remainingData = new HashSet<Vector2Int>();
        for (int i = 0; i < dataList.Count; i++)
        {
            Vector2Int d = dataList[i];
            if (!InBounds(d) || d == targetPos || d == bridgePos || blockers.Contains(d) || !remainingData.Add(d))
            {
                return false;
            }
        }

        // 1. Köprü (bridgePos) çevresinden engel olmadan TargetNode'a en az 2 komşu boş/açık kare ulaşılabilmeli
        HashSet<Vector2Int> openComponent = new HashSet<Vector2Int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        queue.Enqueue(bridgePos);
        openComponent.Add(bridgePos);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int next = current + CardinalDirections[i];
                if (!InBounds(next) || openComponent.Contains(next) || next == targetPos || blockers.Contains(next))
                {
                    continue;
                }

                openComponent.Add(next);
                queue.Enqueue(next);
            }
        }

        int reachableTargetNeighbors = 0;
        for (int i = 0; i < CardinalDirections.Length; i++)
        {
            Vector2Int n = targetPos + CardinalDirections[i];
            if (openComponent.Contains(n))
            {
                reachableTargetNeighbors++;
            }
        }

        if (reachableTargetNeighbors < 2)
        {
            return false;
        }

        // 1b. En az 1 geçerli 3'lü hiza atış hattı (launch -> mid -> target) açık bileşen içinde olmalı
        bool hasValidLaunchRay = false;
        for (int i = 0; i < EightDirections.Length; i++)
        {
            Vector2Int dir = EightDirections[i];
            Vector2Int mid = targetPos + dir;
            Vector2Int launch = targetPos + dir * 2;
            if (InBounds(mid) && InBounds(launch)
                && !blockers.Contains(mid) && !blockers.Contains(launch)
                && openComponent.Contains(mid) && openComponent.Contains(launch))
            {
                hasValidLaunchRay = true;
                break;
            }
        }

        if (!hasValidLaunchRay)
        {
            return false;
        }

        // 2. Hiçbir DataNode, köşede veya Hazard/Pillar + tahta kenarı tarafından sıkıştırılmış olmamalı
        foreach (Vector2Int d in remainingData)
        {
            if (IsCornerCell(d, width, height))
            {
                return false;
            }

            if (!openComponent.Contains(d))
            {
                return false;
            }

            int nonBlockedNeighbors = 0;
            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int n = d + CardinalDirections[i];
                if (InBounds(n) && n != targetPos && !blockers.Contains(n) && openComponent.Contains(n))
                {
                    nonBlockedNeighbors++;
                }
            }

            // 8 yönlü cep/kutu tuzağı kontrolü: duvar + engel toplamı 5 veya üstüyse taş sıkışmış hissettirir
            int blockedEightNeighbors = 0;
            for (int i = 0; i < EightDirections.Length; i++)
            {
                Vector2Int n = d + EightDirections[i];
                if (!InBounds(n) || blockers.Contains(n))
                {
                    blockedEightNeighbors++;
                }
            }

            if (blockedEightNeighbors >= 5)
            {
                return false;
            }

            bool canShootDirectly = false;
            if (AreEightWayAdjacent(d, bridgePos))
            {
                Vector2Int opposite = bridgePos + (bridgePos - d);
                if (opposite == targetPos)
                {
                    canShootDirectly = true;
                }
            }

            if (nonBlockedNeighbors == 0 || (adjacentBridgeOnly && !canShootDirectly && nonBlockedNeighbors < 2))
            {
                return false;
            }
        }

        // 3. Soyma (peeling) BFS: Köprü yalnızca Empty karelerden geçerek tüm DataNode'lara sırayla ulaşabilmeli
        bool progressed = true;
        while (progressed && remainingData.Count > 0)
        {
            progressed = false;

            HashSet<Vector2Int> emptyReach = new HashSet<Vector2Int>();
            Queue<Vector2Int> bfs = new Queue<Vector2Int>();
            bfs.Enqueue(bridgePos);
            emptyReach.Add(bridgePos);

            while (bfs.Count > 0)
            {
                Vector2Int current = bfs.Dequeue();
                for (int i = 0; i < CardinalDirections.Length; i++)
                {
                    Vector2Int next = current + CardinalDirections[i];
                    if (!InBounds(next) || emptyReach.Contains(next) || next == targetPos || blockers.Contains(next) || remainingData.Contains(next))
                    {
                        continue;
                    }

                    emptyReach.Add(next);
                    bfs.Enqueue(next);
                }
            }

            // En az bir boş kare üzerinden ulaşılabilen DataNode'ları temizle
            List<Vector2Int> clearable = new List<Vector2Int>();
            foreach (Vector2Int d in remainingData)
            {
                for (int i = 0; i < CardinalDirections.Length; i++)
                {
                    if (emptyReach.Contains(d + CardinalDirections[i]))
                    {
                        clearable.Add(d);
                        break;
                    }
                }
            }

            if (clearable.Count > 0)
            {
                for (int i = 0; i < clearable.Count; i++)
                {
                    remainingData.Remove(clearable[i]);
                }
                progressed = true;
            }
        }

        return remainingData.Count == 0;
    }

    /// <summary>
    /// Verilen hücrenin tahtanın dört köşesinden biri olup olmadığını döndürür.
    /// </summary>
    public static bool IsCornerCell(Vector2Int pos, int width, int height)
    {
        return (pos.x == 0 || pos.x == width - 1) && (pos.y == 0 || pos.y == height - 1);
    }

    private void BuildFallbackSolvableLayout(
        List<Vector2Int> candidates,
        int dataCount,
        int hazardCount,
        int pillarCount,
        List<Vector2Int> outData,
        List<Vector2Int> outHazards,
        List<Vector2Int> outPillars)
    {
        outData.Clear();
        outHazards.Clear();
        outPillars.Clear();

        // Köşelerden uzak, merkeze bakan açık kareleri DataNode için önce seç
        List<Vector2Int> ordered = new List<Vector2Int>(candidates);
        ordered.Sort((a, b) => ManhattanDistance(a, targetPosition).CompareTo(ManhattanDistance(b, targetPosition)));

        for (int i = 0; i < ordered.Count && outData.Count < dataCount; i++)
        {
            if (IsCornerCell(ordered[i], gridManager.Width, gridManager.Height))
            {
                continue;
            }

            outData.Add(ordered[i]);
        }

        // HazardNode'ları yalnızca tahtayı bölmeyecek ve DataNode'ları kapatmayacak şekilde tek tek dene
        for (int i = ordered.Count - 1; i >= 0 && outHazards.Count < hazardCount; i--)
        {
            Vector2Int candidate = ordered[i];
            if (outData.Contains(candidate))
            {
                continue;
            }

            outHazards.Add(candidate);
            if (!IsLayoutSolvable(gridManager.Width, gridManager.Height, targetPosition, bridgePosition, outData, outHazards, onlyMoveToAdjacentCell, outPillars))
            {
                outHazards.RemoveAt(outHazards.Count - 1);
            }
        }

        // PillarNode'ları da aynı çözülebilirlik güvencesiyle ekle
        for (int i = ordered.Count - 1; i >= 0 && outPillars.Count < pillarCount; i--)
        {
            Vector2Int candidate = ordered[i];
            if (outData.Contains(candidate) || outHazards.Contains(candidate))
            {
                continue;
            }

            outPillars.Add(candidate);
            if (!IsLayoutSolvable(gridManager.Width, gridManager.Height, targetPosition, bridgePosition, outData, outHazards, onlyMoveToAdjacentCell, outPillars))
            {
                outPillars.RemoveAt(outPillars.Count - 1);
            }
        }
    }

    /// <summary>
    /// Verilen tahta durumunda +10 sn bonus taşı için tüm kısıtları (Bridge/Target uzaklığı,
    /// Hazard duvarından erişilebilirlik, çıkmaz cep yasağı ve ideal adım aralığı) sağlayan
    /// geçerli kareleri hesaplayıp rastgele birini seçer.
    /// </summary>
    public static bool TryPickValidTimeBonusCell(
        int width,
        int height,
        Vector2Int targetPos,
        Vector2Int bridgePos,
        List<Vector2Int> dataList,
        List<Vector2Int> hazardList,
        int minChebyshevFromBridge,
        int minChebyshevFromTarget,
        int preferredMinSteps,
        int preferredMaxSteps,
        bool strictAvoidDataInPath,
        out Vector2Int chosenPos)
    {
        return TryPickValidTimeBonusCell(
            width,
            height,
            targetPos,
            bridgePos,
            dataList,
            hazardList,
            minChebyshevFromBridge,
            minChebyshevFromTarget,
            preferredMinSteps,
            preferredMaxSteps,
            strictAvoidDataInPath,
            null,
            null,
            out chosenPos);
    }

    /// <summary>
    /// Ek engel listesi (sütun/portal) ve isteğe bağlı deterministik System.Random ile +10 sn bonus taşı konumu seçer.
    /// </summary>
    public static bool TryPickValidTimeBonusCell(
        int width,
        int height,
        Vector2Int targetPos,
        Vector2Int bridgePos,
        List<Vector2Int> dataList,
        List<Vector2Int> hazardList,
        int minChebyshevFromBridge,
        int minChebyshevFromTarget,
        int preferredMinSteps,
        int preferredMaxSteps,
        bool strictAvoidDataInPath,
        List<Vector2Int> extraBlockedList,
        System.Random rng,
        out Vector2Int chosenPos)
    {
        chosenPos = new Vector2Int(-1, -1);
        if (width <= 0 || height <= 0)
        {
            return false;
        }

        bool InBounds(Vector2Int p) => p.x >= 0 && p.x < width && p.y >= 0 && p.y < height;

        HashSet<Vector2Int> blockers = new HashSet<Vector2Int>();
        if (hazardList != null)
        {
            for (int i = 0; i < hazardList.Count; i++) blockers.Add(hazardList[i]);
        }
        if (extraBlockedList != null)
        {
            for (int i = 0; i < extraBlockedList.Count; i++) blockers.Add(extraBlockedList[i]);
        }

        HashSet<Vector2Int> dataSet = new HashSet<Vector2Int>();
        if (dataList != null)
        {
            for (int i = 0; i < dataList.Count; i++) dataSet.Add(dataList[i]);
        }

        // Gerçek BFS adım mesafesi haritası (Hazard/Pillar ve Target duvarları atlanarak)
        Dictionary<Vector2Int, int> distMap = new Dictionary<Vector2Int, int>();
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        distMap[bridgePos] = 0;
        queue.Enqueue(bridgePos);

        while (queue.Count > 0)
        {
            Vector2Int current = queue.Dequeue();
            int nextDist = distMap[current] + 1;

            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int next = current + CardinalDirections[i];
                if (!InBounds(next) || distMap.ContainsKey(next) || next == targetPos || blockers.Contains(next))
                {
                    continue;
                }

                if (strictAvoidDataInPath && dataSet.Contains(next))
                {
                    continue;
                }

                distMap[next] = nextDist;
                queue.Enqueue(next);
            }
        }

        List<Vector2Int> preferred = new List<Vector2Int>();
        List<Vector2Int> fallback = new List<Vector2Int>();

        foreach (KeyValuePair<Vector2Int, int> kv in distMap)
        {
            Vector2Int pos = kv.Key;
            int steps = kv.Value;

            if (pos == targetPos || pos == bridgePos || blockers.Contains(pos) || dataSet.Contains(pos))
            {
                continue;
            }

            // Doğuşta hemen Bridge veya Target yanında olmasın
            if (ChebyshevDistance(pos, bridgePos) < minChebyshevFromBridge)
            {
                continue;
            }

            if (ChebyshevDistance(pos, targetPos) < minChebyshevFromTarget)
            {
                continue;
            }

            // Tek çıkışlı tehlike cebine koyma (en az 2 açık komşu kare şart)
            int openNeighbors = 0;
            for (int i = 0; i < CardinalDirections.Length; i++)
            {
                Vector2Int n = pos + CardinalDirections[i];
                if (InBounds(n) && n != targetPos && !blockers.Contains(n) && distMap.ContainsKey(n))
                {
                    openNeighbors++;
                }
            }

            if (openNeighbors < 2)
            {
                continue;
            }

            if (steps >= preferredMinSteps && steps <= preferredMaxSteps && ManhattanDistance(pos, bridgePos) >= 3)
            {
                preferred.Add(pos);
            }
            else
            {
                fallback.Add(pos);
            }
        }

        List<Vector2Int> pool = preferred.Count > 0 ? preferred : fallback;
        if (pool.Count == 0)
        {
            return false;
        }

        int pickedIndex = rng != null ? rng.Next(0, pool.Count) : UnityEngine.Random.Range(0, pool.Count);
        chosenPos = pool[pickedIndex];
        return true;
    }

    private bool TrySpawnTimeBonusNode(bool isMidLevelSpawn, out Vector2Int spawnedPos, System.Random rng = null)
    {
        spawnedPos = new Vector2Int(-1, -1);
        if (gridManager == null
            || !IsTimeBonusEnabledForLevel(currentLevelIndex)
            || timeBonusPositions.Count > 0
            || timeBonusesSpawnedThisLevel >= maxTimeBonusesThisLevel)
        {
            return false;
        }

        List<Vector2Int> extraBlocked = new List<Vector2Int>(pillarNodePositions);
        if (hasPortalPair)
        {
            extraBlocked.Add(portalPosA);
            extraBlocked.Add(portalPosB);
        }

        bool found = TryPickValidTimeBonusCell(
            gridManager.Width,
            gridManager.Height,
            targetPosition,
            bridgePosition,
            dataNodePositions,
            hazardNodePositions,
            timeBonusMinChebyshevFromBridge,
            timeBonusMinChebyshevFromTarget,
            timeBonusPreferredMinSteps,
            timeBonusPreferredMaxSteps,
            isMidLevelSpawn,
            extraBlocked,
            rng,
            out spawnedPos);

        if (!found && isMidLevelSpawn)
        {
            // Dar bir DataNode koridoru varsa sadece Hazard/Pillar duvarından kaçarak tekrar dene
            found = TryPickValidTimeBonusCell(
                gridManager.Width,
                gridManager.Height,
                targetPosition,
                bridgePosition,
                dataNodePositions,
                hazardNodePositions,
                timeBonusMinChebyshevFromBridge,
                timeBonusMinChebyshevFromTarget,
                timeBonusPreferredMinSteps,
                timeBonusPreferredMaxSteps,
                false,
                extraBlocked,
                rng,
                out spawnedPos);
        }

        if (!found || gridManager.GetCellType(spawnedPos) != CellType.Empty)
        {
            return false;
        }

        gridManager.SetCellType(spawnedPos, CellType.TimeBonusNode);
        timeBonusPositions.Add(spawnedPos);
        timeBonusesSpawnedThisLevel++;
        StartTimeBonusPulse();

        if (isMidLevelSpawn)
        {
            PlayTargetBurst(gridManager.GridToWorldPosition(spawnedPos), timeBonusBurstColor);
            OnHintMessage?.Invoke("+10 SN SÜRE TAŞI ÇIKTI!");
        }

        return true;
    }

    private void StartTimeBonusRespawnTimer()
    {
        if (timeBonusRespawnCoroutine != null)
        {
            StopCoroutine(timeBonusRespawnCoroutine);
        }

        timeBonusRespawnCoroutine = StartCoroutine(TimeBonusRespawnRoutine());
    }

    private IEnumerator TimeBonusRespawnRoutine()
    {
        float elapsed = 0f;
        while (elapsed < timeBonusRespawnDelay)
        {
            if (isPuzzleCompleted)
            {
                timeBonusRespawnCoroutine = null;
                yield break;
            }

            if (gameManager == null || (gameManager.CurrentState == GameState.Playing && gameManager.HasStartedTimer))
            {
                elapsed += Time.deltaTime;
            }

            yield return null;
        }

        while ((isAnimating || (gameManager != null && gameManager.CurrentState != GameState.Playing)) && !isPuzzleCompleted)
        {
            yield return null;
        }

        timeBonusRespawnCoroutine = null;

        if (!isPuzzleCompleted && dataNodePositions.Count >= 2)
        {
            TrySpawnTimeBonusNode(true, out _);
        }
    }

    private void StartTimeBonusPulse()
    {
        if (timeBonusPulseCoroutine != null || timeBonusPositions.Count == 0)
        {
            return;
        }

        timeBonusPulseCoroutine = StartCoroutine(TimeBonusPulseRoutine());
    }

    private void StopTimeBonusPulse()
    {
        if (timeBonusPulseCoroutine != null)
        {
            StopCoroutine(timeBonusPulseCoroutine);
            timeBonusPulseCoroutine = null;
        }
    }

    private IEnumerator TimeBonusPulseRoutine()
    {
        float baseCellScale = gridManager != null ? gridManager.CellSize : 1f;
        while (timeBonusPositions.Count > 0 && !isPuzzleCompleted)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3.8f) * 0.055f;
            for (int i = 0; i < timeBonusPositions.Count; i++)
            {
                Vector2Int pos = timeBonusPositions[i];
                if (pos == lastPoppedBridgeCell || gridManager == null)
                {
                    continue;
                }

                if (gridManager.GetCellType(pos) == CellType.TimeBonusNode)
                {
                    GameObject cellObj = gridManager.GetCellObject(pos);
                    if (cellObj != null)
                    {
                        cellObj.transform.localScale = new Vector3(baseCellScale * pulse, baseCellScale * pulse, 1f);
                    }
                }
            }

            yield return null;
        }

        ResetTimeBonusScales();
        timeBonusPulseCoroutine = null;
    }

    private void ResetTimeBonusScales()
    {
        if (gridManager == null)
        {
            return;
        }

        for (int i = 0; i < timeBonusPositions.Count; i++)
        {
            ResetSingleCellScale(timeBonusPositions[i]);
        }
    }

    private void ResetSingleCellScale(Vector2Int pos)
    {
        if (gridManager == null || !gridManager.IsValidPosition(pos))
        {
            return;
        }

        GameObject cellObj = gridManager.GetCellObject(pos);
        if (cellObj != null)
        {
            float baseCellScale = gridManager.CellSize;
            cellObj.transform.localScale = new Vector3(baseCellScale, baseCellScale, 1f);
        }
    }

    private static int ChebyshevDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    }

    private static bool AreOrthogonallyAdjacent(Vector2Int a, Vector2Int b)
    {
        return ManhattanDistance(a, b) == 1;
    }

    private static int ManhattanDistance(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }
}
