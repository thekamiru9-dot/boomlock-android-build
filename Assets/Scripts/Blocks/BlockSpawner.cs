using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tahtanın altındaki slotlarda rastgele bloklar üreten ve tüm slotlar
/// boşaldığında yeni bir blok grubu oluşturan yönetici sınıfı.
/// </summary>
public class BlockSpawner : MonoBehaviour
{
    [Header("Referanslar")]
    [SerializeField] private GridManager gridManager;
    [SerializeField] private DraggableBlock blockPrefab;
    [SerializeField] private GameObject tilePrefab;

    [Header("Slot ve Şekil Ayarları")]
    [SerializeField] private Transform[] spawnSlots;
    [SerializeField] private BlockShapeData[] availableShapes;

    private readonly List<DraggableBlock> activeBlocks = new List<DraggableBlock>();

    private void Awake()
    {
        if (gridManager == null)
        {
            gridManager = FindFirstObjectByType<GridManager>();
        }
    }

    private void Start()
    {
        SpawnWave();
    }

    /// <summary>
    /// Belirlenen tüm slotlara rastgele yeni bloklar üretir.
    /// </summary>
    public void SpawnWave()
    {
        ClearActiveBlocks();

        if (gridManager == null)
        {
            gridManager = FindFirstObjectByType<GridManager>();
            if (gridManager == null)
            {
                Debug.LogError("[BlockSpawner] Sahnede GridManager bulunamadı!");
                return;
            }
        }

        if (spawnSlots == null || spawnSlots.Length == 0)
        {
            Debug.LogError("[BlockSpawner] spawnSlots listesi boş! Lütfen 3 adet slot Transform atayın.");
            return;
        }

        if (availableShapes == null || availableShapes.Length == 0)
        {
            Debug.LogError("[BlockSpawner] availableShapes listesi boş! Lütfen en az bir BlockShapeData atayın.");
            return;
        }

        for (int i = 0; i < spawnSlots.Length; i++)
        {
            Transform slot = spawnSlots[i];
            if (slot == null)
            {
                continue;
            }

            BlockShapeData randomShape = GetRandomValidShape();
            if (randomShape == null)
            {
                continue;
            }

            DraggableBlock newBlock = CreateBlockInstance(slot.position);
            newBlock.name = $"Block_{randomShape.BlockName}_{i + 1}";
            newBlock.Initialize(randomShape, gridManager, slot.position, tilePrefab);
            newBlock.OnBlockPlaced += HandleBlockPlaced;

            activeBlocks.Add(newBlock);
        }
    }

    /// <summary>
    /// Mevcut bekleyen blokları temizler (ör. oyunu yeniden başlatırken).
    /// </summary>
    public void ClearActiveBlocks()
    {
        for (int i = 0; i < activeBlocks.Count; i++)
        {
            DraggableBlock block = activeBlocks[i];
            if (block != null)
            {
                block.OnBlockPlaced -= HandleBlockPlaced;
                Destroy(block.gameObject);
            }
        }

        activeBlocks.Clear();
    }

    private DraggableBlock CreateBlockInstance(Vector3 spawnPosition)
    {
        if (blockPrefab != null)
        {
            return Instantiate(blockPrefab, spawnPosition, Quaternion.identity, transform);
        }

        // Prefab atanmamışsa bile çalışabilmesi için çalışma anında güvenli yedek nesne oluştur
        GameObject fallbackObj = new GameObject("DraggableBlock");
        fallbackObj.transform.SetParent(transform);
        fallbackObj.transform.position = spawnPosition;
        return fallbackObj.AddComponent<DraggableBlock>();
    }

    private BlockShapeData GetRandomValidShape()
    {
        int randomIndex = Random.Range(0, availableShapes.Length);
        if (availableShapes[randomIndex] != null)
        {
            return availableShapes[randomIndex];
        }

        // Rastgele seçilen eleman boşsa listedeki ilk geçerli şekli döndür
        for (int i = 0; i < availableShapes.Length; i++)
        {
            if (availableShapes[i] != null)
            {
                return availableShapes[i];
            }
        }

        return null;
    }

    private void HandleBlockPlaced(DraggableBlock placedBlock)
    {
        if (placedBlock != null)
        {
            placedBlock.OnBlockPlaced -= HandleBlockPlaced;
        }

        activeBlocks.Remove(placedBlock);

        // 3 bloğun tamamı yerleştirildiğinde otomatik yeni dalga üret
        if (activeBlocks.Count == 0)
        {
            SpawnWave();
        }
    }
}
