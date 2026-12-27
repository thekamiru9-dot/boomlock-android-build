using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Hem fareyle hem dokunmatikle sürüklenebilen, bırakıldığında GridManager
/// üzerinden yerleşim kontrolü yapan blok bileşeni.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class DraggableBlock : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Sürükleme Ayarları")]
    [Tooltip("Mobilde parmağın bloğu kapatmaması için sürükleme sırasında bloğu yukarı kaydırma miktarı.")]
    [SerializeField] private float dragYOffset = 1.5f;

    [Tooltip("Blok alttaki slotta beklerken uygulanacak küçültme oranı.")]
    [Range(0.2f, 1f)]
    [SerializeField] private float trayScale = 0.55f;

    [Tooltip("Geçersiz yere bırakıldığında bloğun slota geri dönme süresi (saniye).")]
    [Min(0f)]
    [SerializeField] private float returnDuration = 0.15f;

    [Header("Görsel ve Dokunma Ayarları")]
    [SerializeField] private GameObject blockTilePrefab;
    [SerializeField] private int idleSortingOrder = 2;
    [SerializeField] private int dragSortingOrder = 10;
    [SerializeField] private float touchColliderPadding = 0.4f;
    [SerializeField] private float minColliderSize = 1.6f;

    private GridManager gridManager;
    private BridgePuzzleManager bridgePuzzleManager;
    private BlockShapeData shapeData;
    private Camera mainCamera;
    private BoxCollider2D boxCollider;

    private Transform[] tileTransforms;
    private SpriteRenderer[] tileRenderers;

    private Vector3 homePosition;
    private bool isDragging;
    private bool isPlaced;
    private Coroutine returnCoroutine;

    /// <summary>
    /// Blok tahtaya başarıyla yerleştirildiğinde tetiklenir.
    /// </summary>
    public event Action<DraggableBlock> OnBlockPlaced;

    public BlockShapeData ShapeData => shapeData;

    private void Awake()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        mainCamera = Camera.main;
        bridgePuzzleManager = FindFirstObjectByType<BridgePuzzleManager>();
    }

    /// <summary>
    /// Bloğu verilen şekil verisi, GridManager ve slot pozisyonu ile hazırlar.
    /// </summary>
    public void Initialize(BlockShapeData data, GridManager manager, Vector3 slotPosition, GameObject fallbackTilePrefab = null)
    {
        shapeData = data;
        gridManager = manager;
        homePosition = slotPosition;
        isPlaced = false;
        isDragging = false;

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (bridgePuzzleManager == null)
        {
            bridgePuzzleManager = FindFirstObjectByType<BridgePuzzleManager>();
        }

        if (blockTilePrefab == null)
        {
            blockTilePrefab = fallbackTilePrefab;
        }

        transform.position = homePosition;
        transform.localScale = Vector3.one * trayScale;

        BuildBlockVisuals();
        SetSortingOrder(idleSortingOrder);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (isPlaced || shapeData == null || gridManager == null)
        {
            return;
        }

        if (bridgePuzzleManager != null && (bridgePuzzleManager.IsAnimating || !bridgePuzzleManager.IsInputEnabled))
        {
            return;
        }

        if (returnCoroutine != null)
        {
            StopCoroutine(returnCoroutine);
            returnCoroutine = null;
        }

        isDragging = true;
        transform.localScale = Vector3.one;
        SetSortingOrder(dragSortingOrder);
        UpdateDragPosition(eventData.position);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging || isPlaced)
        {
            return;
        }

        UpdateDragPosition(eventData.position);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging || isPlaced)
        {
            return;
        }

        isDragging = false;

        if (TryPlaceOnGrid())
        {
            isPlaced = true;
            OnBlockPlaced?.Invoke(this);
            bridgePuzzleManager?.RefreshVisualStates();
            Destroy(gameObject);
        }
        else
        {
            ReturnToSlot();
        }
    }

    /// <summary>
    /// Bloğun altındaki hücrelerin geçerli ve boş olup olmadığını kontrol eder;
    /// uygunsa tüm hücreleri Block olarak işaretler ve boyar.
    /// </summary>
    private bool TryPlaceOnGrid()
    {
        if (gridManager == null || shapeData == null || shapeData.CellOffsets == null || shapeData.CellOffsets.Length == 0)
        {
            return false;
        }

        if (tileTransforms == null || tileTransforms.Length == 0)
        {
            return false;
        }

        Vector2Int[] offsets = shapeData.CellOffsets;
        Vector2Int anchorGridPos = gridManager.WorldToGridPosition(tileTransforms[0].position);
        Vector2Int baseOffset = offsets[0];

        // Önce bloğun tüm parçalarının geçerli ve boş hücrelere geldiğini doğrula
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2Int targetPos = anchorGridPos + (offsets[i] - baseOffset);
            if (!gridManager.IsValidPosition(targetPos) || gridManager.GetCellType(targetPos) != CellType.Empty)
            {
                return false;
            }
        }

        // Tüm hücreler uygunsa grid verisini ve hücre renklerini güncelle
        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2Int targetPos = anchorGridPos + (offsets[i] - baseOffset);
            gridManager.SetCellType(targetPos, CellType.Block);
            gridManager.SetCellColor(targetPos, shapeData.BlockColor);
        }

        return true;
    }

    private void BuildBlockVisuals()
    {
        ClearExistingVisuals();

        if (shapeData == null || shapeData.CellOffsets == null || shapeData.CellOffsets.Length == 0)
        {
            Debug.LogWarning("[DraggableBlock] Geçerli bir BlockShapeData veya hücre koordinatı bulunamadı.");
            return;
        }

        if (blockTilePrefab == null)
        {
            Debug.LogError("[DraggableBlock] Kare oluşturmak için blockTilePrefab veya tilePrefab atanmamış!");
            return;
        }

        float cellSize = gridManager != null ? gridManager.CellSize : 1f;
        float step = gridManager != null ? gridManager.CellSize + gridManager.CellSpacing : 1.1f;
        Vector2 centerOffset = shapeData.GetVisualCenterOffset();
        Vector2Int[] offsets = shapeData.CellOffsets;

        tileTransforms = new Transform[offsets.Length];
        tileRenderers = new SpriteRenderer[offsets.Length];

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        float minY = float.MaxValue;
        float maxY = float.MinValue;

        for (int i = 0; i < offsets.Length; i++)
        {
            Vector2 localPos = ((Vector2)offsets[i] - centerOffset) * step;

            GameObject tileObj = Instantiate(blockTilePrefab, transform);
            tileObj.name = $"Tile_{offsets[i].x}_{offsets[i].y}";
            tileObj.transform.localPosition = new Vector3(localPos.x, localPos.y, 0f);
            tileObj.transform.localScale = new Vector3(cellSize, cellSize, 1f);

            tileTransforms[i] = tileObj.transform;

            if (!tileObj.TryGetComponent(out SpriteRenderer spriteRenderer))
            {
                spriteRenderer = tileObj.GetComponentInChildren<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = shapeData.BlockColor;
            }

            tileRenderers[i] = spriteRenderer;

            if (localPos.x < minX) minX = localPos.x;
            if (localPos.x > maxX) maxX = localPos.x;
            if (localPos.y < minY) minY = localPos.y;
            if (localPos.y > maxY) maxY = localPos.y;
        }

        // Dokunmatik kontrolü kolaylaştırmak için collider boyutunu şekle göre ayarla
        if (boxCollider != null)
        {
            float boundsWidth = (maxX - minX) + cellSize + touchColliderPadding;
            float boundsHeight = (maxY - minY) + cellSize + touchColliderPadding;
            boxCollider.offset = Vector2.zero;
            boxCollider.size = new Vector2(
                Mathf.Max(boundsWidth, minColliderSize),
                Mathf.Max(boundsHeight, minColliderSize));
        }
    }

    private void ClearExistingVisuals()
    {
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Destroy(transform.GetChild(i).gameObject);
        }
    }

    private void UpdateDragPosition(Vector2 screenPosition)
    {
        Vector3 worldPos = ScreenToWorldPosition(screenPosition);
        worldPos.y += dragYOffset;
        transform.position = worldPos;
    }

    private Vector3 ScreenToWorldPosition(Vector2 screenPosition)
    {
        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }

        if (mainCamera == null)
        {
            return transform.position;
        }

        float zDistance = Mathf.Abs(mainCamera.transform.position.z - transform.position.z);
        Vector3 worldPos = mainCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y, zDistance));
        worldPos.z = 0f;
        return worldPos;
    }

    private void ReturnToSlot()
    {
        if (returnDuration <= 0f)
        {
            transform.position = homePosition;
            transform.localScale = Vector3.one * trayScale;
            SetSortingOrder(idleSortingOrder);
            return;
        }

        returnCoroutine = StartCoroutine(ReturnToSlotRoutine());
    }

    private IEnumerator ReturnToSlotRoutine()
    {
        Vector3 startPos = transform.position;
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = Vector3.one * trayScale;
        float elapsed = 0f;

        while (elapsed < returnDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / returnDuration);
            // Yumuşak yavaşlama eğrisi (ease-out)
            float smoothT = 1f - (1f - t) * (1f - t);

            transform.position = Vector3.Lerp(startPos, homePosition, smoothT);
            transform.localScale = Vector3.Lerp(startScale, targetScale, smoothT);
            yield return null;
        }

        transform.position = homePosition;
        transform.localScale = targetScale;
        SetSortingOrder(idleSortingOrder);
        returnCoroutine = null;
    }

    private void SetSortingOrder(int sortingOrder)
    {
        if (tileRenderers == null)
        {
            return;
        }

        for (int i = 0; i < tileRenderers.Length; i++)
        {
            if (tileRenderers[i] != null)
            {
                tileRenderers[i].sortingOrder = sortingOrder;
            }
        }
    }
}
